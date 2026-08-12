using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using UOPilotNew;

class MainFormSecuritySmoke {
    sealed class Platform:IGlobalHotkeyPlatform {public bool Register(IntPtr h,int id,int m,int k){return true;}public bool Unregister(IntPtr h,int id){return true;}public int LastError{get{return 0;}}}
    static void Need(bool ok,string message){if(!ok)throw new Exception(message);}
    static IEnumerable<Control> All(Control root){foreach(Control c in root.Controls){yield return c;foreach(Control n in All(c))yield return n;}}
    static int TextCount(Control root,string text){int n=0;foreach(Control c in All(root))if(String.Equals(c.Text,text,StringComparison.OrdinalIgnoreCase))n++;return n;}
    static bool HasText(Control root,string text){foreach(Control c in All(root))if(c.Text.IndexOf(text,StringComparison.OrdinalIgnoreCase)>=0)return true;return false;}
    static T Field<T>(Type type,object instance,string name,BindingFlags flags) where T:class {FieldInfo f=type.GetField(name,flags);Need(f!=null,"campo esperado ausente: "+name);return f.GetValue(instance) as T;}
    [STAThread]
    static int Main(string[] args){Form form=null;try{
        Assembly app=Assembly.LoadFrom(args[0]);Type main=app.GetType("UOPilotNew.MainForm",true);BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        Need(main.GetField("moduleCombo",hidden)==null,"module selector legado ainda existe");
        Need(main.GetConstructor(hidden,null,new Type[]{typeof(IGlobalHotkeyPlatform)},null)!=null,"construtor de smoke single-arg ausente");
        ConstructorInfo ctor=main.GetConstructor(hidden,null,new Type[]{typeof(IGlobalHotkeyPlatform),typeof(IPlanProvider)},null);Need(ctor!=null,"construtor de smoke com provider ausente");form=(Form)ctor.Invoke(new object[]{new Platform(),new FakePlanProvider(Edition.Free)});form.Show();Application.DoEvents();
        Need(main.GetField("status",hidden).GetValue(form)==null&&main.GetField("f12Help",hidden).GetValue(form)==null,"footer/status final legado ainda existe");
        Array nav=(Array)main.GetField("navigationButtons",hidden).GetValue(form);Panel[] pages=(Panel[])main.GetField("contentPanels",hidden).GetValue(form);Need(nav.Length==7&&pages.Length==7,"UI não possui 7 ClassicNavButton/páginas");
        for(int i=0;i<7;i++)Need(nav.GetValue(i)!=null&&nav.GetValue(i).GetType().Name=="ClassicNavButton","navegação "+i+" não é ClassicNavButton");
        int visible=0;foreach(Panel p in pages)if(p.Visible)visible++;Need(visible==1,"deve haver exatamente uma página visível");

        CheckBox[] general=(CheckBox[])main.GetField("generalEnable",hidden).GetValue(form);Need(general.Length==4,"General não possui 4 toggles");foreach(CheckBox t in general)Need(t.GetType().Name=="ClassicToggleButton"&&t.Text=="Start","toggle General não iniciou em Start");Need(main.GetMethod("GeneralToggleChanged",hidden)!=null,"toggles General não possuem transição Start/Stop");
        CheckBox master=Field<CheckBox>(main,form,"master",hidden);Need(master.GetType().Name=="ClassicToggleButton"&&master.Text=="Start Heal","master Heal atual ausente");CheckBox[] rules=(CheckBox[])main.GetField("active",hidden).GetValue(form);Need(!master.Checked,"Heal deve iniciar off");foreach(CheckBox r in rules)Need(r.Enabled,"controles das regras devem ficar habilitados com master off");

        NumericUpDown cycle=Field<NumericUpDown>(main,form,"fishingCycleLimit",hidden);Control fishingStart=Field<Control>(main,form,"fishingStart",hidden);Need(cycle!=null&&fishingStart.Text=="Pescar","Fishing v12 sem CycleLimit/Pescar");Need(!HasText(pages[2],"Testar 1 ciclo")&&!HasText(pages[2],"Iniciar"),"Fishing contém ações legadas");
        NumericUpDown hold=Field<NumericUpDown>(main,form,"pushLootHold",hidden);TextBox toolsHotkey=Field<TextBox>(main,form,"toolsHotkeyCapture",hidden);Need(hold!=null&&toolsHotkey.Cursor==Cursors.Hand,"Tools sem hold Numeric/hotkey direta");
        Need(TextCount(pages[4],"Alterar")==0&&TextCount(pages[4],"Limpar")==0&&TextCount(pages[6],"Alterar")==0&&TextCount(pages[6],"Limpar")==0,"Hotkeys ainda possuem botões Alterar/Limpar");TextBox[] captures=(TextBox[])main.GetField("hotkeyCapture",hidden).GetValue(form);foreach(TextBox c in captures)Need(c.Cursor==Cursors.Hand,"campo de hotkey não é clicável");
        bool menuFound=false;foreach(Control c in All(form))if(c.GetType().Name=="ClassicMenuButton"){menuFound=true;break;}Need(menuFound&&main.GetField("pinIndicator",hidden)!=null,"menu ⋮ de três pontos ou pin ausente");

        // ---- Edition gate UI checks (default FREE) ----
        object gate=main.GetField("editionGate",hidden).GetValue(form);Need(gate!=null,"editionGate ausente");
        Need(gate.GetType().GetProperty("Edition").GetValue(gate,null).ToString()=="Free","default deve ser Free");
        object provider=gate.GetType().GetProperty("Provider").GetValue(gate,null);Need(provider.GetType().Name=="FakePlanProvider","provider deve ser fake testável");
        PropertyInfo navBlocked=nav.GetValue(0).GetType().GetProperty("Blocked",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
        bool[] expectBlocked={false,true,true,true,true,false,false};
        for(int i=0;i<7;i++)Need((bool)navBlocked.GetValue(nav.GetValue(i),null)==expectBlocked[i],"estado de bloqueio do nav "+i+" incorreto na versão gratuita");
        Label[] notices=(Label[])main.GetField("editionNotices",hidden).GetValue(form);Need(notices!=null&&notices.Length==7,"editionNotices ausente");
        MethodInfo selectPage=main.GetMethod("SelectContentForSmoke",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);
        for(int i=0;i<7;i++){selectPage.Invoke(form,new object[]{i});Application.DoEvents();bool premium=i>=1&&i<=4;if(premium)Need(notices[i]!=null&&notices[i].Visible&&notices[i].Text.IndexOf("Bloqueado na versão gratuita",StringComparison.Ordinal)>=0,"aviso de bloqueio ausente na página "+i);else Need(notices[i]==null||!notices[i].Visible,"página livre "+i+" não deve exibir aviso de bloqueio");}
        Need(!master.Enabled,"Heal master deve estar desabilitado na versão gratuita");
        Need(((CheckBox)main.GetField("pushLootEnabled",hidden).GetValue(form)).Enabled==false,"Push Loot checkbox deve estar desabilitado na versão gratuita");
        Need(main.GetMethod("ApplyEditionUi",hidden)!=null&&main.GetMethod("EditionBlocked",hidden)!=null,"helpers de edition ausentes");
        // hotkeys/emergência permanecem livres
        foreach(CheckBox t in general)Need(t.Enabled,"General deve permanecer acessível na versão gratuita");
        foreach(TextBox c in captures)Need(c.Enabled,"edição de hotkeys deve permanecer acessível na versão gratuita");
        // perfil ativo: módulos premium têm starts desabilitados
        main.GetField("profileActive",hidden).SetValue(form,true);
        main.GetMethod("UpdateFishingControls",hidden).Invoke(form,null);main.GetMethod("UpdateTrainerUi",hidden).Invoke(form,null);
        Need(!fishingStart.Enabled,"Pescar deve estar desabilitado na versão gratuita mesmo com perfil ativo");
        Need(!((CheckBox)main.GetField("fishingEnable",hidden).GetValue(form)).Enabled,"Ativar Auto Fishing deve estar desabilitado na versão gratuita");
        Need(!((CheckBox)main.GetField("slimeEnable",hidden).GetValue(form)).Enabled&&!((CheckBox)main.GetField("monkEnable",hidden).GetValue(form)).Enabled,"Slime/Monk devem estar desabilitados na versão gratuita");

        // ---- Edition gate runtime checks (start recusado, zero worker) ----
        master.Checked=true;Application.DoEvents();
        Need(!(bool)main.GetField("masterEnabled",hidden).GetValue(form),"Heal não deve habilitar na versão gratuita");
        Need(!(bool)main.GetField("running",hidden).GetValue(form),"worker Heal não deve rodar na versão gratuita");
        main.GetMethod("StartFishing",hidden).Invoke(form,new object[]{false});
        object fishingController=main.GetField("fishingController",hidden).GetValue(form);
        Need(!(bool)fishingController.GetType().GetProperty("IsRunning").GetValue(fishingController,null),"Fishing worker não deve iniciar na versão gratuita");
        main.GetMethod("StartSlime",hidden).Invoke(form,new object[]{false});
        object slimeController=main.GetField("slimeController",hidden).GetValue(form);
        Need(!(bool)slimeController.GetType().GetProperty("IsRunning").GetValue(slimeController,null),"Slime worker não deve iniciar na versão gratuita");
        main.GetMethod("StartMonk",hidden).Invoke(form,null);
        object monkController=main.GetField("monkController",hidden).GetValue(form);
        Need(!(bool)monkController.GetType().GetProperty("IsRunning").GetValue(monkController,null),"Monk worker não deve iniciar na versão gratuita");
        main.GetMethod("StartPushLootFromCursor",hidden).Invoke(form,null);
        object pushLootController=main.GetField("pushLootController",hidden).GetValue(form);
        Need(!(bool)pushLootController.GetType().GetProperty("IsRunning").GetValue(pushLootController,null),"Push Loot worker não deve iniciar na versão gratuita");
        Label pushLootStatus=Field<Label>(main,form,"pushLootStatus",hidden);Need(pushLootStatus.Text.IndexOf(EditionGate.BlockMessage,StringComparison.OrdinalIgnoreCase)>=0,"Push Loot deve reportar 'Disponível na versão Premium'");
        main.GetMethod("GlobalHotkeyTriggered",hidden).Invoke(form,new object[]{GlobalHotkeyAction.PushLoot});Application.DoEvents();
        Need(!(bool)pushLootController.GetType().GetProperty("IsRunning").GetValue(pushLootController,null),"Push Loot via hotkey não deve iniciar na versão gratuita");
        object trainerInput=main.GetField("trainerInput",hidden).GetValue(form);
        Need(!(bool)trainerInput.GetType().GetProperty("IsRunning").GetValue(trainerInput,null)&&!(bool)main.GetField("trainerRunning",hidden).GetValue(form),"nenhum worker de Trainer deve iniciar na versão gratuita");

        MethodInfo select=main.GetMethod("SelectContentForSmoke",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);FieldInfo selected=main.GetField("selectedContentIndex",hidden);PropertyInfo activity=nav.GetValue(0).GetType().GetProperty("Activity",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);object before=activity.GetValue(nav.GetValue(0),null);select.Invoke(form,new object[]{4});Need((int)selected.GetValue(form)==4,"seleção de página falhou");Need(Object.Equals(before,activity.GetValue(nav.GetValue(0),null)),"seleção de página mudou active");
        form.Size=new Size(320,600);Application.DoEvents();Need(form.Width==320&&form.Height==600,"resize 320 falhou");form.Size=new Size(600,600);Application.DoEvents();Need(form.Width==600,"resize 600 falhou");

        // STOP ALL continua livre e obrigatório na versão gratuita
        main.GetField("masterEnabled",hidden).SetValue(form,true);main.GetField("running",hidden).SetValue(form,true);main.GetField("fishingEnabled",hidden).SetValue(form,true);main.GetField("trainerRunning",hidden).SetValue(form,true);main.GetField("slimeEnabled",hidden).SetValue(form,true);main.GetField("monkEnabled",hidden).SetValue(form,true);Field<CheckBox>(main,form,"pushLootEnabled",hidden).Checked=true;general[0].Checked=true;master.Checked=true;Field<CheckBox>(main,form,"fishingEnable",hidden).Checked=true;
        main.GetMethod("StopAllF12",hidden).Invoke(form,null);Application.DoEvents();
        Need(!(bool)main.GetField("masterEnabled",hidden).GetValue(form)&&!(bool)main.GetField("running",hidden).GetValue(form),"STOP não limpou Heal");Need(!(bool)main.GetField("fishingEnabled",hidden).GetValue(form)&&!(bool)main.GetField("trainerRunning",hidden).GetValue(form),"STOP não limpou Fishing/Trainer");Need(!(bool)main.GetField("slimeEnabled",hidden).GetValue(form)&&!(bool)main.GetField("monkEnabled",hidden).GetValue(form),"STOP não limpou Trainer states");foreach(CheckBox t in general)Need(!t.Checked&&t.Text=="Start","STOP não limpou General");object pushController=main.GetField("pushLootController",hidden).GetValue(form);Need(!(bool)pushController.GetType().GetProperty("IsRunning").GetValue(pushController,null),"STOP não limpou PushLoot");

        // ---- Fake Premium libera ----
        provider.GetType().GetProperty("Edition").SetValue(provider,Edition.Premium,null);
        main.GetMethod("ApplyEditionUi",hidden).Invoke(form,null);main.GetMethod("RefreshAutomationStateUi",hidden).Invoke(form,null);Application.DoEvents();
        Need(gate.GetType().GetProperty("Edition").GetValue(gate,null).ToString()=="Premium","fake deveria estar Premium");
        Need(master.Enabled,"Heal master deve reabilitar na versão Premium");
        Need(((CheckBox)main.GetField("slimeEnable",hidden).GetValue(form)).Enabled&&((CheckBox)main.GetField("monkEnable",hidden).GetValue(form)).Enabled,"Slime/Monk devem reabilitar na versão Premium");
        Need(((CheckBox)main.GetField("fishingEnable",hidden).GetValue(form)).Enabled&&fishingStart.Enabled,"Fishing deve reabilitar na versão Premium (perfil ativo)");
        Need(!(bool)navBlocked.GetValue(nav.GetValue(1),null),"nav Heal deve sair do bloqueio na versão Premium");
        master.Checked=true;Application.DoEvents();
        Need((bool)main.GetField("masterEnabled",hidden).GetValue(form),"Heal master deve habilitar na versão Premium");
        Need(!(bool)main.GetField("running",hidden).GetValue(form),"sem geometria/perfil válido, Heal ainda não deve rodar");
        Console.WriteLine("MAINFORM SECURITY SMOKE OK: contrato UI v12, edição FREE/Premium, bloqueio de starts e STOP ALL validados.");return 0;
    }catch(Exception ex){Console.Error.WriteLine("MAINFORM SECURITY FAIL: "+ex);return 1;}finally{if(form!=null)form.Dispose();}}
}
