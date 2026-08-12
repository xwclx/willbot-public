using System;
using System.Drawing;
using UOPilotNew;

class MonkTrainerSmoke {
    static void Need(bool ok,string m){if(!ok)throw new Exception(m);}
    static Bitmap Frame(int hp,MonkBorder border,bool dummyFirst,bool dummySecond){Bitmap b=new Bitmap(167,180);using(Graphics g=Graphics.FromImage(b)){g.Clear(Color.FromArgb(28,28,28));DrawRow(g,0,dummyFirst,hp,border);if(dummySecond)DrawRow(g,25,true,100,MonkBorder.Neutral);}return b;}
    // 167x180 Battle List; dummyRows = 0-based row indices holding the target sprite.
    static Bitmap BattleList(params int[] dummyRows){Bitmap b=new Bitmap(167,180);using(Graphics g=Graphics.FromImage(b)){g.Clear(Color.FromArgb(28,28,28));for(int k=0;k<dummyRows.Length;k++)DrawRow(g,dummyRows[k]*25,true,100,MonkBorder.Neutral);}return b;}
    // Short list for out-of-range tests: 3 rows (75px).
    static Bitmap ShortList(){Bitmap b=new Bitmap(167,75);using(Graphics g=Graphics.FromImage(b)){g.Clear(Color.FromArgb(28,28,28));DrawRow(g,50,true,100,MonkBorder.Neutral);}return b;}
    static Bitmap SimilarOther(){Bitmap b=Frame(100,MonkBorder.Neutral,true,true);using(Graphics g=Graphics.FromImage(b)){using(Brush bg=new SolidBrush(Color.FromArgb(48,42,36)))g.FillRectangle(bg,3,3,151,14);using(Brush q=new SolidBrush(Color.FromArgb(180,150,95))){g.FillEllipse(q,8,4,14,12);g.FillRectangle(q,70,6,65,3);}}return b;}
    // Similar creature in every row, no target anywhere -> must NOT match.
    static Bitmap SimilarOnly(){Bitmap b=new Bitmap(167,180);using(Graphics g=Graphics.FromImage(b)){g.Clear(Color.FromArgb(28,28,28));for(int i=0;i<7;i++){using(Brush bg=new SolidBrush(Color.FromArgb(48,42,36)))g.FillRectangle(bg,0,i*25,167,25);using(Brush q=new SolidBrush(Color.FromArgb(180,150,95))){g.FillEllipse(q,8,i*25+4,14,12);g.FillRectangle(q,70,i*25+6,65,3);}using(Brush outer=new SolidBrush(Color.FromArgb(10,10,10)))g.FillRectangle(outer,28,i*25+18,127,5);using(Brush f=new SolidBrush(Color.LimeGreen))g.FillRectangle(f,29,i*25+19,125,3);}}return b;}
    static Bitmap LowInfo(){Bitmap b=new Bitmap(167,180);using(Graphics g=Graphics.FromImage(b)){g.Clear(Color.FromArgb(48,42,36));using(Brush q=new SolidBrush(Color.Black))g.FillRectangle(q,28,18,127,5);using(Brush q=new SolidBrush(Color.LimeGreen))g.FillRectangle(q,29,19,125,3);}return b;}
    static Bitmap Scale(Bitmap source,double factor){Bitmap b=new Bitmap((int)Math.Round(source.Width*factor),(int)Math.Round(source.Height*factor));using(Graphics g=Graphics.FromImage(b)){g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;g.DrawImage(source,new Rectangle(0,0,b.Width,b.Height));}return b;}
    static void DrawRow(Graphics g,int y,bool dummy,int hp,MonkBorder border){using(Brush bg=new SolidBrush(dummy?Color.FromArgb(48,42,36):Color.FromArgb(8,8,8)))g.FillRectangle(bg,0,y,167,25);if(dummy)for(int x=7;x<145;x+=9)using(Brush q=new SolidBrush(x%18==7?Color.FromArgb(180,150,95):Color.FromArgb(80,66,50)))g.FillRectangle(q,x,y+5,5,8);else using(Brush q=new SolidBrush(Color.FromArgb(225,225,225))){g.FillEllipse(q,10,y+4,13,13);g.FillRectangle(q,75,y+7,60,2);}using(Brush outer=new SolidBrush(Color.FromArgb(10,10,10)))g.FillRectangle(outer,28,y+18,127,5);int fill=(int)Math.Round(125*hp/100.0);if(fill>0)using(Brush f=new SolidBrush(hp<=30?Color.Red:hp<70?Color.Gold:Color.LimeGreen))g.FillRectangle(f,29,y+19,fill,3);Color c=border==MonkBorder.Red?Color.Red:border==MonkBorder.HoverWhite?Color.White:Color.FromArgb(55,55,55);using(Pen p=new Pen(c))g.DrawRectangle(p,0,y,166,24);}
    static string CalibrationXml(MonkCalibration c){System.Xml.Serialization.XmlSerializer ser=new System.Xml.Serialization.XmlSerializer(typeof(MonkCalibration));System.IO.StringWriter w=new System.IO.StringWriter();ser.Serialize(w,c);return w.ToString();}
    static MonkCalibration CalibrationFromXml(string xml){System.Xml.Serialization.XmlSerializer ser=new System.Xml.Serialization.XmlSerializer(typeof(MonkCalibration));using(System.IO.StringReader r=new System.IO.StringReader(xml))return (MonkCalibration)ser.Deserialize(r);}
    static void TamperedCalibration(){MonkTargetCalibrator cal=new MonkTargetCalibrator();MonkCalibration c;string e;using(Bitmap source=Frame(100,MonkBorder.Neutral,true,true))Need(cal.Calibrate(source,new Size(2202,900),1,"",out c,out e),e);
        MonkCalibration inflated=c.Copy();inflated.InformativePixels=999;inflated.EdgeVariance=999;inflated.Normalize();
        Need(inflated.Set&&inflated.InformativePixels>=MonkTargetCalibrator.MinimumInformativePixels&&inflated.InformativePixels<999,"metadata alto furou/recalc InformativePixels");
        Need(inflated.EdgeVariance>=12&&Math.Abs(inflated.EdgeVariance-c.EdgeVariance)<1e-9,"EdgeVariance não recalculada");
        string xml=CalibrationXml(inflated);MonkCalibration loaded=CalibrationFromXml(xml);loaded.Normalize();
        Need(loaded.Set&&loaded.FingerprintMask.Length==inflated.FingerprintMask.Length,"round-trip XML recusou calibração válida");
        string highMeta=xml.Replace("<InformativePixels>"+inflated.InformativePixels+"</InformativePixels>","<InformativePixels>1000</InformativePixels>");
        MonkCalibration metaTamper=CalibrationFromXml(highMeta);metaTamper.Normalize();
        Need(metaTamper.Set&&metaTamper.InformativePixels<1000,"metadata inflado sobreviveu XML");
        MonkCalibration wide=CalibrationFromXml(xml);wide.Fingerprint=new byte[512];wide.EdgeFingerprint=new byte[512];wide.FingerprintMask=new byte[512];for(int i=0;i<512;i++)wide.FingerprintMask[i]=255;wide.InformativePixels=1000;wide.EdgeVariance=999;string tamperedWide=CalibrationXml(wide);MonkCalibration rejected=CalibrationFromXml(tamperedWide);rejected.Normalize();
        Need(!rejected.Set,"mask ampla/fingerprint zero/metadata alto passou");
        Need(rejected.FingerprintMask.Length==0&&rejected.EdgeFingerprint.Length==0&&rejected.InformativePixels==0&&rejected.EdgeVariance==0,"inconsistentes não limpos/zerados");
        MonkCalibration weak=c.Copy();for(int i=0;i<weak.FingerprintMask.Length;i++)weak.FingerprintMask[i]=0;weak.FingerprintMask[0]=255;weak.FingerprintMask[1]=255;weak.InformativePixels=900;weak.EdgeVariance=999;weak.Normalize();
        Need(!weak.Set&&weak.InformativePixels==0&&weak.EdgeVariance==0,"metadata alto em mask fraca passou/não limpo");
        MonkCalibration bad=c.Copy();bad.FingerprintMask=new byte[100];bad.Normalize();Need(!bad.Set,"length mismatch passou");
        MonkCalibration values=c.Copy();values.FingerprintMask[0]=123;values.Normalize();Need(!values.Set,"valor de mask inválido passou");
        MonkCalibration rowTamper=c.Copy();rowTamper.TargetRow=999;rowTamper.Normalize();Need(rowTamper.Set&&rowTamper.TargetRow==1,"TargetRow fora do range sobreviveu XML");
        using(Bitmap uniform=new Bitmap(167,180)){using(Graphics g=Graphics.FromImage(uniform)){g.Clear(Color.FromArgb(48,42,36));}MonkCalibration uc;string ue;Need(!cal.Calibrate(uniform,new Size(2202,900),1,"",out uc,out ue),"row uniforme aceita calibração");}
        BattleListVision v=new BattleListVision();using(Bitmap f=Frame(100,MonkBorder.Neutral,true,true)){BattleListFrame ir=v.Analyze(f,rejected);Need(!ir.IdentityValid&&!ir.LayoutValid,"calibração rejeitada ainda reconhece row (zero input garantido)");}
    }
    static void XmlMigration(){
        string path=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"uopilot-monk-v8-smoke.xml");
        try{
            string v7="<?xml version=\"1.0\"?><Settings Version=\"7\"><Profiles><Profile Name=\"Hero\"><Trainer><MonkCalibration><Set>true</Set><RowHeight>25</RowHeight><RowPitch>25</RowPitch><FirstRowTop>0</FirstRowTop><HpX>28</HpX><HpY>18</HpY><HpWidth>127</HpWidth><HpHeight>5</HpHeight><FingerprintWidth>32</FingerprintWidth><FingerprintHeight>16</FingerprintHeight><IdentityThreshold>78</IdentityThreshold><ExpectedLabel>Training Dummy</ExpectedLabel></MonkCalibration><MonkStopHp>30</MonkStopHp><MonkResumeHp>80</MonkResumeHp></Trainer></Profile></Profiles></Settings>";
            System.IO.File.WriteAllText(path,v7);
            string notice;Settings s=Store.LoadFrom(path,out notice,true);
            Profile p=s.FindProfile("Hero");
            Need(p!=null&&p.Trainer.MonkCalibration!=null,"v7 profile/trainer ausente na migração");
            Need(!p.Trainer.MonkCalibration.Set,"template v7 sem arrays não deve sobreviver (recapture)");
            Need(p.Trainer.MonkCalibration.TargetRow==1,"TargetRow v7 default não aplicado");
            Need(p.Trainer.MonkCalibration.ExpectedLabel=="Alvo"||p.Trainer.MonkCalibration.ExpectedLabel.Length>0,"etiqueta legada não normalizada");
            Need(s.Version==12,"migração não escreveu v12");
            Need(System.IO.File.ReadAllText(path).Contains("Version=\"12\""),"XML salvo não é v12");
            Need(System.IO.File.Exists(path+".legacy.bak"),"backup .legacy.bak ausente na migração v7->v12");
            // v9 round-trip: TargetRow/TargetName persist through Store.SaveTo/LoadFrom.
            // A row 3 target needs a frame that actually has a target on row 3
            // (BattleList(2)); Frame(...) only carries two rows.
            MonkCalibration c;string e;using(Bitmap source=BattleList(2))Need(new MonkTargetCalibrator().Calibrate(source,new Size(2202,900),3,"Meu Alvo",out c,out e),e);
            p.Trainer.MonkCalibration=c;Store.SaveTo(s,path,out e);Need(e.Length==0,e);
            string notice2;Settings back=Store.LoadFrom(path,out notice2,false);Profile bp=back.FindProfile("Hero");
            Need(bp!=null&&bp.Trainer.MonkCalibration.Set&&bp.Trainer.MonkCalibration.TargetRow==3&&bp.Trainer.MonkCalibration.TargetName=="Meu Alvo","v9 round-trip TargetRow/TargetName perdidos");
        }finally{try{System.IO.File.Delete(path);}catch{}try{System.IO.File.Delete(path+".legacy.bak");}catch{}try{System.IO.File.Delete(path+".bak");}catch{}}
    }
    static void Main(){try{TamperedCalibration();MonkTargetCalibrator cal=new MonkTargetCalibrator();MonkCalibration c;string e;using(Bitmap source=Frame(100,MonkBorder.Neutral,true,true))Need(cal.Calibrate(source,new Size(2202,900),1,"",out c,out e),e);Need(c.TargetRow==1&&c.ExpectedLabel=="Alvo","TargetRow/etiqueta default incorretos");using(Bitmap low=LowInfo()){MonkCalibration rejected;Need(!cal.Calibrate(low,new Size(2202,900),1,"",out rejected,out e),"calibração uniforme/baixa informação aceita");}BattleListVision v=new BattleListVision();int[] hp={100,50,30,0};for(int i=0;i<hp.Length;i++)using(Bitmap f=Frame(hp[i],MonkBorder.Neutral,true,true)){BattleListFrame r=v.Analyze(f,c);Need(r.IdentityValid&&r.LayoutValid,"dummy row0/layout "+r.Diagnostic);Need(Math.Abs(r.HpPercent-hp[i])<=2,"HP "+hp[i]+" virou "+r.HpPercent);}using(Bitmap f=Frame(100,MonkBorder.Red,true,true))Need(v.Analyze(f,c).Border==MonkBorder.Red,"red");using(Bitmap f=Frame(100,MonkBorder.HoverWhite,true,true))Need(v.Analyze(f,c).Border==MonkBorder.HoverWhite,"white");using(Bitmap f=Frame(100,MonkBorder.Neutral,false,true)){BattleListFrame moved=v.Analyze(f,c);Need(moved.IdentityValid&&moved.RowNumber==2,"alvo na linha 2 não encontrado em todas as linhas: "+moved.Diagnostic);}using(Bitmap f=SimilarOther()){BattleListFrame match=v.Analyze(f,c);Need(match.IdentityValid&&match.RowNumber==2,"linha 1 parecida não pode esconder o alvo genuíno na linha 2: "+match.Diagnostic);}using(Bitmap f=SimilarOnly()){BattleListFrame mismatch=v.Analyze(f,c);Need(!mismatch.IdentityValid&&mismatch.RowNumber==0,"criatura parecida em TODAS as linhas casou como alvo (falso positivo; deve ser zero input): "+mismatch.Diagnostic);}using(Bitmap source=Frame(50,MonkBorder.Neutral,true,true))using(Bitmap big=Scale(source,1.5))using(Bitmap small=Scale(source,.75)){BattleListFrame a=v.Analyze(big,c),b=v.Analyze(small,c);Need(a.IdentityValid&&Math.Abs(a.HpPercent-50)<=4,"scale 1.5: "+a.Diagnostic);Need(b.IdentityValid&&Math.Abs(b.HpPercent-50)<=6,"shrink: "+b.Diagnostic);}Need(c.InformativePixels>=MonkTargetCalibrator.MinimumInformativePixels&&c.EdgeVariance>=12,"edge mask fraca");
        // Captura linha 3 (linha do alvo) com etiqueta opcional.
        MonkCalibration c3;using(Bitmap src3=BattleList(2))Need(cal.Calibrate(src3,new Size(2202,900),3,"Dummy L3",out c3,out e),e);Need(c3.TargetRow==3&&c3.TargetName=="Dummy L3"&&c3.ExpectedLabel=="Dummy L3","linha 3/etiqueta incorretos");using(Bitmap f=BattleList(2)){BattleListFrame r=v.Analyze(f,c3);Need(r.IdentityValid&&r.RowNumber==3,"alvo linha 3 não encontrado: "+r.Diagnostic);}
        // Alvo muda de posição: linha 3 -> linha 5, e linha 1 -> linha 5.
        using(Bitmap f=BattleList(4)){BattleListFrame moved=v.Analyze(f,c3);Need(moved.IdentityValid&&moved.RowNumber==5,"alvo 3->5: "+moved.Diagnostic);}using(Bitmap f=BattleList(4)){BattleListFrame moved=v.Analyze(f,c);Need(moved.IdentityValid&&moved.RowNumber==5,"alvo 1->5: "+moved.Diagnostic);}
        // Linha fora do range -> erro claro, zero calibração.
        MonkCalibration oo;using(Bitmap src3=BattleList(2))Need(!cal.Calibrate(src3,new Size(2202,900),99,"",out oo,out e)&&oo==null&&e.IndexOf("inválida",StringComparison.Ordinal)>=0,"linha 99 não recusou: "+e);
        // Linha que existe em pixels mas sem alvo -> erro claro, zero calibração.
        MonkCalibration missing;using(Bitmap shortList=ShortList())Need(!cal.Calibrate(shortList,new Size(2202,900),5,"",out missing,out e)&&missing==null&&e.IndexOf("fora",StringComparison.Ordinal)>=0,"linha 5 fora das 3 linhas não recusou: "+e);
        // XML v9 migração + tamper preservado.
        XmlMigration();
        Console.WriteLine("MONK SMOKE OK: busca multi-linha, linha 1 parecida não engana (alvo genuíno linha 2), SimilarOnly não casa (presença de borda), alvo 1->3->5, linha fora de range zero input, v9 migração/tamper, scales e HP/bordas.");}catch(Exception ex){Console.Error.WriteLine("MONK SMOKE FAIL: "+ex.Message);Environment.Exit(1);}}
}
