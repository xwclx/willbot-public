using System;
using System.Reflection;
using System.Windows.Forms;
using UOPilotNew;

class MainFormLocalHotkeyFallbackSmoke {
    sealed class Platform:IGlobalHotkeyPlatform {public bool Register(IntPtr h,int id,int m,int k){return true;}public bool Unregister(IntPtr h,int id){return true;}public int LastError{get{return 0;}}}
    static void Need(bool value,string message){if(!value)throw new Exception(message);}
    [STAThread]
    static int Main(string[] args){
        Form form=null;
        try{
            Assembly app=Assembly.LoadFrom(args[0]);Type main=app.GetType("UOPilotNew.MainForm",true);BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
            // Construtor de bypass (true) para o smoke não disparar o login
            // obrigatório (modo "autenticado fake" isolado de produção).
            ConstructorInfo ctor=main.GetConstructor(hidden,null,new Type[]{typeof(IGlobalHotkeyPlatform),typeof(bool)},null);form=(Form)ctor.Invoke(new object[]{new Platform(),true});form.Show();Application.DoEvents();
            main.GetField("hookInstalled",hidden).SetValue(form,false);
            FieldInfo save=main.GetField("hotkeySettingsSave",hidden);save.SetValue(form,new HotkeySettingsSave(delegate(Settings ignored,out string error){error="";return true;}));
            MethodInfo begin=main.GetMethod("BeginHotkeyCapture",hidden),process=main.GetMethod("ProcessCmdKey",hidden),configured=main.GetMethod("ConfiguredBinding",hidden);
            object coordinator=main.GetField("hotkeyCaptureCoordinator",hidden).GetValue(form),manager=main.GetField("globalHotkeyManager",hidden).GetValue(form),supervisor=main.GetField("automationSupervisor",hidden).GetValue(form);
            Type actionType=app.GetType("UOPilotNew.GlobalHotkeyAction",true),originType=app.GetType("UOPilotNew.HotkeyCaptureOrigin",true);object pause=Enum.Parse(actionType,"PauseExceptHeal"),push=Enum.Parse(actionType,"PushLoot"),hotkeys=Enum.Parse(originType,"Hotkeys");
            begin.Invoke(form,new object[]{pause,hotkeys});Message message=new Message();object[] cmd={message,Keys.Control|Keys.A};Need((bool)process.Invoke(form,cmd),"Ctrl+A local não foi consumido");GlobalHotkeyBinding binding=(GlobalHotkeyBinding)configured.Invoke(form,new object[]{pause});Need(binding.VirtualKey==(int)Keys.A&&binding.Modifiers==GlobalHotkeyModifiers.Ctrl,"Ctrl+A local perdeu modificador");
            begin.Invoke(form,new object[]{push,hotkeys});cmd=new object[]{message,Keys.Menu|Keys.Alt};Need((bool)process.Invoke(form,cmd),"Alt isolado não foi consumido");Need((bool)coordinator.GetType().GetProperty("IsCapturing").GetValue(coordinator,null),"modifier-only encerrou captura");cmd=new object[]{message,Keys.Alt|Keys.F8};Need((bool)process.Invoke(form,cmd),"Alt+F8 local não foi consumido");binding=(GlobalHotkeyBinding)configured.Invoke(form,new object[]{push});Need(binding.VirtualKey==(int)Keys.F8&&binding.Modifiers==GlobalHotkeyModifiers.Alt,"Alt+F8 local perdeu modificador");
            begin.Invoke(form,new object[]{pause,hotkeys});string before=supervisor.GetType().GetProperty("State").GetValue(supervisor,null).ToString();Need(!(bool)manager.GetType().GetMethod("HandleAction").Invoke(manager,new object[]{pause})||supervisor.GetType().GetProperty("State").GetValue(supervisor,null).ToString()==before,"ação runtime ocorreu durante captura");Need((bool)coordinator.GetType().GetProperty("IsCapturing").GetValue(coordinator,null),"runtime encerrou captura");cmd=new object[]{message,Keys.Escape};Need((bool)process.Invoke(form,cmd)&&!(bool)coordinator.GetType().GetProperty("IsCapturing").GetValue(coordinator,null),"Escape local não cancelou");
            Console.WriteLine("MAINFORM LOCAL HOTKEY FALLBACK SMOKE OK: Ctrl+A, Alt+F8, modifier-only, Escape e suppressão runtime.");return 0;
        }catch(Exception ex){Console.Error.WriteLine("MAINFORM LOCAL HOTKEY FALLBACK FAIL: "+ex);return 1;}finally{if(form!=null)form.Dispose();}
    }
}
