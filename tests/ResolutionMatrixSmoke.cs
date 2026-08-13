using System;
using System.Drawing;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using UOPilotNew;

// ResolutionMatrixSmoke — valida que a interface do Willbot se comporta bem em
// vários tamanhos de janela, simulando as diferentes resoluções/telas que os
// clientes podem ter (notebooks pequenos, desktops, 4K, janelas reduzidas).
//
// O programa é dimensionável (FormBorderStyle.Sizable) e o conteúdo é fluido
// (TableLayout + AutoScroll). Este teste abre a UI com um plano Premium fake,
// redimensiona a janela para uma matriz de tamanhos representativos e verifica
// em cada um:
//   - nenhum controle interativo fica cortado (InteractiveClipped=0)
//   - todas as 7 páginas continuam alcançáveis rolando (EndReachablePages=7)
//   - nenhuma página precisa de rolagem HORIZONTAL (HorizontalScroll=False)
//
// Uso: resolution-test.ps1 (ou: UOPilotNew.ResolutionMatrixSmoke.exe <UOPilotNew.exe>)

class ResolutionMatrixSmoke {
    sealed class Platform : IGlobalHotkeyPlatform {
        public bool Register(IntPtr h, int id, int m, int k) { return true; }
        public bool Unregister(IntPtr h, int id) { return true; }
        public int LastError { get { return 0; } }
    }

    static void Need(bool ok, string message) { if (!ok) throw new Exception(message); }

    static string MetricsFor(Form form, Type main, BindingFlags hidden, int width, int height) {
        // Força o tamanho desejado (respeitando MinimumSize e os limites da tela).
        form.Size = new Size(width, height);
        Application.DoEvents();
        MethodInfo tabMetrics = main.GetMethod("TabMetrics", hidden);
        Need(tabMetrics != null, "TabMetrics ausente no MainForm");
        return (string)tabMetrics.Invoke(form, null);
    }

    static void CheckSize(Form form, Type main, BindingFlags hidden, int width, int height, StringBuilder report) {
        string m = MetricsFor(form, main, hidden, width, height);
        bool clipped = m.Contains("InteractiveClipped=0");
        bool pages = m.Contains("PagesWithoutClipping=7") && m.Contains("EndReachablePages=7");
        bool horizontal = m.Contains("HorizontalScroll=False");
        // Extrai o tamanho real aplicado (a janela pode ter sido limitada pela tela).
        string actual = "?";
        int i = m.IndexOf("ActualSize=");
        if (i >= 0) { int j = m.IndexOf(';', i); actual = m.Substring(i + "ActualSize=".Length, (j > i ? j : m.Length) - (i + "ActualSize=".Length)); }
        bool ok = clipped && pages && horizontal;
        report.AppendLine(string.Format("{0,-12} -> OK={1} actual={2,-10} clipped={3,-6} pages={4,-6} horiz={5}",
            width + "x" + height,
            ok ? "PASS" : "FAIL",
            actual,
            clipped ? "0" : ">0",
            pages ? "7/7" : "falhou",
            horizontal ? "nao" : "SIM"));
        Need(ok, "Falha de layout em " + width + "x" + height + ": " + m);
    }

    [STAThread]
    static int Main(string[] args) {
        Form form = null;
        try {
            if (args.Length < 1) { Console.Error.WriteLine("Uso: ResolutionMatrixSmoke <caminho/UOPilotNew.exe>"); return 2; }
            Assembly app = Assembly.LoadFrom(args[0]);
            Type main = app.GetType("UOPilotNew.MainForm", true);
            BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            ConstructorInfo ctor = main.GetConstructor(hidden, null, new Type[] { typeof(IGlobalHotkeyPlatform), typeof(IPlanProvider) }, null);
            Need(ctor != null, "construtor de smoke (platform, provider) ausente");
            form = (Form)ctor.Invoke(new object[] { new Platform(), new FakePlanProvider(Edition.Premium) });
            form.Show();
            Application.DoEvents();

            StringBuilder report = new StringBuilder();
            report.AppendLine("ResolutionMatrixSmoke — matriz de tamanhos de janela");
            report.AppendLine("(cada linha = simulacao de uma resolucao/tela de cliente)");
            report.AppendLine("-----------------------------------------------------------------");

            // Matriz de tamanhos representativos:
            //  - 320x560: o tamanho MÍNIMO permitido pela janela.
            //  - 330x720: tamanho padrão da janela.
            //  - 400x600: janela reduzida (cliente com tela 800x600).
            //  - 640x480: janela bem pequena (notebook antigo).
            //  - 1024x600: netbook.
            //  - 1280x720: HD em janela (1366x768 no modo não-maximizado).
            //  - 1920x1080: Full HD maximizado/janela grande.
            //  - 2560x1440: QHD (telas maiores).
            //  - 3840x2160: 4K (mesmo sendo DPI-aware, o layout fluido precisa continuar ok).
            int[,] matrix = new int[,] {
                { 320, 560 },
                { 330, 720 },
                { 400, 600 },
                { 640, 480 },
                { 1024, 600 },
                { 1280, 720 },
                { 1920, 1080 },
                { 2560, 1440 },
                { 3840, 2160 },
            };

            for (int r = 0; r < matrix.GetLength(0); r++) {
                CheckSize(form, main, hidden, matrix[r, 0], matrix[r, 1], report);
            }

            // Volta para o tamanho padrão ao final.
            form.Size = new Size(330, 720);
            Application.DoEvents();

            Console.WriteLine(report.ToString());
            Console.WriteLine("RESOLUTION MATRIX SMOKE OK: UI fluida e sem cortes em todos os tamanhos testados.");
            return 0;
        } catch (Exception ex) {
            Console.Error.WriteLine("RESOLUTION MATRIX FAIL: " + ex);
            return 1;
        } finally {
            if (form != null) form.Dispose();
        }
    }
}
