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
        public string ActivatedKey;
        public string ActivatedHwid;
        public LicencaResult Activate(string key, string hwid) {
            ActivatedKey = key;
            ActivatedHwid = hwid;
            LicencaResult r = default(LicencaResult);
            r.Success = Success;
            r.Message = Message;
            r.ExpiryUtc = Expiry;
            r.NetworkFault = NetworkFault;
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

            Console.WriteLine("LICENSE SMOKE OK");
            return 0;
        } catch (Exception ex) {
            Console.Error.WriteLine("LICENSE SMOKE FAIL: " + ex.Message);
            return 1;
        }
    }
}
