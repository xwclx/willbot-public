using System;

namespace UOPilotNew {
    // IPlanProvider real que consulta o LicenseGate em tempo real.
    //
    // Edition é Premium apenas quando o usuário está AUTENTICADO (licença
    // vigente: Active ou OfflineGrace) E a subscrição da conta/chave é paga
    // (LicenseGate.CurrentEdition == Edition.Premium). Conta FREE logada fica
    // na Edition.Free porém autenticada. Não autenticado (NotConfigured,
    // NotActivated, Expired, NetworkFault) também resulta em Edition.Free,
    // preservando General/Debug/Hotkeys/STOP ALL livres para todos.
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
        // Edition. Premium apenas quando autenticado E subscrição paga; Free
        // quando autenticado em free tier OU não autenticado. A lógica de
        // estado/nível vive no LicenseGate.
        public void Refresh() {
            edition = (gate.IsAuthenticated && gate.CurrentEdition == Edition.Premium)
                          ? Edition.Premium
                          : Edition.Free;
        }
    }
}
