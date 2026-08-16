using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading;
using UOPilotNew;

// Smoke sintético do AlarmController (alarme de batalha) com IAlarmPlatform fake:
// baseline cinza não dispara; mudança significativa dispara; ruído pequeno não
// dispara; cooldown impede retrigger; STOP para; o controller NUNCA envia input.
class AlarmControllerSmoke {
    sealed class Platform : IAlarmPlatform {
        public Rectangle Client = new Rectangle(0, 0, 100, 100);
        public Bitmap Next;
        public bool TargetOk = true;
        public int CaptureCalls;
        public bool TryGetClient(IntPtr hwnd, uint pid, out Rectangle client) { client = Client; return true; }
        public bool CaptureScreen(Rectangle roi, out Bitmap bitmap, out string error) {
            CaptureCalls++;
            if (Next == null) { bitmap = null; error = "captura fake indisponível"; return false; }
            // GDI+ não permite uso concorrente do mesmo Bitmap: o worker do
            // alarme e o Calibrate rodam em threads diferentes, então clona sob
            // lock e devolve uma imagem independente para o chamador.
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
    static Bitmap Gray(int w, int h, byte value) {
        Bitmap b = new Bitmap(w, h, PixelFormat.Format24bppRgb);
        using (Graphics g = Graphics.FromImage(b)) g.Clear(Color.FromArgb(value, value, value));
        return b;
    }
    static Bitmap GrayWithPixels(int w, int h, byte value, byte changed, params Point[] pixels) {
        Bitmap b = Gray(w, h, value);
        for (int i = 0; i < pixels.Length; i++) b.SetPixel(pixels[i].X, pixels[i].Y, Color.FromArgb(changed, changed, changed));
        return b;
    }
    static void Need(bool v, string m) { if (!v) throw new Exception(m); }
    static NormalizedClientRectangle Region() { return new NormalizedClientRectangle { Set = true, X = 0f, Y = 0f, W = .5f, H = .5f, ReferenceWidth = 100, ReferenceHeight = 100 }; }
    static Bitmap Significant(int w, int h) {
        return GrayWithPixels(w, h, 128, 200, new Point(10, 10), new Point(20, 20), new Point(30, 30), new Point(40, 40), new Point(10, 30));
    }
    static void WaitFor(bool target, AlarmController c, int ms) {
        for (int i = 0; i < ms / 25; i++) { if (c.IsRunning == target) return; Thread.Sleep(25); }
        Need(c.IsRunning == target, "worker Alarme não atingiu estado " + target);
    }
    static void MainCases() {
        // Baseline cinza não dispara com captura idêntica.
        Platform p = new Platform();
        using (AlarmController c = new AlarmController(p)) {
            int fired = 0; c.AlarmFired += delegate { Interlocked.Increment(ref fired); };
            string error;
            Need(c.Start(new IntPtr(7), 42, p.Client, Region(), 2, 2000, 1, delegate { return 1; }, null, out error), error);
            p.Next = Gray(50, 50, 128);
            Need(c.Calibrate(out error) && c.HasBaseline, error);
            p.Next = Gray(50, 50, 128); // idêntico
            Thread.Sleep(1200);
            Need(fired == 0, "baseline idêntico disparou alarme");
            Need(c.Stop(), "Stop após baseline falhou");
        }
        // Mudança significativa dispara uma vez.
        Platform sig = new Platform();
        using (AlarmController c = new AlarmController(sig)) {
            int fired = 0; var ev = new ManualResetEvent(false);
            c.AlarmFired += delegate { Interlocked.Increment(ref fired); ev.Set(); };
            string error;
            Need(c.Start(new IntPtr(7), 42, sig.Client, Region(), 2, 2000, 2, delegate { return 2; }, null, out error), error);
            sig.Next = Gray(50, 50, 128);
            Need(c.Calibrate(out error), error);
            sig.Next = Significant(50, 50);
            Need(ev.WaitOne(2000), "mudança significativa não disparou alarme");
            Need(fired == 1, "alarme disparou mais de uma vez sem novo ciclo");
            Need(c.Stop(), "Stop após alarme falhou");
        }
        // Ruído pequeno (luminância < 32) não dispara; pixels abaixo do limiar
        // percentual também não.
        Platform noise = new Platform();
        using (AlarmController c = new AlarmController(noise)) {
            int fired = 0; c.AlarmFired += delegate { Interlocked.Increment(ref fired); };
            string error;
            Need(c.Start(new IntPtr(7), 42, noise.Client, Region(), 2, 2000, 3, delegate { return 3; }, null, out error), error);
            noise.Next = Gray(50, 50, 128);
            Need(c.Calibrate(out error), error);
            noise.Next = GrayWithPixels(50, 50, 128, 138, new Point(10, 10)); // diff 10 < 32
            Thread.Sleep(1200);
            Need(fired == 0, "ruído de luminância disparou alarme");
            noise.Next = GrayWithPixels(50, 50, 128, 200, new Point(10, 10)); // 1 pixel = 0,04% < 0,10%
            Thread.Sleep(1200);
            Need(fired == 0, "pixels abaixo do limiar percentual dispararam alarme");
            Need(noise.CaptureCalls >= 4, "polling do alarme não executou capturas");
            Need(c.Stop(), "Stop após ruído falhou");
        }
        // Cooldown impede retrigger.
        Platform cool = new Platform();
        using (AlarmController c = new AlarmController(cool)) {
            int fired = 0; var first = new ManualResetEvent(false);
            c.AlarmFired += delegate { Interlocked.Increment(ref fired); first.Set(); };
            string error;
            Need(c.Start(new IntPtr(7), 42, cool.Client, Region(), 2, 60000, 4, delegate { return 4; }, null, out error), error);
            cool.Next = Gray(50, 50, 128);
            Need(c.Calibrate(out error), error);
            cool.Next = Significant(50, 50);
            Need(first.WaitOne(2000), "primeiro alarme cooldown ausente");
            Thread.Sleep(700);
            Need(fired == 1, "cooldown não impediu retrigger");
            Need(c.Stop(), "Stop após cooldown falhou");
        }
        // STOP ALL (stopRequested = Pause/STOP ALL) para de apitar; Stop()
        // encerra o worker e congela alarmes. O controller nunca envia input.
        Platform stop = new Platform(); bool stopFlag = false;
        using (AlarmController c = new AlarmController(stop)) {
            int fired = 0; var first = new ManualResetEvent(false);
            c.AlarmFired += delegate { Interlocked.Increment(ref fired); first.Set(); };
            string error;
            Need(c.Start(new IntPtr(7), 42, stop.Client, Region(), 2, 200, 5, delegate { return 5; }, delegate { return stopFlag; }, out error), error);
            stop.Next = Gray(50, 50, 128);
            Need(c.Calibrate(out error), error);
            stop.Next = Significant(50, 50);
            Need(first.WaitOne(2000), "alarme STOP ausente");
            stopFlag = true; // STOP ALL: interrompe o monitoramento/apito
            Thread.Sleep(700);
            int after = fired;
            Need(fired == after, "alarme continuou após stopRequested");
            Need(c.Stop(), "Stop falhou");
            WaitFor(false, c, 3000);
            Thread.Sleep(300);
            Need(fired == after, "alarme disparou após Stop");
        }
        // Validações: região nula/inválida e restart enquanto ativo recusados.
        Platform bad = new Platform();
        using (AlarmController c = new AlarmController(bad)) {
            string error;
            Need(!c.Start(new IntPtr(7), 42, bad.Client, null, 2, 2000, 6, delegate { return 6; }, null, out error), "região nula aceita");
            NormalizedClientRectangle invalid = new NormalizedClientRectangle { Set = false, X = 0, Y = 0, W = 0, H = 0 };
            Need(!c.Start(new IntPtr(7), 42, bad.Client, invalid, 2, 2000, 6, delegate { return 6; }, null, out error), "região inválida aceita");
            Need(!c.Start(IntPtr.Zero, 42, bad.Client, Region(), 2, 2000, 6, delegate { return 6; }, null, out error), "alvo nulo aceito");
            Need(c.Start(new IntPtr(7), 42, bad.Client, Region(), 2, 2000, 6, delegate { return 6; }, null, out error), "Start válido recusado");
            Need(!c.Start(new IntPtr(7), 42, bad.Client, Region(), 2, 2000, 7, delegate { return 7; }, null, out error), "Start duplo aceito");
            Need(c.Stop(), "Stop de controller ativo falhou");
            Need(c.Stop(), "Stop idempotente falhou");
        }
        Console.WriteLine("ALARM CONTROLLER SMOKE OK: baseline, mudança grande, ruído, cooldown, STOP e zero input.");
    }
    static int Main() {
        try { MainCases(); return 0; }
        catch (Exception ex) { Console.Error.WriteLine("ALARM CONTROLLER SMOKE FAIL: " + ex); return 1; }
    }
}
