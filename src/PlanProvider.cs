using System;

namespace UOPilotNew {
    // Edition/plan model approved for v1.0: FREE keeps General, Debug, Hotkeys and
    // F12/STOP ALL (mandatory emergency for everyone). PREMIUM (monthly
    // subscription) unlocks Heal, Auto Fishing, Trainer and Tools/Push Loot.
    //
    // KeyAuth/server is intentionally NOT wired yet. The executable defaults to
    // FREE. IPlanProvider is the seam where a real license provider (e.g.
    // KeyAuth) can be plugged in later without redesigning the app. A fake
    // provider exists for tests and for simulating Premium.
    public enum Edition { Free, Premium }

    // Every gated surface in the app maps to exactly one module. Hotkeys/StopAll/
    // Pause are FREE surface (editing the emergency hotkey stays available), so
    // they are deliberately listed as free modules.
    public enum LicenseModule { General, Debug, Hotkeys, StopAll, Pause, Heal, AutoFishing, Trainer, Tools }

    public interface IPlanProvider {
        Edition Edition { get; }
    }

    public sealed class FreePlanProvider : IPlanProvider {
        public Edition Edition { get { return Edition.Free; } }
    }

    public sealed class PremiumPlanProvider : IPlanProvider {
        public Edition Edition { get { return Edition.Premium; } }
    }

    // Test-only fake. Not a production flag: production code always resolves the
    // plan through IPlanProvider and the default stays Free.
    public sealed class FakePlanProvider : IPlanProvider {
        public FakePlanProvider() : this(Edition.Free) { }
        public FakePlanProvider(Edition edition) { Edition = edition; }
        public Edition Edition { get; set; }
    }

    public sealed class EditionGate {
        public const string BlockMessage = "Disponível na versão Premium";
        public const string DisabledMessage = "Treinador desativado nesta versão";
        readonly IPlanProvider provider;

        public EditionGate() : this(null) { }
        public EditionGate(IPlanProvider provider) { this.provider = provider ?? new FreePlanProvider(); }

        public IPlanProvider Provider { get { return provider; } }
        public Edition Edition { get { return provider.Edition; } }
        public bool IsPremium { get { return provider.Edition == Edition.Premium; } }

        public static bool ModuleRequiresPremium(LicenseModule module) {
            return module == LicenseModule.Heal || module == LicenseModule.AutoFishing ||
                   module == LicenseModule.Trainer || module == LicenseModule.Tools;
        }

        // Módulo DESATIVADO globalmente por decisão de negócio: permanece
        // bloqueado mesmo para contas Premium. A UI mostra a mensagem própria
        // (DisabledMessage) e os workers nunca iniciam.
        public static bool ModuleDisabled(LicenseModule module) {
            return module == LicenseModule.Trainer;
        }

        public bool IsAllowed(LicenseModule module) {
            if (ModuleDisabled(module)) return false;
            return IsPremium || !ModuleRequiresPremium(module);
        }

        public bool IsAllowed(LicenseModule module, out string reason) {
            if (ModuleDisabled(module)) { reason = DisabledMessage; return false; }
            if (IsPremium || !ModuleRequiresPremium(module)) { reason = ""; return true; }
            reason = BlockMessage;
            return false;
        }

        public string BlockReason(LicenseModule module) {
            string reason;
            IsAllowed(module, out reason);
            return reason;
        }
    }
}
