using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace UOPilotNew {
    // Conservative recognizer for the small bitmap label drawn over a bar.
    // Every accepted character is matched against an explicit glyph; there is no guessed digit.
    static class BarNumberReader {
        class Glyph { public char Value;public string[] Rows;public Glyph(char value,params string[] rows){Value=value;Rows=rows;} }
        static readonly Glyph[] Glyphs={
            // Pixel masks measured from the native 994x14 DeusOLD labels.  Keep
            // these in-process: recognition must not depend on diagnostic crops.
            new Glyph('0',"011110","110011","110011","110011","110011","110011","110011","011110"),
            new Glyph('1',"0110","1110","0110","0110","0110","0110","0110","1111"),
            new Glyph('2',"011110","110011","000011","000110","001100","011000","110000","111111"),
            new Glyph('3',"011110","110011","000011","001110","000011","000011","110011","011110"),
            new Glyph('4',"000010","000110","001110","010110","100110","111111","000110","000110"),
            new Glyph('5',"011111","011000","011000","011110","000011","000011","110011","011110"),
            new Glyph('7',"111111","000011","000110","000110","001100","001100","011000","011000"),
            new Glyph('9',"011110","110011","110011","110011","011111","000011","000110","011100"),
            new Glyph('/',"000011","000011","000110","000110","001100","001100","001100","011000","011000","110000","110000"),
            // Legacy exact masks remain useful for synthetic calibration and for
            // the previously verified 3.  Unseen 6/8 are gated more strictly.
            new Glyph('0',"11110","10001","10011","10101","11001","10001","01111"),
            new Glyph('1',"010","110","010","010","010","010","111"),
            new Glyph('2',"11110","00001","00001","01110","10000","10000","11111"),
            new Glyph('3',"11110","00001","00001","01110","00001","00001","11110"),
            new Glyph('4',"10010","10010","10010","11111","00010","00010","00010"),
            new Glyph('5',"11111","10000","10000","11110","00001","00001","11110"),
            new Glyph('6',"01111","10000","10000","11110","10001","10001","01110"),
            new Glyph('7',"11111","00001","00010","00100","01000","01000","01000"),
            new Glyph('8',"01110","10001","10001","01110","10001","10001","01110"),
            new Glyph('9',"01110","10001","10001","01111","00001","00001","11110"),
            new Glyph('/',"001","001","010","010","100","100","100")
        };
        class Segment { public int Left,Right,Top,Bottom; }
        public static BarNumberReading Read(Bitmap image,Bar bar,Reading percent){
            Rectangle bounds;string error=image==null?"imagem ausente":"";if(image==null||!BarReader.TryGetBounds(image.Size,bar,out bounds,out error)){BarNumberReading failed=new BarNumberReading();failed.Error="número indisponível: "+error;return failed;}
            return Read(image,bar,percent,bounds);
        }
        public static BarNumberReading Read(Bitmap image,Bar bar,Reading percent,Rectangle bounds){
            BarNumberReading result=new BarNumberReading();
            if(image==null||bar==null||percent==null||!percent.Valid){result.Error="número indisponível: percentual inválido";return result;}
            int x=bounds.X,y=bounds.Y,w=bounds.Width,h=bounds.Height;
            if(w<24||h<7||x<0||y<0||x+w>image.Width||y+h>image.Height){result.Error="número indisponível: ROI pequena";return result;}
            if(image.PixelFormat!=PixelFormat.Format24bppRgb){using(Bitmap copy=new Bitmap(image.Width,image.Height,PixelFormat.Format24bppRgb)){using(Graphics g=Graphics.FromImage(copy))g.DrawImageUnscaled(image,0,0);return Read(copy,bar,percent,bounds);}}
            byte[] pixels;int stride;BitmapData data=null;
            try{data=image.LockBits(new Rectangle(0,0,image.Width,image.Height),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);stride=data.Stride;pixels=new byte[Math.Abs(stride)*image.Height];Marshal.Copy(data.Scan0,pixels,0,pixels.Length);}
            catch(Exception ex){result.Error="número indisponível: "+ex.Message;return result;}
            finally{if(data!=null)image.UnlockBits(data);}
            int searchLeft=x+w*3/10,searchRight=x+w*7/10-1,top=y+1,bottom=y+h-2,sw=searchRight-searchLeft+1,sh=bottom-top+1;
            bool[,] light=new bool[sw,sh];int minX=sw,minY=sh,maxX=-1,maxY=-1;
            for(int xx=0;xx<sw;xx++)for(int yy=0;yy<sh;yy++){int o=Offset(stride,image.Height,searchLeft+xx,top+yy);int b=pixels[o],g=pixels[o+1],r=pixels[o+2];if(IsText(r,g,b)){light[xx,yy]=true;if(xx<minX)minX=xx;if(xx>maxX)maxX=xx;if(yy<minY)minY=yy;if(yy>maxY)maxY=yy;}}
            if(maxX<minX||maxY-minY<4){result.Error="número indisponível: texto claro não segmentado";return result;}
            List<Segment> segments=new List<Segment>();int cx=minX;
            while(cx<=maxX){while(cx<=maxX&&!ColumnHas(light,cx,minY,maxY))cx++;if(cx>maxX)break;int start=cx;while(cx<=maxX&&ColumnHas(light,cx,minY,maxY))cx++;int end=cx-1;int sy=sh,ey=-1,count=0;for(int xx=start;xx<=end;xx++)for(int yy=minY;yy<=maxY;yy++)if(light[xx,yy]){count++;if(yy<sy)sy=yy;if(yy>ey)ey=yy;}if(count>=2&&ey-sy>=2)segments.Add(new Segment{Left=start,Right=end,Top=sy,Bottom=ey});}
            if(segments.Count<3||segments.Count>9){result.Error="número indisponível: "+segments.Count+" glifos segmentados";return result;}
            string text="";int weakest=100,slashCount=0;
            for(int i=0;i<segments.Count;i++){
                int score,margin;char glyph=Recognize(light,segments[i],out score,out margin);
                int minimumScore=(glyph=='6'||glyph=='8')?78:68;
                int minimumMargin=(glyph=='6'||glyph=='8')?7:4;
                if(glyph=='?'||score<minimumScore||margin<minimumMargin){result.Error="número indisponível: glifo "+(i+1)+" sem template confiável ("+score+"%, margem "+margin+")";return result;}
                if(glyph=='/')slashCount++;text+=glyph;if(score<weakest)weakest=score;
            }
            if(slashCount!=1){result.Error="número indisponível: padrão digits/digits ausente";return result;}
            string[] parts=text.Split('/');int current,maximum;if(parts.Length!=2||parts[0].Length==0||parts[1].Length==0||!Int32.TryParse(parts[0],out current)||!Int32.TryParse(parts[1],out maximum)){result.Error="número indisponível: padrão inválido";return result;}
            if(current<0||maximum<=0||current>maximum){result.Error="número indisponível: valores fora do domínio";return result;}
            int numberPercent=(int)Math.Round(current*100.0/maximum),tolerance=Math.Max(4,(int)Math.Ceiling(200.0/Math.Max(1,percent.UsableWidth)));
            int difference=Math.Abs(numberPercent-percent.Percent);if(difference>tolerance){result.Error="número indisponível: "+current+"/"+maximum+" diverge "+difference+" pontos da barra";return result;}
            result.Valid=true;result.Current=current;result.Maximum=maximum;result.Confidence=Math.Min(95,Math.Max(1,weakest-difference*3));result.Error="ok";return result;
        }
        static char Recognize(bool[,] source,Segment s,out int best,out int margin){
            // Variants of one character compete as one class; otherwise a second
            // mask for the correct digit would incorrectly erase its margin.
            Dictionary<char,int> scores=new Dictionary<char,int>();
            for(int i=0;i<Glyphs.Length;i++){Glyph glyph=Glyphs[i];int score=Score(source,s,glyph),old;if(!scores.TryGetValue(glyph.Value,out old)||score>old)scores[glyph.Value]=score;}
            char value='?';best=-1;int second=-1;foreach(KeyValuePair<char,int> pair in scores){if(pair.Value>best){second=best;best=pair.Value;value=pair.Key;}else if(pair.Value>second)second=pair.Value;}margin=best-second;return value;
        }
        static int Score(bool[,] source,Segment s,Glyph glyph){int tw=glyph.Rows[0].Length,th=glyph.Rows.Length,equal=0,total=tw*th;for(int ty=0;ty<th;ty++)for(int tx=0;tx<tw;tx++){int sx0=s.Left+tx*(s.Right-s.Left+1)/tw,sx1=s.Left+(tx+1)*(s.Right-s.Left+1)/tw-1;int sy0=s.Top+ty*(s.Bottom-s.Top+1)/th,sy1=s.Top+(ty+1)*(s.Bottom-s.Top+1)/th-1;if(sx1<sx0)sx1=sx0;if(sy1<sy0)sy1=sy0;bool on=false;for(int x=sx0;x<=sx1&&!on;x++)for(int y=sy0;y<=sy1;y++)if(source[x,y]){on=true;break;}if(on==(glyph.Rows[ty][tx]=='1'))equal++;}int shape=equal*100/total;double observed=(double)(s.Right-s.Left+1)/(s.Bottom-s.Top+1),expected=(double)tw/th;int aspect=(int)Math.Min(100,100-Math.Abs(observed-expected)*90);return (shape*4+Math.Max(0,aspect))/5;}
        static bool ColumnHas(bool[,] p,int x,int top,int bottom){for(int y=top;y<=bottom;y++)if(p[x,y])return true;return false;}
        static bool IsText(int r,int g,int b){int max=Math.Max(r,Math.Max(g,b)),min=Math.Min(r,Math.Min(g,b));int luma=(r*30+g*59+b*11)/100;return luma>=145&&max-min<=48&&min>=105;}
        static int Offset(int stride,int height,int x,int y){return stride>=0?y*stride+x*3:(height-1-y)*(-stride)+x*3;}
    }
}
