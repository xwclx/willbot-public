using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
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
    // Verifica que `caller` invoca `callee` passando o literal booleano `arg`
    // (ldc.i4.0 = false, ldc.i4.1 = true) imediatamente antes do call/callvirt.
    static bool CallsBoolOverload(MethodInfo caller,MethodInfo callee,bool arg){
        if(caller==null||callee==null)return false;
        MethodBody body=caller.GetMethodBody();if(body==null)return false;
        byte[] il=body.GetILAsByteArray();int token=callee.MetadataToken;byte ldc=arg?(byte)0x17:(byte)0x16;
        for(int i=0;i+5<=il.Length;i++){if(il[i]!=ldc)continue;if(il[i+1]==0x28||il[i+1]==0x6F){if(BitConverter.ToInt32(il,i+2)==token)return true;}}
        return false;
    }
    [STAThread]
    static int Main(string[] args){Form form=null;try{
        Assembly app=Assembly.LoadFrom(args[0]);Type main=app.GetType("UOPilotNew.MainForm",true);BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        Need(main.GetField("moduleCombo",hidden)==null,"module selector legado ainda existe");
        Need(main.GetConstructor(hidden,null,new Type[]{typeof(IGlobalHotkeyPlatform)},null)!=null,"construtor de smoke single-arg ausente");
        ConstructorInfo ctor=main.GetConstructor(hidden,null,new Type[]{typeof(IGlobalHotkeyPlatform),typeof(IPlanProvider)},null);Need(ctor!=null,"construtor de smoke com provider ausente");form=(Form)ctor.Invoke(new object[]{new Platform(),new FakePlanProvider(Edition.Free)});form.Show();Application.DoEvents();
        // ---- Janela padrão do Windows (barra de título nativa revertida) ----
        // O usuário pediu a janela NATIVA: FormBorderStyle.Sizable com a barra de
        // título do Windows. A barra custom (ClassicCaptionButton, WM_NCHITTEST e
        // Region recortada do topo) NÃO deve existir mais. O header custom de 42px
        // com HeaderLogoPanel + logo + menu ⋮ permanece como conteúdo da janela.
        Need(form.FormBorderStyle==FormBorderStyle.Sizable,"janela deveria usar a barra de título NATIVA do Windows (FormBorderStyle.Sizable), não None/custom");
        Need(main.GetField("captionMinimize",hidden)==null&&main.GetField("captionMaximize",hidden)==null&&main.GetField("captionClose",hidden)==null,"botões de janela customizados (ClassicCaptionButton) ainda existem na barra");
        Need(main.GetMethod("TitleBarHitTest",BindingFlags.Instance|BindingFlags.NonPublic)==null,"TitleBarHitTest (WM_NCHITTEST custom) ainda existe no MainForm");
        Need(form.Region==null,"janela não deveria ter Region recortada (topo recortado revertido)");
        // ---- MP abaixo do HP (faixa operacional de coluna única, v19) ----
        Label hpStrip=Field<Label>(main,form,"hpState",hidden),mpStrip=Field<Label>(main,form,"mpState",hidden);
        Need(hpStrip!=null&&mpStrip!=null,"hpState/mpState ausentes na faixa operacional");
        Need(mpStrip.Top>hpStrip.Top,"MP não ficou abaixo do HP na faixa operacional");
        // Com o botão "Detectar" ao lado da barra de Vida (v23), o HP vive num
        // painel aninhado: comparação por posição absoluta na tela garante que
        // MP ainda fica na mesma coluna do HP, logo abaixo.
        Point hpOrigin=hpStrip.Parent==null?Point.Empty:hpStrip.Parent.PointToScreen(hpStrip.Location);
        Point mpOrigin=mpStrip.Parent==null?Point.Empty:mpStrip.Parent.PointToScreen(mpStrip.Location);
        Need(hpOrigin.X==mpOrigin.X,"HP/MP não compartilham coluna/alinhamento (MP deveria ficar logo abaixo do HP)");
        Button detectBtn=(Button)main.GetField("detectBarsButton",hidden).GetValue(form);
        Need(detectBtn!=null,"botão 'Detectar' ausente ao lado da barra de Vida");
        Need(detectBtn.Parent==hpStrip.Parent&&detectBtn.Left>hpStrip.Left,
             "botão 'Detectar' deveria ficar à direita da barra de Vida");
        Need(main.GetField("buyNowButton",hidden).GetValue(form)!=null,
             "botão BUY NOW ausente abaixo do STOP ALL");
        Need(main.GetField("activateStripButton",hidden).GetValue(form)!=null,
             "botão ATIVAR ausente abaixo do BUY NOW");
        Need(main.GetField("licenseExpiryLabel",hidden).GetValue(form)!=null,
             "label de expiração da licença ausente na faixa operacional");
        Need(main.GetField("status",hidden).GetValue(form)==null&&main.GetField("f12Help",hidden).GetValue(form)==null,"footer/status final legado ainda existe");
        Array nav=(Array)main.GetField("navigationButtons",hidden).GetValue(form);Panel[] pages=(Panel[])main.GetField("contentPanels",hidden).GetValue(form);Need(nav.Length==7&&pages.Length==7,"UI não possui 7 ClassicNavButton/páginas");
        for(int i=0;i<7;i++)Need(nav.GetValue(i)!=null&&nav.GetValue(i).GetType().Name=="ClassicNavButton","navegação "+i+" não é ClassicNavButton");
        // ---- Ícones de navegação embutidos (v14) ----
        Type navType=nav.GetValue(0).GetType();
        FieldInfo artVersion=navType.GetField("ArtVersion",BindingFlags.Public|BindingFlags.Static);
        Need(artVersion!=null&&(int)artVersion.GetValue(null)>=4,"ArtVersion de ClassicNavButton não publicado/atualizado (v14)");
        string[] iconResources={"Willbot.Icons.General","Willbot.Icons.Heal","Willbot.Icons.AutoFishing","Willbot.Icons.Trainer","Willbot.Icons.Tools","Willbot.Icons.Debug","Willbot.Icons.Hotkeys"};
        string[] manifestResources=app.GetManifestResourceNames();
        foreach(string resource in iconResources)Need(Array.IndexOf(manifestResources,resource)>=0,"recurso de ícone ausente: "+resource);
        foreach(string resource in iconResources){
            bool autoOrTrainer=resource=="Willbot.Icons.AutoFishing"||resource=="Willbot.Icons.Trainer";
            using(System.IO.Stream stream=app.GetManifestResourceStream(resource)){
                Need(stream!=null,"recurso de ícone não decodifica stream: "+resource);
                using(Bitmap icon=new Bitmap(stream)){
                    Need(icon.Width==92&&icon.Height==92,"ícone "+resource+" deve ser 92x92");
                    Need(icon.PixelFormat==PixelFormat.Format32bppArgb,"ícone "+resource+" deve ser Format32bppArgb");
                    // near border: cantos e pontos médios das bordas não podem ter fundo opaco
                    Point[] border={new Point(1,1),new Point(90,1),new Point(1,90),new Point(90,90),new Point(46,1),new Point(46,90),new Point(1,46),new Point(90,46)};
                    int borderOpaque=0;foreach(Point p in border)if(icon.GetPixel(p.X,p.Y).A>=80)borderOpaque++;
                    Need(borderOpaque<=1,"ícone "+resource+" ainda possui fundo opaco na borda");
                    if(autoOrTrainer)Need(borderOpaque==0,"ícone "+resource+" com fundo opaco predominante no quadrado");
                    // centro (quadrado 24x24) precisa conter conteúdo do ícone
                    int centerOpaque=0;for(int py=34;py<58;py++)for(int px=34;px<58;px++)if(icon.GetPixel(px,py).A>128)centerOpaque++;
                    Need(centerOpaque>32,"ícone "+resource+" sem conteúdo no quadrado central");
                }
            }
        }
        // ---- Logo do header e ícone do aplicativo (v15) ----
        string[] brandResources={"Willbot.Icons.Logo","Willbot.Icons.AppIcon"};
        foreach(string resource in brandResources)Need(Array.IndexOf(manifestResources,resource)>=0,"recurso de marca ausente: "+resource);
        using(System.IO.Stream logoStream=app.GetManifestResourceStream("Willbot.Icons.Logo")){
            Need(logoStream!=null,"recurso logo não decodifica stream");
            using(Bitmap logo=new Bitmap(logoStream)){
                Need(logo.PixelFormat==PixelFormat.Format32bppArgb,"logo do header deve ser Format32bppArgb");
                Need(logo.Width>=64&&logo.Height>=32,"logo do header deve estar em grade >= 96x64");
                // cantos e pontos médios das bordas sem fundo preto opaco
                Point[] border={new Point(0,0),new Point(logo.Width-1,0),new Point(0,logo.Height-1),new Point(logo.Width-1,logo.Height-1),new Point(logo.Width/2,0),new Point(logo.Width/2,logo.Height-1),new Point(0,logo.Height/2),new Point(logo.Width-1,logo.Height/2)};
                int borderOpaque=0;foreach(Point p in border)if(logo.GetPixel(p.X,p.Y).A>=80)borderOpaque++;
                Need(borderOpaque==0,"logo do header ainda possui fundo preto opaco nas bordas");
                // conteúdo dourado presente na área central
                int logoContent=0;for(int py=logo.Height/4;py<3*logo.Height/4;py++)for(int px=logo.Width/4;px<3*logo.Width/4;px++)if(logo.GetPixel(px,py).A>128)logoContent++;
                Need(logoContent>32,"logo do header sem conteúdo central");
            }
        }
        using(System.IO.Stream iconStream=app.GetManifestResourceStream("Willbot.Icons.AppIcon")){
            Need(iconStream!=null,"recurso app.ico não decodifica stream");
            using(Icon appIcon=new Icon(iconStream)){
                Need(appIcon.Width>0&&appIcon.Height>0,"app.ico inválido ao carregar como System.Drawing.Icon");
            }
            iconStream.Position=0;
            using(System.IO.BinaryReader reader=new System.IO.BinaryReader(iconStream)){
                int reserved=reader.ReadUInt16(),type=reader.ReadUInt16(),count=reader.ReadUInt16();
                Need(reserved==0&&type==1,"app.ico não possui header ICO válido");
                Need(count>=4,"app.ico deve ser multi-resolução (>=4 tamanhos)");
            }
        }
        Need(form.Icon!=null&&form.Icon.Width>0&&form.Icon.Height>0,"Form.Icon (janela/taskbar) não carregado do recurso embutido");
        int visible=0;foreach(Panel p in pages)if(p.Visible)visible++;Need(visible==1,"deve haver exatamente uma página visível");

        CheckBox[] general=(CheckBox[])main.GetField("generalEnable",hidden).GetValue(form);Need(general.Length==4,"General não possui 4 toggles");foreach(CheckBox t in general)Need(t.GetType().Name=="ClassicToggleButton"&&t.Text=="Start","toggle General não iniciou em Start");Need(main.GetMethod("GeneralToggleChanged",hidden)!=null,"toggles General não possuem transição Start/Stop");
        CheckBox master=Field<CheckBox>(main,form,"master",hidden);Need(master.GetType().Name=="ClassicToggleButton"&&master.Text=="Start Heal","master Heal atual ausente");CheckBox[] rules=(CheckBox[])main.GetField("active",hidden).GetValue(form);Need(!master.Checked,"Heal deve iniciar off");foreach(CheckBox r in rules)Need(r.Enabled,"controles das regras devem ficar habilitados com master off");

        NumericUpDown cycle=Field<NumericUpDown>(main,form,"fishingCycleLimit",hidden);Control fishingStart=Field<Control>(main,form,"fishingStart",hidden);Need(cycle!=null&&fishingStart.Text=="Pescar","Fishing v12 sem CycleLimit/Pescar");Need(!HasText(pages[2],"Testar 1 ciclo")&&!HasText(pages[2],"Iniciar"),"Fishing contém ações legadas");
        NumericUpDown hold=Field<NumericUpDown>(main,form,"pushLootHold",hidden);TextBox toolsHotkey=Field<TextBox>(main,form,"toolsHotkeyCapture",hidden);Button pushStop=Field<Button>(main,form,"pushLootStop",hidden);Need(hold!=null&&toolsHotkey!=null&&toolsHotkey.Cursor==Cursors.Hand,"Tools sem hold/hotkey direta");Need(pushStop!=null&&pushStop.Text=="Parar","Tools sem Parar (hotkey Push Loot direta)");Need(Field<Button>(main,form,"pushLootRun",hidden)==null||Field<Button>(main,form,"pushLootRun",hidden).Text!="Executar Push Loot","Tools não deveria depender de botão Executar Push Loot (mouse deve ficar na origem)");
        Need(TextCount(pages[4],"Alterar")==0&&TextCount(pages[4],"Limpar")==0&&TextCount(pages[6],"Alterar")==0&&TextCount(pages[6],"Limpar")==0,"Hotkeys ainda possuem botões Alterar/Limpar");TextBox[] captures=(TextBox[])main.GetField("hotkeyCapture",hidden).GetValue(form);Need(captures[0]==null&&captures[1]!=null&&captures[2]==null,"Hotkeys: deve restar só a edição de Pause (StopAll/PushLoot fora das hotkeys)");Need(captures[1].Cursor==Cursors.Hand,"campo de hotkey Pause não é clicável");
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
        for(int i=0;i<7;i++){selectPage.Invoke(form,new object[]{i});Application.DoEvents();bool premium=i>=1&&i<=4;if(premium)Need(notices[i]!=null&&notices[i].Visible,"aviso de bloqueio ausente na página "+i);else Need(notices[i]==null||!notices[i].Visible,"página livre "+i+" não deve exibir aviso de bloqueio");}
        // Módulos premium que continuam existindo (Heal/AutoFishing/Tools) mostram
        // "Bloqueado na versão gratuita". Trainer (3) tem aviso próprio.
        for(int i=1;i<=4;i++){if(i==3)continue;selectPage.Invoke(form,new object[]{i});Application.DoEvents();Need(notices[i]!=null&&notices[i].Text.IndexOf("Bloqueado na versão gratuita",StringComparison.Ordinal)>=0,"aviso de Premium ausente na página "+i);}
        // Trainer (página 3) está DESATIVADO globalmente: aviso próprio (não diz
        // "Disponível na versão Premium") e sem botão de conta.
        selectPage.Invoke(form,new object[]{3});Application.DoEvents();
        Need(notices[3]!=null&&notices[3].Visible&&notices[3].Text.IndexOf(EditionGate.DisabledMessage,StringComparison.Ordinal)>=0,"página Trainer deve mostrar o aviso de desativado, não de Premium");
        // ---- Botão "Entrar / Criar conta" nas páginas bloqueadas (acesso por login) ----
        FieldInfo activateField=main.GetField("activateButtons",hidden);Need(activateField!=null,"activateButtons ausente");
        Button[] activateButtons=(Button[])activateField.GetValue(form);Need(activateButtons!=null&&activateButtons.Length==7,"activateButtons ausente");
        MethodInfo activateAction=main.GetMethod("UpgradeLicenseFromUi",hidden);Need(activateAction!=null,"UpgradeLicenseFromUi ausente");
        // Ativação por chave SOLTA (ActivationForm) não deve mais ser o fluxo:
        // o acesso é somente por conta. ActivationForm ainda existe (legado),
        // mas a UI não oferece "Ativar com chave" sem login.
        Type upgradeType=app.GetType("UOPilotNew.UpgradeForm",true);Need(upgradeType!=null,"UpgradeForm ausente (upgrade Premium na conta)");
        for(int i=0;i<7;i++){if(i==3)continue;selectPage.Invoke(form,new object[]{i});Application.DoEvents();bool premium=i>=1&&i<=4;if(premium)Need(activateButtons[i]!=null&&activateButtons[i].Visible&&activateButtons[i].Text.IndexOf("Entrar / Criar conta",StringComparison.OrdinalIgnoreCase)>=0,"botão Entrar/Criar conta ausente na página "+i);else Need(activateButtons[i]==null||!activateButtons[i].Visible,"página livre "+i+" não deve exibir botão de conta");}
        // Trainer desativado: o botão Entrar/Criar conta NÃO deve existir (conta não libera).
        Need(activateButtons[3]==null||!activateButtons[3].Visible,"página Trainer desativada não deve exibir botão Entrar/Criar conta");
        // ---- Conta Willbot: LoginForm alcançável + caminhos Entrar/Criar conta ----
        Type loginType=app.GetType("UOPilotNew.LoginForm",true);Need(loginType!=null,"LoginForm ausente");
        Need(loginType.GetField("loginButton",hidden)!=null,"LoginForm sem botão Entrar");
        Need(loginType.GetField("registerButton",hidden)!=null,"LoginForm sem botão Criar conta");
        Need(loginType.GetField("loginEmailBox",hidden)!=null&&loginType.GetField("loginPasswordBox",hidden)!=null&&loginType.GetField("registerEmailBox",hidden)!=null&&loginType.GetField("registerPasswordBox",hidden)!=null,"LoginForm sem campos de conta");
        Need(loginType.GetConstructor(BindingFlags.Instance|BindingFlags.Public,null,new Type[]{typeof(LicenseGate)},null)!=null,"construtor LoginForm(LicenseGate) ausente");
        Need(main.GetMethod("OpenAccountLogin",hidden)!=null&&main.GetMethod("OpenAccountRegister",hidden)!=null,"caminho de conta ausente no MainForm");
        Need(main.GetMethod("LogoutAccountFromUi",hidden)!=null,"Sair da conta ausente no MainForm");
        Form lf=null;try{
            lf=(Form)loginType.GetConstructor(BindingFlags.Instance|BindingFlags.Public,null,new Type[]{typeof(LicenseGate)},null).Invoke(new object[]{new LicenseGate()});
            lf.CreateControl();Application.DoEvents();
            bool hasEntrar=false,hasCriar=false;foreach(Control c in All(lf)){
                if(String.Equals(c.Text,"Entrar",StringComparison.OrdinalIgnoreCase))hasEntrar=true;
                if(c.Text.IndexOf("Criar conta",StringComparison.OrdinalIgnoreCase)>=0)hasCriar=true;
            }
            Need(hasEntrar&&hasCriar,"LoginForm sem abas Entrar/Criar conta");
            // "Lembrar e-mail e senha": o checkbox existe na aba Entrar (não há
            // checkbox na aba Criar conta) e o campo rememberCheckBox existe.
            bool hasRemember=false;foreach(Control c in All(lf)){if(c is CheckBox&&String.Equals(c.Text,"Lembrar e-mail e senha",StringComparison.OrdinalIgnoreCase))hasRemember=true;}
            Need(hasRemember,"aba Entrar sem checkbox 'Lembrar e-mail e senha'");
            Need(loginType.GetField("rememberCheckBox",hidden)!=null,"LoginForm sem campo rememberCheckBox");
            // RememberMe expõe o contrato Save/Load/Clear por reflexão (o smoke
            // funcional de roundtrip/cifra roda em RememberMeSmoke).
            Type rememberType=app.GetType("UOPilotNew.RememberMe",true);Need(rememberType!=null,"RememberMe ausente");
            Need(rememberType.GetMethod("Save",new Type[]{typeof(string),typeof(string)})!=null,"RememberMe.Save(string,string) ausente");
            Need(rememberType.GetMethod("Clear",Type.EmptyTypes)!=null,"RememberMe.Clear() ausente");
            MethodInfo rememberLoad=rememberType.GetMethod("Load",new Type[]{typeof(string).MakeByRefType(),typeof(string).MakeByRefType()});
            Need(rememberLoad!=null&&rememberLoad.ReturnType==typeof(bool),"RememberMe.Load(out,out) ausente");
            Need(rememberType.GetConstructor(BindingFlags.Instance|BindingFlags.Public,null,new Type[]{typeof(string)},null)!=null,"construtor RememberMe(string path) ausente");
            // Logout sem conta é no-op (não crasha) com provider fake; caminhos de
            // conta são no-op (evitam modal no smoke); fluxo por chave continua.
            main.GetMethod("LogoutAccountFromUi",hidden).Invoke(form,null);
            main.GetMethod("OpenAccountLogin",hidden).Invoke(form,null);
            main.GetMethod("OpenAccountRegister",hidden).Invoke(form,null);
            activateAction.Invoke(form,null);
            Need(main.GetField("activateButtons",hidden)!=null,"activateButtons removido (fluxo por chave)");
        }finally{if(lf!=null)lf.Dispose();}
        // ---- Login obrigatório (Opção A) / Blocker B3 ----
        // O gate de startup vive no MainForm: campo de login mandatório + método
        // que abre o LoginForm modal quando não autenticado. Este smoke roda
        // contra o executável de PRODUÇÃO (compilado sem SMOKE): o construtor de
        // bypass de login deve NÃO existir (é #if SMOKE apenas no build-smoke).
        // O UI smoke continua funcionando sem bypass via provider fake injetado
        // pelo construtor (IPlanProvider), que anula o login obrigatório.
        FieldInfo mandatoryField=main.GetField("mandatoryLoginEnabled",hidden);
        Need(mandatoryField!=null,"mandatoryLoginEnabled ausente no MainForm");
        Need(main.GetMethod("RequireLoginIfNeeded",hidden)!=null,"RequireLoginIfNeeded ausente no MainForm");
        Need(main.GetConstructor(hidden,null,new Type[]{typeof(IGlobalHotkeyPlatform),typeof(bool)},null)==null,"construtor de bypass de login NÃO deveria existir no executável de produção (deve ser #if SMOKE)");
        Need(main.GetField("licenseProvider",hidden).GetValue(form)==null,"provider fake deveria anular o login obrigatório no smoke");
        main.GetMethod("RequireLoginIfNeeded",hidden).Invoke(form,null); // no-op seguro com provider fake (sem modal)
        // O LicenseGate expõe autenticação e tier para o gate obrigatório.
        Type gateType=typeof(LicenseGate);
        Need(gateType.GetProperty("IsAuthenticated")!=null,"LicenseGate.IsAuthenticated ausente");
        Need(gateType.GetProperty("CurrentEdition")!=null,"LicenseGate.CurrentEdition ausente");
        Need(gateType.GetProperty("IsFreeTier")!=null,"LicenseGate.IsFreeTier ausente");
        // Sem configuração: sem autenticação, Edition Free (bloqueia uso) e o
        // LoginForm exibe o aviso de "não configurada".
        string savedOwner=LicenseConfig.OwnerId,savedApp=LicenseConfig.AppName,savedFree=LicenseConfig.FreeKey,savedFreeKeys=LicenseConfig.FreeKeys;
        try{
            LicenseConfig.OwnerId="";LicenseConfig.AppName="";LicenseConfig.FreeKey="";LicenseConfig.FreeKeys="";
            LicenseGate unconfigured=new LicenseGate();
            Need(!unconfigured.IsAuthenticated,"sem config não autentica");
            Need(unconfigured.CurrentEdition==Edition.Free,"sem config -> Edition Free");
            Form lfUn=null;try{
                lfUn=(Form)loginType.GetConstructor(BindingFlags.Instance|BindingFlags.Public,null,new Type[]{typeof(LicenseGate)},null).Invoke(new object[]{new LicenseGate()});
                lfUn.CreateControl();Application.DoEvents();
                Need(HasText(lfUn,"não configurada"),"LoginForm sem config deveria exibir 'não configurada'");
            }finally{if(lfUn!=null)lfUn.Dispose();}
        }finally{
            LicenseConfig.OwnerId=savedOwner;LicenseConfig.AppName=savedApp;LicenseConfig.FreeKey=savedFree;LicenseConfig.FreeKeys=savedFreeKeys;
        }
        // "Criar conta" usa o PACOTE de chaves gratuitas (FreeKeys): o campo de
        // chave foi removido e a aba mostra o aviso "A chave gratuita está
        // incluída" (o TryRegisterFree tenta o pool em sequência).
        try{
            LicenseConfig.FreeKey="";LicenseConfig.FreeKeys="FREE-KEY-TEST";
            Form lfPre=null;try{
                lfPre=(Form)loginType.GetConstructor(BindingFlags.Instance|BindingFlags.Public,null,new Type[]{typeof(LicenseGate)},null).Invoke(new object[]{new LicenseGate()});
                lfPre.CreateControl();Application.DoEvents();
                Need(loginType.GetField("registerKeyBox",hidden)==null,"registerKeyBox deveria ter sido removido (chave vem do pacote)");
                Need(HasText(lfPre,"A chave gratuita está incluída"),"aba Criar conta deveria exibir 'A chave gratuita está incluída'");
            }finally{if(lfPre!=null)lfPre.Dispose();}
        }finally{
            LicenseConfig.FreeKey=savedFree;LicenseConfig.FreeKeys=savedFreeKeys;
        }
        Need(!master.Enabled,"Heal master deve estar desabilitado na versão gratuita");
        Need(((CheckBox)main.GetField("pushLootEnabled",hidden).GetValue(form)).Enabled==false,"Push Loot checkbox deve estar desabilitado na versão gratuita");
        Need(main.GetMethod("ApplyEditionUi",hidden)!=null&&main.GetMethod("EditionBlocked",hidden)!=null,"helpers de edition ausentes");
        // ---- Timer de reavaliação periódica da licença (Blocker 2) ----
        // Não depende de tempo real: verifica o contrato (campo timer + método de
        // reavaliação) e que com provider fake injetado (licenseProvider==null) a
        // chamada direta é no-op e não crasha.
        FieldInfo licenseTimerField=main.GetField("licenseTimer",hidden);
        Need(licenseTimerField!=null,"licenseTimer ausente");
        Need(licenseTimerField.GetValue(form)==null,"licenseTimer não deveria rodar com provider fake injetado");
        MethodInfo reevaluate=main.GetMethod("ReevaluateLicense",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);
        Need(reevaluate!=null,"ReevaluateLicense ausente");
        object editionBefore=gate.GetType().GetProperty("Edition").GetValue(gate,null);
        reevaluate.Invoke(form,null);
        Need(gate.GetType().GetProperty("Edition").GetValue(gate,null).ToString()==editionBefore.ToString(),"ReevaluateLicense alterou Edition com provider fake");
        // hotkeys/emergência permanecem livres
        foreach(CheckBox t in general)Need(t.Enabled,"General deve permanecer acessível na versão gratuita");
        foreach(TextBox c in captures)if(c!=null)Need(c.Enabled,"edição de hotkeys deve permanecer acessível na versão gratuita");
        // perfil ativo: módulos premium têm starts desabilitados
        main.GetField("profileActive",hidden).SetValue(form,true);
        main.GetMethod("UpdateFishingControls",hidden).Invoke(form,null);main.GetMethod("UpdateTrainerUi",hidden).Invoke(form,null);
        Need(!fishingStart.Enabled,"Pescar deve estar desabilitado na versão gratuita mesmo com perfil ativo");
        Need(!((CheckBox)main.GetField("fishingEnable",hidden).GetValue(form)).Enabled,"Ativar Auto Fishing deve estar desabilitado na versão gratuita");
        Need(HasText(pages[3],"Selecionar Battle List"),"Trainer não mostra a UI reativada (Selecionar Battle List)");
        Console.Error.WriteLine("STEP-1 trainer warning ok");
        // ---- Edition gate runtime checks (start recusado, zero worker) ----
        master.Checked=true;Application.DoEvents();Console.Error.WriteLine("STEP-2 master checked");
        Need(!(bool)main.GetField("masterEnabled",hidden).GetValue(form),"Heal não deve habilitar na versão gratuita");
        Need(!(bool)main.GetField("running",hidden).GetValue(form),"worker Heal não deve rodar na versão gratuita");
        main.GetMethod("StartFishing",hidden).Invoke(form,new object[]{false});
        object fishingController=main.GetField("fishingController",hidden).GetValue(form);
        Need(!(bool)fishingController.GetType().GetProperty("IsRunning").GetValue(fishingController,null),"Fishing worker não deve iniciar na versão gratuita");
        main.GetMethod("StartSlime",hidden).Invoke(form,new object[]{false});Console.Error.WriteLine("STEP-3 startslime");
        object slimeController=main.GetField("slimeController",hidden).GetValue(form);
        Need(!(bool)slimeController.GetType().GetProperty("IsRunning").GetValue(slimeController,null),"Slime worker não deve iniciar na versão gratuita");
        main.GetMethod("StartMonk",hidden).Invoke(form,null);Console.Error.WriteLine("STEP-4 startmonk");
        object monkController=main.GetField("monkController",hidden).GetValue(form);
        Need(!(bool)monkController.GetType().GetProperty("IsRunning").GetValue(monkController,null),"Monk worker não deve iniciar na versão gratuita");
        main.GetMethod("StartPushLootFromCursor",hidden).Invoke(form,null);Console.Error.WriteLine("STEP-5 pushloot");
        object pushLootController=main.GetField("pushLootController",hidden).GetValue(form);
        Need(!(bool)pushLootController.GetType().GetProperty("IsRunning").GetValue(pushLootController,null),"Push Loot worker não deve iniciar na versão gratuita");
        Label pushLootStatus=Field<Label>(main,form,"pushLootStatus",hidden);Need(pushLootStatus.Text.IndexOf(EditionGate.BlockMessage,StringComparison.OrdinalIgnoreCase)>=0,"Push Loot deve reportar 'Disponível na versão Premium'");
        main.GetMethod("GlobalHotkeyTriggered",hidden).Invoke(form,new object[]{GlobalHotkeyAction.PushLoot});Application.DoEvents();Console.Error.WriteLine("STEP-6 hotkey pushloot");
        Need(!(bool)pushLootController.GetType().GetProperty("IsRunning").GetValue(pushLootController,null),"Push Loot via hotkey não deve iniciar na versão gratuita");
        object trainerInput=main.GetField("trainerInput",hidden).GetValue(form);
        Need(!(bool)trainerInput.GetType().GetProperty("IsRunning").GetValue(trainerInput,null)&&!(bool)main.GetField("trainerRunning",hidden).GetValue(form),"nenhum worker de Trainer deve iniciar na versão gratuita");
        Console.Error.WriteLine("STEP-7 trainer input ok");

        MethodInfo select=main.GetMethod("SelectContentForSmoke",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);FieldInfo selected=main.GetField("selectedContentIndex",hidden);PropertyInfo activity=nav.GetValue(0).GetType().GetProperty("Activity",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);object before=activity.GetValue(nav.GetValue(0),null);select.Invoke(form,new object[]{4});Need((int)selected.GetValue(form)==4,"seleção de página falhou");Need(Object.Equals(before,activity.GetValue(nav.GetValue(0),null)),"seleção de página mudou active");
        form.Size=new Size(320,600);Application.DoEvents();Need(form.Width==320&&form.Height==600,"resize 320 falhou");
        // header v15: logo desenhada não pode estourar a área útil em 320
        Control headerLogo=Field<Control>(main,form,"headerLogo",hidden);Need(headerLogo!=null&&headerLogo.Visible,"logo do header ausente/invisível");Need(headerLogo.Width>=40,"área da logo no header estreita demais em 320");
        PropertyInfo drawnWidth=headerLogo.GetType().GetProperty("DrawnWidth",BindingFlags.Instance|BindingFlags.Public);Need(drawnWidth!=null,"HeaderLogoPanel não expõe DrawnWidth");int drawn=(int)drawnWidth.GetValue(headerLogo,null);Need(drawn>0&&drawn<=headerLogo.Width,"logo desenhada ("+drawn+"px) não cabe na área útil do header em 320 ("+headerLogo.Width+"px)");
        form.Size=new Size(600,600);Application.DoEvents();Need(form.Width==600,"resize 600 falhou");

        // STOP ALL continua livre e obrigatório na versão gratuita
        main.GetField("masterEnabled",hidden).SetValue(form,true);main.GetField("running",hidden).SetValue(form,true);main.GetField("fishingEnabled",hidden).SetValue(form,true);main.GetField("trainerRunning",hidden).SetValue(form,true);main.GetField("slimeEnabled",hidden).SetValue(form,true);main.GetField("monkEnabled",hidden).SetValue(form,true);main.GetField("moveEnabled",hidden).SetValue(form,true);Field<CheckBox>(main,form,"moveEnable",hidden).Checked=true;main.GetField("walkEnabled",hidden).SetValue(form,true);Field<CheckBox>(main,form,"walkEnable",hidden).Checked=true;Field<CheckBox>(main,form,"pushLootEnabled",hidden).Checked=true;general[0].Checked=true;master.Checked=true;Field<CheckBox>(main,form,"fishingEnable",hidden).Checked=true;
        main.GetMethod("StopAllF12",hidden).Invoke(form,null);Application.DoEvents();
        Need(!(bool)main.GetField("masterEnabled",hidden).GetValue(form)&&!(bool)main.GetField("running",hidden).GetValue(form),"STOP não limpou Heal");Need(!(bool)main.GetField("fishingEnabled",hidden).GetValue(form)&&!(bool)main.GetField("trainerRunning",hidden).GetValue(form),"STOP não limpou Fishing/Trainer");Need(!(bool)main.GetField("slimeEnabled",hidden).GetValue(form)&&!(bool)main.GetField("monkEnabled",hidden).GetValue(form),"STOP não limpou Trainer states");Need(!(bool)main.GetField("moveEnabled",hidden).GetValue(form)&&!Field<CheckBox>(main,form,"moveEnable",hidden).Checked&&!((Profile)main.GetField("currentProfile",hidden).GetValue(form)).Tools.Move.Enabled,"STOP não limpou intent/checkbox/config persistível do Move");Need(!(bool)main.GetField("walkEnabled",hidden).GetValue(form)&&!Field<CheckBox>(main,form,"walkEnable",hidden).Checked&&!((Profile)main.GetField("currentProfile",hidden).GetValue(form)).Tools.Walk.Enabled,"STOP não limpou intent/checkbox/config persistível do Walk");foreach(CheckBox t in general)Need(!t.Checked&&t.Text=="Start","STOP não limpou General");object pushController=main.GetField("pushLootController",hidden).GetValue(form);Need(!(bool)pushController.GetType().GetProperty("IsRunning").GetValue(pushController,null),"STOP não limpou PushLoot");

        // ---- Fake Premium libera ----
        provider.GetType().GetProperty("Edition").SetValue(provider,Edition.Premium,null);
        main.GetMethod("ApplyEditionUi",hidden).Invoke(form,null);main.GetMethod("RefreshAutomationStateUi",hidden).Invoke(form,null);Application.DoEvents();
        Need(gate.GetType().GetProperty("Edition").GetValue(gate,null).ToString()=="Premium","fake deveria estar Premium");
        selectPage.Invoke(form,new object[]{1});Application.DoEvents();
        Need(activateButtons[1]!=null&&!activateButtons[1].Visible,"botão Entrar/Criar conta deve sumir na versão Premium");
        Need(master.Enabled,"Heal master deve reabilitar na versão Premium");
        Need(HasText(pages[3],"Selecionar Battle List"),"página Trainer ainda existe (UI montada), mas deve permanecer bloqueada");
        Need((bool)navBlocked.GetValue(nav.GetValue(3),null),"nav Trainer deve continuar bloqueado mesmo na versão Premium (desativado)");
        selectPage.Invoke(form,new object[]{3});Application.DoEvents();
        Need(notices[3]!=null&&notices[3].Visible&&notices[3].Text.IndexOf(EditionGate.DisabledMessage,StringComparison.Ordinal)>=0,"aviso de Trainer desativado deve permanecer na versão Premium");
        Need(((CheckBox)main.GetField("fishingEnable",hidden).GetValue(form)).Enabled&&fishingStart.Enabled,"Fishing deve reabilitar na versão Premium (perfil ativo)");
        Need(!(bool)navBlocked.GetValue(nav.GetValue(1),null),"nav Heal deve sair do bloqueio na versão Premium");
        master.Checked=true;Application.DoEvents();
        Need((bool)main.GetField("masterEnabled",hidden).GetValue(form),"Heal master deve habilitar na versão Premium");
        Need(!(bool)main.GetField("running",hidden).GetValue(form),"sem geometria/perfil válido, Heal ainda não deve rodar");
        // ---- Seletor de PERFIL no header (ComboBox DropDownList) ----
        ComboBox profileCombo=Field<ComboBox>(main,form,"profileCombo",hidden);
        Need(profileCombo!=null&&profileCombo.DropDownStyle==ComboBoxStyle.DropDownList,"profileCombo ausente ou não é DropDownList");
        Need(profileCombo.Visible&&profileCombo.Height>0,"profileCombo invisível/zero altura");
        ComboBox attachComboField=Field<ComboBox>(main,form,"attachCombo",hidden);
        Need(attachComboField!=null,"attachCombo ausente para comparar a faixa operacional");
        Point attachTop=attachComboField.PointToScreen(new Point(0,0));
        Point profileTop=profileCombo.PointToScreen(new Point(0,0));
        Need(profileTop.Y<attachTop.Y,"profileCombo deveria ficar no header, acima do attachCombo");
        Settings cfg2=(Settings)main.GetField("cfg",hidden).GetValue(form);Need(cfg2!=null,"cfg ausente para teste de perfil");
        // Idempotência: o smoke roda contra o cfg persistido em disco (runtime\uopilotnew.xml),
        // então runs anteriores podem ter salvo perfis de teste. Remove duplicatas antes de adicionar.
        foreach(string testName in new[]{"PerfilAlpha","PerfilBeta","PerfilGamma","PerfilDelta"})while(cfg2.FindProfile(testName)!=null)cfg2.RemoveProfile(testName);
        Profile alpha=Settings.CreateDefaultProfile("PerfilAlpha"),beta=Settings.CreateDefaultProfile("PerfilBeta");
        alpha.Rules[0].HpThresholdPercent=40;beta.Rules[0].HpThresholdPercent=70;
        cfg2.Profiles.Add(alpha);cfg2.Profiles.Add(beta);
        main.GetMethod("PopulateProfileCombo",hidden).Invoke(form,null);Application.DoEvents();
        Need(profileCombo.Items.Count>=3,"profileCombo deveria listar Default + 2 perfis");
        int idxAlpha=-1,idxBeta=-1;for(int i=0;i<profileCombo.Items.Count;i++){string item=profileCombo.Items[i] as string;if(item!=null&&String.Equals(item,"PerfilAlpha",StringComparison.Ordinal))idxAlpha=i;if(item!=null&&String.Equals(item,"PerfilBeta",StringComparison.Ordinal))idxBeta=i;}
        Need(idxAlpha>=0&&idxBeta>=0,"profileCombo não contém os perfis criados");
        NumericUpDown[] threshold=(NumericUpDown[])main.GetField("threshold",hidden).GetValue(form);
        Need(threshold.Length>=1&&threshold[0]!=null,"threshold ausente para validação de carga de perfil");
        // Simula módulos ativos para validar que a troca para tudo (cleanup confirmado).
        main.GetField("running",hidden).SetValue(form,true);
        main.GetField("trainerRunning",hidden).SetValue(form,true);
        main.GetField("fishingEnabled",hidden).SetValue(form,true);
        main.GetField("slimeEnabled",hidden).SetValue(form,true);
        main.GetField("monkEnabled",hidden).SetValue(form,true);
        profileCombo.SelectedIndex=idxAlpha;Application.DoEvents();
        Need(String.Equals(((Profile)main.GetField("currentProfile",hidden).GetValue(form)).Name,"PerfilAlpha",StringComparison.Ordinal),"troca de perfil não aplicou PerfilAlpha");
        Need(threshold[0].Value==40,"carga do PerfilAlpha não refletiu o threshold HP (esperado 40, atual "+threshold[0].Value+")");
        Need(!(bool)main.GetField("running",hidden).GetValue(form)&&!(bool)main.GetField("trainerRunning",hidden).GetValue(form)&&!(bool)main.GetField("fishingEnabled",hidden).GetValue(form)&&!(bool)main.GetField("slimeEnabled",hidden).GetValue(form)&&!(bool)main.GetField("monkEnabled",hidden).GetValue(form),"troca de perfil não parou módulos ativos");
        profileCombo.SelectedIndex=idxBeta;Application.DoEvents();
        Need(String.Equals(((Profile)main.GetField("currentProfile",hidden).GetValue(form)).Name,"PerfilBeta",StringComparison.Ordinal),"troca de perfil não aplicou PerfilBeta");
        Need(threshold[0].Value==70,"carga do PerfilBeta não refletiu o threshold HP (esperado 70, atual "+threshold[0].Value+")");
        // RefreshUi mantém a seleção do combo e o header reflete o perfil atual.
        main.GetMethod("RefreshUi",hidden).Invoke(form,null);Application.DoEvents();
        Need(String.Equals(profileCombo.SelectedItem as string,"PerfilBeta",StringComparison.Ordinal),"RefreshUi perdeu a seleção do profileCombo");
        // Troca de perfil não quebra o caminho de attach (recusa HWND zero sem crashar).
        MethodInfo attachMethod=main.GetMethod("Attach",hidden);Need(attachMethod!=null,"Attach ausente");
        bool attachResult=(bool)attachMethod.Invoke(form,new object[]{IntPtr.Zero});
        Need(!attachResult,"Attach com HWND zero deveria ser recusado sem crashar");
        Need(String.Equals(profileCombo.SelectedItem as string,"PerfilBeta",StringComparison.Ordinal),"attach recusado não deveria alterar a seleção do perfil");
        // Trocar para o mesmo perfil é no-op seguro.
        profileCombo.SelectedIndex=idxBeta;Application.DoEvents();
        Need(String.Equals(((Profile)main.GetField("currentProfile",hidden).GetValue(form)).Name,"PerfilBeta",StringComparison.Ordinal),"seleção do mesmo perfil deveria ser no-op");
        // ---- Exclusão de perfil: caminho RemoveProfile + botão na faixa operacional ----
        MethodInfo removeProfileMethod=typeof(Settings).GetMethod("RemoveProfile",new Type[]{typeof(string)});
        Need(removeProfileMethod!=null&&removeProfileMethod.ReturnType==typeof(bool),"Settings.RemoveProfile(string) ausente/retorno inválido");
        FieldInfo profileDeleteField=main.GetField("profileDelete",hidden);
        Need(profileDeleteField!=null,"botão de exclusão de perfil ausente (profileDelete)");
        Button profileDeleteBtn=(Button)profileDeleteField.GetValue(form);
        Need(profileDeleteBtn!=null&&profileDeleteBtn.Visible&&profileDeleteBtn.Width>=24&&profileDeleteBtn.Height>0,"botão de exclusão de perfil invisível ou pequeno demais");
        Need(profileDeleteBtn.AccessibleName.IndexOf("Excluir",StringComparison.OrdinalIgnoreCase)>=0,"botão de exclusão de perfil sem nome acessível 'Excluir'");
        MethodInfo deleteProfileMethod=main.GetMethod("DeleteProfile",hidden);Need(deleteProfileMethod!=null,"DeleteProfile ausente no MainForm");
        // Deletar o ÚNICO perfil é recusado.
        Settings soloSettings=new Settings();bool createdSolo;soloSettings.GetOrCreateProfile("Solo",out createdSolo);
        Need(!(bool)removeProfileMethod.Invoke(soloSettings,new object[]{"solo"}),"RemoveProfile permitiu remover o único perfil");
        Need(soloSettings.Profiles.Count==1,"exclusão do único perfil alterou a lista");
        // Deletar perfil NÃO ativo: remove da lista e salva (roundtrip via Store).
        Settings delSettings=new Settings();Profile delAlpha=Settings.CreateDefaultProfile("DelAlpha"),delBeta=Settings.CreateDefaultProfile("DelBeta");delSettings.Profiles.Add(delAlpha);delSettings.Profiles.Add(delBeta);
        Need((bool)removeProfileMethod.Invoke(delSettings,new object[]{"delalpha"}),"RemoveProfile não removeu perfil (case-insensitive)");
        Need(delSettings.FindProfile("DelAlpha")==null&&delSettings.Profiles.Count==1,"RemoveProfile não removeu exatamente o perfil alvo");
        Type storeType=app.GetType("UOPilotNew.Store",true);
        MethodInfo storeSaveTo=storeType.GetMethod("SaveTo",BindingFlags.Public|BindingFlags.Static,null,new Type[]{typeof(Settings),typeof(string),typeof(string).MakeByRefType()},null);
        Need(storeSaveTo!=null,"Store.SaveTo ausente");
        string delPath=Path.Combine(Path.GetTempPath(),"willbot-mainform-del-smoke.xml");
        object[] saveDelArgs={delSettings,delPath,null};
        Need((bool)storeSaveTo.Invoke(null,saveDelArgs),"persistência do perfil excluído falhou");
        MethodInfo storeLoadFrom=storeType.GetMethod("LoadFrom",BindingFlags.Public|BindingFlags.Static,null,new Type[]{typeof(string),typeof(string).MakeByRefType(),typeof(bool)},null);
        Need(storeLoadFrom!=null,"Store.LoadFrom ausente");
        object[] loadDelArgs={delPath,null,false};
        Settings reloadedDel=(Settings)storeLoadFrom.Invoke(null,loadDelArgs);
        Need(reloadedDel.FindProfile("DelAlpha")==null&&reloadedDel.FindProfile("DelBeta")!=null,"perfil excluído reapareceu no reload");
        Need(!(bool)removeProfileMethod.Invoke(reloadedDel,new object[]{"DelBeta"}),"RemoveProfile permitiu remover o único perfil no reload");
        Need(reloadedDel.Profiles.Count>=1,"reload ficou sem perfil");
        try{File.Delete(delPath);}catch{}
        // Caminho real da UI (DeleteProfile) em perfil não-ativo: remove sem derrubar o atual.
        deleteProfileMethod.Invoke(form,new object[]{"PerfilAlpha"});
        Need(cfg2.FindProfile("PerfilAlpha")==null,"DeleteProfile não removeu o perfil não-ativo");
        Need(String.Equals(((Profile)main.GetField("currentProfile",hidden).GetValue(form)).Name,"PerfilBeta",StringComparison.Ordinal),"DeleteProfile de perfil não-ativo mudou o perfil atual");
        // ---- Detector de troca automática de personagem (mesma janela) ----
        FieldInfo lastObservedField=main.GetField("lastObservedTitle",hidden);Need(lastObservedField!=null,"campo lastObservedTitle ausente (detector)");
        MethodInfo processTitle=main.GetMethod("ProcessObservedTitle",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);Need(processTitle!=null,"detector ProcessObservedTitle ausente");
        FieldInfo targetField=main.GetField("target",hidden);IntPtr savedTarget=(IntPtr)targetField.GetValue(form);
        main.GetField("profileActive",hidden).SetValue(form,true);
        targetField.SetValue(form,form.Handle);
        Profile gamma=Settings.CreateDefaultProfile("PerfilGamma");gamma.Rules[0].HpThresholdPercent=55;cfg2.Profiles.Add(gamma);
        main.GetMethod("PopulateProfileCombo",hidden).Invoke(form,null);Application.DoEvents();
        processTitle.Invoke(form,new object[]{"DeusOLD - PerfilGamma"});Application.DoEvents();
        Need(String.Equals(((Profile)main.GetField("currentProfile",hidden).GetValue(form)).Name,"PerfilGamma",StringComparison.Ordinal),"detector de mudança de título não trocou o perfil via SwitchProfile");
        Need(threshold[0].Value==55,"perfil detectado automaticamente não foi carregado (threshold 55)");
        // Título sem personagem (FromTitle null) não dispara troca.
        processTitle.Invoke(form,new object[]{"Willbot"});Application.DoEvents();
        Need(String.Equals(((Profile)main.GetField("currentProfile",hidden).GetValue(form)).Name,"PerfilGamma",StringComparison.Ordinal),"título sem personagem não deveria trocar o perfil");
        // O timer dedicado (ProfileWatchTick) observa o mesmo HWND e dispara SwitchProfile.
        MethodInfo watchTick=main.GetMethod("ProfileWatchTick",hidden);Need(watchTick!=null,"ProfileWatchTick ausente (timer de observação)");
        FieldInfo watchTimerField=main.GetField("profileWatchTimer",hidden);Need(watchTimerField!=null,"profileWatchTimer ausente");
        using(Form fakeWindow=new Form()){
            fakeWindow.Text="DeusOLD - PerfilDelta";
            fakeWindow.CreateControl();
            Profile delta=Settings.CreateDefaultProfile("PerfilDelta");delta.Rules[0].HpThresholdPercent=60;cfg2.Profiles.Add(delta);
            lastObservedField.SetValue(form,"DeusOLD - PerfilGamma");
            targetField.SetValue(form,fakeWindow.Handle);
            main.GetField("profileActive",hidden).SetValue(form,true);
            watchTick.Invoke(form,new object[]{null});Application.DoEvents();
            Need(String.Equals(((Profile)main.GetField("currentProfile",hidden).GetValue(form)).Name,"PerfilDelta",StringComparison.Ordinal),"tick de observação de título não disparou a troca automática");
            Need(String.Equals((string)lastObservedField.GetValue(form),"DeusOLD - PerfilDelta",StringComparison.Ordinal),"tick não atualizou lastObservedTitle");
            Need(threshold[0].Value==60,"perfil trocado pelo tick não foi carregado (threshold 60)");
        }
        targetField.SetValue(form,savedTarget);
        // ---- Aba Move (v1.7): todas as 5 sub-abas de Tools ficam acessíveis na faixa ----
        // ItemSize fixo (60,24) + Multiline=true faz as abas quebrarem para uma
        // segunda linha quando a faixa é estreita — o Move nunca fica escondido
        // atrás das setas de rolagem. O pior caso é a janela mínima (320x560).
        foreach(Size uiSize in new Size[]{new Size(330,720),new Size(320,560)}){
            form.Size=uiSize;form.Refresh();Application.DoEvents();
            selectPage.Invoke(form,new object[]{4});Application.DoEvents();
            TabControl toolsTabs=null;foreach(Control c in All(form))if(c.Name=="toolsTabs"){toolsTabs=c as TabControl;break;}
            Need(toolsTabs!=null,"toolsTabs ausente em Tools");
            Need(toolsTabs.Multiline,"toolsTabs não usa Multiline (abas precisam quebrar linha)");
            Need(toolsTabs.TabPages.Count==6,"Tools deveria ter 6 sub-abas (Push Loot, Eat Food, Alarme, Deslogar, Move, Walk)");
            Need(toolsTabs.TabPages[toolsTabs.TabPages.Count-1].Text=="Walk","última sub-aba de Tools não é Walk");
            Rectangle moveTabRect=toolsTabs.GetTabRect(toolsTabs.TabPages.Count-1);
            Need(moveTabRect.X+moveTabRect.Width<=toolsTabs.DisplayRectangle.Width,"aba Walk fica escondida atrás da rolagem de abas em "+uiSize.Width+"x"+uiSize.Height+" (não cabe na faixa visível)");
        }
        // ---- Aba Walk (v1.8): controller + campos presentes ----
        object walkController=main.GetField("walkController",hidden).GetValue(form);
        Need(walkController!=null,"walkController ausente no MainForm");
        Need(walkController.GetType().GetProperty("IsRunning")!=null,"walkController sem IsRunning");
        Need(main.GetField("walkEnable",hidden).GetValue(form)!=null,"checkbox mestre Walk ausente");
        CheckBox[] walkStepEnable=(CheckBox[])main.GetField("walkStepEnable",hidden).GetValue(form);
        Need(walkStepEnable!=null&&walkStepEnable.Length==6,"Walk sem 6 toggles de etapa");
        ComboBox[] walkKey=(ComboBox[])main.GetField("walkKey",hidden).GetValue(form);
        Need(walkKey!=null&&walkKey.Length==6,"Walk sem 6 combos de tecla");
        foreach(ComboBox wc in walkKey)Need(wc!=null&&wc.Items.Count==4,"combo de seta do Walk sem exatamente 4 setas");
        NumericUpDown[] walkHold=(NumericUpDown[])main.GetField("walkHoldSeconds",hidden).GetValue(form);
        Need(walkHold!=null&&walkHold.Length==6,"Walk sem 6 campos Tempo (s)");
        Need(main.GetField("walkStepInterval",hidden).GetValue(form)!=null,"campo de intervalo do Walk ausente");
        // ---- Regressão: re-seleção de região de battle não deve desligar o módulo ----
        // Os três seletores de região (Alarme, Deslogar, Move) ganharam overload
        // `(bool resumeIfEnabled)`: o botão chama o overload sem parâmetro (resume=true)
        // e o primeiro Start chama o overload com `false` (não re-liga o que não estava
        // ligado). Sem isso, re-selecionar a área desligava o módulo em silêncio.
        string[] regionSelectors={"SelectAlarmRegion","SelectLogoutRegion","SelectMoveRegion"};
        foreach(string sel in regionSelectors){
            Need(main.GetMethod(sel,BindingFlags.Instance|BindingFlags.NonPublic,null,Type.EmptyTypes,null)!=null,sel+"() sem parâmetro ausente");
            Need(main.GetMethod(sel,BindingFlags.Instance|BindingFlags.NonPublic,null,new Type[]{typeof(bool)},null)!=null,sel+"(bool resumeIfEnabled) ausente");
        }
        Need(CallsBoolOverload(main.GetMethod("StartAlarm",hidden),main.GetMethod("SelectAlarmRegion",BindingFlags.Instance|BindingFlags.NonPublic,null,new Type[]{typeof(bool)},null),false),"StartAlarm deve chamar SelectAlarmRegion(false)");
        Need(CallsBoolOverload(main.GetMethod("StartLogout",hidden),main.GetMethod("SelectLogoutRegion",BindingFlags.Instance|BindingFlags.NonPublic,null,new Type[]{typeof(bool)},null),false),"StartLogout deve chamar SelectLogoutRegion(false)");
        Need(CallsBoolOverload(main.GetMethod("StartMove",hidden),main.GetMethod("SelectMoveRegion",BindingFlags.Instance|BindingFlags.NonPublic,null,new Type[]{typeof(bool)},null),false),"StartMove deve chamar SelectMoveRegion(false)");
        // ---- Deslogar Char: sequencia de teclas estatica e testavel ----
        // 8 passos: 6x Ctrl+L (0x4C), F11 (0x7A, sem ctrl) antes do 2o Ctrl+L,
        // Ctrl+F11 (0x7A, ctrl) antes do 3o Ctrl+L, com os delays esperados.
        FieldInfo logoutSeqField=main.GetField("LogoutSequence",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);
        Need(logoutSeqField!=null,"LogoutSequence ausente no MainForm");
        Array logoutSeq=(Array)logoutSeqField.GetValue(null);
        Need(logoutSeq!=null&&logoutSeq.Length==8,"LogoutSequence deve ter 8 passos");
        Type stepType=logoutSeqField.FieldType.GetElementType();
        FieldInfo stepVk=stepType.GetField("Vk",BindingFlags.Public|BindingFlags.Instance);
        FieldInfo stepCtrl=stepType.GetField("Ctrl",BindingFlags.Public|BindingFlags.Instance);
        FieldInfo stepDelay=stepType.GetField("DelayMs",BindingFlags.Public|BindingFlags.Instance);
        Need(stepVk!=null&&stepCtrl!=null&&stepDelay!=null,"struct LogoutKeyStep sem campos Vk/Ctrl/DelayMs");
        int ctrlLCount=0,firstCtrlL=-1,secondCtrlL=-1,thirdCtrlL=-1,f11Idx=-1,ctrlF11Idx=-1;
        int[] logoutDelays=new int[8];
        for(int i=0;i<logoutSeq.Length;i++){
            object step=logoutSeq.GetValue(i);
            ushort vk=(ushort)stepVk.GetValue(step);
            bool ctrl=(bool)stepCtrl.GetValue(step);
            int delay=(int)stepDelay.GetValue(step);
            logoutDelays[i]=delay;
            if(vk==0x4C&&ctrl){ctrlLCount++;if(firstCtrlL<0)firstCtrlL=i;else if(secondCtrlL<0)secondCtrlL=i;else if(thirdCtrlL<0)thirdCtrlL=i;}
            if(vk==0x7A&&!ctrl)f11Idx=i;
            if(vk==0x7A&&ctrl)ctrlF11Idx=i;
        }
        Need(ctrlLCount==6,"LogoutSequence deve ter exatamente 6 Ctrl+L (atual "+ctrlLCount+")");
        Need(f11Idx>=0&&f11Idx<secondCtrlL,"F11 (0x7A, sem ctrl) deve vir antes do 2o Ctrl+L");
        Need(ctrlF11Idx>=0&&ctrlF11Idx<thirdCtrlL,"Ctrl+F11 (0x7A, ctrl) deve vir antes do 3o Ctrl+L");
        int[] expectedLogoutDelays={5000,5000,5000,5000,10000,10000,10000,10000};
        for(int i=0;i<8;i++)Need(logoutDelays[i]==expectedLogoutDelays[i],"delay do passo "+(i+1)+" do Deslogar incorreto (esperado "+expectedLogoutDelays[i]+", atual "+logoutDelays[i]+")");
        Console.WriteLine("MAINFORM SECURITY SMOKE OK: contrato UI v12, edição FREE/Premium, bloqueio de starts, STOP ALL, seletor de PERFIL, exclusão de perfil e detector de troca automática validados.");return 0;
    }catch(Exception ex){Console.Error.WriteLine("MAINFORM SECURITY FAIL: "+ex);return 1;}finally{if(form!=null)form.Dispose();}}
}
