using System;
using System.Windows.Forms;
using System.Drawing;

namespace UOPilotNew {
    static class Program {
        sealed class SmokeHotkeyPlatform:IGlobalHotkeyPlatform {public bool Register(IntPtr h,int id,int modifiers,int key){return true;}public bool Unregister(IntPtr h,int id){return true;}public int LastError{get{return 0;}}}
        static void Capture(MainForm form,string path){using(Bitmap image=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(image,new Rectangle(Point.Empty,form.Size));image.Save(path,System.Drawing.Imaging.ImageFormat.Png);}}
        [STAThread]
        static void Main(string[] args) { Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);bool smoke=args!=null&&args.Length>0&&args[0]=="--smoke-ui";MainForm form=smoke?new MainForm(new SmokeHotkeyPlatform()):new MainForm();if(smoke){form.TopMost=true;form.Shown+=delegate{form.BeginInvoke(new Action(delegate{try{form.Size=new Size(320,560);form.Refresh();Application.DoEvents();if(args.Length>1)System.IO.File.WriteAllText(args[1],form.TabMetrics());if(args.Length>2){string directory=System.IO.Path.GetDirectoryName(args[2]),name=System.IO.Path.GetFileNameWithoutExtension(args[2]);string[] pages={"general","heal","fishing","trainer","tools","debug","hotkeys"};form.Size=new Size(330,720);for(int i=0;i<7;i++){form.ScrollPageTopForSmoke(i);form.Refresh();Application.DoEvents();Capture(form,System.IO.Path.Combine(directory,name+"-330-"+pages[i]+".png"));}form.Size=new Size(600,720);for(int i=0;i<2;i++){form.ScrollPageTopForSmoke(i);form.Refresh();Application.DoEvents();Capture(form,System.IO.Path.Combine(directory,name+"-600-"+pages[i]+".png"));}form.Size=new Size(320,560);for(int i=0;i<7;i++){form.ScrollPageTopForSmoke(i);form.Refresh();Application.DoEvents();Capture(form,System.IO.Path.Combine(directory,name+"-320-"+pages[i]+"-top.png"));if(!form.ScrollPageToEndForSmoke(i))throw new InvalidOperationException("Último controle inacessível na página "+pages[i]);form.Refresh();Capture(form,System.IO.Path.Combine(directory,name+"-320-"+pages[i]+"-end.png"));}form.Size=new Size(330,720);form.ScrollPageTopForSmoke(2);Capture(form,args[2]);}}catch(Exception ex){Environment.ExitCode=2;if(args.Length>1)System.IO.File.WriteAllText(args[1]+".error",ex.ToString());}form.Close();}));};}Application.Run(form); }
    }
}
