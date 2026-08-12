using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace UOPilotNew {
    // Structural detector: it deliberately has no HP/MP colour knowledge.
    static class BarDetector {
        class EdgeRun { public int X, Width, Y; }
        class Candidate { public int X,Y,W,H,Score; }
        public static bool Detect(Bitmap image,out Bar hp,out Bar mp,out string diagnostic) {
            hp=null; mp=null; diagnostic="";
            if(image==null||image.Width<120||image.Height<35) { diagnostic="captura pequena demais para procurar molduras"; return false; }
            if(image.PixelFormat!=PixelFormat.Format24bppRgb) { using(Bitmap copy=new Bitmap(image.Width,image.Height,PixelFormat.Format24bppRgb)){using(Graphics g=Graphics.FromImage(copy))g.DrawImageUnscaled(image,0,0);return Detect(copy,out hp,out mp,out diagnostic);} }
            byte[] p; int stride; BitmapData d=null;
            try { d=image.LockBits(new Rectangle(0,0,image.Width,image.Height),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb); stride=d.Stride;p=new byte[Math.Abs(stride)*image.Height];Marshal.Copy(d.Scan0,p,0,p.Length); }
            catch(Exception ex) { diagnostic="não foi possível bloquear pixels: "+ex.Message; return false; }
            finally { if(d!=null)image.UnlockBits(d); }
            List<Candidate> bars=FindFrames(p,stride,image.Width,image.Height);
            Candidate a=null,b=null; int best=-1;
            for(int i=0;i<bars.Count;i++) for(int j=i+1;j<bars.Count;j++) { Candidate l=bars[i].X<bars[j].X?bars[i]:bars[j], r=l==bars[i]?bars[j]:bars[i];
                if(Math.Abs(l.Y-r.Y)>4||Math.Abs(l.H-r.H)>5)continue;
                int ratio=l.W*100/Math.Max(1,r.W); if(ratio<65||ratio>154)continue;
                if(r.X<l.X+l.W+4)continue; int score=l.Score+r.Score-Math.Abs(l.Y-r.Y)*8-Math.Abs(l.W-r.W)/2;
                if(score>best){best=score;a=l;b=r;}
            }
            if(a==null) { diagnostic=bars.Count==0?"nenhuma moldura horizontal contrastada foi encontrada na faixa superior":"molduras encontradas, mas não formam par HP à esquerda / MP à direita alinhado"; return false; }
            hp=Make(a,image.Size,"HP"); mp=Make(b,image.Size,"MP"); diagnostic="par HP/MP confirmado por moldura, contraste e geometria"; return true;
        }
        static List<Candidate> FindFrames(byte[] p,int stride,int w,int h) {
            int top=Math.Min(h*38/100,Math.Max(32,h/3)), minW=Math.Max(38,w/12); List<EdgeRun> edges=new List<EdgeRun>();
            // Horizontal frame strokes have a strong vertical contrast on both sides; no hue is inspected.
            for(int y=1;y<top-1;y++) { int x=0; while(x<w) { while(x<w&&!HorizontalEdge(p,stride,h,x,y))x++; int start=x; while(x<w&&HorizontalEdge(p,stride,h,x,y))x++; if(x-start>=minW) { EdgeRun e=new EdgeRun();e.X=start;e.Width=x-start;e.Y=y;edges.Add(e); } } }
            List<Candidate> result=new List<Candidate>();
            for(int i=0;i<edges.Count;i++) for(int j=i+1;j<edges.Count;j++) { EdgeRun topEdge=edges[i],bottomEdge=edges[j]; int hh=bottomEdge.Y-topEdge.Y;
                if(hh<4||hh>Math.Max(36,h/10))continue; int left=Math.Max(topEdge.X,bottomEdge.X),right=Math.Min(topEdge.X+topEdge.Width,bottomEdge.X+bottomEdge.Width);
                if(right-left<minW||Math.Abs(topEdge.Width-bottomEdge.Width)>Math.Max(12,topEdge.Width/4))continue;
                int frameHits=VerticalFrames(p,stride,h,left,right,topEdge.Y,bottomEdge.Y);
                if(frameHits<2)continue; Candidate c=new Candidate();c.X=left;c.Y=topEdge.Y;c.W=right-left;c.H=hh+1;c.Score=c.W+frameHits*25;result.Add(c);
            }
            // Near-identical candidates are caused by one/two-pixel anti-aliased frame strokes.
            List<Candidate> unique=new List<Candidate>(); foreach(Candidate c in result) { bool duplicate=false; foreach(Candidate u in unique) if(Math.Abs(c.X-u.X)<4&&Math.Abs(c.Y-u.Y)<3&&Math.Abs(c.W-u.W)<6&&Math.Abs(c.H-u.H)<4){duplicate=true;break;} if(!duplicate)unique.Add(c); } return unique;
        }
        static bool HorizontalEdge(byte[] p,int stride,int height,int x,int y) { return Difference(p,stride,height,x,y-1,x,y+1)>=75; }
        static int VerticalFrames(byte[] p,int stride,int height,int left,int right,int top,int bottom) { int hits=0; int[] xs={left,left+1,right-1,right-2}; for(int i=0;i<xs.Length;i++) { int x=xs[i]; if(x<1||x>=right)continue; int n=0,total=0; for(int y=top+1;y<bottom;y++){total++;if(Difference(p,stride,height,x-1,y,x+1,y)>=60)n++;} if(total>0&&n*100/total>=45)hits++; } return hits; }
        static int Difference(byte[] p,int stride,int height,int x1,int y1,int x2,int y2) { int a=Offset(stride,height,x1,y1),b=Offset(stride,height,x2,y2);return Math.Abs(p[a]-p[b])+Math.Abs(p[a+1]-p[b+1])+Math.Abs(p[a+2]-p[b+2]); }
        static int Offset(int stride,int height,int x,int y) { return stride>=0?y*stride+x*3:(height-1-y)*(-stride)+x*3; }
        static Bar Make(Candidate c,Size size,string kind) { int inset=1; Bar b=new Bar();b.Set=true;b.X=(float)(c.X+inset)/size.Width;b.Y=(float)(c.Y+inset)/size.Height;b.W=(float)Math.Max(1,c.W-inset*2)/size.Width;b.H=(float)Math.Max(1,c.H-inset*2)/size.Height;b.Kind=kind;b.AutoDetected=true;b.Origin="auto";b.GeometryVersion=2;b.GeometryValid=true;b.ValidationWidth=size.Width;b.ValidationHeight=size.Height;b.ValidationNote="moldura/contraste";b.Confidence=Math.Min(99,55+c.Score*35/Math.Max(1,size.Width));return b; }
        // Manual geometry needs no coloured sample. The rectangle is already the intended interior.
        public static bool TryCalibrate(Bitmap image,Rectangle rect,bool health,out Bar bar,out string error) { bar=null;error="";if(image==null||rect.Width<8||rect.Height<3||rect.Left<0||rect.Top<0||rect.Right>image.Width||rect.Bottom>image.Height){error="retângulo interno inválido";return false;}bar=new Bar();bar.Set=true;bar.X=(float)rect.X/image.Width;bar.Y=(float)rect.Y/image.Height;bar.W=(float)rect.Width/image.Width;bar.H=(float)rect.Height/image.Height;bar.Kind=health?"HP":"MP";bar.AutoDetected=false;bar.Origin="manual";bar.GeometryVersion=2;bar.GeometryValid=true;bar.ValidationWidth=image.Width;bar.ValidationHeight=image.Height;bar.ValidationNote="retângulo interno manual";bar.Confidence=70;return true; }
    }
}
