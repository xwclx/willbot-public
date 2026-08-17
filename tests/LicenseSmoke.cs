using System;
using System.Collections.Generic;
using System.IO;
using UOPilotNew;

class LicenseSmoke {
    static void Need(bool ok, string message) { if (!ok) throw new Exception(message); }

    sealed class FakeServer : ILicenseServer {
        public bool Success = true;
        public bool NetworkFault;
        public DateTime? Expiry = DateTime.UtcNow.AddDays(30);
        public string Message = "ok";
        public string SessionId = "sess-default";
        // Default de subscrição PAGA para os testes legados continuarem
        // Premium; os casos de Free tier trocam explicitamente para FREE/0.
        public string SubscriptionName = "MENSAL";
        public int SubscriptionLevel = 2;
        public string ActivatedKey;
        public string ActivatedHwid;
        public string RegisteredEmail;
        public string RegisteredPassword;
        public string RegisteredKey;
        public string LoginEmail;
        public string LoginPassword;
        public string RefreshedSessionId;
        // Suporte ao PACOTE de chaves FREE (pool): UsedKeys são chaves já usadas
        // (Register devolve falha de chave), NetworkFaultAtCall>0 faz a N-ésima
        // chamada Register falhar por rede, RegisterCallCount conta as tentativas.
        public List<string> UsedKeys = new List<string>();
        public int NetworkFaultAtCall;
        public int RegisterCallCount;
        public string UsedKeyMessage = "Key already in use";
        public LicencaResult Activate(string key, string hwid) {
            ActivatedKey = key;
            ActivatedHwid = hwid;
            return MakeResult();
        }
        public LicencaResult Register(string email, string password, string licenseKey, string hwid) {
            RegisteredEmail = email;
            RegisteredPassword = password;
            RegisteredKey = licenseKey;
            RegisterCallCount++;
            if (NetworkFaultAtCall > 0 && RegisterCallCount == NetworkFaultAtCall) {
                LicencaResult nf = default(LicencaResult);
                nf.Success = false;
                nf.Message = "Falha de rede: tente novamente";
                nf.NetworkFault = true;
                return nf;
            }
            if (UsedKeys.Contains(licenseKey)) {
                LicencaResult used = default(LicencaResult);
                used.Success = false;
                used.Message = UsedKeyMessage;
                used.ExpiryUtc = Expiry;
                return used;
            }
            return MakeResult();
        }
        public LicencaResult Login(string email, string password, string hwid) {
            LoginEmail = email;
            LoginPassword = password;
            return MakeResult();
        }
        public LicencaResult RefreshSession(string sessionId, string hwid) {
            RefreshedSessionId = sessionId;
            return MakeResult();
        }
        // Forgot: simula o endpoint type=forgot. Os casos de teste controlam
        // ForgotSuccess/ForgotNetworkFault/ForgotMessage; ForgotEmail captura o
        // e-mail enviado (mesmo comportamento do cliente real, que não ecoa o
        // e-mail em mensagens).
        public bool ForgotSuccess = true;
        public bool ForgotNetworkFault;
        public string ForgotMessage = "Instruções de recuperação enviadas para o e-mail";
        public string ForgotEmail;
        public LicencaResult ForgotPassword(string email, string hwid) {
            ForgotEmail = email;
            LicencaResult r = default(LicencaResult);
            r.Success = ForgotSuccess;
            r.Message = ForgotMessage;
            r.NetworkFault = ForgotNetworkFault;
            return r;
        }
        // FetchGlobalVariable (canal de mensagens do dev): GlobalVariableSuccess
        // / GlobalVariableMessage configuram a resposta; GlobalVariableVarId
        // captura o varid pedido.
        public bool GlobalVariableSuccess = true;
        public string GlobalVariableMessage = "aviso de teste";
        public string GlobalVariableVarId;
        public LicencaResult FetchGlobalVariable(string varId) {
            GlobalVariableVarId = varId;
            LicencaResult r = default(LicencaResult);
            r.Success = GlobalVariableSuccess;
            r.Message = GlobalVariableMessage;
            return r;
        }
        // UpgradeAccount (upgrade do Premium na conta logada): captura a chave e
        // o username; devolve sucesso com a subscrição configurada.
        public bool UpgradeSuccess = true;
        public string UpgradeKey;
        public string UpgradeUsername;
        public string UpgradeSessionId;
        public LicencaResult UpgradeAccount(string sessionId, string username, string key, string hwid) {
            UpgradeSessionId = sessionId;
            UpgradeUsername = username;
            UpgradeKey = key;
            LicencaResult r = default(LicencaResult);
            r.Success = UpgradeSuccess;
            r.Message = UpgradeSuccess ? "Premium ativado" : "Chave inválida";
            r.ExpiryUtc = Expiry;
            r.SubscriptionName = SubscriptionName;
            r.SubscriptionLevel = SubscriptionLevel;
            return r;
        }
        LicencaResult MakeResult() {
            LicencaResult r = default(LicencaResult);
            r.Success = Success;
            r.Message = Message;
            r.ExpiryUtc = Expiry;
            r.NetworkFault = NetworkFault;
            r.SessionId = SessionId;
            r.SubscriptionName = SubscriptionName;
            r.SubscriptionLevel = SubscriptionLevel;
            return r;
        }
    }

    sealed class FakeHwid : IHwidProvider {
        public string Value = "hwid";
        public string GetHwid() { return Value; }
    }

    sealed class FakeStore : ILicenseStore {
        public LicenseCacheData Data;
        public LicenseCacheData Load() { return Data; }
        public void Save(LicenseCacheData data) { Data = data; }
        public void Clear() { Data = null; }
    }

    sealed class FakeClock {
        // Clock sempre em UTC: o gate deve comparar expiração (UTC) contra "agora"
        // UTC. Nunca DateTime.Now — isso introduziria dependência de fuso (fail-open
        // de ~3h em UTC-3). O caso de fuso abaixo prova a independência de Kind.
        public DateTime Value = DateTime.UtcNow;
        public DateTime Now() { return Value; }
    }

    static LicenseCacheData Cache(string hwid, DateTime expiry, DateTime lastContact, string key) {
        LicenseCacheData d = new LicenseCacheData();
        d.Key = key;
        d.Hwid = hwid;
        d.ExpiryTicks = expiry.Ticks;
        d.LastContactTicks = lastContact.Ticks;
        // Default de subscrição PAGA: os testes legados esperam Active=Premium.
        // Os casos de Free tier configuram "FREE"/0/ausente explicitamente.
        d.SubscriptionName = "MENSAL";
        d.SubscriptionLevel = 2;
        return d;
    }

    static LicenseCacheData AccountCache(string hwid, DateTime expiry, DateTime lastContact, string email, string sessionId) {
        LicenseCacheData d = new LicenseCacheData();
        d.Key = "";
        d.Hwid = hwid;
        d.ExpiryTicks = expiry.Ticks;
        d.LastContactTicks = lastContact.Ticks;
        d.AuthMode = "account";
        d.Email = email;
        d.SessionId = sessionId;
        d.SubscriptionName = "MENSAL";
        d.SubscriptionLevel = 2;
        return d;
    }

    static int Main(string[] args) {
        try {
            FakeServer server = new FakeServer();
            FakeHwid hwid = new FakeHwid();
            FakeStore store = new FakeStore();
            FakeClock clock = new FakeClock();
            DateTime t = DateTime.UtcNow;

            // 1) Config vazio -> NotConfigured, sem premium
            LicenseConfig.OwnerId = ""; LicenseConfig.AppName = ""; LicenseConfig.AppVersion = ""; LicenseConfig.FreeKey = ""; LicenseConfig.FreeKeys = "";
            LicenseGate gate = new LicenseGate(server, hwid, store, clock.Now);
            Need(gate.Evaluate() == LicenseState.NotConfigured, "config vazio deveria ser NotConfigured");
            Need(!gate.IsPremium, "config vazio nao concede premium");
            string msg;
            Need(!gate.TryActivate("QUALQUER", out msg), "config vazio nao deveria ativar");
            Need(gate.State == LicenseState.NotConfigured, "TryActivate com config vazio mantem NotConfigured");
            Console.WriteLine("[OK] config vazio -> NotConfigured, sem premium");

            // Config presente para o restante
            LicenseConfig.OwnerId = "owner"; LicenseConfig.AppName = "app"; LicenseConfig.FreeKey = "FREE-KEY";

            // 2) Chave valida -> Active, premium, cache salvo
            server.Success = true; server.NetworkFault = false;
            server.Expiry = t.AddDays(30); server.Message = "ok";
            hwid.Value = "hwid1"; store.Data = null; clock.Value = t;
            Need(gate.TryActivate("KEY-1", out msg), "chave valida deveria ativar: " + msg);
            Need(gate.State == LicenseState.Active && gate.IsPremium, "chave valida -> Active/premium");
            Need(store.Data != null && store.Data.Hwid == "hwid1", "cache salvo com hwid");
            Need(server.ActivatedKey == "KEY-1" && server.ActivatedHwid == "hwid1", "server recebeu key/hwid");
            Console.WriteLine("[OK] chave valida -> Active, premium, cache salvo");

            // 3) Chave invalida -> NotActivated, sem premium
            server.Success = false; server.NetworkFault = false; server.Message = "Invalid license";
            store.Data = null;
            Need(!gate.TryActivate("KEY-RUIM", out msg), "chave invalida nao deveria ativar");
            Need(gate.State == LicenseState.NotActivated && !gate.IsPremium, "chave invalida -> NotActivated, sem premium");
            Need(store.Data == null, "chave invalida nao salva cache");
            Console.WriteLine("[OK] chave invalida -> NotActivated, sem premium");

            // 4) Expiry futuro -> Active
            store.Data = Cache("hwid1", t.AddDays(10), t, "K");
            hwid.Value = "hwid1"; clock.Value = t;
            Need(gate.Evaluate() == LicenseState.Active && gate.IsPremium, "expiry futuro -> Active/premium");
            Console.WriteLine("[OK] expiry futuro -> Active");

            // 5) Expiry passado alem do grace -> Expired
            store.Data = Cache("hwid1", t.AddDays(-5), t.AddDays(-10), "K");
            clock.Value = t;
            Need(gate.Evaluate() == LicenseState.Expired && !gate.IsPremium, "expiry vencido alem do grace -> Expired");
            Console.WriteLine("[OK] expiry vencido alem do grace -> Expired");

            // 6) Expiry passado dentro do grace -> OfflineGrace (premium mantido)
            store.Data = Cache("hwid1", t.AddDays(-1), t.AddDays(-2), "K");
            clock.Value = t;
            Need(gate.Evaluate() == LicenseState.OfflineGrace && gate.IsPremium, "expiry vencido dentro do grace -> OfflineGrace/premium");
            Console.WriteLine("[OK] expiry vencido dentro do grace -> OfflineGrace (premium mantido)");

            // 7) HWID mismatch -> NotActivated
            store.Data = Cache("hwid-A", t.AddDays(10), t, "K");
            hwid.Value = "hwid-B"; clock.Value = t;
            Need(gate.Evaluate() == LicenseState.NotActivated && !gate.IsPremium, "hwid diferente -> NotActivated");
            Console.WriteLine("[OK] hwid mismatch -> NotActivated");

            // 8) Rede falhou -> NetworkFault, sem cache, sem premium
            server.Success = false; server.NetworkFault = true; server.Message = "";
            store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
            Need(!gate.TryActivate("KEY-2", out msg), "rede falhou nao deveria ativar");
            Need(gate.State == LicenseState.NetworkFault && !gate.IsPremium, "rede falhou -> NetworkFault, sem premium");
            Need(store.Data == null, "rede falhou nao salva cache");
            Console.WriteLine("[OK] rede falhou -> NetworkFault, sem cache, sem premium");

            // 9) Clock rollback -> Expired (fail-closed; mensagem enganosa evitada)
            store.Data = Cache("hwid1", t.AddDays(10), t.AddHours(2), "K");
            hwid.Value = "hwid1"; clock.Value = t;
            Need(gate.Evaluate() == LicenseState.Expired && !gate.IsPremium, "clock rollback -> Expired");
            Console.WriteLine("[OK] clock rollback -> Expired (fail-closed)");

            // 10) Persistencia do cache em disco (LicenseCache real)
            string tmpDir = Path.Combine(Path.GetTempPath(), "uopilotnew-license-" + Guid.NewGuid().ToString("N"));
            string tmpFile = Path.Combine(tmpDir, "license.json");
            LicenseCache real = new LicenseCache(tmpFile);
            LicenseCacheData saved = Cache("hwid-disk", t.AddDays(7), t, "KEY-DISK");
            real.Save(saved);
            LicenseCacheData loaded = real.Load();
            Need(loaded != null && loaded.Hwid == "hwid-disk" &&
                 loaded.ExpiryTicks == saved.ExpiryTicks && loaded.LastContactTicks == saved.LastContactTicks,
                 "roundtrip do cache em disco");
            File.WriteAllText(tmpFile, "{corrompido");
            Need(real.Load() == null, "cache corrompido carrega null");
            try { Directory.Delete(tmpDir, true); } catch { }
            Console.WriteLine("[OK] cache em disco: roundtrip + arquivo corrompido -> null");

            // 11) KeyAuthPlanProvider: Free quando NotActivated, Premium quando Active
            LicenseConfig.OwnerId = "owner"; LicenseConfig.AppName = "app"; LicenseConfig.FreeKey = "FREE-KEY";
            server.Success = true; server.NetworkFault = false;
            server.Expiry = t.AddDays(30); server.Message = "ok";
            hwid.Value = "hwid1"; store.Data = null; clock.Value = t;
            {
                LicenseGate gateFree = new LicenseGate(server, hwid, store, clock.Now);
                gateFree.Evaluate();
                Need(gateFree.State == LicenseState.NotActivated && !gateFree.IsPremium, "gate sem cache -> NotActivated");
                KeyAuthPlanProvider providerFree = new KeyAuthPlanProvider(gateFree);
                Need(providerFree.Edition == Edition.Free, "KeyAuthPlanProvider deve ser Free quando gate NotActivated");
                Need(gateFree.TryActivate("KEY-PROV", out msg), "chave valida deveria ativar para testar provider: " + msg);
                KeyAuthPlanProvider providerPremium = new KeyAuthPlanProvider(gateFree);
                Need(gateFree.State == LicenseState.Active && gateFree.IsPremium, "gate apos ativacao -> Active");
                Need(providerPremium.Edition == Edition.Premium, "KeyAuthPlanProvider deve ser Premium quando gate Active");
                Need(providerPremium.Gate != null && ReferenceEquals(providerPremium.Gate, gateFree), "provider deve expor o mesmo gate");
                providerPremium.Refresh();
                Need(providerPremium.Edition == Edition.Premium, "refresh mantem Premium ativo");
                // Config vazio no construtor do provider default -> Free
                LicenseConfig.OwnerId = ""; LicenseConfig.AppName = ""; LicenseConfig.FreeKey = "";
                KeyAuthPlanProvider providerDefault = new KeyAuthPlanProvider();
                Need(providerDefault.Edition == Edition.Free, "provider default sem config deve ser Free");
                Console.WriteLine("[OK] KeyAuthPlanProvider: NotActivated->Free, Active->Premium, default sem config->Free");
            }

            // 12) Fuso: o gate não pode depender de DateTimeKind. Mesma true-time
            // expressa como UTC e como hora local (Kind.Local) deve produzir o
            // mesmo estado. Um gate ingênuo que compara Ticks brutos sem normalizar
            // para UTC atrasaria/adiantaria a expiração conforme o fuso (fail-open).
            LicenseConfig.OwnerId = "owner"; LicenseConfig.AppName = "app"; LicenseConfig.FreeKey = "FREE-KEY";
            hwid.Value = "hwid1";
            {
                DateTime trueTime = t.AddDays(1);
                TimeSpan localOffset = TimeZoneInfo.Local.GetUtcOffset(trueTime);
                DateTime localTime = new DateTime(trueTime.Ticks + localOffset.Ticks, DateTimeKind.Local);
                store.Data = Cache("hwid1", trueTime.AddDays(10), trueTime, "K");
                LicenseGate gateUtc = new LicenseGate(server, hwid, store, delegate { return trueTime; });
                Need(gateUtc.Evaluate() == LicenseState.Active && gateUtc.IsPremium, "fuso: clock UTC -> Active");
                LicenseGate gateLocal = new LicenseGate(server, hwid, store, delegate { return localTime; });
                Need(gateLocal.Evaluate() == LicenseState.Active && gateLocal.IsPremium,
                     "fuso: clock local com mesma true-time deve ser Active (sem dependencia de Kind)");
                // Expiração já vencida: também não pode depender de Kind.
                store.Data = Cache("hwid1", trueTime.AddDays(-10), trueTime.AddDays(-11), "K");
                LicenseGate gateUtcExpired = new LicenseGate(server, hwid, store, delegate { return trueTime; });
                LicenseGate gateLocalExpired = new LicenseGate(server, hwid, store, delegate { return localTime; });
                Need(gateUtcExpired.Evaluate() == LicenseState.Expired, "fuso: clock UTC vencido -> Expired");
                Need(gateLocalExpired.Evaluate() == LicenseState.Expired, "fuso: clock local vencido -> Expired");
                Console.WriteLine("[OK] fuso: clock local vs UTC com mesma true-time nao muda o estado");
            }

            // 13) Reavaliação periódica com nowProvider avançado: o gate reavalia o
            // cache a cada Refresh/EnsureActive. Expirar/revogar durante a sessão
            // deve derrubar Premium (e renovação externa do cache deve devolvê-lo).
            {
                server.Success = true; server.NetworkFault = false; server.Message = "ok";
                store.Data = null; clock.Value = t;
                LicenseGate gatePeriodic = new LicenseGate(server, hwid, store, clock.Now);
                Need(gatePeriodic.TryActivate("KEY-PERIOD", out msg), "ativacao para teste periodico: " + msg);
                Need(gatePeriodic.Evaluate() == LicenseState.Active && gatePeriodic.IsPremium, "periodico: ativa -> Active");
                KeyAuthPlanProvider providerPeriodic = new KeyAuthPlanProvider(gatePeriodic);
                Need(providerPeriodic.Edition == Edition.Premium, "periodico: provider Premium apos ativacao");
                // Relógio avança além do grace -> reavaliação derruba Premium.
                clock.Value = t.AddDays(35);
                providerPeriodic.Refresh();
                Need(gatePeriodic.State == LicenseState.Expired && !gatePeriodic.IsPremium, "periodico: apos 35 dias -> Expired");
                Need(providerPeriodic.Edition == Edition.Free, "periodico: Edition deve cair para Free apos expirar");
                // Renovação externa salvou cache com novo expiry -> Refresh devolve Premium.
                clock.Value = t.AddDays(35);
                store.Data = Cache("hwid1", t.AddDays(70), t.AddDays(35), "K");
                providerPeriodic.Refresh();
                Need(gatePeriodic.State == LicenseState.Active && gatePeriodic.IsPremium, "periodico: cache renovado -> Active");
                Need(providerPeriodic.Edition == Edition.Premium, "periodico: Edition deve voltar a Premium apos renovacao");
                Console.WriteLine("[OK] reavaliacao periodica: Premium->Free na expiracao, Free->Premium na renovacao");
            }

            // 14) Expiry-null fail-closed: success=true sem ExpiryUtc NUNCA concede
            // Premium nem salva cache (Blocker 3 — removeram o AddYears(1)).
            {
                server.Success = true; server.NetworkFault = false; server.Message = "ok"; server.Expiry = null;
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                Need(!gate.TryActivate("KEY-NOEXPIRY", out msg), "success sem expiry nao deveria ativar");
                Need(gate.State == LicenseState.NotActivated && !gate.IsPremium, "success sem expiry -> NotActivated/sem premium");
                Need(store.Data == null, "success sem expiry nao salva cache");
                Need(msg.IndexOf("inválida", StringComparison.OrdinalIgnoreCase) >= 0, "mensagem de expiry-null: '" + msg + "'");
                Console.WriteLine("[OK] expiry-null fail-closed: sem cache, sem Premium, sem AddYears(1)");
            }

            // 15) Register com sucesso -> Active/Premium, cache account salvo
            {
                server.Success = true; server.NetworkFault = false; server.Message = "ok";
                server.Expiry = t.AddDays(30); server.SessionId = "sess-1";
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                Need(gate.TryRegister("user@example.com", "senha", "KEY-NEW", out msg), "registro valido deveria criar conta: " + msg);
                Need(msg == "Conta criada com sucesso", "mensagem de registro: '" + msg + "'");
                Need(gate.State == LicenseState.Active && gate.IsPremium, "registro valido -> Active/premium");
                Need(store.Data != null && store.Data.AuthMode == "account", "cache apos registro com AuthMode=account");
                Need(store.Data.SessionId == "sess-1", "cache apos registro guarda SessionId");
                Need(store.Data.Email == "user@example.com", "cache apos registro guarda Email (exibicao)");
                Need(store.Data.Key == "", "modo conta nao guarda chave de ativacao");
                Need(server.RegisteredEmail == "user@example.com" && server.RegisteredKey == "KEY-NEW",
                     "server recebeu email/chave no register");
                Need(!string.IsNullOrEmpty(server.RegisteredPassword), "server recebeu senha para validar no register");
                Need(gate.IsPremium && gate.Evaluate() == LicenseState.Active, "reavaliacao local mantem premium apos registro");
                Console.WriteLine("[OK] register valido -> Active, premium, cache AuthMode=account salvo");
            }

            // 16) Login com sucesso -> Active, Premium
            {
                server.Success = true; server.NetworkFault = false; server.Message = "ok";
                server.Expiry = t.AddDays(30); server.SessionId = "sess-2";
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                Need(gate.TryLogin("user@example.com", "senha", out msg), "login valido deveria funcionar: " + msg);
                Need(msg == "Login realizado com sucesso", "mensagem de login: '" + msg + "'");
                Need(gate.State == LicenseState.Active && gate.IsPremium, "login valido -> Active/premium");
                Need(store.Data != null && store.Data.AuthMode == "account", "cache apos login com AuthMode=account");
                Need(store.Data.SessionId == "sess-2", "cache apos login guarda SessionId");
                Need(server.LoginEmail == "user@example.com", "server recebeu email no login");
                Console.WriteLine("[OK] login valido -> Active, premium, cache account salvo");
            }

            // 16b) HasAccountSession/AccountEmail: indicador de sessão de conta
            // usado pela UI (label/tooltip/menu Sair da conta).
            {
                Need(gate.HasAccountSession, "HasAccountSession deveria ser true após login");
                Need(gate.AccountEmail == "user@example.com", "AccountEmail deveria refletir o e-mail logado: '" + gate.AccountEmail + "'");
                Console.WriteLine("[OK] HasAccountSession/AccountEmail expõem a sessão de conta logada");
            }

            // 17) Login com senha errada -> mensagem, sem Premium, sem cache.
            // O FakeServer devolve a mensagem já traduzida pelo KeyAuthClient
            // (em produção o cliente traduz antes do gate ver a mensagem).
            {
                server.Success = false; server.NetworkFault = false; server.Message = "E-mail ou senha incorretos"; server.Expiry = null;
                store.Data = null; hwid.Value = "hwid1";
                Need(!gate.TryLogin("user@example.com", "errada", out msg), "login com senha errada nao deveria funcionar");
                Need(gate.State == LicenseState.NotActivated && !gate.IsPremium, "senha errada -> NotActivated/sem premium");
                Need(store.Data == null, "senha errada nao salva cache");
                Need(msg.IndexOf("E-mail ou senha incorretos", StringComparison.OrdinalIgnoreCase) >= 0,
                     "mensagem de senha errada deveria ser PT-BR: '" + msg + "'");
                Console.WriteLine("[OK] login senha errada -> mensagem, sem premium, sem cache");
            }

            // 18) Register com chave inválida -> mensagem, sem Premium
            {
                server.Success = false; server.NetworkFault = false; server.Message = "Chave inválida"; server.Expiry = null;
                store.Data = null; hwid.Value = "hwid1";
                Need(!gate.TryRegister("user@example.com", "senha", "KEY-RUIM", out msg), "register com chave invalida nao deveria funcionar");
                Need(gate.State == LicenseState.NotActivated && !gate.IsPremium, "chave invalida no register -> NotActivated/sem premium");
                Need(store.Data == null, "register invalido nao salva cache");
                Need(msg.IndexOf("Chave inválida", StringComparison.OrdinalIgnoreCase) >= 0,
                     "mensagem de chave invalida no register: '" + msg + "'");
                Console.WriteLine("[OK] register chave invalida -> mensagem, sem premium, sem cache");
            }

            // 19) Cache account com HWID mismatch -> NotActivated
            {
                store.Data = AccountCache("hwid-A", t.AddDays(10), t, "user@example.com", "sess-1");
                hwid.Value = "hwid-B"; clock.Value = t;
                Need(gate.Evaluate() == LicenseState.NotActivated && !gate.IsPremium,
                     "cache account com hwid diferente -> NotActivated");
                Console.WriteLine("[OK] cache account hwid mismatch -> NotActivated");
            }

            // 20) Cache account expirado sem grace -> Expired
            {
                store.Data = AccountCache("hwid1", t.AddDays(-5), t.AddDays(-10), "user@example.com", "sess-1");
                hwid.Value = "hwid1"; clock.Value = t;
                Need(gate.Evaluate() == LicenseState.Expired && !gate.IsPremium,
                     "cache account vencido sem grace -> Expired");
                Console.WriteLine("[OK] cache account expirado sem grace -> Expired");
            }

            // 21) Logout -> cache removido, Free
            {
                store.Data = AccountCache("hwid1", t.AddDays(10), t, "user@example.com", "sess-1");
                hwid.Value = "hwid1"; clock.Value = t;
                gate.Evaluate();
                Need(gate.State == LicenseState.Active && gate.IsPremium, "cache account valido antes do logout -> Active");
                gate.Logout();
                Need(store.Data == null, "logout apaga cache");
                Need(gate.State == LicenseState.NotActivated && !gate.IsPremium, "logout -> NotActivated/sem premium");
                Need(!gate.HasAccountSession && gate.AccountEmail == "", "logout limpa indicador de sessão de conta");
                Console.WriteLine("[OK] logout -> cache removido, Free");
            }

            // 22) Retrocompatibilidade: cache antigo (sem AuthMode) continua valido como key
            {
                string retroDir = Path.Combine(Path.GetTempPath(), "uopilotnew-license-retro-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(retroDir);
                try {
                    string retroFile = Path.Combine(retroDir, "license.json");
                    LicenseCache retroCache = new LicenseCache(retroFile);
                    File.WriteAllText(retroFile,
                        "{\"key\":\"K\",\"hwid\":\"hwid1\",\"expiryTicks\":" + t.AddDays(10).Ticks.ToString() +
                        ",\"lastContactTicks\":" + t.Ticks.ToString() + "}");
                    LicenseCacheData retro = retroCache.Load();
                    Need(retro != null && retro.AuthMode == "key", "cache antigo sem authMode -> AuthMode=key");
                    Need(retro.Hwid == "hwid1" && retro.Key == "K", "cache antigo carrega hwid/key");
                    // Roundtrip de cache account em disco preserva os campos novos.
                    retroCache.Save(AccountCache("hwid1", t.AddDays(10), t, "user@example.com", "sess-x"));
                    LicenseCacheData acc2 = retroCache.Load();
                    Need(acc2 != null && acc2.AuthMode == "account" && acc2.Email == "user@example.com" &&
                         acc2.SessionId == "sess-x", "roundtrip account preserva AuthMode/Email/SessionId");
                    // Cache antigo avaliado pelo gate continua Premium como chave.
                    store.Data = Cache("hwid1", t.AddDays(10), t, "K");
                    hwid.Value = "hwid1"; clock.Value = t;
                    Need(gate.Evaluate() == LicenseState.Active && gate.IsPremium,
                         "cache antigo (sem AuthMode) avaliado como key -> Active/premium");
                } finally {
                    try { Directory.Delete(retroDir, true); } catch { }
                }
                Console.WriteLine("[OK] retrocompatibilidade: cache antigo -> key; roundtrip account -> AuthMode/Email/SessionId");
            }

            // 23) Relogin pela sessão salva: sessão válida renova; inválida derruba
            {
                // Sessão válida: renova lastContact/expiry e mantém Premium.
                server.Success = true; server.NetworkFault = false; server.Message = "ok";
                server.Expiry = t.AddDays(30); server.SessionId = "sess-new";
                store.Data = AccountCache("hwid1", t.AddDays(10), t, "user@example.com", "sess-old");
                hwid.Value = "hwid1"; clock.Value = t;
                Need(gate.TryRefreshSession(out msg), "sessao valida deveria renovar: " + msg);
                Need(gate.State == LicenseState.Active && gate.IsPremium, "sessao renovada -> Active/premium");
                Need(store.Data != null && store.Data.SessionId == "sess-new", "sessao renovada atualiza SessionId");
                Need(server.RefreshedSessionId == "sess-old", "server recebeu a sessao salva");
                // Sessão inválida: derruba para NotActivated e apaga cache.
                server.Success = false; server.NetworkFault = false; server.Message = "Invalid session"; server.Expiry = null;
                store.Data = AccountCache("hwid1", t.AddDays(10), t, "user@example.com", "sess-old");
                hwid.Value = "hwid1"; clock.Value = t;
                gate.Evaluate();
                Need(gate.State == LicenseState.Active, "antes do refresh invalido, cache account valido -> Active");
                Need(!gate.TryRefreshSession(out msg), "sessao invalida nao deveria renovar");
                Need(gate.State == LicenseState.NotActivated && !gate.IsPremium, "sessao invalida -> NotActivated");
                Need(store.Data == null, "sessao invalida apaga cache");
                Console.WriteLine("[OK] relogin por sessao: valida renova, invalida -> NotActivated sem cache");
            }

            // 24) Tradução PT-BR do KeyAuthClient: o FakeServer entrega ao gate
            // mensagens já traduzidas, mas a tradução em si vive no cliente.
            // Verificamos por reflexão (método privado estático) sem rede.
            {
                System.Reflection.MethodInfo tr = typeof(KeyAuthClient).GetMethod(
                    "TranslateAuthMessage",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                Need(tr != null, "TranslateAuthMessage deveria existir no KeyAuthClient");
                string trPass = (string)tr.Invoke(null, new object[] { "Invalid password", true });
                Need(trPass == "E-mail ou senha incorretos", "traducao Invalid password: '" + trPass + "'");
                string trUser = (string)tr.Invoke(null, new object[] { "user does not exist", true });
                Need(trUser == "E-mail ou senha incorretos", "traducao user does not exist: '" + trUser + "'");
                string trKey = (string)tr.Invoke(null, new object[] { "Invalid license key", false });
                Need(trKey == "Chave inválida", "traducao Invalid license key: '" + trKey + "'");
                string trSess = (string)tr.Invoke(null, new object[] { "invalid session", true });
                Need(trSess == "Sessão expirada — faça login novamente", "traducao invalid session: '" + trSess + "'");
                string trEmpty = (string)tr.Invoke(null, new object[] { "", true });
                Need(trEmpty == "Falha no login", "traducao mensagem vazia login: '" + trEmpty + "'");
                Console.WriteLine("[OK] KeyAuthClient traduz PT-BR: senha incorreta, usuario inexistente, chave invalida, sessao, vazia");
            }

            // 25) NUNCA vazar senha: nenhuma mensagem do fluxo de conta pode
            // conter a senha digitada (fail-safe adicional para o requisito).
            {
                server.Success = false; server.NetworkFault = false; server.Message = "E-mail ou senha incorretos"; server.Expiry = null;
                store.Data = null; hwid.Value = "hwid1";
                gate.TryLogin("user@example.com", "minhasenha-secreta-123", out msg);
                Need(msg.IndexOf("minhasenha-secreta-123", StringComparison.OrdinalIgnoreCase) < 0,
                     "senha nao pode aparecer em mensagem de login: '" + msg + "'");
                gate.TryRegister("user2@example.com", "outrasenha-secreta-456", "KEY-X", out msg);
                Need(msg.IndexOf("outrasenha-secreta-456", StringComparison.OrdinalIgnoreCase) < 0,
                     "senha nao pode aparecer em mensagem de register: '" + msg + "'");
                Console.WriteLine("[OK] senha nunca vaza em mensagens de login/register");
            }

            // 26) Subscrição FREE por login: autenticado mas Edition Free.
            {
                LicenseConfig.OwnerId = "owner"; LicenseConfig.AppName = "app"; LicenseConfig.FreeKey = "FREE-KEY";
                server.Success = true; server.NetworkFault = false; server.Message = "ok";
                server.Expiry = t.AddDays(30); server.SessionId = "sess-free";
                server.SubscriptionName = "FREE"; server.SubscriptionLevel = 0;
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                Need(gate.TryLogin("free@example.com", "senha", out msg), "login FREE deveria autenticar: " + msg);
                Need(gate.IsAuthenticated, "conta FREE autenticada -> IsAuthenticated true");
                Need(gate.CurrentEdition == Edition.Free, "conta FREE autenticada -> Edition Free");
                Need(gate.IsFreeTier, "conta FREE autenticada -> IsFreeTier true");
                Need(!gate.IsPremium, "conta FREE autenticada -> sem premium");
                Console.WriteLine("[OK] subscricao FREE -> autenticado, Edition Free, sem premium");
            }

            // 27) Subscrição MENSAL por login: autenticado E Premium.
            {
                server.Success = true; server.NetworkFault = false; server.Message = "ok";
                server.Expiry = t.AddDays(30); server.SessionId = "sess-pay";
                server.SubscriptionName = "MENSAL"; server.SubscriptionLevel = 2;
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                Need(gate.TryLogin("pay@example.com", "senha", out msg), "login pago deveria autenticar: " + msg);
                Need(gate.IsAuthenticated && gate.CurrentEdition == Edition.Premium, "MENSAL -> autenticado e Premium");
                Console.WriteLine("[OK] subscricao MENSAL -> autenticado, Edition Premium");
            }

            // 28) Chave FREE por ativação: ativada e autenticada, porém Edition Free.
            {
                server.Success = true; server.NetworkFault = false; server.Message = "ok";
                server.Expiry = t.AddDays(30);
                server.SubscriptionName = "FREE"; server.SubscriptionLevel = 0;
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                Need(gate.TryActivate("FREE-KEY-X", out msg), "chave FREE deveria ativar: " + msg);
                Need(gate.IsAuthenticated && gate.CurrentEdition == Edition.Free,
                     "chave FREE por ativacao -> autenticado, Edition Free");
                Console.WriteLine("[OK] chave FREE por ativacao -> Edition Free autenticado");
            }

            // 29) Nome/subscrição ausente -> Free (fail-safe): cache válido porém
            // sem nome de subscrição nunca vira Premium (a API não devolve
            // "level"; a decisão é pelo NOME — ver Blocker B2).
            {
                store.Data = Cache("hwid1", t.AddDays(30), t, "K");
                store.Data.SubscriptionName = "";
                store.Data.SubscriptionLevel = 0;
                hwid.Value = "hwid1"; clock.Value = t;
                gate.Evaluate();
                Need(gate.IsAuthenticated, "nome ausente com cache valido -> autenticado");
                Need(gate.CurrentEdition == Edition.Free, "nome ausente -> Edition Free (fail-safe)");
                Console.WriteLine("[OK] nome de subscricao ausente -> Free fail-safe (nunca Premium)");
            }

            // 30) Conta FREE expirada -> sem acesso (fail-closed).
            {
                store.Data = AccountCache("hwid1", t.AddDays(-5), t.AddDays(-10), "expired@example.com", "sess-x");
                store.Data.SubscriptionName = "FREE"; store.Data.SubscriptionLevel = 0;
                hwid.Value = "hwid1"; clock.Value = t;
                Need(gate.Evaluate() == LicenseState.Expired, "conta expirada -> Expired");
                Need(!gate.IsAuthenticated, "conta expirada -> nao autenticado");
                Need(gate.CurrentEdition == Edition.Free, "conta expirada -> Edition Free");
                Console.WriteLine("[OK] conta expirada -> sem acesso (fail-closed)");
            }

            // 31) Register sem FreeKey/FreeKeys configurada -> bloqueado com
            // mensagem clara, sem chamar o servidor nem salvar cache.
            {
                LicenseConfig.FreeKey = "";
                LicenseConfig.FreeKeys = "";
                server.Success = true; server.NetworkFault = false; server.Message = "ok";
                server.Expiry = t.AddDays(30); server.SessionId = "sess-reg";
                server.SubscriptionName = "FREE"; server.SubscriptionLevel = 0;
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                Need(!gate.TryRegister("reg@example.com", "senha", "", out msg),
                     "register sem FreeKey configurada nao deveria funcionar");
                Need(msg.IndexOf("Chave gratuita não configurada", StringComparison.OrdinalIgnoreCase) >= 0,
                     "mensagem de register sem FreeKey: '" + msg + "'");
                Need(store.Data == null, "register sem FreeKey nao salva cache");
                Console.WriteLine("[OK] register sem FreeKey configurada -> mensagem de bloqueio, sem cache");
                LicenseConfig.FreeKey = "FREE-KEY";
                LicenseConfig.FreeKeys = "FREE-KEY";
            }

            // 32) Parse real do KeyAuthClient: info.subscriptions preenche
            // SubscriptionName/Level; múltiplas pega a primeira; ausente vira
            // vazio/nível 0 (fail-safe Free).
            {
                System.Reflection.MethodInfo parse = typeof(KeyAuthClient).GetMethod(
                    "ParseAuthResponse",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                Need(parse != null, "ParseAuthResponse deveria existir no KeyAuthClient");
                string body = "{\"success\":true,\"message\":\"ok\",\"info\":{\"username\":\"u\",\"subscriptions\":[{\"name\":\"MENSAL\",\"subscription\":\"MENSAL\",\"expiry\":\"9999999999\",\"level\":2}],\"ip\":\"1.2.3.4\"},\"sessionid\":\"s1\"}";
                LicencaResult parsed = (LicencaResult)parse.Invoke(null, new object[] { body, true });
                Need(parsed.Success && parsed.SubscriptionName == "MENSAL" && parsed.SubscriptionLevel == 2,
                     "parse de subscription MENSAL: '" + parsed.SubscriptionName + "' nivel " + parsed.SubscriptionLevel);
                string bodyMulti = "{\"success\":true,\"message\":\"ok\",\"info\":{\"subscriptions\":[{\"name\":\"FREE\",\"subscription\":\"FREE\",\"expiry\":\"1\",\"level\":0},{\"name\":\"MENSAL\",\"subscription\":\"MENSAL\",\"expiry\":\"2\",\"level\":2}]},\"sessionid\":\"s2\"}";
                LicencaResult parsedMulti = (LicencaResult)parse.Invoke(null, new object[] { bodyMulti, true });
                Need(parsedMulti.SubscriptionName == "FREE" && parsedMulti.SubscriptionLevel == 0,
                     "multiplas assinaturas deveriam pegar a primeira: '" + parsedMulti.SubscriptionName + "' nivel " + parsedMulti.SubscriptionLevel);
                string bodyNone = "{\"success\":true,\"message\":\"ok\"}";
                LicencaResult parsedNone = (LicencaResult)parse.Invoke(null, new object[] { bodyNone, true });
                Need(parsedNone.SubscriptionName.Length == 0 && parsedNone.SubscriptionLevel == 0,
                     "sem subscriptions -> vazio/nivel 0 (fail-safe)");
                Console.WriteLine("[OK] KeyAuthClient parse subscriptions: MENSAL, multiplas->primeira, ausente->vazio");
            }

            // 33) B1: expiry como STRING entre aspas ("expiry":"1750000000") e
            // como número puro (expiry:1750000000) devem produzir a MESMA data
            // UTC. Antes do fix o parse só aceitava número e ExpiryUtc virava
            // null com a resposta real da KeyAuth (login recusado).
            {
                System.Reflection.MethodInfo findExpiry = typeof(KeyAuthClient).GetMethod(
                    "FindExpiryUtc",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                Need(findExpiry != null, "FindExpiryUtc deveria existir no KeyAuthClient");
                DateTime? fromString = (DateTime?)findExpiry.Invoke(null, new object[] { "{\"success\":true,\"expiry\":\"1750000000\"}" });
                DateTime? fromNumber = (DateTime?)findExpiry.Invoke(null, new object[] { "{\"success\":true,\"expiry\":1750000000}" });
                Need(fromString.HasValue, "expiry string \"1750000000\" não foi parseado");
                Need(fromNumber.HasValue, "expiry número 1750000000 não foi parseado");
                Need(fromString.Value == fromNumber.Value, "expiry string e número deveriam gerar a mesma data");
                Need(fromString.Value.Kind == DateTimeKind.Utc, "expiry deveria ser DateTime UTC");
                Console.WriteLine("[OK] B1: expiry string e número -> mesma data UTC");
            }

            // 34) B2: tier pelo NOME da subscrição. A API não devolve "level":
            // MENSAL/PREMIUM = Premium mesmo com level ausente (0). FREE
            // (ignorando caixa/trim) = Free. Nome vazio = Free (fail-safe).
            {
                server.Success = true; server.NetworkFault = false; server.Message = "ok";
                server.Expiry = t.AddDays(30); server.SessionId = "sess-tier";
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                // MENSAL com level ausente (0) -> Premium (prova que o NOME manda)
                server.SubscriptionName = "MENSAL"; server.SubscriptionLevel = 0;
                Need(gate.TryLogin("pay@example.com", "senha", out msg), "login MENSAL level-ausente deveria autenticar: " + msg);
                Need(gate.IsAuthenticated && gate.CurrentEdition == Edition.Premium, "MENSAL com level ausente -> Premium (nome manda)");
                // PREMIUM -> Premium
                store.Data = null; server.SubscriptionName = "PREMIUM"; server.SubscriptionLevel = 0;
                Need(gate.TryLogin("premium@example.com", "senha", out msg), "login PREMIUM deveria autenticar: " + msg);
                Need(gate.IsAuthenticated && gate.CurrentEdition == Edition.Premium, "PREMIUM -> Premium");
                // FREE -> Free (mesmo com level alto)
                store.Data = null; server.SubscriptionName = "FREE"; server.SubscriptionLevel = 2;
                Need(gate.TryLogin("free@example.com", "senha", out msg), "login FREE deveria autenticar: " + msg);
                Need(gate.IsAuthenticated && gate.CurrentEdition == Edition.Free, "FREE -> Edition Free");
                // nome com caixa/trim variados -> Free
                store.Data.SubscriptionName = "  free  "; store.Data.SubscriptionLevel = 2;
                gate.Evaluate();
                Need(gate.CurrentEdition == Edition.Free, "nome '  free  ' -> Free (ignora caixa/trim)");
                // nome vazio (mesmo com level alto) -> Free (fail-safe)
                store.Data.SubscriptionName = ""; store.Data.SubscriptionLevel = 2;
                gate.Evaluate();
                Need(gate.CurrentEdition == Edition.Free, "nome vazio com level alto -> Free (fail-safe, nunca Premium)");
                Console.WriteLine("[OK] B2: tier por nome — FREE->Free, MENSAL/PREMIUM->Premium, vazio->Free");
            }

            // 35) Simula a resposta REAL do KeyAuth (expiry como string +
            // subscription MENSAL) e confirma Active + Premium.
            {
                System.Reflection.MethodInfo parse = typeof(KeyAuthClient).GetMethod(
                    "ParseAuthResponse",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                string bodyReal = "{\"success\":true,\"message\":\"Login sucesso\",\"info\":{\"username\":\"u\",\"subscriptions\":[{\"name\":\"MENSAL\",\"subscription\":\"MENSAL\",\"expiry\":\"1850000000\"}]},\"sessionid\":\"s-real\"}";
                LicencaResult parsed = (LicencaResult)parse.Invoke(null, new object[] { bodyReal, true });
                Need(parsed.Success, "resposta real deveria ser success");
                Need(parsed.ExpiryUtc.HasValue, "resposta real deveria preencher ExpiryUtc a partir de expiry string");
                Need(parsed.SubscriptionName == "MENSAL", "resposta real deveria ler subscription MENSAL");
                Need(parsed.SessionId == "s-real", "resposta real deveria ler sessionid");
                // E o gate sobre os mesmos campos confirma Active + Premium.
                server.Success = true; server.NetworkFault = false; server.Message = "ok";
                server.Expiry = parsed.ExpiryUtc.Value; server.SessionId = "s-real";
                server.SubscriptionName = parsed.SubscriptionName; server.SubscriptionLevel = parsed.SubscriptionLevel;
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                Need(gate.TryLogin("pay@example.com", "senha", out msg), "login com resposta real deveria autenticar: " + msg);
                Need(gate.IsAuthenticated && gate.IsPremium, "resposta real MENSAL -> Active + Premium");
                Console.WriteLine("[OK] resposta real KeyAuth (expiry string + MENSAL) -> Active + Premium");
            }

            // 36) Tier FREE com lifetime: expiry "0" ou AUSENTE -> Active +
            // IsFreeTier, sem premium, sentinel gravado no cache (nunca
            // fail-closed nem AddYears(1)).
            {
                LicenseConfig.OwnerId = "owner"; LicenseConfig.AppName = "app"; LicenseConfig.FreeKey = "FREE-KEY";
                server.Success = true; server.NetworkFault = false; server.Message = "ok";
                server.SubscriptionName = "FREE"; server.SubscriptionLevel = 0;
                // (a) expiry "0" (1970-01-01 = unix epoch 0, o que o KeyAuth
                // devolve para chave lifetime)
                server.Expiry = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                server.SessionId = "sess-lt0";
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                Need(gate.TryLogin("free0@example.com", "senha", out msg), "login FREE expiry 0 deveria autenticar: " + msg);
                Need(gate.State == LicenseState.Active && gate.IsAuthenticated && gate.IsFreeTier && !gate.IsPremium,
                     "FREE expiry 0 -> Active + IsFreeTier, sem premium");
                Need(store.Data != null && store.Data.ExpiryTicks == LicenseGate.LifetimeExpiryTicks,
                     "FREE expiry 0 -> sentinel lifetime gravado no cache");
                // (a2) expiry ausente
                server.Expiry = null;
                server.SessionId = "sess-ltnull";
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                Need(gate.TryLogin("freenn@example.com", "senha", out msg), "login FREE sem expiry deveria autenticar: " + msg);
                Need(gate.State == LicenseState.Active && gate.IsFreeTier && !gate.IsPremium,
                     "FREE sem expiry -> Active + IsFreeTier, sem premium");
                Need(store.Data != null && store.Data.ExpiryTicks == LicenseGate.LifetimeExpiryTicks,
                     "FREE sem expiry -> sentinel lifetime gravado no cache");
                Console.WriteLine("[OK] FREE lifetime (expiry 0 ou ausente) -> Active + IsFreeTier, sem premium, sentinel no cache");
            }

            // 37) Tier FREE com expiry NORMAL (365 dias) continua com expiração
            // real: Active hoje, mas NÃO lifetime — expira após 365 dias.
            {
                server.Success = true; server.NetworkFault = false; server.Message = "ok";
                server.SubscriptionName = "FREE"; server.SubscriptionLevel = 0;
                server.Expiry = t.AddDays(365);
                server.SessionId = "sess-free365";
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                Need(gate.TryLogin("free365@example.com", "senha", out msg), "login FREE expiry 365 deveria autenticar: " + msg);
                Need(gate.State == LicenseState.Active && gate.IsFreeTier && !gate.IsPremium,
                     "FREE expiry 365 -> Active + Free, sem premium");
                Need(store.Data != null && store.Data.ExpiryTicks != LicenseGate.LifetimeExpiryTicks,
                     "FREE expiry 365 -> NÃO usa sentinel lifetime");
                clock.Value = t;
                Need(gate.Evaluate() == LicenseState.Active, "FREE expiry 365 no presente -> Active");
                clock.Value = t.AddDays(400);
                Need(gate.Evaluate() == LicenseState.Expired, "FREE expiry 365 após 400 dias -> Expired (não lifetime)");
                Console.WriteLine("[OK] FREE expiry 365 -> Active; expira após 365 (não lifetime)");
            }

            // 38) Subscrição PAGA (MENSAL) com expiry AUSENTE -> recusado
            // (fail-closed), mesmo com success=true do servidor. Sem cache.
            {
                server.Success = true; server.NetworkFault = false; server.Message = "ok";
                server.SubscriptionName = "MENSAL"; server.SubscriptionLevel = 2;
                server.Expiry = null; server.SessionId = "sess-mnull";
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                Need(!gate.TryLogin("paynull@example.com", "senha", out msg), "MENSAL sem expiry não deveria autenticar");
                Need(gate.State == LicenseState.NotActivated && !gate.IsPremium, "MENSAL sem expiry -> NotActivated/sem premium");
                Need(store.Data == null, "MENSAL sem expiry não salva cache");
                Console.WriteLine("[OK] MENSAL expiry ausente -> recusado (fail-closed)");
            }

            // 39) Subscrição PAGA (MENSAL) com expiry 0 (1970) -> recusado
            // (fail-closed) no login E na ativação de chave. Nunca salva cache.
            {
                server.Success = true; server.NetworkFault = false; server.Message = "ok";
                server.SubscriptionName = "MENSAL"; server.SubscriptionLevel = 2;
                server.Expiry = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                server.SessionId = "sess-m0";
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                Need(!gate.TryLogin("pay0@example.com", "senha", out msg), "MENSAL expiry 0 não deveria autenticar: " + msg);
                Need(gate.State == LicenseState.NotActivated && !gate.IsPremium, "MENSAL expiry 0 -> NotActivated/sem premium");
                Need(store.Data == null, "MENSAL expiry 0 não salva cache (login)");
                store.Data = null;
                Need(!gate.TryActivate("KEY-PAY0", out msg), "chave paga com expiry 0 não deveria ativar: " + msg);
                Need(gate.State == LicenseState.NotActivated && store.Data == null,
                     "chave paga expiry 0 -> NotActivated, sem cache (ativação)");
                Console.WriteLine("[OK] MENSAL expiry 0 -> recusado no login e na ativação (fail-closed)");
            }

            // 40) FREE lifetime não expira nem entra em grace mesmo com o relógio
            // avançado +10/+50 anos (simula nowProvider avançado).
            {
                server.Success = true; server.NetworkFault = false; server.Message = "ok";
                server.SubscriptionName = "FREE"; server.SubscriptionLevel = 0;
                server.Expiry = null; server.SessionId = "sess-ltclock";
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                Need(gate.TryLogin("freelt@example.com", "senha", out msg), "login FREE lifetime p/ clock avançado: " + msg);
                Need(store.Data != null && store.Data.ExpiryTicks == LicenseGate.LifetimeExpiryTicks,
                     "sentinel lifetime gravado para teste de clock");
                clock.Value = t.AddYears(10);
                Need(gate.Evaluate() == LicenseState.Active, "FREE lifetime com clock +10 anos -> Active");
                Need(gate.IsAuthenticated && gate.IsFreeTier && !gate.IsPremium,
                     "FREE lifetime +10 anos -> autenticado, Free, sem premium");
                Need(gate.ExpiryUtc.HasValue && gate.ExpiryUtc.Value.Ticks == LicenseGate.LifetimeExpiryTicks,
                     "FREE lifetime -> ExpiryUtc reflete sentinel");
                clock.Value = t.AddYears(50);
                Need(gate.Evaluate() == LicenseState.Active, "FREE lifetime com clock +50 anos -> Active (nunca grace/expired)");
                Console.WriteLine("[OK] FREE lifetime não expira com clock avançado (+10/+50 anos) -> Active");
            }

            // 41) KeyAuthClient real: "expiry":"0" vira 1970-01-01 UTC (o que o
            // gate trata como lifetime p/ FREE) e "expiry":"9999999999" vira data
            // muito futura.
            {
                System.Reflection.MethodInfo findExpiry = typeof(KeyAuthClient).GetMethod(
                    "FindExpiryUtc",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                DateTime? expiryZero = (DateTime?)findExpiry.Invoke(null, new object[] { "{\"success\":true,\"expiry\":\"0\"}" });
                Need(expiryZero.HasValue && expiryZero.Value == new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                     "expiry \"0\" deveria virar 1970-01-01 UTC");
                DateTime? expiryGiga = (DateTime?)findExpiry.Invoke(null, new object[] { "{\"success\":true,\"expiry\":\"9999999999\"}" });
                Need(expiryGiga.HasValue && expiryGiga.Value > DateTime.UtcNow.AddYears(200),
                     "expiry \"9999999999\" deveria ser data muito futura");
                Console.WriteLine("[OK] KeyAuthClient parse: expiry \"0\" -> unix 0; expiry gigante -> futuro");
            }

            // 42) Cache local: PAGO com expiry 0 nunca é Active/Premium
            // (fail-closed); FREE com sentinel lifetime permanece Active mesmo com
            // lastContact antigo.
            {
                store.Data = Cache("hwid1", new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc), t, "K");
                store.Data.SubscriptionName = "MENSAL"; store.Data.SubscriptionLevel = 2;
                hwid.Value = "hwid1"; clock.Value = t;
                Need(gate.Evaluate() != LicenseState.Active, "cache MENSAL expiry 0 -> não pode ser Active");
                Need(!gate.IsPremium, "cache MENSAL expiry 0 -> sem premium");
                store.Data = Cache("hwid1", new DateTime(LicenseGate.LifetimeExpiryTicks, DateTimeKind.Utc), t.AddYears(-5), "K");
                store.Data.SubscriptionName = "FREE"; store.Data.SubscriptionLevel = 0;
                hwid.Value = "hwid1"; clock.Value = t;
                Need(gate.Evaluate() == LicenseState.Active && gate.IsFreeTier && !gate.IsPremium,
                     "cache FREE sentinel + lastContact antigo -> Active (lifetime)");
                Console.WriteLine("[OK] cache pago expiry 0 -> nunca Active; cache FREE sentinel -> Active sempre");
            }

            // =================================================================
            // PACOTE DE CHAVES FREE (pool): TryRegisterFree + GetFreeKeys
            // =================================================================

            // 43) GetFreeKeys: parse do pool ';' com trim e remoção de vazias.
            {
                LicenseConfig.OwnerId = "owner"; LicenseConfig.AppName = "app";
                LicenseConfig.FreeKeys = "  K1 ; K2;K3;  ;K4 ";
                LicenseGate g43 = new LicenseGate(server, hwid, store, clock.Now);
                string[] ks = g43.GetFreeKeys();
                Need(ks.Length == 4, "GetFreeKeys deveria retornar 4 chaves, veio " + ks.Length);
                Need(ks[0] == "K1" && ks[1] == "K2" && ks[2] == "K3" && ks[3] == "K4",
                     "GetFreeKeys deveria trim e remover vazias: " + string.Join(",", ks));
                LicenseConfig.FreeKeys = "";
                Need(new LicenseGate(server, hwid, store, clock.Now).GetFreeKeys().Length == 0,
                     "FreeKeys vazio -> GetFreeKeys vazio");
                Console.WriteLine("[OK] GetFreeKeys: parse com ';' trima e remove vazias");
            }

            // 44) TryRegisterFree: tenta sequência, K1 usada, ativa com K2.
            {
                LicenseConfig.OwnerId = "owner"; LicenseConfig.AppName = "app";
                LicenseConfig.FreeKey = "FREE-KEY"; LicenseConfig.FreeKeys = "K1;K2;K3";
                server.Success = true; server.NetworkFault = false; server.NetworkFaultAtCall = 0;
                server.Message = "ok"; server.Expiry = null; server.SessionId = "sess-free1";
                server.SubscriptionName = "FREE"; server.SubscriptionLevel = 0;
                server.UsedKeys.Clear(); server.UsedKeys.Add("K1"); server.RegisterCallCount = 0;
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                string msg44;
                LicenseGate g44 = new LicenseGate(server, hwid, store, clock.Now);
                Need(g44.TryRegisterFree("pool@example.com", "senha", out msg44),
                     "registro do pacote deveria funcionar: " + msg44);
                Need(msg44 == "Conta criada com sucesso", "mensagem do pacote: '" + msg44 + "'");
                Need(server.RegisteredKey == "K2", "deveria pular K1 (usada) e ativar com K2, veio: " + server.RegisteredKey);
                Need(server.RegisterCallCount == 2, "deveria tentar 2 chaves (K1 usada + K2), veio " + server.RegisterCallCount);
                Need(store.Data != null && store.Data.AuthMode == "account", "cache account salvo no registro do pacote");
                Need(store.Data.SubscriptionName == "FREE", "subscrição FREE salva no cache");
                Need(g44.IsAuthenticated && g44.CurrentEdition == Edition.Free,
                     "conta free do pacote -> autenticado Edition Free");
                Console.WriteLine("[OK] TryRegisterFree: tenta K1 (usada), ativa com K2, cache account salvo");
            }

            // 45) TryRegisterFree: TODAS as chaves usadas -> "esgotado", sem cache.
            {
                server.Success = true; server.NetworkFault = false; server.NetworkFaultAtCall = 0;
                server.UsedKeys.Clear(); server.UsedKeys.Add("K1"); server.UsedKeys.Add("K2"); server.UsedKeys.Add("K3");
                server.RegisterCallCount = 0;
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                string msg45;
                LicenseGate g45 = new LicenseGate(server, hwid, store, clock.Now);
                Need(!g45.TryRegisterFree("pool2@example.com", "senha", out msg45),
                     "todas usadas nao deveria cadastrar");
                Need(msg45.IndexOf("esgotado", StringComparison.OrdinalIgnoreCase) >= 0,
                     "mensagem de esgotado: '" + msg45 + "'");
                Need(server.RegisterCallCount == 3, "deveria tentar as 3 chaves, veio " + server.RegisterCallCount);
                Need(store.Data == null, "esgotado nao salva cache");
                Console.WriteLine("[OK] TryRegisterFree: todas usadas -> 'Cadastro gratuito esgotado' sem cache");
            }

            // 46) TryRegisterFree: rede falha na 2ª chave -> PARA, não tenta a 3ª.
            {
                server.Success = true; server.NetworkFault = false; server.NetworkFaultAtCall = 2;
                server.UsedKeys.Clear(); server.UsedKeys.Add("K1"); server.RegisterCallCount = 0;
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                string msg46;
                LicenseGate g46 = new LicenseGate(server, hwid, store, clock.Now);
                Need(!g46.TryRegisterFree("pool3@example.com", "senha", out msg46),
                     "rede falha nao deveria cadastrar");
                Need(msg46.IndexOf("Sem conexão", StringComparison.OrdinalIgnoreCase) >= 0,
                     "mensagem de rede: '" + msg46 + "'");
                Need(g46.State == LicenseState.NetworkFault, "rede falha -> NetworkFault");
                Need(server.RegisterCallCount == 2, "rede falhou na 2ª -> nao deveria tentar a 3ª, veio " + server.RegisterCallCount);
                Need(store.Data == null, "rede falha nao salva cache");
                Console.WriteLine("[OK] TryRegisterFree: rede falha na 2ª -> para, nao tenta a 3ª");
            }

            // 47) TryRegisterFree: FreeKeys vazio -> "não configurada", sem rede.
            {
                LicenseConfig.OwnerId = "owner"; LicenseConfig.AppName = "app";
                LicenseConfig.FreeKeys = "";
                server.RegisterCallCount = 0;
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                string msg47;
                LicenseGate g47 = new LicenseGate(server, hwid, store, clock.Now);
                Need(!g47.TryRegisterFree("pool4@example.com", "senha", out msg47),
                     "FreeKeys vazio nao deveria cadastrar");
                Need(msg47.IndexOf("Chave gratuita não configurada", StringComparison.OrdinalIgnoreCase) >= 0,
                     "mensagem de FreeKeys vazio: '" + msg47 + "'");
                Need(server.RegisterCallCount == 0, "FreeKeys vazio nao chama o servidor");
                Need(store.Data == null, "FreeKeys vazio nao salva cache");
                Console.WriteLine("[OK] TryRegisterFree: FreeKeys vazio -> 'não configurada' sem rede");
            }

            // 48) Chave paga explícita (TryRegister) continua funcionando.
            {
                LicenseConfig.OwnerId = "owner"; LicenseConfig.AppName = "app";
                LicenseConfig.FreeKey = "FREE-KEY"; LicenseConfig.FreeKeys = "K1;K2;K3";
                server.Success = true; server.NetworkFault = false; server.NetworkFaultAtCall = 0;
                server.Message = "ok"; server.Expiry = t.AddDays(30); server.SessionId = "sess-pay-reg";
                server.SubscriptionName = "MENSAL"; server.SubscriptionLevel = 2;
                server.UsedKeys.Clear(); server.RegisterCallCount = 0;
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                string msg48;
                LicenseGate g48 = new LicenseGate(server, hwid, store, clock.Now);
                Need(g48.TryRegister("payreg@example.com", "senha", "KEY-PAGA-EXPLICITA", out msg48),
                     "register com chave explicita deveria continuar: " + msg48);
                Need(server.RegisteredKey == "KEY-PAGA-EXPLICITA", "chave explicita enviada ao servidor: " + server.RegisteredKey);
                Need(store.Data != null && store.Data.SubscriptionName == "MENSAL" && g48.IsPremium,
                     "registro pago explicito -> Premium, cache MENSAL");
                Console.WriteLine("[OK] TryRegister (chave paga explícita) continua funcionando");
            }

            // 49) Pool com subscrição FREE sem expiry -> lifetime, Edition Free.
            {
                LicenseConfig.FreeKeys = "K1;K2;K3";
                server.Success = true; server.NetworkFault = false; server.NetworkFaultAtCall = 0;
                server.Message = "ok"; server.Expiry = null; server.SessionId = "sess-free-lt";
                server.SubscriptionName = "FREE"; server.SubscriptionLevel = 0;
                server.UsedKeys.Clear(); server.RegisterCallCount = 0;
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                string msg49;
                LicenseGate g49 = new LicenseGate(server, hwid, store, clock.Now);
                Need(g49.TryRegisterFree("pool5@example.com", "senha", out msg49),
                     "registro free pacote: " + msg49);
                Need(store.Data != null && store.Data.ExpiryTicks == LicenseGate.LifetimeExpiryTicks,
                     "FREE sem expiry -> sentinel lifetime no cache");
                Need(g49.IsAuthenticated && g49.IsFreeTier && !g49.IsPremium,
                     "free pacote -> autenticado, Edition Free, sem premium");
                Console.WriteLine("[OK] TryRegisterFree: subscrição FREE sem expiry -> lifetime, Edition Free");
            }

            // 50) Falha de CONTA (e-mail já cadastrado) encerra o pacote sem
            // queimar as chaves restantes nem esconder a causa real.
            {
                server.Success = false; server.NetworkFault = false; server.NetworkFaultAtCall = 0;
                server.Message = "Este e-mail já está cadastrado"; server.Expiry = null;
                server.UsedKeys.Clear(); server.RegisterCallCount = 0;
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                string msg50;
                LicenseGate g50 = new LicenseGate(server, hwid, store, clock.Now);
                Need(!g50.TryRegisterFree("dup@example.com", "senha", out msg50),
                     "e-mail duplicado nao deveria cadastrar");
                Need(server.RegisterCallCount == 1, "e-mail duplicado nao deveria tentar outras chaves, veio " + server.RegisterCallCount);
                Need(msg50.IndexOf("cadastrado", StringComparison.OrdinalIgnoreCase) >= 0,
                     "mensagem de e-mail duplicado: '" + msg50 + "'");
                Console.WriteLine("[OK] TryRegisterFree: e-mail já cadastrado encerra o pacote sem queimar chaves");
            }

            // =================================================================
            // CORREÇÃO SESSIONID: o init devolve sessionid e register/login/
            // forgot usam esse valor (não vazio) no corpo das chamadas. Sem
            // rede: exercitamos as partes testáveis do KeyAuthClient real via
            // reflexão (extração do sessionid do init + montagem do corpo).
            // =================================================================

            // 51) ExtractSessionId extrai o sessionid da resposta do init e o
            // corpo do register/login/forgot usa o valor não vazio.
            {
                System.Reflection.MethodInfo extract = typeof(KeyAuthClient).GetMethod(
                    "ExtractSessionId",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                Need(extract != null, "ExtractSessionId deveria existir no KeyAuthClient");
                string initResponse = "{\"success\":true,\"message\":\"ok\",\"sessionid\":\"init-sess-9f8e\",\"info\":{\"username\":\"app\"}}";
                string sid = (string)extract.Invoke(null, new object[] { initResponse });
                Need(sid == "init-sess-9f8e", "ExtractSessionId deveria ler o sessionid do init: '" + sid + "'");
                Need(sid.Length > 0, "sessionid do init nao pode ser vazio");
                string sidNone = (string)extract.Invoke(null, new object[] { "{\"success\":false,\"message\":\"invalid init\"}" });
                Need(sidNone.Length == 0, "ExtractSessionId sem sessionid deveria retornar vazio");
                // O corpo do register montado com o sessionid do init (não vazio).
                System.Reflection.MethodInfo buildReg = typeof(KeyAuthClient).GetMethod(
                    "BuildRegisterBody",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                Need(buildReg != null, "BuildRegisterBody deveria existir no KeyAuthClient");
                LicenseConfig.OwnerId = "owner"; LicenseConfig.AppName = "app"; LicenseConfig.AppVersion = "";
                string regBody = (string)buildReg.Invoke(null, new object[] { sid, "user@example.com", "senha", "KEY-NEW", "hwid1" });
                Need(regBody.IndexOf("&sessionid=", StringComparison.Ordinal) >= 0,
                     "corpo do register deveria conter &sessionid=: " + regBody);
                string marker = "&sessionid=";
                int idx = regBody.IndexOf(marker, StringComparison.Ordinal);
                int valStart = idx + marker.Length;
                int valEnd = regBody.IndexOf('&', valStart);
                if (valEnd < 0) valEnd = regBody.Length;
                string sidInBody = regBody.Substring(valStart, valEnd - valStart);
                Need(sidInBody == "init-sess-9f8e", "corpo do register deveria usar o sessionid do init (nao vazio): '" + sidInBody + "'");
                // Corpo do login também usa o sessionid do init.
                System.Reflection.MethodInfo buildLogin = typeof(KeyAuthClient).GetMethod(
                    "BuildLoginBody",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                string loginBody = (string)buildLogin.Invoke(null, new object[] { sid, "user@example.com", "senha", "hwid1" });
                Need(loginBody.IndexOf("&sessionid=init-sess-9f8e", StringComparison.Ordinal) >= 0,
                     "corpo do login deveria usar o sessionid do init: " + loginBody);
                // Corpo do forgot envia username/email + sessionid do init.
                System.Reflection.MethodInfo buildForgot = typeof(KeyAuthClient).GetMethod(
                    "BuildForgotBody",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                string forgotBody = (string)buildForgot.Invoke(null, new object[] { sid, "user@example.com" });
                Need(forgotBody.IndexOf("type=forgot", StringComparison.Ordinal) == 0,
                     "corpo do forgot deveria comecar com type=forgot: " + forgotBody);
                Need(forgotBody.IndexOf("&username=", StringComparison.Ordinal) >= 0 &&
                     forgotBody.IndexOf("&email=", StringComparison.Ordinal) >= 0,
                     "corpo do forgot deveria enviar username e email: " + forgotBody);
                Need(forgotBody.IndexOf("&sessionid=init-sess-9f8e", StringComparison.Ordinal) >= 0,
                     "corpo do forgot deveria usar o sessionid do init: " + forgotBody);
                Console.WriteLine("[OK] sessionid: init devolve sessionid e register/login/forgot usam valor nao vazio no corpo");
            }

            // 52) Parse/tradução do forgot no KeyAuthClient: sucesso -> instruções
            // enviadas; e-mail não encontrado; falha desconhecida -> aviso amigável
            // + raw (nunca ecoa o e-mail digitado).
            {
                System.Reflection.MethodInfo parseForgot = typeof(KeyAuthClient).GetMethod(
                    "ParseForgotResponse",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                Need(parseForgot != null, "ParseForgotResponse deveria existir no KeyAuthClient");
                string okBody = "{\"success\":true,\"message\":\"Successfully sent email\"}";
                LicencaResult ok = (LicencaResult)parseForgot.Invoke(null, new object[] { okBody });
                Need(ok.Success, "forgot com sucesso deveria ter Success=true");
                Need(ok.Message == "Instruções de recuperação enviadas para o e-mail",
                     "mensagem de sucesso do forgot: '" + ok.Message + "'");
                string notFoundBody = "{\"success\":false,\"message\":\"User doesn't exist\"}";
                LicencaResult nf = (LicencaResult)parseForgot.Invoke(null, new object[] { notFoundBody });
                Need(!nf.Success, "forgot com e-mail nao encontrado deveria ter Success=false");
                Need(nf.Message == "E-mail não encontrado", "mensagem de e-mail nao encontrado: '" + nf.Message + "'");
                string rawFailBody = "{\"success\":false,\"message\":\"mailer not configured\"}";
                LicencaResult rawF = (LicencaResult)parseForgot.Invoke(null, new object[] { rawFailBody });
                Need(!rawF.Success && rawF.Message.IndexOf("Não foi possível enviar", StringComparison.Ordinal) >= 0,
                     "forgot com falha desconhecida deveria mostrar aviso amigável + raw: '" + rawF.Message + "'");
                Console.WriteLine("[OK] forgot: sucesso -> instrucoes; nao encontrado -> e-mail nao encontrado; desconhecido -> aviso + raw");
            }

            // 53) RequestPasswordReset via FakeServer: sucesso, e-mail não
            // encontrado e falha de rede. O e-mail é capturado pelo servidor sem
            // aparecer nas mensagens.
            {
                LicenseConfig.OwnerId = "owner"; LicenseConfig.AppName = "app";
                LicenseConfig.FreeKey = "FREE-KEY"; LicenseConfig.FreeKeys = "K1";
                server.ForgotSuccess = true; server.ForgotNetworkFault = false;
                server.ForgotMessage = "Instruções de recuperação enviadas para o e-mail";
                store.Data = null; hwid.Value = "hwid1"; clock.Value = t;
                string msg53;
                LicenseGate g53 = new LicenseGate(server, hwid, store, clock.Now);
                Need(g53.RequestPasswordReset("forgot@example.com", out msg53),
                     "forgot com sucesso deveria retornar true: " + msg53);
                Need(server.ForgotEmail == "forgot@example.com", "server recebeu o e-mail no forgot");
                Need(msg53.IndexOf("Instruções", StringComparison.OrdinalIgnoreCase) >= 0,
                     "mensagem de sucesso do forgot: '" + msg53 + "'");
                Need(msg53.IndexOf("forgot@example.com", StringComparison.OrdinalIgnoreCase) < 0,
                     "e-mail nao deveria vazar na mensagem do forgot: '" + msg53 + "'");
                // E-mail não encontrado (mensagem já traduzida pelo cliente).
                server.ForgotSuccess = false; server.ForgotNetworkFault = false;
                server.ForgotMessage = "E-mail não encontrado";
                Need(!g53.RequestPasswordReset("missing@example.com", out msg53),
                     "forgot com e-mail inexistente deveria retornar false");
                Need(msg53.IndexOf("E-mail não encontrado", StringComparison.OrdinalIgnoreCase) >= 0,
                     "mensagem de e-mail nao encontrado: '" + msg53 + "'");
                // Falha de rede.
                server.ForgotSuccess = false; server.ForgotNetworkFault = true; server.ForgotMessage = "";
                Need(!g53.RequestPasswordReset("net@example.com", out msg53),
                     "forgot com rede falha deveria retornar false");
                Need(msg53.IndexOf("Sem conexão", StringComparison.OrdinalIgnoreCase) >= 0,
                     "mensagem de rede do forgot: '" + msg53 + "'");
                Need(g53.State == LicenseState.NetworkFault, "forgot com rede falha -> NetworkFault");
                Console.WriteLine("[OK] RequestPasswordReset: sucesso, e-mail nao encontrado, falha de rede");
            }

            // 54) RequestPasswordReset sem configuração -> "Licença não configurada".
            {
                LicenseConfig.OwnerId = ""; LicenseConfig.AppName = "";
                server.ForgotSuccess = true; server.ForgotNetworkFault = false;
                string msg54;
                LicenseGate g54 = new LicenseGate(server, hwid, store, clock.Now);
                Need(!g54.RequestPasswordReset("x@example.com", out msg54),
                     "forgot sem config nao deveria funcionar");
                Need(msg54.IndexOf("não configurada", StringComparison.OrdinalIgnoreCase) >= 0,
                     "mensagem de forgot sem config: '" + msg54 + "'");
                LicenseConfig.OwnerId = "owner"; LicenseConfig.AppName = "app";
                Console.WriteLine("[OK] RequestPasswordReset sem config -> 'Licença não configurada'");
            }

            // 55) FetchAnnouncement (canal de mensagens do dev): devolve a
            // mensagem quando MessageVarId está configurado e o servidor
            // responde success; "" quando sem varid, sem sucesso ou sem rede.
            {
                string oldVarId = LicenseConfig.MessageVarId;
                LicenseConfig.MessageVarId = "";
                LicenseGate g55a = new LicenseGate(server, hwid, store, clock.Now);
                Need(g55a.FetchAnnouncement() == "", "sem MessageVarId -> mensagem vazia");
                LicenseConfig.MessageVarId = "var-123";
                server.GlobalVariableSuccess = true;
                server.GlobalVariableMessage = "Promoção da semana!";
                LicenseGate g55b = new LicenseGate(server, hwid, store, clock.Now);
                Need(g55b.FetchAnnouncement() == "Promoção da semana!", "FetchAnnouncement deveria devolver a mensagem: '" + g55b.FetchAnnouncement() + "'");
                Need(server.GlobalVariableVarId == "var-123", "server recebeu o varid no FetchGlobalVariable");
                server.GlobalVariableSuccess = false;
                server.GlobalVariableMessage = "Falha ao buscar mensagem";
                Need(g55b.FetchAnnouncement() == "", "FetchAnnouncement com success=false -> vazio");
                LicenseConfig.MessageVarId = oldVarId;
                Console.WriteLine("[OK] FetchAnnouncement: vazio sem varid; mensagem com varid; vazio sem sucesso");
            }

            // 56) TryUpgradeAccount (upgrade do Premium NA CONTA): exige conta
            // logada (AuthMode=account); sem conta -> recusa. Com conta, faz o
            // upgrade e atualiza a subscrição/expiry preservando a sessão.
            {
                LicenseConfig.OwnerId = "owner"; LicenseConfig.AppName = "app";
                LicenseConfig.MessageVarId = "";
                server.UpgradeSuccess = true;
                // Sem conta logada (modo key) -> recusa.
                store.Data = new LicenseCacheData { AuthMode = "key", Hwid = "hwid1", Email = "", SessionId = "" };
                LicenseGate g56 = new LicenseGate(server, hwid, store, clock.Now);
                string msg56;
                Need(!g56.TryUpgradeAccount("PREMIUM-1", out msg56),
                     "upgrade sem conta logada deveria recusar: " + msg56);
                // Conta logada (free) -> upgrade OK.
                store.Data = AccountCache("hwid1", DateTime.UtcNow, DateTime.UtcNow, "cliente@x.com", "sess-56");
                server.Expiry = DateTime.UtcNow.AddDays(30);
                server.SubscriptionName = "MENSAL"; server.SubscriptionLevel = 2;
                Need(g56.TryUpgradeAccount("PREMIUM-1", out msg56),
                     "upgrade com conta logada deveria funcionar: " + msg56);
                Need(server.UpgradeKey == "PREMIUM-1", "server recebeu a chave no upgrade");
                Need(server.UpgradeUsername == "cliente@x.com", "server recebeu o username (e-mail) no upgrade");
                Need(server.UpgradeSessionId == "sess-56", "server recebeu a sessao de conta no upgrade");
                Need(g56.IsPremium, "apos upgrade a conta deveria ser Premium");
                Need(store.Data != null && store.Data.AuthMode == "account", "upgrade preserva AuthMode=account");
                Need(store.Data != null && store.Data.Email == "cliente@x.com", "upgrade preserva o e-mail da conta");
                Console.WriteLine("[OK] TryUpgradeAccount: recusa sem conta; upgrade com conta mantem sessao e vira Premium");
            }

            Console.WriteLine("LICENSE SMOKE OK");
            return 0;
        } catch (Exception ex) {
            Console.Error.WriteLine("LICENSE SMOKE FAIL: " + ex.Message);
            return 1;
        }
    }
}
