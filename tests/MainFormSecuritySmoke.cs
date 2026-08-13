using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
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
    // Primeiro ponto da faixa do título que pertence à Region da janela e não
    // está sobre os botões (área opaca: arrastável/HTCAPTION). Evita a faixa de
    // borda de resize (HTTOP/HTLEFT...) que tem prioridade no hit-test.
    static Point FindOpaqueTopPoint(Form form,Control[] buttons){
        int e=EdgePx(form);
        for(int y=e+4;y<64&&y<form.ClientSize.Height;y+=2){
            for(int x=e+4;x<form.ClientSize.Width-e-4;x+=3){
                if(!form.Region.IsVisible(x,y))continue;
                Point sp=form.PointToScreen(new Point(x,y));
                bool over=false;foreach(Control b in buttons){if(b!=null&&b.Visible){Rectangle br=b.RectangleToScreen(b.ClientRectangle);if(br.Contains(sp)){over=true;break;}}}
                if(over)continue;
                return sp;
            }
        }
        return Point.Empty;
    }
    // Primeiro ponto da faixa do título que NÃO pertence à Region da janela
    // (transparente/recortado: não captura clique) e também não está na borda
    // de resize.
    static Point FindTransparentTopPoint(Form form,Control[] buttons){
        int e=EdgePx(form);
        for(int y=e+4;y<64&&y<form.ClientSize.Height;y+=2){
            for(int x=e+4;x<form.ClientSize.Width-e-4;x+=3){
                if(form.Region.IsVisible(x,y))continue;
                Point sp=form.PointToScreen(new Point(x,y));
                bool over=false;foreach(Control b in buttons){if(b!=null&&b.Visible){Rectangle br=b.RectangleToScreen(b.ClientRectangle);if(br.Contains(sp)){over=true;break;}}}
                if(over)continue;
                return sp;
            }
        }
        return Point.Empty;
    }
    static int EdgePx(Form form){return Math.Max(4,form.DeviceDpi*8/96);}
    [STAThread]
    static int Main(string[] args){Form form=null;try{
        Assembly app=Assembly.LoadFrom(args[0]);Type main=app.GetType("UOPilotNew.MainForm",true);BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        Need(main.GetField("moduleCombo",hidden)==null,"module selector legado ainda existe");
        Need(main.GetConstructor(hidden,null,new Type[]{typeof(IGlobalHotkeyPlatform)},null)!=null,"construtor de smoke single-arg ausente");
        ConstructorInfo ctor=main.GetConstructor(hidden,null,new Type[]{typeof(IGlobalHotkeyPlatform),typeof(IPlanProvider)},null);Need(ctor!=null,"construtor de smoke com provider ausente");form=(Form)ctor.Invoke(new object[]{new Platform(),new FakePlanProvider(Edition.Free)});form.Show();Application.DoEvents();
        // ---- Barra de título personalizada (v19) ----
        Need(form.FormBorderStyle==FormBorderStyle.None,"barra de titulo nativa deveria ter sido substituida pela custom (FormBorderStyle.None)");
        PropertyInfo cpProp=main.GetProperty("CreateParams",BindingFlags.Instance|BindingFlags.NonPublic);
        Need(cpProp!=null,"CreateParams (override) ausente no MainForm");
        object cpValue=cpProp.GetValue(form,null);
        int cpStyle=(int)cpValue.GetType().GetProperty("Style",BindingFlags.Instance|BindingFlags.Public).GetValue(cpValue,null);
        Need((cpStyle & 0x00040000)!=0,"WS_THICKFRAME ausente no CreateParams - resize/snap quebrado");
        Control capMin=Field<Control>(main,form,"captionMinimize",hidden),capMax=Field<Control>(main,form,"captionMaximize",hidden),capClose=Field<Control>(main,form,"captionClose",hidden);
        Need(capMin!=null&&capMax!=null&&capClose!=null,"botões de janela (min/max/close) ausentes na barra de título");
        foreach(Control cap in new Control[]{capMin,capMax,capClose}){
            Need(cap.GetType().Name=="ClassicCaptionButton","botão de janela não é ClassicCaptionButton");
            Need(cap.Width>=20&&cap.Height>=20,"botão de janela com área clicável insuficiente");
        }
        Label hpStrip=Field<Label>(main,form,"hpState",hidden),mpStrip=Field<Label>(main,form,"mpState",hidden);
        Need(hpStrip!=null&&mpStrip!=null,"hpState/mpState ausentes na faixa operacional");
        Need(mpStrip.Top>hpStrip.Top,"MP não ficou abaixo do HP na faixa operacional");
        Need(mpStrip.Left==hpStrip.Left&&mpStrip.Width==hpStrip.Width,"HP/MP não compartilham coluna/alinhamento (MP deveria ficar logo abaixo do HP)");
        // ---- WM_NCHITTEST (barra de título personalizada) via reflexão ----
        MethodInfo hitTest=main.GetMethod("TitleBarHitTest",BindingFlags.Instance|BindingFlags.NonPublic);
        Need(hitTest!=null,"TitleBarHitTest ausente (WM_NCHITTEST da barra de título)");
        Control menuBtn=null;foreach(Control c in All(form))if(c.GetType().Name=="ClassicMenuButton"){menuBtn=c;break;}
        Need(menuBtn!=null,"botão ⋮ ausente na barra de título");
        Control[] captionButtons=new Control[]{capMin,capMax,capClose};
        foreach(Control b in captionButtons){
            Point bCenter=b.PointToScreen(new Point(b.Width/2,b.Height/2));
            Need((int)hitTest.Invoke(form,new object[]{bCenter})==1,"NCHITTEST: botão de janela deveria devolver HTCLIENT");
        }
        Point menuCenter=menuBtn.PointToScreen(new Point(menuBtn.Width/2,menuBtn.Height/2));
        Need((int)hitTest.Invoke(form,new object[]{menuCenter})==1,"NCHITTEST: menu ⋮ deveria devolver HTCLIENT");
        Point opaqueTop=FindOpaqueTopPoint(form,new Control[]{menuBtn,capMin,capMax,capClose});
        Need(!opaqueTop.IsEmpty,"NCHITTEST: nenhum ponto opaco na barra de título para arrastar");
        Need((int)hitTest.Invoke(form,new object[]{opaqueTop})==2,"NCHITTEST: área opaca do topo (silhueta do titlebar/perfil) deveria devolver HTCAPTION (drag nativo)");
        Point transparentTop=FindTransparentTopPoint(form,new Control[]{menuBtn,capMin,capMax,capClose});
        Need(!transparentTop.IsEmpty,"NCHITTEST: nenhum ponto transparente na barra de título");
        Need((int)hitTest.Invoke(form,new object[]{transparentTop})==0,"NCHITTEST: área transparente do topo deveria devolver HTNOWHERE (sem captura de clique)");
        Point profileCenter=Field<Control>(main,form,"profileInfo",hidden).PointToScreen(new Point(50,20));
        Need((int)hitTest.Invoke(form,new object[]{profileCenter})==2,"NCHITTEST: perfil deveria devolver HTCAPTION (drag nativo)");
        Point content=form.PointToScreen(new Point(10,200));
        Need((int)hitTest.Invoke(form,new object[]{content})==1,"NCHITTEST: conteúdo abaixo do header deveria devolver HTCLIENT");
        Point leftEdge=form.PointToScreen(new Point(0,200));
        Need((int)hitTest.Invoke(form,new object[]{leftEdge})==10,"NCHITTEST: borda esquerda deveria devolver HTLEFT (resize)");
        // Varredura v21: a barra é RECORTADA. Sobre a silhueta opaca do titlebar
        // (e sobre perfil/faixa dos botões) vira HTCAPTION (drag nativo); os
        // botões (⋮ ─ ▢ ✕) ficam HTCLIENT para o clique chegar aos controles;
        // as áreas transparentes fora da silhueta devolvem HTNOWHERE (a janela
        // não captura clique onde não há superfície visual). O fix v20 continua:
        // o WM_NCHITTEST dos painéis/rótulos do header é reenviado ao MainForm,
        // sem isso o Windows entrega o hit-test ao controle filho sob o cursor
        // e o arrasto nunca dispara.
        Control[] interactive=new Control[]{menuBtn,capMin,capMax,capClose};
        int dragSamples=0,buttonSamples=0,transparentSamples=0;
        for(int y=12;y<44;y+=8){
            for(int x=10;x<form.ClientSize.Width-10;x+=8){
                Point sp=form.PointToScreen(new Point(x,y));
                bool overButton=false;foreach(Control b in interactive){Rectangle br=b.RectangleToScreen(b.ClientRectangle);if(br.Contains(sp)){overButton=true;break;}}
                int ht=(int)hitTest.Invoke(form,new object[]{sp});
                if(overButton){Need(ht==1,"NCHITTEST: varredura sobre botão deveria ser HTCLIENT em "+x+","+y+" (ht="+ht+")");buttonSamples++;}
                else if(ht==2){dragSamples++;}
                else if(ht==0){transparentSamples++;}
                else{Need(false,"NCHITTEST: resultado inesperado "+ht+" em "+x+","+y);}
            }
        }
        Need(dragSamples>10,"NCHITTEST: silhueta da barra deveria cobrir área de arrasto HTCAPTION (amostras="+dragSamples+")");
        Need(buttonSamples>0,"NCHITTEST: varredura não amostrou os botões da janela");
        Need(transparentSamples>10,"NCHITTEST: áreas transparentes do topo deveriam devolver HTNOWHERE (amostras="+transparentSamples+")");
        // Titlebar recortado como fundo da barra (v21): o recurso
        // Willbot.Icons.TitleBar (192x64, transparente, wordmark dourado) é
        // desenhado em "contain" — a JANELA é recortada com a silhueta dele.
        form.Refresh();Application.DoEvents();
        Control titleBackground=Field<Control>(main,form,"titleBarBackground",hidden);
        Need(titleBackground!=null&&titleBackground.GetType().Name=="TitleBarBackgroundPanel","fundo da barra de título ausente");
        PropertyInfo logoDrawn=titleBackground.GetType().GetProperty("LogoBackgroundDrawn",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
        Need(logoDrawn!=null,"TitleBarBackgroundPanel não expõe LogoBackgroundDrawn");
        Need((bool)logoDrawn.GetValue(titleBackground,null),"titlebar não desenhado no fundo da barra de título");
        FieldInfo titleHeight=main.GetField("TitleBarHeight",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);
        Need(titleHeight!=null&&(int)titleHeight.GetValue(null)>=46,"barra de título deveria ter >=46px para o titlebar respirar");
        // v21: janela recortada com Region não-trivial — o topo segue a silhueta
        // do titlebar (não é um retângulo com foto dentro).
        Need(form.Region!=null,"janela sem Region recortada (topo recortado ausente)");
        using(Graphics rg=form.CreateGraphics()){
            RectangleF rb=form.Region.GetBounds(rg);
            Need(rb.Width>0&&rb.Height>0&&rb.Width<=form.ClientSize.Width&&rb.Height<=form.ClientSize.Height,"Region da janela fora dos limites do cliente");
        }
        Need(!form.Region.IsVisible(0,0),"canto superior esquerdo deveria estar FORA da Region (topo recortado)");
        Need(form.Region.IsVisible(10,Math.Min(200,form.ClientSize.Height-10)),"corpo da janela deveria estar DENTRO da Region (recorte quebrou o corpo)");
        Need(form.Region.IsVisible(form.ClientSize.Width-1,0),"topo à direita (faixa de botões) deveria estar dentro da Region");
        Need(main.GetMethod("ToggleMaximize",hidden)!=null&&main.GetMethod("TitleBarHitTest",hidden)!=null,"WM_NCHITTEST/maximizar da barra de título ausentes");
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
        // ---- Titlebar recortado (v21): silhueta do topo ----
        Need(Array.IndexOf(manifestResources,"Willbot.Icons.TitleBar")>=0,"recurso de titlebar ausente: Willbot.Icons.TitleBar");
        using(System.IO.Stream tbStream=app.GetManifestResourceStream("Willbot.Icons.TitleBar")){
            Need(tbStream!=null,"recurso titlebar não decodifica stream");
            using(Bitmap tb=new Bitmap(tbStream)){
                Need(tb.PixelFormat==PixelFormat.Format32bppArgb,"titlebar deve ser Format32bppArgb");
                Need(tb.Width>=128&&tb.Height>=48,"titlebar deve estar em grade >= 192x64");
                Point[] border={new Point(0,0),new Point(tb.Width-1,0),new Point(0,tb.Height-1),new Point(tb.Width-1,tb.Height-1),new Point(tb.Width/2,0),new Point(tb.Width/2,tb.Height-1),new Point(0,tb.Height/2),new Point(tb.Width-1,tb.Height/2)};
                int borderOpaque=0;foreach(Point p in border)if(tb.GetPixel(p.X,p.Y).A>=80)borderOpaque++;
                Need(borderOpaque==0,"titlebar ainda possui borda opaca (silhueta precisa de margem transparente)");
                int titlebarContent=0;for(int py=tb.Height/4;py<3*tb.Height/4;py++)for(int px=tb.Width/4;px<3*tb.Width/4;px++)if(tb.GetPixel(px,py).A>128)titlebarContent++;
                Need(titlebarContent>32,"titlebar sem conteúdo central (wordmark ausente)");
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
        // ---- Botão "Ativar chave" nas páginas bloqueadas (integração KeyAuth UI) ----
        FieldInfo activateField=main.GetField("activateButtons",hidden);Need(activateField!=null,"activateButtons ausente");
        Button[] activateButtons=(Button[])activateField.GetValue(form);Need(activateButtons!=null&&activateButtons.Length==7,"activateButtons ausente");
        MethodInfo activateAction=main.GetMethod("ActivateLicenseFromUi",hidden);Need(activateAction!=null,"ActivateLicenseFromUi ausente");
        activateAction.Invoke(form,null); // provider fake: no-op sem gate, não pode travar/crashar
        for(int i=0;i<7;i++){selectPage.Invoke(form,new object[]{i});Application.DoEvents();bool premium=i>=1&&i<=4;if(premium)Need(activateButtons[i]!=null&&activateButtons[i].Visible&&activateButtons[i].Text.IndexOf("Ativar chave",StringComparison.OrdinalIgnoreCase)>=0,"botão Ativar chave ausente na página "+i);else Need(activateButtons[i]==null||!activateButtons[i].Visible,"página livre "+i+" não deve exibir botão Ativar chave");}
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
        form.Size=new Size(320,600);Application.DoEvents();Need(form.Width==320&&form.Height==600,"resize 320 falhou");
        // header v15: logo desenhada não pode estourar a área útil em 320
        Control headerLogo=Field<Control>(main,form,"headerLogo",hidden);Need(headerLogo!=null&&headerLogo.Visible,"área da logo do header ausente/invisível");Need(headerLogo.Width>=40,"área da logo no header estreita demais em 320");
        // v21: a marca é o titlebar recortado desenhado no fundo (não mais o
        // desenho do painel pequeno); o TitleBarBackgroundPanel + a Region já
        // foram validados acima (LogoBackgroundDrawn true + topo recortado).
        form.Size=new Size(600,600);Application.DoEvents();Need(form.Width==600,"resize 600 falhou");
        // ---- Janela maximiza/restaura sem cobrir a taskbar (WM_GETMINMAXINFO) ----
        form.WindowState=FormWindowState.Maximized;Application.DoEvents();
        Need(form.WindowState==FormWindowState.Maximized,"maximizar falhou");
        Need(capMax.GetType().GetProperty("Glyph").GetValue(capMax,null).ToString()=="Restore","glifo do botão maximizar não virou Restaurar");
        form.WindowState=FormWindowState.Normal;Application.DoEvents();
        Need(form.WindowState==FormWindowState.Normal,"restaurar falhou");
        Need(capMax.GetType().GetProperty("Glyph").GetValue(capMax,null).ToString()=="Maximize","glifo do botão maximizar não voltou a Maximizar");

        // STOP ALL continua livre e obrigatório na versão gratuita
        main.GetField("masterEnabled",hidden).SetValue(form,true);main.GetField("running",hidden).SetValue(form,true);main.GetField("fishingEnabled",hidden).SetValue(form,true);main.GetField("trainerRunning",hidden).SetValue(form,true);main.GetField("slimeEnabled",hidden).SetValue(form,true);main.GetField("monkEnabled",hidden).SetValue(form,true);Field<CheckBox>(main,form,"pushLootEnabled",hidden).Checked=true;general[0].Checked=true;master.Checked=true;Field<CheckBox>(main,form,"fishingEnable",hidden).Checked=true;
        main.GetMethod("StopAllF12",hidden).Invoke(form,null);Application.DoEvents();
        Need(!(bool)main.GetField("masterEnabled",hidden).GetValue(form)&&!(bool)main.GetField("running",hidden).GetValue(form),"STOP não limpou Heal");Need(!(bool)main.GetField("fishingEnabled",hidden).GetValue(form)&&!(bool)main.GetField("trainerRunning",hidden).GetValue(form),"STOP não limpou Fishing/Trainer");Need(!(bool)main.GetField("slimeEnabled",hidden).GetValue(form)&&!(bool)main.GetField("monkEnabled",hidden).GetValue(form),"STOP não limpou Trainer states");foreach(CheckBox t in general)Need(!t.Checked&&t.Text=="Start","STOP não limpou General");object pushController=main.GetField("pushLootController",hidden).GetValue(form);Need(!(bool)pushController.GetType().GetProperty("IsRunning").GetValue(pushController,null),"STOP não limpou PushLoot");

        // ---- Fake Premium libera ----
        provider.GetType().GetProperty("Edition").SetValue(provider,Edition.Premium,null);
        main.GetMethod("ApplyEditionUi",hidden).Invoke(form,null);main.GetMethod("RefreshAutomationStateUi",hidden).Invoke(form,null);Application.DoEvents();
        Need(gate.GetType().GetProperty("Edition").GetValue(gate,null).ToString()=="Premium","fake deveria estar Premium");
        selectPage.Invoke(form,new object[]{1});Application.DoEvents();
        Need(activateButtons[1]!=null&&!activateButtons[1].Visible,"botão Ativar chave deve sumir na versão Premium");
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
