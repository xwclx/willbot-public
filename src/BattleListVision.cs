using System;
using System.Collections.Generic;
using System.Drawing;

namespace UOPilotNew {
    public enum MonkBorder { Neutral,Red,HoverWhite,Unknown }
    public sealed class BattleListFrame {
        public readonly int IdentityScore,HpPercent,AlignmentX,AlignmentY;public readonly bool LayoutValid,IdentityValid;public readonly MonkBorder Border;public readonly Point SafeClickPoint;public readonly string Diagnostic;public readonly int RowNumber;public readonly int EdgePresence;
        public BattleListFrame(int identity,bool layout,int hp,MonkBorder border,Point click,int dx,int dy,string diagnostic,int threshold,int rowNumber,int edgePresence){IdentityScore=identity;LayoutValid=layout;HpPercent=hp;Border=border;SafeClickPoint=click;AlignmentX=dx;AlignmentY=dy;Diagnostic=diagnostic??"";RowNumber=rowNumber;EdgePresence=edgePresence;IdentityValid=layout&&identity>=threshold&&edgePresence>=BattleListVision.MinimumEdgePresence;}
    }
    sealed class MonkGeometry {
        public double RoiWidth,RoiHeight,RowHeight,RowPitch,FirstRowTop,HpX,HpY,HpWidth,HpHeight;
    }
    public sealed class MonkTargetCalibrator {
        public const int MinimumInformativePixels=16;
        // Captures a generic Battle List target on row targetRow (1-based).
        // TargetName is only a display label; it never participates in matching.
        public bool Calibrate(Bitmap roi,Size clientSize,int targetRow,string targetName,out MonkCalibration calibration,out string error){
            calibration=null;error="";if(roi==null){error="captura Battle List ausente";return false;}if(roi.Width<40||roi.Height<20||clientSize.Width<=0||clientSize.Height<=0){error="ROI Battle List pequena ou cliente inválido";return false;}if(targetRow<1||targetRow>64){error="linha alvo inválida ("+targetRow+"); use 1..64";return false;}
            double sx=roi.Width/167.0,sy=sx;int row=Math.Max(16,(int)Math.Round(25*sy));if(row>roi.Height)row=roi.Height;
            int rowPitch=(int)Math.Round(25*sy);int discovered=DiscoverPitch(roi,row);if(discovered>0)rowPitch=discovered;if(rowPitch<row)rowPitch=row;
            int targetTop=(targetRow-1)*rowPitch;
            if(targetTop+row>roi.Height){error="linha "+targetRow+" fora da Battle List; a região comporta "+(roi.Height/Math.Max(1,rowPitch))+" linha(s); zero calibração";return false;}
            Rectangle bar;int hpColumns;if(!TryFindHpBar(roi,new Rectangle(0,targetTop,roi.Width,row),out bar,out hpColumns)){error="linha "+targetRow+" sem barra de HP visível nessa linha (é preciso uma barra de COR verde/vermelha/amarela com pelo menos "+Math.Max(6,roi.Width/14)+"px; capture com o amigo com vida cheia ou garanta que a Battle List foi selecionada sobre as linhas)";return false;}
            int hpX=bar.X,hpY=bar.Y-targetTop,hpWidth=bar.Width,hpHeight=Math.Max(3,bar.Height);
            double rowVariance=LuminanceVariance(roi,new Rectangle(3,targetTop+3,Math.Max(1,roi.Width-16),Math.Max(1,row-6)),new Rectangle(hpX-2,targetTop+hpY-2,hpWidth+4,hpHeight+4));if(rowVariance<35){error="linha "+targetRow+" uniforme; sprite/nome não produzem evidência visual";return false;}
            string label=string.IsNullOrWhiteSpace(targetName)?"Alvo":targetName.Trim();
            MonkCalibration c=new MonkCalibration{Set=true,ReferenceClientWidth=clientSize.Width,ReferenceClientHeight=clientSize.Height,ReferenceRoiWidth=roi.Width,ReferenceRoiHeight=roi.Height,RowHeight=row,RowPitch=rowPitch,FirstRowTop=targetTop,HpX=hpX,HpY=hpY,HpWidth=hpWidth,HpHeight=hpHeight,FingerprintWidth=32,FingerprintHeight=16,IdentityThreshold=78,TargetRow=targetRow,TargetName=label,ExpectedLabel=label,CalibrationConfidence=roi.Height>=row*2?90:80};
            byte[] edge,mask;int informative;double edgeVariance;MakeEdgeFingerprint(roi,Geometry(c,roi.Size),0,0,true,null,out edge,out mask,out informative,out edgeVariance);if(informative<MinimumInformativePixels||edgeVariance<12){error="template pouco discriminativo: "+informative+" pixels informativos, variância "+edgeVariance.ToString("0.0");return false;}
            c.EdgeFingerprint=edge;c.Fingerprint=(byte[])edge.Clone();c.FingerprintMask=mask;c.InformativePixels=informative;c.EdgeVariance=edgeVariance;c.ConfidenceMetadata=(discovered>0?"pitch descoberto; ":"pitch 25px escalado; ")+"linha alvo "+targetRow+"; barra verde validada; edge mask "+informative+"/"+edge.Length;c.Normalize();if(!c.Set){error="template edge não passou pela normalização segura";return false;}calibration=c;return true;
        }
        static bool TryFindHpBar(Bitmap b,Rectangle r,out Rectangle bar,out int columns){bar=Rectangle.Empty;columns=0;r=Rectangle.Intersect(new Rectangle(0,0,b.Width,b.Height),r);if(r.Width<8||r.Height<4)return false;int bestLen=0,bestStart=0,bestEnd=0,bestTop=int.MaxValue,bestBottom=int.MinValue;int runStart=-1,runLen=0,runTop=int.MaxValue,runBottom=int.MinValue;for(int x=r.Left;x<r.Right;x++){int hits=0,top=int.MaxValue,bottom=int.MinValue;for(int y=r.Top;y<r.Bottom;y++){if(IsHpColor(b.GetPixel(x,y))){hits++;if(y<top)top=y;if(y>bottom)bottom=y;}}if(hits>=2){if(runStart<0)runStart=x;runLen++;if(top<runTop)runTop=top;if(bottom>runBottom)runBottom=bottom;}else if(runStart>=0){if(runLen>bestLen){bestLen=runLen;bestStart=runStart;bestEnd=x-1;bestTop=runTop;bestBottom=runBottom;}runStart=-1;runLen=0;runTop=int.MaxValue;runBottom=int.MinValue;}}if(runStart>=0&&runLen>bestLen){bestLen=runLen;bestStart=runStart;bestEnd=r.Right-1;bestTop=runTop;bestBottom=runBottom;}columns=bestLen;if(bestLen<Math.Max(6,r.Width/14))return false;int minY=Math.Max(r.Top,bestTop-1),maxY=Math.Min(r.Bottom-1,bestBottom+1);bar=Rectangle.FromLTRB(bestStart,minY,bestEnd+1,maxY+1);return bar.Width>=1&&bar.Height>=1;}
        static bool IsHpColor(Color p){return (p.G>=75&&p.G>=p.R+18&&p.G>=p.B+15)||(p.R>=90&&p.R>=p.G+40&&p.B<=120)||(p.R>=200&&p.G>=150&&p.B<=90);}
        static double LuminanceVariance(Bitmap b,Rectangle area,Rectangle excluded){long sum=0,sum2=0,n=0;area=Rectangle.Intersect(new Rectangle(0,0,b.Width,b.Height),area);for(int y=area.Top;y<area.Bottom;y+=2)for(int x=area.Left;x<area.Right;x+=2){if(excluded.Contains(x,y))continue;int l=Lum(b.GetPixel(x,y));sum+=l;sum2+=l*l;n++;}return n==0?0:sum2/(double)n-Math.Pow(sum/(double)n,2);}
        static int DiscoverPitch(Bitmap b,int expected){if(b.Height<expected*2-2)return 0;int best=0,bestScore=int.MaxValue;for(int p=Math.Max(16,expected-2);p<=expected+2&&p<b.Height;p++){long d=0,n=0;for(int x=4;x<b.Width-14;x+=4)for(int y=4;y<Math.Min(expected-5,b.Height-p);y+=4){d+=Math.Abs(Lum(b.GetPixel(x,y))-Lum(b.GetPixel(x,y+p)));n++;}if(n>0&&d/n<bestScore){bestScore=(int)(d/n);best=p;}}return bestScore<45?best:0;}
        internal static MonkGeometry Geometry(MonkCalibration c,Size size){double x=size.Width/(double)c.ReferenceRoiWidth,y=size.Height/(double)c.ReferenceRoiHeight;return new MonkGeometry{RoiWidth=size.Width,RoiHeight=size.Height,RowHeight=c.RowHeight*y,RowPitch=c.RowPitch*y,FirstRowTop=c.FirstRowTop*y,HpX=c.HpX*x,HpY=c.HpY*y,HpWidth=c.HpWidth*x,HpHeight=c.HpHeight*y};}
        internal static MonkGeometry Geometry(MonkCalibration c,Size size,double firstRowTop){MonkGeometry g=Geometry(c,size);g.FirstRowTop=firstRowTop;return g;}
        internal static void MakeEdgeFingerprint(Bitmap b,MonkGeometry g,int dx,int dy,bool buildMask,byte[] fixedMask,out byte[] edge,out byte[] mask,out int informative,out double variance){int fw=fixedMask==null?32:(int)Math.Round(Math.Sqrt(fixedMask.Length*2.0)),fh=fixedMask==null?16:fixedMask.Length/Math.Max(1,(int)Math.Round(Math.Sqrt(fixedMask.Length*2.0)));if(fixedMask!=null&&fw*fh!=fixedMask.Length){fw=32;fh=fixedMask.Length/32;}edge=new byte[fw*fh];mask=new byte[edge.Length];List<int> interiors=new List<int>();for(int gy=0;gy<fh;gy++)for(int gx=0;gx<fw;gx++){double px=(gx+.5)*g.RoiWidth/fw,py=g.FirstRowTop+(gy+.5)*g.RowHeight/fh;int x=(int)Math.Round(px)+dx,y=(int)Math.Round(py)+dy,i=gy*fw+gx;bool excluded=px<3||py<g.FirstRowTop+3||py>=g.FirstRowTop+g.RowHeight-3||px>=g.RoiWidth-13||(px>=g.HpX-2&&px<g.HpX+g.HpWidth+2&&py>=g.FirstRowTop+g.HpY-2&&py<g.FirstRowTop+g.HpY+g.HpHeight+2);if(excluded||x<1||y<1||x>=b.Width-1||y>=b.Height-1)continue;int l=Lum(b.GetPixel(x,y));interiors.Add(l);int gxv=Math.Abs(Lum(b.GetPixel(x+1,y))-Lum(b.GetPixel(x-1,y))),gyv=Math.Abs(Lum(b.GetPixel(x,y+1))-Lum(b.GetPixel(x,y-1)));edge[i]=(byte)Math.Min(255,gxv+gyv);}
            interiors.Sort();int background=interiors.Count==0?0:interiors[interiors.Count/2];long sum=0,sum2=0;informative=0;for(int gy=0;gy<fh;gy++)for(int gx=0;gx<fw;gx++){int i=gy*fw+gx;if(fixedMask!=null){mask[i]=fixedMask[i];if(mask[i]!=0){informative++;sum+=edge[i];sum2+=edge[i]*edge[i];}continue;}double px=(gx+.5)*g.RoiWidth/fw,py=g.FirstRowTop+(gy+.5)*g.RowHeight/fh;int x=(int)Math.Round(px)+dx,y=(int)Math.Round(py)+dy;if(x<1||y<1||x>=b.Width-1||y>=b.Height-1)continue;int deviation=Math.Abs(Lum(b.GetPixel(x,y))-background);if(edge[i]>=18&&(edge[i]>=35||deviation>=12)){mask[i]=255;informative++;sum+=edge[i];sum2+=edge[i]*edge[i];}}
            variance=informative==0?0:sum2/(double)informative-Math.Pow(sum/(double)informative,2);}
        internal static int Lum(Color p){return (p.R*30+p.G*59+p.B*11)/100;}
    }
    public sealed class BattleListVision {
        // A row only counts as the target when the calibrated sprite/name edges
        // are actually PRESENT in the frame (edge-presence = intersection of the
        // query edge energy with the reference, over the reference energy). This
        // rejects empty rows and look-alike creatures whose gradient pattern is
        // merely similar in magnitude but does not lay out the target's unique
        // sprite/name pixels.
        public const int MinimumEdgePresence=35;
        // Scans every complete row of the Battle List and returns the row that
        // matches the calibrated target fingerprint with strict identity. If no
        // row matches, IdentityValid=false with RowNumber=0 (zero input).
        public BattleListFrame Analyze(Bitmap roi,MonkCalibration c){
            if(roi==null||c==null||!c.Set)return Invalid("captura/calibração ausente",c);MonkGeometry g=MonkTargetCalibrator.Geometry(c,roi.Size);if(g.RowHeight<10||g.RowPitch<10||g.HpWidth<5||g.HpHeight<2)return Invalid("geometria escalada inválida",c);
            int maxRows=Math.Max(0,(int)Math.Floor(roi.Height/g.RowPitch));if(maxRows<=0)return Invalid("região Battle List menor que uma linha",c);
            BattleListFrame best=null;int bestScore=-1;
            for(int r=0;r<maxRows;r++){
                double rowTop=r*g.RowPitch;if(rowTop+g.RowHeight>roi.Height)continue;
                MonkGeometry rg=MonkTargetCalibrator.Geometry(c,roi.Size,rowTop);
                BattleListFrame f=AnalyzeRow(roi,c,rg,r+1);
                if(f.IdentityScore>bestScore){bestScore=f.IdentityScore;best=f;}
            }
            if(best==null||!best.IdentityValid){
                string diag=best==null?"nenhuma linha coube na região":"alvo não encontrado em nenhuma linha; melhor linha "+best.RowNumber+" identidade "+best.IdentityScore+"% presença "+best.EdgePresence+"%";
                return new BattleListFrame(best==null?0:best.IdentityScore,best!=null&&best.LayoutValid,-1,MonkBorder.Unknown,Point.Empty,best==null?0:best.AlignmentX,best==null?0:best.AlignmentY,diag,c.IdentityThreshold,0,0);
            }
            return best;
        }
        static BattleListFrame AnalyzeRow(Bitmap roi,MonkCalibration c,MonkGeometry g,int rowNumber){
            int best=-1,bx=0,by=0,bestPresence=0;for(int dy=-2;dy<=2;dy++)for(int dx=-2;dx<=2;dx++){byte[] edge,mask;int info;double var;MonkTargetCalibrator.MakeEdgeFingerprint(roi,g,dx,dy,false,c.FingerprintMask,out edge,out mask,out info,out var);long weighted=0,weights=0,present=0,expected=0;for(int i=0;i<edge.Length&&i<c.EdgeFingerprint.Length;i++)if(c.FingerprintMask[i]!=0){int w=1+c.EdgeFingerprint[i]/48;int q=edge[i],r=c.EdgeFingerprint[i];weighted+=Math.Abs(q-r)*w;weights+=255*w;present+=Math.Min(q,r)*w;expected+=r*w;}int score=weights==0?0:Math.Max(0,100-(int)(weighted*100/weights));int presence=expected==0?0:(int)(present*100/expected);if(score>best){best=score;bx=dx;by=dy;bestPresence=presence;}}
            Rectangle hp=Rect(g.HpX+1+bx,g.FirstRowTop+g.HpY+1+by,g.HpWidth-2,g.HpHeight-2);bool layout=hp.Width>0&&hp.Height>0&&hp.Left>=0&&hp.Top>=0&&hp.Right<=roi.Width&&hp.Bottom<=roi.Height;int percent=layout?ReadHp(roi,hp,out layout):-1;MonkBorder border=ReadBorder(roi,Rect(bx,g.FirstRowTop+by,g.RoiWidth,g.RowHeight));Point click=new Point(Math.Max(7,Math.Min(roi.Width-14,(int)Math.Round(g.HpX*.5))),(int)Math.Round(g.FirstRowTop)+Math.Max(5,Math.Min((int)Math.Round(g.RowHeight)-6,(int)Math.Round(g.RowHeight*.5))));string d="linha "+rowNumber+"; identity="+best+"%; presença="+bestPresence+"%; hp="+percent+"%; border="+border+"; align="+bx+","+by;return new BattleListFrame(best,layout,percent,border,click,bx,by,d,c.IdentityThreshold,rowNumber,bestPresence);
        }
        static Rectangle Rect(double x,double y,double w,double h){int l=(int)Math.Round(x),t=(int)Math.Round(y),r=(int)Math.Round(x+w),b=(int)Math.Round(y+h);return Rectangle.FromLTRB(l,t,Math.Max(l,r),Math.Max(t,b));}
        static int ReadHp(Bitmap b,Rectangle r,out bool layout){int colored=0,last=-1,dark=0;for(int x=0;x<r.Width;x++){int hits=0;for(int y=0;y<r.Height;y++){Color p=b.GetPixel(r.X+x,r.Y+y);if(IsHp(p))hits++;if(MonkTargetCalibrator.Lum(p)<75)dark++;}if(hits*2>=r.Height){colored++;last=x;}}layout=dark+colored*r.Height>=r.Width*r.Height/5;if(!layout)return -1;if(colored==0)return 0;return Math.Max(0,Math.Min(100,(int)Math.Round(Math.Max(colored,last+1)*100.0/r.Width)));}
        static bool IsHp(Color p){int max=Math.Max(p.R,Math.Max(p.G,p.B)),min=Math.Min(p.R,Math.Min(p.G,p.B));if(max<70||max-min<30)return false;return (p.G>=p.R-25&&p.G>p.B+20)||(p.R>p.G+25&&p.R>p.B+28)||(p.R>105&&p.G>80&&p.B<85);}
        static MonkBorder ReadBorder(Bitmap b,Rectangle r){r=Rectangle.Intersect(new Rectangle(0,0,b.Width,b.Height),r);if(r.Width<20||r.Height<10)return MonkBorder.Unknown;int red=0,white=0,n=0;for(int x=r.Left;x<r.Right;x++){Count(b.GetPixel(x,r.Top),ref red,ref white);Count(b.GetPixel(x,r.Bottom-1),ref red,ref white);n+=2;}for(int y=r.Top+1;y<r.Bottom-1;y++){Count(b.GetPixel(r.Left,y),ref red,ref white);Count(b.GetPixel(r.Right-1,y),ref red,ref white);n+=2;}if(red>=Math.Max(8,n/10))return MonkBorder.Red;if(white>=Math.Max(10,n/8))return MonkBorder.HoverWhite;if(red<4&&white<6)return MonkBorder.Neutral;return MonkBorder.Unknown;}
        static void Count(Color p,ref int red,ref int white){if(p.R>=125&&p.R>p.G+45&&p.R>p.B+40)red++;if(p.R>=185&&p.G>=185&&p.B>=185&&Math.Max(p.R,Math.Max(p.G,p.B))-Math.Min(p.R,Math.Min(p.G,p.B))<30)white++;}
        static BattleListFrame Invalid(string e,MonkCalibration c){return new BattleListFrame(0,false,-1,MonkBorder.Unknown,Point.Empty,0,0,e,c==null?78:c.IdentityThreshold,0,0);}
    }
}
