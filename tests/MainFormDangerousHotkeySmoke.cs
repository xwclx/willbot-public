using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;
using UOPilotNew;

// Smoke de segurança das hotkeys globais no MainForm:
//  1. Carregar um binding legado perigoso (Push Loot = "1" / VK 0x31 / sem
//     modificador) NÃO registra a tecla no sistema (nada rouba o "1" da
//     digitação), marca o estado como Bloqueada e loga aviso via ReRegisterAll.
//  2. Apply/Validate recusam tecla de digitação sem modificador com mensagem
//     clara em PT-BR.
//  3. Ctrl+1 continua válido e F12 (StopAll) puro continua registrado.
class MainFormDangerousHotkeySmoke {
    sealed class TrackingPlatform:IGlobalHotkeyPlatform {
        public readonly List<int> Chords=new List<int>();
        public bool Register(IntPtr h,int id,int m,int k){Chords.Add((m<<16)|k);return true;}
        public bool Unregister(IntPtr h,int id){return true;}
        public int LastError{get{return 0;}}
    }
    static void Need(bool value,string message){if(!value)throw new Exception(message);}
    const int ModNoRepeat=0x4000; // Native.MOD_NOREPEAT (classe internal)
    static bool HasPureKey(List<int> chords,int vk){foreach(int c in chords)if((c&0xFFFF)==vk&&(c>>16)==ModNoRepeat)return true;return false;}
    static object Make(Type ghbType,Type modsType,int vk,string mods){object b=Activator.CreateInstance(ghbType);ghbType.GetField("Enabled").SetValue(b,true);ghbType.GetField("VirtualKey").SetValue(b,vk);ghbType.GetField("Modifiers").SetValue(b,Enum.Parse(modsType,mods));return b;}
    [STAThread]
    static int Main(string[] args){
        Form form=null;
        try{
            Assembly app=Assembly.LoadFrom(args[0]);Type main=app.GetType("UOPilotNew.MainForm",true);BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
            Type actionType=app.GetType("UOPilotNew.GlobalHotkeyAction",true);
            Type modsType=app.GetType("UOPilotNew.GlobalHotkeyModifiers",true);
            Type ghbType=app.GetType("UOPilotNew.GlobalHotkeyBinding",true);
            Type statusType=app.GetType("UOPilotNew.GlobalHotkeyStatus",true);
            object none=Enum.Parse(modsType,"None"),ctrl=Enum.Parse(modsType,"Ctrl"),stop=Enum.Parse(actionType,"StopAll"),push=Enum.Parse(actionType,"PushLoot");
            object blocked=Enum.Parse(statusType,"Blocked");
            ConstructorInfo ctor=main.GetConstructor(hidden,null,new Type[]{typeof(IGlobalHotkeyPlatform),typeof(IPlanProvider)},null);Need(ctor!=null,"construtor smoke ausente");
            TrackingPlatform platform=new TrackingPlatform();
            form=(Form)ctor.Invoke(new object[]{platform,new FakePlanProvider(Edition.Free)});
            FieldInfo save=main.GetField("hotkeySettingsSave",hidden);save.SetValue(form,new HotkeySettingsSave(delegate(Settings ignored,out string error){error="";return true;}));
            form.Show();Application.DoEvents();
            object manager=main.GetField("globalHotkeyManager",hidden).GetValue(form);
            MethodInfo applyManager=manager.GetType().GetMethod("Apply");
            MethodInfo loadOne=manager.GetType().GetMethod("LoadBindingWithoutRegister");
            MethodInfo revalidate=main.GetMethod("RevalidateRuntimeHotkeys",hidden);
            MethodInfo apply=main.GetMethod("ApplyAndPersistHotkey",hidden);
            MethodInfo validate=main.GetMethod("ValidateGlobalHotkey",hidden);
            MethodInfo status=manager.GetType().GetMethod("Status",new Type[]{actionType});
            // Referência: F12 puro como StopAll continua válido (Apply re-registra mesmo com Active).
            object[] stopArgs=new object[]{stop,Make(ghbType,modsType,0x7B,"None"),null};
            Need((bool)applyManager.Invoke(manager,stopArgs),"StopAll F12 puro recusado pelo Apply");
            Need(HasPureKey(platform.Chords,0x7B),"StopAll F12 puro nao registrado (F-keys sem modificador seguem ok)");
            // Hermeticidade: independente do config real carregado na máquina,
            // garantir Push Loot sem registro antes de validar a carga legada.
            object[] disableArgs=new object[]{push,null};
            Need((bool)manager.GetType().GetMethod("Disable").Invoke(manager,disableArgs),"PushLoot nao pode ser desativado para o teste");
            // Configuração legada perigosa: Push Loot = tecla "1" (VK 0x31) sem modificador.
            object dangerous=Make(ghbType,modsType,0x31,"None");
            object[] loadArgs=new object[]{push,dangerous,null};
            Need((bool)loadOne.Invoke(manager,loadArgs),"load do binding perigoso falhou");
            revalidate.Invoke(form,null); // ReRegisterAll: deve recusar e logar aviso
            Need(status.Invoke(manager,new object[]{push}).ToString()==blocked.ToString(),"PushLoot perigoso nao marcado como bloqueado");
            Need(!HasPureKey(platform.Chords,0x31),"tecla de digitacao '1' foi registrada no sistema");
            // Aplicar Ctrl+1 funciona; aplicar "1" puro recusa com mensagem clara.
            object ctrlBinding=Make(ghbType,modsType,0x31,"Ctrl");
            object[] applyArgs=new object[]{push,ctrlBinding,null};
            Need((bool)apply.Invoke(form,applyArgs),"Ctrl+1 recusado no apply");
            Need(status.Invoke(manager,new object[]{push}).ToString()=="Registered","Ctrl+1 nao registrou no runtime");
            int chordCount=platform.Chords.Count;
            object[] badArgs=new object[]{push,dangerous,null};
            Need(!(bool)apply.Invoke(form,badArgs),"apply do digito puro foi aceito");
            string badError=(string)badArgs[2];
            Need(badError.IndexOf("sem modificador",StringComparison.OrdinalIgnoreCase)>=0,"mensagem de bloqueio ausente no apply: "+badError);
            Need(platform.Chords.Count==chordCount,"apply perigoso registrou a tecla no sistema");
            // ValidateGlobalHotkey também bloqueia com a mesma mensagem.
            object[] vBad=new object[]{push,dangerous,null};
            Need(!(bool)validate.Invoke(form,vBad),"validate do digito puro foi aceito");
            Need(((string)vBad[2]).IndexOf("sem modificador",StringComparison.OrdinalIgnoreCase)>=0,"mensagem de bloqueio ausente no validate");
            object[] vGood=new object[]{push,ctrlBinding,null};
            Need((bool)validate.Invoke(form,vGood),"validate do Ctrl+1 foi recusado");
            // Trava Mira (AimLock) perigosa: tecla de digitação sem modificador
            // bloqueada no load/apply/validate; Ctrl+F9 ok.
            object aim=Enum.Parse(actionType,"AimLock");
            Need((bool)manager.GetType().GetMethod("Disable").Invoke(manager,new object[]{aim,null}),"AimLock nao pode ser desativado para o teste");
            object aimDangerous=Make(ghbType,modsType,0x31,"None");
            object[] aimLoadArgs=new object[]{aim,aimDangerous,null};
            Need((bool)loadOne.Invoke(manager,aimLoadArgs),"load do binding AimLock perigoso falhou");
            revalidate.Invoke(form,null);
            Need(status.Invoke(manager,new object[]{aim}).ToString()==blocked.ToString(),"AimLock perigoso nao marcado como bloqueado");
            Need(!HasPureKey(platform.Chords,0x31),"AimLock registrou a tecla de digitacao '1' no sistema");
            int aimChordBefore=platform.Chords.Count;
            object[] aimBadApply=new object[]{aim,aimDangerous,null};
            Need(!(bool)apply.Invoke(form,aimBadApply),"apply do digito puro AimLock foi aceito");
            Need(((string)aimBadApply[2]).IndexOf("sem modificador",StringComparison.OrdinalIgnoreCase)>=0,"mensagem de bloqueio AimLock ausente no apply");
            Need(platform.Chords.Count==aimChordBefore,"apply AimLock perigoso registrou tecla");
            object[] aimVBad=new object[]{aim,aimDangerous,null};
            Need(!(bool)validate.Invoke(form,aimVBad),"validate do digito puro AimLock foi aceito");
            Need(((string)aimVBad[2]).IndexOf("sem modificador",StringComparison.OrdinalIgnoreCase)>=0,"mensagem de bloqueio AimLock ausente no validate");
            object aimGood=Make(ghbType,modsType,0x74,"Ctrl");
            object[] aimGoodArgs=new object[]{aim,aimGood,null};
            Need((bool)apply.Invoke(form,aimGoodArgs),"Ctrl+F9 AimLock recusado no apply");
            Need(status.Invoke(manager,new object[]{aim}).ToString()=="Registered","AimLock Ctrl+F9 nao registrou no runtime");
            Console.WriteLine("MAINFORM DANGEROUS HOTKEY SMOKE OK: VK49/None bloqueado em load/apply/validate, Ctrl+1 ok, F12 puro preservado, sistema nao roubado.");return 0;
        }catch(Exception ex){Console.Error.WriteLine("MAINFORM DANGEROUS HOTKEY FAIL: "+ex);return 1;}finally{if(form!=null)form.Dispose();}
    }
}
