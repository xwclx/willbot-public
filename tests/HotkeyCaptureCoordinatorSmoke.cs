using System;using UOPilotNew;
class HotkeyCaptureCoordinatorSmoke {
 static void N(bool v,string m){if(!v)throw new Exception(m);}
 static int Main(){try{HotkeyCaptureCoordinator c=new HotkeyCaptureCoordinator();int commits=0;GlobalHotkeyBinding got=null;c.CommitRequested+=delegate(GlobalHotkeyAction a,GlobalHotkeyBinding b,HotkeyCaptureOrigin o){commits++;got=b;};c.Begin(GlobalHotkeyAction.PushLoot,HotkeyCaptureOrigin.Tools);c.HandlePhysicalKey(0x11,false,false);c.HandlePhysicalKey(0x11,false,false);c.HandlePhysicalKey(0x41,false,true);c.HandlePhysicalKey(0x41,false,false);c.HandlePhysicalKey(0x41,false,false);N(commits==0,"commit antes do up");c.HandlePhysicalKey(0x41,true,false);N(commits==0,"commit antes de soltar modifier");c.HandlePhysicalKey(0x11,true,false);N(commits==1&&got.VirtualKey==0x41&&got.Modifiers==GlobalHotkeyModifiers.Ctrl,"chord/repeat/injected");c.Begin(GlobalHotkeyAction.StopAll,HotkeyCaptureOrigin.Hotkeys);c.HandlePhysicalKey(0x10,false,false);c.HandlePhysicalKey(0x10,true,false);N(c.IsCapturing,"modifier-only encerrou");c.HandlePhysicalKey(0x1B,false,false);N(!c.IsCapturing&&commits==1,"Escape");c.Begin(GlobalHotkeyAction.PauseExceptHeal,HotkeyCaptureOrigin.Hotkeys);N(c.ShouldSuppressRuntime(GlobalHotkeyAction.PauseExceptHeal,new GlobalHotkeyBinding()),"ação capturada não suprimida");N(!c.ShouldSuppressRuntime(GlobalHotkeyAction.StopAll,new GlobalHotkeyBinding()),"StopAll emergência suprimido");c.HandleLocalChord(0x11,GlobalHotkeyModifiers.Ctrl);N(c.IsCapturing&&commits==1,"modifier-only local encerrou");c.HandleLocalChord(0x77,GlobalHotkeyModifiers.Alt);N(!c.IsCapturing&&commits==2&&got.VirtualKey==0x77&&got.Modifiers==GlobalHotkeyModifiers.Alt,"Alt+F8 local perdeu chord");N(!c.HandleLocalChord(0x41,GlobalHotkeyModifiers.Ctrl)&&commits==2,"repeat local duplicou commit");c.Begin(GlobalHotkeyAction.PushLoot,HotkeyCaptureOrigin.Tools);c.HandleLocalChord(0x1B,GlobalHotkeyModifiers.None);N(!c.IsCapturing&&commits==2,"Escape local");
// ---- Segurança: tecla de digitação sem modificador é recusada na captura ----
int rejects=0;string rejectReason=null;c.Rejected+=delegate(GlobalHotkeyAction a,string reason){rejects++;rejectReason=reason;};
c.Begin(GlobalHotkeyAction.PushLoot,HotkeyCaptureOrigin.Tools);c.HandlePhysicalKey(0x31,false,false);c.HandlePhysicalKey(0x31,true,false);
N(rejects==1&&!c.IsCapturing&&rejectReason.IndexOf("sem modificador",StringComparison.OrdinalIgnoreCase)>=0,"digito puro nao rejeitado na captura");
c.Begin(GlobalHotkeyAction.PushLoot,HotkeyCaptureOrigin.Tools);c.HandleLocalChord(0x41,GlobalHotkeyModifiers.None);
N(rejects==2&&!c.IsCapturing,"letra pura local nao rejeitada");
N(commits==2,"rejeicao de digitacao gerou commit");
c.Begin(GlobalHotkeyAction.PushLoot,HotkeyCaptureOrigin.Tools);c.HandlePhysicalKey(0x11,false,false);c.HandlePhysicalKey(0x31,false,false);c.HandlePhysicalKey(0x31,true,false);c.HandlePhysicalKey(0x11,true,false);
N(commits==3&&got.VirtualKey==0x31&&got.Modifiers==GlobalHotkeyModifiers.Ctrl,"Ctrl+1 nao capturado");
// ---- AimLock: captura física/local, Escape, modifier-only ----
c.Begin(GlobalHotkeyAction.AimLock,HotkeyCaptureOrigin.Tools);
c.HandlePhysicalKey(0x11,false,false);c.HandlePhysicalKey(0x74,false,false);c.HandlePhysicalKey(0x74,true,false);c.HandlePhysicalKey(0x11,true,false);
N(commits==4&&got.VirtualKey==0x74&&got.Modifiers==GlobalHotkeyModifiers.Ctrl,"AimLock Ctrl+F9 nao capturado");
c.Begin(GlobalHotkeyAction.AimLock,HotkeyCaptureOrigin.Tools);
c.HandleLocalChord(0x74,GlobalHotkeyModifiers.Alt);
N(commits==5&&got.VirtualKey==0x74&&got.Modifiers==GlobalHotkeyModifiers.Alt,"AimLock local Alt+F9 nao capturado");
c.Begin(GlobalHotkeyAction.AimLock,HotkeyCaptureOrigin.Tools);
c.HandlePhysicalKey(0x10,false,false);c.HandlePhysicalKey(0x10,true,false);
N(c.IsCapturing,"AimLock modifier-only encerrou");
c.HandlePhysicalKey(0x1B,true,false); // libera Escape residual de testes anteriores
c.HandlePhysicalKey(0x1B,false,false);
N(!c.IsCapturing&&commits==5,"AimLock Escape nao cancelou");
c.Dispose();Console.WriteLine("HOTKEY CAPTURE COORDINATOR SMOKE OK");return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
