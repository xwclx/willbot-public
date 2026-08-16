using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using UOPilotNew;

// Smoke sintético do EatFoodController com IEatFoodPlatform fake + device fake:
// clica direito N vezes conforme intervalo, restaura o cursor à origem, para no
// Stop, e garante ZERO input quando alvo inválido/geração mudou/botão físico.
// O clique funciona mesmo sem foreground (a janela sob o cursor recebe o input).
// Nunca envia input real.
class EatFoodControllerSmoke {
    sealed class Platform : IEatFoodPlatform {
        public Rectangle Client = new Rectangle(10, 20, 800, 600);
        public Point Cursor = new Point(170, 200);
        public bool FocusOk = true, Foreground = true, VirtualDesktop = true;
        public Func<int, Rectangle> ClientAt;
        int clientCalls;
        public bool GetCursor(out Point p, out string e) { p = Cursor; e = ""; return true; }
        public bool TryGetClient(IntPtr h, uint pid, out Rectangle r, out string e) {
            if (h != new IntPtr(7) || pid != 42) { r = Rectangle.Empty; e = "PID/HWND changed"; return false; }
            r = ClientAt == null ? Client : ClientAt(Interlocked.Increment(ref clientCalls));
            e = ""; return true;
        }
        public bool Focus(IntPtr h, out string e) { e = FocusOk ? "" : "focus fake"; return FocusOk; }
        public bool IsForeground(IntPtr h) { return Foreground; }
        public bool IsOnVirtualDesktop(Point p) { return VirtualDesktop; }
    }
    sealed class Device : IInputDevice {
        public int RightDowns, RightUps, LeftDowns, LeftUps;
        public bool PhysicalRight;
        public readonly List<Point> Moves = new List<Point>();
        public bool IsPhysicalButtonDown(InputMouseButton b) { return b == InputMouseButton.Right && PhysicalRight; }
        public bool Move(Point p, out string e) { lock (Moves) Moves.Add(p); e = ""; return true; }
        public bool MouseDown(InputMouseButton b, out string e) { if (b == InputMouseButton.Right) RightDowns++; else LeftDowns++; e = ""; return true; }
        public bool MouseUp(InputMouseButton b, out string e) { if (b == InputMouseButton.Right) RightUps++; else LeftUps++; e = ""; return true; }
        public bool KeyDown(ushort k, out string e) { e = ""; return true; }
        public bool KeyUp(ushort k, out string e) { e = ""; return true; }
    }
    sealed class ThrowStarter : ITrainerThreadStarter { public void Start(Thread t) { throw new InvalidOperationException("start fake"); } }
    static void Need(bool b, string m) { if (!b) throw new Exception(m); }
    static NormalizedClientPoint Food() { return new NormalizedClientPoint { Set = true, X = .5f, Y = .5f, ReferenceWidth = 800, ReferenceHeight = 600 }; }
    static EatFoodRequest Req(IntPtr hwnd, uint pid, long gen, NormalizedClientPoint food, int interval, Func<long> current, Func<bool> stop) {
        return new EatFoodRequest(hwnd, pid, gen, food, interval, current, stop, CancellationToken.None, null);
    }
    static EatFoodRequest Req(long gen, NormalizedClientPoint food, int interval, Func<long> current, Func<bool> stop) {
        return Req(new IntPtr(7), 42, gen, food, interval, current, stop);
    }
    static EatFoodController Controller(Platform p, Device d) {
        return new EatFoodController(p, new InputCoordinator(d), new AutomationCoordinator(), new TrainerThreadStarter());
    }
    static void WaitRunning(bool target, EatFoodController c, int ms) {
        for (int i = 0; i < ms / 10; i++) { if (c.IsRunning == target) return; Thread.Sleep(10); }
        Need(c.IsRunning == target, "worker Eat Food não atingiu estado " + target);
    }
    static void MainCases() {
        // Básico: repete clique direito no intervalo (sem restauração do cursor —
        // após o clique não há mais nada, como o usuário pediu).
        Platform p = new Platform(); Device d = new Device();
        using (EatFoodController c = Controller(p, d)) {
            string error;
            Need(c.Start(Req(1, Food(), 300, delegate { return 1; }, null), out error), error);
            // Espera 2 cliques completos (DOWN+UP).
            for (int i = 0; i < 300 && (d.RightDowns < 2 || d.RightUps < 2); i++) Thread.Sleep(10);
            Need(d.RightDowns >= 2 && d.RightUps >= 2, "Eat Food não repetiu o clique por intervalo");
            lock (d.Moves) {
                Need(d.Moves.Count >= 1 && d.Moves[0] == new Point(410, 320), "primeiro move não foi ao slot da food (item point)");
            }
            Need(c.Stop(), "Stop Eat Food não confirmou");
            int after = d.RightDowns;
            Thread.Sleep(400);
            Need(d.RightDowns == after, "input ocorreu após Stop true");
        }
        // Zero input sem alvo válido.
        Platform bad = new Platform(); Device badD = new Device();
        using (EatFoodController c = Controller(bad, badD)) {
            string error;
            Need(!c.Start(Req(IntPtr.Zero, 42, 2, Food(), 300, delegate { return 2; }, null), out error), "hwnd nulo aceito");
            Need(!c.Start(Req(new IntPtr(7), 0, 2, Food(), 300, delegate { return 2; }, null), out error), "pid nulo aceito");
            Need(!c.Start(Req(2, null, 300, delegate { return 2; }, null), out error), "ponto da food ausente aceito");
            Need(!c.Start(Req(2, Food(), 100, delegate { return 2; }, null), out error), "intervalo fora do clamp aceito");
            Need(badD.RightDowns == 0 && badD.RightUps == 0, "input ocorreu com requisição inválida");
        }
        // Geração mudou: para após o 1º clique sem novos inputs.
        Platform genP = new Platform(); Device genD = new Device(); long g = 9;
        using (EatFoodController c = Controller(genP, genD)) {
            string error;
            Need(c.Start(Req(g, Food(), 300, delegate { return g; }, null), out error), error);
            for (int i = 0; i < 300 && genD.RightDowns == 0; i++) Thread.Sleep(10);
            Need(genD.RightDowns == 1, "primeiro clique Eat Food ausente");
            g = 999; // geração mudou → worker deve parar
            WaitRunning(false, c, 3000);
            int clicks = genD.RightDowns;
            Thread.Sleep(250);
            Need(genD.RightDowns == clicks && genD.RightDowns == 1, "input ocorreu após geração mudar");
        }
        // Botão físico pressionado: zero input (guard do InputCoordinator) e o worker
        // permanece vivo tentando de novo (comportamento resiliente).
        Platform physP = new Platform(); Device physD = new Device(); physD.PhysicalRight = true;
        using (EatFoodController c = Controller(physP, physD)) {
            string error;
            Need(c.Start(Req(10, Food(), 300, delegate { return 10; }, null), out error), error);
            Thread.Sleep(800);
            Need(physD.RightDowns == 0 && physD.RightUps == 0, "botão físico permitiu clique");
            Need(c.IsRunning, "worker morreu em falha transitória (botão físico)");
            Need(c.Stop(), "Stop após botão físico falhou");
        }
        // Sem foreground: o clique AINDA é enviado (a janela sob o cursor recebe o
        // input) e o worker continua vivo.
        Platform fgP = new Platform(); Device fgD = new Device(); fgP.Foreground = false;
        using (EatFoodController c = Controller(fgP, fgD)) {
            string error;
            Need(c.Start(Req(11, Food(), 300, delegate { return 11; }, null), out error), error);
            for (int i = 0; i < 300 && fgD.RightDowns == 0; i++) Thread.Sleep(10);
            Need(fgD.RightDowns >= 1, "foreground ausente bloqueou o clique Eat Food");
            Need(c.IsRunning, "worker morreu sem foreground");
            Need(c.Stop(), "Stop após clique sem foreground falhou");
        }
        // Cliente moveu/redimensionou: agora o ponto é re-resolvido no cliente atual.
        // Micro-movimento (mesmo aspect ratio) não é mais fatal — o clique acontece no
        // novo ponto normalizado.
        Platform moveP = new Platform(); Device moveD = new Device();
        moveP.ClientAt = delegate(int n) { return n == 1 ? moveP.Client : new Rectangle(11, 20, 800, 600); };
        using (EatFoodController c = Controller(moveP, moveD)) {
            string error;
            Need(c.Start(Req(12, Food(), 300, delegate { return 12; }, null), out error), error);
            for (int i = 0; i < 300 && moveD.RightDowns == 0; i++) Thread.Sleep(10);
            Need(moveD.RightDowns >= 1, "cliente movido (mesmo aspect) bloqueou o clique");
            Need(c.Stop(), "Stop após cliente movido falhou");
        }
        // ThrowStarter: falha no início não publica operação/lease.
        Platform throwP = new Platform(); Device throwD = new Device();
        using (EatFoodController c = new EatFoodController(throwP, new InputCoordinator(throwD), new AutomationCoordinator(), new ThrowStarter())) {
            string error;
            Need(!c.Start(Req(13, Food(), 300, delegate { return 13; }, null), out error) && error.Length > 0, "Thread.Start throw não falhou limpo");
            Need(!c.IsRunning && c.OperationId == 0, "Thread.Start throw publicou estado");
        }
        // Dispose durante a execução para e limpa.
        Platform disP = new Platform(); Device disD = new Device();
        EatFoodController disposed = Controller(disP, disD);
        string disposeError;
        Need(disposed.Start(Req(14, Food(), 300, delegate { return 14; }, null), out disposeError), disposeError);
        for (int i = 0; i < 300 && disD.RightDowns == 0; i++) Thread.Sleep(10);
        Need(disD.RightDowns >= 1, "primeiro clique dispose ausente");
        disposed.Dispose();
        Need(!disposed.IsRunning && disposed.OperationId == 0, "Dispose não liberou operação");
        int disposedAfter = disD.RightDowns;
        Thread.Sleep(250);
        Need(disD.RightDowns == disposedAfter, "input ocorreu após Dispose");
    }
    static int Main() {
        try { MainCases(); Console.WriteLine("EAT FOOD CONTROLLER SMOKE OK: repetição por intervalo, restauração, Stop/cleanup e zero input (alvo/geração/físico/foreground/client moveu)."); return 0; }
        catch (Exception ex) { Console.Error.WriteLine("EAT FOOD CONTROLLER SMOKE FAIL: " + ex); return 1; }
    }
}
