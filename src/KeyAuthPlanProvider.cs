using System;

namespace UOPilotNew {
    // IPlanProvider real que consulta o LicenseGate em tempo real.
    //
    // Edition é Premium apenas quando a licença está vigente (LicenseState.Active
    // ou OfflineGrace). Qualquer outro estado — NotConfigured, NotActivated,
    // Expired ou NetworkFault — resulta em Edition.Free, preservando o
    // comportamento default (General/Debug/Hotkeys/STOP ALL permanecem livres).
    //
    // A avaliação no construtor e no Refresh é puramente local (lê
    // runtime\license.json do disco, sem rede), então instanciar o provider no
    // startup nunca bloqueia.
    public sealed class KeyAuthPlanProvider : IPlanProvider {
        readonly LicenseGate gate;
        Edition edition;

        public KeyAuthPlanProvider() : this(new LicenseGate()) { }

        public KeyAuthPlanProvider(LicenseGate gate) {
            this.gate = gate ?? new LicenseGate();
            Refresh();
        }

        public LicenseGate Gate { get { return gate; } }
        public Edition Edition { get { return edition; } }
        public LicenseState State { get { return gate.State; } }

        // Reavalia a licença a partir do cache local (sem rede) e sincroniza a
        // Edition. Chamado depois de uma ativação bem-sucedida, pelo timer
        // periódico de reavaliação e pela UI para a Edition refletir o estado
        // atual do cache. A lógica de estado vive no LicenseGate.EnsureActive().
        public void Refresh() {
            edition = gate.EnsureActive() ? Edition.Premium : Edition.Free;
        }
    }
}
