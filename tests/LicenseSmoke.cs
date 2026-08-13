using System;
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
        public string ActivatedKey;
        public string ActivatedHwid;
        public string RegisteredEmail;
        public string RegisteredPassword;
        public string RegisteredKey;
        public string LoginEmail;
        public string LoginPassword;
        public string RefreshedSessionId;
        public LicencaResult Activate(string key, string hwid) {
            ActivatedKey = key;
            ActivatedHwid = hwid;
            return MakeResult();
        }
        public LicencaResult Register(string email, string password, string licenseKey, string hwid) {
            RegisteredEmail = email;
            RegisteredPassword = password;
            RegisteredKey = licenseKey;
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
        LicencaResult MakeResult() {
            LicencaResult r = default(LicencaResult);
            r.Success = Success;
            r.Message = Message;
            r.ExpiryUtc = Expiry;
            r.NetworkFault = NetworkFault;
            r.SessionId = SessionId;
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
            LicenseConfig.OwnerId = ""; LicenseConfig.AppName = ""; LicenseConfig.AppVersion = "";
            LicenseGate gate = new LicenseGate(server, hwid, store, clock.Now);
            Need(gate.Evaluate() == LicenseState.NotConfigured, "config vazio deveria ser NotConfigured");
            Need(!gate.IsPremium, "config vazio nao concede premium");
            string msg;
            Need(!gate.TryActivate("QUALQUER", out msg), "config vazio nao deveria ativar");
            Need(gate.State == LicenseState.NotConfigured, "TryActivate com config vazio mantem NotConfigured");
            Console.WriteLine("[OK] config vazio -> NotConfigured, sem premium");

            // Config presente para o restante
            LicenseConfig.OwnerId = "owner"; LicenseConfig.AppName = "app";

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
            LicenseConfig.OwnerId = "owner"; LicenseConfig.AppName = "app";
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
                LicenseConfig.OwnerId = ""; LicenseConfig.AppName = "";
                KeyAuthPlanProvider providerDefault = new KeyAuthPlanProvider();
                Need(providerDefault.Edition == Edition.Free, "provider default sem config deve ser Free");
                Console.WriteLine("[OK] KeyAuthPlanProvider: NotActivated->Free, Active->Premium, default sem config->Free");
            }

            // 12) Fuso: o gate não pode depender de DateTimeKind. Mesma true-time
            // expressa como UTC e como hora local (Kind.Local) deve produzir o
            // mesmo estado. Um gate ingênuo que compara Ticks brutos sem normalizar
            // para UTC atrasaria/adiantaria a expiração conforme o fuso (fail-open).
            LicenseConfig.OwnerId = "owner"; LicenseConfig.AppName = "app";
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

            Console.WriteLine("LICENSE SMOKE OK");
            return 0;
        } catch (Exception ex) {
            Console.Error.WriteLine("LICENSE SMOKE FAIL: " + ex.Message);
            return 1;
        }
    }
}
