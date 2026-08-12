using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

namespace UOPilotNew {
    // Read-only diagnostic harness. It never restores, activates or sends input to the client.
    class RealBarReadHarness {
        delegate bool EnumProc(IntPtr h,IntPtr p);
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left,Top,Right,Bottom; }
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X,Y; }
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc callback,IntPtr p);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll",CharSet=CharSet.Auto)] static extern int GetWindowText(IntPtr h,StringBuilder text,int max);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out RECT r);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref POINT p);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);

        static string Title(IntPtr h){StringBuilder s=new StringBuilder(512);GetWindowText(h,s,s.Capacity);return s.ToString();}
        public static int Main(string[] args){
            IntPtr target=IntPtr.Zero,minimized=IntPtr.Zero;
            EnumWindows(delegate(IntPtr h,IntPtr p){string t=Title(h);if(IsWindowVisible(h)&&t.IndexOf("DeusOLD - Pokerdota",StringComparison.OrdinalIgnoreCase)>=0){if(IsIconic(h))minimized=h;else{target=h;return false;}}return true;},IntPtr.Zero);
            if(target==IntPtr.Zero&&minimized!=IntPtr.Zero){Console.WriteLine("BLOQUEADO: janela minimizada; não foi restaurada");return 3;}
            if(target==IntPtr.Zero){Console.WriteLine("BLOQUEADO: janela DeusOLD - Pokerdota visível não encontrada");return 2;}
            RECT cr;POINT origin=new POINT();if(!GetClientRect(target,out cr)||!ClientToScreen(target,ref origin)){Console.WriteLine("BLOQUEADO: cliente indisponível");return 4;}
            int w=cr.Right-cr.Left,hgt=cr.Bottom-cr.Top;uint pid;GetWindowThreadProcessId(target,out pid);
            Bar hpBar=new Bar{Set=true,Kind="HP",X=0.07382812f,Y=0.00292184087f,W=0.3917969f,H=0.0138787432f};
            Bar mpBar=new Bar{Set=true,Kind="MP",X=0.465234369f,Y=0.0021913806f,W=0.3917969f,H=0.0131482836f};
            Rectangle hb,mb;string geometryError;if(!BarReader.TryGetBounds(new Size(w,hgt),hpBar,out hb,out geometryError)||!BarReader.TryGetBounds(new Size(w,hgt),mpBar,out mb,out geometryError)){Console.WriteLine("BLOQUEADO: "+geometryError);return 4;}
            GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();long before=GC.GetTotalMemory(true);Reading hp=null,mp=null;bool focusPreserved=true,cursorPreserved=true,barsValid=true,numbersCoherent=true,unknownsExplicit=true;int hpNumericTicks=0,mpNumericTicks=0,bothNumericTicks=0;
            for(int update=0;update<20;update++){
                RECT now;POINT currentOrigin=new POINT();uint currentPid;if(!IsWindow(target)||!IsWindowVisible(target)||IsIconic(target)||GetWindowThreadProcessId(target,out currentPid)==0||currentPid!=pid||!GetClientRect(target,out now)||!ClientToScreen(target,ref currentOrigin)||now.Right-now.Left!=w||now.Bottom-now.Top!=hgt){Console.WriteLine("BLOQUEADO: alvo/cliente mudou no update "+(update+1));return 5;}
                IntPtr focusBefore=GetForegroundWindow();POINT cursorBefore;GetCursorPos(out cursorBefore);
                hp=CaptureRead(currentOrigin,hb,hpBar);mp=CaptureRead(currentOrigin,mb,mpBar);
                bool hpNumber=NumberAvailable(hp),mpNumber=NumberAvailable(mp);if(hpNumber)hpNumericTicks++;if(mpNumber)mpNumericTicks++;if(hpNumber&&mpNumber)bothNumericTicks++;
                barsValid=barsValid&&PercentAvailable(hp)&&PercentAvailable(mp);numbersCoherent=numbersCoherent&&AcceptedNumberAgrees(hp)&&AcceptedNumberAgrees(mp);unknownsExplicit=unknownsExplicit&&UnknownIsExplicit(hp)&&UnknownIsExplicit(mp);
                POINT cursorAfter;GetCursorPos(out cursorAfter);focusPreserved=focusPreserved&&focusBefore==GetForegroundWindow();cursorPreserved=cursorPreserved&&cursorBefore.X==cursorAfter.X&&cursorBefore.Y==cursorAfter.Y;
                System.Threading.Thread.Sleep(500);
            }
            GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();long afterMemory=GC.GetTotalMemory(true),delta=afterMemory-before;bool memoryStable=Math.Abs(delta)<2*1024*1024;
            int captureBytes=(hb.Width+2)*(hb.Height+2)*3+(mb.Width+2)*(mb.Height+2)*3;
            Console.WriteLine("CAPTURA READ-ONLY ROI: HP "+(hb.Width+2)+"x"+(hb.Height+2)+" + MP "+(mb.Width+2)+"x"+(mb.Height+2)+"; 20 atualizações/10s; foco preservado="+focusPreserved+"; cursor preservado="+cursorPreserved+"; noInput=true");
            Console.WriteLine("MEMÓRIA: delta GC após 20 updates="+delta+" bytes; bytes de bitmap estimados/tick="+captureBytes);
            Console.WriteLine("HP: "+Summary(hp));
            Console.WriteLine("MP: "+Summary(mp));
            Console.WriteLine("TICKS NUMÉRICOS VÁLIDOS: HP="+hpNumericTicks+"/20; MP="+mpNumericTicks+"/20; ambos="+bothNumericTicks+"/20");
            Console.WriteLine("CONFIRMAÇÃO DINÂMICA: percentuais válidos="+barsValid+"; todo número aceito concorda ratio/barra="+numbersCoherent+"; desconhecidos explícitos="+unknownsExplicit+"; memória estável="+memoryStable);
            // Focus and cursor are observations, not a pass gate: another process
            // may legitimately change either during 10 seconds.  Keeping them out
            // of the value verdict avoids attributing external input to this
            // read-only harness while still reporting each signal independently.
            return memoryStable&&barsValid&&numbersCoherent&&unknownsExplicit&&w>0&&hgt>0?0:5;
        }
        static Reading CaptureRead(POINT origin,Rectangle bounds,Bar bar){Rectangle crop=bounds;crop.Inflate(1,1);Rectangle local=new Rectangle(bounds.X-crop.X,bounds.Y-crop.Y,bounds.Width,bounds.Height);using(Bitmap image=new Bitmap(crop.Width,crop.Height,PixelFormat.Format24bppRgb)){using(Graphics g=Graphics.FromImage(image))g.CopyFromScreen(origin.X+crop.X,origin.Y+crop.Y,0,0,crop.Size,CopyPixelOperation.SourceCopy);return BarReader.Read(image,bar,local);}}
        static bool PercentAvailable(Reading r){return r!=null&&r.Valid&&r.Percent>=0&&r.Percent<=100&&r.UsableWidth>0;}
        static bool NumberAvailable(Reading r){return PercentAvailable(r)&&r.Number!=null&&r.Number.Valid;}
        static bool AcceptedNumberAgrees(Reading r){if(!NumberAvailable(r))return true;if(r.Number.Maximum<=0||r.Number.Current<0||r.Number.Current>r.Number.Maximum)return false;int ratio=(int)Math.Round(r.Number.Current*100.0/r.Number.Maximum);int tolerance=Math.Max(4,(int)Math.Ceiling(200.0/Math.Max(1,r.UsableWidth)));return Math.Abs(ratio-r.Percent)<=tolerance;}
        static bool UnknownIsExplicit(Reading r){if(!PercentAvailable(r))return true;if(r.Number==null)return false;return r.Number.Valid||(!String.IsNullOrEmpty(r.Number.Error)&&r.Number.Error.StartsWith("número indisponível",StringComparison.OrdinalIgnoreCase));}
        static string Summary(Reading r){if(r==null||!r.Valid)return "inválida ("+(r==null?"null":r.Error)+")";string number=r.Number!=null&&r.Number.Valid?r.Number.Current+"/"+r.Number.Maximum+" conf="+r.Number.Confidence+"%":"número indisponível ("+(r.Number==null?"sem resultado":r.Number.Error)+")";return number+", "+r.Percent+"%, confiança barra="+r.Confidence+"%, método="+r.Error;}
    }
}
