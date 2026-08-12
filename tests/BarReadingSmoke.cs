using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace UOPilotNew {
    class BarReadingSmoke {
        static void Need(bool ok,string message){if(!ok)throw new Exception(message);}
        static Reading Synthetic(int expected,bool mana,bool saturated,string label){
            const int width=420,height=40,bx=10,by=10,bw=400,bh=20;
            using(Bitmap image=new Bitmap(width,height,PixelFormat.Format24bppRgb)){
                using(Graphics g=Graphics.FromImage(image)){
                    g.Clear(Color.FromArgb(12,12,12));
                    int fill=(int)Math.Round(bw*expected/100.0);
                    Color color=saturated?(mana?Color.FromArgb(20,75,205):Color.FromArgb(195,25,22)):Color.FromArgb(105,105,105);
                    using(Brush b=new SolidBrush(color))g.FillRectangle(b,bx,by,fill,bh);
                    g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;
                    using(Font f=new Font(FontFamily.GenericMonospace,8,FontStyle.Bold,GraphicsUnit.Pixel))
                    using(Brush white=new SolidBrush(Color.White)){
                        SizeF size=g.MeasureString(label,f);g.DrawString(label,f,white,bx+(bw-size.Width)/2,by+(bh-size.Height)/2);
                    }
                }
                Bar bar=new Bar{Set=true,Kind=mana?"MP":"HP",X=(float)bx/width,Y=(float)by/height,W=(float)bw/width,H=(float)bh/height};
                return BarReader.Read(image,bar);
            }
        }
        static readonly string[][] NumberGlyphs={
            new[]{"11110","10001","10011","10101","11001","10001","01111"},new[]{"010","110","010","010","010","010","111"},
            new[]{"11110","00001","00001","01110","10000","10000","11111"},new[]{"11110","00001","00001","01110","00001","00001","11110"},
            new[]{"10010","10010","10010","11111","00010","00010","00010"},new[]{"11111","10000","10000","11110","00001","00001","11110"},
            new[]{"01111","10000","10000","11110","10001","10001","01110"},new[]{"11111","00001","00010","00100","01000","01000","01000"},
            new[]{"01110","10001","10001","01110","10001","10001","01110"},new[]{"01110","10001","10001","01111","00001","00001","11110"},
            new[]{"001","001","010","010","100","100","100"}
        };
        // Thresholded masks from the two labelled read-only crops (native scale).
        static readonly string[] Real0={"011110","110011","110011","110011","110011","110011","110011","011110"};
        static readonly string[] Real1={"0110","1110","0110","0110","0110","0110","0110","1111"};
        static readonly string[] Real2={"011110","110011","000011","000110","001100","011000","110000","111111"};
        static readonly string[] Real3={"011110","110011","000011","001110","000011","000011","110011","011110"};
        static readonly string[] Real4={"000010","000110","001110","010110","100110","111111","000110","000110"};
        static readonly string[] Real5={"011111","011000","011000","011110","000011","000011","110011","011110"};
        static readonly string[] Real7={"111111","000011","000110","000110","001100","001100","011000","011000"};
        static readonly string[] Real9={"011110","110011","110011","110011","011111","000011","000110","011100"};
        static readonly string[] RealSlash={"000011","000011","000110","000110","001100","001100","001100","011000","011000","110000","110000"};
        static string[] RealGlyph(char c){if(c=='0')return Real0;if(c=='1')return Real1;if(c=='2')return Real2;if(c=='3')return Real3;if(c=='4')return Real4;if(c=='5')return Real5;if(c=='7')return Real7;if(c=='9')return Real9;if(c=='/')return RealSlash;throw new Exception("máscara real ausente: "+c);}
        static Reading RealCrop(bool mana,string text,int fillRight){
            const int width=994,height=14;using(Bitmap image=new Bitmap(width,height,PixelFormat.Format24bppRgb)){
                using(Graphics g=Graphics.FromImage(image)){g.Clear(Color.FromArgb(31,31,31));using(Brush b=new SolidBrush(mana?Color.FromArgb(7,70,145):Color.FromArgb(4,193,21)))g.FillRectangle(b,0,1,fillRight+1,12);}
                int total=(text.Length-1)*2;for(int i=0;i<text.Length;i++)total+=RealGlyph(text[i])[0].Length;int px=(width-total)/2;
                for(int i=0;i<text.Length;i++){string[] glyph=RealGlyph(text[i]);int py=text[i]=='/'?2:3;for(int yy=0;yy<glyph.Length;yy++)for(int xx=0;xx<glyph[yy].Length;xx++)if(glyph[yy][xx]=='1')image.SetPixel(px+xx,py+yy,Color.White);px+=glyph[0].Length+2;}
                Bar bar=new Bar{Set=true,Kind=mana?"MP":"HP",X=0,Y=0,W=1,H=1};return BarReader.Read(image,bar);
            }
        }
        static Reading ExactNumber(int percent,string text){
            const int width=420,height=40,bx=10,by=10,bw=400,bh=20;using(Bitmap image=new Bitmap(width,height,PixelFormat.Format24bppRgb)){
                using(Graphics g=Graphics.FromImage(image)){g.Clear(Color.FromArgb(12,12,12));using(Brush b=new SolidBrush(Color.FromArgb(20,75,205)))g.FillRectangle(b,bx,by,(int)Math.Round(bw*percent/100.0),bh);}
                int total=text.Length-1;for(int i=0;i<text.Length;i++)total+=NumberGlyphs[text[i]=='/'?10:text[i]-'0'][0].Length;int px=bx+(bw-total)/2,py=by+6;
                for(int i=0;i<text.Length;i++){string[] glyph=NumberGlyphs[text[i]=='/'?10:text[i]-'0'];for(int yy=0;yy<glyph.Length;yy++)for(int xx=0;xx<glyph[yy].Length;xx++)if(glyph[yy][xx]=='1')image.SetPixel(px+xx,py+yy,Color.White);px+=glyph[0].Length+1;}
                Bar bar=new Bar{Set=true,Kind="MP",X=(float)bx/width,Y=(float)by/height,W=(float)bw/width,H=(float)bh/height};return BarReader.Read(image,bar);
            }
        }
        static void LabelledFile(string path,string kind,int current,int maximum,int percent){using(Bitmap image=(Bitmap)Image.FromFile(path)){Bar bar=new Bar{Set=true,Kind=kind,X=0,Y=0,W=1,H=1};Reading r=BarReader.Read(image,bar);Need(r.Valid&&Math.Abs(r.Percent-percent)<=1,kind+" real retornou barra "+r.Percent+": "+r.Error);Need(r.Number!=null&&r.Number.Valid&&r.Number.Current==current&&r.Number.Maximum==maximum,kind+" real retornou número "+(r.Number==null?"null":r.Number.Error));Console.WriteLine(kind+" ARQUIVO REAL OK: "+r.Number.Current+"/"+r.Number.Maximum+", "+r.Percent+"%, número conf="+r.Number.Confidence+"%, barra conf="+r.Confidence+"%");}}
        static Reading PaddedRealCrop(bool mana,string text,int fillRight){
            const int width=994,height=14;using(Bitmap image=new Bitmap(width+2,height+2,PixelFormat.Format24bppRgb)){
                using(Graphics g=Graphics.FromImage(image)){g.Clear(Color.Black);using(Brush dark=new SolidBrush(Color.FromArgb(31,31,31)))g.FillRectangle(dark,1,1,width,height);using(Brush b=new SolidBrush(mana?Color.FromArgb(7,70,145):Color.FromArgb(4,193,21)))g.FillRectangle(b,1,2,fillRight+1,12);}
                int total=(text.Length-1)*2;for(int i=0;i<text.Length;i++)total+=RealGlyph(text[i])[0].Length;int px=1+(width-total)/2;
                for(int i=0;i<text.Length;i++){string[] glyph=RealGlyph(text[i]);int py=1+(text[i]=='/'?2:3);for(int yy=0;yy<glyph.Length;yy++)for(int xx=0;xx<glyph[yy].Length;xx++)if(glyph[yy][xx]=='1')image.SetPixel(px+xx,py+yy,Color.White);px+=glyph[0].Length+2;}
                Bar bar=new Bar{Set=true,Kind=mana?"MP":"HP",X=0,Y=0,W=1,H=1};return BarReader.Read(image,bar,new Rectangle(1,1,width,height));
            }
        }
        static void RoiMemorySmoke(){
            PaddedRealCrop(false,"295/295",993);PaddedRealCrop(true,"140/200",694);GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();long before=GC.GetTotalMemory(true);
            Reading last=null;for(int i=0;i<60;i++){last=PaddedRealCrop(false,"295/295",993);Reading mp=PaddedRealCrop(true,"140/200",694);Need(last.Valid&&mp.Valid,"ROI inválida no tick "+i);}
            GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();long after=GC.GetTotalMemory(true),delta=after-before;Need(Math.Abs(delta)<1024*1024,"memória gerenciada não estabilizou em 60 ticks: "+delta+" bytes");
            const int captureBytes=2*996*16*3,processingEstimate=2*996*16*6;Console.WriteLine("ROI MEMORY OK: 60 ticks; delta GC="+delta+" bytes; captura estimada/tick="+captureBytes+" bytes; pico transitório de pixels estimado/tick≈"+(captureBytes+processingEstimate)+" bytes");
        }
        public static int Main(string[] args){
            int[] values={0,25,50,75};for(int i=0;i<values.Length;i++){Reading r=Synthetic(values[i],i%2==0,true,"50/100");Need(r.Valid,"sintético "+values[i]+" inválido: "+r.Error);Need(Math.Abs(r.Percent-values[i])<=2,"sintético "+values[i]+" retornou "+r.Percent);Need(r.Confidence<100,"confiança irreal em "+values[i]);}
            Reading mp=Synthetic(12,true,true,"24/200");Need(mp.Valid&&Math.Abs(mp.Percent-12)<=2,"MP 12% com texto retornou "+mp.Percent+": "+mp.Error);
            Reading hp=Synthetic(100,false,true,"293/293");Need(hp.Valid&&hp.Percent>=98,"HP 100% com texto retornou "+hp.Percent+": "+hp.Error);
            Reading fallback=Synthetic(25,true,false,"24/200");Need(fallback.Valid&&Math.Abs(fallback.Percent-25)<=2,"fallback escuro com ilha clara retornou "+fallback.Percent+": "+fallback.Error);
            Reading n1=ExactNumber(12,"24/200");Need(n1.Number!=null&&n1.Number.Valid&&n1.Number.Current==24&&n1.Number.Maximum==200,"template 24/200 não reconhecido: "+(n1.Number==null?"null":n1.Number.Error));
            Reading n2=ExactNumber(100,"293/293");Need(n2.Number!=null&&n2.Number.Valid&&n2.Number.Current==293&&n2.Number.Maximum==293,"template 293/293 não reconhecido: "+(n2.Number==null?"null":n2.Number.Error));
            Reading realHp=RealCrop(false,"295/295",993);Need(realHp.Valid&&realHp.Percent==100&&realHp.Number!=null&&realHp.Number.Valid&&realHp.Number.Current==295&&realHp.Number.Maximum==295,"crop real HP falhou: "+(realHp.Number==null?realHp.Error:realHp.Number.Error));
            Reading realMp=RealCrop(true,"140/200",694);Need(realMp.Valid&&Math.Abs(realMp.Percent-70)<=1&&realMp.Number!=null&&realMp.Number.Valid&&realMp.Number.Current==140&&realMp.Number.Maximum==200,"crop real MP falhou: "+(realMp.Number==null?realMp.Error:realMp.Number.Error));
            Reading currentHp=RealCrop(false,"127/295",427);Need(currentHp.Valid&&Math.Abs(currentHp.Percent-43)<=1&&currentHp.Number!=null&&currentHp.Number.Valid&&currentHp.Number.Current==127&&currentHp.Number.Maximum==295,"crop real atual HP falhou: "+(currentHp.Number==null?currentHp.Error:currentHp.Number.Error));
            Reading currentMp=RealCrop(true,"30/200",148);Need(currentMp.Valid&&Math.Abs(currentMp.Percent-15)<=1&&currentMp.Number!=null&&currentMp.Number.Valid&&currentMp.Number.Current==30&&currentMp.Number.Maximum==200,"crop real atual MP falhou: "+(currentMp.Number==null?currentMp.Error:currentMp.Number.Error));
            Reading paddedHp=PaddedRealCrop(false,"295/295",993),paddedMp=PaddedRealCrop(true,"140/200",694);Need(paddedHp.Valid&&paddedHp.Number.Valid&&paddedHp.Percent==realHp.Percent&&paddedHp.Number.Current==realHp.Number.Current,"overload ROI local alterou HP");Need(paddedMp.Valid&&paddedMp.Number.Valid&&paddedMp.Percent==realMp.Percent&&paddedMp.Number.Current==realMp.Number.Current,"overload ROI local alterou MP");RoiMemorySmoke();
            Reading disagree=ExactNumber(50,"24/200");Need(disagree.Valid&&disagree.Percent==50&&disagree.Number!=null&&!disagree.Number.Valid,"número divergente não falhou seguro");
            if(args.Length==2){LabelledFile(args[0],"HP",127,295,43);LabelledFile(args[1],"MP",30,200,15);}
            Console.WriteLine("BAR SMOKE OK: crops reais atuais HP=127/295 e MP=30/200; preservados 295/295 e 140/200; 6/8 strict e divergência fail-safe");return 0;
        }
    }
}
