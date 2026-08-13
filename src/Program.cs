using System;
using System.Windows.Forms;
using System.Drawing;

namespace UOPilotNew {
    static class Program {
#if SMOKE
        // Plataforma de hotkeys falsa e captura de tela usadas APENAS pelo
        // smoke de UI (--smoke-ui). Não existem no executável de produção:
        // o build de produção (build.ps1 sem -Smoke) não define SMOKE e este
        // bloco é removido na compilação.
        sealed class SmokeHotkeyPlatform:IGlobalHotkeyPlatform {public bool Register(IntPtr h,int id,int modifiers,int key){return true;}public bool Unregister(IntPtr h,int id){return true;}public int LastError{get{return 0;}}}
        static void Capture(MainForm form,string path){
            using(Bitmap image=new Bitmap(form.Width,form.Height)){
                form.DrawToBitmap(image,new Rectangle(Point.Empty,form.Size));
                // Respeita a Region recortada do topo: fora da silhueta o pixel
                // vira transparente (alpha=0) para a screenshot mostrar o recorte.
                // A Region do Form é em coords do CLIENTE; o bitmap é em coords da
                // JANELA, então desloca a Region pelo deslocamento do cliente.
                Region region=form.Region;
                if(region!=null){
                    Rectangle formRect=form.Bounds;
                    Rectangle clientScreen=form.RectangleToScreen(form.ClientRectangle);
                    int ox=clientScreen.Left-formRect.Left,oy=clientScreen.Top-formRect.Top;
                    using(Graphics g=Graphics.FromImage(image)){
                        Region outside=new Region(new Rectangle(0,0,image.Width,image.Height));
                        Region shifted=region.Clone();
                        shifted.Translate(ox,oy);
                        outside.Exclude(shifted);
                        g.CompositingMode=System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                        using(SolidBrush clear=new SolidBrush(Color.Transparent))g.FillRegion(clear,outside);
                        shifted.Dispose();
                        outside.Dispose();
                    }
                }
                image.Save(path,System.Drawing.Imaging.ImageFormat.Png);
            }
        }
#endif
        [STAThread]
        static void Main(string[] args) {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
#if SMOKE
            // Build de teste (build.ps1 -Smoke / build-smoke.ps1): honra
            // --smoke-ui para abrir a UI sem login obrigatório e capturar as
            // páginas. O construtor de bypass do MainForm também é #if SMOKE,
            // então este caminho só existe aqui — nunca no executável vendido.
            bool smoke = args != null && args.Length > 0 && args[0] == "--smoke-ui";
            MainForm form = smoke ? new MainForm(new SmokeHotkeyPlatform(), true) : new MainForm();
            if (smoke) {
                form.TopMost = true;
                form.Shown += delegate {
                    form.BeginInvoke(new Action(delegate {
                        try {
                            form.Size = new Size(320, 560);
                            form.Refresh();
                            Application.DoEvents();
                            if (args.Length > 1) System.IO.File.WriteAllText(args[1], form.TabMetrics());
                            if (args.Length > 2) {
                                string directory = System.IO.Path.GetDirectoryName(args[2]);
                                string name = System.IO.Path.GetFileNameWithoutExtension(args[2]);
                                string[] pages = { "general", "heal", "fishing", "trainer", "tools", "debug", "hotkeys" };
                                form.Size = new Size(330, 720);
                                for (int i = 0; i < 7; i++) { form.ScrollPageTopForSmoke(i); form.Refresh(); Application.DoEvents(); Capture(form, System.IO.Path.Combine(directory, name + "-330-" + pages[i] + ".png")); }
                                form.Size = new Size(600, 720);
                                for (int i = 0; i < 2; i++) { form.ScrollPageTopForSmoke(i); form.Refresh(); Application.DoEvents(); Capture(form, System.IO.Path.Combine(directory, name + "-600-" + pages[i] + ".png")); }
                                form.Size = new Size(320, 560);
                                for (int i = 0; i < 7; i++) {
                                    form.ScrollPageTopForSmoke(i);
                                    form.Refresh();
                                    Application.DoEvents();
                                    Capture(form, System.IO.Path.Combine(directory, name + "-320-" + pages[i] + "-top.png"));
                                    if (!form.ScrollPageToEndForSmoke(i)) throw new InvalidOperationException("Último controle inacessível na página " + pages[i]);
                                    form.Refresh();
                                    Capture(form, System.IO.Path.Combine(directory, name + "-320-" + pages[i] + "-end.png"));
                                }
                                form.Size = new Size(330, 720);
                                form.ScrollPageTopForSmoke(2);
                                Capture(form, args[2]);
                            }
                        } catch (Exception ex) {
                            Environment.ExitCode = 2;
                            if (args.Length > 1) System.IO.File.WriteAllText(args[1] + ".error", ex.ToString());
                        }
                        form.Close();
                    }));
                };
            }
            Application.Run(form);
#else
            // Build de PRODUÇÃO (build.ps1 sem -Smoke): --smoke-ui é um caminho
            // de teste que permite pular o login obrigatório. NUNCA é honrado
            // no executável vendido: quando recebido, o app fecha imediatamente
            // sem abrir a janela principal (Blocker B3).
            if (args != null && args.Length > 0 && args[0] == "--smoke-ui") return;
            Application.Run(new MainForm());
#endif
        }
    }
}
