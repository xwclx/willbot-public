using System;
using System.Collections.Generic;
using System.IO;

namespace UOPilotNew {
    public enum LicenseState { NotConfigured, NotActivated, Active, OfflineGrace, Expired, NetworkFault }

    // Máquina de estados da licença. O default é NotActivated/Free; Premium só é
    // concedido com chave válida, HWID compatível e assinatura vigente (Active
    // ou OfflineGrace dentro da janela). Nenhum estado bloqueia o uso Free.
    public sealed class LicenseGate {
        public const int GraceDays = 3;
        public const string NotConfiguredMessage = "Licença não configurada. Preencha o arquivo de configuração KeyAuth.";

        // Expirado "para sempre" (tier FREE com lifetime). A KeyAuth devolve
        // "expiry":"0" ou ausente para chaves lifetime; para o tier Free (nome
        // da subscrição contém "free") isso é LIFETIME — válido para sempre —
        // porque a Edition Free só libera General/Debug/Hotkeys/STOP ALL (sem
        // prejuízo monetário). Valor: 9999-01-01 00:00:00 UTC (longe de
        // DateTime.MaxValue e seguro para ToLocalTime em qualquer fuso).
        public const long LifetimeExpiryTicks = 3155063616000000000L;

        // 1970-01-01 00:00:00 UTC (unix epoch) em ticks: limite abaixo do qual
        // um expiry é considerado vazio/zero/muito pequeno (não é data real).
        static readonly long UnixEpochTicks = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).Ticks;

        readonly ILicenseServer server;
        readonly IHwidProvider hwidProvider;
        readonly ILicenseStore store;
        readonly Func<DateTime> nowProvider;
        readonly IFreeRegistrationStore freeStore;

        public LicenseGate()
            : this(new KeyAuthClient(), new DefaultHwidProvider(), new LicenseCache(), delegate { return DateTime.UtcNow; }, new FreeRegistrationStore()) { }

        public LicenseGate(ILicenseServer server, IHwidProvider hwidProvider, ILicenseStore store, Func<DateTime> nowProvider)
            : this(server, hwidProvider, store, nowProvider, null) { }

        public LicenseGate(ILicenseServer server, IHwidProvider hwidProvider, ILicenseStore store, Func<DateTime> nowProvider, IFreeRegistrationStore freeStore) {
            this.server = server ?? new KeyAuthClient();
            this.hwidProvider = hwidProvider ?? new DefaultHwidProvider();
            this.store = store ?? new LicenseCache();
            // nowProvider é um "relógio" injetável; o contrato é retornar a hora
            // atual. O gate normaliza para UTC (ToUniversalTime quando Kind.Local)
            // para que a comparação com a expiração (sempre UTC, unix epoch da
            // KeyAuth) nunca dependa do fuso do sistema operacional.
            this.nowProvider = nowProvider ?? delegate { return DateTime.UtcNow; };
            // Guarda do cadastro gratuito único por máquina (flag em disco).
            // null (injeção de teste) desativa a guarda; produção (ctor padrão)
            // sempre passa a implementação real.
            this.freeStore = freeStore;
        }

        bool FreeAlreadyRegistered {
            get {
                try { return freeStore != null && freeStore.HasFreeRegistration(); } catch { return false; }
            }
        }
        void MarkFreeRegistered() {
            try { if (freeStore != null) freeStore.MarkFreeRegistration(); } catch { }
        }

        // Normaliza um valor de "agora" para UTC. DateTime compara por Ticks
        // ignorando Kind: comparar um DateTime.Now (Kind.Local) com uma expiração
        // UTC atrasaria a expiração em 3h num fuso UTC-3 (fail-open). Garantimos
        // aqui que toda comparação usa instantes UTC equivalentes.
        static DateTime NormalizeUtc(DateTime value) {
            if (value.Kind == DateTimeKind.Local) return value.ToUniversalTime();
            return value; // Utc ou Unspecified são tratados como UTC
        }

        // Tier pelo NOME da subscrição (Blocker B2): nome contém "free"
        // (ignorando caixa/trim) -> Free; vazio/ausente -> Free (fail-safe);
        // qualquer outro (MENSAL/PREMIUM/paga) -> paga (Premium). Não depende
        // de autenticação nem faz rede.
        static bool IsFreeTierName(string subName) {
            if (string.IsNullOrEmpty(subName)) return true;
            string name = subName.Trim();
            if (name.Length == 0) return true;
            return name.IndexOf("free", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // Um expiry é "lifetime" quando é o sentinela, ou quando é
        // vazio/zero/até o unix epoch (0/negativo/pré-1970 — a KeyAuth devolve
        // "expiry":"0" ou ausente para chaves lifetime). Aplica-se SOMENTE ao
        // tier Free; para subscrição paga isso é fail-closed (recusa).
        static bool IsLifetimeExpiry(long expiryTicks) {
            if (expiryTicks == LifetimeExpiryTicks) return true;
            return expiryTicks <= UnixEpochTicks;
        }

        // Resolve a expiração devolvida pelo servidor:
        //  - Free: expiry ausente/0/muito pequeno vira LIFETIME (sentinel),
        //    válido para sempre — o tier gratuito não tem prejuízo monetário.
        //  - Paga: exige expiry presente e acima do unix epoch; ausente/0/muito
        //    pequeno -> false (fail-closed). Nunca concede 1 ano (fail-open).
        static bool TryResolveExpiry(bool isFreeTier, DateTime? expiryUtc, out long expiryTicks) {
            expiryTicks = 0;
            if (!expiryUtc.HasValue || expiryUtc.Value.Ticks <= UnixEpochTicks) {
                if (isFreeTier) {
                    expiryTicks = LifetimeExpiryTicks;
                    return true;
                }
                return false;
            }
            expiryTicks = expiryUtc.Value.Ticks;
            return true;
        }

        public LicenseState State { get; private set; }
        public DateTime? ExpiryUtc { get; private set; }

        // Autenticado = há uma licença vigente local (chave ou conta) dentro do
        // período válido (Active ou OfflineGrace). Distingue "logado/ativado" de
        // "Premium": uma conta FREE está autenticada porém na Edition Free.
        // Avaliação puramente local (lê o cache), nunca faz rede.
        public bool IsAuthenticated {
            get {
                LicenseState s = Evaluate();
                return s == LicenseState.Active || s == LicenseState.OfflineGrace;
            }
        }

        // Tier pelo NOME da subscrição (Blocker B2): a API do KeyAuth não
        // devolve "level", apenas o nome em info.subscriptions[].subscription
        // (ex.: "FREE", "MENSAL", "PREMIUM"). Regra: nome contém "free"
        // (ignorando caixa/trim) -> Free; qualquer outro nome (MENSAL/PREMIUM/
        // paga) -> Premium. Nome vazio/ausente (cache legado) => Free
        // (fail-safe: nunca Premium). O campo SubscriptionLevel continua sendo
        // persistido por compatibilidade, mas NÃO participa da decisão.
        public bool IsFreeTier {
            get {
                if (string.IsNullOrEmpty(LicenseConfig.OwnerId) || string.IsNullOrEmpty(LicenseConfig.AppName)) return true;
                if (!IsAuthenticated) return true;
                LicenseCacheData cache = store.Load();
                return cache == null || IsFreeTierName(cache.SubscriptionName);
            }
        }

        // Edition resultante do nível da conta (Free/Premium). Usado pelo
        // KeyAuthPlanProvider e pela UI.
        public Edition CurrentEdition {
            get { return IsFreeTier ? Edition.Free : Edition.Premium; }
        }

        // Premium somente quando autenticado E a subscrição é paga. Uma conta
        // FREE autenticada tem IsAuthenticated=true mas IsPremium=false.
        public bool IsPremium {
            get { return CurrentEdition == Edition.Premium; }
        }

        // Avaliação puramente local (sem rede): lê o cache e decide o estado.
        // "now" é sempre normalizado para UTC; expiry/lastContact do cache já são
        // lidos como DateTimeKind.Utc a partir dos Ticks persistidos.
        public LicenseState Evaluate() {
            DateTime now = NormalizeUtc(nowProvider());
            ExpiryUtc = null;
            if (string.IsNullOrEmpty(LicenseConfig.OwnerId) || string.IsNullOrEmpty(LicenseConfig.AppName)) {
                State = LicenseState.NotConfigured;
                return State;
            }
            LicenseCacheData cache = store.Load();
            if (cache == null) {
                State = LicenseState.NotActivated;
                return State;
            }
            if (!string.Equals(cache.Hwid, hwidProvider.GetHwid(), StringComparison.Ordinal)) {
                State = LicenseState.NotActivated; // chave usada em outro PC
                return State;
            }
            // Tier FREE com expiração lifetime (sentinel gravado na ativação, ou
            // 0/ausente vindo de cache legado): válido para sempre. Nunca entra
            // em grace nem expira — a Edition Free só libera General/Debug/
            // Hotkeys/STOP ALL (sem prejuízo monetário).
            if (IsFreeTierName(cache.SubscriptionName) && IsLifetimeExpiry(cache.ExpiryTicks)) {
                ExpiryUtc = new DateTime(LifetimeExpiryTicks, DateTimeKind.Utc);
                State = LicenseState.Active;
                return State;
            }
            // Subscrição paga (ou free com expiry real) com expiry <= unix epoch
            // (0/ausente/muito pequeno): fail-closed — nunca concede estado ativo
            // nem grace com data inválida.
            if (cache.ExpiryTicks <= UnixEpochTicks) {
                State = LicenseState.Expired;
                return State;
            }
            DateTime expiry = new DateTime(cache.ExpiryTicks, DateTimeKind.Utc);
            DateTime lastContact = new DateTime(cache.LastContactTicks, DateTimeKind.Utc);
            ExpiryUtc = expiry;
            // Anti-clock-rollback: último contato no futuro além de 1h -> relógio
            // foi recuado. Fail-closed: mapeado para Expired (mensagem no UI é
            // "Relógio do sistema alterado — recarregue o programa"), nunca
            // NotActivated (que sugeriria chave ausente/inválida).
            if (lastContact > now.AddHours(1)) {
                State = LicenseState.Expired;
                return State;
            }
            if (expiry > now) {
                State = LicenseState.Active;
                return State;
            }
            if (now - lastContact <= TimeSpan.FromDays(GraceDays)) {
                State = LicenseState.OfflineGrace;
                return State;
            }
            State = LicenseState.Expired;
            return State;
        }

        public bool TryActivate(string key, out string message) {
            message = "";
            if (string.IsNullOrEmpty(LicenseConfig.OwnerId) || string.IsNullOrEmpty(LicenseConfig.AppName)) {
                State = LicenseState.NotConfigured;
                ExpiryUtc = null;
                message = NotConfiguredMessage;
                return false;
            }
            if (string.IsNullOrEmpty(key)) {
                State = LicenseState.NotActivated;
                ExpiryUtc = null;
                message = "Informe a chave de licença";
                return false;
            }
            string hwid = hwidProvider.GetHwid();
            LicencaResult result = server.Activate(key, hwid);
            if (result.NotConfigured) {
                State = LicenseState.NotConfigured;
                ExpiryUtc = null;
                message = NotConfiguredMessage;
                return false;
            }
            if (result.NetworkFault) {
                State = LicenseState.NetworkFault;
                ExpiryUtc = null;
                message = "Sem conexão com o servidor de licença. Verifique sua internet e tente novamente.";
                return false;
            }
            if (result.Success) {
                long expiryTicks;
                if (!TryResolveExpiry(IsFreeTierName(result.SubscriptionName), result.ExpiryUtc, out expiryTicks)) {
                    State = LicenseState.NotActivated;
                    ExpiryUtc = null;
                    message = "Resposta inválida do servidor — tente novamente";
                    return false;
                }
                DateTime now = NormalizeUtc(nowProvider());
                LicenseCacheData data = new LicenseCacheData();
                data.Key = key;
                data.Hwid = hwid;
                data.ExpiryTicks = expiryTicks;
                data.LastContactTicks = now.Ticks;
                data.SubscriptionName = result.SubscriptionName;
                data.SubscriptionLevel = result.SubscriptionLevel;
                if (IsFreeTierName(result.SubscriptionName)) {
                    if (IsAuthenticated && !IsFreeTier) {
                        message = "Você já possui uma licença Premium ativa. A chave gratuita não pode substituí-la — use a chave premium ou remova a licença atual antes de ativar uma chave gratuita.";
                        return false;
                    }
                    if (FreeAlreadyRegistered) {
                        message = "Este computador já possui uma licença gratuita — cada máquina pode ter apenas uma";
                        return false;
                    }
                }
                store.Save(data);
                if (IsFreeTierName(result.SubscriptionName)) MarkFreeRegistered();
                State = LicenseState.Active;
                ExpiryUtc = new DateTime(expiryTicks, DateTimeKind.Utc);
                message = "Licença ativada com sucesso";
                return true;
            }
            State = LicenseState.NotActivated;
            ExpiryUtc = null;
            message = string.IsNullOrEmpty(result.Message) ? "Falha na ativação da chave" : result.Message;
            return false;
        }

        // Upgrade da conta (SOMENTE com conta logada): dá ao usuário logado a
        // subscrição premium da chave via endpoint type=upgrade. Exige uma
        // sessão de conta (AuthMode=account). NUNCA ativa por chave sem login —
        // o fluxo é: criar/entrar na conta (free) -> upgrade com chave.
        public bool TryUpgradeAccount(string key, out string message) {
            message = "";
            if (string.IsNullOrEmpty(LicenseConfig.OwnerId) || string.IsNullOrEmpty(LicenseConfig.AppName)) {
                State = LicenseState.NotConfigured;
                ExpiryUtc = null;
                message = NotConfiguredMessage;
                return false;
            }
            if (string.IsNullOrEmpty(key)) {
                State = LicenseState.NotActivated;
                ExpiryUtc = null;
                message = "Informe a chave de assinatura";
                return false;
            }
            // Só com CONTA logada.
            LicenseCacheData cache = store.Load();
            if (cache == null || !string.Equals(cache.AuthMode, "account", StringComparison.OrdinalIgnoreCase)) {
                State = LicenseState.NotActivated;
                ExpiryUtc = null;
                message = "Você precisa estar logado na conta para ativar o Premium";
                return false;
            }
            if (string.IsNullOrEmpty(cache.SessionId) || string.IsNullOrEmpty(cache.Email)) {
                State = LicenseState.NotActivated;
                ExpiryUtc = null;
                message = "Sessão de conta inválida — faça login novamente";
                return false;
            }
            string hwid = hwidProvider.GetHwid();
            LicencaResult result = server.UpgradeAccount(cache.SessionId, cache.Email, key, hwid);
            if (result.NotConfigured) {
                State = LicenseState.NotConfigured;
                ExpiryUtc = null;
                message = NotConfiguredMessage;
                return false;
            }
            if (result.NetworkFault) {
                State = LicenseState.NetworkFault;
                ExpiryUtc = null;
                message = "Sem conexão com o servidor de licença. Verifique sua internet e tente novamente.";
                return false;
            }
            if (result.Success) {
                long expiryTicks;
                if (!TryResolveExpiry(IsFreeTierName(result.SubscriptionName), result.ExpiryUtc, out expiryTicks)) {
                    State = LicenseState.NotActivated;
                    ExpiryUtc = null;
                    message = "Resposta inválida do servidor — tente novamente";
                    return false;
                }
                // Atualiza a subscrição/expiry no cache, PRESERVANDO a sessão de
                // conta (AuthMode=account, SessionId, Email) e a HWID.
                DateTime now = NormalizeUtc(nowProvider());
                cache.ExpiryTicks = expiryTicks;
                cache.LastContactTicks = now.Ticks;
                cache.SubscriptionName = result.SubscriptionName;
                cache.SubscriptionLevel = result.SubscriptionLevel;
                cache.Key = "";
                store.Save(cache);
                State = LicenseState.Active;
                ExpiryUtc = new DateTime(expiryTicks, DateTimeKind.Utc);
                message = "Premium ativado com sucesso na sua conta";
                return true;
            }
            State = LicenseState.NotActivated;
            ExpiryUtc = null;
            message = string.IsNullOrEmpty(result.Message) ? "Falha ao ativar o Premium" : result.Message;
            return false;
        }

        // Login por e-mail/senha (modo conta). Salva cache com AuthMode=account
        // em caso de sucesso. A senha nunca é persistida nem entra em mensagens.
        public bool TryLogin(string email, string password, out string message) {
            return AuthenticateAccount(false, email, password, null, out message);
        }

        // Cadastro por e-mail/senha + chave de licença (modo conta). Salva cache
        // com AuthMode=account em caso de sucesso.
        public bool TryRegister(string email, string password, string licenseKey, out string message) {
            return AuthenticateAccount(true, email, password, licenseKey, out message);
        }

        // Chaves do PACOTE gratuito (LicenseConfig.FreeKeys, separadas por ';').
        // Cada chave é aparada (trim) e vazias são removidas. Nunca retorna null.
        public string[] GetFreeKeys() {
            string raw = LicenseConfig.FreeKeys;
            if (string.IsNullOrEmpty(raw)) return new string[0];
            string[] parts = raw.Split(';');
            List<string> keys = new List<string>();
            foreach (string part in parts) {
                string trimmed = part.Trim();
                if (trimmed.Length > 0) keys.Add(trimmed);
            }
            return keys.ToArray();
        }

        // Cadastro de conta gratuita usando o PACOTE de chaves FREE. O programa
        // tenta CADA chave em sequência até uma funcionar (pulando chaves já
        // usadas/inválidas/expiradas), o que permite que N clientes criem conta
        // com o mesmo executável. Em sucesso salva cache com AuthMode=account.
        //  - Falha de rede interrompe o pacote (não queima as chaves restantes).
        //  - Falha de conta (e-mail já cadastrado, senha, conta desativada etc.)
        //    também encerra e devolve a causa real sem escondê-la.
        //  - Se TODAS falharem por chave -> mensagem de "esgotado".
        public bool TryRegisterFree(string email, string password, out string message) {
            message = "";
            if (string.IsNullOrEmpty(LicenseConfig.OwnerId) || string.IsNullOrEmpty(LicenseConfig.AppName)) {
                State = LicenseState.NotConfigured;
                ExpiryUtc = null;
                message = NotConfiguredMessage;
                return false;
            }
            string[] keys = GetFreeKeys();
            if (keys.Length == 0) {
                State = LicenseState.NotActivated;
                ExpiryUtc = null;
                message = "Chave gratuita não configurada";
                return false;
            }
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password)) {
                State = LicenseState.NotActivated;
                ExpiryUtc = null;
                message = "Informe e-mail e senha";
                return false;
            }
            // UMA conta gratuita por máquina: a flag é gravada no primeiro
            // cadastro FREE bem-sucedido e impede reabrir novas contas gratuitas
            // neste computador (inclusive após logout). Isso protege o pacote de
            // chaves FREE contra um mesmo cliente criando várias contas.
            if (FreeAlreadyRegistered) {
                State = LicenseState.NotActivated;
                ExpiryUtc = null;
                message = "Este computador já possui uma conta gratuita — cada máquina pode ter apenas uma";
                return false;
            }
            // Prioridade Premium: uma conta gratuita NUNCA substitui uma licença
            // Premium (chave) ainda ativa — a chave paga vale mais.
            if (IsAuthenticated && !IsFreeTier) {
                message = "Você já possui uma licença Premium ativa. A conta gratuita não pode substituí-la — use a conta premium ou remova a licença atual antes de criar uma conta gratuita.";
                return false;
            }
            string hwid = hwidProvider.GetHwid();
            foreach (string key in keys) {
                LicencaResult result = server.Register(email, password, key, hwid);
                if (result.NotConfigured) {
                    State = LicenseState.NotConfigured;
                    ExpiryUtc = null;
                    message = NotConfiguredMessage;
                    return false;
                }
                if (result.NetworkFault) {
                    State = LicenseState.NetworkFault;
                    ExpiryUtc = null;
                    message = "Sem conexão com o servidor — tente novamente";
                    return false;
                }
                if (result.Success) {
                    // Mesmo fail-closed do TryActivate/TryRegister: subscrição
                    // PAGA exige expiry real; tier FREE com expiry ausente/0 vira
                    // LIFETIME (sentinel). Resposta sem expiry em subscrição não
                    // gratuita NÃO concede — pula para a próxima chave do pacote.
                    long expiryTicks;
                    if (!TryResolveExpiry(IsFreeTierName(result.SubscriptionName), result.ExpiryUtc, out expiryTicks)) {
                        continue;
                    }
                    DateTime now = NormalizeUtc(nowProvider());
                    LicenseCacheData data = new LicenseCacheData();
                    data.Key = ""; // modo conta não guarda chave de ativação
                    data.Hwid = hwid;
                    data.ExpiryTicks = expiryTicks;
                    data.LastContactTicks = now.Ticks;
                    data.AuthMode = "account";
                    data.Email = email;          // somente exibição
                    data.SessionId = result.SessionId;
                    data.SubscriptionName = result.SubscriptionName;
                    data.SubscriptionLevel = result.SubscriptionLevel;
                    store.Save(data);
                    MarkFreeRegistered();
                    State = LicenseState.Active;
                    ExpiryUtc = new DateTime(expiryTicks, DateTimeKind.Utc);
                    message = "Conta criada com sucesso";
                    return true;
                }
                // Falha de CHAVE (usada/inválida/expirada): pula e tenta a
                // próxima. Falha de CONTA (e-mail duplicado, senha incorreta,
                // conta desativada) encerra sem queimar o resto do pacote.
                if (!IsFreeKeyFailure(result.Message)) {
                    State = LicenseState.NotActivated;
                    ExpiryUtc = null;
                    message = string.IsNullOrEmpty(result.Message) ? "Falha no cadastro" : result.Message;
                    return false;
                }
            }
            State = LicenseState.NotActivated;
            ExpiryUtc = null;
            message = "Cadastro gratuito esgotado no momento — entre em contato com o suporte";
            return false;
        }

        // Recuperação de senha (type=forgot): pede ao servidor o envio das
        // instruções para o e-mail cadastrado. Não autentica nem altera o estado
        // da licença (o usuário continua precisando logar para entrar). Se o
        // e-mail não estiver cadastrado ou o painel não tiver envio configurado,
        // a mensagem da API já chega traduzida pelo cliente (PT-BR).
        public bool RequestPasswordReset(string email, out string message) {
            message = "";
            if (string.IsNullOrEmpty(LicenseConfig.OwnerId) || string.IsNullOrEmpty(LicenseConfig.AppName)) {
                State = LicenseState.NotConfigured;
                ExpiryUtc = null;
                message = NotConfiguredMessage;
                return false;
            }
            if (string.IsNullOrEmpty(email)) {
                State = LicenseState.NotActivated;
                ExpiryUtc = null;
                message = "Informe o e-mail cadastrado";
                return false;
            }
            string hwid = hwidProvider.GetHwid();
            LicencaResult result = server.ForgotPassword(email, hwid);
            if (result.NotConfigured) {
                State = LicenseState.NotConfigured;
                ExpiryUtc = null;
                message = NotConfiguredMessage;
                return false;
            }
            if (result.NetworkFault) {
                State = LicenseState.NetworkFault;
                ExpiryUtc = null;
                message = "Sem conexão com o servidor de licença. Verifique sua internet e tente novamente.";
                return false;
            }
            if (result.Success) {
                message = string.IsNullOrEmpty(result.Message)
                    ? "Instruções de recuperação enviadas para o e-mail"
                    : result.Message;
                return true;
            }
            message = string.IsNullOrEmpty(result.Message)
                ? "Não foi possível enviar — verifique se o e-mail está cadastrado"
                : result.Message;
            return false;
        }

        // Canal de mensagens do desenvolvedor: lê o valor da Global Variable
        // configurada (LicenseConfig.MessageVarId) e devolve como texto. Sem
        // varid configurado retorna "" (desativado). Falha de rede/config nunca
        // lança — devolve "" para a UI não quebrar. Não altera o estado da
        // licença (é somente leitura e independe de autenticação).
        public string FetchAnnouncement() {
            try {
                string varId = LicenseConfig.MessageVarId;
                if (string.IsNullOrEmpty(varId)) return "";
                LicencaResult result = server.FetchGlobalVariable(varId);
                if (result.Success) return result.Message ?? "";
                return "";
            } catch (Exception) {
                return "";
            }
        }

        // Distingue falha da CHAVE (usada/inválida/expirada/vínculo) de falha da
        // CONTA/sessão (e-mail já cadastrado, senha incorreta, conta desativada).
        // Só falha de chave deve fazer o pacote tentar a próxima; falha de conta
        // encerra imediatamente para não queimar chaves nem esconder a causa real.
        // Aceita mensagens em inglês (API) e PT-BR (tradução do KeyAuthClient).
        static bool IsFreeKeyFailure(string message) {
            if (string.IsNullOrEmpty(message)) return false;
            string lower = message.ToLowerInvariant();
            // Falha de CONTA/sessão encerra o pacote.
            if (lower.IndexOf("e-mail", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("email", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("usuário", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("usuario", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("username", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("password", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("senha", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("cadastrad", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("desativad", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("banned", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("conta", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("session", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("sessão", StringComparison.Ordinal) >= 0) {
                return false;
            }
            // Indícios de falha de CHAVE: o pacote pula essa chave.
            if (lower.IndexOf("key", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("license", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("chave", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("ativad", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("usad", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("used", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("inval", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("invalid", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("inválid", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("expired", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("expirad", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("hwid", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("vinculad", StringComparison.Ordinal) >= 0) {
                return true;
            }
            return false;
        }

        // Fluxo comum de register/login. Mantém as mesmas garantias do
        // TryActivate: config presente, fail-closed em resposta sem expiry,
        // HWID da máquina atual, UTC.
        bool AuthenticateAccount(bool isRegister, string email, string password, string licenseKey, out string message) {
            message = "";
            if (string.IsNullOrEmpty(LicenseConfig.OwnerId) || string.IsNullOrEmpty(LicenseConfig.AppName)) {
                State = LicenseState.NotConfigured;
                ExpiryUtc = null;
                message = NotConfiguredMessage;
                return false;
            }
            // Cadastro obriga uma chave gratuita embutida configurada (FreeKey
            // legada OU o pacote FreeKeys): sem elas o "Criar conta" fica
            // bloqueado (fail-closed, nunca abre caminho).
            if (isRegister && string.IsNullOrEmpty(LicenseConfig.FreeKey) && string.IsNullOrEmpty(LicenseConfig.FreeKeys)) {
                State = LicenseState.NotActivated;
                ExpiryUtc = null;
                message = "Chave gratuita não configurada";
                return false;
            }
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password)) {
                State = LicenseState.NotActivated;
                ExpiryUtc = null;
                message = isRegister ? "Informe e-mail, senha e chave de licença" : "Informe e-mail e senha";
                return false;
            }
            if (isRegister && string.IsNullOrEmpty(licenseKey)) {
                State = LicenseState.NotActivated;
                ExpiryUtc = null;
                message = "Informe a chave de licença";
                return false;
            }
            string hwid = hwidProvider.GetHwid();
            LicencaResult result = isRegister ? server.Register(email, password, licenseKey, hwid)
                                              : server.Login(email, password, hwid);
            if (result.NotConfigured) {
                State = LicenseState.NotConfigured;
                ExpiryUtc = null;
                message = NotConfiguredMessage;
                return false;
            }
            if (result.NetworkFault) {
                State = LicenseState.NetworkFault;
                ExpiryUtc = null;
                message = "Sem conexão com o servidor de licença. Verifique sua internet e tente novamente.";
                return false;
            }
            if (result.Success) {
                // Prioridade Premium: login/cadastro de conta FREE NÃO pode
                // substituir uma licença Premium (chave) ainda ativa. A chave
                // paga vale mais; uma conta gratuita só entra quando não há
                // premium vigente. Login de conta paga/proveniente de premium é
                // sempre permitido (mantém ou sobe o nível).
                if (IsFreeTierName(result.SubscriptionName) && IsAuthenticated && !IsFreeTier) {
                    message = "Você já possui uma licença Premium ativa. A conta gratuita não pode substituí-la — use a conta premium ou remova a licença atual antes de entrar com uma conta gratuita.";
                    return false;
                }
                // Mesmo fail-closed do TryActivate: subscrição PAGA exige expiry
                // real (ausente/0/muito pequeno recusa). Tier FREE com expiry
                // ausente/0 vira LIFETIME (sentinel) — nunca concede 1 ano.
                long expiryTicks;
                if (!TryResolveExpiry(IsFreeTierName(result.SubscriptionName), result.ExpiryUtc, out expiryTicks)) {
                    State = LicenseState.NotActivated;
                    ExpiryUtc = null;
                    message = "Resposta inválida do servidor — tente novamente";
                    return false;
                }
                DateTime now = NormalizeUtc(nowProvider());
                LicenseCacheData data = new LicenseCacheData();
                data.Key = ""; // modo conta não guarda chave de ativação
                data.Hwid = hwid;
                data.ExpiryTicks = expiryTicks;
                data.LastContactTicks = now.Ticks;
                data.AuthMode = "account";
                data.Email = email;          // somente exibição
                data.SessionId = result.SessionId;
                data.SubscriptionName = result.SubscriptionName;
                data.SubscriptionLevel = result.SubscriptionLevel;
                store.Save(data);
                State = LicenseState.Active;
                ExpiryUtc = new DateTime(expiryTicks, DateTimeKind.Utc);
                message = isRegister ? "Conta criada com sucesso" : "Login realizado com sucesso";
                return true;
            }
            State = LicenseState.NotActivated;
            ExpiryUtc = null;
            message = string.IsNullOrEmpty(result.Message) ? (isRegister ? "Falha no cadastro" : "Falha no login") : result.Message;
            return false;
        }

        // Leitura da sessão de conta salva (somente exibição). O e-mail nunca é
        // usado em verificação; serve para a UI mostrar quem está logado. Não
        // faz rede: lê o cache local da mesma forma que Evaluate.
        public bool HasAccountSession {
            get {
                try {
                    LicenseCacheData cache = store.Load();
                    return cache != null &&
                           string.Equals(cache.AuthMode, "account", StringComparison.OrdinalIgnoreCase);
                } catch {
                    return false;
                }
            }
        }

        // E-mail da conta logada (somente exibição); string vazia quando não há
        // sessão de conta. Nunca participa de nenhuma verificação de licença.
        public string AccountEmail {
            get {
                try {
                    LicenseCacheData cache = store.Load();
                    if (cache != null &&
                        string.Equals(cache.AuthMode, "account", StringComparison.OrdinalIgnoreCase)) {
                        return string.IsNullOrEmpty(cache.Email) ? "" : cache.Email;
                    }
                } catch {
                }
                return "";
            }
        }

        // Logout: apaga o cache local e volta para NotActivated/Free. Não faz
        // rede; se a conta precisa ser revalidada, o usuário loga novamente.
        public void Logout() {
            try { store.Clear(); } catch { }
            State = LicenseState.NotActivated;
            ExpiryUtc = null;
        }

        // Relogin silencioso pela sessão salva (opcional, com rede). Em caso de
        // sessão inválida/revogada no servidor, o cache é apagado e o estado cai
        // para NotActivated (exige login de novo). Nunca bloqueia o app: a
        // reavaliação periódica continua local.
        public bool TryRefreshSession(out string message) {
            message = "";
            if (string.IsNullOrEmpty(LicenseConfig.OwnerId) || string.IsNullOrEmpty(LicenseConfig.AppName)) {
                State = LicenseState.NotConfigured;
                ExpiryUtc = null;
                message = NotConfiguredMessage;
                return false;
            }
            LicenseCacheData cache = store.Load();
            if (cache == null || !string.Equals(cache.AuthMode, "account", StringComparison.OrdinalIgnoreCase)) {
                State = LicenseState.NotActivated;
                ExpiryUtc = null;
                message = "Não há sessão de conta salva";
                return false;
            }
            string hwid = hwidProvider.GetHwid();
            if (!string.Equals(cache.Hwid, hwid, StringComparison.Ordinal)) {
                State = LicenseState.NotActivated;
                ExpiryUtc = null;
                try { store.Clear(); } catch { }
                message = "Sessão de conta vinculada a outro computador";
                return false;
            }
            if (string.IsNullOrEmpty(cache.SessionId)) {
                State = LicenseState.NotActivated;
                ExpiryUtc = null;
                message = "Sessão de conta inválida — faça login novamente";
                return false;
            }
            LicencaResult result = server.RefreshSession(cache.SessionId, hwid);
            if (result.NotConfigured) {
                State = LicenseState.NotConfigured;
                ExpiryUtc = null;
                message = NotConfiguredMessage;
                return false;
            }
            if (result.NetworkFault) {
                State = LicenseState.NetworkFault;
                ExpiryUtc = null;
                message = "Sem conexão com o servidor de licença. Verifique sua internet e tente novamente.";
                return false;
            }
            if (result.Success) {
                // Mesma regra de ativação/login: FREE com expiry ausente/0 vira
                // LIFETIME (sentinel); PAGA sem expiry real é fail-closed.
                long expiryTicks;
                if (!TryResolveExpiry(IsFreeTierName(result.SubscriptionName), result.ExpiryUtc, out expiryTicks)) {
                    // Fail-closed: resposta sem expiry real não renova nada.
                    State = LicenseState.NotActivated;
                    ExpiryUtc = null;
                    message = "Resposta inválida do servidor — tente novamente";
                    return false;
                }
                DateTime now = NormalizeUtc(nowProvider());
                cache.LastContactTicks = now.Ticks;
                cache.ExpiryTicks = expiryTicks;
                if (!string.IsNullOrEmpty(result.SessionId)) cache.SessionId = result.SessionId;
                // A revalidação também pode atualizar o nível/subscrição (ex. a
                // conta foi promovida a paga ou caiu para FREE no servidor).
                cache.SubscriptionName = result.SubscriptionName;
                cache.SubscriptionLevel = result.SubscriptionLevel;
                store.Save(cache);
                Evaluate();
                message = "Sessão renovada";
                return IsPremium;
            }
            // Sessão inválida/revogada: derruba para NotActivated e pede login.
            try { store.Clear(); } catch { }
            State = LicenseState.NotActivated;
            ExpiryUtc = null;
            message = string.IsNullOrEmpty(result.Message) ? "Sessão inválida — faça login novamente" : result.Message;
            return false;
        }

        // Reavalia localmente (sem rede, nunca bloqueia) e retorna se Premium
        // está vigente. Se a última ativação falhou por rede (NetworkFault),
        // apenas reavalia o cache existente dentro da janela de grace.
        public bool EnsureActive() {
            Evaluate();
            return IsPremium;
        }
    }

    // Marca a criação de UMA conta gratuita por máquina. A flag é persistida em
    // %AppData%\UOPilotNew\runtime\free-account.flag (fora da pasta do exe), de
    // modo que atualizações não a apagam. O objetivo é impedir que um mesmo
    // computador abra várias contas FREE consumindo o pacote de chaves gratuitas.
    public interface IFreeRegistrationStore {
        bool HasFreeRegistration();
        void MarkFreeRegistration();
    }

    public sealed class FreeRegistrationStore : IFreeRegistrationStore {
        readonly string path;

        public FreeRegistrationStore() : this(DefaultPath()) { }
        public FreeRegistrationStore(string path) { this.path = string.IsNullOrEmpty(path) ? DefaultPath() : path; }

        public static string DefaultPath() {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrEmpty(appData)) appData = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(appData, "UOPilotNew", "runtime", "free-account.flag");
        }

        public bool HasFreeRegistration() {
            try { return File.Exists(path); } catch { return false; }
        }

        public void MarkFreeRegistration() {
            try {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(path, "1");
            } catch {
                // Best-effort: falha não derruba o app.
            }
        }
    }
}
