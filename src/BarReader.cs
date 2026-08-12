using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace UOPilotNew {
    // Reads the geometric fill. White labels are deliberately neither HP nor MP fill.
    static class BarReader {
        public static Reading Read(Bitmap image,Bar bar){
            Reading z=new Reading();
            if(image==null||bar==null||!bar.Set){z.Error="não calibrada";return z;}
            Rectangle bounds;string error;if(!TryGetBounds(image.Size,bar,out bounds,out error)){z.Error=error;return z;}
            return Read(image,bar,bounds);
        }
        // The local-bounds overload permits callers to capture only the narrow bar
        // ROI.  Bounds identify the bar inside that crop (which may include a small
        // margin); the old normalized/full-image entry point remains unchanged.
        public static Reading Read(Bitmap image,Bar bar,Rectangle bounds){
            Reading z=new Reading();
            if(image==null||bar==null||!bar.Set){z.Error="não calibrada";return z;}
            int x=bounds.X,y=bounds.Y,w=bounds.Width,h=bounds.Height;
            if(w<8||h<3||x<0||y<0||x+w>image.Width||y+h>image.Height){z.Error="geometria fora da captura";return z;}
            if(image.PixelFormat!=PixelFormat.Format24bppRgb){using(Bitmap copy=new Bitmap(image.Width,image.Height,PixelFormat.Format24bppRgb)){using(Graphics g=Graphics.FromImage(copy))g.DrawImageUnscaled(image,0,0);return Read(copy,bar,bounds);}}
            byte[] p;int stride;BitmapData data=null;
            try{data=image.LockBits(new Rectangle(0,0,image.Width,image.Height),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);stride=data.Stride;p=new byte[Math.Abs(stride)*image.Height];Marshal.Copy(data.Scan0,p,0,p.Length);}
            catch(Exception ex){z.Error="pixels indisponíveis: "+ex.Message;return z;}
            finally{if(data!=null)image.UnlockBits(data);}
            int inset=Math.Max(1,Math.Min(3,h/7));int left=x+inset,right=x+w-inset-1,top=y+inset,bottom=y+h-inset-1;
            int usable=right-left+1,rows=bottom-top+1;if(usable<6||rows<2){z.Error="interior útil pequeno demais";return z;}
            bool mana=string.Equals(bar.Kind,"MP",StringComparison.OrdinalIgnoreCase);
            double[] fillDensity=new double[usable],darkDensity=new double[usable];
            for(int xx=0;xx<usable;xx++){
                int fills=0,darks=0;
                for(int yy=top;yy<=bottom;yy++){int o=Offset(stride,image.Height,left+xx,yy);int b=p[o],g=p[o+1],r=p[o+2];if(IsFill(r,g,b,mana))fills++;if(IsDark(r,g,b))darks++;}
                fillDensity[xx]=(double)fills/rows;darkDensity[xx]=(double)darks/rows;
            }
            bool[] fill=SmoothThreshold(fillDensity,.28,2),dark=SmoothThreshold(darkDensity,.58,3);
            Boundary saturated=IdealPrefix(fill);
            Boundary empty=IdealDarkSuffix(dark);
            List<int> rowBoundaries=new List<int>();
            for(int yy=top;yy<=bottom;yy+=Math.Max(1,rows/7)){
                bool[] line=new bool[usable];for(int xx=0;xx<usable;xx++){int o=Offset(stride,image.Height,left+xx,yy);line[xx]=IsFill(p[o+2],p[o+1],p[o],mana);}
                line=Smooth(line,3);Boundary rb=IdealPrefix(line);if(rb.Quality>=55&&(rb.Position>0||saturated.Position==0))rowBoundaries.Add(rb.Position);
            }
            int fillColumns=Count(fill),minimumEvidence=Math.Max(2,usable/200);
            bool useSaturated=fillColumns>=minimumEvidence&&saturated.Quality>=58;
            int boundary=useSaturated?saturated.Position:empty.Position;
            int agreement=Math.Abs(saturated.Position-empty.Position),pixelTolerance=Math.Max(3,usable/40);
            int rowMedian=rowBoundaries.Count==0?boundary:Median(rowBoundaries),rowSpread=0;
            for(int i=0;i<rowBoundaries.Count;i++)rowSpread=Math.Max(rowSpread,Math.Abs(rowBoundaries[i]-rowMedian));
            if(useSaturated&&Math.Abs(rowMedian-boundary)<=Math.Max(4,usable/30))boundary=(boundary+rowMedian)/2;
            int quality=useSaturated?saturated.Quality:empty.Quality;
            int confidence=35+quality/2;
            if(useSaturated){confidence+=Math.Min(12,fillColumns*12/Math.Max(1,usable));confidence-=Math.Min(25,rowSpread*100/Math.Max(1,usable));}
            if(agreement<=pixelTolerance)confidence+=8;else confidence-=Math.Min(30,(agreement-pixelTolerance)*60/Math.Max(1,usable));
            // A fallback with no saturated evidence is expected for a truly empty bar.
            if(!useSaturated&&empty.Quality>=90&&empty.Position<=2)confidence=Math.Max(confidence,82);
            confidence=Math.Max(0,Math.Min(97,confidence));
            if(quality<55){z.Error="fronteira de preenchimento inconsistente";z.UsableWidth=usable;z.Confidence=confidence;return z;}
            boundary=Math.Max(0,Math.Min(usable,boundary));z.Valid=true;z.UsableWidth=usable;z.EmptyWidth=usable-boundary;
            z.Percent=(int)Math.Round(boundary*100.0/usable);z.Confidence=confidence;
            z.Error=(useSaturated?"cor saturada":"vazio escuro")+"; qualidade "+quality+"%; acordo "+agreement+"px";
            z.Number=BarNumberReader.Read(image,bar,z,bounds);
            return z;
        }
        public static bool TryGetBounds(Size client,Bar bar,out Rectangle bounds,out string error){
            bounds=Rectangle.Empty;error="";
            if(bar==null||!bar.Set){error="não calibrada";return false;}
            if(client.Width<=0||client.Height<=0){error="cliente inválido";return false;}
            int x=(int)Math.Floor(bar.X*client.Width),y=(int)Math.Floor(bar.Y*client.Height);
            int w=(int)Math.Round(bar.W*client.Width),h=(int)Math.Round(bar.H*client.Height);
            if(w<8||h<3||x<0||y<0||x+w>client.Width||y+h>client.Height){error="geometria fora da captura";return false;}
            bounds=new Rectangle(x,y,w,h);return true;
        }
        class Boundary{public int Position,Quality;}
        static Boundary IdealPrefix(bool[] v){int n=v.Length,total=Count(v),leftTrue=0,bestCost=int.MaxValue,best=0;for(int k=0;k<=n;k++){int cost=(k-leftTrue)+(total-leftTrue);if(cost<bestCost||(cost==bestCost&&k>best)){bestCost=cost;best=k;}if(k<n&&v[k])leftTrue++;}return new Boundary{Position=best,Quality=Math.Max(0,100-bestCost*100/Math.Max(1,n))};}
        static Boundary IdealDarkSuffix(bool[] dark){int n=dark.Length,total=Count(dark),leftDark=0,bestCost=int.MaxValue,best=0;for(int k=0;k<=n;k++){int rightDark=total-leftDark;int cost=leftDark+(n-k-rightDark);if(cost<bestCost){bestCost=cost;best=k;}if(k<n&&dark[k])leftDark++;}return new Boundary{Position=best,Quality=Math.Max(0,100-bestCost*100/Math.Max(1,n))};}
        static bool[] SmoothThreshold(double[] values,double threshold,int radius){bool[] raw=new bool[values.Length];for(int i=0;i<raw.Length;i++)raw[i]=values[i]>=threshold;return Smooth(raw,radius);}
        static bool[] Smooth(bool[] raw,int radius){bool[] result=new bool[raw.Length];for(int i=0;i<raw.Length;i++){int yes=0,total=0;for(int j=Math.Max(0,i-radius);j<=Math.Min(raw.Length-1,i+radius);j++){total++;if(raw[j])yes++;}result[i]=yes*2>=total;}return result;}
        static bool IsFill(int r,int g,int b,bool mana){int max=Math.Max(r,Math.Max(g,b)),min=Math.Min(r,Math.Min(g,b));if(max<58||max-min<24)return false;if(mana)return b>=72&&b-r>=24&&b-g>=7;return (r>=72&&r-b>=25)||(g>=68&&g-b>=24&&g-r>=8)||(r>=82&&g>=52&&Math.Min(r,g)-b>=25);}
        static bool IsDark(int r,int g,int b){int max=Math.Max(r,Math.Max(g,b));int luma=(r*30+g*59+b*11)/100;return max<=78&&luma<=55;}
        static int Count(bool[] v){int n=0;for(int i=0;i<v.Length;i++)if(v[i])n++;return n;}
        static int Median(List<int> v){v.Sort();return v[v.Count/2];}
        static int Offset(int stride,int height,int x,int y){return stride>=0?y*stride+x*3:(height-1-y)*(-stride)+x*3;}
    }
}
