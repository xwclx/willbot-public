using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

namespace UOPilotNew {
    public enum BattleListColor { Green,Red,Yellow }
    public sealed class BattleListCandidate {
        public readonly BattleListColor Color;public readonly Rectangle Bounds;public readonly int PixelCount;public readonly int ScanLineCount;public readonly int Confidence;
        internal BattleListCandidate(BattleListColor color,Rectangle bounds,int pixels,int lines,int confidence){Color=color;Bounds=bounds;PixelCount=pixels;ScanLineCount=lines;Confidence=confidence;}
    }
    public sealed class BattleListDetectionResult {
        public readonly List<BattleListCandidate> GreenCandidates,RedCandidates,YellowCandidates;
        public readonly Rectangle Bounds;public readonly int GreenCount,RedCount,YellowCount,Confidence;public readonly string Diagnostic;
        internal BattleListDetectionResult(List<BattleListCandidate> g,List<BattleListCandidate> r,List<BattleListCandidate> y,Rectangle bounds,int confidence,string diagnostic){GreenCandidates=g;RedCandidates=r;YellowCandidates=y;Bounds=bounds;GreenCount=g.Count;RedCount=r.Count;YellowCount=y.Count;Confidence=confidence;Diagnostic=diagnostic;}
    }
    // Read-only bitmap analyser. Bounds are returned in bitmap coordinates.
    public sealed class BattleListDetector {
        sealed class Run {public int X1,X2,Y,Pixels;public BattleListColor Color;}
        sealed class Group {public int L,T,R,B,Pixels,Lines;public BattleListColor Color;}
        public BattleListDetectionResult Detect(Bitmap bitmap,Rectangle roi){
            if(bitmap==null)throw new ArgumentNullException("bitmap");Rectangle all=new Rectangle(0,0,bitmap.Width,bitmap.Height);roi=Rectangle.Intersect(all,roi);if(roi.Width<=0||roi.Height<=0)throw new ArgumentOutOfRangeException("roi");
            Bitmap work=bitmap;bool dispose=false;if(bitmap.PixelFormat!=PixelFormat.Format24bppRgb&&bitmap.PixelFormat!=PixelFormat.Format32bppArgb&&bitmap.PixelFormat!=PixelFormat.Format32bppRgb){work=new Bitmap(bitmap.Width,bitmap.Height,PixelFormat.Format32bppArgb);using(Graphics g=Graphics.FromImage(work))g.DrawImageUnscaled(bitmap,0,0);dispose=true;}
            List<Run> runs=new List<Run>();BitmapData data=null;try{data=work.LockBits(roi,ImageLockMode.ReadOnly,work.PixelFormat);int bpp=Image.GetPixelFormatSize(work.PixelFormat)/8;unsafe {byte* basePtr=(byte*)data.Scan0.ToPointer();for(int y=0;y<roi.Height;y++){byte* row=basePtr+y*data.Stride;Scan(row,bpp,y+roi.Y,roi.X,roi.Width,BattleListColor.Green,runs);Scan(row,bpp,y+roi.Y,roi.X,roi.Width,BattleListColor.Red,runs);Scan(row,bpp,y+roi.Y,roi.X,roi.Width,BattleListColor.Yellow,runs);}}}finally{if(data!=null)work.UnlockBits(data);if(dispose)work.Dispose();}
            List<BattleListCandidate> green=Build(runs,BattleListColor.Green),red=Build(runs,BattleListColor.Red),yellow=Build(runs,BattleListColor.Yellow);Rectangle bounds=Rectangle.Empty;AddBounds(green,ref bounds);AddBounds(red,ref bounds);AddBounds(yellow,ref bounds);int count=green.Count+red.Count+yellow.Count,conf=0;if(count>0){int sum=0;foreach(BattleListCandidate c in green)sum+=c.Confidence;foreach(BattleListCandidate c in red)sum+=c.Confidence;foreach(BattleListCandidate c in yellow)sum+=c.Confidence;conf=Math.Min(100,sum/count+(count>1?10:0));}
            string diag="ROI "+roi.Width+"x"+roi.Height+"; verde="+green.Count+", vermelho="+red.Count+", amarelo="+yellow.Count+"; somente diagnóstico";return new BattleListDetectionResult(green,red,yellow,bounds,conf,diag);
        }
        public BattleListDetectionResult Detect(Bitmap bitmap){if(bitmap==null)throw new ArgumentNullException("bitmap");return Detect(bitmap,new Rectangle(0,0,bitmap.Width,bitmap.Height));}
        static unsafe void Scan(byte* row,int bpp,int y,int offsetX,int width,BattleListColor color,List<Run> output){int start=-1,pixels=0;for(int x=0;x<=width;x++){bool hit=false;if(x<width){int b=row[x*bpp],g=row[x*bpp+1],r=row[x*bpp+2];hit=Match(color,r,g,b);}if(hit){if(start<0)start=x;pixels++;}else if(start>=0){int length=x-start;if(length>=4)output.Add(new Run{X1=start+offsetX,X2=x-1+offsetX,Y=y,Pixels=pixels,Color=color});start=-1;pixels=0;}}}
        static bool Match(BattleListColor c,int r,int g,int b){if(c==BattleListColor.Green)return g>=90&&g-r>=30&&g-b>=20;if(c==BattleListColor.Red)return r>=100&&r-g>=35&&r-b>=30;return r>=120&&g>=110&&Math.Abs(r-g)<=85&&Math.Min(r,g)-b>=45;}
        static List<BattleListCandidate> Build(List<Run> runs,BattleListColor color){List<Group> groups=new List<Group>();for(int i=0;i<runs.Count;i++){Run r=runs[i];if(r.Color!=color)continue;Group found=null;for(int j=groups.Count-1;j>=0;j--){Group g=groups[j];if(r.Y-g.B>2)break;if(r.Y>=g.T&&r.Y<=g.B+2&&r.X2>=g.L-2&&r.X1<=g.R+2){found=g;break;}}if(found==null){found=new Group{L=r.X1,R=r.X2,T=r.Y,B=r.Y,Color=color};groups.Add(found);}found.L=Math.Min(found.L,r.X1);found.R=Math.Max(found.R,r.X2);found.B=Math.Max(found.B,r.Y);found.Pixels+=r.Pixels;found.Lines++;}List<BattleListCandidate> result=new List<BattleListCandidate>();for(int i=0;i<groups.Count;i++){Group g=groups[i];int w=g.R-g.L+1,h=g.B-g.T+1;if(w<4||w<2*h)continue;int density=Math.Min(100,g.Pixels*100/Math.Max(1,w*h));int confidence=Math.Min(100,35+Math.Min(35,w*2)+Math.Min(20,g.Lines*5)+density/10);result.Add(new BattleListCandidate(color,new Rectangle(g.L,g.T,w,h),g.Pixels,g.Lines,confidence));}return result;}
        static void AddBounds(List<BattleListCandidate> list,ref Rectangle bounds){for(int i=0;i<list.Count;i++)bounds=bounds.IsEmpty?list[i].Bounds:Rectangle.Union(bounds,list[i].Bounds);}
    }
}
