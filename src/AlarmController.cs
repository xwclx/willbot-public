using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading;

namespace UOPilotNew {
    // Plataforma do observador passivo. A captura real (CopyFromScreen) fica
    // aqui — nunca dentro do RegionChangeDetector — para que o detector seja
    // testável com Bitmaps fabricados.
    public interface IAlarmPlatform {
        bool TryGetClient(IntPtr hwnd, uint pid, out Rectangle client);
        bool CaptureScreen(Rectangle roi, out Bitmap bitmap, out string error);
        bool TargetValid(IntPtr hwnd, uint pid);
    }
    public sealed class NativeAlarmPlatform : IAlarmPlatform {
        public bool TryGetClient(IntPtr hwnd, uint pid, out Rectangle client) { client = Rectangle.Empty; return Native.Client(hwnd, out client); }
        public bool CaptureScreen(Rectangle roi, out Bitmap bitmap, out string error) {
            bitmap = null; error = "";
            if (roi.Width < 8 || roi.Height < 8) { error = "região do alarme muito pequena"; return false; }
            if (!Native.IsOnVirtualDesktop(roi.Location) || !Native.IsOnVirtualDesktop(new Point(roi.Right - 1, roi.Bottom - 1))) { error = "região fora do desktop virtual"; return false; }
            try {
                Bitmap bmp = new Bitmap(roi.Width, roi.Height, PixelFormat.Format24bppRgb);
                using (Graphics g = Graphics.FromImage(bmp)) g.CopyFromScreen(roi.Left, roi.Top, 0, 0, new Size(roi.Width, roi.Height));
                bitmap = bmp; return true;
            } catch (Exception ex) { error = "CopyFromScreen falhou: " + ex.Message; return false; }
        }
        public bool TargetValid(IntPtr hwnd, uint pid) {
            if (hwnd == IntPtr.Zero || pid == 0 || !Native.IsWindow(hwnd)) return false;
            uint actual; Native.GetWindowThreadProcessId(hwnd, out actual);
            return actual == pid;
        }
    }
    // Observador passivo do Alarme de aparição (battle): NÃO envia input e NÃO
    // adquire lease. Um worker de loop captura a ROI (~500 ms), compara com o
    // baseline via RegionChangeDetector e, quando a mudança fica acima do
    // limiar, dispara o evento AlarmFired respeitando o cooldown (~2 s).
    public sealed class AlarmController : IDisposable {
        public const int DefaultPollMs = 500;
        public const int MinSensitivity = 1;
        public const int MaxSensitivity = 10;
        readonly object gate = new object();
        readonly IAlarmPlatform platform;
        Thread worker;
        volatile bool running, disposed;
        IntPtr hwnd;
        uint pid;
        long generation;
        Rectangle clientRect;
        NormalizedClientRectangle region;
        Func<long> currentGeneration;
        Func<bool> stopRequested;
        byte[] baseline;
        int sensitivity = 2;
        int cooldownMs = 2000;
        long lastAlarmTicks;
        int lastChangedPixels;
        string lastError = "";
        public event Action<string> AlarmFired;

        public bool IsRunning { get { lock (gate) return running; } }
        public bool HasBaseline { get { lock (gate) return baseline != null && baseline.Length > 0; } }
        public int LastChangedPixels { get { lock (gate) return lastChangedPixels; } }
        public int Sensitivity { get { lock (gate) return sensitivity; } }
        public int CooldownMs { get { lock (gate) return cooldownMs; } }
        public string LastError { get { lock (gate) return lastError; } }

        public AlarmController() : this(new NativeAlarmPlatform()) { }
        public AlarmController(IAlarmPlatform platform) { if (platform == null) throw new ArgumentNullException("platform"); this.platform = platform; }

        public void SetSensitivity(int value) { lock (gate) { sensitivity = ClampSensitivity(value); } }
        public void SetCooldownMs(int value) { lock (gate) { cooldownMs = value < 200 ? 200 : value > 60000 ? 60000 : value; } }

        public bool Start(IntPtr targetHwnd, uint targetPid, Rectangle client, NormalizedClientRectangle alarmRegion, int sensitivityValue, int cooldown, long generationValue, Func<long> current, Func<bool> stop, out string error) {
            error = "";
            if (targetHwnd == IntPtr.Zero || targetPid == 0) { error = "alvo/PID ausente"; return false; }
            if (alarmRegion == null || !alarmRegion.Set || alarmRegion.ReferenceWidth <= 0 || alarmRegion.ReferenceHeight <= 0 || alarmRegion.W <= 0 || alarmRegion.H <= 0) { error = "região do alarme não calibrada"; return false; }
            if (client.Width <= 0 || client.Height <= 0) { error = "área cliente inválida"; return false; }
            Thread t;
            lock (gate) {
                if (disposed) { error = "controller do alarme encerrado"; return false; }
                if (running || worker != null) { error = "alarme já está ativo"; return false; }
                hwnd = targetHwnd; pid = targetPid; clientRect = client; region = alarmRegion.Copy();
                generation = generationValue; currentGeneration = current; stopRequested = stop;
                sensitivity = ClampSensitivity(sensitivityValue);
                cooldownMs = cooldown < 200 ? 200 : cooldown > 60000 ? 60000 : cooldown;
                lastAlarmTicks = 0; lastChangedPixels = 0; lastError = "";
                running = true;
                t = new Thread(new ThreadStart(Run)); t.IsBackground = true; t.Name = "AlarmController"; worker = t;
            }
            try { t.Start(); } catch (Exception ex) { lock (gate) { running = false; worker = null; } error = "falha ao iniciar worker do alarme: " + ex.Message; return false; }
            return true;
        }

        public bool Calibrate(out string error) {
            error = "";
            lock (gate) { if (!running) { error = "alarme não está ativo"; return false; } }
            if (!Authorized()) { error = "alvo/geração inválido — baseline não capturado"; return false; }
            Rectangle roi;
            if (!ResolveRoi(out roi, out error)) return false;
            Bitmap current;
            if (!platform.CaptureScreen(roi, out current, out error)) return false;
            try {
                byte[] captured = RegionChangeDetector.CaptureBaseline(current);
                if (captured == null || captured.Length == 0) { error = "captura do baseline falhou"; return false; }
                lock (gate) { baseline = captured; lastChangedPixels = 0; }
                return true;
            } finally { current.Dispose(); }
        }

        public bool Stop() {
            Thread t;
            lock (gate) { running = false; t = worker; }
            if (t != null && t != Thread.CurrentThread) { try { if (!t.Join(2000)) return false; } catch (ThreadStateException) { return false; } }
            lock (gate) return worker == null;
        }

        public void Dispose() { lock (gate) { disposed = true; } Stop(); lock (gate) { baseline = null; } }

        void Run() {
            try {
                RunLoop();
            } finally {
                lock (gate) { if (worker == Thread.CurrentThread) worker = null; }
            }
        }

        void RunLoop() {
            while (true) {
                bool significant = false;
                try {
                    if (!Authorized()) { if (!Sleep(DefaultPollMs)) return; continue; }
                    Rectangle refreshed;
                    if (platform.TryGetClient(hwnd, pid, out refreshed)) { lock (gate) { clientRect = refreshed; } }
                    Rectangle roi;
                    string resolveError;
                    if (!ResolveRoi(out roi, out resolveError)) { lastError = resolveError; if (!Sleep(DefaultPollMs)) return; continue; }
                    Bitmap current; string captureError;
                    if (!platform.CaptureScreen(roi, out current, out captureError)) { lastError = captureError; if (!Sleep(DefaultPollMs)) return; continue; }
                    try {
                        byte[] baseCopy; int sens;
                        lock (gate) { baseCopy = baseline; sens = sensitivity; }
                        if (baseCopy == null || baseCopy.Length == 0) {
                            // Auto-calibração: o primeiro frame capturado vira o baseline
                            // "vazio". Sem isso o alarme nunca dispara (botão manual removido).
                            byte[] captured = RegionChangeDetector.CaptureBaseline(current);
                            if (captured != null && captured.Length > 0) {
                                lock (gate) { baseline = captured; lastChangedPixels = 0; }
                            }
                        } else {
                            int changed; string detectError;
                            bool has = RegionChangeDetector.HasSignificantChange(current, baseCopy, roi.Width, roi.Height, SensitivityToPercent(sens), out changed, out detectError);
                            lock (gate) { lastChangedPixels = changed; }
                            if (has) significant = true;
                        }
                    } finally { current.Dispose(); }
                } catch (Exception ex) { lastError = "alarme falhou seguro: " + ex.Message; }

                if (significant) {
                    bool shouldFire = false;
                    lock (gate) {
                        long now = DateTime.UtcNow.Ticks;
                        if (now - lastAlarmTicks >= cooldownMs * TimeSpan.TicksPerMillisecond) { lastAlarmTicks = now; shouldFire = true; }
                    }
                    if (shouldFire) { Action<string> h = AlarmFired; if (h != null) try { h("mudança detectada na região de batalha"); } catch { } }
                }
                if (!Sleep(DefaultPollMs)) return;
            }
        }

        bool Sleep(int ms) {
            int elapsed = 0;
            while (elapsed < ms) {
                bool run; lock (gate) run = running;
                if (!run) return false;
                Thread.Sleep(Math.Min(50, ms - elapsed)); elapsed += 50;
            }
            lock (gate) return running;
        }

        bool Authorized() {
            lock (gate) { if (!running || disposed) return false; }
            try { if (stopRequested != null && stopRequested()) return false; } catch { return false; }
            try { if (currentGeneration != null && currentGeneration() != generation) return false; } catch { return false; }
            return platform.TargetValid(hwnd, pid);
        }

        bool ResolveRoi(out Rectangle roi, out string error) {
            roi = Rectangle.Empty; error = "";
            NormalizedClientRectangle r; Rectangle c;
            lock (gate) { r = region; c = clientRect; }
            if (r == null || !r.Set || r.W <= 0 || r.H <= 0) { error = "região do alarme não calibrada"; return false; }
            // Tolerância de aspect ratio relaxada de 5%→15%: o usuário reportou que o "Alarme não funciona"
            // quando a janela do jogo muda de tamanho após a calibração; 15% ainda é guarda contra mudança
            // drástica de geometria.
            double expected = (double)r.ReferenceWidth / r.ReferenceHeight, current = (double)c.Width / c.Height;
            if (Math.Abs(current / expected - 1.0) > 0.15) { error = "aspect ratio do cliente difere da calibração do alarme"; return false; }
            int left = c.Left + (int)Math.Round(r.X * c.Width), top = c.Top + (int)Math.Round(r.Y * c.Height);
            int right = c.Left + (int)Math.Round((r.X + r.W) * c.Width), bottom = c.Top + (int)Math.Round((r.Y + r.H) * c.Height);
            int width = right - left, height = bottom - top;
            if (width < 8 || height < 8) { error = "região do alarme colapsou"; return false; }
            roi = new Rectangle(left, top, width, height); return true;
        }

        static int ClampSensitivity(int value) { return value < MinSensitivity ? MinSensitivity : value > MaxSensitivity ? MaxSensitivity : value; }
        // Sensibilidade 1..10 → percentual 0,05%..0,50% dos pixels da ROI.
        static double SensitivityToPercent(int sensitivity) { return sensitivity * 0.05; }
    }
}
