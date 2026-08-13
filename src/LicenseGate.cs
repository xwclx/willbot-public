using System;

namespace UOPilotNew {
    public enum LicenseState { NotConfigured, NotActivated, Active, OfflineGrace, Expired, NetworkFault }

    // Máquina de estados da licença. O default é NotActivated/Free; Premium só é
    // concedido com chave válida, HWID compatível e assinatura vigente (Active
    // ou OfflineGrace dentro da janela). Nenhum estado bloqueia o uso Free.
    public sealed class LicenseGate {
        public const int GraceDays = 3;
        public const string NotConfiguredMessage = "Licença não configurada. Preencha o arquivo de configuração KeyAuth.";

        readonly ILicenseServer server;
        readonly IHwidProvider hwidProvider;
        readonly ILicenseStore store;
        readonly Func<DateTime> nowProvider;

        public LicenseGate()
            : this(new KeyAuthClient(), new DefaultHwidProvider(), new LicenseCache(), delegate { return DateTime.UtcNow; }) { }

        public LicenseGate(ILicenseServer server, IHwidProvider hwidProvider, ILicenseStore store, Func<DateTime> nowProvider) {
            this.server = server ?? new KeyAuthClient();
            this.hwidProvider = hwidProvider ?? new DefaultHwidProvider();
            this.store = store ?? new LicenseCache();
            // nowProvider é um "relógio" injetável; o contrato é retornar a hora
            // atual. O gate normaliza para UTC (ToUniversalTime quando Kind.Local)
            // para que a comparação com a expiração (sempre UTC, unix epoch da
            // KeyAuth) nunca dependa do fuso do sistema operacional.
            this.nowProvider = nowProvider ?? delegate { return DateTime.UtcNow; };
        }

        // Normaliza um valor de "agora" para UTC. DateTime compara por Ticks
        // ignorando Kind: comparar um DateTime.Now (Kind.Local) com uma expiração
        // UTC atrasaria a expiração em 3h num fuso UTC-3 (fail-open). Garantimos
        // aqui que toda comparação usa instantes UTC equivalentes.
        static DateTime NormalizeUtc(DateTime value) {
            if (value.Kind == DateTimeKind.Local) return value.ToUniversalTime();
            return value; // Utc ou Unspecified são tratados como UTC
        }

        public LicenseState State { get; private set; }
        public DateTime? ExpiryUtc { get; private set; }

        public bool IsPremium {
            get { return State == LicenseState.Active || State == LicenseState.OfflineGrace; }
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
                // success=true exige expiração presente. O expiry da KeyAuth é
                // unix epoch (UTC); interpretamos o valor como UTC pelo Ticks,
                // independente do Kind que o servidor tenha devolvido.
                if (!result.ExpiryUtc.HasValue) {
                    // Resposta "válida" sem expiry: falha fechada. NUNCA concede
                    // 1 ano (fail-open). Não salva cache, não concede Premium.
                    State = LicenseState.NotActivated;
                    ExpiryUtc = null;
                    message = "Resposta inválida do servidor — tente novamente";
                    return false;
                }
                DateTime now = NormalizeUtc(nowProvider());
                DateTime expiry = new DateTime(result.ExpiryUtc.Value.Ticks, DateTimeKind.Utc);
                LicenseCacheData data = new LicenseCacheData();
                data.Key = key;
                data.Hwid = hwid;
                data.ExpiryTicks = expiry.Ticks;
                data.LastContactTicks = now.Ticks;
                store.Save(data);
                State = LicenseState.Active;
                ExpiryUtc = expiry;
                message = "Licença ativada com sucesso";
                return true;
            }
            State = LicenseState.NotActivated;
            ExpiryUtc = null;
            message = string.IsNullOrEmpty(result.Message) ? "Falha na ativação da chave" : result.Message;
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
}
