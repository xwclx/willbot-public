using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading;
using UOPilotNew;

// Smoke sintético do MoveController (aba Tools, 2 macros em sequência) com
// IAlarmPlatform fake e backgroundSender fake que grava as teclas:
// baseline idêntico não envia nada; mudança significativa envia
// K1D,K1U → intervalo1 → K2D,K2U → intervalo2; disparo durante sequência em
// andamento é descartado (busy); STOP aborta a sequência sem input pendente;
// validações recusam região/tecla/alvo inválidos.
class MoveControllerSmoke {
    sealed class Platform : IAlarmPlatform {
        public Rectangle Client = new Rectangle(0, 0, 100, 100);
        public Bitmap Next;
        public bool TargetOk = true;
        public bool TryGetClient(IntPtr hwnd, uint pid, out Rectangle client) { client = Client; return true; }
        public bool CaptureScreen(Rectangle roi, out Bitmap bitmap, out string error) {
            if (Next == null) { bitmap = null; error = "captura fake indisponível"; return false; }
            lock (this) {
                bitmap = Clone(Next);
                if (bitmap.Width != roi.Width || bitmap.Height != roi.Height) {
                    Bitmap resized = new Bitmap(roi.Width, roi.Height, PixelFormat.Format24bppRgb);
                    using (Graphics g = Graphics.FromImage(resized)) g.DrawImage(bitmap, 0, 0, roi.Width, roi.Height);
                    bitmap.Dispose(); bitmap = resized;
                }
            }
            error = ""; return true;
        }
        public bool TargetValid(IntPtr hwnd, uint pid) { return TargetOk; }
        static Bitmap Clone(Bitmap src) {
            Bitmap copy = new Bitmap(src.Width, src.Height, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(copy)) g.DrawImageUnscaled(src, 0, 0);
            return copy;
        }
    }
    sealed class KeyRecorder {
        readonly object gate = new object();
        readonly List<string> keys = new List<string>();
        readonly List<long> ticks = new List<long>();
        public bool FailAll;
        public string Send(IntPtr hwnd, ushort vk, bool up) {
            if (FailAll) return "envio fake recusado";
            lock (gate) { keys.Add((vk == 0x70 ? "K1" : "K2") + (up ? "U" : "D")); ticks.Add(DateTime.UtcNow.Ticks); }
            return "";
        }
        public string[] Snapshot() { lock (gate) return keys.ToArray(); }
        public long TickAt(int index) { lock (gate) return ticks[index]; }
        public int Count { get { lock (gate) return keys.Count; } }
    }
    static Bitmap Gray(int w, int h, byte value) {
        Bitmap b = new Bitmap(w, h, PixelFormat.Format24bppRgb);
        using (Graphics g = Graphics.FromImage(b)) g.Clear(Color.FromArgb(value, value, value));
        return b;
    }
    static Bitmap Significant(int w, int h) {
        Bitmap b = Gray(w, h, 128);
        int[] xs = { 10, 20, 30, 40, 10 }, ys = { 10, 20, 30, 40, 30 };
        for (int i = 0; i < xs.Length; i++) b.SetPixel(xs[i], ys[i], Color.FromArgb(200, 200, 200));
        return b;
    }
    static void Need(bool v, string m) { if (!v) throw new Exception(m); }
    static NormalizedClientRectangle Region() { return new NormalizedClientRectangle { Set = true, X = 0f, Y = 0f, W = .5f, H = .5f, ReferenceWidth = 100, ReferenceHeight = 100 }; }
    static bool WaitFor(bool target, MoveController c, int ms) {
        for (int i = 0; i < ms / 25; i++) { if (c.IsRunning == target) return true; Thread.Sleep(25); }
        return c.IsRunning == target;
    }

    static void MainCases() {
        // 1) Baseline idêntico não dispara sequência e não envia input.
        Platform p = new Platform(); KeyRecorder rec = new KeyRecorder();
        using (MoveController c = new MoveController(p, rec.Send)) {
            int started = 0; c.Fired += delegate(string m) { if (m.StartsWith("sequência iniciada", StringComparison.Ordinal)) Interlocked.Increment(ref started); };
            string error;
            Need(c.Start(new IntPtr(7), 42, p.Client, Region(), 2, 2000, 0x70, 100, 0x71, 100, 1, delegate { return 1; }, null, out error), error);
            p.Next = Gray(50, 50, 128);
            Need(c.Calibrate(out error) && error.Length == 0, "calibração do Move falhou: " + error);
            p.Next = Gray(50, 50, 128);
            Thread.Sleep(1200);
            Need(started == 0, "baseline idêntico iniciou sequência");
            Need(rec.Count == 0, "baseline idêntico enviou input");
            Need(c.Stop(), "Stop após baseline falhou");
        }
        // 2) Mudança significativa → K1D,K1U → intervalo1 → K2D,K2U → intervalo2.
        Platform sig = new Platform(); KeyRecorder rec2 = new KeyRecorder();
        using (MoveController c = new MoveController(sig, rec2.Send)) {
            var done = new ManualResetEvent(false); int started = 0;
            c.Fired += delegate(string m) {
                if (m.StartsWith("sequência iniciada", StringComparison.Ordinal)) Interlocked.Increment(ref started);
                if (m.StartsWith("sequência concluída", StringComparison.Ordinal)) done.Set();
            };
            string error;
            Need(c.Start(new IntPtr(7), 42, sig.Client, Region(), 2, 200, 0x70, 100, 0x71, 100, 2, delegate { return 2; }, null, out error), error);
            sig.Next = Gray(50, 50, 128);
            Need(c.Calibrate(out error) && error.Length == 0, "calibração 2 falhou: " + error);
            sig.Next = Significant(50, 50);
            Need(done.WaitOne(3000), "sequência não concluiu após mudança");
            string[] sent = rec2.Snapshot();
            Need(sent.Length == 4 && sent[0] == "K1D" && sent[1] == "K1U" && sent[2] == "K2D" && sent[3] == "K2U", "ordem da sequência errada: " + string.Join(",", sent));
            long gap = rec2.TickAt(2) - rec2.TickAt(1);
            Need(gap >= 80 * TimeSpan.TicksPerMillisecond, "intervalo1 não respeitado entre K1U e K2D: " + gap);
            Need(started == 1, "sequência disparou mais de uma vez sem novo ciclo");
            Need(c.Stop(), "Stop após sequência falhou");
        }
        // 3) Disparo durante sequência em andamento é descartado (busy).
        Platform busy = new Platform(); KeyRecorder rec3 = new KeyRecorder();
        using (MoveController c = new MoveController(busy, rec3.Send)) {
            var started = new ManualResetEvent(false); int startedCount = 0;
            c.Fired += delegate(string m) { if (m.StartsWith("sequência iniciada", StringComparison.Ordinal)) { Interlocked.Increment(ref startedCount); started.Set(); } };
            string error;
            // interval1 longo para manter a sequência ocupada durante o retrigger.
            Need(c.Start(new IntPtr(7), 42, busy.Client, Region(), 2, 200, 0x70, 2000, 0x71, 30, 3, delegate { return 3; }, null, out error), error);
            busy.Next = Gray(50, 50, 128);
            Need(c.Calibrate(out error) && error.Length == 0, "calibração 3 falhou: " + error);
            busy.Next = Significant(50, 50);
            Need(started.WaitOne(2000), "primeira sequência não iniciou");
            Need(c.IsBusy, "controller não marcou busy durante a sequência");
            Thread.Sleep(700); // o observador re-dispara dentro do cooldown, mas busy descarta
            Need(startedCount == 1, "segundo disparo durante sequência não foi descartado");
            Need(c.Stop(), "Stop durante sequência falhou");
            int after = rec3.Count;
            Thread.Sleep(300);
            Need(rec3.Count == after, "input enviado após Stop");
        }
        // 4) Validações: região nula, tecla inválida, alvo nulo e Start duplo.
        Platform bad = new Platform(); KeyRecorder rec4 = new KeyRecorder();
        using (MoveController c = new MoveController(bad, rec4.Send)) {
            string error;
            Need(!c.Start(new IntPtr(7), 42, bad.Client, null, 2, 2000, 0x70, 100, 0x71, 100, 4, delegate { return 4; }, null, out error), "região nula aceita");
            NormalizedClientRectangle invalid = new NormalizedClientRectangle { Set = false, X = 0, Y = 0, W = 0, H = 0 };
            Need(!c.Start(new IntPtr(7), 42, bad.Client, invalid, 2, 2000, 0x70, 100, 0x71, 100, 4, delegate { return 4; }, null, out error), "região inválida aceita");
            Need(!c.Start(new IntPtr(7), 42, bad.Client, Region(), 2, 2000, 0x00, 100, 0x71, 100, 4, delegate { return 4; }, null, out error), "tecla 1 inválida aceita");
            Need(!c.Start(new IntPtr(7), 42, bad.Client, Region(), 2, 2000, 0x70, 100, 0x00, 100, 4, delegate { return 4; }, null, out error), "tecla 2 inválida aceita");
            Need(!c.Start(IntPtr.Zero, 42, bad.Client, Region(), 2, 2000, 0x70, 100, 0x71, 100, 4, delegate { return 4; }, null, out error), "alvo nulo aceito");
            Need(c.Start(new IntPtr(7), 42, bad.Client, Region(), 2, 2000, 0x70, 100, 0x71, 100, 4, delegate { return 4; }, null, out error), "Start válido recusado");
            Need(!c.Start(new IntPtr(7), 42, bad.Client, Region(), 2, 2000, 0x70, 100, 0x71, 100, 5, delegate { return 5; }, null, out error), "Start duplo aceito");
            Need(c.Stop(), "Stop de controller ativo falhou");
            Need(c.Stop(), "Stop idempotente falhou");
        }
        // 5) Falha do sender → zero input (nem UP solto sem DOWN confirmado).
        Platform fail = new Platform(); KeyRecorder rec5 = new KeyRecorder { FailAll = true };
        using (MoveController c = new MoveController(fail, rec5.Send)) {
            var done = new ManualResetEvent(false);
            c.Fired += delegate(string m) { if (m.StartsWith("sequência concluída", StringComparison.Ordinal)) done.Set(); };
            string error;
            Need(c.Start(new IntPtr(7), 42, fail.Client, Region(), 2, 200, 0x70, 100, 0x71, 100, 6, delegate { return 6; }, null, out error), error);
            fail.Next = Gray(50, 50, 128);
            Need(c.Calibrate(out error) && error.Length == 0, "calibração 5 falhou: " + error);
            fail.Next = Significant(50, 50);
            Need(done.WaitOne(3000), "sequência com sender falho não encerrou");
            Need(rec5.Count == 0, "sender falho registrou input");
            Need(c.Stop(), "Stop após falha do sender falhou");
        }
        Console.WriteLine("MOVE CONTROLLER SMOKE OK: sequência 2 teclas, intervalos, busy-skip, validações e zero input.");
    }
    static int Main() {
        try { MainCases(); return 0; }
        catch (Exception ex) { Console.Error.WriteLine("MOVE CONTROLLER SMOKE FAIL: " + ex); return 1; }
    }
}