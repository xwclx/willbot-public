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
        static void Capture(MainForm form,string path){using(Bitmap image=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(image,new Rectangle(Point.Empty,form.Size));image.Save(path,System.Drawing.Imaging.ImageFormat.Png);}}
#endif
        [STAThread]
        static void Main(string[] args) {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // Precisão do timer: permite que os intervalos (ex.: Push Loot,
            // General, Eat Food) respeitem o ms que o usuário configura, mesmo
            // valores baixos (1-30 ms). Sem isso o Sleep fica preso em ~15,6 ms.
            TimerPrecision.Enable();
            Application.ApplicationExit += delegate { TimerPrecision.Disable(); };
#if SMOKE
            // Build de teste (build.ps1 -Smoke / build-smoke.ps1): honra
            // --smoke-ui para abrir a UI sem login obrigatório e capturar as
            // páginas. O construtor de bypass do MainForm também é #if SMOKE,
            // então este caminho só existe aqui — nunca no executável vendido.
            bool smoke = args != null && args.Length > 0 && args[0] == "--smoke-ui";
            MainForm form = smoke ? new MainForm(new SmokeHotkeyPlatform(), true) : new MainForm();
            if (smoke) {
                // Janela invisível durante os testes: não aparece na tela nem na
                // barra de tarefas (não atrapalha o usuário). Usamos Opacity=0 +
                // posição fora do desktop em vez de Minimized porque o
                // DrawToBitmap das capturas exige o layout renderizado.
                form.Opacity = 0;
                form.ShowInTaskbar = false;
                form.Location = new Point(-32000, -32000);
                form.Shown += delegate {
                    form.BeginInvoke(new Action(delegate {
                        try {
                            // Aguarda a estabilização do layout (as páginas são
                            // construídas de forma pesada; sem essa espera o
                            // ScrollPageToEndForSmoke falha de forma intermitente).
                            for (int settle = 0; settle < 20; settle++) { Application.DoEvents(); System.Threading.Thread.Sleep(15); }
                            form.Size = new Size(320, 560);
                            form.Refresh();
                            Application.DoEvents();
                            if (args.Length > 1) System.IO.File.WriteAllText(args[1], form.TabMetrics());
                            if (args.Length > 2) {
                                string directory = System.IO.Path.GetDirectoryName(args[2]);
                                string name = System.IO.Path.GetFileNameWithoutExtension(args[2]);
                                string[] pages = { "general", "heal", "fishing", "trainer", "tools", "hotkeys", "debug" };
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
