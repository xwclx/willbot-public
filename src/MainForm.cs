using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Threading;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace UOPilotNew {
    public delegate bool HotkeySettingsSave(Settings settings,out string error);
    class ClassicBevelPanel : Panel {
        public ClassicBevelPanel(){DoubleBuffered=true;BackColor=Color.FromArgb(53,51,44);}
        protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);Rectangle r=ClientRectangle;if(r.Width<2||r.Height<2)return;using(Pen dark=new Pen(Color.FromArgb(23,23,19)))e.Graphics.DrawRectangle(dark,0,0,r.Width-1,r.Height-1);using(Pen light=new Pen(Color.FromArgb(119,112,95))){e.Graphics.DrawLine(light,1,1,r.Width-2,1);e.Graphics.DrawLine(light,1,1,1,r.Height-2);}}
    }

    enum NavActivity { None,Armed,Running,Warning,Fault }
    static class NavIconCache {
        // Ícones de navegação embutidos (assets\embedded via /resource:).
        // Carregados uma única vez (cache estático), com fallback procedural
        // quando um recurso estiver ausente ou não decodificar.
        static readonly string[] Names={"General","Heal","AutoFishing","Trainer","Tools","Hotkeys","Debug"};
        static Bitmap[] cache;
        public static Bitmap Get(int index){
            if(index<0||index>=Names.Length)return null;
            if(cache==null){
                cache=new Bitmap[Names.Length];
                Assembly asm=typeof(ClassicNavButton).Assembly;
                for(int i=0;i<Names.Length;i++){
                    Stream s=null;
                    try{
                        s=asm.GetManifestResourceStream("Willbot.Icons."+Names[i]);
                        if(s!=null)using(s)cache[i]=new Bitmap(s);
                    }catch(Exception){if(s!=null)try{s.Dispose();}catch{}cache[i]=null;}
                }
            }
            return cache[index];
        }
        public static void DisposeAll(){
            if(cache==null)return;
            for(int i=0;i<cache.Length;i++){
                if(cache[i]!=null){try{cache[i].Dispose();}catch{}cache[i]=null;}
            }
            cache=null;
        }
    }
    static class LogoCache {
        // Logo do Willbot embutido (assets\embedded\logo-willbot.png via /resource:
        // Willbot.Icons.Logo). Carregado uma única vez, com fallback procedural
        // no HeaderLogoPanel quando o recurso estiver ausente ou não decodificar.
        static Bitmap logo;
        public static Bitmap Get(){
            if(logo!=null)return logo;
            Assembly asm=typeof(ClassicNavButton).Assembly;
            Stream s=null;
            try{
                s=asm.GetManifestResourceStream("Willbot.Icons.Logo");
                if(s!=null)using(s)logo=new Bitmap(s);
            }catch(Exception){if(s!=null)try{s.Dispose();}catch{}logo=null;}
            return logo;
        }
        public static void DisposeAll(){
            if(logo!=null){try{logo.Dispose();}catch{}logo=null;}
        }
    }
    class HeaderLogoPanel : Panel {
        // Painel do header que desenha a logo embutida proporcionalmente, sem
        // distorção, dentro da área disponível (colunas 0+1 do headerGrid).
        // Se o recurso faltar, mantém o desenho textual legado ("W" + "Willbot").
        public const int TargetHeight=34;
        public int DrawnWidth{get;private set;}
        public int DrawnHeight{get;private set;}
        public HeaderLogoPanel(){DoubleBuffered=true;BackColor=Color.FromArgb(53,51,44);}
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            Rectangle r=ClientRectangle;
            DrawnWidth=0;DrawnHeight=0;
            if(r.Width<8||r.Height<8)return;
            Bitmap logo=LogoCache.Get();
            if(logo==null){DrawFallback(e.Graphics,r);return;}
            int availW=r.Width-6,availH=Math.Min(r.Height-6,TargetHeight);
            if(availW<4||availH<4){DrawFallback(e.Graphics,r);return;}
            GraphicsState state=e.Graphics.Save();
            e.Graphics.SmoothingMode=SmoothingMode.HighQuality;
            e.Graphics.InterpolationMode=InterpolationMode.HighQualityBicubic;
            e.Graphics.PixelOffsetMode=PixelOffsetMode.HighQuality;
            e.Graphics.CompositingQuality=CompositingQuality.HighQuality;
            float scale=Math.Min((float)availW/logo.Width,(float)availH/logo.Height);
            int w=(int)Math.Round(logo.Width*scale),h=(int)Math.Round(logo.Height*scale);
            DrawnWidth=w;DrawnHeight=h;
            int x=(r.Width-w)/2,y=(r.Height-h)/2;
            e.Graphics.DrawImage(logo,x,y,w,h);
            e.Graphics.Restore(state);
        }
        void DrawFallback(Graphics g,Rectangle r){
            using(Font markFont=new Font(FontFamily.GenericSerif,23,FontStyle.Bold))
            using(SolidBrush markBrush=new SolidBrush(Color.FromArgb(214,169,54)))
                g.DrawString("W",markFont,markBrush,new PointF(6,(r.Height-30)/2f));
            using(Font brandFont=new Font(FontFamily.GenericSerif,17,FontStyle.Bold))
            using(SolidBrush brandBrush=new SolidBrush(Color.FromArgb(242,235,216)))
                g.DrawString("Willbot",brandFont,brandBrush,new PointF(40,(r.Height-24)/2f));
        }
    }
    class ClassicNavButton : Button {
        public const int ArtVersion=4;
        bool selected,hovered,pressed,blocked,indicatorVisible,indicatorOn;
        NavActivity activity;
        int glyphIndex;
        public bool Selected {get{return selected;}set{if(selected!=value){selected=value;Invalidate();}}}
        public NavActivity Activity {get{return activity;}set{if(activity!=value){activity=value;Invalidate();}}}
        public int GlyphIndex {get{return glyphIndex;}set{glyphIndex=value;Invalidate();}}
        public bool Blocked {get{return blocked;}set{if(blocked!=value){blocked=value;Invalidate();}}}
        // Indicador ON/OFF no topo do botão de aba: retângulo curto verde (ON)
        // ou cinza (OFF). Exibido apenas nas abas de módulos (indicatorVisible).
        public bool IndicatorVisible {get{return indicatorVisible;}set{if(indicatorVisible!=value){indicatorVisible=value;Invalidate();}}}
        public bool IndicatorOn {get{return indicatorOn;}set{if(indicatorOn!=value){indicatorOn=value;Invalidate();}}}
        public ClassicNavButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseVisualStyleBackColor=false;ForeColor=Color.FromArgb(242,235,216);}
        protected override void OnMouseEnter(EventArgs e){hovered=true;Invalidate();base.OnMouseEnter(e);}
        protected override void OnMouseLeave(EventArgs e){hovered=false;pressed=false;Invalidate();base.OnMouseLeave(e);}
        protected override void OnMouseDown(MouseEventArgs e){pressed=true;Invalidate();base.OnMouseDown(e);}
        protected override void OnMouseUp(MouseEventArgs e){pressed=false;Invalidate();base.OnMouseUp(e);}
        protected override void OnPaint(PaintEventArgs e){
            e.Graphics.SmoothingMode=SmoothingMode.None;e.Graphics.PixelOffsetMode=PixelOffsetMode.None;
            Color back=pressed?Color.FromArgb(36,35,31):Color.FromArgb(70,66,56);
            Color dark=Color.FromArgb(23,23,19),relief=Color.FromArgb(119,112,95),gold=Color.FromArgb(214,169,54);
            e.Graphics.Clear(back);Rectangle r=ClientRectangle;if(r.Width<8||r.Height<8)return;
            bool inverted=pressed||selected;
            using(Pen edge=new Pen(dark))e.Graphics.DrawRectangle(edge,0,0,r.Width-1,r.Height-1);
            using(Pen topLeft=new Pen(inverted?dark:relief,2)){
                e.Graphics.DrawLine(topLeft,2,2,r.Width-3,2);e.Graphics.DrawLine(topLeft,2,2,2,r.Height-3);
            }
            using(Pen bottomRight=new Pen(inverted?relief:dark,2)){
                e.Graphics.DrawLine(bottomRight,2,r.Height-3,r.Width-3,r.Height-3);e.Graphics.DrawLine(bottomRight,r.Width-3,2,r.Width-3,r.Height-3);
            }
            DrawPlate(e.Graphics);
            if(selected){using(SolidBrush stripe=new SolidBrush(Color.FromArgb(184,179,165)))e.Graphics.FillRectangle(stripe,5,r.Height-4,r.Width-10,2);}
            DrawGlyphOrIcon(e.Graphics);
            if(indicatorVisible){Color signal=indicatorOn?Color.FromArgb(83,191,91):Color.FromArgb(158,151,135);using(SolidBrush b=new SolidBrush(signal))e.Graphics.FillRectangle(b,(r.Width-26)/2,3,26,4);}
            if(blocked)DrawLock(e.Graphics);
            if(Focused)ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(r,-8,-8),selected?gold:ForeColor,back);
        }
        static void Box(Graphics g,Brush b,int x,int y,int w,int h){g.FillRectangle(b,x,y,w,h);}
        static Color Shade(Color c,int n){return Color.FromArgb(Math.Max(0,Math.Min(255,c.R+n)),Math.Max(0,Math.Min(255,c.G+n)),Math.Max(0,Math.Min(255,c.B+n)));}
        static void Px(Graphics g,Color c,int x,int y,int w,int h){using(SolidBrush b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);}
        static void Poly(Graphics g,Color c,Point[] p){using(SolidBrush b=new SolidBrush(c))g.FillPolygon(b,p);}
        static void Line(Graphics g,Color c,int x1,int y1,int x2,int y2,int w){using(Pen p=new Pen(c,w)){p.StartCap=LineCap.Square;p.EndCap=LineCap.Square;g.DrawLine(p,x1,y1,x2,y2);}}
        void DrawPlate(Graphics g){
            Color[] a;switch(glyphIndex){case 0:a=new Color[]{Color.FromArgb(116,108,49),Color.FromArgb(96,91,39),Color.FromArgb(76,73,34),Color.FromArgb(57,57,29)};break;case 1:a=new Color[]{Color.FromArgb(112,38,48),Color.FromArgb(87,27,38),Color.FromArgb(67,23,32),Color.FromArgb(45,20,27)};break;case 2:a=new Color[]{Color.FromArgb(38,103,111),Color.FromArgb(29,82,91),Color.FromArgb(25,65,75),Color.FromArgb(20,47,58)};break;case 3:a=new Color[]{Color.FromArgb(86,71,111),Color.FromArgb(68,58,91),Color.FromArgb(54,48,76),Color.FromArgb(39,37,57)};break;case 4:a=new Color[]{Color.FromArgb(122,78,43),Color.FromArgb(99,60,34),Color.FromArgb(78,47,29),Color.FromArgb(55,35,25)};break;case 5:a=new Color[]{Color.FromArgb(105,45,35),Color.FromArgb(80,32,29),Color.FromArgb(61,27,27),Color.FromArgb(40,22,24)};break;default:a=new Color[]{Color.FromArgb(44,94,139),Color.FromArgb(37,72,111),Color.FromArgb(31,57,88),Color.FromArgb(25,40,62)};break;}for(int i=0;i<4;i++)a[i]=Shade(a[i],pressed?-12:0);
            Px(g,Color.FromArgb(18,18,17),4,4,38,38);Px(g,Shade(a[0],22),5,5,36,1);Px(g,Shade(a[0],16),5,6,1,35);Px(g,a[0],6,6,34,8);Px(g,a[1],6,14,34,9);Px(g,a[2],6,23,34,9);Px(g,a[3],6,32,34,8);Px(g,Shade(a[3],-14),40,6,1,35);Px(g,Shade(a[3],-14),6,40,35,1);if(hovered&&!pressed)Px(g,Shade(a[0],20),7,7,32,3);int s=(glyphIndex+1)*7;Px(g,Shade(a[1],18),8+s%9,17,2,1);Px(g,Shade(a[2],14),25+s%7,27,1,2);Px(g,Shade(a[0],-15),31-s%5,10,2,1);Px(g,Shade(a[3],18),10+s%11,35,1,1);
        }
        void DrawGlyph(Graphics g){
            GraphicsState state=g.Save();g.SmoothingMode=SmoothingMode.None;g.PixelOffsetMode=PixelOffsetMode.None;g.TranslateTransform((ClientSize.Width-32)/2,(ClientSize.Height-32)/2);
            using(SolidBrush outline=new SolidBrush(Color.FromArgb(23,23,19)))using(SolidBrush ivory=new SolidBrush(Color.FromArgb(242,235,216)))using(SolidBrush metal=new SolidBrush(Color.FromArgb(170,166,150)))using(SolidBrush metalDark=new SolidBrush(Color.FromArgb(105,103,94)))using(SolidBrush yellow=new SolidBrush(Color.FromArgb(232,187,54)))using(SolidBrush yellowShadow=new SolidBrush(Color.FromArgb(181,116,30)))using(SolidBrush yellowHi=new SolidBrush(Color.FromArgb(255,235,139)))using(SolidBrush red=new SolidBrush(Color.FromArgb(205,55,47)))using(SolidBrush redShadow=new SolidBrush(Color.FromArgb(139,30,30)))using(SolidBrush redHi=new SolidBrush(Color.FromArgb(255,138,132)))using(SolidBrush wood=new SolidBrush(Color.FromArgb(139,88,45)))using(SolidBrush woodHi=new SolidBrush(Color.FromArgb(195,132,66)))using(SolidBrush blue=new SolidBrush(Color.FromArgb(91,144,224)))using(SolidBrush blueHi=new SolidBrush(Color.FromArgb(161,210,255)))using(SolidBrush gold=new SolidBrush(Color.FromArgb(214,169,54))){
                switch(glyphIndex){
                    case 0: // rosto amarelo, construído somente com pixels inteiros
                        Box(g,outline,7,4,18,2);Box(g,outline,4,7,24,18);Box(g,outline,7,25,18,3);Box(g,yellow,6,7,20,17);Box(g,yellowShadow,6,20,4,4);Box(g,yellowShadow,10,24,12,2);Box(g,yellowHi,9,7,12,3);Box(g,outline,10,12,4,5);Box(g,outline,20,12,4,5);Box(g,ivory,11,12,2,2);Box(g,ivory,21,12,2,2);Box(g,outline,11,20,3,2);Box(g,outline,14,22,8,2);Box(g,outline,22,20,3,2);break;
                    case 1: // cruz robusta
                        Box(g,outline,11,2,10,8);Box(g,outline,4,9,24,14);Box(g,outline,11,22,10,8);Box(g,red,13,4,6,22);Box(g,red,6,11,20,10);Box(g,redShadow,6,18,20,3);Box(g,redShadow,17,4,2,22);Box(g,redHi,8,11,5,3);Box(g,redHi,13,6,3,7);break;
                    case 2: // vara, carretilha, linha e anzol J
                        Box(g,outline,4,24,5,6);Box(g,wood,6,22,4,7);Box(g,outline,8,19,5,6);Box(g,woodHi,9,20,3,4);Box(g,outline,11,16,5,6);Box(g,wood,12,17,3,4);Box(g,outline,14,13,5,6);Box(g,woodHi,15,14,3,4);Box(g,outline,17,10,5,6);Box(g,wood,18,11,3,4);Box(g,outline,20,7,5,6);Box(g,woodHi,21,8,3,4);Box(g,outline,23,4,6,5);Box(g,wood,24,5,4,3);Box(g,outline,8,20,8,8);Box(g,gold,10,22,4,4);Box(g,metalDark,28,7,2,16);Box(g,metal,27,21,3,7);Box(g,metalDark,23,26,6,3);Box(g,metalDark,22,23,2,5);Box(g,ivory,24,25,3,2);break;
                    case 3: // espada metálica e wand/cristal cruzados
                        Box(g,outline,4,25,5,5);Box(g,wood,6,22,5,6);Box(g,outline,9,19,5,6);Box(g,woodHi,10,20,3,4);Box(g,outline,12,16,5,6);Box(g,wood,13,17,3,4);Box(g,outline,15,13,5,6);Box(g,blue,16,14,3,4);Box(g,outline,17,8,7,7);Box(g,blue,19,10,3,3);Box(g,blueHi,20,9,2,2);Box(g,outline,24,3,5,5);Box(g,metalDark,21,6,5,6);Box(g,metal,18,10,5,7);Box(g,metal,15,14,5,7);Box(g,metal,12,18,5,7);Box(g,ivory,22,7,2,3);Box(g,outline,8,22,9,3);Box(g,gold,10,23,4,3);Box(g,outline,5,25,6,5);break;
                    case 4: // canivete aberto
                        g.FillPolygon(outline,new Point[]{new Point(3,21),new Point(18,16),new Point(29,5),new Point(30,11),new Point(20,20),new Point(16,27),new Point(5,27)});g.FillPolygon(metal,new Point[]{new Point(16,16),new Point(27,7),new Point(27,11),new Point(19,18)});Box(g,ivory,23,10,4,2);g.FillPolygon(red,new Point[]{new Point(5,22),new Point(17,18),new Point(20,21),new Point(16,25),new Point(6,25)});Box(g,redShadow,6,24,10,2);Box(g,redHi,8,21,7,2);Box(g,gold,16,19,4,4);Box(g,outline,17,20,2,2);break;
                    default: // inseto simétrico
                        Box(g,outline,13,3,3,5);Box(g,outline,20,3,3,5);Box(g,outline,10,7,16,5);Box(g,outline,8,11,20,16);Box(g,outline,11,27,14,3);Box(g,red,12,9,12,17);Box(g,redShadow,12,20,12,6);Box(g,redHi,14,10,4,5);Box(g,outline,17,9,2,18);Box(g,outline,5,12,5,3);Box(g,outline,3,9,3,3);Box(g,outline,26,12,5,3);Box(g,outline,30,9,2,3);Box(g,outline,4,18,6,3);Box(g,outline,26,18,6,3);Box(g,outline,5,25,6,3);Box(g,outline,25,25,6,3);break;
                }
            }
            g.Restore(state);
        }
        void DrawGlyphV2(Graphics g){
            GraphicsState state=g.Save();g.TranslateTransform((ClientSize.Width-32)/2+(pressed?1:0),(ClientSize.Height-32)/2+(pressed?1:0));Color ink=Color.FromArgb(20,20,19),ivory=Color.FromArgb(244,238,211),silver=Color.FromArgb(183,191,194),silverDark=Color.FromArgb(91,101,108),white=Color.FromArgb(239,249,250),gold=Color.FromArgb(218,164,51),goldHi=Color.FromArgb(255,221,105),red=Color.FromArgb(205,48,46),redDark=Color.FromArgb(111,25,30),redHi=Color.FromArgb(255,105,79),wood=Color.FromArgb(117,69,38),woodHi=Color.FromArgb(190,119,58),blue=Color.FromArgb(44,137,224),blueHi=Color.FromArgb(153,225,255);
            switch(glyphIndex){
                case 0:Px(g,ink,10,3,12,2);Px(g,ink,6,5,20,3);Px(g,ink,4,8,24,16);Px(g,ink,7,24,18,4);Px(g,ink,10,28,12,1);Px(g,Color.FromArgb(224,165,35),6,8,20,15);Px(g,Color.FromArgb(239,190,47),8,5,16,20);Px(g,Color.FromArgb(249,207,65),6,10,20,9);Px(g,goldHi,10,6,10,3);Px(g,Color.FromArgb(177,109,28),8,22,16,3);Px(g,Color.FromArgb(197,132,31),6,19,3,4);Px(g,ink,9,12,5,6);Px(g,ink,19,12,5,6);Px(g,ivory,10,12,2,2);Px(g,ivory,20,12,2,2);Px(g,ink,11,20,2,2);Px(g,ink,13,22,7,2);Px(g,ink,20,20,2,2);Px(g,ivory,14,21,6,1);break;
                case 1: // cruz de cura vertical/horizontal, rubi em quatro tons
                    Px(g,ink,11,2,10,8);Px(g,ink,4,9,24,14);Px(g,ink,11,22,10,8);Px(g,redDark,12,3,8,26);Px(g,redDark,5,10,22,12);Px(g,Color.FromArgb(158,32,40),13,4,6,24);Px(g,Color.FromArgb(158,32,40),6,11,20,10);Px(g,red,13,5,5,21);Px(g,red,7,11,18,8);Px(g,redHi,14,5,3,10);Px(g,redHi,7,12,7,3);Px(g,Color.FromArgb(255,174,139),14,6,2,4);Px(g,blue,27,4,2,3);Px(g,blueHi,28,3,1,2);Px(g,Color.FromArgb(96,190,255),4,24,2,2);break;
                case 2:Line(g,ink,5,27,25,6,5);Line(g,wood,5,27,25,6,3);Line(g,woodHi,8,24,24,8,1);Px(g,ink,3,25,7,5);Px(g,wood,4,25,5,4);Px(g,woodHi,5,25,2,2);Px(g,ink,9,20,9,9);Px(g,silverDark,10,21,7,7);Px(g,gold,12,22,4,4);Px(g,goldHi,12,22,2,2);Px(g,blueHi,16,24,3,2);Line(g,ivory,26,6,28,23,1);Px(g,silverDark,27,22,2,6);Px(g,silver,26,26,3,3);Px(g,ink,22,27,5,2);Px(g,ink,21,24,2,4);Px(g,white,23,27,3,1);Px(g,blue,27,17,2,2);break;
                case 3:Line(g,ink,5,27,25,7,5);Line(g,wood,5,27,25,7,3);Line(g,woodHi,7,25,22,10,1);Px(g,ink,22,3,7,7);Poly(g,blue,new Point[]{new Point(25,3),new Point(29,7),new Point(25,11),new Point(21,7)});Px(g,blueHi,24,4,2,3);Px(g,white,25,4,1,1);Poly(g,ink,new Point[]{new Point(4,4),new Point(9,5),new Point(23,22),new Point(20,25),new Point(5,10)});Poly(g,silverDark,new Point[]{new Point(5,5),new Point(8,6),new Point(22,22),new Point(20,23),new Point(6,9)});Poly(g,silver,new Point[]{new Point(5,5),new Point(8,6),new Point(21,21),new Point(19,20),new Point(6,8)});Line(g,white,7,7,18,19,1);Px(g,ink,17,20,9,3);Px(g,gold,18,20,7,2);Px(g,goldHi,19,20,3,1);Px(g,ink,22,22,5,8);Px(g,redDark,23,23,3,6);Px(g,redHi,23,23,1,4);Px(g,gold,22,29,5,2);break;
                case 4:Poly(g,ink,new Point[]{new Point(13,18),new Point(18,12),new Point(27,4),new Point(30,5),new Point(29,11),new Point(20,18),new Point(17,22)});Poly(g,silverDark,new Point[]{new Point(16,18),new Point(20,12),new Point(28,6),new Point(27,10),new Point(19,18)});Poly(g,silver,new Point[]{new Point(18,16),new Point(21,11),new Point(28,6),new Point(27,9),new Point(19,17)});Line(g,white,21,12,27,7,1);Px(g,ink,18,11,2,2);Px(g,ink,21,8,2,2);Px(g,ink,24,5,2,2);Poly(g,ink,new Point[]{new Point(3,18),new Point(8,15),new Point(19,18),new Point(22,22),new Point(17,28),new Point(6,27),new Point(2,23)});Poly(g,redDark,new Point[]{new Point(5,19),new Point(9,17),new Point(18,19),new Point(20,22),new Point(16,26),new Point(7,25),new Point(4,23)});Poly(g,Color.FromArgb(155,53,40),new Point[]{new Point(6,19),new Point(16,19),new Point(19,22),new Point(15,24),new Point(7,24),new Point(5,22)});Px(g,redHi,7,19,7,2);Px(g,gold,16,19,5,5);Px(g,goldHi,17,20,2,2);Px(g,ink,18,21,2,2);break;
                case 5:Line(g,ink,13,8,8,3,2);Line(g,ink,19,8,24,3,2);Px(g,redHi,7,2,2,2);Px(g,redHi,24,2,2,2);Line(g,ink,11,13,4,9,2);Line(g,ink,10,17,3,17,2);Line(g,ink,11,21,5,27,2);Line(g,ink,21,13,28,9,2);Line(g,ink,22,17,29,17,2);Line(g,ink,21,21,27,27,2);Px(g,ink,11,7,10,5);Px(g,ink,8,11,16,15);Px(g,ink,11,26,10,4);Px(g,Color.FromArgb(229,74,35),12,8,8,4);Px(g,red,10,12,12,6);Px(g,Color.FromArgb(185,49,30),10,19,12,6);Px(g,redDark,12,25,8,3);Px(g,Color.FromArgb(255,139,54),12,12,3,4);Px(g,redHi,13,9,4,2);Px(g,ink,15,8,2,20);Px(g,goldHi,17,13,3,2);break;
                default:Px(g,ink,4,7,20,17);Px(g,Color.FromArgb(55,72,94),6,9,16,13);Px(g,Color.FromArgb(85,112,143),7,9,14,3);Px(g,blueHi,8,10,5,1);Px(g,ink,11,14,17,15);Px(g,Color.FromArgb(38,66,102),13,16,13,11);Px(g,Color.FromArgb(66,111,165),14,16,11,3);Px(g,silver,22,24,3,2);Poly(g,ink,new Point[]{new Point(18,10),new Point(26,10),new Point(22,16),new Point(27,16),new Point(16,28),new Point(19,19),new Point(14,19)});Poly(g,gold,new Point[]{new Point(20,11),new Point(24,11),new Point(20,17),new Point(24,17),new Point(18,24),new Point(20,18),new Point(16,18)});Px(g,goldHi,20,12,2,5);Px(g,blueHi,14,7,2,2);break;
            }g.Restore(state);
        }
        void DrawGlyphOrIcon(Graphics g){
            // Ícone embutido (PNG 92x92) desenhado proporcionalmente no tamanho
            // lógico atual do botão. Se o recurso faltar, mantém o desenho
            // procedural (DrawGlyphV2) para não quebrar a UI.
            Bitmap icon=NavIconCache.Get(glyphIndex);
            if(icon==null){DrawGlyphV2(g);return;}
            Rectangle r=ClientRectangle;
            int pad=3;
            int availW=r.Width-2*pad,availH=r.Height-2*pad;
            if(availW<8||availH<8){DrawGlyphV2(g);return;}
            float scale=Math.Min((float)availW/icon.Width,(float)availH/icon.Height);
            int w=(int)Math.Round(icon.Width*scale),h=(int)Math.Round(icon.Height*scale);
            int x=(r.Width-w)/2+(pressed?1:0),y=(r.Height-h)/2+(pressed?1:0);
            GraphicsState state=g.Save();
            g.SmoothingMode=SmoothingMode.HighQuality;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.CompositingQuality=CompositingQuality.HighQuality;
            g.DrawImage(icon,x,y,w,h);
            g.Restore(state);
        }
        static void DrawLock(Graphics g){
            // Discrete amber padlock badge in the top-left corner. Purely visual;
            // the blocked state is also exposed via AccessibleName and tooltip.
            const int x=3,y=4;
            Color amber=Color.FromArgb(224,168,57),amberHi=Color.FromArgb(255,221,105),dark=Color.FromArgb(23,23,19);
            // shackle ring
            Px(g,dark,x+1,y,7,2);Px(g,dark,x+1,y+1,2,4);Px(g,dark,x+6,y+1,2,4);Px(g,amberHi,x+3,y+1,3,1);
            // body
            Px(g,amber,x,y+4,9,6);Px(g,amberHi,x,y+4,9,1);
            // keyhole
            Px(g,dark,x+4,y+6,2,2);
        }
    }

    class ClassicButton : Button {
        public ClassicButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseVisualStyleBackColor=false;}
        protected override void OnPaint(PaintEventArgs e){Color back=Enabled?Color.FromArgb(70,66,56):Color.FromArgb(53,51,44);Color text=Enabled?Color.FromArgb(242,235,216):Color.FromArgb(158,151,135);e.Graphics.Clear(back);Rectangle r=ClientRectangle;if(r.Width>1&&r.Height>1)using(Pen border=new Pen(Enabled?Color.FromArgb(119,112,95):Color.FromArgb(85,81,70)))e.Graphics.DrawRectangle(border,0,0,r.Width-1,r.Height-1);TextRenderer.DrawText(e.Graphics,Text,Font,r,text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);if(Focused&&Enabled)ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(r,-4,-4),text,back);}
    }

    class ClassicToggleButton : CheckBox {
        bool mousePressed;
        public bool Pressed {get{return Checked;}set{Checked=value;}}
        public ClassicToggleButton(){Appearance=Appearance.Button;AutoCheck=true;TextAlign=ContentAlignment.MiddleCenter;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
        protected override void OnMouseDown(MouseEventArgs e){mousePressed=true;Invalidate();base.OnMouseDown(e);}
        protected override void OnMouseUp(MouseEventArgs e){mousePressed=false;Invalidate();base.OnMouseUp(e);}
        protected override void OnMouseLeave(EventArgs e){mousePressed=false;Invalidate();base.OnMouseLeave(e);}
        protected override void OnCheckedChanged(EventArgs e){Invalidate();base.OnCheckedChanged(e);}
        protected override void OnPaint(PaintEventArgs e){Color back=Checked?Color.FromArgb(43,42,37):Color.FromArgb(70,66,56),light=Color.FromArgb(119,112,95),dark=Color.FromArgb(23,23,19);e.Graphics.Clear(back);Rectangle r=ClientRectangle;bool inset=Checked||mousePressed;using(Pen a=new Pen(inset?dark:light,2)){e.Graphics.DrawLine(a,1,1,r.Width-2,1);e.Graphics.DrawLine(a,1,1,1,r.Height-2);}using(Pen b=new Pen(inset?light:dark,2)){e.Graphics.DrawLine(b,1,r.Height-2,r.Width-2,r.Height-2);e.Graphics.DrawLine(b,r.Width-2,1,r.Width-2,r.Height-2);}TextRenderer.DrawText(e.Graphics,Text,Font,r,Enabled?Color.FromArgb(242,235,216):Color.FromArgb(158,151,135),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);if(Focused)ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(r,-5,-5));}
    }

    class ClassicMenuButton : Button {
        public ClassicMenuButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseVisualStyleBackColor=false;Cursor=Cursors.Hand;}
        protected override void OnPaint(PaintEventArgs e){
            e.Graphics.Clear(Enabled?Color.FromArgb(70,66,56):Color.FromArgb(53,51,44));Rectangle r=ClientRectangle;if(r.Width>1&&r.Height>1)using(Pen p=new Pen(Color.FromArgb(119,112,95)))e.Graphics.DrawRectangle(p,0,0,r.Width-1,r.Height-1);
            int cx=r.Width/2,top=(r.Height-20)/2;using(SolidBrush dot=new SolidBrush(Color.FromArgb(242,235,216))){for(int i=0;i<3;i++)e.Graphics.FillEllipse(dot,cx-3,top+i*7,6,6);}
            if(Focused)ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(r,-6,-6));
        }
    }

    class MainForm : Form,IAutomationSupervisorHost {
        // Window metrics are logical pixels at 100% DPI. WinForms scales them physically at higher DPI.
        static readonly Size DefaultWindowSize=new Size(330,720);
        const bool DpiAwareManifest=true;
        long monkOperation,pushLootOperation,eatFoodOperation;
        bool generalRunning; long generalOperation; bool generalStatusSubscribed; bool eatFoodEnabled,alarmEnabled,logoutEnabled,moveEnabled,move2Enabled,walkEnabled; bool move2FiredWired;
        Settings cfg; Profile currentProfile; bool profileActive,loadingUi; long generation,ammoOperation; IntPtr target=IntPtr.Zero; uint targetPid; Size calibratedSize; string lastObservedTitle;
        System.Threading.Timer timer; volatile bool running,recalibrating,operationCancelled,masterEnabled,fishingEnabled,fishingStopRequested,trainerRunning,slimeEnabled,monkEnabled;
        bool finalDisposeStarted,ammoStatusSubscribed,suppressAttachCombo,suppressProfileCombo,resumeTransition,hotkeysLoaded,hookInstalled;readonly object monitorGate=new object(),pushSnapshotGate=new object(); readonly HashSet<string> resizeRedetectAttempted=new HashSet<string>();
        readonly AutoFishingController fishingController=new AutoFishingController(); readonly TrainerInputController trainerInput=new TrainerInputController(); readonly PushLootController pushLootController=new PushLootController(); readonly SlimeTrainerController slimeController=new SlimeTrainerController(); readonly MonkTrainerController monkController=new MonkTrainerController(); readonly GeneralController generalController=new GeneralController(); readonly EatFoodController eatFoodController=new EatFoodController(); readonly AlarmController alarmController=new AlarmController(); readonly AlarmController logoutController=new AlarmController(); readonly MoveController moveController=new MoveController(); readonly Move2Controller move2Controller=new Move2Controller(); readonly WalkController walkController=new WalkController(); readonly BattleListDetector battleListDetector=new BattleListDetector();
        // Sequencia de teclas do "Deslogar Char" (hardcoded por enquanto). Cada
        // passo envia um chord (Vk + Ctrl) e depois espera DelayMs; o ultimo
        // passo nao tem espera trailing (o runner nao dorme apos o ultimo envio,
        // embora o DelayMs fique preenchido para uniformidade/teste).
        // 6x Ctrl+L (0x4C) a 10000ms de intervalo (t=0,10,20,30,40,50s), F11
        // (0x7A) em t=5s e Ctrl+F11 (0x7A) em t=15s.
        internal struct LogoutKeyStep {
            public readonly ushort Vk;
            public readonly bool Ctrl;
            public readonly int DelayMs;
            public LogoutKeyStep(ushort vk,bool ctrl,int delayMs){Vk=vk;Ctrl=ctrl;DelayMs=delayMs;}
        }
        internal static readonly LogoutKeyStep[] LogoutSequence=new LogoutKeyStep[]{
            new LogoutKeyStep(0x4C,true,5000),
            new LogoutKeyStep(0x7A,false,5000),
            new LogoutKeyStep(0x4C,true,5000),
            new LogoutKeyStep(0x7A,true,5000),
            new LogoutKeyStep(0x4C,true,10000),
            new LogoutKeyStep(0x4C,true,10000),
            new LogoutKeyStep(0x4C,true,10000),
            new LogoutKeyStep(0x4C,true,10000),
        };
        volatile bool logoutSequenceBusy; CancellationTokenSource logoutSequenceCts;
        ClientSelectionOverlay activeOverlay; PointSelectionOverlay activePointOverlay; int tickBusy; TextBox debug;
        Label profileInfo,pinIndicator,status=null,f12Help=null,hpInfo,mpInfo,hpState,mpState,fishingHotkeyHelp,trainerHotkeyHelp,fishingStatus,battleRegionState,slimeMotherState,slimeAttackState,slimeStatus,monkStatus,monkCalibrationState,ammoSourceState,ammoDestinationState,ammoStatus,pushLootDestinationState,pushLootStatus,pushLootHotkey,generalStatus,healStatus,eatFoodStatus,eatFoodPointState,alarmStatus,alarmRegionState,logoutStatus,logoutRegionState,moveStatus,moveRegionState,move2Status,move2RegionState,walkStatus;
        Control fishingStart; Button fishingTest,ammoTest,ammoStop,slimeTest; CheckBox master,fishingEnable,slimeEnable,monkEnable,ammoConfirmEnter,pushLootEnabled,eatFoodEnable,alarmEnable,logoutEnable,logoutRelogarEnable,moveEnable,move2Enable,walkEnable,fishingBackground; ComboBox attachCombo,slimeButton,profileCombo,moveKey1,moveKey2,move2AttackKey;         Button profileDelete,stopAllNow,eatFoodStart,alarmSelectRegion,logoutSelectRegion,moveSelectRegion,move2SelectRegion,detectBarsButton; NumericUpDown fishingDelay,fishingInterval,fishingCycleLimit,ammoHold,pushLootHold,slimeInterval,monkStopHp,monkResumeHp,monkTargetRow,eatFoodInterval,alarmSensitivity,alarmCooldown,logoutSensitivity,logoutCooldown,logoutRelogarInterval,moveSensitivity,moveCooldown,moveInterval1,moveInterval2,move2AttackInterval,move2MoveInterval,walkStepInterval; TextBox monkTargetName; TableLayoutPanel ruleGrid; Button buyNowButton,activateStripButton;Label licenseExpiryLabel;
        CheckBox[] active=new CheckBox[3]; TextBox[] keys=new TextBox[3]; ComboBox[] manaMode=new ComboBox[3]; NumericUpDown[] threshold=new NumericUpDown[3],minimumMana=new NumericUpDown[3],cooldown=new NumericUpDown[3]; Label[] last=new Label[3];
        CheckBox[] walkStepEnable=new CheckBox[6]; ComboBox[] walkKey=new ComboBox[6]; NumericUpDown[] walkHoldSeconds=new NumericUpDown[6];
        string[] lastRuleReason=new string[3];long[] lastRuleLogTicks=new long[3],sendFailureBackoffUntil=new long[3];
        CheckBox[] generalEnable=new CheckBox[4]; ComboBox[] generalKey=new ComboBox[4]; NumericUpDown[] generalInterval=new NumericUpDown[4]; ToolTip generalTooltip;
        Button pushLootRun,pushLootStop,fishingRodButton,fishingWaterButton;Label fishingModeNote;
        ClassicNavButton[] navigationButtons=new ClassicNavButton[7];
        Panel[] contentPanels=new Panel[7];
        Panel contentHost;
        int selectedContentIndex;
        string[] navigationNames={"General","Heal","Auto Fishing","Trainer","Tools","Hotkeys","Debug"};
        HeaderLogoPanel headerLogo;Icon appIcon;
        Panel operationalStrip,workspace;
        ToolTip shellTooltip;
        System.Threading.Timer barRefreshTimer;int refreshState,refreshLoggedState;long lastRefreshStateLogTicks;
        // Timer leve (1,5s) que observa o título da janela ANEXADA (mesmo HWND).
        // Quando o personagem troca dentro da mesma janela (título muda), o perfil
        // é trocado automaticamente via SwitchProfile. Só lê Native.Title (barato)
        // e só é criado quando há alvo anexado.
        const int ProfileWatchPeriodMs=1500;System.Threading.Timer profileWatchTimer;
        // Timer leve de reavaliação da licença (sem rede: lê runtime\license.json
        // do disco). Garante que expirar/revogar a assinatura durante a sessão
        // bloqueie os módulos Premium mesmo com o app aberto. Descartado no Dispose.
        const int LicenseReevaluationPeriodMs=60000;System.Threading.Timer licenseTimer;
        System.Threading.Timer alarmStatusTimer;
        System.Threading.Timer logoutStatusTimer;
        System.Threading.Timer moveStatusTimer;
        System.Threading.Timer move2StatusTimer;
        System.Threading.Timer walkStatusTimer;
        readonly SpellInputController spellInputController=new SpellInputController();
        readonly GlobalKeyboardHook keyboardHook=new GlobalKeyboardHook();readonly GlobalHotkeyManager globalHotkeyManager;readonly HotkeyCaptureCoordinator hotkeyCaptureCoordinator=new HotkeyCaptureCoordinator();readonly AutomationSupervisor automationSupervisor;HotkeySettingsSave hotkeySettingsSave=Store.Save;TextBox[] hotkeyCapture=new TextBox[4];CheckBox[] hotkeyEnabled=new CheckBox[4];Label[] hotkeyState=new Label[4];string[] hotkeyEditorError={"","","",""};TextBox toolsHotkeyCapture;Label toolsHotkeyState;
        readonly EditionGate editionGate;readonly KeyAuthPlanProvider licenseProvider;Label[] editionNotices;Button[] activateButtons;MenuItem accountMenuLogoutItem;
        // Login OBRIGATÓRIO na abertura (Opção A): quando true e não há sessão/
        // ativação válida no cache, o MainForm abre o LoginForm modal antes do
        // uso; fechar a janela de login fecha o programa. Em produção este campo
        // é sempre true: o construtor de bypass que o desliga existe apenas no
        // build de smoke (#if SMOKE, build.ps1 -Smoke) e nunca no executável
        // vendido (Blocker B3). Os testes de UI injetam um provider fake pelo
        // construtor (IPlanProvider), que anula o login sem bypass real.
        bool mandatoryLoginEnabled = true;
        public MainForm():this((IPlanProvider)null){}
        internal MainForm(IGlobalHotkeyPlatform hotkeyPlatform,HotkeySettingsSave settingsSave):this(hotkeyPlatform,(IPlanProvider)null){hotkeySettingsSave=settingsSave??Store.Save;}
        internal MainForm(IGlobalHotkeyPlatform hotkeyPlatform):this(hotkeyPlatform,(IPlanProvider)null){}
#if SMOKE
        // Construtor de bypass de login APENAS no build de smoke (build.ps1
        // -Smoke / build-smoke.ps1): --smoke-ui abre a UI sem depender de
        // rede/login. Não compilado no executável de produção — o exe vendido
        // não contém caminho "pular login".
        internal MainForm(IGlobalHotkeyPlatform hotkeyPlatform,bool bypassMandatoryLogin):this(hotkeyPlatform,(IPlanProvider)null){mandatoryLoginEnabled=!bypassMandatoryLogin;}
#endif
        internal MainForm(IPlanProvider planProvider):this(null,planProvider){}
        internal MainForm(IGlobalHotkeyPlatform hotkeyPlatform,IPlanProvider planProvider){
            // KeyAuth DESATIVADO por decisão do usuário (sem venda por enquanto):
            // sem provider e sem login obrigatório; edição fica Premium (tudo
            // liberado). O código continua no projeto; reativar = LicenseConfig.KeyAuthEnabled=true.
            licenseProvider=planProvider==null&&LicenseConfig.KeyAuthEnabled?new KeyAuthPlanProvider():null;
            editionGate=new EditionGate(planProvider??(IPlanProvider)licenseProvider??(IPlanProvider)new PremiumPlanProvider());globalHotkeyManager=hotkeyPlatform==null?new GlobalHotkeyManager():new GlobalHotkeyManager(hotkeyPlatform);automationSupervisor=new AutomationSupervisor(this);string loadNotice;cfg=Store.Load(out loadNotice);bool made;currentProfile=cfg.GetOrCreateProfile("Default",out made);if(cfg.CalibWidth>0&&cfg.CalibHeight>0)calibratedSize=new Size(cfg.CalibWidth,cfg.CalibHeight);string registerError;LoadConfiguredHotkeysWithoutRegister(out registerError);hotkeysLoaded=true;globalHotkeyManager.Validator=ValidateGlobalHotkey;Text="Willbot";TopMost=cfg.AlwaysOnTop;Size=DefaultWindowSize;MinimumSize=new Size(320,560);FormBorderStyle=FormBorderStyle.Sizable;StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.Dpi;BackColor=Color.FromArgb(36,35,31);ForeColor=Color.FromArgb(242,235,216);monkController.StatusChanged+=MonkStatusChanged;Build();ApplyAppIcon();globalHotkeyManager.Triggered+=GlobalHotkeyTriggered;if(registerError.Length>0)Log("Hotkeys: "+registerError);            hookInstalled=keyboardHook.Install(delegate(int vk,bool up,bool injected){globalHotkeyManager.ObserveKey(vk,up,PhysicalModifiers(),injected);});if(!hookInstalled)Log("Hotkeys: hook global indisponível; captura usa fallback local.");if(loadNotice.Length>0)Log(loadNotice);Log("Aplicação aberta. Controles de ativação desligados; Trainer parado.");LogLicenseStatus();RefreshUi();StartLicenseReevaluationTimer();
#if !SMOKE
            System.Threading.ThreadPool.QueueUserWorkItem(delegate{string m=FetchAnnouncementText();if(m.Length>0)Ui(delegate{ShowAnnouncement(m);});});
#endif
            }

        void ApplyAppIcon(){
            // Ícone da janela + taskbar carregado do recurso embutido
            // Willbot.Icons.AppIcon. O Icon fica guardado em campo (appIcon)
            // para manter o handle vivo até o Dispose; falha mantém o default.
            try{
                Assembly asm=typeof(MainForm).Assembly;
                Stream s=asm.GetManifestResourceStream("Willbot.Icons.AppIcon");
                if(s!=null){using(s)appIcon=new Icon(s);}
            }catch(Exception){appIcon=null;}
            if(appIcon!=null)this.Icon=appIcon;
        }

        void Build(){
            hotkeyCaptureCoordinator.StateChanged+=HotkeyCaptureStateChanged;hotkeyCaptureCoordinator.CommitRequested+=HotkeyCaptureCommitRequested;hotkeyCaptureCoordinator.Rejected+=HotkeyCaptureRejected;keyboardHook.BeforeDetailedKeyEvent=HotkeyCapturePhysicalKey;globalHotkeyManager.TriggerFilter=AllowRuntimeHotkey;
            pushLootController.StatusChanged+=PushLootStatusChanged;
            eatFoodController.StatusChanged+=EatFoodStatusChanged;
            alarmController.AlarmFired+=AlarmFiredHandler;
            logoutController.AlarmFired+=LogoutFiredHandler;
            shellTooltip=new ToolTip();
            TableLayoutPanel shell=Grid(1,4);shell.Dock=DockStyle.Fill;shell.BackColor=Color.FromArgb(36,35,31);shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));shell.RowStyles.Add(new RowStyle(SizeType.Absolute,42));shell.RowStyles.Add(new RowStyle(SizeType.Absolute,100));shell.RowStyles.Add(new RowStyle(SizeType.Absolute,46));shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            ClassicBevelPanel header=new ClassicBevelPanel();header.Dock=DockStyle.Fill;header.Margin=Padding.Empty;TableLayoutPanel headerGrid=Grid(4,1);headerGrid.Dock=DockStyle.Fill;headerGrid.RowStyles.Add(new RowStyle(SizeType.Absolute,42));headerGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,34));headerGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,92));headerGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));headerGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,38));
            headerLogo=new HeaderLogoPanel();headerLogo.Dock=DockStyle.Fill;headerLogo.Margin=Padding.Empty;headerLogo.AccessibleName="Willbot logo";headerLogo.Cursor=Cursors.Hand;headerLogo.Click+=delegate{OpenWillbotShop();};shellTooltip.SetToolTip(headerLogo,"Willbot — willbot.shop");headerGrid.Controls.Add(headerLogo,0,0);headerGrid.SetColumnSpan(headerLogo,2);
             // Perfil agora é selecionável no header (ao lado da logo), substituindo
             // o label profileInfo. O botão de exclusão (profileDelete) fica no mesmo
             // painel para continuar acessível sem ocupar a faixa operacional.
             Panel profilePanel=new Panel();profilePanel.Dock=DockStyle.Fill;profileCombo=new ComboBox();profileCombo.DropDownStyle=ComboBoxStyle.DropDownList;profileCombo.Dock=DockStyle.Fill;profileCombo.Margin=new Padding(2,9,2,9);profileCombo.AccessibleName="Seletor de perfil";profileCombo.SelectedIndexChanged+=ProfileComboChanged;pinIndicator=new Label();pinIndicator.Text="◆";pinIndicator.Dock=DockStyle.Right;pinIndicator.Width=16;pinIndicator.TextAlign=ContentAlignment.MiddleCenter;pinIndicator.ForeColor=Color.FromArgb(214,169,54);pinIndicator.Visible=cfg.AlwaysOnTop;profileDelete=new ClassicButton();profileDelete.Text="✕";profileDelete.Dock=DockStyle.Right;profileDelete.Width=26;profileDelete.Margin=new Padding(2,7,4,7);profileDelete.AccessibleName="Excluir perfil";profileDelete.Click+=ProfileDeleteClicked;shellTooltip.SetToolTip(profileDelete,"Excluir o perfil atual");profilePanel.Controls.Add(profileCombo);profilePanel.Controls.Add(pinIndicator);profilePanel.Controls.Add(profileDelete);headerGrid.Controls.Add(profilePanel,2,0);PopulateProfileCombo();Button menu=new ClassicMenuButton();menu.Dock=DockStyle.Fill;menu.Margin=new Padding(2,5,3,5);ContextMenu menuItems=new ContextMenu();MenuItem top=new MenuItem("Manter na frente");top.Checked=cfg.AlwaysOnTop;top.Click+=delegate{string topError;if(!SetAlwaysOnTopTransactional(!cfg.AlwaysOnTop,top,out topError))Log("Falha ao salvar Manter na frente: "+topError);};menuItems.MenuItems.Add(top);string[] actionNames={"Configurações","Ajuda","Mensagens"};for(int i=0;i<actionNames.Length;i++){MenuItem item=new MenuItem(actionNames[i]);item.Click+=delegate(object sender,EventArgs e){MenuItem menuItem=(MenuItem)sender;if(menuItem.Text=="Mensagens")OpenAnnouncementFromMenu();else if(menuItem.Text=="Ajuda")ShowHelp();else Log(menuItem.Text+" — em projeto");};menuItems.MenuItems.Add(item);}accountMenuLogoutItem=new MenuItem("Sair da conta");accountMenuLogoutItem.Click+=delegate{LogoutAccountFromUi();};menuItems.MenuItems.Add(accountMenuLogoutItem);menu.Click+=delegate{menuItems.Show(menu,new Point(0,menu.Height));};headerGrid.Controls.Add(menu,3,0);header.Controls.Add(headerGrid);shell.Controls.Add(header,0,0);

            operationalStrip=new ClassicBevelPanel();operationalStrip.Dock=DockStyle.Fill;operationalStrip.Margin=Padding.Empty;TableLayoutPanel stripGrid=Grid(2,4);stripGrid.Dock=DockStyle.Fill;stripGrid.Padding=new Padding(7,4,7,4);stripGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));stripGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,96));stripGrid.RowStyles.Add(new RowStyle(SizeType.Absolute,20));stripGrid.RowStyles.Add(new RowStyle(SizeType.Absolute,20));stripGrid.RowStyles.Add(new RowStyle(SizeType.Absolute,20));stripGrid.RowStyles.Add(new RowStyle(SizeType.Absolute,32));
            TableLayoutPanel hpLine=Grid(2,1);hpLine.Dock=DockStyle.Fill;hpLine.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));hpLine.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,62));hpLine.RowStyles.Add(new RowStyle(SizeType.Absolute,20));hpState=new Label();hpState.Text="HP —";hpState.Dock=DockStyle.Fill;hpState.TextAlign=ContentAlignment.MiddleLeft;hpState.ForeColor=Color.FromArgb(255,138,132);hpState.Font=new Font(Font,FontStyle.Bold);hpState.AutoEllipsis=true;hpLine.Controls.Add(hpState,0,0);detectBarsButton=new ClassicButton();detectBarsButton.Text="Detectar";detectBarsButton.Dock=DockStyle.Fill;detectBarsButton.Margin=new Padding(4,1,0,1);detectBarsButton.Font=new Font(Font.FontFamily,7.5f,FontStyle.Bold);detectBarsButton.AccessibleName="Detectar barras";detectBarsButton.Click+=delegate{DetectBars();};shellTooltip.SetToolTip(detectBarsButton,"Detectar barras de vida e mana automaticamente");hpLine.Controls.Add(detectBarsButton,1,0);stripGrid.Controls.Add(hpLine,0,0);stopAllNow=new ClassicButton();stopAllNow.Text="STOP ALL";stopAllNow.Dock=DockStyle.Fill;stopAllNow.Margin=new Padding(6,2,0,2);stopAllNow.Font=new Font(Font.FontFamily,7.5f,FontStyle.Bold);stopAllNow.ForeColor=Color.White;stopAllNow.BackColor=Color.FromArgb(160,26,26);stopAllNow.FlatStyle=FlatStyle.Flat;stopAllNow.FlatAppearance.BorderColor=Color.FromArgb(210,80,80);stopAllNow.FlatAppearance.MouseOverBackColor=Color.FromArgb(200,40,40);stopAllNow.AccessibleName="STOP ALL emergência";stopAllNow.Click+=delegate{StopAllF12();};stripGrid.Controls.Add(stopAllNow,1,0);            buyNowButton=new ClassicButton();buyNowButton.Text="BUY NOW";buyNowButton.Dock=DockStyle.Fill;buyNowButton.Margin=new Padding(6,1,0,1);buyNowButton.Font=new Font(Font.FontFamily,7.5f,FontStyle.Bold);buyNowButton.BackColor=Color.FromArgb(41,121,255);buyNowButton.ForeColor=Color.White;buyNowButton.FlatStyle=FlatStyle.Flat;buyNowButton.FlatAppearance.BorderColor=Color.FromArgb(70,150,255);buyNowButton.AccessibleName="Comprar Willbot Premium";buyNowButton.Click+=delegate{OpenWillbotShop();};shellTooltip.SetToolTip(buyNowButton,"Comprar Willbot Premium em willbot.shop");stripGrid.Controls.Add(buyNowButton,1,1);activateStripButton=new ClassicButton();activateStripButton.Text="ATIVAR";activateStripButton.Dock=DockStyle.Fill;activateStripButton.Margin=new Padding(6,1,0,1);activateStripButton.Font=new Font(Font.FontFamily,7.5f,FontStyle.Bold);activateStripButton.AccessibleName="Ativar licença";activateStripButton.Click+=delegate{UpgradeLicenseFromUi();};shellTooltip.SetToolTip(activateStripButton,"Ativar o Premium na sua conta (requer login)");stripGrid.Controls.Add(activateStripButton,1,2);licenseExpiryLabel=new Label();licenseExpiryLabel.Dock=DockStyle.Fill;licenseExpiryLabel.TextAlign=ContentAlignment.MiddleLeft;licenseExpiryLabel.AutoEllipsis=true;licenseExpiryLabel.ForeColor=Color.FromArgb(143,209,127);licenseExpiryLabel.Font=new Font(Font.FontFamily,7.5f,FontStyle.Bold);licenseExpiryLabel.AccessibleName="Expiração da licença";licenseExpiryLabel.Text="";stripGrid.Controls.Add(licenseExpiryLabel,1,3);            mpState=new Label();mpState.Text="MP —";mpState.Dock=DockStyle.Fill;mpState.TextAlign=ContentAlignment.MiddleLeft;mpState.ForeColor=Color.FromArgb(143,184,255);mpState.Font=new Font(Font,FontStyle.Bold);mpState.AutoEllipsis=true;stripGrid.Controls.Add(mpState,0,1);Label attachLabel=new Label();attachLabel.Text="Cliente / janela anexada";attachLabel.Dock=DockStyle.Fill;attachLabel.TextAlign=ContentAlignment.MiddleLeft;stripGrid.Controls.Add(attachLabel,0,2);attachCombo=new ComboBox();attachCombo.DropDownStyle=ComboBoxStyle.DropDownList;attachCombo.Dock=DockStyle.Fill;attachCombo.Margin=new Padding(0,2,0,2);attachCombo.DropDown+=delegate{PopulateAttachCombo();};attachCombo.SelectedIndexChanged+=AttachComboChanged;stripGrid.Controls.Add(attachCombo,0,3);operationalStrip.Controls.Add(stripGrid);shell.Controls.Add(operationalStrip,0,1);

            TableLayoutPanel navigation=Grid(7,1);navigation.Name="navigationBar";navigation.Dock=DockStyle.Top;navigation.Height=46;navigation.Padding=new Padding(5,3,5,3);navigation.Margin=Padding.Empty;for(int i=0;i<7;i++){navigation.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/7));ClassicNavButton nav=new ClassicNavButton();nav.Name="nav"+navigationNames[i].Replace(" ","");nav.GlyphIndex=i;nav.Tag=i;nav.Dock=DockStyle.Fill;nav.Margin=new Padding(1,0,1,0);nav.AccessibleName=navigationNames[i];nav.Click+=NavigationClick;shellTooltip.SetToolTip(nav,navigationNames[i]);navigationButtons[i]=nav;navigation.Controls.Add(nav,i,0);}shell.Controls.Add(navigation,0,2);
            workspace=new Panel();workspace.Dock=DockStyle.Fill;workspace.Margin=Padding.Empty;workspace.BackColor=Color.FromArgb(36,35,31);contentHost=new ClassicBevelPanel();contentHost.Dock=DockStyle.Fill;contentHost.Padding=new Padding(3);workspace.Controls.Add(contentHost);shell.Controls.Add(workspace,0,3);
            for(int i=0;i<7;i++){Panel page=new Panel();page.Dock=DockStyle.Fill;page.Margin=Padding.Empty;page.Padding=Padding.Empty;page.BackColor=Color.FromArgb(53,51,44);page.ForeColor=Color.FromArgb(242,235,216);page.AutoScroll=true;page.TabStop=false;page.Visible=false;contentPanels[i]=page;contentHost.Controls.Add(page);}
            BuildGeneralNarrow(contentPanels[0]);BuildSpellsNarrow(contentPanels[1]);UpgradeHealToggle();BuildFishing(contentPanels[2]);UpgradeFishingToggle();BuildTrainer(contentPanels[3]);BuildToolsNarrow(contentPanels[4]);BuildToolsHotkeyEditor(contentPanels[4]);BuildHotkeysNarrow(contentPanels[5]);BuildDebug(contentPanels[6]);BuildFunctionalHotkeyEditors();ConfigureNarrowUi();

            Controls.Add(shell);ThemeControls(this);ApplyEditionUi();SelectContent(0);RefreshUi();
        }

        void ConfigureCompactUi(){
            if(ruleGrid!=null){for(int i=0;i<last.Length;i++)if(last[i]!=null)last[i].AutoEllipsis=true;foreach(Control value in ruleGrid.Controls){Label label=value as Label;if(label!=null)label.AutoEllipsis=true;}}
            if(fishingModeNote!=null){fishingModeNote.AutoEllipsis=true;shellTooltip.SetToolTip(fishingModeNote,fishingModeNote.Text);TableLayoutPanel fishingRoot=fishingModeNote.Parent.Parent as TableLayoutPanel;if(fishingRoot!=null){fishingRoot.Dock=DockStyle.Left;fishingRoot.Width=360;fishingRoot.Padding=new Padding(8);}TableLayoutPanel setupGrid=fishingDelay.Parent as TableLayoutPanel;if(setupGrid!=null){setupGrid.ColumnStyles[0]=new ColumnStyle(SizeType.Absolute,160);setupGrid.ColumnStyles[1]=new ColumnStyle(SizeType.Absolute,160);}if(fishingHotkeyHelp!=null){fishingHotkeyHelp.AutoEllipsis=true;shellTooltip.SetToolTip(fishingHotkeyHelp,fishingHotkeyHelp.Text);}}
            if(trainerHotkeyHelp!=null)trainerHotkeyHelp.AutoEllipsis=true;
            for(int i=0;i<generalEnable.Length;i++)if(generalEnable[i]!=null){generalEnable[i].Text="";generalEnable[i].AccessibleName="Ativar macro "+(i+1);}TableLayoutPanel generalGrid=generalEnable[0]==null?null:generalEnable[0].Parent as TableLayoutPanel;if(generalGrid!=null){generalGrid.Dock=DockStyle.Left;generalGrid.Width=310;generalGrid.ColumnStyles[0]=new ColumnStyle(SizeType.Absolute,40);generalGrid.ColumnStyles[1]=new ColumnStyle(SizeType.Absolute,120);generalGrid.ColumnStyles[2]=new ColumnStyle(SizeType.Absolute,138);}
            if(slimeEnable!=null){slimeEnable.Text="";slimeEnable.AccessibleName="Ativar Slime";}if(monkEnable!=null){monkEnable.Text="";monkEnable.AccessibleName="Ativar Monk";}
            TableLayoutPanel hotkeyGrid=hotkeyCapture[0]==null?null:hotkeyCapture[0].Parent as TableLayoutPanel;if(hotkeyGrid!=null){hotkeyGrid.Width=508;hotkeyGrid.Padding=new Padding(8);hotkeyGrid.ColumnCount=6;hotkeyGrid.ColumnStyles.Clear();hotkeyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,38));hotkeyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,145));hotkeyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,120));hotkeyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,68));hotkeyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,65));hotkeyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));Control stateHead=hotkeyGrid.GetControlFromPosition(4,0);if(stateHead!=null)hotkeyGrid.SetColumn(stateHead,5);for(int i=0;i<hotkeyState.Length;i++){if(hotkeyState[i]==null)continue;hotkeyGrid.SetColumn(hotkeyState[i],5);hotkeyState[i].AutoEllipsis=true;Button clear=new ClassicButton();clear.Text="Limpar";clear.Dock=DockStyle.Fill;clear.Tag=i;clear.Click+=delegate(object sender,EventArgs e){DisableHotkey((int)((Button)sender).Tag,false);};shellTooltip.SetToolTip(clear,"Limpar/Desativar");hotkeyGrid.Controls.Add(clear,4,i+1);}}
            TableLayoutPanel toolsEditor=toolsHotkeyCapture==null?null:toolsHotkeyCapture.Parent as TableLayoutPanel;if(toolsEditor!=null){toolsEditor.Width=500;toolsEditor.Padding=new Padding(8,2,8,2);toolsEditor.ColumnStyles[0]=new ColumnStyle(SizeType.Absolute,125);toolsEditor.ColumnStyles[1]=new ColumnStyle(SizeType.Absolute,72);toolsEditor.ColumnStyles[2]=new ColumnStyle(SizeType.Absolute,70);toolsEditor.ColumnStyles[3]=new ColumnStyle(SizeType.Percent,100);toolsHotkeyState.AutoEllipsis=true;}
            CompactTrainerGrid(slimeEnable,130,155);CompactTrainerGrid(monkEnable,155,155);CompactTrainerGrid(ammoHold,145,155);
            RemoveTrainerStopLabel(contentPanels[3]);
            if(hpInfo!=null){PrepareDebugInfo(hpInfo);hpInfo.TextChanged+=DebugInfoTextChanged;}
            if(mpInfo!=null){PrepareDebugInfo(mpInfo);mpInfo.TextChanged+=DebugInfoTextChanged;}
            if(contentPanels[4].Controls.Count>0)contentPanels[4].Controls[0].ForeColor=Color.FromArgb(201,192,170);
        }
        void UpgradeHealToggle(){if(master==null||master.Parent==null)return;TableLayoutPanel line=master.Parent as TableLayoutPanel;if(line==null)return;int col=line.GetColumn(master),row=line.GetRow(master);line.Controls.Remove(master);master.Dispose();ClassicToggleButton toggle=new ClassicToggleButton();toggle.Text="Start Heal";toggle.Font=new Font(Font,FontStyle.Bold);toggle.Dock=DockStyle.Fill;toggle.CheckedChanged+=delegate{if(loadingUi)return;if(!GuardHealStartToggle(toggle))return;masterEnabled=toggle.Checked;toggle.Text=toggle.Checked?"Stop Heal":"Start Heal";SetRuleControlsEnabled(masterEnabled);RefreshNavigationActivity();};master=toggle;line.Controls.Add(master,col,row);}
        void UpgradeFishingToggle(){if(fishingStart==null||fishingStart.Parent==null)return;TableLayoutPanel root=fishingStart.Parent as TableLayoutPanel;if(root==null)return;int col=root.GetColumn(fishingStart),row=root.GetRow(fishingStart);root.Controls.Remove(fishingStart);fishingStart.Dispose();ClassicToggleButton toggle=new ClassicToggleButton();toggle.Text="Pescar";toggle.Dock=DockStyle.Fill;toggle.Margin=new Padding(0,3,0,3);toggle.Click+=delegate{if(fishingController.IsRunning)StopFishing(false,"parado pelo usuario");else{SetFishingEnable(true);StartFishing(false);}};fishingStart=toggle;root.Controls.Add(fishingStart,col,row);}
        void UpgradeToolsPresentation(){if(pushLootHold==null||pushLootHold.Parent==null)return;TableLayoutPanel root=pushLootHold.Parent as TableLayoutPanel;if(root==null)return;int row=root.GetRow(pushLootHold);root.Controls.Remove(pushLootHold);TableLayoutPanel line=Grid(2,1);line.Dock=DockStyle.Top;line.Height=31;line.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,60));line.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,40));line.Controls.Add(NarrowLabel("Hold do mouse (ms)"),0,0);pushLootHold.Dock=DockStyle.Fill;pushLootHold.MaximumSize=new Size(150,0);line.Controls.Add(pushLootHold,1,0);root.Controls.Add(line,0,row);ReplaceUiText(root,"Origem: posição atual do mouse no cliente.","Origem: cursor atual; retorna à origem.");}
        static void ReplaceUiText(Control parent,string from,string to){if(parent.Text.IndexOf(from,StringComparison.Ordinal)>=0)parent.Text=parent.Text.Replace(from,to);foreach(Control child in parent.Controls)ReplaceUiText(child,from,to);}
        void ConfigureNarrowUi(){
            RemoveLegacyHotkeyButtons(contentPanels[4]);RemoveLegacyHotkeyButtons(contentPanels[6]);
            for(int i=0;i<contentPanels.Length;i++)NarrowTables(contentPanels[i]);
            // Every module owns the vertical scroll viewport.  A dock-filled child would
            // otherwise be compressed to the viewport and make its lower rows unreachable.
            int[] contentHeights={620,930,560,700,440,570,560};
            for(int i=0;i<contentPanels.Length;i++){
                Panel page=contentPanels[i];page.AutoScroll=true;page.HorizontalScroll.Enabled=false;
                page.HorizontalScroll.Visible=false;page.AutoScrollMinSize=new Size(0,contentHeights[i]);
            }
            MakePageRootScrollable(contentPanels[2],560);
            MakePageRootScrollable(contentPanels[3],700);
            MakePageRootScrollable(contentPanels[4],440);
            if(debug!=null){debug.WordWrap=true;debug.ScrollBars=ScrollBars.Vertical;}
            if(fishingModeNote!=null){fishingModeNote.AutoEllipsis=false;fishingModeNote.Text="Executa até desmarcar, Parar, STOP ALL ou erro.";}
            if(trainerHotkeyHelp!=null){trainerHotkeyHelp.TextAlign=ContentAlignment.MiddleLeft;trainerHotkeyHelp.AutoEllipsis=false;}
            TabControl tabs=FindTrainerTabs(contentPanels[3]);if(tabs!=null){tabs.SizeMode=TabSizeMode.Normal;tabs.ItemSize=Size.Empty;}
            // Tools tem 5 sub-abas (Push Loot, Eat Food, Alarme, Deslogar, Move): com a
            // janela minima a faixa fica estreita e a 5a aba sumiria atras das setas.
            // ItemSize fixo (60,24) + Multiline faz as abas quebrarem para uma segunda
            // linha em vez de ficarem escondidas — Move sempre acessivel.
            TabControl toolsTabs=FindTrainerTabs(contentPanels[4]);if(toolsTabs!=null){toolsTabs.SizeMode=TabSizeMode.Fixed;toolsTabs.ItemSize=new Size(60,24);toolsTabs.Multiline=true;}
        }
        static void RemoveLegacyHotkeyButtons(Control parent){for(int i=parent.Controls.Count-1;i>=0;i--){Control c=parent.Controls[i];Button b=c as Button;if(b!=null&&(b.Text=="Alterar"||b.Text=="Limpar")){parent.Controls.RemoveAt(i);b.Dispose();continue;}RemoveLegacyHotkeyButtons(c);}}
        void MakePageRootScrollable(Panel page,int height){
            if(page==null||page.Controls.Count==0)return;
            Control root=page.Controls[0];root.Dock=DockStyle.Top;root.Height=height;
            root.MinimumSize=new Size(0,height);root.MaximumSize=new Size(0,0);
        }
        void NarrowTables(Control parent){foreach(Control c in parent.Controls){TableLayoutPanel t=c as TableLayoutPanel;if(t!=null&&t.ColumnCount>1&&!(t.Parent is TabPage)){t.ColumnStyles.Clear();for(int i=0;i<t.ColumnCount;i++)t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/t.ColumnCount));}NarrowTables(c);}}
        TabControl FindTrainerTabs(Control parent){foreach(Control c in parent.Controls){TabControl t=c as TabControl;if(t!=null)return t;TabControl nested=FindTrainerTabs(c);if(nested!=null)return nested;}return null;}
        void CompactTrainerGrid(Control child,int first,int second){if(child==null)return;TableLayoutPanel grid=child.Parent as TableLayoutPanel;if(grid==null||grid.ColumnStyles.Count<3)return;grid.ColumnStyles[0]=new ColumnStyle(SizeType.Absolute,first);grid.ColumnStyles[1]=new ColumnStyle(SizeType.Absolute,second);grid.ColumnStyles[2]=new ColumnStyle(SizeType.Percent,100);foreach(Control c in grid.Controls){Label label=c as Label;if(label!=null){label.AutoEllipsis=true;shellTooltip.SetToolTip(label,label.Text);}}}
        void RemoveTrainerStopLabel(Control parent){}
        void PrepareDebugInfo(Label value){value.Height=22;value.Padding=new Padding(4,0,4,0);value.TextAlign=ContentAlignment.MiddleLeft;value.AutoEllipsis=true;value.Visible=value.Text.Length>0;}
        void DebugInfoTextChanged(object sender,EventArgs e){Label value=sender as Label;if(value!=null)value.Visible=value.Text.Length>0;}

        TableLayoutPanel NarrowStack(Control page,int height){TableLayoutPanel root=Grid(1,1);root.Dock=DockStyle.Top;root.AutoSize=true;root.AutoSizeMode=AutoSizeMode.GrowAndShrink;root.MinimumSize=new Size(0,height);root.Padding=new Padding(7);root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));page.Controls.Add(root);return root;}
        Label NarrowLabel(string text){Label l=new Label();l.Text=text;l.Dock=DockStyle.Fill;l.TextAlign=ContentAlignment.MiddleLeft;l.AutoEllipsis=false;l.AutoSize=false;return l;}
        void AddNarrowField(TableLayoutPanel grid,int row,string caption,Control value){grid.RowStyles.Add(new RowStyle(SizeType.Absolute,33));grid.Controls.Add(NarrowLabel(caption),0,row);value.Dock=DockStyle.Fill;value.Margin=new Padding(2,3,2,3);grid.Controls.Add(value,1,row);}
        GroupBox NarrowCard(string title,int height,out TableLayoutPanel grid){GroupBox box=new GroupBox();box.Text=title;box.Dock=DockStyle.Top;box.Height=height;box.Margin=new Padding(0,3,0,5);grid=Grid(2,1);grid.Dock=DockStyle.Fill;grid.Padding=new Padding(4,4,4,4);grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,96));grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));box.Controls.Add(grid);return box;}

        void BuildGeneralNarrow(Control page){TableLayoutPanel root=NarrowStack(page,640);root.RowCount=6;root.RowStyles.Add(new RowStyle(SizeType.Absolute,42));Label intro=NarrowLabel("Macros gerais\r\nEnvia ao cliente anexado, mesmo minimizado.");intro.Font=new Font(Font,FontStyle.Bold);root.Controls.Add(intro,0,0);generalTooltip=new ToolTip();for(int i=0;i<4;i++){TableLayoutPanel g;GroupBox card=NarrowCard("Macro "+(i+1),132,out g);g.RowCount=3;g.RowStyles.Add(new RowStyle(SizeType.Absolute,32));generalEnable[i]=new ClassicToggleButton();generalEnable[i].Text="Start";generalEnable[i].Dock=DockStyle.Fill;generalEnable[i].CheckedChanged+=GeneralToggleChanged;g.Controls.Add(generalEnable[i],0,0);g.SetColumnSpan(generalEnable[i],2);generalKey[i]=new ComboBox();generalKey[i].DropDownStyle=ComboBoxStyle.DropDown;generalKey[i].AutoCompleteMode=AutoCompleteMode.SuggestAppend;generalKey[i].AutoCompleteSource=AutoCompleteSource.ListItems;generalKey[i].MaximumSize=new Size(220,0);AddKeyNames(generalKey[i]);generalKey[i].TextChanged+=GeneralChanged;AddNarrowField(g,1,"Tecla",generalKey[i]);generalInterval[i]=new NumericUpDown();generalInterval[i].Minimum=1;generalInterval[i].Maximum=60000;generalInterval[i].Value=1000;generalInterval[i].Increment=50;generalInterval[i].MaximumSize=new Size(140,0);generalInterval[i].ValueChanged+=GeneralChanged;AddNarrowField(g,2,"Intervalo ms",generalInterval[i]);root.Controls.Add(card,0,i+1);}generalStatus=InfoLabel();generalStatus.Height=38;generalStatus.Text="General: parado";root.Controls.Add(generalStatus,0,5);LoadGeneralUi();}

        static LicenseModule ModuleForPage(int index){
            switch(index){case 0:return LicenseModule.General;case 1:return LicenseModule.Heal;case 2:return LicenseModule.AutoFishing;case 3:return LicenseModule.Trainer;case 4:return LicenseModule.Tools;case 5:return LicenseModule.Hotkeys;default:return LicenseModule.Debug;}
        }
        bool StartsAllowed(LicenseModule module){return editionGate.IsAllowed(module)&&(!automationSupervisor.BlocksNonHealStarts||resumeTransition);}
        bool EditingAllowed(LicenseModule module){return editionGate.IsAllowed(module);}
        bool EditionBlocked(LicenseModule module,Label statusLabel,string prefix){
            string reason;
            if(editionGate.IsAllowed(module,out reason))return false;
            Log(prefix+": "+reason);
            if(statusLabel!=null)statusLabel.Text="Status: "+reason;
            return true;
        }
        void ApplyEditionUi(){
            if(contentPanels==null||navigationButtons==null)return;
            for(int i=0;i<7;i++){
                LicenseModule module=ModuleForPage(i);
                bool premium=EditionGate.ModuleRequiresPremium(module);
                bool allowed=editionGate.IsAllowed(module);
                if(navigationButtons[i]!=null){
                    navigationButtons[i].Blocked=!allowed;
                    string suffix="";
                    if(!allowed){
                        string reason=editionGate.BlockReason(module);
                        suffix=reason==EditionGate.DisabledMessage?" — Desativado":" — Bloqueado na versão gratuita";
                    }
                    navigationButtons[i].AccessibleName=navigationNames[i]+suffix;
                    if(shellTooltip!=null)shellTooltip.SetToolTip(navigationButtons[i],navigationNames[i]+suffix);
                }
            }
            for(int i=0;i<7;i++)if(EditionGate.ModuleRequiresPremium(ModuleForPage(i)))AddEditionNotice(i);
            if(master!=null)master.Enabled=editionGate.IsAllowed(LicenseModule.Heal);
            if(pushLootEnabled!=null)pushLootEnabled.Enabled=editionGate.IsAllowed(LicenseModule.Tools);
            if(eatFoodEnable!=null)eatFoodEnable.Enabled=editionGate.IsAllowed(LicenseModule.Tools);
            if(alarmEnable!=null)alarmEnable.Enabled=editionGate.IsAllowed(LicenseModule.Tools);
            if(moveEnable!=null)moveEnable.Enabled=editionGate.IsAllowed(LicenseModule.Tools);
            if(walkEnable!=null)walkEnable.Enabled=editionGate.IsAllowed(LicenseModule.Tools);
            UpdateLicenseAreaUi();
        }
        void UpdateLicenseAreaUi(){
            if(buyNowButton==null||activateStripButton==null||licenseExpiryLabel==null)return;
            bool keyAuthActive=LicenseConfig.KeyAuthEnabled;
            bool premium=editionGate!=null&&editionGate.IsPremium;
            // KeyAuth desativado (sem venda): some BUY NOW, ATIVAR e expiração —
            // o app abre e usa sem nenhuma faixa de licença.
            if(!keyAuthActive){
                buyNowButton.Visible=false;
                activateStripButton.Visible=false;
                licenseExpiryLabel.Visible=false;
                return;
            }
            // BUY NOW: só para quem não tem Premium ativo.
            buyNowButton.Visible=!premium;
            // ATIVAR (upgrade na conta): sempre visível — o acesso é por conta.
            activateStripButton.Visible=true;
            if(premium){
                licenseExpiryLabel.Visible=true;
                if(licenseProvider!=null&&licenseProvider.Gate.ExpiryUtc.HasValue){
                    licenseExpiryLabel.Text=licenseProvider.Gate.ExpiryUtc.Value.Ticks==LicenseGate.LifetimeExpiryTicks?"Lifetime":"Expira "+licenseProvider.Gate.ExpiryUtc.Value.ToLocalTime().ToString("dd/MM/yyyy");
                }else{
                    licenseExpiryLabel.Text="Premium ativa";
                }
            }else{
                licenseExpiryLabel.Visible=false;
            }
        }
        void AddEditionNotice(int index){
            if(editionNotices==null)editionNotices=new Label[7];
            if(activateButtons==null)activateButtons=new Button[7];
            Panel page=contentPanels[index];
            Label note=editionNotices[index];
            Button activate=activateButtons[index];
            bool disabled=EditionGate.ModuleDisabled(ModuleForPage(index));
            // O botão é adicionado ANTES do aviso para o docking empilhar o aviso
            // no topo e o botão logo abaixo (último adicionado fica na borda).
            // Para módulo desativado globalmente não há botão de conta: entrar na
            // conta não libera o recurso.
            if(activate==null&&page!=null&&!disabled){
                activate=new ClassicButton();
                activate.Text="Entrar / Criar conta";
                activate.Dock=DockStyle.Top;
                activate.Height=28;
                activate.Margin=new Padding(8,2,8,2);
                activate.AccessibleName="Entrar ou criar conta";
                ContextMenu activateMenu=new ContextMenu();
                MenuItem loginItem=new MenuItem("Entrar com e-mail e senha");loginItem.Click+=delegate{OpenAccountLogin();};
                MenuItem createItem=new MenuItem("Criar conta");createItem.Click+=delegate{OpenAccountRegister();};
                activateMenu.MenuItems.Add(loginItem);activateMenu.MenuItems.Add(createItem);
                activate.Click+=delegate{activateMenu.Show(activate,new Point(0,activate.Height));};
                if(shellTooltip!=null)shellTooltip.SetToolTip(activate,"Entrar ou criar conta — o acesso é sempre por login");
                page.Controls.Add(activate);
                activateButtons[index]=activate;
            }
            if(note==null&&page!=null){
                note=new Label();
                note.Dock=DockStyle.Top;
                note.Height=26;
                note.BackColor=Color.FromArgb(84,68,32);
                note.ForeColor=Color.FromArgb(255,221,105);
                note.Font=new Font(Font,FontStyle.Bold);
                note.TextAlign=ContentAlignment.MiddleLeft;
                note.Padding=new Padding(8,0,4,0);
                if(disabled){
                    note.Text=EditionGate.DisabledMessage;
                    if(shellTooltip!=null)shellTooltip.SetToolTip(note,"Este recurso não está mais disponível.");
                }else{
                    note.Text="Bloqueado na versão gratuita — "+EditionGate.BlockMessage;
                    if(shellTooltip!=null)shellTooltip.SetToolTip(note,"Assine a versão Premium para liberar este módulo.");
                }
                note.AccessibleName=note.Text;
                page.Controls.Add(note);
                editionNotices[index]=note;
            }
            bool allowed=editionGate.IsAllowed(ModuleForPage(index));
            if(note!=null)note.Visible=!allowed;
            if(activate!=null)activate.Visible=!allowed;
        }
        void ActivateLicenseFromUi(){
            // Quando um provider fake é injetado (testes), não há gate real; o
            // botão ainda aparece nas páginas bloqueadas, mas a ação é no-op.
            if(licenseProvider==null)return;
            using(ActivationForm form=new ActivationForm(licenseProvider.Gate)){
                DialogResult result=form.ShowDialog(this);
                if(result==DialogResult.OK){
                    licenseProvider.Refresh();
                    ApplyEditionUi();
                    RefreshAutomationStateUi();
                    RefreshUi();
                    LogLicenseStatus();
                    Log("Premium ativado. Módulos bloqueados liberados.");
                }
            }
        }
        // Upgrade do Premium NA CONTA logada (botão ATIVAR da faixa). O fluxo é
        // sempre via conta: criar/entrar (free) e depois upgrade com a chave.
        void UpgradeLicenseFromUi(){
            if(licenseProvider==null)return;
            LicenseGate gate=licenseProvider.Gate;
            if(!gate.HasAccountSession){
                MessageBox.Show("Você precisa estar logado na conta para ativar o Premium.\n\nUse o menu de 3 pontos ou o botão acima para entrar/criar conta primeiro.","Acesso por conta",MessageBoxButtons.OK,MessageBoxIcon.Information);
                return;
            }
            using(UpgradeForm form=new UpgradeForm(gate)){
                DialogResult result=form.ShowDialog(this);
                if(result==DialogResult.OK){
                    licenseProvider.Refresh();
                    ApplyEditionUi();
                    RefreshAutomationStateUi();
                    RefreshUi();
                    LogLicenseStatus();
                    Log("Premium ativado na conta. Módulos bloqueados liberados.");
                }
            }
        }
        void OpenAccountLogin(){
            // Provider fake (testes): no-op para não abrir modal que travaria o smoke.
            if(licenseProvider==null)return;
            using(LoginForm form=new LoginForm(licenseProvider.Gate,false)){
                DialogResult result=form.ShowDialog(this);
                if(result==DialogResult.OK){
                    ApplyAccountSuccessUi("Login realizado. Conta conectada; módulos Premium liberados.");
                }
            }
        }
        void OpenAccountRegister(){
            if(licenseProvider==null)return;
            using(LoginForm form=new LoginForm(licenseProvider.Gate,true)){
                DialogResult result=form.ShowDialog(this);
                if(result==DialogResult.OK){
                    ApplyAccountSuccessUi("Conta criada. Módulos Premium liberados.");
                }
            }
        }
        // Pós-sucesso de conta: mesmo padrão do ActivateLicenseFromUi existente.
        void ApplyAccountSuccessUi(string message){
            if(licenseProvider==null)return;
            licenseProvider.Refresh();
            ApplyEditionUi();
            RefreshAutomationStateUi();
            RefreshUi();
            LogLicenseStatus();
            Log(message);
        }
        void OpenWillbotShop(){
            try{System.Diagnostics.Process.Start("https://www.willbot.shop");}
            catch(Exception ex){Log("Falha ao abrir willbot.shop: "+ex.Message);}
        }
        void OpenAnnouncementFromMenu(){string msg=FetchAnnouncementText();ShowAnnouncement(msg);}
        string FetchAnnouncementText(){
            if(licenseProvider==null||string.IsNullOrEmpty(LicenseConfig.MessageVarId))return "";
            string m=licenseProvider.Gate.FetchAnnouncement();
            return string.IsNullOrWhiteSpace(m)?"":m;
        }
        void ShowAnnouncement(string msg){
            if(string.IsNullOrWhiteSpace(msg)){MessageBox.Show("Sem mensagens no momento.","Mensagens da Willbot");return;}
            // Janela NÃO-modal + TopMost: abre na frente e não trava o app
            // (o usuário continua usando o Willbot enquanto a mensagem está
            // aberta; só uma por vez).
            AnnouncementForm.ShowMessage(this,msg);
        }
        void ShowHelp(){
            MessageBox.Show("Contato (Willbot):\nE-mail: xwclx92@gmail.com\nWhatsApp: 33 99808-2849\n\nEm caso de dúvidas, chaves ou suporte, fale conosco.","Ajuda — Willbot");
        }
        // Login OBRIGATÓRIO na abertura (Opção A). Avaliação puramente local
        // (gate.IsAuthenticated lê o cache, sem rede). Com cache válido (já
        // logado/ativado antes) o programa abre direto. Sem cache válido, o
        // LoginForm é aberto modal; fechar sem autenticar fecha o programa.
        // Nunca roda com provider fake injetado (licenseProvider==null) nem no
        // bypass de smoke (--smoke-ui), mantendo os testes de UI offline.
        void RequireLoginIfNeeded(){
            if(!mandatoryLoginEnabled||licenseProvider==null||finalDisposeStarted)return;
            if(licenseProvider.Gate.IsAuthenticated)return;
            using(LoginForm form=new LoginForm(licenseProvider.Gate,false)){
                DialogResult result=form.ShowDialog(this);
                if(result==DialogResult.OK){
                    ApplyAccountSuccessUi("Login obrigatório realizado. Bem-vindo.");
                }else{
                    // Fechar a janela de login = fechar o programa (não usa nem
                    // o Free sem login).
                    Application.Exit();
                    Close();
                }
            }
        }
        // Sair da conta: derruba Premium como na expiração (STOP nos módulos
        // pagos) e apaga o cache local. Sem conta logada é no-op seguro.
        void LogoutAccountFromUi(){
            if(licenseProvider==null)return;
            LicenseGate gate=licenseProvider.Gate;
            if(!gate.HasAccountSession)return;
            StopPremiumModules("Sair da conta");
            gate.Logout();
            licenseProvider.Refresh();
            ApplyEditionUi();
            RefreshAutomationStateUi();
            RefreshUi();
            LogLicenseStatus();
            Log("Você saiu da conta. Módulos Premium bloqueados.");
        }
        void UpdateAccountMenuState(){
            if(accountMenuLogoutItem==null)return;
            bool hasAccount=licenseProvider!=null&&licenseProvider.Gate.HasAccountSession;
            accountMenuLogoutItem.Enabled=hasAccount;
        }
        void UpdateProfileInfoTooltip(){
            if(profileInfo==null||shellTooltip==null)return;
            string tip=profileActive?"Perfil ativo: "+currentProfile.Name:"Perfil: nenhum (anexe um alvo)";
            if(licenseProvider!=null&&licenseProvider.Gate.HasAccountSession){
                string email=licenseProvider.Gate.AccountEmail;
                if(email.Length>0)tip+=" | Conta: "+email;
            }
            shellTooltip.SetToolTip(profileInfo,tip);
        }
        void LogLicenseStatus(){
            if(licenseProvider==null)return;
            LicenseGate gate=licenseProvider.Gate;
            string when="";
            if(gate.ExpiryUtc.HasValue){
                when=gate.ExpiryUtc.Value.Ticks==LicenseGate.LifetimeExpiryTicks
                    ?" — expiração vitalícia (FREE lifetime)"
                    :" — expira em "+gate.ExpiryUtc.Value.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
            }
            string account=gate.HasAccountSession?" — Conta: "+gate.AccountEmail:"";
            switch(gate.State){
                case LicenseState.Active:
                case LicenseState.OfflineGrace:
                    Log("Licença: "+(gate.CurrentEdition==Edition.Premium?"Premium ativa":"Free ativa (conta logada)")+account+when);break;
                case LicenseState.Expired:Log("Licença: expirada"+account+when);break;
                case LicenseState.NotConfigured:Log("Licença: Free — ativação não configurada");break;
                case LicenseState.NetworkFault:Log("Licença: Free — falha de rede na última verificação");break;
                default:Log("Licença: Free — chave não ativada");break;
            }
        }
        // Timer leve de reavaliação: a cada 1 min lê o cache do disco (sem rede)
        // e, se a Edition mudou, aplica o bloqueio/desbloqueio dos módulos
        // Premium. Com o app aberto, expirar/revogar a assinatura derruba o
        // Premium imediatamente (os workers de Heal/Fishing/Trainer/PushLoot são
        // parados conforme o fluxo de STOP).
        void StartLicenseReevaluationTimer(){
            if(licenseProvider==null||licenseTimer!=null)return;
            licenseTimer=new System.Threading.Timer(LicenseReevaluationTick,null,LicenseReevaluationPeriodMs,LicenseReevaluationPeriodMs);
        }
        void StopLicenseReevaluationTimer(){
            System.Threading.Timer old=licenseTimer;licenseTimer=null;
            if(old!=null){try{old.Dispose();}catch{}}
        }
        void LicenseReevaluationTick(object state){
            if(licenseProvider==null||finalDisposeStarted)return;
            // Timer roda em ThreadPool; marshaling para a UI para tocar controles.
            Ui(delegate{ReevaluateLicense();});
        }
        internal void ReevaluateLicense(){
            if(licenseProvider==null||finalDisposeStarted)return;
            bool wasPremium=licenseProvider.Edition==Edition.Premium;
            licenseProvider.Refresh();
            bool isPremium=licenseProvider.Edition==Edition.Premium;
            if(isPremium==wasPremium)return;
            if(!isPremium){
                StopPremiumModules("Licença expirada");
                ApplyEditionUi();
                RefreshAutomationStateUi();
                Log("Licença expirada — módulos Premium bloqueados");
                LogLicenseStatus();
            }else{
                ApplyEditionUi();
                RefreshAutomationStateUi();
                Log("Licença renovada — módulos Premium liberados");
                LogLicenseStatus();
            }
        }
        // Para os módulos Premium conforme o fluxo de STOP (General permanece
        // livre). Reavaliar a licença nunca deve deixar worker de módulo pago rodando.
        void StopPremiumModules(string why){
            if(activeOverlay!=null&&!activeOverlay.IsDisposed)activeOverlay.Close();
            if(activePointOverlay!=null&&!activePointOverlay.IsDisposed)activePointOverlay.Close();
            SetMaster(false);
            SetFishingEnable(false);
            SetSlimeEnable(false);
            SetMonkEnable(false);
            operationCancelled=true;fishingStopRequested=true;Interlocked.Increment(ref generation);
            StopPushLoot(why);
            StopEatFood(why);
            StopAlarm(why);

            StopSpellsOwned(why);
            StopFishing(true,why);
            StopSlime(why);
            StopMonk(why);
            StopTrainer(why);
        }
        bool GuardHealStartToggle(CheckBox box){
            if(!box.Checked)return true;
            if(editionGate.IsAllowed(LicenseModule.Heal))return true;
            Log("Heal: "+EditionGate.BlockMessage);
            if(healStatus!=null)healStatus.Text="Heal — "+EditionGate.BlockMessage;
            loadingUi=true;try{box.Checked=false;}finally{loadingUi=false;}
            if(box.Text!="Start Heal")box.Text="Start Heal";
            return false;
        }
        void BuildSpellsNarrow(Control page){TableLayoutPanel root=NarrowStack(page,930);root.RowCount=4;TableLayoutPanel masterLine=Grid(1,2);masterLine.Dock=DockStyle.Fill;masterLine.Height=58;master=new CheckBox();master.Text="Ativar Heal";master.Font=new Font(Font,FontStyle.Bold);master.Dock=DockStyle.Fill;master.CheckedChanged+=delegate{masterEnabled=master.Checked;SetRuleControlsEnabled(masterEnabled);Log(masterEnabled?"Cura automática ativada para o perfil ativo.":"Cura automática desativada; regras bloqueadas.");};masterLine.Controls.Add(master,0,0);Label order=NarrowLabel("Status e prioridade fixa: Regra 1 → 2 → 3");masterLine.Controls.Add(order,0,1);root.Controls.Add(masterLine,0,0);ruleGrid=Grid(1,3);ruleGrid.Dock=DockStyle.Top;ruleGrid.AutoSize=true;ruleGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));for(int i=0;i<3;i++){TableLayoutPanel g;GroupBox card=NarrowCard("Regra "+(i+1)+" — prioridade "+(i+1),258,out g);g.RowCount=7;g.RowStyles.Add(new RowStyle(SizeType.Absolute,28));Rule r=currentProfile.Rules[i];active[i]=new CheckBox();active[i].Text="Ativar Regra "+(i+1);active[i].Checked=r.Active;active[i].Dock=DockStyle.Fill;g.Controls.Add(active[i],0,0);g.SetColumnSpan(active[i],2);keys[i]=new TextBox();keys[i].ReadOnly=true;keys[i].Text=KeyText(r);keys[i].Tag=i;keys[i].KeyDown+=HotkeyDown;AddNarrowField(g,1,"Hotkey",keys[i]);threshold[i]=new NumericUpDown();threshold[i].Minimum=0;threshold[i].Maximum=100;threshold[i].Value=r.HpThresholdPercent;AddNarrowField(g,2,"Vida ≤ %",threshold[i]);manaMode[i]=new ComboBox();manaMode[i].DropDownStyle=ComboBoxStyle.DropDownList;manaMode[i].Items.AddRange(new object[]{"Sem limite","%","Pontos"});manaMode[i].SelectedIndex=(int)r.ManaMode;AddNarrowField(g,3,"Mana modo",manaMode[i]);minimumMana[i]=new NumericUpDown();minimumMana[i].Minimum=0;minimumMana[i].Maximum=r.ManaMode==ManaMode.Absolute?100000:100;minimumMana[i].Value=r.MinimumMana;minimumMana[i].Enabled=r.ManaMode!=ManaMode.None;AddNarrowField(g,4,"Mana valor",minimumMana[i]);cooldown[i]=new NumericUpDown();cooldown[i].Minimum=100;cooldown[i].Maximum=60000;cooldown[i].Value=r.Cooldown;AddNarrowField(g,5,"Cooldown ms",cooldown[i]);last[i]=NarrowLabel("aguardando");AddNarrowField(g,6,"Estado",last[i]);active[i].CheckedChanged+=RuleChanged;manaMode[i].SelectedIndexChanged+=RuleChanged;minimumMana[i].ValueChanged+=RuleChanged;threshold[i].ValueChanged+=RuleChanged;cooldown[i].ValueChanged+=RuleChanged;ruleGrid.Controls.Add(card,0,i);}root.Controls.Add(ruleGrid,0,1);healStatus=InfoLabel();healStatus.Height=42;healStatus.Text="Heal: desativado";root.Controls.Add(healStatus,0,2);}

        void BuildToolsNarrow(Control page){
            // Aba Tools em sub-abas (padrão do Trainer): Push Loot, Eat Food,
            // Trava Mira e Alarme. Cada card/controles vive na sua TabPage.
            TableLayoutPanel root=Grid(1,1);root.Dock=DockStyle.Fill;root.Padding=new Padding(7);root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));page.Controls.Add(root);
            TabControl tabs=new TabControl();tabs.Name="toolsTabs";tabs.Dock=DockStyle.Fill;tabs.ItemSize=new Size(105,24);tabs.SizeMode=TabSizeMode.Fixed;tabs.Multiline=true;
            TabPage push=new TabPage("Push Loot"),eat=new TabPage("Eat Food"),alarm=new TabPage("Alarme"),logout=new TabPage("Deslogar"),move=new TabPage("Move"),move2=new TabPage("Move 2"),walk=new TabPage("Walk");
            tabs.TabPages.Add(push);tabs.TabPages.Add(eat);tabs.TabPages.Add(alarm);tabs.TabPages.Add(logout);tabs.TabPages.Add(move);tabs.TabPages.Add(move2);tabs.TabPages.Add(walk);
            root.Controls.Add(tabs,0,0);
            TableLayoutPanel pr=NarrowStack(push,300);pr.RowCount=9;
            Label title=NarrowLabel("Push Loot");title.Font=new Font(Font,FontStyle.Bold);title.Height=28;pr.Controls.Add(title,0,0);
            pushLootEnabled=new CheckBox();pushLootEnabled.Text="Ativar Push Loot";pushLootEnabled.Height=30;pushLootEnabled.Dock=DockStyle.Fill;pushLootEnabled.Padding=new Padding(4,0,0,0);pushLootEnabled.CheckedChanged+=PushLootEnabledChanged;pr.Controls.Add(pushLootEnabled,0,1);
            TableLayoutPanel hotkeyLine=Grid(2,1);hotkeyLine.Dock=DockStyle.Fill;hotkeyLine.Height=32;hotkeyLine.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,110));hotkeyLine.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));hotkeyLine.Controls.Add(NarrowLabel("Hotkey"),0,0);toolsHotkeyCapture=new TextBox();toolsHotkeyCapture.ReadOnly=true;toolsHotkeyCapture.Dock=DockStyle.Fill;toolsHotkeyCapture.Margin=new Padding(2,3,2,3);toolsHotkeyCapture.AccessibleName="Hotkey Push Loot";toolsHotkeyCapture.Cursor=Cursors.Hand;toolsHotkeyCapture.Tag=2;toolsHotkeyCapture.KeyDown+=LocalCaptureKeyDown;toolsHotkeyCapture.KeyUp+=LocalCaptureKeyUp;toolsHotkeyCapture.Click+=HotkeyCaptureClick;hotkeyLine.Controls.Add(toolsHotkeyCapture,1,0);pr.Controls.Add(hotkeyLine,0,2);
            toolsHotkeyState=NarrowLabel("");toolsHotkeyState.Height=20;toolsHotkeyState.ForeColor=Color.FromArgb(224,168,57);pr.Controls.Add(toolsHotkeyState,0,3);
            TableLayoutPanel hold=Grid(2,1);hold.Dock=DockStyle.Fill;hold.Height=34;hold.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,110));hold.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));hold.Controls.Add(NarrowLabel("Hold do mouse (ms)"),0,0);pushLootHold=new NumericUpDown();pushLootHold.Minimum=1;pushLootHold.Maximum=2000;pushLootHold.Value=250;pushLootHold.ValueChanged+=PushLootHoldChanged;pushLootHold.Dock=DockStyle.Fill;pushLootHold.MaximumSize=new Size(150,0);hold.Controls.Add(pushLootHold,1,0);pr.Controls.Add(hold,0,4);
            Label note=NarrowLabel("Origem: cursor atual; retorna à origem. Acione pela hotkey.");note.Height=24;pr.Controls.Add(note,0,5);
            TableLayoutPanel dest=Grid(2,1);dest.Dock=DockStyle.Fill;dest.Height=36;dest.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));dest.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));Button select=TrainerButton("Selecionar destino");select.Click+=delegate{SelectPushLootDestination();};dest.Controls.Add(select,0,0);pushLootDestinationState=InfoLabel();pushLootDestinationState.Dock=DockStyle.Fill;dest.Controls.Add(pushLootDestinationState,1,0);pr.Controls.Add(dest,0,6);
            pushLootStop=new ClassicButton();pushLootStop.Text="Parar";pushLootStop.Dock=DockStyle.Fill;pushLootStop.Height=30;pushLootStop.Margin=new Padding(2,3,2,3);pushLootStop.Click+=delegate{StopPushLoot("parado pelo usuario");};pr.Controls.Add(pushLootStop,0,7);
            pushLootStatus=InfoLabel();pushLootStatus.Height=42;pushLootStatus.Text="Status: parado";pushLootStatus.TextAlign=ContentAlignment.TopLeft;pushLootStatus.Padding=new Padding(8);pr.Controls.Add(pushLootStatus,0,8);
            TableLayoutPanel er=NarrowStack(eat,230);er.RowCount=1;BuildEatFoodToolsCard(er,0);
            TableLayoutPanel ar=NarrowStack(alarm,270);ar.RowCount=1;BuildAlarmToolsCard(ar,0);
            TableLayoutPanel lr=NarrowStack(logout,270);lr.RowCount=1;BuildLogoutToolsCard(lr,0);
            TableLayoutPanel mr=NarrowStack(move,320);mr.RowCount=1;BuildMoveToolsCard(mr,0);
            TableLayoutPanel m2r=NarrowStack(move2,340);m2r.RowCount=1;BuildMove2ToolsCard(m2r,0);
            TableLayoutPanel wr=NarrowStack(walk,430);wr.RowCount=1;BuildWalkToolsCard(wr,0);
        }
        // ---- Eat Food (aba Tools) ----
        void BuildEatFoodToolsCard(TableLayoutPanel root,int row){
            TableLayoutPanel g;GroupBox card=NarrowCard("Eat Food",188,out g);
            g.RowCount=6;g.RowStyles.Add(new RowStyle(SizeType.Absolute,28));
            eatFoodEnable=new CheckBox();eatFoodEnable.Text="Eat Food";eatFoodEnable.Dock=DockStyle.Fill;eatFoodEnable.Padding=new Padding(4,0,0,0);eatFoodEnable.CheckedChanged+=EatFoodEnableChanged;g.Controls.Add(eatFoodEnable,0,0);g.SetColumnSpan(eatFoodEnable,2);
            TableLayoutPanel foodRow=Grid(2,1);foodRow.Dock=DockStyle.Fill;foodRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));foodRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));Button foodSelect=TrainerButton("Selecionar pixel");foodSelect.Click+=delegate{SelectEatFoodPoint();};foodRow.Controls.Add(foodSelect,0,0);eatFoodPointState=InfoLabel();eatFoodPointState.Dock=DockStyle.Fill;foodRow.Controls.Add(eatFoodPointState,1,0);AddNarrowField(g,1,"Food",foodRow);
            eatFoodInterval=new NumericUpDown();eatFoodInterval.Minimum=1;eatFoodInterval.Maximum=30000;eatFoodInterval.Value=1000;eatFoodInterval.Increment=100;eatFoodInterval.MaximumSize=new Size(150,0);eatFoodInterval.ValueChanged+=EatFoodIntervalChanged;AddNarrowField(g,2,"Intervalo ms",eatFoodInterval);
            g.RowStyles.Add(new RowStyle(SizeType.Absolute,30));eatFoodStart=new ClassicButton();eatFoodStart.Text="Iniciar";eatFoodStart.Dock=DockStyle.Fill;eatFoodStart.Margin=new Padding(2,3,2,3);eatFoodStart.Click+=delegate{if(eatFoodController.IsRunning)StopEatFood("parado pelo usuario");else if(!eatFoodEnable.Checked)eatFoodEnable.Checked=true;else StartEatFood();};g.Controls.Add(eatFoodStart,0,3);g.SetColumnSpan(eatFoodStart,2);
            g.RowStyles.Add(new RowStyle(SizeType.Absolute,42));eatFoodStatus=InfoLabel();eatFoodStatus.Height=42;eatFoodStatus.Text="Status: parado";eatFoodStatus.TextAlign=ContentAlignment.TopLeft;eatFoodStatus.Padding=new Padding(8);g.Controls.Add(eatFoodStatus,0,4);g.SetColumnSpan(eatFoodStatus,2);
            g.RowStyles.Add(new RowStyle(SizeType.Absolute,28));Label hint=NarrowLabel("Clique direito no pixel da food a cada intervalo");hint.ForeColor=Color.FromArgb(158,151,135);g.Controls.Add(hint,0,5);g.SetColumnSpan(hint,2);
            root.Controls.Add(card,0,row);
        }
        // ---- Alarme de aparição (aba Tools) ----
        void BuildAlarmToolsCard(TableLayoutPanel root,int row){
            TableLayoutPanel g;GroupBox card=NarrowCard("Alarme de aparição (battle)",251,out g);
            g.RowCount=5;g.RowStyles.Add(new RowStyle(SizeType.Absolute,28));
            alarmEnable=new CheckBox();alarmEnable.Text="Alarme (battle)";alarmEnable.Dock=DockStyle.Fill;alarmEnable.Padding=new Padding(4,0,0,0);alarmEnable.CheckedChanged+=AlarmEnableChanged;g.Controls.Add(alarmEnable,0,0);g.SetColumnSpan(alarmEnable,2);
            TableLayoutPanel regionRow=Grid(2,1);regionRow.Dock=DockStyle.Fill;regionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));regionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));alarmSelectRegion=TrainerButton("Selecionar região (battle)");alarmSelectRegion.Click+=delegate{SelectAlarmRegion();};regionRow.Controls.Add(alarmSelectRegion,0,0);alarmRegionState=InfoLabel();alarmRegionState.Dock=DockStyle.Fill;regionRow.Controls.Add(alarmRegionState,1,0);AddNarrowField(g,1,"Região",regionRow);
            alarmSensitivity=new NumericUpDown();alarmSensitivity.Minimum=1;alarmSensitivity.Maximum=10;alarmSensitivity.Value=2;alarmSensitivity.MaximumSize=new Size(150,0);alarmSensitivity.ValueChanged+=AlarmSensitivityChanged;AddNarrowField(g,2,"Sensibilidade",alarmSensitivity);
            alarmCooldown=new NumericUpDown();alarmCooldown.Minimum=200;alarmCooldown.Maximum=60000;alarmCooldown.Value=2000;alarmCooldown.Increment=200;alarmCooldown.MaximumSize=new Size(150,0);alarmCooldown.ValueChanged+=AlarmCooldownChanged;AddNarrowField(g,3,"Cooldown ms",alarmCooldown);
            g.RowStyles.Add(new RowStyle(SizeType.Absolute,42));alarmStatus=InfoLabel();alarmStatus.Height=42;alarmStatus.Text="Status: parado — selecione a box do battle";alarmStatus.TextAlign=ContentAlignment.TopLeft;alarmStatus.Padding=new Padding(8);g.Controls.Add(alarmStatus,0,4);g.SetColumnSpan(alarmStatus,2);
            root.Controls.Add(card,0,row);
        }
        // ---- Deslogar Char (aba Tools): vigia a regiao (como o Alarme) e, a
        // cada mudanca (edge-trigger via re-arm do baseline), dispara em
        // background a sequencia Ctrl+L 6x + F11 + Ctrl+F11 e, opcionalmente,
        // reloga com Enter apos o intervalo. O observador permanece ativo e a
        // checkbox permanece marcada.
        void BuildLogoutToolsCard(TableLayoutPanel root,int row){
            TableLayoutPanel g;GroupBox card=NarrowCard("Deslogar Char (Ctrl+L)",284,out g);
            g.RowCount=6;g.RowStyles.Add(new RowStyle(SizeType.Absolute,28));
            logoutEnable=new CheckBox();logoutEnable.Text="Deslogar Char (Ctrl+L)";logoutEnable.Dock=DockStyle.Fill;logoutEnable.Padding=new Padding(4,0,0,0);logoutEnable.CheckedChanged+=LogoutEnableChanged;g.Controls.Add(logoutEnable,0,0);g.SetColumnSpan(logoutEnable,2);
            TableLayoutPanel regionRow=Grid(2,1);regionRow.Dock=DockStyle.Fill;regionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));regionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));logoutSelectRegion=TrainerButton("Selecionar região");logoutSelectRegion.Click+=delegate{SelectLogoutRegion();};regionRow.Controls.Add(logoutSelectRegion,0,0);logoutRegionState=InfoLabel();logoutRegionState.Dock=DockStyle.Fill;regionRow.Controls.Add(logoutRegionState,1,0);AddNarrowField(g,1,"Região",regionRow);
            logoutSensitivity=new NumericUpDown();logoutSensitivity.Minimum=1;logoutSensitivity.Maximum=10;logoutSensitivity.Value=2;logoutSensitivity.MaximumSize=new Size(150,0);logoutSensitivity.ValueChanged+=LogoutSensitivityChanged;AddNarrowField(g,2,"Sensibilidade",logoutSensitivity);
            logoutCooldown=new NumericUpDown();logoutCooldown.Minimum=200;logoutCooldown.Maximum=60000;logoutCooldown.Value=2000;logoutCooldown.Increment=200;logoutCooldown.MaximumSize=new Size(150,0);logoutCooldown.ValueChanged+=LogoutCooldownChanged;AddNarrowField(g,3,"Cooldown ms",logoutCooldown);
            g.RowStyles.Add(new RowStyle(SizeType.Absolute,33));TableLayoutPanel relogarRow=Grid(3,1);relogarRow.Dock=DockStyle.Fill;relogarRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));relogarRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,96));relogarRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,130));logoutRelogarEnable=new CheckBox();logoutRelogarEnable.Text="Relogar (Enter)";logoutRelogarEnable.Dock=DockStyle.Fill;logoutRelogarEnable.Padding=new Padding(4,0,0,0);logoutRelogarEnable.CheckedChanged+=LogoutRelogarChanged;relogarRow.Controls.Add(logoutRelogarEnable,0,0);Label relogarIntervalLabel=NarrowLabel("Intervalo (ms)");relogarRow.Controls.Add(relogarIntervalLabel,1,0);logoutRelogarInterval=new NumericUpDown();logoutRelogarInterval.Minimum=1;logoutRelogarInterval.Maximum=60000;logoutRelogarInterval.Value=3000;logoutRelogarInterval.Increment=100;logoutRelogarInterval.MaximumSize=new Size(130,0);logoutRelogarInterval.Dock=DockStyle.Fill;logoutRelogarInterval.ValueChanged+=LogoutRelogarChanged;relogarRow.Controls.Add(logoutRelogarInterval,2,0);g.Controls.Add(relogarRow,0,4);g.SetColumnSpan(relogarRow,2);
            g.RowStyles.Add(new RowStyle(SizeType.Absolute,42));logoutStatus=InfoLabel();logoutStatus.Height=42;logoutStatus.Text="Status: parado — vigia a região e envia Ctrl+L 6x + F11 + Ctrl+F11 e reloga";logoutStatus.TextAlign=ContentAlignment.TopLeft;logoutStatus.Padding=new Padding(8);g.Controls.Add(logoutStatus,0,5);g.SetColumnSpan(logoutStatus,2);
            root.Controls.Add(card,0,row);
        }
        // ---- Move (aba Tools): vigia a região do battle (como o Alarme) e, a
        // cada mudança, envia DOIS macros de tecla única em sequência:
        // tecla1 → intervalo1 → tecla2 → intervalo2. Continua vigiando e
        // re-dispara a cada mudança (decisão do usuário 1-a).
        void BuildMoveToolsCard(TableLayoutPanel root,int row){
            TableLayoutPanel g;GroupBox card=NarrowCard("Move (2 macros em sequência)",320,out g);
            g.RowCount=8;g.RowStyles.Add(new RowStyle(SizeType.Absolute,28));
            moveEnable=new CheckBox();moveEnable.Text="Move";moveEnable.Dock=DockStyle.Fill;moveEnable.Padding=new Padding(4,0,0,0);moveEnable.CheckedChanged+=MoveEnableChanged;g.Controls.Add(moveEnable,0,0);g.SetColumnSpan(moveEnable,2);
            TableLayoutPanel regionRow=Grid(2,1);regionRow.Dock=DockStyle.Fill;regionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));regionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));moveSelectRegion=TrainerButton("Selecionar região");moveSelectRegion.Click+=delegate{SelectMoveRegion();};regionRow.Controls.Add(moveSelectRegion,0,0);moveRegionState=InfoLabel();moveRegionState.Dock=DockStyle.Fill;regionRow.Controls.Add(moveRegionState,1,0);AddNarrowField(g,1,"Região",regionRow);
            moveSensitivity=new NumericUpDown();moveSensitivity.Minimum=1;moveSensitivity.Maximum=10;moveSensitivity.Value=2;moveSensitivity.MaximumSize=new Size(150,0);moveSensitivity.ValueChanged+=MoveSensitivityChanged;AddNarrowField(g,2,"Sensibilidade",moveSensitivity);
            moveCooldown=new NumericUpDown();moveCooldown.Minimum=200;moveCooldown.Maximum=60000;moveCooldown.Value=2000;moveCooldown.Increment=200;moveCooldown.MaximumSize=new Size(150,0);moveCooldown.ValueChanged+=MoveCooldownChanged;AddNarrowField(g,3,"Cooldown ms",moveCooldown);
            TableLayoutPanel keyRow1=Grid(2,1);keyRow1.Dock=DockStyle.Fill;keyRow1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));keyRow1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));moveKey1=new ComboBox();moveKey1.DropDownStyle=ComboBoxStyle.DropDown;moveKey1.AutoCompleteMode=AutoCompleteMode.SuggestAppend;moveKey1.AutoCompleteSource=AutoCompleteSource.ListItems;moveKey1.MaximumSize=new Size(120,0);AddKeyNames(moveKey1);moveKey1.TextChanged+=MoveChanged;keyRow1.Controls.Add(moveKey1,0,0);moveInterval1=new NumericUpDown();moveInterval1.Minimum=1;moveInterval1.Maximum=60000;moveInterval1.Value=1000;moveInterval1.Increment=50;moveInterval1.MaximumSize=new Size(120,0);moveInterval1.ValueChanged+=MoveChanged;keyRow1.Controls.Add(moveInterval1,1,0);AddNarrowField(g,4,"Tecla 1 + Intervalo 1 ms",keyRow1);
            TableLayoutPanel keyRow2=Grid(2,1);keyRow2.Dock=DockStyle.Fill;keyRow2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));keyRow2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));moveKey2=new ComboBox();moveKey2.DropDownStyle=ComboBoxStyle.DropDown;moveKey2.AutoCompleteMode=AutoCompleteMode.SuggestAppend;moveKey2.AutoCompleteSource=AutoCompleteSource.ListItems;moveKey2.MaximumSize=new Size(120,0);AddKeyNames(moveKey2);moveKey2.TextChanged+=MoveChanged;keyRow2.Controls.Add(moveKey2,0,0);moveInterval2=new NumericUpDown();moveInterval2.Minimum=1;moveInterval2.Maximum=60000;moveInterval2.Value=1000;moveInterval2.Increment=50;moveInterval2.MaximumSize=new Size(120,0);moveInterval2.ValueChanged+=MoveChanged;keyRow2.Controls.Add(moveInterval2,1,0);AddNarrowField(g,5,"Tecla 2 + Intervalo 2 ms",keyRow2);
            g.RowStyles.Add(new RowStyle(SizeType.Absolute,42));moveStatus=InfoLabel();moveStatus.Height=42;moveStatus.Text="Status: parado — selecione a região a vigiar";moveStatus.TextAlign=ContentAlignment.TopLeft;moveStatus.Padding=new Padding(8);g.Controls.Add(moveStatus,0,6);g.SetColumnSpan(moveStatus,2);
            g.RowStyles.Add(new RowStyle(SizeType.Absolute,28));Label hint=NarrowLabel("A cada mudança no battle: tecla1 → intervalo1 → tecla2 → intervalo2");hint.ForeColor=Color.FromArgb(158,151,135);g.Controls.Add(hint,0,7);g.SetColumnSpan(hint,2);
            root.Controls.Add(card,0,row);
        }
        // ---- Move 2 (Targeting): sub-aba própria. Vigia uma região de BATTLE;
        // quando muda (monstro) aperta a tecla de ataque repetidamente; quando
        // volta ao original, executa a sequência de move (tecla1 → tecla2).
        void BuildMove2ToolsCard(TableLayoutPanel root,int row){
            TableLayoutPanel g;GroupBox card=NarrowCard("Move 2 (Targeting)",330,out g);
            g.RowCount=6;g.RowStyles.Add(new RowStyle(SizeType.Absolute,28));
            move2Enable=new CheckBox();move2Enable.Text="Move 2 (Targeting)";move2Enable.Dock=DockStyle.Fill;move2Enable.Padding=new Padding(4,0,0,0);move2Enable.CheckedChanged+=Move2EnableChanged;g.Controls.Add(move2Enable,0,0);g.SetColumnSpan(move2Enable,2);
            TableLayoutPanel tRegionRow=Grid(2,1);tRegionRow.Dock=DockStyle.Fill;tRegionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));tRegionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));move2SelectRegion=TrainerButton("Selecionar região do battle");move2SelectRegion.Click+=delegate{SelectMove2Region();};tRegionRow.Controls.Add(move2SelectRegion,0,0);move2RegionState=InfoLabel();move2RegionState.Dock=DockStyle.Fill;tRegionRow.Controls.Add(move2RegionState,1,0);AddNarrowField(g,1,"Região do battle",tRegionRow);
            TableLayoutPanel attackRow=Grid(2,1);attackRow.Dock=DockStyle.Fill;attackRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));attackRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));move2AttackKey=new ComboBox();move2AttackKey.DropDownStyle=ComboBoxStyle.DropDown;move2AttackKey.AutoCompleteMode=AutoCompleteMode.SuggestAppend;move2AttackKey.AutoCompleteSource=AutoCompleteSource.ListItems;move2AttackKey.MaximumSize=new Size(120,0);AddKeyNames(move2AttackKey);move2AttackKey.Text="Space";move2AttackKey.TextChanged+=Move2Changed;attackRow.Controls.Add(move2AttackKey,0,0);move2AttackInterval=new NumericUpDown();move2AttackInterval.Minimum=50;move2AttackInterval.Maximum=60000;move2AttackInterval.Value=400;move2AttackInterval.Increment=50;move2AttackInterval.MaximumSize=new Size(120,0);move2AttackInterval.ValueChanged+=Move2Changed;attackRow.Controls.Add(move2AttackInterval,1,0);AddNarrowField(g,2,"Ataque + intervalo (ms)",attackRow);
            move2MoveInterval=new NumericUpDown();move2MoveInterval.Minimum=100;move2MoveInterval.Maximum=60000;move2MoveInterval.Value=2000;move2MoveInterval.Increment=100;move2MoveInterval.MaximumSize=new Size(150,0);move2MoveInterval.ValueChanged+=Move2Changed;AddNarrowField(g,3,"Intervalo do move (ms)",move2MoveInterval);
            g.RowStyles.Add(new RowStyle(SizeType.Absolute,42));move2Status=InfoLabel();move2Status.Height=42;move2Status.Text="Status: parado — selecione a região do battle para atacar com espaço";move2Status.TextAlign=ContentAlignment.TopLeft;move2Status.Padding=new Padding(8);g.Controls.Add(move2Status,0,4);g.SetColumnSpan(move2Status,2);
            g.RowStyles.Add(new RowStyle(SizeType.Absolute,46));Label hint=NarrowLabel("Mudou? ataca (espaço). Voltou ao original? move (tecla1 → tecla2).");hint.ForeColor=Color.FromArgb(158,151,135);g.Controls.Add(hint,0,5);g.SetColumnSpan(hint,2);
            root.Controls.Add(card,0,row);
        }
        // ---- Walk (aba Tools): loop infinito de setas (etapas 1..6, na ordem,
        // pulando etapas desativadas). Segura a seta por X segundos, solta,
        // espera StepIntervalMs e passa à próxima; depois da etapa 6 volta à 1.
        void BuildWalkToolsCard(TableLayoutPanel root,int row){
            TableLayoutPanel g;GroupBox card=NarrowCard("Walk - loop de setas (1->6)",410,out g);
            g.RowCount=4;g.RowStyles.Add(new RowStyle(SizeType.Absolute,28));
            walkEnable=new CheckBox();walkEnable.Text="Walk";walkEnable.Dock=DockStyle.Fill;walkEnable.Padding=new Padding(4,0,0,0);walkEnable.CheckedChanged+=WalkEnableChanged;g.Controls.Add(walkEnable,0,0);g.SetColumnSpan(walkEnable,2);
            walkStepInterval=new NumericUpDown();walkStepInterval.Minimum=1;walkStepInterval.Maximum=60000;walkStepInterval.Value=1000;walkStepInterval.Increment=100;walkStepInterval.MaximumSize=new Size(150,0);walkStepInterval.ValueChanged+=WalkIntervalChanged;AddNarrowField(g,1,"Intervalo entre etapas (ms)",walkStepInterval);
            TableLayoutPanel steps=Grid(3,7);steps.Dock=DockStyle.Fill;steps.Margin=new Padding(0,4,0,0);
            steps.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,56));steps.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));steps.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,74));
            steps.RowStyles.Add(new RowStyle(SizeType.Absolute,22));for(int i=0;i<6;i++)steps.RowStyles.Add(new RowStyle(SizeType.Absolute,30));
            Label wha=NarrowLabel("Ativo");Label whk=NarrowLabel("Tecla");Label wht=NarrowLabel("Tempo (s)");steps.Controls.Add(wha,0,0);steps.Controls.Add(whk,1,0);steps.Controls.Add(wht,2,0);
            for(int i=0;i<6;i++)BuildWalkRow(steps,i,i+1);
            g.RowStyles.Add(new RowStyle(SizeType.Absolute,210));g.Controls.Add(steps,0,2);g.SetColumnSpan(steps,2);
            g.RowStyles.Add(new RowStyle(SizeType.Absolute,42));walkStatus=InfoLabel();walkStatus.Height=42;walkStatus.Text="Status: parado";walkStatus.TextAlign=ContentAlignment.TopLeft;walkStatus.Padding=new Padding(8);g.Controls.Add(walkStatus,0,3);g.SetColumnSpan(walkStatus,2);
            root.Controls.Add(card,0,row);
        }
        void BuildWalkRow(TableLayoutPanel steps,int i,int row){
            walkStepEnable[i]=new CheckBox();walkStepEnable[i].Text="Ativo";walkStepEnable[i].Dock=DockStyle.Fill;walkStepEnable[i].CheckedChanged+=WalkStepChanged;steps.Controls.Add(walkStepEnable[i],0,row);
            walkKey[i]=new ComboBox();walkKey[i].DropDownStyle=ComboBoxStyle.DropDownList;walkKey[i].Dock=DockStyle.Fill;walkKey[i].Items.AddRange(new object[]{GeneralController.KeyNameFor(0x26),GeneralController.KeyNameFor(0x28),GeneralController.KeyNameFor(0x25),GeneralController.KeyNameFor(0x27)});walkKey[i].SelectedIndex=0;walkKey[i].SelectedIndexChanged+=WalkStepChanged;steps.Controls.Add(walkKey[i],1,row);
            walkHoldSeconds[i]=new NumericUpDown();walkHoldSeconds[i].Minimum=1;walkHoldSeconds[i].Maximum=600;walkHoldSeconds[i].Value=1;walkHoldSeconds[i].Dock=DockStyle.Fill;walkHoldSeconds[i].ValueChanged+=WalkStepChanged;steps.Controls.Add(walkHoldSeconds[i],2,row);
        }

        void BuildHotkeysNarrow(Control page){TableLayoutPanel root=NarrowStack(page,430);root.RowCount=3;Label help=NarrowLabel("STOP ALL é fixo em F12. Só esta hotkey é editável:");help.Height=36;root.Controls.Add(help,0,0);TableLayoutPanel stopG;GroupBox stopCard=NarrowCard("Stop All — fixo",96,out stopG);stopG.RowCount=2;stopG.RowStyles.Add(new RowStyle(SizeType.Absolute,32));Label fixedText=NarrowLabel("F12 — parada de emergência (não pode mudar)");fixedText.Font=new Font(Font,FontStyle.Bold);fixedText.ForeColor=Color.FromArgb(255,138,132);stopG.Controls.Add(fixedText,0,0);stopG.SetColumnSpan(fixedText,2);Label fixedState=NarrowLabel("Registrado automaticamente; prioridade máxima");fixedState.ForeColor=Color.FromArgb(224,168,57);stopG.Controls.Add(fixedState,0,1);stopG.SetColumnSpan(fixedState,2);root.Controls.Add(stopCard,0,1);TableLayoutPanel g;GroupBox card=NarrowCard("Pause/Retomar exceto Heal",112,out g);g.RowCount=3;hotkeyEnabled[1]=new CheckBox();hotkeyEnabled[1].Text="Ativa — Pause/Retomar exceto Heal";hotkeyEnabled[1].Tag=1;hotkeyEnabled[1].Dock=DockStyle.Fill;hotkeyEnabled[1].CheckedChanged+=delegate(object sender,EventArgs e){if(loadingUi)return;CheckBox box=(CheckBox)sender;if(!box.Checked)DisableHotkey((int)box.Tag,false);};g.Controls.Add(hotkeyEnabled[1],0,0);g.SetColumnSpan(hotkeyEnabled[1],2);hotkeyCapture[1]=new TextBox();hotkeyCapture[1].ReadOnly=true;hotkeyCapture[1].Tag=1;hotkeyCapture[1].Cursor=Cursors.Hand;hotkeyCapture[1].KeyDown+=HotkeyCaptureKeyDown;AddNarrowField(g,1,"Atalho",hotkeyCapture[1]);hotkeyState[1]=NarrowLabel("");hotkeyState[1].ForeColor=Color.FromArgb(224,168,57);g.Controls.Add(hotkeyState[1],0,2);g.SetColumnSpan(hotkeyState[1],2);root.Controls.Add(card,0,2);}

        void BuildSpells(Control page){TableLayoutPanel spellRoot=Grid(1,2);spellRoot.Dock=DockStyle.Fill;spellRoot.Padding=new Padding(8,6,8,8);spellRoot.RowStyles.Add(new RowStyle(SizeType.Absolute,194));spellRoot.RowStyles.Add(new RowStyle(SizeType.Percent,100));page.Controls.Add(spellRoot);GroupBox ruleBox=new GroupBox();ruleBox.Text="Heal — prioridade 1 → 2 → 3";ruleBox.Dock=DockStyle.Fill;TableLayoutPanel ruleRoot=Grid(1,2);ruleRoot.Dock=DockStyle.Fill;ruleRoot.Padding=new Padding(4,4,4,3);ruleRoot.RowStyles.Add(new RowStyle(SizeType.Absolute,28));ruleRoot.RowStyles.Add(new RowStyle(SizeType.Percent,100));TableLayoutPanel masterLine=Grid(2,1);masterLine.Dock=DockStyle.Fill;masterLine.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,90));masterLine.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));master=new CheckBox();master.Text="Ativar";master.Font=new Font(Font,FontStyle.Bold);master.Dock=DockStyle.Fill;master.CheckedChanged+=delegate{masterEnabled=master.Checked;SetRuleControlsEnabled(masterEnabled);Log(masterEnabled?"Cura automática ativada para o perfil ativo.":"Cura automática desativada; regras bloqueadas.");};masterLine.Controls.Add(master,0,0);Label order=new Label();order.Text="Uma cura por ciclo; prioridade fixa 1 → 2 → 3";order.Dock=DockStyle.Fill;order.TextAlign=ContentAlignment.MiddleLeft;masterLine.Controls.Add(order,1,0);ruleRoot.Controls.Add(masterLine,0,0);ruleGrid=Grid(8,4);ruleGrid.Dock=DockStyle.Fill;int[] widths={34,38,68,58,76,52,76};for(int i=0;i<widths.Length;i++)ruleGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,widths[i]));ruleGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));ruleGrid.RowStyles.Add(new RowStyle(SizeType.Absolute,22));for(int i=0;i<3;i++)ruleGrid.RowStyles.Add(new RowStyle(SizeType.Percent,33.33f));string[] heads={"Prior.","Ativo","Hotkey","Vida ≤ %","Mana","Valor","Cooldown ms","Estado"};for(int i=0;i<heads.Length;i++){Label h=new Label();h.Text=heads[i];h.Dock=DockStyle.Fill;h.TextAlign=ContentAlignment.MiddleLeft;ruleGrid.Controls.Add(h,i,0);}for(int i=0;i<3;i++)AddRule(ruleGrid,i,i+1);SetRuleControlsEnabled(false);ruleRoot.Controls.Add(ruleGrid,0,1);ruleBox.Controls.Add(ruleRoot);spellRoot.Controls.Add(ruleBox,0,0);Label note=new Label();note.Text="As regras usam as leituras automáticas de Vida e Mana. Anexe o cliente pela faixa superior.";note.Dock=DockStyle.Fill;note.TextAlign=ContentAlignment.TopLeft;note.Padding=new Padding(8);spellRoot.Controls.Add(note,0,1);}
        void BuildDebug(Control page){debug=new TextBox();debug.Multiline=true;debug.ReadOnly=true;debug.WordWrap=true;debug.ScrollBars=ScrollBars.Vertical;debug.Dock=DockStyle.Fill;Button clear=new ClassicButton();clear.Text="Limpar";clear.Dock=DockStyle.Bottom;clear.Height=30;clear.Click+=delegate{debug.Clear();};hpInfo=new Label();mpInfo=new Label();hpInfo.Dock=DockStyle.Top;mpInfo.Dock=DockStyle.Top;hpInfo.Height=38;mpInfo.Height=38;page.Controls.Add(debug);page.Controls.Add(clear);page.Controls.Add(mpInfo);page.Controls.Add(hpInfo);}
        void NavigationClick(object sender,EventArgs e){Button button=sender as Button;if(button==null||!(button.Tag is int))return;SelectContent((int)button.Tag);}
        void SelectContent(int index){if(index<0||index>=contentPanels.Length)return;for(int i=0;i<contentPanels.Length;i++){bool chosen=i==index;contentPanels[i].Visible=chosen;contentPanels[i].TabStop=chosen;if(navigationButtons[i]!=null)navigationButtons[i].Selected=chosen;}selectedContentIndex=index;contentPanels[index].BringToFront();contentPanels[index].Visible=true;RefreshNavigationActivity();}
        void RefreshNavigationActivity(){if(navigationButtons[0]==null)return;navigationButtons[0].Activity=generalController.IsRunning&&AnyGeneralEnabled()?NavActivity.Running:NavActivity.None;navigationButtons[1].Activity=running?NavActivity.Running:masterEnabled?NavActivity.Warning:NavActivity.None;navigationButtons[2].Activity=fishingController.IsRunning?NavActivity.Running:NavActivity.None;navigationButtons[3].Activity=trainerRunning||slimeController.IsRunning||monkController.IsRunning?NavActivity.Running:(slimeEnabled||monkEnabled?NavActivity.Armed:NavActivity.None);navigationButtons[4].Activity=pushLootController.IsRunning||eatFoodController.IsRunning||alarmController.IsRunning||logoutController.IsRunning||moveController.IsRunning||move2Controller.IsRunning||walkController.IsRunning?NavActivity.Running:currentProfile!=null&&(currentProfile.Tools.PushLoot.Enabled||currentProfile.Tools.EatFoodEnabled||currentProfile.Tools.AlarmEnabled||currentProfile.Tools.LogoutEnabled||currentProfile.Tools.Move.Enabled||currentProfile.Tools.Walk.Enabled)?NavActivity.Armed:NavActivity.None;navigationButtons[0].IndicatorVisible=true;navigationButtons[0].IndicatorOn=generalController.IsRunning&&AnyGeneralEnabled();navigationButtons[1].IndicatorVisible=true;navigationButtons[1].IndicatorOn=masterEnabled;navigationButtons[2].IndicatorVisible=true;navigationButtons[2].IndicatorOn=fishingController.IsRunning;navigationButtons[3].IndicatorVisible=true;navigationButtons[3].IndicatorOn=false;navigationButtons[4].IndicatorVisible=true;navigationButtons[4].IndicatorOn=pushLootController.IsRunning||eatFoodController.IsRunning||alarmController.IsRunning||logoutController.IsRunning||moveController.IsRunning||move2Controller.IsRunning||walkController.IsRunning;navigationButtons[5].IndicatorVisible=false;navigationButtons[6].IndicatorVisible=false;bool conflict=false;for(int i=0;i<4;i++)conflict|=globalHotkeyManager.Status((GlobalHotkeyAction)i)==GlobalHotkeyStatus.Conflict||globalHotkeyManager.Status((GlobalHotkeyAction)i)==GlobalHotkeyStatus.InternalConflict;navigationButtons[5].Activity=hotkeyCaptureCoordinator.IsCapturing?NavActivity.Warning:conflict?NavActivity.Fault:NavActivity.None;navigationButtons[6].Activity=NavActivity.None;}
        void ThemeControls(Control parent){foreach(Control c in parent.Controls){if(c is ClassicNavButton){ThemeControls(c);continue;}if(c is TextBox||c is ComboBox||c is NumericUpDown){c.BackColor=Color.FromArgb(242,235,216);c.ForeColor=Color.FromArgb(23,23,19);}else if(c is Button){if(Object.ReferenceEquals(c,stopAllNow)){c.BackColor=Color.FromArgb(160,26,26);c.ForeColor=Color.White;((Button)c).FlatStyle=FlatStyle.Flat;((Button)c).FlatAppearance.BorderColor=Color.FromArgb(210,80,80);}else if(Object.ReferenceEquals(c,buyNowButton)){c.BackColor=Color.FromArgb(41,121,255);c.ForeColor=Color.White;((Button)c).FlatStyle=FlatStyle.Flat;((Button)c).FlatAppearance.BorderColor=Color.FromArgb(70,150,255);}else{c.BackColor=Color.FromArgb(70,66,56);c.ForeColor=Color.FromArgb(242,235,216);((Button)c).FlatStyle=FlatStyle.Flat;((Button)c).FlatAppearance.BorderColor=Color.FromArgb(119,112,95);}}else if(c is TabPage||c is TableLayoutPanel||c is GroupBox||c is Panel){if(!(c is ClassicBevelPanel))c.BackColor=Color.FromArgb(53,51,44);c.ForeColor=Color.FromArgb(242,235,216);}else if(c is Label||c is CheckBox){Color f=c.ForeColor;if(f==Color.DarkGreen)c.ForeColor=Color.FromArgb(143,209,127);else if(f==Color.DarkRed)c.ForeColor=Color.FromArgb(255,138,132);else if(!Object.ReferenceEquals(c,hpState)&&!Object.ReferenceEquals(c,mpState)&&!Object.ReferenceEquals(c,f12Help)){if(f==Color.Gray||f==SystemColors.GrayText)c.ForeColor=Color.FromArgb(158,151,135);else if(f==SystemColors.ControlText||f==Color.DarkBlue)c.ForeColor=Color.FromArgb(242,235,216);}}ThemeControls(c);}}
        internal void SelectContentForSmoke(int index){SelectContent(index);Application.DoEvents();}
        internal bool ScrollPageToEndForSmoke(int index){
            SelectContent(index);Panel page=contentPanels[index];page.AutoScrollPosition=Point.Empty;
            Application.DoEvents();Control last=LastReachableControl(page,null,Int32.MinValue);if(last!=null)page.ScrollControlIntoView(last);
            Application.DoEvents();
            if(last==null)return true;Rectangle bounds=page.RectangleToClient(last.Parent.RectangleToScreen(last.Bounds));
            return bounds.Bottom>0&&bounds.Top<page.ClientSize.Height;
        }
        internal void ScrollPageTopForSmoke(int index){SelectContent(index);contentPanels[index].AutoScrollPosition=Point.Empty;Application.DoEvents();}
        static Control LastInteractive(Control parent,Control found){
            foreach(Control c in parent.Controls){if(!c.Visible)continue;TabPage tab=c as TabPage;if(tab!=null){TabControl owner=tab.Parent as TabControl;if(owner!=null&&owner.SelectedTab!=tab)continue;}if(Interactive(c))found=c;found=LastInteractive(c,found);}return found;
        }
        static Control LastReachableControl(Control parent,Control found,int bestBottom){
            foreach(Control c in parent.Controls){if(!c.Visible)continue;TabPage tab=c as TabPage;if(tab!=null){TabControl owner=tab.Parent as TabControl;if(owner!=null&&owner.SelectedTab!=tab)continue;}Rectangle screen=c.Parent.RectangleToScreen(c.Bounds);if(c.Controls.Count==0&&screen.Bottom>bestBottom){bestBottom=screen.Bottom;found=c;}Control nested=LastReachableControl(c,found,bestBottom);if(nested!=found){found=nested;bestBottom=nested.Parent.RectangleToScreen(nested.Bounds).Bottom;}}return found;
        }
        static bool Interactive(Control c){return c is Button||c is CheckBox||c is TextBox||c is ComboBox||c is NumericUpDown||c is TabControl;}
        static bool ScrollReachable(Control c){for(Control p=c.Parent;p!=null;p=p.Parent){ScrollableControl s=p as ScrollableControl;if(s!=null&&s.AutoScroll)return true;}return false;}
        static void SetSelectionButtonsEnabled(Control parent,bool enabled){if(parent==null)return;foreach(Control c in parent.Controls){Button b=c as Button;if(b!=null&&(b.Text.StartsWith("Selecionar",StringComparison.OrdinalIgnoreCase)||b.Text.StartsWith("Capturar",StringComparison.OrdinalIgnoreCase)))b.Enabled=enabled;SetSelectionButtonsEnabled(c,enabled);}}
        static int VisibleInteractiveClipped(Control parent){
            int count=0;
            foreach(Control c in parent.Controls){
                if(!c.Visible)continue;
                TabPage tab=c as TabPage;if(tab!=null){TabControl owner=tab.Parent as TabControl;if(owner!=null&&owner.SelectedTab!=tab)continue;}
                if(Interactive(c)){Rectangle viewport=parent.DisplayRectangle;int displayWidth=Math.Max(viewport.Width,parent.ClientSize.Width);if(c.Width>displayWidth||(!ScrollReachable(c)&&(c.Top<viewport.Top||c.Bottom>viewport.Bottom)))count++;}
                count+=VisibleInteractiveClipped(c);
            }
            return count;
        }
        internal string TabMetrics(){
            int clipped=0,pagesOk=0,endReachable=0,overflow=0;bool horizontal=false;for(int page=0;page<7;page++){SelectContent(page);Application.DoEvents();int pageClipped=VisibleInteractiveClipped(contentPanels[page]);clipped+=pageClipped;if(pageClipped==0)pagesOk++;if(contentPanels[page].DisplayRectangle.Height>contentPanels[page].ClientSize.Height)overflow++;if(ScrollPageToEndForSmoke(page))endReachable++;horizontal|=contentPanels[page].HorizontalScroll.Visible;}SelectContent(2);Application.DoEvents();int visible=0,visibleIndex=-1;for(int i=0;i<7;i++)if(contentPanels[i].Visible){visible++;visibleIndex=i;}string order=String.Join(",",navigationNames);return "DefaultWidth=330; DefaultSize=330x720; MinWidth=320; MinSize=320x560; MaxWidth=None; ActualWidth="+Width+"; ActualSize="+Width+"x"+Height+"; NavCount=7; NavOrder="+order+"; SelectedNav="+navigationNames[selectedContentIndex]+"; NavigableDestinations=7; VisiblePanelCount="+visible+"; VisiblePanel="+(visibleIndex>=0?navigationNames[visibleIndex]:"")+"; Pages=7; ContentWidth="+contentHost.ClientSize.Width+"; InteractiveClipped="+clipped+"; PagesWithoutClipping="+pagesOk+"; VerticalOverflowPages="+overflow+"; EndReachablePages="+endReachable+"; HorizontalScroll="+horizontal+"; Footer=False; TrainerRunning="+trainerRunning+"; DpiAwareManifest="+DpiAwareManifest;}
        void BuildFishing(Control page){
            TableLayoutPanel root=Grid(1,8);root.Dock=DockStyle.Fill;root.Padding=new Padding(12);root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Absolute,38));root.RowStyles.Add(new RowStyle(SizeType.Absolute,30));root.RowStyles.Add(new RowStyle(SizeType.Absolute,40));root.RowStyles.Add(new RowStyle(SizeType.Absolute,170));root.RowStyles.Add(new RowStyle(SizeType.Absolute,40));root.RowStyles.Add(new RowStyle(SizeType.Absolute,24));root.RowStyles.Add(new RowStyle(SizeType.Absolute,36));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.Tag="AutoFishingRoot";page.Controls.Add(root);
            TableLayoutPanel header=Grid(3,1);header.Dock=DockStyle.Fill;header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,28));header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,110));header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));fishingEnable=new CheckBox();fishingEnable.Text="";fishingEnable.AccessibleName="Ativar Auto Fishing";fishingEnable.Dock=DockStyle.Fill;fishingEnable.CheckedChanged+=delegate{bool now=fishingEnable.Checked;if(now&&!editionGate.IsAllowed(LicenseModule.AutoFishing)){Log("Auto Fishing: "+EditionGate.BlockMessage);if(fishingStatus!=null)fishingStatus.Text="Status: "+EditionGate.BlockMessage;loadingUi=true;try{fishingEnable.Checked=false;}finally{loadingUi=false;}return;}fishingEnabled=now;if(!now&&fishingController.IsRunning)StopFishing(false,"desmarcado pelo usuario");UpdateFishingControls();Log(now?"Auto Fishing ligado.":"Auto Fishing desligado.");};header.Controls.Add(fishingEnable,0,0);Label autoName=new Label();autoName.Text="Auto Fishing";autoName.Font=new Font(Font,FontStyle.Bold);autoName.ForeColor=Color.DarkGreen;autoName.Dock=DockStyle.Fill;autoName.TextAlign=ContentAlignment.MiddleLeft;header.Controls.Add(autoName,1,0);fishingModeNote=new Label();fishingModeNote.Dock=DockStyle.Fill;fishingModeNote.TextAlign=ContentAlignment.MiddleLeft;fishingModeNote.Text="Execução ilimitada até desmarcar, Parar, STOP ALL ou erro de segurança";header.Controls.Add(fishingModeNote,2,0);root.Controls.Add(header,0,0);
            GroupBox setup=new GroupBox();setup.Text="Pontos, intervalos e limite do perfil";setup.Dock=DockStyle.Fill;TableLayoutPanel grid=Grid(2,6);grid.Dock=DockStyle.Fill;grid.Padding=new Padding(6,8,6,4);grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,170));grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,170));for(int i=0;i<6;i++)grid.RowStyles.Add(new RowStyle(SizeType.Percent,12));AddFishingPointRow(grid,0,"Vara de pesca",true,out fishingRodButton);AddFishingPointRow(grid,1,"Água/Mar",false,out fishingWaterButton);AddFishingNumberRow(grid,2,"Atraso vara → água (ms)",100,60000,500,out fishingDelay);AddFishingNumberRow(grid,3,"Pescar quantas vezes (0 = ilimitado)",0,100000,0,out fishingCycleLimit);AddFishingNumberRow(grid,4,"Intervalo entre ciclos (ms)",250,60000,2000,out fishingInterval);fishingBackground=new CheckBox();fishingBackground.Text="Cursor virtual (background) — não move o mouse real";fishingBackground.Dock=DockStyle.Fill;fishingBackground.ForeColor=Color.DarkSlateGray;fishingBackground.AutoEllipsis=true;fishingBackground.Margin=new Padding(6,6,6,6);fishingBackground.CheckedChanged+=delegate{NativeAutoFishingPlatform.UseBackgroundInput=fishingBackground.Checked;Log(fishingBackground.Checked?"Fishing: cursor virtual ATIVADO — cliques via PostMessage, mouse real não é movido":"Fishing: cursor virtual desativado — volta a mover o mouse real");};grid.Controls.Add(fishingBackground,0,5);grid.SetColumnSpan(fishingBackground,2);setup.Controls.Add(grid);root.Controls.Add(setup,0,1);root.SetRowSpan(setup,3);
            fishingTest=new ClassicButton();fishingTest.Text="";fishingTest.Visible=false;fishingStart=new ClassicButton();fishingStart.Text="Pescar";fishingStart.Dock=DockStyle.Fill;fishingStart.Margin=new Padding(0,3,0,3);fishingStart.Click+=delegate{if(fishingController.IsRunning)StopFishing(false,"parado pelo usuario");else{SetFishingEnable(true);StartFishing(false);}};root.Controls.Add(fishingStart,0,4);fishingHotkeyHelp=new Label();fishingHotkeyHelp.Text=StopAllText();fishingHotkeyHelp.Font=new Font(Font,FontStyle.Bold);fishingHotkeyHelp.Dock=DockStyle.Fill;fishingHotkeyHelp.TextAlign=ContentAlignment.MiddleLeft;fishingHotkeyHelp.AutoEllipsis=true;shellTooltip.SetToolTip(fishingHotkeyHelp,fishingHotkeyHelp.Text);root.Controls.Add(fishingHotkeyHelp,0,5);
            fishingStatus=InfoLabel();fishingStatus.Text="Status: parado";fishingStatus.TextAlign=ContentAlignment.TopLeft;fishingStatus.Padding=new Padding(8);root.Controls.Add(fishingStatus,0,6);
            UpdateFishingControls();
        }
        void BuildTrainer(Control page){
            TableLayoutPanel root=Grid(1,4);root.Dock=DockStyle.Fill;root.Padding=new Padding(10,6,10,8);root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Absolute,27));root.RowStyles.Add(new RowStyle(SizeType.Absolute,34));root.RowStyles.Add(new RowStyle(SizeType.Absolute,34));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));page.Controls.Add(root);
            trainerHotkeyHelp=new Label();trainerHotkeyHelp.Text=StopAllText();trainerHotkeyHelp.Font=new Font(Font,FontStyle.Bold);trainerHotkeyHelp.ForeColor=Color.DarkRed;trainerHotkeyHelp.Dock=DockStyle.Fill;trainerHotkeyHelp.TextAlign=ContentAlignment.MiddleRight;root.Controls.Add(trainerHotkeyHelp,0,0);
            TableLayoutPanel battle=Grid(2,1);battle.Dock=DockStyle.Fill;battle.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,118));battle.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,178));Button selectBattle=TrainerButton("Selecionar Battle List");selectBattle.Click+=delegate{SelectTrainerRectangle();};battleRegionState=new Label();battleRegionState.Dock=DockStyle.Fill;battleRegionState.TextAlign=ContentAlignment.MiddleLeft;battle.Controls.Add(battleRegionState,0,0);battle.Controls.Add(selectBattle,1,0);shellTooltip.SetToolTip(selectBattle,"Selecione novamente a região da Battle List");root.Controls.Add(battle,0,1);
            Label note=new Label();note.Text="Trainer não inicia ao abrir. Calibrações são do perfil; estados de execução não são persistidos.";note.Dock=DockStyle.Fill;note.TextAlign=ContentAlignment.MiddleLeft;root.Controls.Add(note,0,2);
            TabControl modes=new TabControl();modes.Name="trainerModes";modes.Dock=DockStyle.Fill;modes.ItemSize=new Size(105,24);modes.SizeMode=TabSizeMode.Fixed;TabPage slime=new TabPage("Slime"),monk=new TabPage("Monk"),ammo=new TabPage("Munição");modes.TabPages.Add(slime);modes.TabPages.Add(monk);modes.TabPages.Add(ammo);root.Controls.Add(modes,0,3);BuildTrainerSlime(slime);BuildTrainerMonk(monk);BuildTrainerAmmo(ammo);AddAmmoConfirm(ammo);UpdateTrainerUi();
        }
        void BuildGeneral(Control page){
            TableLayoutPanel root=Grid(1,4);root.Dock=DockStyle.Fill;root.Padding=new Padding(10,8,10,8);
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute,30));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute,168));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute,30));
            root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            page.Controls.Add(root);
            TableLayoutPanel head=Grid(2,1);head.Dock=DockStyle.Fill;
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            Label title=new Label();title.Text="Macros gerais";title.Font=new Font(Font,FontStyle.Bold);title.ForeColor=Color.DarkGreen;title.Dock=DockStyle.Fill;title.TextAlign=ContentAlignment.MiddleLeft;
            head.Controls.Add(title,0,0);
            Label note=new Label();note.Text="Envia para o cliente anexado, aberto ou minimizado";note.Dock=DockStyle.Fill;note.TextAlign=ContentAlignment.MiddleRight;
            head.Controls.Add(note,1,0);
            root.Controls.Add(head,0,0);
            generalTooltip=new ToolTip();
            TableLayoutPanel g=Grid(3,5);g.Dock=DockStyle.Fill;g.Padding=new Padding(4,6,4,2);
            g.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,100));
            g.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,180));
            g.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,150));
            g.RowStyles.Add(new RowStyle(SizeType.Absolute,24));
            for(int i=0;i<4;i++)g.RowStyles.Add(new RowStyle(SizeType.Absolute,34));
            string[] heads={"Ativo","Tecla","Intervalo (ms)"};
            for(int c=0;c<heads.Length;c++){Label h=new Label();h.Text=heads[c];h.Dock=DockStyle.Fill;h.TextAlign=ContentAlignment.MiddleLeft;g.Controls.Add(h,c,0);}
            for(int i=0;i<4;i++)BuildGeneralRow(g,i,i+1);
            root.Controls.Add(g,0,1);
            generalStatus=new Label();generalStatus.Dock=DockStyle.Fill;generalStatus.BorderStyle=BorderStyle.FixedSingle;generalStatus.Padding=new Padding(6,0,6,0);generalStatus.TextAlign=ContentAlignment.MiddleLeft;generalStatus.Text="General: parado — "+StopAllText();
            root.Controls.Add(generalStatus,0,2);
            LoadGeneralUi();
        }
        void BuildTools(Control page){TableLayoutPanel root=Grid(1,3);root.Dock=DockStyle.Top;root.Height=235;root.Padding=new Padding(12,10,12,8);root.RowStyles.Add(new RowStyle(SizeType.Absolute,34));root.RowStyles.Add(new RowStyle(SizeType.Absolute,150));root.RowStyles.Add(new RowStyle(SizeType.Absolute,35));Label title=new Label();title.Text="Push Loot";title.Font=new Font(Font,FontStyle.Bold);title.ForeColor=Color.DarkGreen;title.Dock=DockStyle.Fill;title.TextAlign=ContentAlignment.MiddleLeft;root.Controls.Add(title,0,0);GroupBox box=new GroupBox();box.Text="Um drag esquerdo por acionamento";box.Dock=DockStyle.Fill;TableLayoutPanel g=Grid(3,4);g.Dock=DockStyle.Fill;g.Padding=new Padding(8);g.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,175));g.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,175));g.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));Label note=new Label();note.Text="Origem: posição atual do mouse dentro do cliente";note.Dock=DockStyle.Fill;note.TextAlign=ContentAlignment.MiddleLeft;g.Controls.Add(note,0,0);g.SetColumnSpan(note,3);Label destination=new Label();destination.Text="Destino";destination.Dock=DockStyle.Fill;destination.TextAlign=ContentAlignment.MiddleLeft;Button select=TrainerButton("Selecionar destino");select.Click+=delegate{SelectPushLootDestination();};pushLootDestinationState=new Label();pushLootDestinationState.Dock=DockStyle.Fill;pushLootDestinationState.TextAlign=ContentAlignment.MiddleLeft;g.Controls.Add(destination,0,1);g.Controls.Add(select,1,1);g.Controls.Add(pushLootDestinationState,2,1);Label hold=new Label();hold.Text="Espera";hold.Dock=DockStyle.Fill;hold.TextAlign=ContentAlignment.MiddleLeft;Label holdValue=new Label();holdValue.Text="250 ms";holdValue.Dock=DockStyle.Fill;holdValue.TextAlign=ContentAlignment.MiddleLeft;pushLootHotkey=new Label();pushLootHotkey.Dock=DockStyle.Fill;pushLootHotkey.TextAlign=ContentAlignment.MiddleLeft;g.Controls.Add(hold,0,2);g.Controls.Add(holdValue,1,2);g.Controls.Add(pushLootHotkey,2,2);pushLootRun=TrainerButton("Executar push agora");pushLootRun.Click+=delegate{StartPushLootFromCursor();};pushLootStop=TrainerButton("Parar");pushLootStop.Click+=delegate{StopPushLoot("parado pelo usuário");};g.Controls.Add(pushLootRun,0,3);g.Controls.Add(pushLootStop,1,3);box.Controls.Add(g);root.Controls.Add(box,0,1);pushLootStatus=InfoLabel();pushLootStatus.Text="Status: parado";root.Controls.Add(pushLootStatus,0,2);page.Controls.Add(root);pushLootController.StatusChanged+=PushLootStatusChanged;UpdatePushLootUi();}
        void BuildHotkeys(Control page){TableLayoutPanel root=Grid(5,5);root.Dock=DockStyle.Top;root.Height=230;root.Padding=new Padding(12);root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,65));root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,175));root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,140));root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,120));root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));string[] heads={"Ativo","Ação","Captura","","Estado"};for(int i=0;i<5;i++){Label h=new Label();h.Text=heads[i];h.Dock=DockStyle.Fill;h.TextAlign=ContentAlignment.MiddleLeft;root.Controls.Add(h,i,0);}string[] names={"Stop All","Pause/Retomar exceto Heal","Push Loot"};for(int row=0;row<3;row++){hotkeyEnabled[row]=new CheckBox();hotkeyEnabled[row].Text="Ativar";hotkeyEnabled[row].Dock=DockStyle.Fill;root.Controls.Add(hotkeyEnabled[row],0,row+1);Label action=new Label();action.Text=names[row];action.Dock=DockStyle.Fill;action.TextAlign=ContentAlignment.MiddleLeft;root.Controls.Add(action,1,row+1);hotkeyCapture[row]=new TextBox();hotkeyCapture[row].ReadOnly=true;hotkeyCapture[row].Dock=DockStyle.Fill;hotkeyCapture[row].Tag=row;hotkeyCapture[row].KeyDown+=HotkeyCaptureKeyDown;root.Controls.Add(hotkeyCapture[row],2,row+1);Button clear=new ClassicButton();clear.Text="Limpar";clear.Dock=DockStyle.Fill;clear.Tag=row;clear.Click+=delegate(object sender,EventArgs e){DisableHotkey((int)((Button)sender).Tag,false);};shellTooltip.SetToolTip(clear,"Limpar/Desativar");root.Controls.Add(clear,3,row+1);hotkeyState[row]=new Label();hotkeyState[row].Dock=DockStyle.Fill;hotkeyState[row].TextAlign=ContentAlignment.MiddleLeft;root.Controls.Add(hotkeyState[row],4,row+1);hotkeyEnabled[row].Tag=row;hotkeyEnabled[row].CheckedChanged+=delegate(object sender,EventArgs e){if(loadingUi)return;CheckBox box=(CheckBox)sender;if(!box.Checked)DisableHotkey((int)box.Tag,false);};}Label note=new Label();note.Text="Clique no campo e pressione modificadores + tecla. Esc cancela. Push Loot: um drag por pressão.";note.Dock=DockStyle.Fill;note.TextAlign=ContentAlignment.MiddleLeft;root.Controls.Add(note,0,4);root.SetColumnSpan(note,5);page.Controls.Add(root);}
        bool SetAlwaysOnTopTransactional(bool value,MenuItem item,out string error){bool oldCfg=cfg.AlwaysOnTop,oldTop=TopMost,oldCheck=item!=null&&item.Checked,oldPin=pinIndicator!=null&&pinIndicator.Visible;cfg.AlwaysOnTop=value;TopMost=value;if(item!=null)item.Checked=value;if(pinIndicator!=null)pinIndicator.Visible=value;string saveError;if(hotkeySettingsSave(cfg,out saveError)){error="";return true;}cfg.AlwaysOnTop=oldCfg;TopMost=oldTop;if(item!=null)item.Checked=oldCheck;if(pinIndicator!=null)pinIndicator.Visible=oldPin;error="persistência falhou; estado anterior restaurado — "+saveError;return false;}
        GlobalHotkeyBinding ConfiguredBinding(GlobalHotkeyAction a){return a==GlobalHotkeyAction.StopAll?cfg.GlobalHotkeys.StopAll:a==GlobalHotkeyAction.PauseExceptHeal?cfg.GlobalHotkeys.PauseExceptHeal:a==GlobalHotkeyAction.PushLoot?cfg.GlobalHotkeys.PushLoot:cfg.GlobalHotkeys.PushLoot;}
        void BuildFunctionalHotkeyEditors(){for(int i=0;i<hotkeyCapture.Length;i++){if(hotkeyCapture[i]==null)continue;hotkeyCapture[i].KeyDown-=HotkeyCaptureKeyDown;hotkeyCapture[i].KeyDown+=LocalCaptureKeyDown;hotkeyCapture[i].KeyUp+=LocalCaptureKeyUp;hotkeyCapture[i].Cursor=Cursors.Hand;hotkeyCapture[i].Click+=HotkeyCaptureClick;if(hotkeyEnabled[i]==null)continue;hotkeyEnabled[i].AccessibleName="Ativar "+HotkeyActionText((GlobalHotkeyAction)i);hotkeyEnabled[i].CheckedChanged+=HotkeyEnabledCaptureChanged;}}
        void HotkeyEnabledLegacyChanged(object sender,EventArgs e){}
        void HotkeyEnabledCaptureChanged(object sender,EventArgs e){if(loadingUi)return;CheckBox box=(CheckBox)sender;GlobalHotkeyAction action=(GlobalHotkeyAction)(int)box.Tag;GlobalHotkeyBinding existing=ConfiguredBinding(action).Copy();if(box.Checked&&!existing.Enabled){if(existing.VirtualKey==0){BeginHotkeyCapture(action,HotkeyCaptureOrigin.Hotkeys);return;}existing.Enabled=true;string error;if(!ApplyAndPersistHotkey(action,existing,out error)){hotkeyEditorError[(int)action]=error;loadingUi=true;try{box.Checked=false;}finally{loadingUi=false;}Log("Hotkey "+action+" não reativada: "+error);RefreshHotkeyUi();}}}
        void HotkeyCaptureClick(object sender,EventArgs e){int tag=(int)((Control)sender).Tag;BeginHotkeyCapture((GlobalHotkeyAction)tag,tag==3?HotkeyCaptureOrigin.Tools:HotkeyCaptureOrigin.Hotkeys);}
        void BuildToolsHotkeyEditor(Control page){if(toolsHotkeyCapture==null||toolsHotkeyState==null)return;toolsHotkeyCapture.Cursor=Cursors.Hand;}
        void PushLootEnabledChanged(object sender,EventArgs e){if(loadingUi||currentProfile==null)return;currentProfile.Tools.PushLoot.Enabled=pushLootEnabled.Checked;if(!pushLootEnabled.Checked)StopPushLoot("checkbox desmarcada");string error;if(!Store.Save(cfg,out error)&&pushLootStatus!=null)pushLootStatus.Text="Status: checkbox aplicada, persistência falhou — "+ShortError(error);UpdatePushLootUi();}
        void BeginHotkeyCapture(GlobalHotkeyAction action,HotkeyCaptureOrigin origin){if(!IsHandleCreated){hotkeyEditorError[(int)action]="formulário ainda sem handle; tente novamente";RefreshHotkeyUi();return;}hotkeyEditorError[(int)action]="";hotkeyCaptureCoordinator.Begin(action,origin);RefreshHotkeyUi();}
        void LocalCaptureKeyDown(object sender,KeyEventArgs e){if(hookInstalled||!hotkeyCaptureCoordinator.IsCapturing)return;e.SuppressKeyPress=true;hotkeyCaptureCoordinator.HandleLocalChord((int)e.KeyCode,LocalChordModifiers(e.KeyData));}
        void LocalCaptureKeyUp(object sender,KeyEventArgs e){if(hookInstalled||!hotkeyCaptureCoordinator.IsCapturing)return;e.SuppressKeyPress=true;}
        GlobalHotkeyModifiers LocalChordModifiers(Keys keyData){GlobalHotkeyModifiers m=GlobalHotkeyModifiers.None;if((keyData&Keys.Control)!=0)m|=GlobalHotkeyModifiers.Ctrl;if((keyData&Keys.Alt)!=0)m|=GlobalHotkeyModifiers.Alt;if((keyData&Keys.Shift)!=0)m|=GlobalHotkeyModifiers.Shift;if((Native.GetAsyncKeyState(0x5B)&0x8000)!=0||(Native.GetAsyncKeyState(0x5C)&0x8000)!=0)m|=GlobalHotkeyModifiers.Win;return m;}
        protected override bool ProcessCmdKey(ref Message msg,Keys keyData){if(!hookInstalled&&hotkeyCaptureCoordinator.IsCapturing)return hotkeyCaptureCoordinator.HandleLocalChord((int)(keyData&Keys.KeyCode),LocalChordModifiers(keyData));return base.ProcessCmdKey(ref msg,keyData);}
        void HotkeyCapturePhysicalKey(int vk,bool up,bool injected){hotkeyCaptureCoordinator.HandlePhysicalKey(vk,up,injected);}
        void HotkeyCaptureStateChanged(){if(IsDisposed||Disposing)return;if(InvokeRequired){BeginInvoke(new Action(RefreshHotkeyUi));return;}RefreshHotkeyUi();}
        void HotkeyCaptureCommitRequested(GlobalHotkeyAction action,GlobalHotkeyBinding binding,HotkeyCaptureOrigin origin){if(IsDisposed||Disposing)return;if(InvokeRequired){BeginInvoke(new HotkeyCaptureCommit(HotkeyCaptureCommitRequested),action,binding,origin);return;}string error;if(!ApplyAndPersistHotkey(action,binding,out error)){hotkeyEditorError[(int)action]=error;Log("Hotkey "+action+" recusada: "+error);}else hotkeyEditorError[(int)action]="";RefreshHotkeyUi();}
        void HotkeyCaptureRejected(GlobalHotkeyAction action,string reason){if(IsDisposed||Disposing)return;if(InvokeRequired){BeginInvoke(new Action<GlobalHotkeyAction,string>(HotkeyCaptureRejected),action,reason);return;}hotkeyEditorError[(int)action]=reason;Log("Hotkey "+action+" recusada: "+reason);RefreshHotkeyUi();}
        bool AllowRuntimeHotkey(GlobalHotkeyAction action){if(!hotkeyCaptureCoordinator.IsCapturing)return true;if(action==GlobalHotkeyAction.StopAll){hotkeyCaptureCoordinator.Cancel();return true;}return !hotkeyCaptureCoordinator.ShouldSuppressRuntime(action,ConfiguredBinding(action));}
        void SetConfiguredBinding(GlobalHotkeyAction a,GlobalHotkeyBinding b){if(a==GlobalHotkeyAction.StopAll)cfg.GlobalHotkeys.StopAll=b;else if(a==GlobalHotkeyAction.PauseExceptHeal)cfg.GlobalHotkeys.PauseExceptHeal=b;else if(a==GlobalHotkeyAction.PushLoot)cfg.GlobalHotkeys.PushLoot=b;else cfg.GlobalHotkeys.PushLoot=b;}
        void LoadConfiguredHotkeysWithoutRegister(out string error){error="";GlobalHotkeyAction[] all={GlobalHotkeyAction.StopAll,GlobalHotkeyAction.PauseExceptHeal,GlobalHotkeyAction.PushLoot};for(int i=0;i<all.Length;i++){string itemError;if(!globalHotkeyManager.LoadBindingWithoutRegister(all[i],ConfiguredBinding(all[i]),out itemError)&&error.Length==0)error=all[i]+": "+itemError;}}
        static string HotkeyStatusText(GlobalHotkeyStatus value){return value==GlobalHotkeyStatus.Registered?"Registrado":value==GlobalHotkeyStatus.Conflict?"Em uso":value==GlobalHotkeyStatus.InternalConflict?"Conflito interno":value==GlobalHotkeyStatus.Blocked?"Bloqueada":value==GlobalHotkeyStatus.Disabled?"Desativado":"Falha";}
        string StopAllText(){GlobalHotkeyBinding b=cfg==null||cfg.GlobalHotkeys==null?null:cfg.GlobalHotkeys.StopAll;GlobalHotkeyStatus state=globalHotkeyManager.Status(GlobalHotkeyAction.StopAll);string suffix=state==GlobalHotkeyStatus.Conflict?" (em uso)":state==GlobalHotkeyStatus.Fault?" (falha)":state==GlobalHotkeyStatus.Blocked?" (bloqueada)":"";return (b==null?GlobalHotkeyManager.Format(new GlobalHotkeyBinding{Enabled=true,VirtualKey=0x7B,Modifiers=GlobalHotkeyModifiers.None}):GlobalHotkeyManager.Format(b))+suffix+" — STOP ALL (fixo)";}
        void RefreshHotkeyUi(){if(hotkeyCapture[1]==null)return;loadingUi=true;try{GlobalHotkeyAction a=GlobalHotkeyAction.PauseExceptHeal;GlobalHotkeyBinding b=ConfiguredBinding(a);bool capturing=hotkeyCaptureCoordinator.IsCapturing&&hotkeyCaptureCoordinator.Action==a;hotkeyEnabled[1].Checked=b.Enabled;hotkeyCapture[1].Text=capturing?"Pressione a combinação...":GlobalHotkeyManager.Format(b);hotkeyState[1].Text=capturing?(hookInstalled?"Capturando — Esc cancela":"Captura local — Esc cancela"):(hotkeyEditorError[1].Length>0?"Falha — "+hotkeyEditorError[1]:HotkeyStatusText(globalHotkeyManager.Status(a)));string stopText=StopAllText();if(f12Help!=null){f12Help.Visible=true;f12Help.Text=stopText;}if(fishingHotkeyHelp!=null)fishingHotkeyHelp.Text=stopText;if(trainerHotkeyHelp!=null)trainerHotkeyHelp.Text=stopText;if(toolsHotkeyCapture!=null){GlobalHotkeyAction push=GlobalHotkeyAction.PushLoot;GlobalHotkeyBinding pb=ConfiguredBinding(push);bool capturePush=hotkeyCaptureCoordinator.IsCapturing&&hotkeyCaptureCoordinator.Action==push;toolsHotkeyCapture.Text=capturePush?"Pressione a combinação...":GlobalHotkeyManager.Format(pb);toolsHotkeyState.Text=capturePush?(hookInstalled?"Capturando — Esc cancela":"Captura local — Esc cancela"):(hotkeyEditorError[2].Length>0?"Falha — "+hotkeyEditorError[2]:HotkeyStatusText(globalHotkeyManager.Status(push)));}}finally{loadingUi=false;}}
        static string HotkeyActionText(GlobalHotkeyAction action){return action==GlobalHotkeyAction.StopAll?"Stop All":action==GlobalHotkeyAction.PauseExceptHeal?"Pause/Retomar exceto Heal":action==GlobalHotkeyAction.PushLoot?"Push Loot":"Trava Mira";}
        bool ValidateGlobalHotkey(GlobalHotkeyAction action,GlobalHotkeyBinding binding,out string error){error="";string safetyReason;if(!GlobalHotkeyManager.IsValidGlobalHotkeyBinding(binding,out safetyReason)){error=safetyReason;return false;}GlobalHotkeyAction[] all={GlobalHotkeyAction.StopAll,GlobalHotkeyAction.PauseExceptHeal,GlobalHotkeyAction.PushLoot};for(int n=0;n<all.Length;n++){GlobalHotkeyAction other=all[n];if(other==action)continue;GlobalHotkeyBinding configured=ConfiguredBinding(other);if(configured!=null&&configured.Enabled&&GlobalHotkeyConflict.SameChord(binding.VirtualKey,binding.Modifiers,configured)){error="atalho já usado por "+HotkeyActionText(other);return false;}}if(currentProfile!=null&&currentProfile.Rules!=null)for(int i=0;i<currentProfile.Rules.Length;i++)if(currentProfile.Rules[i]!=null&&GlobalHotkeyConflict.ConflictsWithHeal(currentProfile.Rules[i].Key,binding)){error="chord reservada pela Heal "+(i+1);return false;}if(cfg!=null&&cfg.General!=null&&cfg.General.Macros!=null&&binding.Modifiers==GlobalHotkeyModifiers.None)for(int i=0;i<cfg.General.Macros.Length;i++)if(cfg.General.Macros[i]!=null&&cfg.General.Macros[i].Enabled&&cfg.General.Macros[i].KeyVk==binding.VirtualKey){error="tecla reservada pelo General "+(i+1);return false;}return true;}
        bool ValidateBindingsForProfile(Profile profile,out string error){if(profile==null)profile=Settings.CreateDefaultProfile("Prospectivo");error="";GlobalHotkeyAction[] all={GlobalHotkeyAction.StopAll,GlobalHotkeyAction.PauseExceptHeal,GlobalHotkeyAction.PushLoot};for(int a=0;a<all.Length;a++){GlobalHotkeyBinding b=ConfiguredBinding(all[a]);if(b==null||!b.Enabled)continue;if(profile.Rules!=null)for(int i=0;i<profile.Rules.Length;i++)if(profile.Rules[i]!=null&&GlobalHotkeyConflict.ConflictsWithHeal(profile.Rules[i].Key,b)){error=HotkeyActionText(all[a])+" / "+GlobalHotkeyManager.Format(b)+" / Heal "+(i+1);return false;}if(cfg.General!=null&&cfg.General.Macros!=null&&b.Modifiers==GlobalHotkeyModifiers.None)for(int i=0;i<cfg.General.Macros.Length;i++)if(cfg.General.Macros[i]!=null&&cfg.General.Macros[i].Enabled&&cfg.General.Macros[i].KeyVk==b.VirtualKey){error=HotkeyActionText(all[a])+" / "+GlobalHotkeyManager.Format(b)+" / General "+(i+1);return false;}}return true;}
        void RevalidateRuntimeHotkeys(){if(!hotkeysLoaded)return;string error;if(!globalHotkeyManager.ReRegisterAll(Handle,out error)&&error.Length>0)Log("Hotkeys: "+error);RefreshHotkeyUi();}
        void HotkeyCaptureKeyDown(object sender,KeyEventArgs e){e.SuppressKeyPress=true;if(e.KeyCode==Keys.Escape){RefreshHotkeyUi();return;}if(e.KeyCode==Keys.ControlKey||e.KeyCode==Keys.ShiftKey||e.KeyCode==Keys.Menu||e.KeyCode==Keys.LWin||e.KeyCode==Keys.RWin)return;int index=(int)((TextBox)sender).Tag;GlobalHotkeyModifiers m=GlobalHotkeyModifiers.None;if(e.Control)m|=GlobalHotkeyModifiers.Ctrl;if(e.Alt)m|=GlobalHotkeyModifiers.Alt;if(e.Shift)m|=GlobalHotkeyModifiers.Shift;if((Native.GetAsyncKeyState(0x5B)&0x8000)!=0||(Native.GetAsyncKeyState(0x5C)&0x8000)!=0)m|=GlobalHotkeyModifiers.Win;ApplyHotkey((GlobalHotkeyAction)index,new GlobalHotkeyBinding{Enabled=true,VirtualKey=(int)e.KeyCode,Modifiers=m});}
        bool ApplyAndPersistHotkey(GlobalHotkeyAction action,GlobalHotkeyBinding binding,out string error){GlobalHotkeyBinding oldRuntime=globalHotkeyManager.Binding(action),oldConfig=ConfiguredBinding(action)==null?new GlobalHotkeyBinding():ConfiguredBinding(action).Copy();if(!globalHotkeyManager.Apply(action,binding,out error)){RefreshHotkeyUi();return false;}SetConfiguredBinding(action,binding==null?new GlobalHotkeyBinding():binding.Copy());string saveError;if(hotkeySettingsSave(cfg,out saveError)){RefreshHotkeyUi();error="";return true;}SetConfiguredBinding(action,oldConfig);string rollbackError;if(!globalHotkeyManager.RollbackAfterPersistenceFailure(action,oldRuntime,out rollbackError)){error="CRÍTICA: XML falhou ("+saveError+") e "+rollbackError+"; cleanup de hotkey pendente";RefreshHotkeyUi();return false;}error="XML falhou: "+saveError+"; binding anterior restaurado";RefreshHotkeyUi();return false;}
        bool ApplyHotkey(GlobalHotkeyAction action,GlobalHotkeyBinding binding){string error;if(!ApplyAndPersistHotkey(action,binding,out error)){Log("Hotkey "+action+" recusada: "+error);return false;}return true;}
        internal bool ConfirmDisableStopForSmoke(){return true;}
        void DisableHotkey(int index,bool confirmed){if(index==0&&!confirmed&&MessageBox.Show(this,"Desativar a hotkey de emergência Stop All?","Confirmar",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes){RefreshHotkeyUi();return;}GlobalHotkeyAction action=(GlobalHotkeyAction)index;GlobalHotkeyBinding preserved=ConfiguredBinding(action).Copy();preserved.Enabled=false;string error;if(!ApplyAndPersistHotkey(action,preserved,out error))Log("Hotkey "+action+" não desativada: "+error);}
        void BuildGeneralRow(TableLayoutPanel g,int i,int row){
            generalEnable[i]=new CheckBox();generalEnable[i].Text="Ativar";generalEnable[i].Dock=DockStyle.Fill;
            generalEnable[i].CheckedChanged+=delegate{if(loadingUi)return;if(generalEnable[i].Checked)StartGeneral();else StopGeneral("General desativado");};
            g.Controls.Add(generalEnable[i],0,row);
            generalKey[i]=new ComboBox();generalKey[i].DropDownStyle=ComboBoxStyle.DropDown;generalKey[i].Dock=DockStyle.Fill;generalKey[i].AutoCompleteMode=AutoCompleteMode.SuggestAppend;generalKey[i].AutoCompleteSource=AutoCompleteSource.ListItems;AddKeyNames(generalKey[i]);generalKey[i].TextChanged+=GeneralChanged;
            g.Controls.Add(generalKey[i],1,row);
            generalInterval[i]=new NumericUpDown();generalInterval[i].Minimum=1;generalInterval[i].Maximum=60000;generalInterval[i].Value=1000;generalInterval[i].Increment=50;generalInterval[i].Dock=DockStyle.Fill;generalInterval[i].ValueChanged+=GeneralChanged;
            g.Controls.Add(generalInterval[i],2,row);
        }
        void AddKeyNames(ComboBox cb){
            cb.Items.Clear();
            for(int vk=0x70;vk<=0x7B;vk++)cb.Items.Add(GeneralController.KeyNameFor(vk));
            int[] special={0x08,0x2E,0x2D,0x0D,0x09,0x1B,0x20,0x24,0x23,0x21,0x22,0x26,0x28,0x25,0x27};
            for(int i=0;i<special.Length;i++)cb.Items.Add(GeneralController.KeyNameFor(special[i]));
            for(int vk=0x41;vk<=0x5A;vk++)cb.Items.Add(GeneralController.KeyNameFor(vk));
            for(int vk=0x30;vk<=0x39;vk++)cb.Items.Add(GeneralController.KeyNameFor(vk));
        }
        void GeneralToggleChanged(object sender,EventArgs e){if(loadingUi)return;CheckBox changed=sender as CheckBox;if(changed!=null)changed.Text=changed.Checked?"Stop":"Start";if(!SyncGeneral()){if(changed!=null&&changed.Checked){loadingUi=true;try{changed.Checked=false;changed.Text="Start";}finally{loadingUi=false;}}return;}if(AnyGeneralEnabled()){if(!generalController.IsRunning)StartGeneral();else SetGeneralStatus("General: configuração atualizada");}else StopGeneral("última macro desativada");}
        bool AnyGeneralEnabled(){for(int i=0;i<4;i++)if(generalEnable[i]!=null&&generalEnable[i].Checked)return true;return false;}
        void SetGeneralEnableAll(bool value){if(generalEnable[0]==null)return;loadingUi=true;try{for(int i=0;i<4;i++){if(generalEnable[i].Checked!=value)generalEnable[i].Checked=value;generalEnable[i].Text=value?"Stop":"Start";}}finally{loadingUi=false;}}
        void SetGeneralStatus(string text){if(generalStatus!=null)generalStatus.Text=text;}
        bool SyncGeneral(){
            if(cfg==null||generalKey[0]==null)return true;
            cfg.General.Normalize();
            bool invalid=false;
            for(int i=0;i<4;i++){
                GeneralMacro m=cfg.General.Macros[i];
                m.Enabled=generalEnable[i].Checked;
                string name=generalKey[i].Text!=null?generalKey[i].Text.Trim():"";
                int vk=GeneralController.KeyVkFor(name);
                if(vk<0){invalid=true;m.Enabled=false;loadingUi=true;try{generalEnable[i].Checked=false;generalEnable[i].Text="Start";}finally{loadingUi=false;}SetGeneralStatus("General: macro "+(i+1)+" desabilitada — tecla inválida; demais preservadas");Log("General: apenas macro "+(i+1)+" desabilitada; tecla inválida '"+name+"'.");}
                else{m.KeyName=name;m.KeyVk=vk;}
                m.IntervalMs=(int)generalInterval[i].Value;
            }
            string error;
            if(!Store.Save(cfg,out error))Log("Falha ao salvar macros gerais: "+ShortError(error));
            return !invalid||AnyGeneralEnabled()||!generalController.IsRunning;
        }
        void GeneralChanged(object sender,EventArgs e){if(loadingUi)return;if(!SyncGeneral())return;RevalidateRuntimeHotkeys();if(generalController.IsRunning)SetGeneralStatus("General: linha reconfigurada com segurança");UpdateGeneralUiState();}
        void UpdateGeneralUiState(){bool starts=StartsAllowed(LicenseModule.General),editing=EditingAllowed(LicenseModule.General);for(int i=0;i<4;i++){if(generalEnable[i]!=null)generalEnable[i].Enabled=starts;if(generalKey[i]!=null)generalKey[i].Enabled=editing;if(generalInterval[i]!=null)generalInterval[i].Enabled=editing;}if(!starts&&generalStatus!=null)generalStatus.Text="General: Pausado";}
        void LoadGeneralUi(){
            if(cfg==null||generalKey[0]==null)return;
            cfg.General.Normalize();
            loadingUi=true;
            try{
                for(int i=0;i<4;i++){
                    GeneralMacro m=cfg.General.Macros[i];
                    generalEnable[i].Checked=m.Enabled;
                    generalKey[i].Text=m.KeyName;
                    generalInterval[i].Value=m.IntervalMs;
                }
            }finally{loadingUi=false;}
            SetGeneralStatus("General: parado");
        }
        GeneralRequest GeneralRequest(bool requireEnable){
            GeneralSettings s=cfg.General;
            long expected=Interlocked.Read(ref generation);
            return new GeneralRequest(s,delegate{return operationCancelled||(requireEnable&&!AnyGeneralEnabled());},delegate{return Interlocked.Read(ref generation);},expected,CancellationToken.None,null,target,targetPid,null);
        }
        bool StartGeneral(){if(automationSupervisor.BlocksNonHealStarts&&!resumeTransition){SetGeneralStatus("General: início bloqueado durante Pause/Fault");return false;}
            if(generalRunning||generalController.IsRunning)return true;
            if(!SyncGeneral())return false;
            if(!AnyGeneralEnabled()){SetGeneralStatus("General: parado — nenhum macro habilitado");return false;}
            uint attachedPid=0;if(target!=IntPtr.Zero&&Native.IsWindow(target))Native.GetWindowThreadProcessId(target,out attachedPid);if(target==IntPtr.Zero||!Native.IsWindow(target)||attachedPid==0||(targetPid!=0&&attachedPid!=targetPid)){SetGeneralEnableAll(false);SetGeneralStatus("General: parado — anexe um cliente válido antes de iniciar");Log("General recusado: cliente anexado válido obrigatório.");return false;}
            GlobalHotkeyBinding[] globals={cfg.GlobalHotkeys.StopAll,cfg.GlobalHotkeys.PauseExceptHeal,cfg.GlobalHotkeys.PushLoot};for(int i=0;i<cfg.General.Macros.Length;i++)if(cfg.General.Macros[i].Enabled&&GlobalHotkeyConflict.Conflicts(cfg.General.Macros[i].KeyVk,GlobalHotkeyModifiers.None,globals)){SetGeneralStatus("General: tecla reservada por hotkey global");return false;}SetFishingEnable(false);StopFishing(true,"General iniciado");
            SetSlimeEnable(false);StopSlime("General iniciado");
            SetMonkEnable(false);StopMonk("General iniciado");
            StopTrainer("General iniciado");
            operationCancelled=false;
            if(!generalStatusSubscribed){generalController.StatusChanged+=GeneralStatusChanged;generalStatusSubscribed=true;}
            string error;
            if(!generalController.Start(GeneralRequest(true),delegate(long op){Interlocked.Exchange(ref generalOperation,op);},out error)){
                SetGeneralStatus("General: parado — início recusado: "+error);
                Log("General recusado: "+error);
                return false;
            }
            generalRunning=true;
            SetGeneralStatus("General: executando");
            Log("Macros gerais iniciados; envio DOWN+UP ao cliente anexado via PostMessage.");
            return true;
        }
        bool StopGeneral(string why){
            bool ok=generalController.Stop();
            if(ok){generalRunning=false;Interlocked.Exchange(ref generalOperation,0);}
            if(generalStatus!=null)generalStatus.Text=ok?"General: parado — "+why:"General: CRÍTICA — worker/cleanup General pendente; STOP ALL tentará novamente";
            return ok;
        }
        void GeneralStatusChanged(GeneralStatus value){
            Ui(delegate{
                if(value.OperationId!=Interlocked.Read(ref generalOperation)||(value.Generation!=0&&value.Generation!=Interlocked.Read(ref generation)))return;
                generalRunning=value.Running;
                if(!value.Running){
                    Interlocked.CompareExchange(ref generalOperation,0,value.OperationId);
                }
                SetGeneralStatus("General: "+(value.Running?"executando":"parado")+" — "+value.Message);
            });
        }
        Button TrainerButton(string text){Button b=new ClassicButton();b.Text=text;b.Dock=DockStyle.Fill;b.Margin=new Padding(2);return b;}
        void BuildTrainerSlime(TabPage page){TableLayoutPanel g=Grid(3,6);g.Dock=DockStyle.Fill;g.Padding=new Padding(6,6,6,6);g.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,56));g.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,130));g.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));for(int i=0;i<5;i++)g.RowStyles.Add(new RowStyle(SizeType.Absolute,32));g.RowStyles.Add(new RowStyle(SizeType.Percent,100));slimeEnable=new CheckBox();slimeEnable.Text="Ativar Slime";slimeEnable.Font=new Font(Font,FontStyle.Bold);slimeEnable.CheckedChanged+=delegate{if(loadingUi)return;slimeEnabled=slimeEnable.Checked;if(slimeEnabled)StartSlime(false);else StopSlime("Slime desativado");};g.Controls.Add(slimeEnable,0,0);g.SetColumnSpan(slimeEnable,3);Label m=new Label();m.Text="Mãe";m.TextAlign=ContentAlignment.MiddleLeft;m.Dock=DockStyle.Fill;shellTooltip.SetToolTip(m,"Slime mãe");Button mb=TrainerButton("Selecionar mãe");mb.Click+=delegate{SelectTrainerPoint(2);};shellTooltip.SetToolTip(mb,"Selecionar ponto da Slime mãe");slimeMotherState=new Label();slimeMotherState.Dock=DockStyle.Fill;slimeMotherState.TextAlign=ContentAlignment.MiddleLeft;slimeMotherState.AutoEllipsis=true;shellTooltip.SetToolTip(slimeMotherState,"Ponto da Slime mãe");g.Controls.Add(m,0,1);g.Controls.Add(mb,1,1);g.Controls.Add(slimeMotherState,2,1);Label a=new Label();a.Text="Ataque";a.TextAlign=ContentAlignment.MiddleLeft;a.Dock=DockStyle.Fill;shellTooltip.SetToolTip(a,"Ponto de ataque");Button ab=TrainerButton("Selecionar ataque");ab.Click+=delegate{SelectTrainerPoint(3);};shellTooltip.SetToolTip(ab,"Selecionar ponto de ataque");slimeAttackState=new Label();slimeAttackState.Dock=DockStyle.Fill;slimeAttackState.TextAlign=ContentAlignment.MiddleLeft;slimeAttackState.AutoEllipsis=true;shellTooltip.SetToolTip(slimeAttackState,"Ponto de ataque");g.Controls.Add(a,0,2);g.Controls.Add(ab,1,2);g.Controls.Add(slimeAttackState,2,2);Label bn=new Label();bn.Text="Botão";bn.Dock=DockStyle.Fill;bn.TextAlign=ContentAlignment.MiddleLeft;shellTooltip.SetToolTip(bn,"Botão do mouse / intervalo");slimeButton=new ComboBox();slimeButton.DropDownStyle=ComboBoxStyle.DropDownList;slimeButton.Items.Add("Esquerdo");slimeButton.Items.Add("Direito");slimeButton.SelectedIndex=1;slimeButton.SelectedIndexChanged+=TrainerChanged;Cell(slimeButton,g,1,3);slimeInterval=new NumericUpDown();slimeInterval.Minimum=300;slimeInterval.Maximum=10000;slimeInterval.Value=1000;slimeInterval.Increment=100;slimeInterval.ValueChanged+=TrainerChanged;Cell(slimeInterval,g,2,3);g.Controls.Add(bn,0,3);slimeTest=TrainerButton("Testar clique");slimeTest.Click+=delegate{StartSlime(true);};shellTooltip.SetToolTip(slimeTest,"Executa 1 clique de teste no ponto de ataque");g.Controls.Add(slimeTest,0,4);g.SetColumnSpan(slimeTest,3);slimeStatus=InfoLabel();slimeStatus.Text="Status: parado — zona proibida 24 px";slimeStatus.TextAlign=ContentAlignment.TopLeft;slimeStatus.Padding=new Padding(8);g.Controls.Add(slimeStatus,0,5);g.SetColumnSpan(slimeStatus,3);page.Controls.Add(g);slimeController.StatusChanged+=SlimeStatusChanged;}
        void AddAmmoConfirm(TabPage page){ammoConfirmEnter=new CheckBox();ammoConfirmEnter.Text="Confirmar quantidade com Enter";ammoConfirmEnter.Checked=false;ammoConfirmEnter.Height=24;ammoConfirmEnter.Dock=DockStyle.Bottom;ammoConfirmEnter.CheckedChanged+=TrainerChanged;page.Controls.Add(ammoConfirmEnter);ammoConfirmEnter.BringToFront();}

        void BuildTrainerMonk(TabPage page){TableLayoutPanel g=Grid(3,7);g.Dock=DockStyle.Fill;g.Padding=new Padding(6,6,6,6);g.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,56));g.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,130));g.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));for(int i=0;i<6;i++)g.RowStyles.Add(new RowStyle(SizeType.Absolute,32));g.RowStyles.Add(new RowStyle(SizeType.Percent,100));monkEnable=new CheckBox();monkEnable.Text="Ativar Monk";monkEnable.Font=new Font(Font,FontStyle.Bold);monkEnable.CheckedChanged+=delegate{if(loadingUi)return;monkEnabled=monkEnable.Checked;if(monkEnabled)StartMonk();else StopMonk("Monk desativado");};g.Controls.Add(monkEnable,0,0);g.SetColumnSpan(monkEnable,3);Label alvo=new Label();alvo.Text="Alvo";alvo.Dock=DockStyle.Fill;alvo.TextAlign=ContentAlignment.MiddleLeft;Button capture=TrainerButton("Capturar alvo");capture.Click+=delegate{CaptureMonkTarget();};shellTooltip.SetToolTip(capture,"Capturar linha do alvo na Battle List");monkCalibrationState=new Label();monkCalibrationState.Dock=DockStyle.Fill;monkCalibrationState.TextAlign=ContentAlignment.MiddleLeft;monkCalibrationState.AutoEllipsis=true;shellTooltip.SetToolTip(monkCalibrationState,"Alvo calibrado");g.Controls.Add(alvo,0,1);g.Controls.Add(capture,1,1);g.Controls.Add(monkCalibrationState,2,1);Label rowName=new Label();rowName.Text="Linha";rowName.Dock=DockStyle.Fill;rowName.TextAlign=ContentAlignment.MiddleLeft;shellTooltip.SetToolTip(rowName,"Linha do alvo (1 = primeira)");monkTargetRow=new NumericUpDown();monkTargetRow.Minimum=1;monkTargetRow.Maximum=64;monkTargetRow.Value=1;monkTargetRow.ValueChanged+=TrainerChanged;Cell(monkTargetRow,g,1,2);Label rowNote=new Label();rowNote.Text="1 = primeira linha";rowNote.Dock=DockStyle.Fill;rowNote.TextAlign=ContentAlignment.MiddleLeft;rowNote.AutoEllipsis=true;shellTooltip.SetToolTip(rowNote,"1 = primeira linha; busca em todas as linhas");g.Controls.Add(rowName,0,2);g.Controls.Add(rowNote,2,2);Label nameLabel=new Label();nameLabel.Text="Nome";nameLabel.Dock=DockStyle.Fill;nameLabel.TextAlign=ContentAlignment.MiddleLeft;shellTooltip.SetToolTip(nameLabel,"Nome do alvo (etiqueta)");monkTargetName=new TextBox();monkTargetName.TextChanged+=TrainerChanged;Cell(monkTargetName,g,1,3);Label nameNote=new Label();nameNote.Text="somente exibição";nameNote.Dock=DockStyle.Fill;nameNote.TextAlign=ContentAlignment.MiddleLeft;nameNote.AutoEllipsis=true;shellTooltip.SetToolTip(nameNote,"somente exibição/persistência; não usada no matching");g.Controls.Add(nameLabel,0,3);g.Controls.Add(nameNote,2,3);Label stop=new Label();stop.Text="Stop HP";stop.Dock=DockStyle.Fill;stop.TextAlign=ContentAlignment.MiddleLeft;shellTooltip.SetToolTip(stop,"Stop HP %");monkStopHp=new NumericUpDown();monkStopHp.Minimum=0;monkStopHp.Maximum=95;monkStopHp.Value=30;monkStopHp.ValueChanged+=TrainerChanged;Cell(monkStopHp,g,1,4);Label gap=new Label();gap.Text="gap mín. 5%";gap.Dock=DockStyle.Fill;gap.TextAlign=ContentAlignment.MiddleLeft;gap.AutoEllipsis=true;shellTooltip.SetToolTip(gap,"Retomar exige gap mínimo de 5%");g.Controls.Add(stop,0,4);g.Controls.Add(gap,2,4);Label resume=new Label();resume.Text="Retomar";resume.Dock=DockStyle.Fill;resume.TextAlign=ContentAlignment.MiddleLeft;shellTooltip.SetToolTip(resume,"Retomar HP %");monkResumeHp=new NumericUpDown();monkResumeHp.Minimum=5;monkResumeHp.Maximum=100;monkResumeHp.Value=80;monkResumeHp.ValueChanged+=TrainerChanged;Cell(monkResumeHp,g,1,5);g.Controls.Add(resume,0,5);monkStatus=InfoLabel();monkStatus.Padding=new Padding(8);monkStatus.TextAlign=ContentAlignment.TopLeft;monkStatus.Text="Status: parado — alvo buscado em todas as linhas; identidade obrigatória";g.Controls.Add(monkStatus,0,6);g.SetColumnSpan(monkStatus,3);page.Controls.Add(g);}
        void BuildTrainerAmmo(TabPage page){TableLayoutPanel g=Grid(3,5);g.Dock=DockStyle.Fill;g.Padding=new Padding(6,6,6,6);g.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,56));g.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,130));g.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));for(int i=0;i<4;i++)g.RowStyles.Add(new RowStyle(SizeType.Absolute,32));g.RowStyles.Add(new RowStyle(SizeType.Percent,100));Label s=new Label();s.Text="Origem";s.Dock=DockStyle.Fill;s.TextAlign=ContentAlignment.MiddleLeft;shellTooltip.SetToolTip(s,"Origem da munição");Button sb=TrainerButton("Selecionar origem");sb.Click+=delegate{SelectTrainerPoint(0);};shellTooltip.SetToolTip(sb,"Selecionar origem da munição");ammoSourceState=new Label();ammoSourceState.Dock=DockStyle.Fill;ammoSourceState.TextAlign=ContentAlignment.MiddleLeft;ammoSourceState.AutoEllipsis=true;shellTooltip.SetToolTip(ammoSourceState,"Origem da munição");g.Controls.Add(s,0,0);g.Controls.Add(sb,1,0);g.Controls.Add(ammoSourceState,2,0);Label d=new Label();d.Text="Slot";d.Dock=DockStyle.Fill;d.TextAlign=ContentAlignment.MiddleLeft;shellTooltip.SetToolTip(d,"Slot de destino");Button db=TrainerButton("Selecionar slot");db.Click+=delegate{SelectTrainerPoint(1);};shellTooltip.SetToolTip(db,"Selecionar slot de destino");ammoDestinationState=new Label();ammoDestinationState.Dock=DockStyle.Fill;ammoDestinationState.TextAlign=ContentAlignment.MiddleLeft;ammoDestinationState.AutoEllipsis=true;shellTooltip.SetToolTip(ammoDestinationState,"Slot de destino");g.Controls.Add(d,0,1);g.Controls.Add(db,1,1);g.Controls.Add(ammoDestinationState,2,1);Label holdName=new Label();holdName.Text="Hold";holdName.Dock=DockStyle.Fill;holdName.TextAlign=ContentAlignment.MiddleLeft;shellTooltip.SetToolTip(holdName,"Hold do mouse (ms)");ammoHold=new NumericUpDown();ammoHold.Minimum=100;ammoHold.Maximum=1000;ammoHold.Value=250;ammoHold.ValueChanged+=TrainerChanged;Cell(ammoHold,g,1,2);g.Controls.Add(holdName,0,2);Label range=new Label();range.Text="100–1000 ms";range.Dock=DockStyle.Fill;range.TextAlign=ContentAlignment.MiddleLeft;range.AutoEllipsis=true;shellTooltip.SetToolTip(range,"100–1000 ms; padrão 250");g.Controls.Add(range,2,2);ammoTest=TrainerButton("Testar drag");ammoTest.Click+=delegate{TestAmmoDrag();};shellTooltip.SetToolTip(ammoTest,"Executa exatamente 1 drag real de munição");ammoStop=TrainerButton("Parar");ammoStop.Click+=delegate{StopTrainer("parado pelo usuário");};g.Controls.Add(ammoTest,0,3);g.Controls.Add(ammoStop,1,3);Label warning=new Label();warning.Text="Confirmação antes do input";warning.ForeColor=Color.DarkRed;warning.Dock=DockStyle.Fill;warning.TextAlign=ContentAlignment.MiddleLeft;warning.AutoEllipsis=true;shellTooltip.SetToolTip(warning,"Confirmação obrigatória antes de enviar input");g.Controls.Add(warning,2,3);ammoStatus=InfoLabel();ammoStatus.Text="Status: parado — nenhum input enviado";ammoStatus.Padding=new Padding(8);ammoStatus.TextAlign=ContentAlignment.TopLeft;g.Controls.Add(ammoStatus,0,4);g.SetColumnSpan(ammoStatus,3);page.Controls.Add(g);}
        void AddFishingNumberRow(TableLayoutPanel grid,int row,string title,int min,int max,int value,out NumericUpDown number){Label name=new Label();name.Text=title;name.AutoEllipsis=true;name.Dock=DockStyle.Fill;name.TextAlign=ContentAlignment.MiddleLeft;grid.Controls.Add(name,0,row);number=new NumericUpDown();number.Minimum=min;number.Maximum=max;number.Value=value;number.ValueChanged+=FishingChanged;number.MaximumSize=new Size(150,0);Cell(number,grid,1,row);shellTooltip.SetToolTip(name,title);}
        Label InfoLabel(){Label x=new Label();x.Dock=DockStyle.Fill;x.BorderStyle=BorderStyle.FixedSingle;x.Padding=new Padding(6,0,6,0);x.TextAlign=ContentAlignment.MiddleLeft;x.AutoEllipsis=true;return x;}
        void AddFishingPointRow(TableLayoutPanel grid,int row,string title,bool rod,out Button choose){Label name=new Label();name.Text=title;name.Dock=DockStyle.Fill;name.TextAlign=ContentAlignment.MiddleLeft;grid.Controls.Add(name,0,row);choose=new ClassicButton();choose.Text=rod?"Selecionar ponto":"Selecionar área";choose.Dock=DockStyle.Fill;choose.Margin=new Padding(2);choose.Click+=delegate{SelectFishingPoint(rod);};grid.Controls.Add(choose,1,row);shellTooltip.SetToolTip(choose,"Selecionar novamente");}
        TableLayoutPanel Grid(int columns,int rows){TableLayoutPanel g=new TableLayoutPanel();g.ColumnCount=columns;g.RowCount=rows;g.Margin=Padding.Empty;g.GrowStyle=TableLayoutPanelGrowStyle.FixedSize;return g;}
        void AddBarRow(TableLayoutPanel grid,int row,string name,bool life,out Label state){Label title=new Label();title.Text=name;title.Dock=DockStyle.Fill;title.TextAlign=ContentAlignment.MiddleLeft;grid.Controls.Add(title,0,row);state=new Label();state.Dock=DockStyle.Fill;state.TextAlign=ContentAlignment.MiddleLeft;state.AutoEllipsis=true;grid.Controls.Add(state,1,row);grid.SetColumnSpan(state,2);}
        void AddRule(TableLayoutPanel p,int i,int row) { Rule r=currentProfile.Rules[i];Label priority=new Label();priority.Text=(i+1)+"";priority.TextAlign=ContentAlignment.MiddleCenter;priority.ForeColor=Color.FromArgb(242,235,216);Cell(priority,p,0,row);active[i]=new CheckBox();active[i].Text="";active[i].AccessibleName="Ativar cura "+(i+1);active[i].Checked=r.Active;Cell(active[i],p,1,row);keys[i]=new TextBox();keys[i].ReadOnly=true;keys[i].Text=KeyText(r);keys[i].KeyDown+=HotkeyDown;keys[i].Tag=i;Cell(keys[i],p,2,row);threshold[i]=new NumericUpDown();threshold[i].Minimum=0;threshold[i].Maximum=100;threshold[i].Value=r.HpThresholdPercent;Cell(threshold[i],p,3,row);manaMode[i]=new ComboBox();manaMode[i].DropDownStyle=ComboBoxStyle.DropDownList;manaMode[i].Items.Add("Sem limite");manaMode[i].Items.Add("%");manaMode[i].Items.Add("Pontos");manaMode[i].SelectedIndex=(int)r.ManaMode;Cell(manaMode[i],p,4,row);minimumMana[i]=new NumericUpDown();minimumMana[i].Minimum=0;minimumMana[i].Maximum=r.ManaMode==ManaMode.Absolute?100000:100;minimumMana[i].Value=r.MinimumMana;minimumMana[i].Enabled=r.ManaMode!=ManaMode.None;Cell(minimumMana[i],p,5,row);shellTooltip.SetToolTip(manaMode[i],"Modo da condição Mana ≥");shellTooltip.SetToolTip(minimumMana[i],"Valor mínimo: Mana ≥ valor");cooldown[i]=new NumericUpDown();cooldown[i].Minimum=100;cooldown[i].Maximum=60000;cooldown[i].Value=r.Cooldown;Cell(cooldown[i],p,6,row);last[i]=new Label();last[i].Text="aguardando";last[i].AutoEllipsis=true;last[i].TextAlign=ContentAlignment.MiddleLeft;Cell(last[i],p,7,row);active[i].CheckedChanged+=RuleChanged;manaMode[i].SelectedIndexChanged+=RuleChanged;minimumMana[i].ValueChanged+=RuleChanged;threshold[i].ValueChanged+=RuleChanged;cooldown[i].ValueChanged+=RuleChanged; }
        void Cell(Control c,TableLayoutPanel grid,int col,int row){c.Dock=DockStyle.Fill;c.Margin=new Padding(2);grid.Controls.Add(c,col,row);}
        void HotkeyDown(object s,KeyEventArgs e) { int i=(int)((Control)s).Tag;if(e.KeyCode==Keys.ControlKey||e.KeyCode==Keys.ShiftKey||e.KeyCode==Keys.Menu)return;int packed=(int)e.KeyCode|(e.Control?(int)Keys.Control:0)|(e.Alt?(int)Keys.Alt:0)|(e.Shift?(int)Keys.Shift:0);GlobalHotkeyBinding[] globals={cfg.GlobalHotkeys.StopAll,cfg.GlobalHotkeys.PauseExceptHeal,cfg.GlobalHotkeys.PushLoot};for(int n=0;n<globals.Length;n++)if(GlobalHotkeyConflict.ConflictsWithHeal(packed,globals[n])){Log("Heal recusada: chord reservada pela hotkey global "+GlobalHotkeyManager.Format(globals[n])+".");e.SuppressKeyPress=true;return;}currentProfile.Rules[i].Key=packed;keys[i].Text=KeyText(currentProfile.Rules[i]);RuleChanged(s,EventArgs.Empty);e.SuppressKeyPress=true; }
        string KeyText(Rule r){Keys k=(Keys)r.Key;string x="";if((k&Keys.Control)!=0)x+="Ctrl+";if((k&Keys.Alt)!=0)x+="Alt+";if((k&Keys.Shift)!=0)x+="Shift+";return x+(k&Keys.KeyCode).ToString();}
        void RuleChanged(object sender,EventArgs e){if(loadingUi||!profileActive)return;for(int i=0;i<3;i++)if(manaMode[i]!=null){ManaMode mode=(ManaMode)manaMode[i].SelectedIndex;minimumMana[i].Enabled=mode!=ManaMode.None;minimumMana[i].Maximum=mode==ManaMode.Absolute?100000:100;}SyncRules();string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar alteração do perfil: "+ShortError(error));RevalidateRuntimeHotkeys();ReconcileHealState();}
        void PickWindow() { ContextMenu cm=new ContextMenu(); int count=0; Native.EnumWindows(delegate(IntPtr h,IntPtr z){if(h!=Handle&&Native.IsWindowVisible(h)&&!Native.IsIconic(h)){string t=Native.Title(h);if(t.IndexOf("DeusOld",StringComparison.OrdinalIgnoreCase)>=0){MenuItem x=new MenuItem(t+" [0x"+h.ToInt64().ToString("X")+"]");x.Tag=h;x.Click+=delegate(object s,EventArgs e){Attach((IntPtr)((MenuItem)s).Tag);};cm.MenuItems.Add(x);count++;}}return true;},IntPtr.Zero);if(count==0)Log("Seleção: nenhuma janela DeusOld visível encontrada.");else cm.Show(this,new Point(12,75)); }
        class ComboTagItem {
            public string Text;
            public object Tag;
            public ComboTagItem(string text,object tag){Text=text;Tag=tag;}
            public override string ToString(){return Text;}
        }
        void PopulateAttachCombo(){
            if(attachCombo==null)return;
            suppressAttachCombo=true;
            try{
                attachCombo.Items.Clear();
                attachCombo.Items.Add(new ComboTagItem("— selecionar janela —",null));
                Native.EnumWindows(delegate(IntPtr h,IntPtr z){
                    if(h!=Handle&&Native.IsWindowVisible(h)&&!Native.IsIconic(h)){
                        string t=Native.Title(h);
                        if(t.IndexOf("DeusOld",StringComparison.OrdinalIgnoreCase)>=0)attachCombo.Items.Add(new ComboTagItem(t+" [0x"+h.ToInt64().ToString("X")+"]",h));
                    }
                    return true;
                },IntPtr.Zero);
                if(target!=IntPtr.Zero){
                    for(int i=1;i<attachCombo.Items.Count;i++){
                        object tag=((ComboTagItem)attachCombo.Items[i]).Tag;
                        if(tag!=null&&tag is IntPtr&&(IntPtr)tag==target){attachCombo.SelectedIndex=i;return;}
                    }
                }
                attachCombo.SelectedIndex=0;
            }finally{suppressAttachCombo=false;}
        }
        void AttachComboChanged(object sender,EventArgs e){
            if(suppressAttachCombo||attachCombo.SelectedIndex<=0)return;
            object tag=((ComboTagItem)attachCombo.Items[attachCombo.SelectedIndex]).Tag;
            if(tag==null||!(tag is IntPtr)||(IntPtr)tag==IntPtr.Zero)return;
            if(!Attach((IntPtr)tag))PopulateAttachCombo();
        }
        void PopulateProfileCombo(){
            if(profileCombo==null)return;
            suppressProfileCombo=true;
            try{
                profileCombo.Items.Clear();
                if(cfg!=null&&cfg.Profiles!=null){
                    for(int i=0;i<cfg.Profiles.Count;i++){
                        Profile p=cfg.Profiles[i];
                        if(p==null)continue;
                        string name=p.Name;
                        if(string.IsNullOrEmpty(name))name="Default";
                        profileCombo.Items.Add(name);
                    }
                }
                if(currentProfile!=null){
                    for(int i=0;i<profileCombo.Items.Count;i++){
                        string item=profileCombo.Items[i] as string;
                        if(item!=null&&string.Equals(item,currentProfile.Name,StringComparison.OrdinalIgnoreCase)){profileCombo.SelectedIndex=i;return;}
                    }
                }
                if(profileCombo.Items.Count>0)profileCombo.SelectedIndex=0;
            }finally{suppressProfileCombo=false;}
        }
        void ProfileComboChanged(object sender,EventArgs e){
            if(suppressProfileCombo||profileCombo==null)return;
            if(profileCombo.SelectedIndex<0)return;
            string selectedName=profileCombo.SelectedItem as string;
            if(string.IsNullOrEmpty(selectedName))return;
            if(currentProfile!=null&&string.Equals(selectedName,currentProfile.Name,StringComparison.OrdinalIgnoreCase))return;
            SwitchProfile(selectedName);
        }
        void SwitchProfile(string name){
            if(cfg==null)return;
            bool created;Profile targetProfile=cfg.GetOrCreateProfile(name,out created);
            if(currentProfile!=null&&string.Equals(targetProfile.Name,currentProfile.Name,StringComparison.OrdinalIgnoreCase)){UpdateLastObservedTitle();Log("Perfil trocado para "+targetProfile.Name+" (no-op: mesmo perfil).");RefreshUi();return;}
            string conflict;if(!ValidateBindingsForProfile(targetProfile,out conflict)){UpdateLastObservedTitle();Log("Troca de perfil abortada: conflito de hotkey "+conflict+". Perfil e intent Heal anteriores preservados.");RefreshUi();return;}
            bool healIntent=masterEnabled;Profile oldProfile=currentProfile;
            StopBarRefresh();
            bool spellsStopped=StopSpellsOwned("troca de perfil");SetFishingEnable(false);SetSlimeEnable(false);SetMonkEnable(false);SetGeneralEnableAll(false);
            bool pushStopped=StopPushLoot("troca de perfil"),moveStopped=StopMove("troca de perfil"),walkStopped=StopWalk("troca de perfil"),fishingStopped=StopFishing(true,"troca de perfil"),slimeStopped=StopSlime("troca de perfil"),monkStopped=StopMonk("troca de perfil"),trainerStopped=StopTrainer("troca de perfil"),generalStopped=StopGeneral("troca de perfil");
            if(!pushStopped||!fishingStopped||!moveStopped||!walkStopped||!slimeStopped||!monkStopped||!trainerStopped||!generalStopped||!spellsStopped){currentProfile=oldProfile;SetMasterIntent(healIntent);ReconcileHealState();if(!healIntent)StartBarRefresh();Log("CRÍTICA: troca de perfil abortada; cleanup não confirmado. Perfil e Heal anteriores restaurados.");RefreshUi();return;}
            if(activeOverlay!=null&&!activeOverlay.IsDisposed)activeOverlay.Close();if(activePointOverlay!=null&&!activePointOverlay.IsDisposed)activePointOverlay.Close();
            Interlocked.Increment(ref generation);
            currentProfile=targetProfile;
            ResetProfileState();
            LoadProfileUi();
            SetMasterIntent(healIntent);
            string saveError;if(!Store.Save(cfg,out saveError))Log("Perfil trocado; persistência falhou: "+saveError);
            ReconcileHealState();
            if(!running)StartBarRefresh();
            UpdateLastObservedTitle();
            Log("Perfil trocado para "+targetProfile.Name+".");
            RefreshUi();
        }
        bool Attach(IntPtr h) {
            uint pid;Rectangle client;if(!Valid(h,out pid)||!Native.Client(h,out client)){Log("Seleção recusada: HWND/cliente inválido, oculto ou minimizado.");return false;}
            if(h==target&&pid==targetPid){Log("Attach: mesmo HWND/PID; no-op confirmado.");return true;}
            string title=Native.Title(h);if(title.IndexOf("DeusOld",StringComparison.OrdinalIgnoreCase)<0){Log("Seleção recusada: título não é DeusOld.");return false;}
            string name=ProfileNames.FromTitle(title);if(name==null)name="Default";Profile prospective=cfg.FindProfile(name);string conflict;if(!ValidateBindingsForProfile(prospective,out conflict)){Log("Attach abortado: conflito de hotkey "+conflict+". Alvo e intent Heal preservados.");return false;}
            bool healIntent=masterEnabled;IntPtr oldTarget=target;uint oldPid=targetPid;Profile oldProfile=currentProfile;bool oldProfileActive=profileActive;string oldTitle=cfg.TargetTitle;uint oldCfgPid=cfg.TargetPid;
            StopBarRefresh();bool spellsStopped=StopSpellsOwned("transição two-phase de alvo");SetFishingEnable(false);SetSlimeEnable(false);SetMonkEnable(false);SetGeneralEnableAll(false);
            bool pushStopped=StopPushLoot("troca de alvo/perfil"),moveStopped=StopMove("troca de alvo/perfil"),walkStopped=StopWalk("troca de alvo/perfil"),fishingStopped=StopFishing(true,"troca de alvo/perfil"),slimeStopped=StopSlime("troca de alvo/perfil"),monkStopped=StopMonk("troca de alvo/perfil"),trainerStopped=StopTrainer("troca de alvo/perfil"),generalStopped=StopGeneral("troca de alvo/perfil");
            if(!pushStopped||!fishingStopped||!moveStopped||!walkStopped||!slimeStopped||!monkStopped||!trainerStopped||!generalStopped||!spellsStopped){target=oldTarget;targetPid=oldPid;currentProfile=oldProfile;profileActive=oldProfileActive;cfg.TargetTitle=oldTitle;cfg.TargetPid=oldCfgPid;SetMasterIntent(healIntent);ReconcileHealState();if(!healIntent)StartBarRefresh();Log("CRÍTICA: attach abortado; cleanup não confirmado. Alvo/Heal anteriores restaurados.");RefreshUi();return false;}
            if(activeOverlay!=null&&!activeOverlay.IsDisposed)activeOverlay.Close();if(activePointOverlay!=null&&!activePointOverlay.IsDisposed)activePointOverlay.Close();
            bool created;Profile committed=cfg.GetOrCreateProfile(name,out created);Interlocked.Increment(ref generation);target=h;targetPid=pid;cfg.TargetTitle=title;cfg.TargetPid=pid;currentProfile=committed;profileActive=true;lastObservedTitle=title;StartProfileWatch();ResetProfileState();hpState.Text="";mpState.Text="";LoadProfileUi();SetMasterIntent(healIntent);string saveError;if(!Store.Save(cfg,out saveError))Log("Attach aplicado; persistência falhou: "+saveError);ReconcileHealState();if(!running)StartBarRefresh();Log("Attach two-phase concluído: "+name+(created?" criado.":" carregado.")+(healIntent?" Heal reconciliado.":" Heal off."));RefreshUi();return true;
        }
        // ---- Exclusão de perfil (botão ✕ na faixa operacional) ----
        void ProfileDeleteClicked(object sender,EventArgs e){
            if(cfg==null||cfg.Profiles==null)return;
            if(cfg.Profiles.Count<=1){Log("Não é possível remover o único perfil.");return;}
            if(currentProfile==null)return;
            string name=currentProfile.Name;
            if(string.IsNullOrEmpty(name))return;
            if(MessageBox.Show(this,"Excluir o perfil \""+name+"\"?","Excluir perfil",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            DeleteProfile(name);
        }
        // Núcleo da exclusão: mesma sequência de segurança do SwitchProfile/Attach
        // (cleanup confirmado antes de remover). Nunca remove o único perfil e
        // preserva o intent Heal em todos os caminhos de erro.
        void DeleteProfile(string name){
            if(cfg==null||cfg.Profiles==null)return;
            if(cfg.Profiles.Count<=1){Log("Não é possível remover o único perfil.");return;}
            if(cfg.FindProfile(name)==null){Log("Perfil não encontrado: "+name);return;}
            bool wasActive=currentProfile!=null&&string.Equals(currentProfile.Name,name,StringComparison.OrdinalIgnoreCase);
            bool healIntent=masterEnabled;
            StopBarRefresh();
            bool spellsStopped=StopSpellsOwned("exclusão de perfil");SetFishingEnable(false);SetSlimeEnable(false);SetMonkEnable(false);SetGeneralEnableAll(false);
            bool pushStopped=StopPushLoot("exclusão de perfil"),moveStopped=StopMove("exclusão de perfil"),walkStopped=StopWalk("exclusão de perfil"),fishingStopped=StopFishing(true,"exclusão de perfil"),slimeStopped=StopSlime("exclusão de perfil"),monkStopped=StopMonk("exclusão de perfil"),trainerStopped=StopTrainer("exclusão de perfil"),generalStopped=StopGeneral("exclusão de perfil");
            if(!pushStopped||!fishingStopped||!moveStopped||!walkStopped||!slimeStopped||!monkStopped||!trainerStopped||!generalStopped||!spellsStopped){SetMasterIntent(healIntent);ReconcileHealState();if(!healIntent)StartBarRefresh();Log("CRÍTICA: exclusão de perfil abortada; cleanup não confirmado. Perfil e Heal anteriores preservados.");RefreshUi();return;}
            if(activeOverlay!=null&&!activeOverlay.IsDisposed)activeOverlay.Close();if(activePointOverlay!=null&&!activePointOverlay.IsDisposed)activePointOverlay.Close();
            if(!cfg.RemoveProfile(name)){SetMasterIntent(healIntent);ReconcileHealState();if(!healIntent)StartBarRefresh();Log("Exclusão de perfil cancelada: perfil não encontrado ou não é possível remover o único perfil.");RefreshUi();return;}
            if(wasActive){
                Profile fallback=null;
                for(int i=0;i<cfg.Profiles.Count;i++)if(cfg.Profiles[i]!=null){fallback=cfg.Profiles[i];break;}
                if(fallback==null){bool createdDummy;fallback=cfg.GetOrCreateProfile("Default",out createdDummy);}
                SwitchProfile(fallback.Name);
            }
            string saveError;if(!Store.Save(cfg,out saveError))Log("Perfil excluído; persistência falhou: "+saveError);
            PopulateProfileCombo();
            RefreshUi();
            Log("Perfil excluído: "+name+".");
            ReconcileHealState();
        }
        // ---- Troca automática de perfil quando o personagem muda na mesma janela ----
        void StartProfileWatch(){
            StopProfileWatch();
            if(finalDisposeStarted||!profileActive||target==IntPtr.Zero)return;
            profileWatchTimer=new System.Threading.Timer(ProfileWatchTick,null,ProfileWatchPeriodMs,ProfileWatchPeriodMs);
        }
        void StopProfileWatch(){
            System.Threading.Timer old=profileWatchTimer;profileWatchTimer=null;
            if(old!=null){try{old.Dispose();}catch{}}
        }
        void UpdateLastObservedTitle(){
            if(target!=IntPtr.Zero&&Native.IsWindow(target))lastObservedTitle=Native.Title(target);
        }
        // Roda no ThreadPool; só lê o título (barato) e marshals a troca para a UI.
        void ProfileWatchTick(object state){
            if(finalDisposeStarted||!profileActive||target==IntPtr.Zero||!Native.IsWindow(target))return;
            string title=Native.Title(target);
            if(string.Equals(title,lastObservedTitle,StringComparison.Ordinal))return;
            lastObservedTitle=title;
            if(ProfileNames.FromTitle(title)==null)return;
            Ui(delegate{ProcessObservedTitle(title);});
        }
        // Processa um título observado (mesmo HWND). Troca via SwitchProfile quando
        // o personagem do título difere do perfil atual. Título sem personagem
        // (FromTitle null) ou mesmo personagem não disparam troca.
        internal void ProcessObservedTitle(string title){
            if(finalDisposeStarted||!profileActive||target==IntPtr.Zero)return;
            string newName=ProfileNames.FromTitle(title);
            if(newName==null)return;
            if(currentProfile!=null&&string.Equals(newName,currentProfile.Name,StringComparison.OrdinalIgnoreCase))return;
            Log("Personagem detectado: "+newName+" — perfil trocado.");
            SwitchProfile(newName);
        }
        void SetMasterIntent(bool value){masterEnabled=value;if(master!=null&&master.Checked!=value){loadingUi=true;try{master.Checked=value;}finally{loadingUi=false;}}SetRuleControlsEnabled(value);}
        void ResetProfileState(){for(int i=0;i<3;i++){currentProfile.Rules[i].Last=DateTime.MinValue;lastRuleReason[i]=null;lastRuleLogTicks[i]=0;sendFailureBackoffUntil[i]=0;if(last[i]!=null)last[i].Text="aguardando";}resizeRedetectAttempted.Clear();}
        void LoadProfileUi(){loadingUi=true;try{for(int i=0;i<3;i++){Rule r=currentProfile.Rules[i];active[i].Checked=r.Active;keys[i].Text=KeyText(r);threshold[i].Value=r.HpThresholdPercent;manaMode[i].SelectedIndex=(int)r.ManaMode;minimumMana[i].Maximum=r.ManaMode==ManaMode.Absolute?100000:100;minimumMana[i].Value=r.MinimumMana;minimumMana[i].Enabled=r.ManaMode!=ManaMode.None;cooldown[i].Value=r.Cooldown;last[i].Text="aguardando";}}finally{loadingUi=false;}LoadFishingUi();LoadTrainerUi();LoadToolsUi();RevalidateRuntimeHotkeys();ReconcileHealState();}
        int ActiveRuleCount(){int n=0;for(int i=0;i<3;i++)if(currentProfile.Rules[i].Active)n++;return n;}
        void SetRuleControlsEnabled(bool value){bool editable=currentProfile!=null;for(int i=0;i<3;i++){if(active[i]!=null)active[i].Enabled=editable;if(keys[i]!=null)keys[i].Enabled=editable;if(threshold[i]!=null)threshold[i].Enabled=editable;if(manaMode[i]!=null)manaMode[i].Enabled=editable;if(minimumMana[i]!=null)minimumMana[i].Enabled=editable&&manaMode[i].SelectedIndex!=(int)ManaMode.None;if(cooldown[i]!=null)cooldown[i].Enabled=editable;if(last[i]!=null)last[i].ForeColor=Color.FromArgb(242,235,216);}}
        void SetMaster(bool value){masterEnabled=value;if(master!=null&&master.Checked!=value)master.Checked=value;SetRuleControlsEnabled(value);if(!value&&running)Stop("Heal desmarcado");}
        void SetFishingEnable(bool value){if(value&&!editionGate.IsAllowed(LicenseModule.AutoFishing)){fishingEnabled=false;if(fishingStatus!=null)fishingStatus.Text="Status: "+EditionGate.BlockMessage;value=false;}else fishingEnabled=value;if(fishingEnable!=null&&fishingEnable.Checked!=value)fishingEnable.Checked=value;UpdateFishingControls();}
        void UpdateFishingControls(){bool starts=StartsAllowed(LicenseModule.AutoFishing);if(fishingEnable!=null){fishingEnable.Visible=false;fishingEnable.Enabled=starts;}if(fishingRodButton!=null)fishingRodButton.Enabled=starts;if(fishingWaterButton!=null)fishingWaterButton.Enabled=starts;if(fishingTest!=null)fishingTest.Visible=false;if(fishingStart!=null){fishingStart.Enabled=fishingController.IsRunning||starts&&profileActive;fishingStart.Text=fishingController.IsRunning?"Parar":"Pescar";ClassicToggleButton fishingToggle=fishingStart as ClassicToggleButton;if(fishingToggle!=null)fishingToggle.Pressed=fishingController.IsRunning;}if(!starts&&fishingStatus!=null)fishingStatus.Text="Status: Pausado";}
        void FishingChanged(object sender,EventArgs e){if(loadingUi||!profileActive)return;SyncFishing();string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar Auto Fishing: "+ShortError(error));UpdateFishingPointStates();UpdateFishingControls();}
        void SyncFishing(){if(currentProfile==null||fishingDelay==null)return;currentProfile.Fishing.RodToWaterDelayMs=(int)fishingDelay.Value;currentProfile.Fishing.CycleIntervalMs=(int)fishingInterval.Value;if(fishingCycleLimit!=null)currentProfile.Fishing.CycleLimit=(int)fishingCycleLimit.Value;}
        void LoadFishingUi(){if(fishingDelay==null)return;loadingUi=true;try{currentProfile.Fishing.Normalize();fishingDelay.Value=currentProfile.Fishing.RodToWaterDelayMs;fishingInterval.Value=currentProfile.Fishing.CycleIntervalMs;if(fishingCycleLimit!=null)fishingCycleLimit.Value=currentProfile.Fishing.CycleLimit;UpdateFishingPointStates();}finally{loadingUi=false;}UpdateFishingControls();}
        void UpdateFishingPointStates(){if(fishingRodButton==null||currentProfile==null)return;bool rod=currentProfile.Fishing.Rod!=null&&currentProfile.Fishing.Rod.Set,water=currentProfile.Fishing.WaterArea!=null&&currentProfile.Fishing.WaterArea.Set&&!currentProfile.Fishing.WaterArea.RequiresSelection;fishingRodButton.Text=rod?"SELECIONADO":"Selecionar ponto";fishingWaterButton.Text=water?"SELECIONADO":"Selecionar área";fishingRodButton.ForeColor=rod?Color.DarkGreen:Color.FromArgb(242,235,216);fishingWaterButton.ForeColor=water?Color.DarkGreen:Color.FromArgb(242,235,216);shellTooltip.SetToolTip(fishingRodButton,rod?FishingPointText(currentProfile.Fishing.Rod)+". Clique para selecionar novamente.":"Selecionar ponto");shellTooltip.SetToolTip(fishingWaterButton,water?FishingAreaText(currentProfile.Fishing.WaterArea)+". Clique para selecionar novamente.":"Selecionar área");}
        string FishingPointText(NormalizedClientPoint p){return p!=null&&p.Set?"definido: "+p.X.ToString("0.000")+", "+p.Y.ToString("0.000")+" (ref. "+p.ReferenceWidth+"x"+p.ReferenceHeight+")":"não selecionado";}
        string FishingAreaText(NormalizedClientRectangle a){if(a==null||(!a.Set&&!a.RequiresSelection))return "não selecionada";string box="x="+a.X.ToString("0.000")+", y="+a.Y.ToString("0.000")+", w="+a.W.ToString("0.000")+", h="+a.H.ToString("0.000")+" (ref. "+a.ReferenceWidth+"x"+a.ReferenceHeight+")";return a.RequiresSelection?"legado mínimo — selecione box real; "+box:"definida: "+box;}
        void TrainerChanged(object sender,EventArgs e){if(loadingUi||!profileActive||ammoHold==null)return;SyncTrainer();string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar Trainer: "+ShortError(error));}
        void LoadTrainerUi(){SetSlimeEnable(false);SetMonkEnable(false);if(ammoHold==null||currentProfile==null)return;loadingUi=true;try{currentProfile.Trainer.Normalize();ammoHold.Value=currentProfile.Trainer.AmmoHoldMilliseconds;if(ammoConfirmEnter!=null)ammoConfirmEnter.Checked=currentProfile.Trainer.AmmoConfirmQuantityWithEnter;if(slimeInterval!=null)slimeInterval.Value=currentProfile.Trainer.SlimeIntervalMs;if(slimeButton!=null)slimeButton.SelectedIndex=currentProfile.Trainer.SlimeMouseButton==InputMouseButton.Left?0:1;if(monkStopHp!=null)monkStopHp.Value=currentProfile.Trainer.MonkStopHp;if(monkResumeHp!=null)monkResumeHp.Value=currentProfile.Trainer.MonkResumeHp;if(monkTargetRow!=null)monkTargetRow.Value=currentProfile.Trainer.MonkCalibration!=null?currentProfile.Trainer.MonkCalibration.TargetRow:1;if(monkTargetName!=null)monkTargetName.Text=currentProfile.Trainer.MonkCalibration!=null?currentProfile.Trainer.MonkCalibration.TargetName:"";}finally{loadingUi=false;}UpdateTrainerUi();}
        void SyncTrainer(){if(currentProfile==null||ammoHold==null)return;currentProfile.Trainer.AmmoHoldMilliseconds=(int)ammoHold.Value;if(ammoConfirmEnter!=null)currentProfile.Trainer.AmmoConfirmQuantityWithEnter=ammoConfirmEnter.Checked;if(slimeInterval!=null)currentProfile.Trainer.SlimeIntervalMs=(int)slimeInterval.Value;if(slimeButton!=null)currentProfile.Trainer.SlimeMouseButton=slimeButton.SelectedIndex==0?InputMouseButton.Left:InputMouseButton.Right;if(monkStopHp!=null&&monkResumeHp!=null){int stop=(int)monkStopHp.Value,resume=(int)monkResumeHp.Value;if(resume-stop<5){if(ReferenceEquals(ActiveControl,monkStopHp))stop=Math.Max(0,resume-5);else resume=Math.Min(100,stop+5);loadingUi=true;try{monkStopHp.Value=stop;monkResumeHp.Value=resume;}finally{loadingUi=false;}}currentProfile.Trainer.MonkStopHp=stop;currentProfile.Trainer.MonkResumeHp=resume;}if(monkTargetRow!=null&&currentProfile.Trainer.MonkCalibration!=null)currentProfile.Trainer.MonkCalibration.TargetRow=(int)monkTargetRow.Value;if(monkTargetName!=null&&currentProfile.Trainer.MonkCalibration!=null)currentProfile.Trainer.MonkCalibration.TargetName=monkTargetName.Text.Trim();}
        void UpdateTrainerUi(){if(currentProfile==null)return;TrainerSettings t=currentProfile.Trainer;if(battleRegionState!=null){bool selected=t.BattleListRegion!=null&&t.BattleListRegion.Set&&!t.BattleListRegion.RequiresSelection;battleRegionState.Text=selected?"SELECIONADO":"";battleRegionState.ForeColor=selected?Color.FromArgb(143,209,127):Color.FromArgb(158,151,135);shellTooltip.SetToolTip(battleRegionState,selected?FishingAreaText(t.BattleListRegion):"Selecione a Battle List");}if(monkCalibrationState!=null)monkCalibrationState.Text=t.MonkCalibration!=null&&t.MonkCalibration.Set?"calibrado: "+t.MonkCalibration.ExpectedLabel+" na linha "+t.MonkCalibration.TargetRow+", confiança "+t.MonkCalibration.CalibrationConfidence+"%":"não calibrado";if(slimeMotherState!=null)slimeMotherState.Text=FishingPointText(t.MotherSlimePoint);if(slimeAttackState!=null)slimeAttackState.Text=FishingPointText(t.SlimeAttackPoint);if(ammoSourceState!=null)ammoSourceState.Text=FishingPointText(t.AmmoSource);if(ammoDestinationState!=null)ammoDestinationState.Text=FishingPointText(t.AmmoDestination);bool ammoIdle=!trainerRunning&&!trainerInput.IsRunning&&trainerInput.OperationId==0,startsAllowed=StartsAllowed(LicenseModule.Trainer);SetSelectionButtonsEnabled(contentPanels[3],startsAllowed);if(slimeEnable!=null)slimeEnable.Enabled=startsAllowed;if(monkEnable!=null)monkEnable.Enabled=startsAllowed;if(ammoTest!=null)ammoTest.Enabled=startsAllowed&&profileActive&&ammoIdle&&!slimeController.IsRunning&&!monkController.IsRunning;if(ammoStop!=null)ammoStop.Enabled=!ammoIdle;if(ammoConfirmEnter!=null)ammoConfirmEnter.Enabled=ammoIdle;if(ammoHold!=null)ammoHold.Enabled=ammoIdle;if(slimeTest!=null)slimeTest.Enabled=startsAllowed&&profileActive&&ammoIdle&&!slimeController.IsRunning&&!monkController.IsRunning;}
        bool TrainerClient(out Rectangle client){client=Rectangle.Empty;uint pid;return profileActive&&Valid(target,out pid)&&pid==targetPid&&Native.Client(target,out client);}
        bool PrepareTrainerSelection(string why){if(automationSupervisor.BlocksNonHealStarts&&!resumeTransition){SelectionBlockedStatus(null);return false;}SetMaster(false);SetFishingEnable(false);SetSlimeEnable(false);SetMonkEnable(false);StopFishing(true,why);StopSlime(why);StopMonk(why);if(running)Stop(why);StopTrainer(why);StopGeneral(why);operationCancelled=false;Interlocked.Increment(ref generation);return true;}
        void SelectionBlockedStatus(Label moduleStatus){const string message="Pausado — seleção bloqueada; Heal permanece ativo";if(status!=null)status.Text=message;if(moduleStatus!=null)moduleStatus.Text="Status: "+message;}
        void SelectTrainerRectangle(){string name="Battle List";if(!PrepareTrainerSelection("seleção Trainer: "+name))return;Rectangle client;if(!TrainerClient(out client)){Log("Trainer: seleção recusada; anexe um alvo visível e não minimizado.");return;}long expected=Interlocked.Read(ref generation);Log("Trainer: arraste "+name+" (mínimo 40x40); Esc/F12 cancela.");using(ClientSelectionOverlay overlay=new ClientSelectionOverlay(client,name,40,40,name+": arraste a área. Esc/F12 cancela.")){activeOverlay=overlay;DialogResult result=overlay.ShowDialog(this);activeOverlay=null;if(result!=DialogResult.OK||operationCancelled){Log("Trainer: seleção cancelada; valor anterior preservado.");return;}Rectangle now;if(expected!=Interlocked.Read(ref generation)||!TrainerClient(out now)||now!=client){Log("Trainer: seleção rejeitada porque alvo/cliente mudou.");return;}Rectangle r=overlay.Selected;currentProfile.Trainer.BattleListRegion=new NormalizedClientRectangle{Set=true,X=(float)r.X/client.Width,Y=(float)r.Y/client.Height,W=(float)r.Width/client.Width,H=(float)r.Height/client.Height,ReferenceWidth=client.Width,ReferenceHeight=client.Height};string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar Trainer: "+ShortError(error));else Log("Trainer: Battle List salva no perfil "+currentProfile.Name+".");UpdateTrainerUi();}}
        void SelectTrainerPoint(int kind){string name=kind==0?"origem da munição":kind==1?"slot da munição":kind==2?"Slime mãe":"ponto de ataque";if(!PrepareTrainerSelection("seleção Trainer: "+name))return;SetSlimeEnable(false);Rectangle client;if(!TrainerClient(out client)){Log("Trainer: seleção de ponto recusada; anexe um alvo visível e não minimizado.");return;}long expected=Interlocked.Read(ref generation);Log("Trainer: clique em "+name+"; Esc/F12 cancela.");using(PointSelectionOverlay overlay=new PointSelectionOverlay(client,name)){activePointOverlay=overlay;DialogResult result=overlay.ShowDialog(this);activePointOverlay=null;if(result!=DialogResult.OK||operationCancelled){Log("Trainer: seleção de ponto cancelada; valor anterior preservado.");return;}Rectangle now;if(expected!=Interlocked.Read(ref generation)||!TrainerClient(out now)||now!=client){Log("Trainer: ponto rejeitado porque alvo/cliente mudou.");return;}Point p=overlay.Selected;NormalizedClientPoint value=new NormalizedClientPoint{Set=true,X=client.Width<=1?0:(float)p.X/(client.Width-1),Y=client.Height<=1?0:(float)p.Y/(client.Height-1),ReferenceWidth=client.Width,ReferenceHeight=client.Height};if(kind==0)currentProfile.Trainer.AmmoSource=value;else if(kind==1)currentProfile.Trainer.AmmoDestination=value;else if(kind==2)currentProfile.Trainer.MotherSlimePoint=value;else currentProfile.Trainer.SlimeAttackPoint=value;string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar Trainer: "+ShortError(error));else Log("Trainer: "+name+" salvo no perfil "+currentProfile.Name+".");UpdateTrainerUi();}}        Rectangle TrainerPixels(NormalizedClientRectangle value,Size size){if(value==null||!value.Set)return Rectangle.Empty;int x=(int)Math.Round(value.X*size.Width),y=(int)Math.Round(value.Y*size.Height),w=(int)Math.Round(value.W*size.Width),h=(int)Math.Round(value.H*size.Height);return Rectangle.Intersect(new Rectangle(0,0,size.Width,size.Height),new Rectangle(x,y,w,h));}
        string CandidateSummary(string name,List<BattleListCandidate> list){Rectangle bounds=Rectangle.Empty;int confidence=0;for(int i=0;i<list.Count;i++){bounds=bounds.IsEmpty?list[i].Bounds:Rectangle.Union(bounds,list[i].Bounds);confidence+=list[i].Confidence;}return name+"="+list.Count+", bounds="+(bounds.IsEmpty?"vazio":bounds.X+","+bounds.Y+" "+bounds.Width+"x"+bounds.Height)+", confiança="+(list.Count==0?0:confidence/list.Count)+"%";}

        void SetSlimeEnable(bool value){if(value&&!editionGate.IsAllowed(LicenseModule.Trainer)){slimeEnabled=false;if(slimeStatus!=null)slimeStatus.Text="Status: "+editionGate.BlockReason(LicenseModule.Trainer);value=false;}else if(value&&automationSupervisor.BlocksNonHealStarts&&!resumeTransition){slimeEnabled=false;if(slimeStatus!=null)slimeStatus.Text="Status: Pausado";value=false;}else slimeEnabled=value;if(slimeEnable!=null&&slimeEnable.Checked!=value){loadingUi=true;try{slimeEnable.Checked=value;}finally{loadingUi=false;}}}
        void SetMonkEnable(bool value){if(value&&!editionGate.IsAllowed(LicenseModule.Trainer)){monkEnabled=false;if(monkStatus!=null)monkStatus.Text="Status: "+editionGate.BlockReason(LicenseModule.Trainer);value=false;}else if(value&&automationSupervisor.BlocksNonHealStarts&&!resumeTransition){monkEnabled=false;if(monkStatus!=null)monkStatus.Text="Status: Pausado";value=false;}else monkEnabled=value;if(monkEnable!=null&&monkEnable.Checked!=value){loadingUi=true;try{monkEnable.Checked=value;}finally{loadingUi=false;}}}
        void CaptureMonkTarget(){if(!PrepareTrainerSelection("calibração Monk"))return;Rectangle client;if(!TrainerClient(out client)){monkStatus.Text="Status: alvo/perfil inválido";return;}Rectangle roi=TrainerPixels(currentProfile.Trainer.BattleListRegion,client.Size);if(roi.Width<40||roi.Height<20){monkStatus.Text="Status: selecione a Battle List antes de capturar";return;}int targetRow=(int)(monkTargetRow!=null?monkTargetRow.Value:1);string targetName=monkTargetName!=null?monkTargetName.Text.Trim():"";if(targetRow<1){monkStatus.Text="Status: linha do alvo inválida; zero calibração";return;}if(MessageBox.Show(this,"Confirme visualmente: o alvo está na linha "+targetRow+" da Battle List. O runtime procurará este template em todas as linhas, sem OCR. Capturar agora?","Confirmar alvo na linha "+targetRow,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes){monkStatus.Text="Status: captura cancelada; template anterior preservado";return;}string error="";Bitmap crop=new Bitmap(roi.Width,roi.Height,PixelFormat.Format24bppRgb);try{using(Graphics graphics=Graphics.FromImage(crop))graphics.CopyFromScreen(client.Left+roi.Left,client.Top+roi.Top,0,0,roi.Size,CopyPixelOperation.SourceCopy);Rectangle checkedClient;if(!TrainerClient(out checkedClient)||checkedClient!=client){monkStatus.Text="Status: alvo/cliente mudou durante captura; template anterior preservado";return;}MonkCalibration calibration;if(!new MonkTargetCalibrator().Calibrate(crop,client.Size,targetRow,targetName,out calibration,out error)){monkStatus.Text="Status: calibração recusada — "+error;return;}currentProfile.Trainer.MonkCalibration=calibration;if(!Store.Save(cfg,out error))monkStatus.Text="Status: calibrado, mas XML falhou — "+error;else monkStatus.Text="Status: alvo confirmado pelo usuário na linha "+targetRow+" salvo; busca em todas as linhas";Log("Monk calibrado para o alvo na linha "+calibration.TargetRow+", capturando somente a ROI, sem OCR contínuo: "+calibration.ConfidenceMetadata+".");}catch(Exception ex){monkStatus.Text="Status: captura exclusiva da ROI falhou — "+ShortError(ex.Message);}finally{crop.Dispose();UpdateTrainerUi();}}
        MonkTrainerRequest MonkRequest(){TrainerSettings t=currentProfile.Trainer;long expected=Interlocked.Read(ref generation);string expectedTitle=Native.Title(target),expectedProfile=currentProfile.Name;return new MonkTrainerRequest(target,targetPid,expected,expectedTitle,expectedProfile,t.BattleListRegion,t.MonkCalibration,t.MonkStopHp,t.MonkResumeHp,250,delegate{return Interlocked.Read(ref generation);},delegate{return currentProfile==null?"":currentProfile.Name;},delegate{return operationCancelled||!monkEnabled;},CancellationToken.None);}
        void StartMonk(){if(EditionBlocked(LicenseModule.Trainer,monkStatus,"Monk")){SetMonkEnable(false);UpdateTrainerUi();return;}if(automationSupervisor.BlocksNonHealStarts&&!resumeTransition){if(monkStatus!=null)monkStatus.Text="Status: início bloqueado durante Pause/Fault";return;}SyncTrainer();Rectangle ignored;if(!profileActive||!TrainerClient(out ignored)){SetMonkEnable(false);monkStatus.Text="Status: alvo/perfil inválido — zero input";return;}TrainerSettings t=currentProfile.Trainer;if(t.MonkCalibration==null||!t.MonkCalibration.Set||t.BattleListRegion==null||!t.BattleListRegion.Set){SetMonkEnable(false);monkStatus.Text="Status: selecione Battle List e capture o alvo (linha N)";return;}SetFishingEnable(false);StopFishing(true,"Monk iniciado");SetSlimeEnable(false);StopSlime("Monk iniciado");StopTrainer("Monk iniciado");StopGeneral("Monk iniciado");operationCancelled=false;string error;if(!monkController.Start(MonkRequest(),delegate(long op){Interlocked.Exchange(ref monkOperation,op);},out error)){SetMonkEnable(false);monkStatus.Text="Status: início recusado — "+error;}UpdateTrainerUi();}
        bool StopMonk(string why){SetMonkEnable(false);bool ok=monkController.Stop();if(monkStatus!=null)monkStatus.Text=ok?"Status: parado — "+why:"Status: CRÍTICA — worker/cleanup Monk pendente; STOP ALL tentará novamente";return ok;}
        void MonkStatusChanged(MonkTrainerStatus value){Ui(delegate{if(value.OperationId!=Interlocked.Read(ref monkOperation)||value.Generation!=0&&value.Generation!=Interlocked.Read(ref generation))return;monkStatus.Text="Status: "+value.State+" — "+value.Message+(value.MatchedRow>0?" | Alvo na linha "+value.MatchedRow:"")+" | ID "+value.IdentityScore+"% | HP "+value.HpPercent+"% | "+value.Border;if(!value.Running){Interlocked.CompareExchange(ref monkOperation,0,value.OperationId);if(monkEnabled)SetMonkEnable(false);}UpdateTrainerUi();});}
        SlimeTrainerRequest SlimeRequest(bool requireEnable){TrainerSettings t=currentProfile.Trainer;long expected=Interlocked.Read(ref generation);return new SlimeTrainerRequest(target,targetPid,expected,t.MotherSlimePoint,t.SlimeAttackPoint,t.SlimeIntervalMs,t.SlimeMouseButton,delegate{return Interlocked.Read(ref generation);},delegate{return operationCancelled||(requireEnable&&!slimeEnabled);},CancellationToken.None);}
        void StartSlime(bool one){if(EditionBlocked(LicenseModule.Trainer,slimeStatus,"Slime")){SetSlimeEnable(false);UpdateTrainerUi();return;}if(automationSupervisor.BlocksNonHealStarts&&!resumeTransition){SelectionBlockedStatus(slimeStatus);return;}SyncTrainer();Rectangle ignored;if(!profileActive||!TrainerClient(out ignored)){SetSlimeEnable(false);slimeStatus.Text="Status: alvo/perfil inválido — zero input";return;}SetFishingEnable(false);SetMonkEnable(false);StopMonk("Slime iniciado");StopFishing(true,"Slime iniciado");StopTrainer("Slime iniciado");StopGeneral("Slime iniciado");operationCancelled=false;if(one){Thread t=new Thread(new ThreadStart(delegate{string oneError;bool ok=slimeController.TestOneClick(SlimeRequest(false),out oneError);Ui(delegate{slimeStatus.Text=ok?"Status: 1 clique concluído":"Status: teste recusado/falhou — "+oneError;UpdateTrainerUi();});}));t.IsBackground=true;t.Start();}else{string error;if(!slimeController.Start(SlimeRequest(true),out error)){SetSlimeEnable(false);slimeStatus.Text="Status: início recusado — "+error;Log("Slime recusado: "+error);}}UpdateTrainerUi();}
        void SlimeStatusChanged(SlimeTrainerStatus value){Ui(delegate{slimeStatus.Text="Status: "+value.Message;if(!value.Running&&!value.Success&&slimeEnabled){SetSlimeEnable(false);Log("Slime parou seguro: "+value.Message);}UpdateTrainerUi();});}
        bool StopSlime(string why){SetSlimeEnable(false);bool ok=slimeController.Stop();if(slimeStatus!=null)slimeStatus.Text=ok?"Status: parado — "+why:"Status: CRÍTICA — worker/cleanup Slime pendente; STOP ALL tentará novamente";return ok;}
        void TestAmmoDrag(){if(EditionBlocked(LicenseModule.Trainer,ammoStatus,"Trainer Munição")){UpdateTrainerUi();return;}if(automationSupervisor.BlocksNonHealStarts&&!resumeTransition){SelectionBlockedStatus(ammoStatus);UpdateTrainerUi();return;}SyncTrainer();Rectangle client;if(!TrainerClient(out client)){ammoStatus.Text="Status: recusado — alvo visível/perfil obrigatório";return;}TrainerSettings t=currentProfile.Trainer;if(t.AmmoSource==null||!t.AmmoSource.Set||t.AmmoDestination==null||!t.AmmoDestination.Set){ammoStatus.Text="Status: recusado — selecione origem e slot";return;}if(MessageBox.Show(this,"Será executado exatamente 1 drag real de munição"+(t.AmmoConfirmQuantityWithEnter?" e Enter após o UP":" sem Enter")+". Continuar?","Confirmar teste de munição",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes){ammoStatus.Text="Status: teste cancelado — nenhum input enviado";return;}SetFishingEnable(false);StopFishing(true,"teste de munição");if(!StopSlime("teste de munição")){ammoStatus.Text="Status: Slime não confirmou parada";return;}if(!StopTrainer("reinício seguro do teste")){ammoStatus.Text="Status: cleanup anterior pendente";return;}StopGeneral("teste de munição");operationCancelled=false;long expected=Interlocked.Read(ref generation);Action<string> progress=delegate(string stage){Ui(delegate{if(expected==Interlocked.Read(ref generation)&&ammoOperation==trainerInput.OperationId){ammoStatus.Text="Status: "+stage;Log("Trainer Munição: "+stage);}});};TrainerDragRequest request=new TrainerDragRequest(target,targetPid,expected,t.AmmoSource,t.AmmoDestination,t.AmmoHoldMilliseconds,delegate{return Interlocked.Read(ref generation);},delegate{return operationCancelled;},CancellationToken.None,t.AmmoConfirmQuantityWithEnter,progress);if(!ammoStatusSubscribed){trainerInput.StatusChanged+=TrainerStatusChanged;ammoStatusSubscribed=true;}string error;if(!trainerInput.Start(request,delegate(long allocated){ammoOperation=allocated;trainerRunning=true;ammoStatus.Text="Status: operação "+allocated+" publicada; worker ainda não iniciado";UpdateTrainerUi();},out error)){trainerRunning=false;ammoStatus.Text="Status: início recusado/rollback — "+error;UpdateTrainerUi();return;}UpdateTrainerUi();}
        void TrainerStatusChanged(TrainerInputStatus value){if(value.Running){ammoOperation=value.OperationId;trainerRunning=true;}Ui(delegate{if(value.Generation!=Interlocked.Read(ref generation)||value.OperationId!=ammoOperation)return;trainerRunning=value.Running||!value.MouseReleased;if(!value.Running){ammoStatus.Text=value.Success?"Status: 1 drag concluído; mouse liberado":"Status: "+value.Message;if(value.MouseReleased)ammoOperation=0;}UpdateTrainerUi();});}
        bool StopTrainer(string why){bool released=false;try{released=trainerInput.Stop();}catch(Exception ex){Log("CRÍTICA: exceção ao parar Trainer: "+ShortError(ex.Message));released=false;}if(released){trainerRunning=false;ammoOperation=0;}if(ammoStatus!=null)ammoStatus.Text=released?"Status: parado — "+why+"; cleanup final confirmado":"Status: CRÍTICA — "+why+"; worker/ownership pendente, STOP ALL tentará novamente";if(!released)Log("CRÍTICA: liberação do mouse não confirmada; Trainer preservou operationId/lease para nova tentativa de cleanup.");UpdateTrainerUi();return released;}
        void PushLootHoldChanged(object sender,EventArgs e){if(loadingUi||currentProfile==null)return;currentProfile.Tools.PushLoot.HoldMilliseconds=(int)pushLootHold.Value;string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar hold Push Loot: "+error);}
        void UpdatePushLootUi(){if(pushLootDestinationState==null||currentProfile==null)return;bool selected=currentProfile.Tools!=null&&currentProfile.Tools.PushLoot!=null&&currentProfile.Tools.PushLoot.Destination!=null&&currentProfile.Tools.PushLoot.Destination.Set;pushLootDestinationState.Text=selected?"SELECIONADO":"";pushLootDestinationState.ForeColor=selected?Color.DarkGreen:ForeColor;if(pushLootHold!=null&&pushLootHold.Value!=currentProfile.Tools.PushLoot.HoldMilliseconds){loadingUi=true;try{pushLootHold.Value=currentProfile.Tools.PushLoot.HoldMilliseconds;}finally{loadingUi=false;}}if(pushLootEnabled!=null&&pushLootEnabled.Checked!=currentProfile.Tools.PushLoot.Enabled){loadingUi=true;try{pushLootEnabled.Checked=currentProfile.Tools.PushLoot.Enabled;}finally{loadingUi=false;}}bool idle=!pushLootController.IsRunning&&pushLootController.OperationId==0,startsAllowed=StartsAllowed(LicenseModule.Tools);SetSelectionButtonsEnabled(contentPanels[4],startsAllowed);if(pushLootStop!=null)pushLootStop.Enabled=!idle;RefreshHotkeyUi();}
        void SelectPushLootDestination(){if(automationSupervisor.BlocksNonHealStarts&&!resumeTransition){SelectionBlockedStatus(pushLootStatus);return;}StopPushLoot("seleção de destino");StopTrainer("seleção Push Loot");StopSlime("seleção Push Loot");StopMonk("seleção Push Loot");StopFishing(false,"seleção Push Loot");StopGeneral("seleção Push Loot");Rectangle client;if(!TrainerClient(out client)){pushLootStatus.Text="Status: cliente inválido — zero input";return;}long expected=Interlocked.Read(ref generation);using(PointSelectionOverlay overlay=new PointSelectionOverlay(client,"destino Push Loot")){activePointOverlay=overlay;DialogResult result=overlay.ShowDialog(this);activePointOverlay=null;Rectangle now;if(result!=DialogResult.OK||expected!=Interlocked.Read(ref generation)||!TrainerClient(out now)||now!=client){pushLootStatus.Text="Status: seleção cancelada/cliente mudou";return;}Point p=overlay.Selected;currentProfile.Tools.PushLoot.Destination=new NormalizedClientPoint{Set=true,X=client.Width<=1?0:(float)p.X/(client.Width-1),Y=client.Height<=1?0:(float)p.Y/(client.Height-1),ReferenceWidth=client.Width,ReferenceHeight=client.Height};string error;if(!Store.Save(cfg,out error))pushLootStatus.Text="Status: destino aplicado, persistência falhou — "+ShortError(error);else pushLootStatus.Text="Status: destino selecionado";UpdatePushLootUi();}}
        bool TryCreatePushLootRequestSnapshot(out PushLootRequest request,out string error){lock(pushSnapshotGate){request=null;error="";IntPtr hwnd=target;uint pid=targetPid;long expected=Interlocked.Read(ref generation);Profile profile=currentProfile;if(!profileActive||hwnd==IntPtr.Zero||pid==0||profile==null||profile.Tools==null||profile.Tools.PushLoot==null){error="alvo/perfil inválido — zero input";return false;}string profileName=profile.Name??"";NormalizedClientPoint destination=profile.Tools.PushLoot.Destination==null?null:profile.Tools.PushLoot.Destination.Copy();int hold=profile.Tools.PushLoot.HoldMilliseconds;Point source;Rectangle client;if(!pushLootController.TryCapture(hwnd,pid,out source,out client,out error))return false;if(hwnd!=target||pid!=targetPid||expected!=Interlocked.Read(ref generation)||!Object.ReferenceEquals(profile,currentProfile)||!profileActive){error="contexto mudou durante a captura — zero input";return false;}request=new PushLootRequest(hwnd,pid,expected,profileName,source,client,destination,hold,delegate{return Interlocked.Read(ref generation);},delegate{return currentProfile==null?"":currentProfile.Name;},delegate{return automationSupervisor.BlocksNonHealStarts;},CancellationToken.None,null);return true;}}
        bool PushLootSnapshotCurrent(PushLootRequest request,out string error){error="";if(request==null||automationSupervisor.BlocksNonHealStarts){error="Pause/Fault ou snapshot ausente — zero input";return false;}if(request.Hwnd!=target||request.Pid!=targetPid||request.Generation!=Interlocked.Read(ref generation)||currentProfile==null||!string.Equals(request.Profile,currentProfile.Name,StringComparison.Ordinal)){error="alvo/PID/geração/perfil mudou após captura — zero input";return false;}uint pid;if(!Valid(request.Hwnd,out pid)||pid!=request.Pid){error="request guard de alvo/PID falhou — zero input";return false;}return true;}
        void StartPushLootFromCursor(){if(EditionBlocked(LicenseModule.Tools,pushLootStatus,"Push Loot"))return;PushLootRequest request;string error;if(!TryCreatePushLootRequestSnapshot(out request,out error)){pushLootStatus.Text="Status: "+error;return;}StartPushLootCaptured(request);}
        bool StopPushLoot(string why){bool ok=pushLootController.Stop();if(ok)Interlocked.Exchange(ref pushLootOperation,0);if(pushLootStatus!=null)pushLootStatus.Text=ok?"Status: parado — "+why:"Status: CRÍTICA — cleanup Push Loot pendente; STOP ALL tentará novamente";UpdatePushLootUi();return ok;}
        void PushLootStatusChanged(PushLootStatus value){Ui(delegate{if(value.OperationId!=Interlocked.Read(ref pushLootOperation)||(value.Generation!=0&&value.Generation!=Interlocked.Read(ref generation)))return;if(pushLootStatus!=null)pushLootStatus.Text="Status: "+value.Message;if(!value.Running&&value.MouseReleased)Interlocked.CompareExchange(ref pushLootOperation,0,value.OperationId);UpdatePushLootUi();});}
        // ---- Ferramentas novas da aba Tools (Eat Food / Alarme / Trava Mira) ----
        void SyncTools(){
            if(currentProfile==null)return;
            ToolsSettings t=currentProfile.Tools;
            if(t==null)return;
            if(pushLootEnabled!=null)t.PushLoot.Enabled=pushLootEnabled.Checked;
            if(pushLootHold!=null)t.PushLoot.HoldMilliseconds=(int)pushLootHold.Value;
            if(eatFoodEnable!=null)t.EatFoodEnabled=eatFoodEnable.Checked;
            if(eatFoodInterval!=null)t.EatFoodIntervalMs=(int)eatFoodInterval.Value;
            if(alarmEnable!=null)t.AlarmEnabled=alarmEnable.Checked;
            if(alarmSensitivity!=null)t.AlarmSensitivity=(int)alarmSensitivity.Value;
            if(alarmCooldown!=null)t.AlarmCooldownMs=(int)alarmCooldown.Value;
            if(logoutEnable!=null)t.LogoutEnabled=logoutEnable.Checked;
            if(logoutSensitivity!=null)t.LogoutSensitivity=(int)logoutSensitivity.Value;
            if(logoutCooldown!=null)t.LogoutCooldownMs=(int)logoutCooldown.Value;
            if(logoutRelogarEnable!=null)t.LogoutRelogarEnabled=logoutRelogarEnable.Checked;
            if(logoutRelogarInterval!=null)t.LogoutRelogarIntervalMs=(int)logoutRelogarInterval.Value;
            if(t.Move==null)t.Move=new MoveSettings();
            if(moveEnable!=null)t.Move.Enabled=moveEnable.Checked;
            if(moveSensitivity!=null)t.Move.Sensitivity=(int)moveSensitivity.Value;
            if(moveCooldown!=null)t.Move.CooldownMs=(int)moveCooldown.Value;
            if(moveKey1!=null)t.Move.Key1Name=moveKey1.Text!=null?moveKey1.Text.Trim():"";
            if(moveInterval1!=null)t.Move.Interval1Ms=(int)moveInterval1.Value;
            if(moveKey2!=null)t.Move.Key2Name=moveKey2.Text!=null?moveKey2.Text.Trim():"";
            if(moveInterval2!=null)t.Move.Interval2Ms=(int)moveInterval2.Value;
            if(move2Enable!=null)t.Move.TargetingEnabled=move2Enable.Checked;
            if(move2AttackKey!=null){string ak=move2AttackKey.Text!=null?move2AttackKey.Text.Trim():"";t.Move.TargetingAttackKeyName=ak;int wv=GeneralController.KeyVkFor(ak);t.Move.TargetingAttackKeyVk=wv>0?wv:0x20;}
            if(move2AttackInterval!=null)t.Move.TargetingAttackIntervalMs=(int)move2AttackInterval.Value;
            if(move2MoveInterval!=null)t.Move.TargetingMoveIntervalMs=(int)move2MoveInterval.Value;
            if(t.Walk==null)t.Walk=new WalkSettings();
            if(walkEnable!=null)t.Walk.Enabled=walkEnable.Checked;
            if(walkStepInterval!=null)t.Walk.StepIntervalMs=(int)walkStepInterval.Value;
            if(t.Walk.Steps==null||t.Walk.Steps.Length!=6)t.Walk.Steps=new WalkStep[6];
            for(int i=0;i<6;i++){
                if(t.Walk.Steps[i]==null)t.Walk.Steps[i]=new WalkStep();
                if(walkStepEnable!=null&&walkStepEnable[i]!=null)t.Walk.Steps[i].Enabled=walkStepEnable[i].Checked;
                if(walkKey!=null&&walkKey[i]!=null&&walkKey[i].SelectedItem!=null)t.Walk.Steps[i].KeyName=walkKey[i].SelectedItem.ToString();
                int wv=GeneralController.KeyVkFor(t.Walk.Steps[i].KeyName);
                t.Walk.Steps[i].KeyVk=wv>0?wv:0x26;
                if(walkHoldSeconds!=null&&walkHoldSeconds[i]!=null)t.Walk.Steps[i].HoldSeconds=(int)walkHoldSeconds[i].Value;
            }

        }
        void UpdateToolsUi(){
            if(contentPanels==null||currentProfile==null)return;
            ToolsSettings t=currentProfile.Tools;
            if(t==null)return;
            bool startsAllowed=StartsAllowed(LicenseModule.Tools);
            if(eatFoodPointState!=null){bool sel=t.EatFoodPoint!=null&&t.EatFoodPoint.Set;eatFoodPointState.Text=sel?"SELECIONADO":"";eatFoodPointState.ForeColor=sel?Color.FromArgb(143,209,127):Color.FromArgb(158,151,135);shellTooltip.SetToolTip(eatFoodPointState,sel?FishingPointText(t.EatFoodPoint):"Selecione o slot da food");}
            if(alarmRegionState!=null){bool sel=t.AlarmRegion!=null&&t.AlarmRegion.Set;alarmRegionState.Text=sel?"SELECIONADO":"";alarmRegionState.ForeColor=sel?Color.FromArgb(143,209,127):Color.FromArgb(158,151,135);shellTooltip.SetToolTip(alarmRegionState,sel?FishingAreaText(t.AlarmRegion):"Selecione a região do alarme");}
            if(logoutRegionState!=null){bool sel=t.LogoutRegion!=null&&t.LogoutRegion.Set;logoutRegionState.Text=sel?"SELECIONADO":"";logoutRegionState.ForeColor=sel?Color.FromArgb(143,209,127):Color.FromArgb(158,151,135);shellTooltip.SetToolTip(logoutRegionState,sel?FishingAreaText(t.LogoutRegion):"Selecione a região do Deslogar");}
            if(moveRegionState!=null){bool sel=t.Move!=null&&t.Move.Region!=null&&t.Move.Region.Set;moveRegionState.Text=sel?"SELECIONADO":"";moveRegionState.ForeColor=sel?Color.FromArgb(143,209,127):Color.FromArgb(158,151,135);shellTooltip.SetToolTip(moveRegionState,sel?FishingAreaText(t.Move.Region):"Selecione a região do Move");}
            if(move2RegionState!=null){bool sel=t.Move!=null&&t.Move.TargetingRegion!=null&&t.Move.TargetingRegion.Set;move2RegionState.Text=sel?"SELECIONADO":"";move2RegionState.ForeColor=sel?Color.FromArgb(143,209,127):Color.FromArgb(158,151,135);shellTooltip.SetToolTip(move2RegionState,sel?FishingAreaText(t.Move.TargetingRegion):"Selecione a região do battle (Move 2)");}


            SetSelectionButtonsEnabled(contentPanels[4],startsAllowed);
            if(eatFoodEnable!=null)eatFoodEnable.Enabled=startsAllowed;
            if(alarmEnable!=null)alarmEnable.Enabled=startsAllowed;
            if(logoutEnable!=null)logoutEnable.Enabled=startsAllowed;
            if(logoutRelogarEnable!=null)logoutRelogarEnable.Enabled=startsAllowed;
            if(logoutRelogarInterval!=null)logoutRelogarInterval.Enabled=startsAllowed;
            if(moveEnable!=null)moveEnable.Enabled=startsAllowed;
            if(move2Enable!=null)move2Enable.Enabled=startsAllowed;
            if(move2SelectRegion!=null)move2SelectRegion.Enabled=startsAllowed;
            if(move2AttackKey!=null)move2AttackKey.Enabled=startsAllowed;
            if(move2AttackInterval!=null)move2AttackInterval.Enabled=startsAllowed;
            if(move2MoveInterval!=null)move2MoveInterval.Enabled=startsAllowed;



            if(eatFoodInterval!=null)eatFoodInterval.Enabled=startsAllowed;
            if(alarmSensitivity!=null)alarmSensitivity.Enabled=startsAllowed;
            if(alarmCooldown!=null)alarmCooldown.Enabled=startsAllowed;
            if(logoutSensitivity!=null)logoutSensitivity.Enabled=startsAllowed;
            if(logoutCooldown!=null)logoutCooldown.Enabled=startsAllowed;
            if(moveSensitivity!=null)moveSensitivity.Enabled=startsAllowed;
            if(moveCooldown!=null)moveCooldown.Enabled=startsAllowed;
            if(moveKey1!=null)moveKey1.Enabled=startsAllowed;
            if(moveInterval1!=null)moveInterval1.Enabled=startsAllowed;
            if(moveKey2!=null)moveKey2.Enabled=startsAllowed;
            if(moveInterval2!=null)moveInterval2.Enabled=startsAllowed;
            if(walkEnable!=null)walkEnable.Enabled=startsAllowed;
            if(walkStepInterval!=null)walkStepInterval.Enabled=startsAllowed;
            for(int i=0;i<6;i++){if(walkStepEnable[i]!=null)walkStepEnable[i].Enabled=startsAllowed;if(walkKey[i]!=null)walkKey[i].Enabled=startsAllowed;if(walkHoldSeconds[i]!=null)walkHoldSeconds[i].Enabled=startsAllowed;}


            if(eatFoodStart!=null){bool run=eatFoodController.IsRunning;eatFoodStart.Text=run?"Parar":"Iniciar";eatFoodStart.Enabled=run||(startsAllowed&&profileActive);}
            // Fonte da verdade do runtime: a checkbox reflete o ESTADO REAL do módulo,
            // nunca a preferência do perfil. Isso garante que desmarcar permanece desmarcado
            // (o perfil pode ficar dessincronizado após o usuário desmarcar ou o módulo parar
            // sozinho) e que o worker parado não "re-marca" a caixa.
            bool eatRunning=eatFoodController.IsRunning,alarmRunning=alarmController.IsRunning,logoutRunning=logoutController.IsRunning,moveRunning=moveController.IsRunning,move2Running=move2Controller.IsRunning,walkRunning=walkController.IsRunning;

            if(eatFoodEnable!=null&&eatFoodEnable.Checked!=eatRunning){loadingUi=true;try{eatFoodEnable.Checked=eatRunning;}finally{loadingUi=false;}}
            if(alarmEnable!=null&&alarmEnable.Checked!=alarmRunning){loadingUi=true;try{alarmEnable.Checked=alarmRunning;}finally{loadingUi=false;}}
            if(logoutEnable!=null&&logoutEnable.Checked!=logoutRunning){loadingUi=true;try{logoutEnable.Checked=logoutRunning;}finally{loadingUi=false;}}
            if(moveEnable!=null&&moveEnable.Checked!=moveRunning){loadingUi=true;try{moveEnable.Checked=moveRunning;}finally{loadingUi=false;}}
            if(move2Enable!=null&&move2Enable.Checked!=move2Running){loadingUi=true;try{move2Enable.Checked=move2Running;}finally{loadingUi=false;}}
            if(walkEnable!=null&&walkEnable.Checked!=walkRunning){loadingUi=true;try{walkEnable.Checked=walkRunning;}finally{loadingUi=false;}}


            RefreshHotkeyUi();
        }
        void LoadToolsUi(){
            if(currentProfile==null)return;
            ToolsSettings t=currentProfile.Tools;
            if(t==null)return;
            t.Normalize();
            loadingUi=true;
            try{
                if(eatFoodEnable!=null)eatFoodEnable.Checked=t.EatFoodEnabled;
                if(eatFoodInterval!=null)eatFoodInterval.Value=t.EatFoodIntervalMs;
                if(alarmEnable!=null)alarmEnable.Checked=t.AlarmEnabled;
                if(alarmSensitivity!=null)alarmSensitivity.Value=t.AlarmSensitivity;
                if(alarmCooldown!=null)alarmCooldown.Value=t.AlarmCooldownMs;
                if(logoutEnable!=null)logoutEnable.Checked=t.LogoutEnabled;
                if(logoutSensitivity!=null)logoutSensitivity.Value=t.LogoutSensitivity;
                if(logoutCooldown!=null)logoutCooldown.Value=t.LogoutCooldownMs;
                if(logoutRelogarEnable!=null)logoutRelogarEnable.Checked=t.LogoutRelogarEnabled;
                if(logoutRelogarInterval!=null)logoutRelogarInterval.Value=t.LogoutRelogarIntervalMs;
                if(t.Move==null)t.Move=new MoveSettings();
                if(moveEnable!=null)moveEnable.Checked=t.Move.Enabled;
                if(moveSensitivity!=null)moveSensitivity.Value=t.Move.Sensitivity;
                if(moveCooldown!=null)moveCooldown.Value=t.Move.CooldownMs;
                if(moveKey1!=null)moveKey1.Text=t.Move.Key1Name;
                if(moveInterval1!=null)moveInterval1.Value=t.Move.Interval1Ms;
if(moveKey2!=null)moveKey2.Text=t.Move.Key2Name;
            if(moveInterval2!=null)moveInterval2.Value=t.Move.Interval2Ms;
            if(move2Enable!=null)move2Enable.Checked=t.Move.TargetingEnabled;
            if(move2AttackKey!=null)move2AttackKey.Text=t.Move.TargetingAttackKeyName;
            if(move2AttackInterval!=null)move2AttackInterval.Value=t.Move.TargetingAttackIntervalMs;
            if(move2MoveInterval!=null)move2MoveInterval.Value=t.Move.TargetingMoveIntervalMs;
                if(t.Walk==null)t.Walk=new WalkSettings();t.Walk.Normalize();
                if(walkEnable!=null)walkEnable.Checked=t.Walk.Enabled;
                if(walkStepInterval!=null)walkStepInterval.Value=t.Walk.StepIntervalMs;
                for(int i=0;i<6;i++){
                    WalkStep s=t.Walk.Steps[i];
                    if(walkStepEnable!=null&&walkStepEnable[i]!=null)walkStepEnable[i].Checked=s.Enabled;
                    if(walkKey!=null&&walkKey[i]!=null){int sel=WalkArrowIndex(s.KeyName);walkKey[i].SelectedIndex=sel>=0?sel:0;}
                    if(walkHoldSeconds!=null&&walkHoldSeconds[i]!=null)walkHoldSeconds[i].Value=s.HoldSeconds;
                }





            }finally{loadingUi=false;}
            UpdateToolsUi();
        }
        // ---- Eat Food ----
        void SetEatFoodEnable(bool value){
            if(value&&!editionGate.IsAllowed(LicenseModule.Tools)){eatFoodEnabled=false;if(eatFoodStatus!=null)eatFoodStatus.Text="Status: "+EditionGate.BlockMessage;value=false;}
            else if(value&&automationSupervisor.BlocksNonHealStarts&&!resumeTransition){eatFoodEnabled=false;if(eatFoodStatus!=null)eatFoodStatus.Text="Status: Pausado";value=false;}
            else eatFoodEnabled=value;
            if(eatFoodEnable!=null&&eatFoodEnable.Checked!=value){loadingUi=true;try{eatFoodEnable.Checked=value;}finally{loadingUi=false;}}
        }
        void EatFoodEnableChanged(object sender,EventArgs e){
            if(loadingUi||currentProfile==null)return;
            eatFoodEnabled=eatFoodEnable.Checked;
            if(eatFoodEnabled)StartEatFood();else StopEatFood("checkbox desmarcada");
            SyncTools();string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar Eat Food: "+ShortError(error));
        }
        void StartEatFood(){
            if(EditionBlocked(LicenseModule.Tools,eatFoodStatus,"Eat Food")){SetEatFoodEnable(false);return;}
            if(automationSupervisor.BlocksNonHealStarts&&!resumeTransition){SetEatFoodEnable(false);if(eatFoodStatus!=null)eatFoodStatus.Text="Status: início bloqueado durante Pause/Fault";return;}
            SyncTools();
            Rectangle client;uint pid;
            if(!profileActive){SetEatFoodEnable(false);eatFoodStatus.Text="Status: anexe o jogo (selecione a janela no topo) primeiro";return;}
            if(!Valid(target,out pid)||pid!=targetPid||!Native.Client(target,out client)){SetEatFoodEnable(false);eatFoodStatus.Text="Status: janela do jogo inválida/oculta/minimizada — zero input";return;}
            ToolsSettings t=currentProfile.Tools;
            if(t.EatFoodPoint==null||!t.EatFoodPoint.Set){
                SelectEatFoodPoint();
                t=currentProfile.Tools;
                if(t.EatFoodPoint==null||!t.EatFoodPoint.Set){SetEatFoodEnable(false);eatFoodStatus.Text="Status: seleção cancelada — marque e selecione o pixel da food";return;}
            }
            operationCancelled=false;
            long expected=Interlocked.Read(ref generation);
            EatFoodRequest request=new EatFoodRequest(target,targetPid,expected,t.EatFoodPoint,t.EatFoodIntervalMs,
                delegate{return Interlocked.Read(ref generation);},
                delegate{return operationCancelled||!eatFoodEnabled||automationSupervisor.BlocksNonHealStarts;},
                CancellationToken.None,null);
            string error;
            if(!eatFoodController.Start(request,out error)){
                SetEatFoodEnable(false);eatFoodStatus.Text="Status: início recusado — "+error;return;
            }
            eatFoodOperation=eatFoodController.OperationId;
            if(eatFoodStatus!=null)eatFoodStatus.Text="Status: executando — cliques direito no pixel a cada "+t.EatFoodIntervalMs+" ms";
            UpdateToolsUi();
        }
        bool StopEatFood(string why){
            bool ok=eatFoodController.Stop();
            if(ok)Interlocked.Exchange(ref eatFoodOperation,0);
            if(eatFoodStatus!=null)eatFoodStatus.Text=ok?"Status: parado — "+why:"Status: CRÍTICA — cleanup Eat Food pendente; STOP ALL tentará novamente";
            UpdateToolsUi();
            return ok;
        }
        void EatFoodStatusChanged(EatFoodStatus value){
            Ui(delegate{
                if(!value.Running)Interlocked.Exchange(ref eatFoodOperation,0);
                if(!value.Running&&eatFoodEnabled&&eatFoodEnable!=null&&eatFoodEnable.Checked&&value.Message.IndexOf("cancelado",StringComparison.OrdinalIgnoreCase)<0){
                    SetEatFoodEnable(false);
                    SyncTools();string perr;if(!Store.Save(cfg,out perr))Log("Falha ao salvar estado Eat Food: "+ShortError(perr));
                }
                if(eatFoodStatus!=null&&value.Message.IndexOf("cancelado",StringComparison.OrdinalIgnoreCase)<0)eatFoodStatus.Text="Status: "+value.Message;
                UpdateToolsUi();
            });
        }
        void EatFoodIntervalChanged(object sender,EventArgs e){
            if(loadingUi||currentProfile==null)return;
            currentProfile.Tools.EatFoodIntervalMs=(int)eatFoodInterval.Value;
            string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar intervalo Eat Food: "+ShortError(error));
        }
        void SelectEatFoodPoint(){
            if(automationSupervisor.BlocksNonHealStarts&&!resumeTransition){SelectionBlockedStatus(eatFoodStatus);return;}
            StopEatFood("seleção de pixel");
            Rectangle client;if(!TrainerClient(out client)){eatFoodStatus.Text="Status: cliente inválido — zero input";return;}
            long expected=Interlocked.Read(ref generation);
            Log("Eat Food: clique no slot da food; Esc/F12 cancela.");
            using(PointSelectionOverlay overlay=new PointSelectionOverlay(client,"food")){
                activePointOverlay=overlay;DialogResult result=overlay.ShowDialog(this);activePointOverlay=null;
                Rectangle now;
                if(result!=DialogResult.OK||expected!=Interlocked.Read(ref generation)||!TrainerClient(out now)||now!=client){eatFoodStatus.Text="Status: seleção cancelada/cliente mudou";return;}
                Point p=overlay.Selected;
                currentProfile.Tools.EatFoodPoint=new NormalizedClientPoint{Set=true,X=client.Width<=1?0:(float)p.X/(client.Width-1),Y=client.Height<=1?0:(float)p.Y/(client.Height-1),ReferenceWidth=client.Width,ReferenceHeight=client.Height};
                string error;if(!Store.Save(cfg,out error))eatFoodStatus.Text="Status: ponto aplicado, persistência falhou — "+ShortError(error);else eatFoodStatus.Text="Status: food selecionado";
            }
            UpdateToolsUi();
        }
        // ---- Alarme de aparição ----
        void SetAlarmEnable(bool value){
            if(value&&!editionGate.IsAllowed(LicenseModule.Tools)){alarmEnabled=false;if(alarmStatus!=null)alarmStatus.Text="Status: "+EditionGate.BlockMessage;value=false;}
            else if(value&&automationSupervisor.BlocksNonHealStarts&&!resumeTransition){alarmEnabled=false;if(alarmStatus!=null)alarmStatus.Text="Status: Pausado";value=false;}
            else alarmEnabled=value;
            if(alarmEnable!=null&&alarmEnable.Checked!=value){loadingUi=true;try{alarmEnable.Checked=value;}finally{loadingUi=false;}}
        }
        void AlarmEnableChanged(object sender,EventArgs e){
            if(loadingUi||currentProfile==null)return;
            alarmEnabled=alarmEnable.Checked;
            if(alarmEnabled)StartAlarm();else StopAlarm("checkbox desmarcada");
            SyncTools();string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar Alarme: "+ShortError(error));
        }
        void StartAlarm(){
            if(EditionBlocked(LicenseModule.Tools,alarmStatus,"Alarme")){SetAlarmEnable(false);return;}
            if(automationSupervisor.BlocksNonHealStarts&&!resumeTransition){SetAlarmEnable(false);if(alarmStatus!=null)alarmStatus.Text="Status: início bloqueado durante Pause/Fault";return;}
            SyncTools();
            Rectangle client;uint pid;
            if(!profileActive||!Valid(target,out pid)||pid!=targetPid||!Native.Client(target,out client)){SetAlarmEnable(false);alarmStatus.Text="Status: alvo/perfil inválido — zero input";return;}
            ToolsSettings t=currentProfile.Tools;
            if(t.AlarmRegion==null||!t.AlarmRegion.Set){
                SelectAlarmRegion(false);
                t=currentProfile.Tools;
                if(t.AlarmRegion==null||!t.AlarmRegion.Set){SetAlarmEnable(false);alarmStatus.Text="Status: seleção cancelada — marque e selecione a região do alarme";return;}
            }
            operationCancelled=false;
            long expected=Interlocked.Read(ref generation);
            string error;
            if(!alarmController.Start(target,targetPid,client,t.AlarmRegion,t.AlarmSensitivity,t.AlarmCooldownMs,expected,
                delegate{return Interlocked.Read(ref generation);},
                delegate{return operationCancelled||!alarmEnabled||automationSupervisor.BlocksNonHealStarts;},
                out error)){
                SetAlarmEnable(false);alarmStatus.Text="Status: início recusado — "+error;return;
            }
            if(alarmStatus!=null)alarmStatus.Text="Status: monitorando Battle List (qualquer alvo que aparecer apita)";
            if(alarmStatusTimer==null)alarmStatusTimer=new System.Threading.Timer(AlarmStatusTick,null,400,400);
            UpdateToolsUi();
        }
        bool StopAlarm(string why){
            if(alarmStatusTimer!=null){alarmStatusTimer.Dispose();alarmStatusTimer=null;}
            bool ok=alarmController.Stop();
            if(alarmStatus!=null)alarmStatus.Text=ok?"Status: parado — "+why:"Status: CRÍTICA — worker/cleanup Alarme pendente; STOP ALL tentará novamente";
            UpdateToolsUi();
            return ok;
        }
        void AlarmStatusTick(object state){
            if(InvokeRequired){try{BeginInvoke(new Action(delegate{AlarmStatusTick(state);}));}catch{}return;}
            if(alarmController.IsRunning&&alarmStatus!=null){
                string lastError=alarmController.LastError;
                if(lastError!=null&&lastError.Length>0)alarmStatus.Text="Status: monitorando — "+lastError;
            }
        }
        void AlarmSensitivityChanged(object sender,EventArgs e){
            if(loadingUi||currentProfile==null)return;
            currentProfile.Tools.AlarmSensitivity=(int)alarmSensitivity.Value;
            alarmController.SetSensitivity((int)alarmSensitivity.Value);
            string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar sensibilidade do alarme: "+ShortError(error));
        }
        void AlarmCooldownChanged(object sender,EventArgs e){
            if(loadingUi||currentProfile==null)return;
            currentProfile.Tools.AlarmCooldownMs=(int)alarmCooldown.Value;
            alarmController.SetCooldownMs((int)alarmCooldown.Value);
            string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar cooldown do alarme: "+ShortError(error));
        }
        void AlarmFiredHandler(string message){
            System.Media.SystemSounds.Exclamation.Play();
            try { System.Console.Beep(1200, 300); } catch { }
            Ui(delegate{if(alarmStatus!=null)alarmStatus.Text="Status: ALARME! "+message;Log("Alarme: "+message);});
        }
        void SendKeyChordTo(IntPtr hwnd,ushort vk,bool ctrl,string moduleName){
            if(hwnd==IntPtr.Zero)return;
            string keyName=(ctrl?"Ctrl+":"")+GeneralController.KeyNameFor(vk);
            string purpose=(vk==0x4C&&ctrl)?" (deslogar char)":"";
            // O client DeusOld/Tibia lê o teclado via DirectInput (polling a cada
            // frame). A estratégia principal é: trazer o jogo para o foco com
            // workaround do foreground lock e enviar o chord SEGURANDO as teclas
            // por ~150ms (um toque instantâneo é perdido pelo polling do jogo).
            if(!Native.ForceForeground(hwnd)){Log(moduleName+": falha de foco para "+keyName+" — zero input");return;}
            System.Threading.Thread.Sleep(120);
            bool focused=Native.GetForegroundWindow()==hwnd;
            long op=AutomationRuntime.Input.NextOperationId();
            string error;
            bool ok=false;
            if(focused){
                ok=AutomationRuntime.Input.SendChordHeld(op,vk,ctrl,false,false,150,delegate{return Native.GetForegroundWindow()==hwnd;},out error);
                Log(moduleName+": "+(ok?keyName+" enviado e segurado"+purpose:keyName+" falhou via SendInput — "+error));
            }else{
                Log(moduleName+": foco não confirmado; tentando post direto na janela");
            }
            // Fallback: se o SendInput não confirmou (ou foco falhou), envia via
            // PostMessage direto na janela. Nem todo client processa mensagens
            // WM_KEYDOWN, mas não custa tentar antes de desistir.
            if(!ok){
                int postError;
                if(Native.PostKeyChord(hwnd,vk,ctrl,false,false,out postError)){
                    Log(moduleName+": "+keyName+" enviado via post (fallback)");
                }else{
                    Log(moduleName+": post fallback falhou (código "+postError+")");
                }
            }
        }
        // ---- Deslogar Char (aba Tools): vigia a regiao (como o Alarme) e, a
        // cada mudanca (edge-trigger via re-arm do baseline), dispara em
        // background a sequencia Ctrl+L 6x + F11 + Ctrl+F11 e, opcionalmente,
        // reloga com Enter apos o intervalo. O observador permanece ativo e a
        // checkbox permanece marcada.
        void SetLogoutEnable(bool value){
            if(value&&!editionGate.IsAllowed(LicenseModule.Tools)){logoutEnabled=false;if(logoutStatus!=null)logoutStatus.Text="Status: "+EditionGate.BlockMessage;value=false;}
            else if(value&&automationSupervisor.BlocksNonHealStarts&&!resumeTransition){logoutEnabled=false;if(logoutStatus!=null)logoutStatus.Text="Status: Pausado";value=false;}
            else logoutEnabled=value;
            if(logoutEnable!=null&&logoutEnable.Checked!=value){loadingUi=true;try{logoutEnable.Checked=value;}finally{loadingUi=false;}}
        }
        void LogoutEnableChanged(object sender,EventArgs e){
            if(loadingUi||currentProfile==null)return;
            logoutEnabled=logoutEnable.Checked;
            if(logoutEnabled)StartLogout();else StopLogout("checkbox desmarcada");
            SyncTools();string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar Deslogar Char: "+ShortError(error));
        }
        void StartLogout(){
            if(EditionBlocked(LicenseModule.Tools,logoutStatus,"Deslogar Char")){SetLogoutEnable(false);return;}
            if(automationSupervisor.BlocksNonHealStarts&&!resumeTransition){SetLogoutEnable(false);if(logoutStatus!=null)logoutStatus.Text="Status: início bloqueado durante Pause/Fault";return;}
            SyncTools();
            Rectangle client;uint pid;
            if(!profileActive||!Valid(target,out pid)||pid!=targetPid||!Native.Client(target,out client)){SetLogoutEnable(false);logoutStatus.Text="Status: alvo/perfil inválido — zero input";return;}
            ToolsSettings t=currentProfile.Tools;
            if(t.LogoutRegion==null||!t.LogoutRegion.Set){
                SelectLogoutRegion(false);
                t=currentProfile.Tools;
                if(t.LogoutRegion==null||!t.LogoutRegion.Set){SetLogoutEnable(false);logoutStatus.Text="Status: seleção cancelada — marque e selecione a região do Deslogar";return;}
            }
            operationCancelled=false;
            long expected=Interlocked.Read(ref generation);
            string error;
            if(!logoutController.Start(target,targetPid,client,t.LogoutRegion,t.LogoutSensitivity,t.LogoutCooldownMs,expected,
                delegate{return Interlocked.Read(ref generation);},
                delegate{return operationCancelled||!logoutEnabled||automationSupervisor.BlocksNonHealStarts;},
                out error)){
                SetLogoutEnable(false);logoutStatus.Text="Status: início recusado — "+error;return;
            }
            if(logoutStatus!=null)logoutStatus.Text="Status: vigiando região — ao detectar mudança envia Ctrl+L 6x + F11 + Ctrl+F11";
            if(logoutStatusTimer==null)logoutStatusTimer=new System.Threading.Timer(LogoutStatusTick,null,400,400);
            UpdateToolsUi();
        }
        bool StopLogout(string why){
            CancelLogoutSequence();
            if(logoutStatusTimer!=null){logoutStatusTimer.Dispose();logoutStatusTimer=null;}
            bool ok=logoutController.Stop();
            if(logoutStatus!=null)logoutStatus.Text=ok?"Status: parado — "+why:"Status: CRÍTICA — worker/cleanup Deslogar pendente; STOP ALL tentará novamente";
            UpdateToolsUi();
            return ok;
        }
        void LogoutStatusTick(object state){
            if(InvokeRequired){try{BeginInvoke(new Action(delegate{LogoutStatusTick(state);}));}catch{}return;}
            if(logoutController.IsRunning&&logoutStatus!=null){
                string lastError=logoutController.LastError;
                if(lastError!=null&&lastError.Length>0)logoutStatus.Text="Status: vigiando — "+lastError;
            }
        }
        void LogoutFiredHandler(string message){
            // Disparou na mudanca de regiao: re-arma o baseline (edge-trigger) e
            // roda a sequencia em background. O observador continua ativo e a
            // checkbox continua marcada; uma segunda mudanca durante a sequencia
            // e ignorada (logoutSequenceBusy).
            if(logoutSequenceBusy)return;
            IntPtr hwnd=target;
            if(hwnd==IntPtr.Zero)return;
            string rearmError;
            if(!logoutController.Calibrate(out rearmError))Log("Deslogar Char: re-arm do baseline falhou — "+rearmError);
            CancellationTokenSource cts=new CancellationTokenSource();
            CancellationTokenSource previous=Interlocked.Exchange(ref logoutSequenceCts,cts);
            if(previous!=null){try{previous.Dispose();}catch{}}
            logoutSequenceBusy=true;
            Ui(delegate{
                if(logoutStatus!=null)logoutStatus.Text="Status: mudança detectada — enviando sequência Ctrl+L 6x + F11 + Ctrl+F11";
                Log("Deslogar Char: "+message);
            });
            Thread worker=new Thread(delegate(){RunLogoutSequence(hwnd,cts);});
            worker.IsBackground=true;worker.Name="LogoutSequence";
            try{worker.Start();}catch(Exception ex){logoutSequenceBusy=false;Log("Deslogar Char: falha ao iniciar sequência — "+ex.Message);}
        }
        void RunLogoutSequence(IntPtr hwnd,CancellationTokenSource cts){
            try{
                for(int i=0;i<LogoutSequence.Length;i++){
                    if(cts.IsCancellationRequested||!logoutEnabled||operationCancelled||automationSupervisor.BlocksNonHealStarts){Log("Deslogar Char: sequência cancelada antes do passo "+(i+1));return;}
                    LogoutKeyStep step=LogoutSequence[i];
                    SendKeyChordTo(hwnd,step.Vk,step.Ctrl,"Deslogar Char");
                    if(i<LogoutSequence.Length-1){
                        if(!WaitLogoutDelay(step.DelayMs,cts)){Log("Deslogar Char: sequência cancelada durante a espera");return;}
                    }
                }
                // Relogar (Enter) opcional apos a sequencia, se habilitado.
                ToolsSettings t=currentProfile!=null?currentProfile.Tools:null;
                bool relogar=t!=null&&t.LogoutRelogarEnabled;
                int intervalMs=t!=null?t.LogoutRelogarIntervalMs:3000;
                if(relogar&&!cts.IsCancellationRequested&&logoutEnabled&&!operationCancelled&&!automationSupervisor.BlocksNonHealStarts){
                    if(intervalMs>0&&!WaitLogoutDelay(intervalMs,cts)){Log("Deslogar Char: relogar cancelado durante a espera");return;}
                    if(cts.IsCancellationRequested||!logoutEnabled||operationCancelled||automationSupervisor.BlocksNonHealStarts)return;
                    SendKeyChordTo(hwnd,0x0D,false,"Deslogar Char");
                    Log("Deslogar Char: Enter enviado para relogar");
                }
                Ui(delegate{if(logoutStatus!=null)logoutStatus.Text="Status: sequência concluída — vigiando região";});
            }catch(Exception ex){
                Log("Deslogar Char: sequência falhou — "+ex.Message);
            }finally{
                logoutSequenceBusy=false;
                try{cts.Dispose();}catch{}
            }
        }
        bool WaitLogoutDelay(int delayMs,CancellationTokenSource cts){
            int elapsed=0;
            while(elapsed<delayMs){
                if(cts.IsCancellationRequested||!logoutEnabled||operationCancelled||automationSupervisor.BlocksNonHealStarts)return false;
                Thread.Sleep(Math.Min(50,delayMs-elapsed));
                elapsed+=50;
            }
            return true;
        }
        void CancelLogoutSequence(){
            CancellationTokenSource cts=logoutSequenceCts;
            logoutSequenceBusy=false;
            if(cts!=null){try{cts.Cancel();}catch{}}
        }
        void LogoutRelogarChanged(object sender,EventArgs e){
            if(loadingUi||currentProfile==null)return;
            SyncTools();string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar relogar do Deslogar: "+ShortError(error));
        }
        void LogoutSensitivityChanged(object sender,EventArgs e){
            if(loadingUi||currentProfile==null)return;
            currentProfile.Tools.LogoutSensitivity=(int)logoutSensitivity.Value;
            logoutController.SetSensitivity((int)logoutSensitivity.Value);
            string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar sensibilidade do Deslogar: "+ShortError(error));
        }
        void LogoutCooldownChanged(object sender,EventArgs e){
            if(loadingUi||currentProfile==null)return;
            currentProfile.Tools.LogoutCooldownMs=(int)logoutCooldown.Value;
            logoutController.SetCooldownMs((int)logoutCooldown.Value);
            string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar cooldown do Deslogar: "+ShortError(error));
        }
        void SelectLogoutRegion(){SelectLogoutRegion(true);}
        void SelectLogoutRegion(bool resumeIfEnabled){
            bool wasEnabled=resumeIfEnabled&&logoutEnable!=null&&logoutEnable.Checked;
            if(automationSupervisor.BlocksNonHealStarts&&!resumeTransition){SelectionBlockedStatus(logoutStatus);return;}
            StopLogout("seleção de região");
            Rectangle client;if(!TrainerClient(out client)){if(wasEnabled)StartLogout();else logoutStatus.Text="Status: cliente inválido — zero input";return;}
            long expected=Interlocked.Read(ref generation);
            Log("Deslogar Char: arraste a box ao redor da região a vigiar; se mudar, envia Ctrl+L. Esc/F12 cancela.");
            using(ClientSelectionOverlay overlay=new ClientSelectionOverlay(client,"região do Deslogar",8,8,"Deslogar Char: arraste a box ao redor da região. Se mudar, envia Ctrl+L. Esc/F12 cancela.")){
                activeOverlay=overlay;DialogResult result=overlay.ShowDialog(this);activeOverlay=null;
                Rectangle now;
                if(result!=DialogResult.OK||expected!=Interlocked.Read(ref generation)||!TrainerClient(out now)||now!=client){if(wasEnabled)StartLogout();else logoutStatus.Text="Status: seleção cancelada/cliente mudou";return;}
                Rectangle r=overlay.Selected;
                currentProfile.Tools.LogoutRegion=new NormalizedClientRectangle{Set=true,X=(float)r.X/client.Width,Y=(float)r.Y/client.Height,W=(float)r.Width/client.Width,H=(float)r.Height/client.Height,ReferenceWidth=client.Width,ReferenceHeight=client.Height};
                string error;if(!Store.Save(cfg,out error))logoutStatus.Text="Status: região aplicada, persistência falhou — "+ShortError(error);else logoutStatus.Text="Status: região selecionada";
            }
            if(wasEnabled)StartLogout();
            UpdateToolsUi();
        }
        void SelectAlarmRegion(){SelectAlarmRegion(true);}
        void SelectAlarmRegion(bool resumeIfEnabled){
            bool wasEnabled=resumeIfEnabled&&alarmEnable!=null&&alarmEnable.Checked;
            if(automationSupervisor.BlocksNonHealStarts&&!resumeTransition){SelectionBlockedStatus(alarmStatus);return;}
            StopAlarm("seleção de região");
            Rectangle client;if(!TrainerClient(out client)){if(wasEnabled)StartAlarm();else alarmStatus.Text="Status: cliente inválido — zero input";return;}
            long expected=Interlocked.Read(ref generation);
            Log("Alarme (battle): arraste a box da área do battle vazia; se aparecer alguém, apita. Esc/F12 cancela.");
            using(ClientSelectionOverlay overlay=new ClientSelectionOverlay(client,"região do alarme",8,8,"Alarme (battle): arraste a box ao redor da área do battle VAZIA. Se aparecer alguém, apita. Esc/F12 cancela.")){
                activeOverlay=overlay;DialogResult result=overlay.ShowDialog(this);activeOverlay=null;
                Rectangle now;
                if(result!=DialogResult.OK||expected!=Interlocked.Read(ref generation)||!TrainerClient(out now)||now!=client){if(wasEnabled)StartAlarm();else alarmStatus.Text="Status: seleção cancelada/cliente mudou";return;}
                Rectangle r=overlay.Selected;
                currentProfile.Tools.AlarmRegion=new NormalizedClientRectangle{Set=true,X=(float)r.X/client.Width,Y=(float)r.Y/client.Height,W=(float)r.Width/client.Width,H=(float)r.Height/client.Height,ReferenceWidth=client.Width,ReferenceHeight=client.Height};
                string error;if(!Store.Save(cfg,out error))alarmStatus.Text="Status: região aplicada, persistência falhou — "+ShortError(error);else alarmStatus.Text="Status: região selecionada";
            }
            if(wasEnabled)StartAlarm();
            UpdateToolsUi();
        }
        // ---- Move (aba Tools): vigia a região do battle como o Alarme e, a
        // cada mudança, envia DOIS macros de tecla única em sequência:
        // tecla1 → intervalo1 → tecla2 → intervalo2. Continua vigiando e
        // re-dispara (decisão do usuário 1-a).
        void SetMoveEnable(bool value){
            if(value&&!editionGate.IsAllowed(LicenseModule.Tools)){moveEnabled=false;if(moveStatus!=null)moveStatus.Text="Status: "+EditionGate.BlockMessage;value=false;}
            else if(value&&automationSupervisor.BlocksNonHealStarts&&!resumeTransition){moveEnabled=false;if(moveStatus!=null)moveStatus.Text="Status: Pausado";value=false;}
            else moveEnabled=value;
            if(moveEnable!=null&&moveEnable.Checked!=value){loadingUi=true;try{moveEnable.Checked=value;}finally{loadingUi=false;}}
        }
        void MoveEnableChanged(object sender,EventArgs e){
            if(loadingUi||currentProfile==null)return;
            moveEnabled=moveEnable.Checked;
            if(moveEnabled){StopMove2("Move 1 iniciado",false,false);StartMove();}else StopMove("checkbox desmarcada",false,false);
            SyncTools();string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar Move: "+ShortError(error));
        }
        void StartMove(){
            if(EditionBlocked(LicenseModule.Tools,moveStatus,"Move")){SetMoveEnable(false);return;}
            if(automationSupervisor.BlocksNonHealStarts&&!resumeTransition){SetMoveEnable(false);if(moveStatus!=null)moveStatus.Text="Status: início bloqueado durante Pause/Fault";return;}
            SyncTools();
            Rectangle client;uint pid;
            if(!profileActive||!Valid(target,out pid)||pid!=targetPid||!Native.Client(target,out client)){SetMoveEnable(false);moveStatus.Text="Status: alvo/perfil inválido — zero input";return;}
            ToolsSettings t=currentProfile.Tools;
            if(t.Move==null)t.Move=new MoveSettings();
            if(t.Move.Region==null||!t.Move.Region.Set){
                SelectMoveRegion(false);
                t=currentProfile.Tools;
                if(t.Move==null)t.Move=new MoveSettings();
                if(t.Move.Region==null||!t.Move.Region.Set){SetMoveEnable(false);moveStatus.Text="Status: seleção cancelada — marque e selecione a região do Move";return;}
            }
            // Tecla única (como General): resolve o VK a partir do nome digitado.
            string n1=t.Move.Key1Name!=null?t.Move.Key1Name.Trim():"",n2=t.Move.Key2Name!=null?t.Move.Key2Name.Trim():"";
            int v1=GeneralController.KeyVkFor(n1),v2=GeneralController.KeyVkFor(n2);
            if(v1<0||v2<0){SetMoveEnable(false);moveStatus.Text="Status: tecla inválida — use F1-F12, A-Z, 0-9 ou teclas especiais";return;}
            operationCancelled=false;
            long expected=Interlocked.Read(ref generation);
            string error;
            if(!moveController.Start(target,targetPid,client,t.Move.Region,t.Move.Sensitivity,t.Move.CooldownMs,(ushort)v1,t.Move.Interval1Ms,(ushort)v2,t.Move.Interval2Ms,expected,
                delegate{return Interlocked.Read(ref generation);},
                delegate{return operationCancelled||!moveEnabled||automationSupervisor.BlocksNonHealStarts;},
                out error)){
                SetMoveEnable(false);moveStatus.Text="Status: início recusado — "+error;return;
            }
            if(moveStatus!=null)moveStatus.Text="Status: vigiando região — a cada mudança envia tecla1 → intervalo1 → tecla2 → intervalo2";
            if(moveStatusTimer==null)moveStatusTimer=new System.Threading.Timer(MoveStatusTick,null,400,400);
            UpdateToolsUi();
        }
        bool StopMove(string why){return StopMove(why,false,true);}
        bool StopMove(string why,bool preserveIntent,bool persistIntent){
            if(!preserveIntent){SetMoveEnable(false);if(currentProfile!=null&&currentProfile.Tools!=null){if(currentProfile.Tools.Move==null)currentProfile.Tools.Move=new MoveSettings();currentProfile.Tools.Move.Enabled=false;}}
            if(moveStatusTimer!=null){moveStatusTimer.Dispose();moveStatusTimer=null;}
            bool ok=moveController.Stop();
            if(moveStatus!=null)moveStatus.Text=ok?"Status: parado — "+why:"Status: CRÍTICA — worker/cleanup Move pendente; STOP ALL tentará novamente";
            if(!preserveIntent&&persistIntent&&cfg!=null){string saveError;if(!Store.Save(cfg,out saveError))Log("Move desligado, mas persistência falhou: "+ShortError(saveError));}
            UpdateToolsUi();
            return ok;
        }// StopMove lifecycle concluído.
        void MoveStatusTick(object state){
            if(InvokeRequired){try{BeginInvoke(new Action(delegate{MoveStatusTick(state);}));}catch{}return;}
            uint observedPid;
            if(moveEnabled&&automationSupervisor.State==AutomationSupervisorState.Running&&(!profileActive||!TargetAlive(target,out observedPid)||observedPid!=targetPid)){StopMove("alvo invalidado");return;}
            if(moveController.IsRunning&&moveStatus!=null){
                string lastError=moveController.LastError;
                if(lastError!=null&&lastError.Length>0)moveStatus.Text="Status: vigiando — "+lastError;
            }else if(moveEnabled&&automationSupervisor.State==AutomationSupervisorState.Running)StopMove("controller encerrado/alvo invalidado");
        }
        void MoveSensitivityChanged(object sender,EventArgs e){
            if(loadingUi||currentProfile==null)return;
            if(currentProfile.Tools.Move==null)currentProfile.Tools.Move=new MoveSettings();
            currentProfile.Tools.Move.Sensitivity=(int)moveSensitivity.Value;
            moveController.SetSensitivity((int)moveSensitivity.Value);
            string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar sensibilidade do Move: "+ShortError(error));
        }
        void MoveCooldownChanged(object sender,EventArgs e){
            if(loadingUi||currentProfile==null)return;
            if(currentProfile.Tools.Move==null)currentProfile.Tools.Move=new MoveSettings();
            currentProfile.Tools.Move.CooldownMs=(int)moveCooldown.Value;
            moveController.SetCooldownMs((int)moveCooldown.Value);
            string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar cooldown do Move: "+ShortError(error));
        }
        void MoveChanged(object sender,EventArgs e){
            if(loadingUi||currentProfile==null)return;
            SyncTools();string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar teclas/intervalos do Move: "+ShortError(error));
        }
        void SelectMoveRegion(){SelectMoveRegion(true);}
        void SelectMoveRegion(bool resumeIfEnabled){
            bool wasEnabled=resumeIfEnabled&&moveEnable!=null&&moveEnable.Checked;
            if(automationSupervisor.BlocksNonHealStarts&&!resumeTransition){SelectionBlockedStatus(moveStatus);return;}
            StopMove("seleção de região",true,false);
            Rectangle client;if(!TrainerClient(out client)){if(wasEnabled){SetMoveEnable(true);StartMove();}else moveStatus.Text="Status: cliente inválido — zero input";return;}
            long expected=Interlocked.Read(ref generation);
            Log("Move: arraste a box ao redor da região do battle a vigiar; a cada mudança envia tecla1 → intervalo1 → tecla2 → intervalo2. Esc/F12 cancela.");
            using(ClientSelectionOverlay overlay=new ClientSelectionOverlay(client,"região do Move",8,8,"Move: arraste a box ao redor da região do battle. A cada mudança envia tecla1 → intervalo1 → tecla2 → intervalo2. Esc/F12 cancela.")){
                activeOverlay=overlay;DialogResult result=overlay.ShowDialog(this);activeOverlay=null;
                Rectangle now;
                if(result!=DialogResult.OK||expected!=Interlocked.Read(ref generation)||!TrainerClient(out now)||now!=client){if(wasEnabled){SetMoveEnable(true);StartMove();}else moveStatus.Text="Status: seleção cancelada/cliente mudou";return;}
                Rectangle r=overlay.Selected;
                if(currentProfile.Tools.Move==null)currentProfile.Tools.Move=new MoveSettings();
                currentProfile.Tools.Move.Region=new NormalizedClientRectangle{Set=true,X=(float)r.X/client.Width,Y=(float)r.Y/client.Height,W=(float)r.Width/client.Width,H=(float)r.Height/client.Height,ReferenceWidth=client.Width,ReferenceHeight=client.Height};
                string error;if(!Store.Save(cfg,out error))moveStatus.Text="Status: região aplicada, persistência falhou — "+ShortError(error);else moveStatus.Text="Status: região selecionada";
            }
            if(wasEnabled){SetMoveEnable(true);StartMove();}
            UpdateToolsUi();
        }
        // ---- Move 2 (Targeting): vigia uma região de BATTLE separada. Quando o
        // conteúdo muda (monstro), envia a tecla de ataque (espaço) repetidamente;
        // quando volta ao original, executa a sequência de move (tecla1→tecla2).
        void SetMove2Enable(bool value){
            if(value&&!editionGate.IsAllowed(LicenseModule.Tools)){move2Enabled=false;if(move2Status!=null)move2Status.Text="Status: "+EditionGate.BlockMessage;value=false;}
            else if(value&&automationSupervisor.BlocksNonHealStarts&&!resumeTransition){move2Enabled=false;if(move2Status!=null)move2Status.Text="Status: Pausado";value=false;}
            else move2Enabled=value;
            if(move2Enable!=null&&move2Enable.Checked!=value){loadingUi=true;try{move2Enable.Checked=value;}finally{loadingUi=false;}}
        }
        void Move2EnableChanged(object sender,EventArgs e){
            if(loadingUi||currentProfile==null)return;
            move2Enabled=move2Enable.Checked;
            if(move2Enabled){SetMoveEnable(false);StopMove("Move 2 iniciado",false,false);StartMove2();}else StopMove2("checkbox desmarcada");
            SyncTools();string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar Move 2: "+ShortError(error));
        }
        void StartMove2(){
            if(EditionBlocked(LicenseModule.Tools,move2Status,"Move 2 (Targeting)")){SetMove2Enable(false);return;}
            if(automationSupervisor.BlocksNonHealStarts&&!resumeTransition){SetMove2Enable(false);if(move2Status!=null)move2Status.Text="Status: início bloqueado durante Pause/Fault";return;}
            if(!move2FiredWired){move2FiredWired=true;move2Controller.Fired+=delegate(string m){Log("Move 2: "+m);};}
            SyncTools();
            Rectangle client;uint pid;
            if(!profileActive||!Valid(target,out pid)||pid!=targetPid||!Native.Client(target,out client)){SetMove2Enable(false);move2Status.Text="Status: alvo/perfil inválido — zero input";return;}
            ToolsSettings t=currentProfile.Tools;
            if(t.Move==null)t.Move=new MoveSettings();
            if(t.Move.TargetingRegion==null||!t.Move.TargetingRegion.Set){
                SelectMove2Region(false);
                t=currentProfile.Tools;
                if(t.Move==null)t.Move=new MoveSettings();
                if(t.Move.TargetingRegion==null||!t.Move.TargetingRegion.Set){SetMove2Enable(false);move2Status.Text="Status: seleção cancelada — selecione a região do battle";return;}
            }
            string an=t.Move.TargetingAttackKeyName!=null?t.Move.TargetingAttackKeyName.Trim():"",n1=t.Move.Key1Name!=null?t.Move.Key1Name.Trim():"",n2=t.Move.Key2Name!=null?t.Move.Key2Name.Trim():"";
            int av=GeneralController.KeyVkFor(an),v1=GeneralController.KeyVkFor(n1),v2=GeneralController.KeyVkFor(n2);
            if(av<0||v1<0||v2<0){SetMove2Enable(false);move2Status.Text="Status: tecla inválida — use F1-F12, A-Z, 0-9 ou teclas especiais";return;}
            operationCancelled=false;
            long expected=Interlocked.Read(ref generation);
            string error;
            if(!move2Controller.Start(target,targetPid,client,t.Move.TargetingRegion,(ushort)av,t.Move.TargetingAttackIntervalMs,(ushort)v1,t.Move.Interval1Ms,(ushort)v2,t.Move.Interval2Ms,t.Move.TargetingMoveIntervalMs,t.Move.Sensitivity,expected,
                delegate{return Interlocked.Read(ref generation);},
                delegate{return operationCancelled||!move2Enabled||automationSupervisor.BlocksNonHealStarts;},
                out error)){
                SetMove2Enable(false);move2Status.Text="Status: início recusado — "+error;return;
            }
            if(move2Status!=null)move2Status.Text="Status: vigiando battle — mudou? espaço; voltou? move (tecla1→tecla2)";
            if(move2StatusTimer==null)move2StatusTimer=new System.Threading.Timer(Move2StatusTick,null,400,400);
            UpdateToolsUi();
        }
        bool StopMove2(string why){return StopMove2(why,false,true);}
        bool StopMove2(string why,bool preserveIntent,bool persistIntent){
            if(!preserveIntent){SetMove2Enable(false);if(currentProfile!=null&&currentProfile.Tools!=null){if(currentProfile.Tools.Move==null)currentProfile.Tools.Move=new MoveSettings();currentProfile.Tools.Move.TargetingEnabled=false;}}
            if(move2StatusTimer!=null){move2StatusTimer.Dispose();move2StatusTimer=null;}
            bool ok=move2Controller.Stop();
            if(move2Status!=null)move2Status.Text=ok?"Status: parado — "+why:"Status: CRÍTICA — worker/cleanup Move 2 pendente; STOP ALL tentará novamente";
            if(!preserveIntent&&persistIntent&&cfg!=null){string saveError;if(!Store.Save(cfg,out saveError))Log("Move 2 desligado, mas persistência falhou: "+ShortError(saveError));}
            UpdateToolsUi();
            return ok;
        }
        void Move2StatusTick(object state){
            if(InvokeRequired){try{BeginInvoke(new Action(delegate{Move2StatusTick(state);}));}catch{}return;}
            if(move2Controller.IsRunning&&move2Status!=null){
                string lastError=move2Controller.LastError;
                if(lastError!=null&&lastError.Length>0)move2Status.Text="Status: vigiando — "+lastError;
            }
        }
        void Move2Changed(object sender,EventArgs e){
            if(loadingUi||currentProfile==null)return;
            SyncTools();string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar Move 2: "+ShortError(error));
            if(move2Controller.IsRunning){SetMove2Enable(false);StartMove2();}
        }
        void SelectMove2Region(){SelectMove2Region(true);}
        void SelectMove2Region(bool resumeIfEnabled){
            bool wasEnabled=resumeIfEnabled&&move2Enable!=null&&move2Enable.Checked;
            if(automationSupervisor.BlocksNonHealStarts&&!resumeTransition){SelectionBlockedStatus(move2Status);return;}
            StopMove2("seleção de região do battle",true,false);
            Rectangle client;if(!TrainerClient(out client)){if(wasEnabled){SetMove2Enable(true);StartMove2();}else move2Status.Text="Status: cliente inválido — zero input";return;}
            long expected=Interlocked.Read(ref generation);
            Log("Move 2: arraste a box ao redor do battle a vigiar; quando mudar ataca com a tecla de ataque, quando voltar executa o move. Esc/F12 cancela.");
            using(ClientSelectionOverlay overlay=new ClientSelectionOverlay(client,"região do battle (Move 2)",8,8,"Move 2: arraste a box ao redor do battle. Mudou? ataca. Voltou? move. Esc/F12 cancela.")){
                activeOverlay=overlay;DialogResult result=overlay.ShowDialog(this);activeOverlay=null;
                Rectangle now;
                if(result!=DialogResult.OK||expected!=Interlocked.Read(ref generation)||!TrainerClient(out now)||now!=client){if(wasEnabled){SetMove2Enable(true);StartMove2();}else move2Status.Text="Status: seleção cancelada/cliente mudou";return;}
                Rectangle r=overlay.Selected;
                if(currentProfile.Tools.Move==null)currentProfile.Tools.Move=new MoveSettings();
                currentProfile.Tools.Move.TargetingRegion=new NormalizedClientRectangle{Set=true,X=(float)r.X/client.Width,Y=(float)r.Y/client.Height,W=(float)r.Width/client.Width,H=(float)r.Height/client.Height,ReferenceWidth=client.Width,ReferenceHeight=client.Height};
                string error;if(!Store.Save(cfg,out error))move2Status.Text="Status: região aplicada, persistência falhou — "+ShortError(error);else move2Status.Text="Status: região selecionada";
            }
            if(wasEnabled){SetMove2Enable(true);StartMove2();}
            UpdateToolsUi();
        }
        // ---- Walk (aba Tools): loop infinito de setas (etapas 1..6, na ordem).
        void SetWalkEnable(bool value){
            if(value&&!editionGate.IsAllowed(LicenseModule.Tools)){walkEnabled=false;if(walkStatus!=null)walkStatus.Text="Status: "+EditionGate.BlockMessage;value=false;}
            else if(value&&automationSupervisor.BlocksNonHealStarts&&!resumeTransition){walkEnabled=false;if(walkStatus!=null)walkStatus.Text="Status: Pausado";value=false;}
            else walkEnabled=value;
            if(walkEnable!=null&&walkEnable.Checked!=value){loadingUi=true;try{walkEnable.Checked=value;}finally{loadingUi=false;}}
        }
        void WalkEnableChanged(object sender,EventArgs e){
            if(loadingUi||currentProfile==null)return;
            walkEnabled=walkEnable.Checked;
            if(walkEnabled)StartWalk();else StopWalk("checkbox desmarcada",false,false);
            SyncTools();string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar Walk: "+ShortError(error));
        }
        void StartWalk(){
            if(EditionBlocked(LicenseModule.Tools,walkStatus,"Walk")){SetWalkEnable(false);return;}
            if(automationSupervisor.BlocksNonHealStarts&&!resumeTransition){SetWalkEnable(false);if(walkStatus!=null)walkStatus.Text="Status: inicio bloqueado durante Pause/Fault";return;}
            SyncTools();
            uint pid;
            if(!profileActive||!Valid(target,out pid)||pid!=targetPid){SetWalkEnable(false);walkStatus.Text="Status: alvo/perfil invalido - zero input";return;}
            ToolsSettings t=currentProfile.Tools;
            if(t.Walk==null)t.Walk=new WalkSettings();
            t.Walk.Normalize();
            // Teclas so podem ser as 4 setas; invalida -> desativa a etapa.
            for(int i=0;i<6;i++){
                WalkStep s=t.Walk.Steps[i];
                int v=GeneralController.KeyVkFor(s.KeyName);
                if(v!=0x25&&v!=0x26&&v!=0x27&&v!=0x28){s.Enabled=false;s.KeyVk=0x26;s.KeyName="Up";}
                else s.KeyVk=v;
            }
            operationCancelled=false;
            long expected=Interlocked.Read(ref generation);
            string error;
            if(!walkController.Start(target,targetPid,t.Walk,expected,
                delegate{return Interlocked.Read(ref generation);},
                delegate{return operationCancelled||!walkEnabled||automationSupervisor.BlocksNonHealStarts;},
                out error)){
                SetWalkEnable(false);walkStatus.Text="Status: inicio recusado - "+error;return;
            }
            if(walkStatus!=null)walkStatus.Text="Status: andando em loop - 1->2->3->4->5->6";
            if(walkStatusTimer==null)walkStatusTimer=new System.Threading.Timer(WalkStatusTick,null,400,400);
            UpdateToolsUi();
        }
        bool StopWalk(string why){return StopWalk(why,false,true);}
        bool StopWalk(string why,bool preserveIntent,bool persistIntent){
            if(!preserveIntent){SetWalkEnable(false);if(currentProfile!=null&&currentProfile.Tools!=null){if(currentProfile.Tools.Walk==null)currentProfile.Tools.Walk=new WalkSettings();currentProfile.Tools.Walk.Enabled=false;}}
            if(walkStatusTimer!=null){walkStatusTimer.Dispose();walkStatusTimer=null;}
            bool ok=walkController.Stop();
            if(walkStatus!=null)walkStatus.Text=ok?"Status: parado - "+why:"Status: CRITICA - worker/cleanup Walk pendente; STOP ALL tentara novamente";
            if(!preserveIntent&&persistIntent&&cfg!=null){string saveError;if(!Store.Save(cfg,out saveError))Log("Walk desligado, mas persistencia falhou: "+ShortError(saveError));}
            UpdateToolsUi();
            return ok;
        }
        void WalkStatusTick(object state){
            if(InvokeRequired){try{BeginInvoke(new Action(delegate{WalkStatusTick(state);}));}catch{}return;}
            uint observedPid;
            if(walkEnabled&&automationSupervisor.State==AutomationSupervisorState.Running&&(!profileActive||!Valid(target,out observedPid)||observedPid!=targetPid)){StopWalk("alvo invalidado");return;}
            if(walkController.IsRunning&&walkStatus!=null){
                string lastError=walkController.LastError;
                if(lastError!=null&&lastError.Length>0)walkStatus.Text="Status: andando - "+lastError;
            }else if(walkEnabled&&automationSupervisor.State==AutomationSupervisorState.Running)StopWalk("controller encerrado/alvo invalidado");
        }
        void WalkIntervalChanged(object sender,EventArgs e){
            if(loadingUi||currentProfile==null)return;
            if(currentProfile.Tools.Walk==null)currentProfile.Tools.Walk=new WalkSettings();
            currentProfile.Tools.Walk.StepIntervalMs=(int)walkStepInterval.Value;
            walkController.SetIntervalMs((int)walkStepInterval.Value);
            string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar intervalo do Walk: "+ShortError(error));
        }
        void WalkStepChanged(object sender,EventArgs e){
            if(loadingUi||currentProfile==null)return;
            SyncTools();string error;if(!Store.Save(cfg,out error))Log("Falha ao salvar etapas do Walk: "+ShortError(error));
            if(walkController.IsRunning)Log("Walk: etapas atualizadas; aplicam na proxima ativacao.");
        }
        static int WalkArrowIndex(string name){
            if(name==null)return -1;
            name=name.Trim();
            if(string.Equals(name,"Up",StringComparison.OrdinalIgnoreCase))return 0;
            if(string.Equals(name,"Down",StringComparison.OrdinalIgnoreCase))return 1;
            if(string.Equals(name,"Left",StringComparison.OrdinalIgnoreCase))return 2;
            if(string.Equals(name,"Right",StringComparison.OrdinalIgnoreCase))return 3;
            return -1;
        }
        void SelectFishingPoint(bool rod){if(automationSupervisor.BlocksNonHealStarts&&!resumeTransition){SelectionBlockedStatus(fishingStatus);return;}SetMaster(false);SetFishingEnable(false);StopFishing(true,rod?"seleção de ponto":"seleção de área");if(running)Stop("seleção do Auto Fishing");operationCancelled=false;Interlocked.Increment(ref generation);uint pid;Rectangle client;if(!profileActive||!Valid(target,out pid)||pid!=targetPid||!Native.Client(target,out client)){Log("Seleção recusada: anexe um DeusOld visível e não minimizado.");fishingStatus.Text="Status: alvo inválido para seleção";return;}long expected=Interlocked.Read(ref generation);if(rod){Log("Seleção de Fishing Rod: clique no ponto; Esc/F12 cancela.");using(PointSelectionOverlay overlay=new PointSelectionOverlay(client,"Fishing Rod")){activePointOverlay=overlay;DialogResult result=overlay.ShowDialog(this);activePointOverlay=null;if(result!=DialogResult.OK||operationCancelled){Log("Seleção de ponto cancelada; valor anterior preservado.");return;}uint currentPid;Rectangle now;if(expected!=Interlocked.Read(ref generation)||!Valid(target,out currentPid)||currentPid!=targetPid||!Native.Client(target,out now)||now!=client){Log("Seleção de ponto rejeitada: alvo/cliente mudou durante o overlay.");return;}Point p=overlay.Selected;currentProfile.Fishing.Rod=new NormalizedClientPoint{Set=true,X=client.Width<=1?0:(float)p.X/(client.Width-1),Y=client.Height<=1?0:(float)p.Y/(client.Height-1),ReferenceWidth=client.Width,ReferenceHeight=client.Height};}}else{Log("Seleção de Água/Mar: arraste uma box sobre o cliente (mínimo 8x8); Esc/F12 cancela.");using(ClientSelectionOverlay overlay=new ClientSelectionOverlay(client,"Água/Mar",8,8,"Água/Mar: arraste uma box (mínimo 8x8). Esc/F12 cancela.")){activeOverlay=overlay;DialogResult result=overlay.ShowDialog(this);activeOverlay=null;if(result!=DialogResult.OK||operationCancelled){Log("Seleção de área cancelada; valor anterior preservado.");return;}uint currentPid;Rectangle now;if(expected!=Interlocked.Read(ref generation)||!Valid(target,out currentPid)||currentPid!=targetPid||!Native.Client(target,out now)||now!=client){Log("Seleção de área rejeitada: alvo/cliente mudou durante o overlay.");return;}Rectangle r=overlay.Selected;if(r.Width<8||r.Height<8){Log("Seleção de área rejeitada: mínimo 8x8.");return;}currentProfile.Fishing.WaterArea=new NormalizedClientRectangle{Set=true,X=(float)r.X/client.Width,Y=(float)r.Y/client.Height,W=(float)r.Width/client.Width,H=(float)r.Height/client.Height,ReferenceWidth=client.Width,ReferenceHeight=client.Height};}}Save();UpdateFishingPointStates();fishingStatus.Text="Status: "+(rod?"Fishing Rod":"Água/Mar")+" salvo";Log((rod?"Fishing Rod":"Área Água/Mar")+" salvo em coordenadas normalizadas.");}
        AutoFishingSnapshot FishingSnapshot(){FishingSettings f=currentProfile.Fishing;long expected=Interlocked.Read(ref generation);return new AutoFishingSnapshot(target,targetPid,expected,f.Rod,f.WaterArea,f.RodToWaterDelayMs,f.CycleIntervalMs,f.CycleLimit,delegate{return Interlocked.Read(ref generation);},delegate{return fishingStopRequested||!fishingEnabled;},delegate{return running;},FishingStatusChanged);}
        void StartFishing(bool oneCycle){if(EditionBlocked(LicenseModule.AutoFishing,fishingStatus,"Auto Fishing"))return;if(automationSupervisor.BlocksNonHealStarts&&!resumeTransition){SelectionBlockedStatus(fishingStatus);return;}SyncFishing();if(!profileActive){Log("Auto Fishing recusado: nenhum perfil ativo.");return;}if(!fishingEnabled){Log("Auto Fishing recusado: marque Ativar.");return;}uint pid;if(!Valid(target,out pid)||pid!=targetPid){SetFishingEnable(false);Log("Auto Fishing recusado: alvo invalido; Ativar desligado.");return;}StopGeneral("Auto Fishing iniciado");SetSlimeEnable(false);StopSlime("Auto Fishing iniciado");SetMonkEnable(false);StopMonk("Auto Fishing iniciado");StopTrainer("Auto Fishing iniciado");fishingStopRequested=false;operationCancelled=false;string error;AutoFishingSnapshot snapshot=FishingSnapshot();bool started=oneCycle?fishingController.StartOneCycle(snapshot,out error):fishingController.Start(snapshot,out error);if(!started){SetFishingEnable(false);fishingStatus.Text="Status: inicio recusado - "+error;Log("Auto Fishing recusado: "+error);return;}UpdateFishingControls();Log(oneCycle?"Teste de 1 ciclo iniciado.":"Auto Fishing continuo iniciado em execucao ilimitada.");}
        void FishingStatusChanged(AutoFishingStatus value){Ui(delegate{fishingStatus.Text="Status: "+value.Message;if(value.Message.StartsWith("Água/Mar:",StringComparison.Ordinal))Log(value.Message);UpdateFishingControls();if(!value.Running&&value.Message.StartsWith("Auto Fishing encerrado:")&&value.Message.IndexOf("cancelado",StringComparison.OrdinalIgnoreCase)<0){SetFishingEnable(false);Log("Falha Auto Fishing: "+value.Message);}});}
        bool StopFishing(bool disableEnable,string why){fishingStopRequested=true;if(disableEnable)SetFishingEnable(false);if(disableEnable&&activeOverlay!=null&&!activeOverlay.IsDisposed)activeOverlay.Close();if(activePointOverlay!=null&&!activePointOverlay.IsDisposed)activePointOverlay.Close();bool stopped=fishingController.Stop();UpdateFishingControls();if(fishingStatus!=null)fishingStatus.Text=stopped?"Status: parado — "+why:"Status: CRÍTICA — worker/cleanup Fishing pendente; STOP ALL tentará novamente";if(!stopped)Log("CRÍTICA: Auto Fishing não confirmou parada/cleanup; estado preservado para retry.");return stopped;}
        bool Valid(IntPtr h,out uint pid) {pid=0;if(h==IntPtr.Zero||h==Handle||!Native.IsWindow(h)||!Native.IsWindowVisible(h)||Native.IsIconic(h))return false;Native.GetWindowThreadProcessId(h,out pid);return pid!=0;}
        // Alvo ainda vivo (janela existe e PID bate) mesmo minimizada/invisível:
        // o Move usa PostMessage (funciona em background) e o observador segue
        // tentando capturar; só deve parar em STOP ALL ou desmarcando a box.
        bool TargetAlive(IntPtr h,out uint pid) {pid=0;if(h==IntPtr.Zero||h==Handle||!Native.IsWindow(h))return false;Native.GetWindowThreadProcessId(h,out pid);return pid!=0;}
        Bitmap CaptureClient(out string err) { return CaptureClient(out err,false); }
        Bitmap CaptureClient(out string err,bool checkSize) {err="";uint pid;if(!Valid(target,out pid)||pid!=targetPid){err="alvo inválido/PID mudou";return null;}Rectangle r;if(!Native.Client(target,out r)){err="cliente indisponível";return null;}if(checkSize&&calibratedSize!=Size.Empty&&(r.Width!=calibratedSize.Width||r.Height!=calibratedSize.Height)){err="cliente redimensionado; recalibração obrigatória";return null;}try{Bitmap b=new Bitmap(r.Width,r.Height,PixelFormat.Format24bppRgb);using(Graphics g=Graphics.FromImage(b))g.CopyFromScreen(r.Location,Point.Empty,r.Size);return b;}catch(Exception ex){err="captura falhou: "+ex.Message;return null;}}
        bool BarContext(long expected,out Rectangle client,out Rectangle hpBounds,out Rectangle mpBounds,out string error){
            client=Rectangle.Empty;hpBounds=Rectangle.Empty;mpBounds=Rectangle.Empty;error="";uint pid;
            if(expected!=Interlocked.Read(ref generation)){error="geração mudou";return false;}
            if(recalibrating||!profileActive||cfg.HP==null||cfg.MP==null||!cfg.HP.Set||!cfg.MP.Set){error="geometria HP/MP indisponível";return false;}
            if(!Valid(target,out pid)||pid!=targetPid){error="alvo perdido/inválido";return false;}
            if(!Native.Client(target,out client)){error="cliente indisponível";return false;}
            string geometryError;if(!BarReader.TryGetBounds(client.Size,cfg.HP,out hpBounds,out geometryError)||!BarReader.TryGetBounds(client.Size,cfg.MP,out mpBounds,out geometryError)){error="geometria inválida: "+geometryError;return false;}
            return expected==Interlocked.Read(ref generation);
        }
        Bitmap CaptureBarRoi(Rectangle client,Rectangle barBounds,out Rectangle localBounds){
            Rectangle crop=barBounds;crop.Inflate(1,1);crop=Rectangle.Intersect(new Rectangle(Point.Empty,client.Size),crop);
            localBounds=new Rectangle(barBounds.X-crop.X,barBounds.Y-crop.Y,barBounds.Width,barBounds.Height);
            Bitmap image=new Bitmap(crop.Width,crop.Height,PixelFormat.Format24bppRgb);
            try{using(Graphics g=Graphics.FromImage(image))g.CopyFromScreen(client.X+crop.X,client.Y+crop.Y,0,0,crop.Size,CopyPixelOperation.SourceCopy);return image;}
            catch{image.Dispose();throw;}
        }
        bool ReadBarPair(long expected,out Reading hp,out Reading mp,out string error){
            hp=null;mp=null;error="";Rectangle client,hpBounds,mpBounds;
            if(!BarContext(expected,out client,out hpBounds,out mpBounds,out error))return false;
            Bitmap hpImage=null,mpImage=null;try{
                Rectangle hpLocal,mpLocal;hpImage=CaptureBarRoi(client,hpBounds,out hpLocal);
                Rectangle checkedClient,checkedHp,checkedMp;if(!BarContext(expected,out checkedClient,out checkedHp,out checkedMp,out error)||checkedClient!=client||checkedHp!=hpBounds||checkedMp!=mpBounds){error=error.Length==0?"alvo/cliente mudou durante captura":error;return false;}
                mpImage=CaptureBarRoi(client,mpBounds,out mpLocal);
                if(!BarContext(expected,out checkedClient,out checkedHp,out checkedMp,out error)||checkedClient!=client||checkedHp!=hpBounds||checkedMp!=mpBounds){error=error.Length==0?"alvo/cliente mudou durante captura":error;return false;}
                hp=BarReader.Read(hpImage,cfg.HP,hpLocal);mp=BarReader.Read(mpImage,cfg.MP,mpLocal);return true;
            }catch(Exception ex){error="captura ROI falhou: "+ex.Message;return false;}
            finally{if(hpImage!=null)hpImage.Dispose();if(mpImage!=null)mpImage.Dispose();}
        }
        void StartBarRefresh(){
            StopBarRefresh();long expected=Interlocked.Read(ref generation);Rectangle c,h,m;string error;if(!BarContext(expected,out c,out h,out m,out error))return;
            Interlocked.Exchange(ref refreshState,1);Interlocked.Exchange(ref refreshLoggedState,1);barRefreshTimer=new System.Threading.Timer(BarRefreshTick,null,500,500);
        }
        void StopBarRefresh(){System.Threading.Timer old=barRefreshTimer;barRefreshTimer=null;if(old!=null)old.Dispose();for(int i=0;i<200&&Interlocked.CompareExchange(ref tickBusy,0,0)!=0;i++)Thread.Sleep(5);Interlocked.Exchange(ref refreshState,0);Interlocked.Exchange(ref refreshLoggedState,0);}
        void BarRefreshTick(object state){
            // The 200 ms healer owns bar reads while running.  A shared guard also
            // closes the small transition race between the two timers.
            if(running||recalibrating||barRefreshTimer==null||Interlocked.CompareExchange(ref tickBusy,1,0)!=0)return;
            try{if(running||recalibrating||barRefreshTimer==null)return;long expected=Interlocked.Read(ref generation);Reading hp,mp;string error;
                if(!ReadBarPair(expected,out hp,out mp,out error)){RefreshReadState(false,error);return;}
                bool valid=hp!=null&&mp!=null&&hp.Valid&&mp.Valid;RefreshReadState(valid,valid?"":(hp!=null&&!hp.Valid?"HP "+hp.Error:"MP "+(mp==null?"ausente":mp.Error)));
                if(expected!=Interlocked.Read(ref generation))return;
                Ui(delegate{if(expected==Interlocked.Read(ref generation)&&!running&&!IsDisposed){ShowReading(true,hp,"Refresh HP",false);ShowReading(false,mp,"Refresh MP",false);}});
            }finally{Interlocked.Exchange(ref tickBusy,0);}
        }
        void RefreshReadState(bool valid,string reason){
            int next=valid?1:-1,previous=Interlocked.Exchange(ref refreshState,next),logged=Interlocked.CompareExchange(ref refreshLoggedState,0,0);if(previous==0||logged==next)return;
            long now=DateTime.UtcNow.Ticks,last=Interlocked.Read(ref lastRefreshStateLogTicks);if(now-last<TimeSpan.TicksPerSecond*2)return;Interlocked.Exchange(ref lastRefreshStateLogTicks,now);Interlocked.Exchange(ref refreshLoggedState,next);
            Ui(delegate{Log(valid?"Refresh HP/MP recuperado; captura ROI read-only retomada.":"Refresh HP/MP pausado/inválido: "+ShortError(reason));});
        }
        void DetectBars(){if(recalibrating){Log("Detecção automática rejeitada: outra detecção/calibração está ativa.");return;}SetMaster(false);bool wasRunning=running;operationCancelled=false;recalibrating=true;running=false;if(wasRunning)Stop("detecção automática solicitada");lock(monitorGate){}try{uint pid;if(operationCancelled)return;if(!Valid(target,out pid)||pid!=targetPid){Log("Detecção automática recusada: selecione um DeusOld visível e não minimizado.");return;}string err;Bitmap shot=CaptureClient(out err,false);if(shot==null){Log("Detecção automática falhou: "+err+". Calibração anterior preservada; use o fallback manual.");return;}using(shot){if(operationCancelled)return;Bar hp,mp;string diagnosis;if(!BarDetector.Detect(shot,out hp,out mp,out diagnosis)){Log("Detecção automática não aplicou alterações: "+diagnosis+". Calibração anterior preservada; use o fallback manual.");RefreshUi();return;}if(operationCancelled)return;/* Aplicação atômica: somente após HP e MP confirmados. */cfg.HP=hp;cfg.MP=mp;calibratedSize=shot.Size;cfg.CalibWidth=shot.Width;cfg.CalibHeight=shot.Height;bool persisted=Save();Reading hr=BarReader.Read(shot,hp),mr=BarReader.Read(shot,mp);ShowReading(true,hr,"HP detectada automaticamente: preenchida "+hr.Percent+"%, vazia "+(100-hr.Percent)+"%, classe "+hp.ColorClass+", confiança "+hp.Confidence+"%");ShowReading(false,mr,"MP detectada automaticamente: preenchida "+mr.Percent+"%, vazia "+(100-mr.Percent)+"%, classe "+mp.ColorClass+", confiança "+mp.Confidence+"%");Log("Detecção automática "+(persisted?"salva":"aplicada, mas não persistida")+"; largura interna HP="+(int)(hp.W*shot.Width)+"px, MP="+(int)(mp.W*shot.Width)+"px; monitoramento permanece parado.");RefreshUi();}}finally{lock(monitorGate){recalibrating=false;}}}
        void SelectBar(bool life) {bool wasRunning=running;operationCancelled=false;recalibrating=true;running=false;if(wasRunning)Stop("seleção de barra iniciada");lock(monitorGate){}try{uint pid;if(operationCancelled)return;if(!Valid(target,out pid)||pid!=targetPid){Log("Seleção de "+(life?"Vida":"Mana")+" recusada: alvo inválido, oculto ou minimizado.");return;}Rectangle client;if(!Native.Client(target,out client)){Log("Seleção de barra recusada: área cliente indisponível.");return;}Log("Seleção direta de "+(life?"Vida":"Mana")+" aberta sobre o DeusOld. Arraste dentro do cliente; Escape cancela.");using(ClientSelectionOverlay overlay=new ClientSelectionOverlay(client,life?"Vida":"Mana")){activeOverlay=overlay;if(overlay.ShowDialog(this)!=DialogResult.OK||operationCancelled){Log("Seleção de "+(life?"Vida":"Mana")+" cancelada; calibração anterior preservada.");return;}activeOverlay=null;string err;Bitmap shot=CaptureClient(out err,false);if(shot==null){Log("Seleção de "+(life?"Vida":"Mana")+" recusada após overlay: "+err);return;}using(shot){if(operationCancelled)return;Rectangle r=overlay.Selected;if(r.Width<8||r.Height<3||r.Left<0||r.Top<0||r.Right>shot.Width||r.Bottom>shot.Height){Log("Seleção de "+(life?"Vida":"Mana")+" recusada: retângulo fora da área cliente ou pequeno demais.");return;}Bar b;string colorError;if(!MakeBar(shot,r,life,out b,out colorError)){Log("Seleção de "+(life?"Vida":"Mana")+" rejeitada: "+colorError);return;}if(operationCancelled)return;if(life)cfg.HP=b;else cfg.MP=b;calibratedSize=shot.Size;cfg.CalibWidth=shot.Width;cfg.CalibHeight=shot.Height;bool persisted=Save();Log("Seleção direta de "+(life?"Vida":"Mana")+(persisted?" salva: ":" aplicada, mas não persistida: ")+r.X+","+r.Y+" "+r.Width+"x"+r.Height+" no cliente "+shot.Width+"x"+shot.Height+".");Reading read=BarReader.Read(shot,b);ShowReading(life,read,(life?"Vida":"Mana")+" identificada");RefreshUi();}}}finally{activeOverlay=null;lock(monitorGate){recalibrating=false;}}}
        bool MakeBar(Bitmap image,Rectangle r,bool life,out Bar b,out string error) { return BarDetector.TryCalibrate(image,r,life,out b,out error); }
        void ReconcileHealState(){if(!editionGate.IsAllowed(LicenseModule.Heal)){if(masterEnabled||master!=null&&master.Checked){masterEnabled=false;if(master!=null){loadingUi=true;try{master.Checked=false;}finally{loadingUi=false;}if(master.Text!="Start Heal")master.Text="Start Heal";}}SetHealStatus("Heal desativado — "+EditionGate.BlockMessage);return;}SetRuleControlsEnabled(masterEnabled);if(!masterEnabled){if(running)Stop("Heal desmarcado");SetHealStatus("Heal desativado");return;}SyncRules();string waiting="";uint p=0;if(!profileActive||currentProfile==null)waiting="perfil ativo";else if(target==IntPtr.Zero||targetPid==0||!Valid(target,out p)||p!=targetPid)waiting="alvo HWND/PID válido";else if(cfg.HP==null||cfg.MP==null||!cfg.HP.Set||!cfg.MP.Set)waiting="calibração HP/MP";else if(ActiveRuleCount()==0)waiting="ao menos uma regra ativa";else if(recalibrating)waiting="calibração em andamento";if(waiting.Length>0){if(running)Stop("pré-condição Heal perdida");SetHealStatus("Heal aguardando: "+waiting);return;}if(running){SetHealStatus("Heal ativo");return;}Start();}
        void SetHealStatus(string text){if(healStatus!=null)healStatus.Text=text;else if(last[0]!=null)last[0].Text=text;Log(text);}
        void Start(){if(!editionGate.IsAllowed(LicenseModule.Heal)){Log("Heal: "+EditionGate.BlockMessage);if(healStatus!=null)healStatus.Text="Heal — "+EditionGate.BlockMessage;return;}SyncRules();if(running){SetHealStatus("Heal ativo");return;}string acquireError;long expected=Interlocked.Read(ref generation);if(!spellInputController.Start(expected,delegate{return StopSpellsOwned("transição global");},out acquireError)){running=false;SetHealStatus("Heal aguardando: início falhou — "+acquireError);return;}lock(monitorGate){if(timer!=null)timer.Dispose();operationCancelled=false;running=true;timer=new System.Threading.Timer(Tick,null,0,200);}for(int i=0;i<3;i++){Rule r=currentProfile.Rules[i];UiLast(i,r.Active?"aguardando":"inativa");if(r.Active)Log("Heal "+(i+1)+" ativo: "+KeyText(r)+" | Vida <= "+r.HpThresholdPercent+"% | Mana "+r.ManaMode+" "+r.MinimumMana+" | "+r.Cooldown+" ms.");}SetHealStatus("Heal ativo");Log("Heal iniciado em coexistência com o modo não-Heal ativo para o perfil "+currentProfile.Name+".");}
        bool StopSpellsOwned(string why){running=false;operationCancelled=true;lock(monitorGate){if(timer!=null){timer.Dispose();timer=null;}}bool released=spellInputController.Stop();Log(released?"Monitoramento/Magias parado: "+why:"CRÍTICA: Magias não confirmou cleanup; owner preservado — "+why);return released;}
        void Stop(string why){StopSpellsOwned(why);}
        void StopAllF12(){automationSupervisor.StopAll();bool hadWork=running||recalibrating||pushLootController.IsRunning||eatFoodController.IsRunning||alarmController.IsRunning||logoutController.IsRunning||moveController.IsRunning||move2Controller.IsRunning||walkController.IsRunning||fishingController.IsRunning||trainerRunning||slimeController.IsRunning||monkController.IsRunning||generalController.IsRunning||activeOverlay!=null||activePointOverlay!=null;StopBarRefresh();SetMaster(false);SetFishingEnable(false);SetSlimeEnable(false);SetMonkEnable(false);SetGeneralEnableAll(false);operationCancelled=true;fishingStopRequested=true;Interlocked.Increment(ref generation);if(activeOverlay!=null&&!activeOverlay.IsDisposed)activeOverlay.Close();if(activePointOverlay!=null&&!activePointOverlay.IsDisposed)activePointOverlay.Close();bool pushStopped=StopPushLoot("STOP ALL");bool eatStopped=StopEatFood("STOP ALL");bool alarmStopped=StopAlarm("STOP ALL");bool logoutStopped=StopLogout("STOP ALL");bool moveStopped=StopMove("STOP ALL");bool move2Stopped=StopMove2("STOP ALL");bool walkStopped=StopWalk("STOP ALL");bool spellsStopped=StopSpellsOwned("STOP ALL");bool fishingStopped=StopFishing(true,"STOP ALL");bool slimeStopped=StopSlime("STOP ALL");bool monkStopped=StopMonk("STOP ALL");bool trainerReleased=StopTrainer("STOP ALL");bool generalStopped=StopGeneral("STOP ALL");string coordinatorError;bool globalStopped=AutomationRuntime.Coordinator.CancelAll(out coordinatorError);if(!pushStopped||!spellsStopped||!fishingStopped||!trainerReleased||!slimeStopped||!monkStopped||!generalStopped||!eatStopped||!alarmStopped||!logoutStopped||!moveStopped||!move2Stopped||!walkStopped)Log("STOP ALL: CRÍTICA — parada/cleanup pendente:"+(!pushStopped?" Push Loot":"")+(!spellsStopped?" Heal":"")+(!fishingStopped?" Fishing":"")+(!trainerReleased?" Trainer":"")+(!slimeStopped?" Slime":"")+(!monkStopped?" Monk":"")+(!generalStopped?" General":"")+(!eatStopped?" Eat Food":"")+(!alarmStopped?" Alarme":"")+(!logoutStopped?" Deslogar Char":"")+(!moveStopped?" Move":"")+(!move2Stopped?" Move 2":"")+(!walkStopped?" Walk":"")+"; owner mantido.");else if(!globalStopped)Log("STOP ALL: owner preservado — "+coordinatorError);else Log(hadWork?"STOP ALL: módulos parados e input liberado":"STOP ALL: estado parado confirmado.");RefreshAutomationStateUi();}
        GlobalHotkeyModifiers PhysicalModifiers(){GlobalHotkeyModifiers m=GlobalHotkeyModifiers.None;if((Native.GetAsyncKeyState(0x11)&0x8000)!=0)m|=GlobalHotkeyModifiers.Ctrl;if((Native.GetAsyncKeyState(0x12)&0x8000)!=0)m|=GlobalHotkeyModifiers.Alt;if((Native.GetAsyncKeyState(0x10)&0x8000)!=0)m|=GlobalHotkeyModifiers.Shift;if((Native.GetAsyncKeyState(0x5B)&0x8000)!=0||(Native.GetAsyncKeyState(0x5C)&0x8000)!=0)m|=GlobalHotkeyModifiers.Win;return m;}
        void GlobalHotkeyTriggered(GlobalHotkeyAction action){if(action==GlobalHotkeyAction.PushLoot){if(!editionGate.IsAllowed(LicenseModule.Tools)){Ui(delegate{if(pushLootStatus!=null)pushLootStatus.Text="Status: "+EditionGate.BlockMessage;Log("Push Loot: "+EditionGate.BlockMessage);RefreshAutomationStateUi();});return;}Profile profile=currentProfile;if(profile==null||profile.Tools==null||profile.Tools.PushLoot==null||!profile.Tools.PushLoot.Enabled){Ui(delegate{if(pushLootStatus!=null)pushLootStatus.Text="Status: Push Loot ignorado — checkbox desmarcada";RefreshAutomationStateUi();});return;}PushLootRequest request;string capturedError;if(!TryCreatePushLootRequestSnapshot(out request,out capturedError)){Ui(delegate{if(pushLootStatus!=null)pushLootStatus.Text="Status: "+capturedError;RefreshAutomationStateUi();});return;}Ui(delegate{StartPushLootCaptured(request);RefreshAutomationStateUi();});return;}Ui(delegate{if(action==GlobalHotkeyAction.StopAll)StopAllF12();else if(action==GlobalHotkeyAction.PauseExceptHeal){string error;if(!automationSupervisor.Toggle(out error))Log("Pause/retomar: "+error);RefreshAutomationStateUi();}});}
        void RefreshAutomationStateUi(){if(InvokeRequired){BeginInvoke(new Action(RefreshAutomationStateUi));return;}UpdateFishingControls();UpdateTrainerUi();UpdatePushLootUi();UpdateToolsUi();UpdateGeneralUiState();bool starts=StartsAllowed(LicenseModule.Trainer);if(slimeEnable!=null)slimeEnable.Enabled=starts;if(monkEnable!=null)monkEnable.Enabled=starts;if(slimeTest!=null)slimeTest.Enabled=starts&&profileActive&&!trainerRunning&&!trainerInput.IsRunning&&!slimeController.IsRunning&&!monkController.IsRunning;RefreshHotkeyUi();RefreshNavigationActivity();}
        void StartPushLootCaptured(PushLootRequest request){if(EditionBlocked(LicenseModule.Tools,pushLootStatus,"Push Loot"))return;string error;if(!PushLootSnapshotCurrent(request,out error)){pushLootStatus.Text="Status: "+error;return;}if(!pushLootController.Start(request,delegate(long op){Interlocked.Exchange(ref pushLootOperation,op);},out error))pushLootStatus.Text="Status: "+error;UpdatePushLootUi();}
        void Tick(object state) {if(!running||recalibrating||Interlocked.CompareExchange(ref tickBusy,1,0)!=0)return;try{lock(monitorGate){if(!running||recalibrating)return;TickWork();}}finally{Interlocked.Exchange(ref tickBusy,0);}}
        void TickWork() {long expected=Interlocked.Read(ref generation);if(!MasterValid(expected))return;string err;Reading hp,mp;if(!ReadBarPair(expected,out hp,out mp,out err)){Ui(delegate{SetMaster(false);Stop("captura ROI bloqueada: "+err);});return;}if(!MasterValid(expected))return;Ui(delegate{ShowReading(true,hp,"Leitura HP",false);ShowReading(false,mp,"Leitura MP",false);});DateTime now=DateTime.Now;long nowTicks=DateTime.UtcNow.Ticks;for(int i=0;i<3;i++){if(!MasterValid(expected))return;Rule r=currentProfile.Rules[i];HealRuleEvaluation evaluation=HealRuleEvaluator.Evaluate(r,hp,mp,now);if(!evaluation.Eligible){RuleStatus(i,evaluation.Reason,nowTicks);continue;}if(nowTicks<sendFailureBackoffUntil[i]){RuleStatus(i,"falha de envio (backoff)",nowTicks);break;}UiLast(i,"enviando");string failure;if(Send(r,expected,out failure)){r.Last=now;sendFailureBackoffUntil[i]=0;RuleStatus(i,"enviada",nowTicks);}else{sendFailureBackoffUntil[i]=nowTicks+TimeSpan.TicksPerSecond*2;RuleStatus(i,"falha de envio: "+failure,nowTicks);}break;}}
        void RuleStatus(int i,string reason,long nowTicks){UiLast(i,reason);bool changed=!string.Equals(lastRuleReason[i],reason,StringComparison.Ordinal);if(changed||nowTicks-lastRuleLogTicks[i]>=TimeSpan.TicksPerSecond*2){lastRuleReason[i]=reason;lastRuleLogTicks[i]=nowTicks;Ui(delegate{Log("Heal "+(i+1)+": "+reason+".");});}}
        bool MasterValid(long expected){return masterEnabled&&profileActive&&running&&spellInputController.IsActive&&!recalibrating&&Interlocked.Read(ref generation)==expected;}
        void MarkGeometryValidated(Size size,string note){Bar[] bars={cfg.HP,cfg.MP};for(int i=0;i<bars.Length;i++){bars[i].GeometryValid=true;bars[i].ValidationWidth=size.Width;bars[i].ValidationHeight=size.Height;bars[i].ValidationNote=note;}}
        bool EnsureGeometryForSize(Bitmap image,out string error) { error=""; if(calibratedSize.IsEmpty){calibratedSize=image.Size;return true;} if(calibratedSize==image.Size)return true; Reading h=BarReader.Read(image,cfg.HP),m=BarReader.Read(image,cfg.MP); if(h.Valid&&m.Valid&&h.Confidence>=45&&m.Confidence>=45){calibratedSize=image.Size;MarkGeometryValidated(image.Size,"normalizada validada");Log("Cliente redimensionado para "+image.Width+"x"+image.Height+"; geometria normalizada validada.");return true;}string key=image.Width+"x"+image.Height;if(resizeRedetectAttempted.Add(key)){Bar nh,nm;string diagnosis;if(BarDetector.Detect(image,out nh,out nm,out diagnosis)){Reading ah=BarReader.Read(image,nh),am=BarReader.Read(image,nm);if(ah.Valid&&am.Valid&&ah.Confidence>=45&&am.Confidence>=45){cfg.HP=nh;cfg.MP=nm;calibratedSize=image.Size;cfg.CalibWidth=image.Width;cfg.CalibHeight=image.Height;MarkGeometryValidated(image.Size,"redetecção automática validada");Save();Log("Geometria redimensionada inválida; par automático reaplicado: "+diagnosis);return true;}error="redetecção encontrou molduras, mas o vazio direito não validou; use fallback manual";return false;}error="geometria escalada inválida e redetecção falhou ("+diagnosis+"); use fallback manual";return false;}error="geometria inválida neste tamanho; redetecção já tentou. Use fallback manual";return false; }
        bool Send(Rule r,long expected,out string failure){failure="";uint p;Keys key=(Keys)r.Key;int code=(int)(key&Keys.KeyCode);if(code==Native.VK_F12){failure="F12 reservado";return false;}if(!MasterValid(expected)||!Valid(target,out p)||p!=targetPid){failure="bloqueado por Enable/perfil/alvo";return false;}if(!Native.SetForegroundWindow(target)){failure="falha de foco; alvo pode estar bloqueado por integridade/UIPI";return false;}Thread.Sleep(35);if(!MasterValid(expected)||Native.GetForegroundWindow()!=target){failure="falha de foco ou geração alterada";return false;}bool control=(key&Keys.Control)!=0,alt=(key&Keys.Alt)!=0,shift=(key&Keys.Shift)!=0;return spellInputController.Send((ushort)code,control,alt,shift,delegate{return MasterValid(expected)&&Native.GetForegroundWindow()==target;},out failure);}
        void Ui(Action a){try{if(IsHandleCreated)BeginInvoke(a);}catch{}}
        void UiLast(int i,string t){Ui(delegate{last[i].Text=t;});}
        void ShowReading(bool life,Reading r,string prefix){ShowReading(life,r,prefix,true);}
        static string ReadingSource(Bar bar){string source=bar==null?"":bar.Origin;if(string.IsNullOrEmpty(source))return bar!=null&&bar.AutoDetected?"automático":"manual";if(source.Equals("auto",StringComparison.OrdinalIgnoreCase)||source.Equals("automática",StringComparison.OrdinalIgnoreCase))return "automático";return source.ToLowerInvariant();}
        static string ConsolidatedReading(Bar bar,Reading r){string source=ReadingSource(bar);if(r==null||!r.Valid)return "leitura inválida — "+source;string value=r.Number!=null&&r.Number.Valid?r.Number.Current+"/"+r.Number.Maximum:"número indisponível";return value+" ("+r.Percent+"%) — "+source;}
        void ShowReading(bool life,Reading r,string prefix,bool writeLog){Bar bar=life?cfg.HP:cfg.MP;string display=ConsolidatedReading(bar,r);string text=r!=null&&r.Valid?display+" | vazio "+r.EmptyWidth+" / largura "+r.UsableWidth+" | confiança geometria "+r.Confidence+"%":display+" | "+(r==null?"resultado ausente":r.Error);if(r!=null&&r.Valid)text+=r.Number==null?" | resultado numérico ausente":r.Number.Valid?" | confiança número "+r.Number.Confidence+"%":" | "+r.Number.Error;string compact=r!=null&&r.Valid?(life?"Vida "+r.Percent+"%":"Mana "+r.Percent+"%"):(life?"Vida --":"Mana --");if(life){hpInfo.Text="HP: "+text;hpState.Text=compact;}else{mpInfo.Text="MP: "+text;mpState.Text=compact;}if(writeLog)Log(prefix+": "+text);}
        void SyncRules(){if(currentProfile==null)return;for(int i=0;i<3;i++){currentProfile.Rules[i].Active=active[i].Checked;currentProfile.Rules[i].HpThresholdPercent=(int)threshold[i].Value;currentProfile.Rules[i].ManaMode=(ManaMode)manaMode[i].SelectedIndex;currentProfile.Rules[i].MinimumMana=(int)minimumMana[i].Value;currentProfile.Rules[i].Cooldown=(int)cooldown[i].Value;}}
        void RefreshUi(){Rectangle r;string s="Nenhum alvo selecionado.";if(target!=IntPtr.Zero&&Native.Client(target,out r))s="Alvo: "+Native.Title(target)+" | HWND 0x"+target.ToInt64().ToString("X")+" | cliente "+r.Width+" x "+r.Height;PopulateAttachCombo();PopulateProfileCombo();if(profileInfo!=null){profileInfo.Text=profileActive?currentProfile.Name:"Sem perfil";UpdateProfileInfoTooltip();}if(status!=null)status.Text="Barras: Vida "+BarState(cfg.HP)+" | Mana "+BarState(cfg.MP)+" | STOP "+HotkeyStatusText(globalHotkeyManager.Status(GlobalHotkeyAction.StopAll))+".";if(hpState!=null){if(string.IsNullOrEmpty(hpState.Text))hpState.Text=BarSelectionState(cfg.HP);if(string.IsNullOrEmpty(mpState.Text))mpState.Text=BarSelectionState(cfg.MP);}UpdateFishingPointStates();UpdateFishingControls();UpdateTrainerUi();UpdateGeneralUiState();RefreshHotkeyUi();UpdatePushLootUi();UpdateToolsUi();if(masterEnabled)ReconcileHealState();UpdateAccountMenuState();if(buyNowButton!=null)UpdateLicenseAreaUi();}
        string BarState(Bar b){return b.Set?"ok":"pendente";}
        string BarSelectionState(Bar b){if(!b.Set)return "não selecionado";return (calibratedSize.IsEmpty?"selecionado (validar)":"aguardando leitura")+" — "+ReadingSource(b);}
        bool Save(){SyncRules();SyncFishing();SyncTrainer();SyncTools();if(!SyncGeneral()){Log("Configuração não salva: corrija a tecla inválida em Macros gerais.");return false;}string error;if(Store.Save(cfg,out error)){Log("Configuração salva.");return true;}Log("Falha ao salvar configuração: "+ShortError(error));return false;}
        string ShortError(string error){if(string.IsNullOrEmpty(error))return "erro desconhecido";return error.Length>100?error.Substring(0,100):error;}
        void Log(string x){if(debug==null)return;debug.AppendText(DateTime.Now.ToString("HH:mm:ss.fff")+" "+x+Environment.NewLine);}
        protected override void WndProc(ref Message m){if(m.Msg==Native.WM_HOTKEY&&globalHotkeyManager.HandleHotkey(m.WParam.ToInt32()))return;base.WndProc(ref m);}
        protected override void OnFormClosing(FormClosingEventArgs e){StopBarRefresh();SetMaster(false);SetFishingEnable(false);SetSlimeEnable(false);SetMonkEnable(false);SetGeneralEnableAll(false);operationCancelled=true;fishingStopRequested=true;Interlocked.Increment(ref generation);if(activeOverlay!=null&&!activeOverlay.IsDisposed)activeOverlay.Close();if(activePointOverlay!=null&&!activePointOverlay.IsDisposed)activePointOverlay.Close();fishingController.Stop();StopEatFood("fechamento");StopAlarm("fechamento");StopLogout("fechamento");StopMove("fechamento");StopWalk("fechamento");StopSlime("fechamento");StopMonk("fechamento");StopTrainer("fechamento");StopGeneral("fechamento");base.OnFormClosing(e);}
        protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);if(!finalDisposeStarted&&hotkeysLoaded&&globalHotkeyManager!=null){string error;if(!globalHotkeyManager.ReRegisterAll(Handle,out error)&&error.Length>0)Log("Hotkeys: "+error);RefreshHotkeyUi();}}
        protected override void OnHandleDestroyed(EventArgs e){if(!finalDisposeStarted&&globalHotkeyManager!=null){string error;if(!globalHotkeyManager.ReRegisterAll(IntPtr.Zero,true,out error)&&error.Length>0)Log("Hotkeys cleanup: "+error);RefreshHotkeyUi();}base.OnHandleDestroyed(e);}
        protected override void Dispose(bool disposing){if(disposing&&!finalDisposeStarted){            finalDisposeStarted=true;StopLicenseReevaluationTimer();StopBarRefresh();StopProfileWatch();StopSpellsOwned("descarte definitivo");pushLootController.Dispose();eatFoodController.Dispose();alarmController.Dispose();if(alarmStatusTimer!=null){alarmStatusTimer.Dispose();alarmStatusTimer=null;}CancelLogoutSequence();logoutController.Dispose();if(logoutStatusTimer!=null){logoutStatusTimer.Dispose();logoutStatusTimer=null;}moveController.Dispose();if(moveStatusTimer!=null){moveStatusTimer.Dispose();moveStatusTimer=null;}move2Controller.Dispose();if(move2StatusTimer!=null){move2StatusTimer.Dispose();move2StatusTimer=null;}walkController.Dispose();if(walkStatusTimer!=null){walkStatusTimer.Dispose();walkStatusTimer=null;}fishingController.Dispose();slimeController.Dispose();monkController.Dispose();generalController.Dispose();trainerInput.Dispose();spellInputController.Dispose();globalHotkeyManager.Dispose();keyboardHook.Dispose();NavIconCache.DisposeAll();LogoCache.DisposeAll();if(appIcon!=null){try{appIcon.Dispose();}catch{}appIcon=null;}if(shellTooltip!=null){shellTooltip.Dispose();shellTooltip=null;}if(generalTooltip!=null){generalTooltip.Dispose();generalTooltip=null;}}base.Dispose(disposing);}
        protected override void OnShown(EventArgs e){base.OnShown(e);if(master!=null){master.CheckedChanged+=MasterHealChanged;TableLayoutPanel line=master.Parent as TableLayoutPanel;if(line!=null){healStatus=line.GetControlFromPosition(1,0) as Label;if(healStatus!=null)healStatus.Text="Heal desativado";}}if(!string.IsNullOrEmpty(cfg.TargetTitle))Log("Configuração carregada; alvo persistido requer nova seleção explícita.");RequireLoginIfNeeded();}
        void MasterHealChanged(object sender,EventArgs e){if(loadingUi)return;if(!GuardHealStartToggle(master))return;masterEnabled=master.Checked;if(masterEnabled&&running)return;ReconcileHealState();}
        protected override void OnClosed(EventArgs e){hotkeyCaptureCoordinator.Dispose();StopPushLoot("fechamento");base.OnClosed(e);}
        bool IAutomationSupervisorHost.GeneralRunning{get{return generalController.IsRunning;}}bool IAutomationSupervisorHost.FishingRunning{get{return fishingController.IsRunning;}}bool IAutomationSupervisorHost.SlimeRunning{get{return slimeController.IsRunning;}}bool IAutomationSupervisorHost.MonkRunning{get{return monkController.IsRunning;}}bool IAutomationSupervisorHost.MoveArmed{get{return moveEnabled||moveController.IsRunning;}}bool IAutomationSupervisorHost.WalkArmed{get{return walkEnabled||walkController.IsRunning;}}bool[] IAutomationSupervisorHost.GeneralEnables{get{bool[] x=new bool[4];for(int i=0;i<4;i++)x[i]=generalEnable[i]!=null&&generalEnable[i].Checked;return x;}}
        IntPtr IAutomationSupervisorHost.TargetHwnd{get{return target;}}uint IAutomationSupervisorHost.TargetPid{get{return targetPid;}}string IAutomationSupervisorHost.ProfileName{get{return currentProfile==null?"":currentProfile.Name;}}long IAutomationSupervisorHost.Generation{get{return Interlocked.Read(ref generation);}}
        bool IAutomationSupervisorHost.StopGeneralForPause(){return StopGeneralForPause();}bool IAutomationSupervisorHost.StopFishingForPause(){return StopFishingForPause();}bool IAutomationSupervisorHost.StopSlimeForPause(){return StopSlimeForPause();}bool IAutomationSupervisorHost.StopMonkForPause(){return StopMonkForPause();}        bool IAutomationSupervisorHost.StopTrainerForPause(){bool push=StopPushLoot("Pause exceto Heal");bool eat=StopEatFood("Pause exceto Heal");bool alarm=StopAlarm("Pause exceto Heal");bool logout=StopLogout("Pause exceto Heal");bool move=StopMove("Pause exceto Heal",true,false);bool walk=StopWalk("Pause exceto Heal",true,false);return StopTrainer("Pause exceto Heal")&&push&&eat&&alarm&&logout&&move&&walk;}
        void IAutomationSupervisorHost.CloseOverlays(){if(activeOverlay!=null&&!activeOverlay.IsDisposed)activeOverlay.Close();if(activePointOverlay!=null&&!activePointOverlay.IsDisposed)activePointOverlay.Close();}
        bool IAutomationSupervisorHost.Validate(AutomationResumePlan p,out string error){error="";if(p==null||p.Hwnd!=target||p.Pid!=targetPid||p.Generation!=Interlocked.Read(ref generation)||currentProfile==null||!string.Equals(p.Profile,currentProfile.Name,StringComparison.Ordinal)){error="alvo/PID/perfil/geração mudou";return false;}return true;}
        bool IAutomationSupervisorHost.StartGeneralFromPause(AutomationResumePlan p){return StartGeneralFromPause(p);}bool IAutomationSupervisorHost.StartFishingFromPause(AutomationResumePlan p){return StartFishingFromPause(p);}bool IAutomationSupervisorHost.StartSlimeFromPause(AutomationResumePlan p){return StartSlimeFromPause(p);}bool IAutomationSupervisorHost.StartMonkFromPause(AutomationResumePlan p){return StartMonkFromPause(p);}bool IAutomationSupervisorHost.StartMoveFromPause(AutomationResumePlan p){return StartMoveFromPause(p);}bool IAutomationSupervisorHost.StartWalkFromPause(AutomationResumePlan p){return StartWalkFromPause(p);}bool IAutomationSupervisorHost.StopGeneralForRollback(){return StopGeneralForPause();}bool IAutomationSupervisorHost.StopFishingForRollback(){return StopFishingForPause();}bool IAutomationSupervisorHost.StopSlimeForRollback(){return StopSlimeForPause();}bool IAutomationSupervisorHost.StopMonkForRollback(){return StopMonkForPause();}bool IAutomationSupervisorHost.StopMoveForRollback(){return StopMove("rollback da retomada",true,false);}bool IAutomationSupervisorHost.StopWalkForRollback(){return StopWalk("rollback da retomada",true,false);}
        bool StopGeneralForPause(){return StopGeneral("Pause exceto Heal");}
        bool StopFishingForPause(){return StopFishing(false,"Pause exceto Heal");}
        bool StopSlimeForPause(){bool enabled=slimeEnabled;bool ok=slimeController.Stop();if(ok&&slimeStatus!=null)slimeStatus.Text="Status: pausado";SetSlimeEnable(enabled);return ok;}
        bool StopMonkForPause(){bool enabled=monkEnabled;bool ok=monkController.Stop();if(ok&&monkStatus!=null)monkStatus.Text="Status: pausado";SetMonkEnable(enabled);return ok;}
        void RestoreGeneralEnables(AutomationResumePlan p){loadingUi=true;try{for(int i=0;i<4;i++)generalEnable[i].Checked=p.GeneralMacros!=null&&i<p.GeneralMacros.Length&&p.GeneralMacros[i];}finally{loadingUi=false;}}
        bool StartGeneralFromPause(AutomationResumePlan p){RestoreGeneralEnables(p);resumeTransition=true;try{return StartGeneral();}finally{resumeTransition=false;}}
        bool StartFishingFromPause(AutomationResumePlan p){SetFishingEnable(true);resumeTransition=true;try{StartFishing(false);return fishingController.IsRunning;}finally{resumeTransition=false;}}
        bool StartSlimeFromPause(AutomationResumePlan p){SetSlimeEnable(true);resumeTransition=true;try{StartSlime(false);return slimeController.IsRunning;}finally{resumeTransition=false;}}
        bool StartMonkFromPause(AutomationResumePlan p){SetMonkEnable(true);resumeTransition=true;try{StartMonk();return monkController.IsRunning;}finally{resumeTransition=false;}}
        bool StartMoveFromPause(AutomationResumePlan p){resumeTransition=true;try{SetMoveEnable(true);StartMove();return moveController.IsRunning;}finally{resumeTransition=false;}}
        bool StartWalkFromPause(AutomationResumePlan p){resumeTransition=true;try{SetWalkEnable(true);StartWalk();return walkController.IsRunning;}finally{resumeTransition=false;}}
    }
}
