using System;
using UOPilotNew;

class EditionGateSmoke {
    static void Need(bool ok,string message){if(!ok)throw new Exception(message);}
    static void NeedAllowed(EditionGate gate,LicenseModule module,bool expected){
        string reason;
        bool allowed=gate.IsAllowed(module,out reason);
        Need(allowed==expected,"módulo "+module+" deveria ser "+(expected?"liberado":"bloqueado"));
        if(expected)Need(reason.Length==0,"módulo livre não pode ter motivo");
        else Need(reason==EditionGate.BlockMessage,"motivo PT-BR incorreto para "+module+": "+reason);
    }
    [STAThread]
    static int Main(string[] args){
        try{
            EditionGate free=new EditionGate();
            Need(free.Edition==Edition.Free,"default deve ser Free");
            Need(!free.IsPremium,"default não é Premium");
            NeedAllowed(free,LicenseModule.General,true);
            NeedAllowed(free,LicenseModule.Debug,true);
            NeedAllowed(free,LicenseModule.Hotkeys,true);
            NeedAllowed(free,LicenseModule.StopAll,true);
            NeedAllowed(free,LicenseModule.Pause,true);
            NeedAllowed(free,LicenseModule.Heal,false);
            NeedAllowed(free,LicenseModule.AutoFishing,false);
            // Trainer desativado globalmente: bloqueado até no Free, mas com a
            // mensagem própria de desativado (não "Disponível na versão Premium").
            Need(!free.IsAllowed(LicenseModule.Trainer),"Trainer deve estar bloqueado no Free");
            Need(free.BlockReason(LicenseModule.Trainer)==EditionGate.DisabledMessage,"Trainer deve reportar a mensagem de desativado no Free");
            NeedAllowed(free,LicenseModule.Tools,false);
            Need(free.BlockReason(LicenseModule.Heal)==EditionGate.BlockMessage,"BlockReason Heal errado");
            Need(free.BlockReason(LicenseModule.General).Length==0,"BlockReason General deve ser vazio");
            Need(EditionGate.ModuleRequiresPremium(LicenseModule.General)==false,"General não requer Premium");
            Need(EditionGate.ModuleRequiresPremium(LicenseModule.Debug)==false,"Debug não requer Premium");
            Need(EditionGate.ModuleRequiresPremium(LicenseModule.Hotkeys)==false,"Hotkeys não requer Premium");
            Need(EditionGate.ModuleRequiresPremium(LicenseModule.StopAll)==false,"StopAll não requer Premium");
            Need(EditionGate.ModuleRequiresPremium(LicenseModule.Pause)==false,"Pause não requer Premium");
            Need(EditionGate.ModuleRequiresPremium(LicenseModule.Heal)==true,"Heal requer Premium");
            Need(EditionGate.ModuleRequiresPremium(LicenseModule.AutoFishing)==true,"AutoFishing requer Premium");
            Need(EditionGate.ModuleRequiresPremium(LicenseModule.Trainer)==true,"Trainer requer Premium");
            Need(EditionGate.ModuleRequiresPremium(LicenseModule.Tools)==true,"Tools requer Premium");

            EditionGate premium=new EditionGate(new PremiumPlanProvider());
            Need(premium.IsPremium,"provider Premium deve ser Premium");
            NeedAllowed(premium,LicenseModule.General,true);
            NeedAllowed(premium,LicenseModule.Debug,true);
            NeedAllowed(premium,LicenseModule.Hotkeys,true);
            NeedAllowed(premium,LicenseModule.StopAll,true);
            NeedAllowed(premium,LicenseModule.Pause,true);
            NeedAllowed(premium,LicenseModule.Heal,true);
            NeedAllowed(premium,LicenseModule.AutoFishing,true);
            // Trainer está DESATIVADO globalmente: nem Premium libera.
            Need(!premium.IsAllowed(LicenseModule.Trainer),"Trainer desativado não pode ser liberado nem no Premium");
            Need(premium.BlockReason(LicenseModule.Trainer)==EditionGate.DisabledMessage,"Trainer deve reportar a mensagem de desativado, não de Premium");
            NeedAllowed(premium,LicenseModule.Tools,true);

            FakePlanProvider fake=new FakePlanProvider(Edition.Free);
            EditionGate gated=new EditionGate(fake);
            Need(gated.Edition==Edition.Free,"fake inicia Free");
            Need(!gated.IsAllowed(LicenseModule.Trainer),"fake Free bloqueia Trainer");
            fake.Edition=Edition.Premium;
            Need(gated.Edition==Edition.Premium,"fake troca para Premium");
            Need(!gated.IsAllowed(LicenseModule.Trainer),"Trainer desativado permanece bloqueado mesmo com fake Premium");
            Need(gated.IsAllowed(LicenseModule.Heal),"fake Premium libera Heal");
            fake.Edition=Edition.Free;
            Need(!gated.IsAllowed(LicenseModule.Tools),"fake retornou a Free bloqueia Tools");

            Need(new EditionGate(null).Edition==Edition.Free,"provider nulo vira Free");
            Console.WriteLine("EDITION GATE SMOKE OK: FREE bloqueia Heal/AutoFishing/Trainer/Tools e mantém General/Debug/Hotkeys/StopAll/Pause; Trainer desativado globalmente (nem Premium); fake simula Premium.");return 0;
        }catch(Exception ex){Console.Error.WriteLine("EDITION GATE SMOKE FAIL: "+ex);return 1;}
    }
}
