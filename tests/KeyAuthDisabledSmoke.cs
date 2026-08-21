using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;
using UOPilotNew;

// KeyAuth DESATIVADO (decisão do usuário 2026-08-19: sem venda por enquanto).
// O executável de produção deve abrir SEM login obrigatório, com edição Premium
// (tudo liberado, inclusive Trainer como módulo Premium normal) e com a faixa de
// ativação/expiração oculta. O código KeyAuth continua no projeto; reativar =
// LicenseConfig.KeyAuthEnabled=true.
class KeyAuthDisabledSmoke {
    static IEnumerable<Control> All(Control root){foreach(Control c in root.Controls){yield return c;foreach(Control n in All(c))yield return n;}}
    static T Field<T>(Type type,object instance,string name,BindingFlags flags) where T:class {FieldInfo f=type.GetField(name,flags);if(f==null)return null;return f.GetValue(instance) as T;}
    static void Need(bool ok,string what){if(!ok)throw new Exception("KeyAuth desativado: "+what);}
    [STAThread]
    static int Main(string[] args){
        Form form=null;
        try{
            Assembly app=Assembly.LoadFrom(args[0]);
            Type main=app.GetType("UOPilotNew.MainForm",true);
            Type cfg=app.GetType("UOPilotNew.LicenseConfig",true);
            BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
            Need((bool)cfg.GetField("KeyAuthEnabled",BindingFlags.Public|BindingFlags.Static).GetValue(null)==false,"LicenseConfig.KeyAuthEnabled deveria estar false");
            form=(Form)main.GetConstructor(Type.EmptyTypes).Invoke(null);
            form.Show();Application.DoEvents();
            object editionGate=main.GetField("editionGate",hidden).GetValue(form);
            Need((bool)editionGate.GetType().GetProperty("IsPremium").GetValue(editionGate,null),"edição deveria ser Premium (tudo liberado)");
            Need(main.GetField("licenseProvider",hidden).GetValue(form)==null,"licenseProvider deveria ser null (KeyAuth não criado)");
            CheckBox master=Field<CheckBox>(main,form,"master",hidden);
            Need(master!=null&&master.Enabled,"Heal (master) deveria estar habilitado");
            CheckBox pushLoot=Field<CheckBox>(main,form,"pushLootEnabled",hidden);
            Need(pushLoot!=null&&pushLoot.Enabled,"Push Loot deveria estar habilitado");
            CheckBox moveEnable=Field<CheckBox>(main,form,"moveEnable",hidden);
            Need(moveEnable!=null&&moveEnable.Enabled,"Move deveria estar habilitado");
            Need(!EditionGate.ModuleDisabled(LicenseModule.Trainer),"Trainer não deveria estar desativado globalmente (ModuleDisabled)");
            Need(new EditionGate(new PremiumPlanProvider()).IsAllowed(LicenseModule.Trainer),"Premium deveria liberar Trainer");
            Control buyNow=Field<Control>(main,form,"buyNowButton",hidden);
            Control activate=Field<Control>(main,form,"activateStripButton",hidden);
            Control expiry=Field<Control>(main,form,"licenseExpiryLabel",hidden);
            Need(buyNow!=null&&!buyNow.Visible,"BUY NOW deveria estar oculto");
            Need(activate!=null&&!activate.Visible,"ATIVAR deveria estar oculto");
            Need(expiry!=null&&!expiry.Visible,"label de expiração deveria estar oculto");
            Console.WriteLine("KEYAUTH DISABLED SMOKE OK: app abre Premium sem login, Heal/Push Loot/Move/Trainer liberados, faixa de ativação/expiração oculta.");
            return 0;
        }catch(Exception ex){
            Console.Error.WriteLine("KEYAUTH DISABLED SMOKE FAIL: "+ex);
            return 1;
        }finally{
            if(form!=null)form.Dispose();
        }
    }
}