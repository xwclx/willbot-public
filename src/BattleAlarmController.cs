using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading;

namespace UOPilotNew {
    // Modo de detecção do Alarme via Battle List:
    //   Generic    -> qualquer linha com barra de HP (verde/vermelho/amarelo)
    //                presente na região => alarme (não precisa de calibração).
    //   Calibrated -> usa MonkCalibration (template de bordas de um alvo
    //                específico, como o Monk): alarme só quando aquele alvo
    //                aparecer em qualquer linha da Battle List.
    public enum BattleAlarmMode { Generic, Calibrated }

    // Observador passivo do Alarme de aparição usando a MESMA leitura da
    // Battle List que o Trainer/Monk (BattleListDetector para o modo genérico,
    // BattleListVision para o modo calibrado). NÃO envia input e NÃO adquire
    // lease. Captura a ROI (~500 ms), analisa a Battle List e, quando um alvo
    // aparece acima do limiar, dispara o evento AlarmFired respeitando o
    // cooldown. A captura real (CopyFromScreen) fica na IAlarmPlatform.
    public sealed class BattleAlarmController : IDisposable {
        public const int DefaultPollMs = 500;
        public const int MinSensitivity = 1;
        public const int MaxSensitivity = 10;
        readonly object gate = new object();
        readonly IAlarmPlatform platform;
        readonly BattleListDetector detector;
        readonly BattleListVision vision;
        Thread worker;
        volatile bool running, disposed;
        IntPtr hwnd;
        uint pid;
        long generation;
        Rectangle clientRect;
        NormalizedClientRectangle region;
        BattleAlarmMode mode;
        MonkCalibration calibration;
        Func<long> currentGeneration;
        Func<bool> stopRequested;
        int sensitivity = 2;
        int cooldownMs = 2000;
        long lastAlarmTicks;
        int lastDetected;
        string lastError = "";
        public event Action<string> AlarmFired;

        public bool IsRunning { get { lock (gate) return running; } }
        public int LastDetected { get { lock (gate) return lastDetected; } }
        public int Sensitivity { get { lock (gate) return sensitivity; } }
        public int CooldownMs { get { lock (gate) return cooldownMs; } }
        public string LastError { get { lock (gate) return lastError; } }

        public BattleAlarmController() : this(new NativeAlarmPlatform()) { }
        public BattleAlarmController(IAlarmPlatform platform) : this(platform, new BattleListDetector(), new BattleListVision()) { }
        public BattleAlarmController(IAlarmPlatform platform, BattleListDetector detector, BattleListVision vision) {
            if (platform == null) throw new ArgumentNullException("platform");
            if (detector == null) throw new ArgumentNullException("detector");
            if (vision == null) throw new ArgumentNullException("vision");
            this.platform = platform; this.detector = detector; this.vision = vision;
        }

        public void SetSensitivity(int value) { lock (gate) { sensitivity = ClampSensitivity(value); } }
        public void SetCooldownMs(int value) { lock (gate) { cooldownMs = value < 200 ? 200 : value > 60000 ? 60000 : value; } }

        public bool Start(IntPtr targetHwnd, uint targetPid, Rectangle client, NormalizedClientRectangle alarmRegion,
                          BattleAlarmMode startMode, MonkCalibration startCalibration,
                          int sensitivityValue, int cooldown, long generationValue,
                          Func<long> current, Func<bool> stop, out string error) {
            error = "";
            if (targetHwnd == IntPtr.Zero || targetPid == 0) { error = "alvo/PID ausente"; return false; }
            if (alarmRegion == null || !alarmRegion.Set || alarmRegion.ReferenceWidth <= 0 || alarmRegion.ReferenceHeight <= 0 || alarmRegion.W <= 0 || alarmRegion.H <= 0) { error = "região não calibrada"; return false; }
            if (client.Width <= 0 || client.Height <= 0) { error = "área cliente inválida"; return false; }
            if (startMode == BattleAlarmMode.Calibrated && (startCalibration == null || !startCalibration.Set)) { error = "capture o alvo (linha N) antes de iniciar o Alarme 2"; return false; }
            Thread t;
            lock (gate) {
                if (disposed) { error = "controller encerrado"; return false; }
                if (running || worker != null) { error = "alarme já está ativo"; return false; }
                hwnd = targetHwnd; pid = targetPid; clientRect = client; region = alarmRegion.Copy();
                mode = startMode; calibration = startCalibration == null ? null : startCalibration.Copy();
                generation = generationValue; currentGeneration = current; stopRequested = stop;
                sensitivity = ClampSensitivity(sensitivityValue);
                cooldownMs = cooldown < 200 ? 200 : cooldown > 60000 ? 60000 : cooldown;
                lastAlarmTicks = 0; lastDetected = 0; lastError = "";
                running = true;
                t = new Thread(new ThreadStart(Run)); t.IsBackground = true; t.Name = "BattleAlarmController"; worker = t;
            }
            try { t.Start(); } catch (Exception ex) { lock (gate) { running = false; worker = null; } error = "falha ao iniciar worker: " + ex.Message; return false; }
            return true;
        }

        public bool Stop() {
            Thread t;
            lock (gate) { running = false; t = worker; }
            if (t != null && t != Thread.CurrentThread) { try { if (!t.Join(2000)) return false; } catch (ThreadStateException) { return false; } }
            lock (gate) return worker == null;
        }

        public void Dispose() { lock (gate) { disposed = true; } Stop(); }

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
                int detected = 0;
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
                        BattleAlarmMode m; MonkCalibration cal;
                        lock (gate) { m = mode; cal = calibration; }
                        if (m == BattleAlarmMode.Generic) {
                            // Modo A: qualquer linha com barra de HP na Battle List.
                            BattleListDetectionResult r = detector.Detect(current);
                            detected = r.GreenCount + r.RedCount + r.YellowCount;
                            if (detected > 0) significant = true;
                        } else {
                            // Modo B: procura o alvo CALIBRADO em todas as linhas.
                            if (cal != null && cal.Set) {
                                BattleListFrame f = vision.Analyze(current, cal);
                                detected = f != null && f.IdentityValid ? f.RowNumber : 0;
                                if (detected > 0) significant = true;
                                if (f != null && !f.IdentityValid && f.Diagnostic.Length > 0) lastError = f.Diagnostic;
                            }
                        }
                        lock (gate) { lastDetected = detected; }
                    } finally { current.Dispose(); }
                } catch (Exception ex) { lastError = "alarme falhou seguro: " + ex.Message; }

                if (significant) {
                    bool shouldFire = false;
                    lock (gate) {
                        long now = DateTime.UtcNow.Ticks;
                        if (now - lastAlarmTicks >= cooldownMs * TimeSpan.TicksPerMillisecond) { lastAlarmTicks = now; shouldFire = true; }
                    }
                    if (shouldFire) {
                        BattleAlarmMode m; lock (gate) m = mode;
                        Action<string> h = AlarmFired;
                        if (h != null) try { h(m == BattleAlarmMode.Calibrated ? "alvo calibrado apareceu na Battle List" : "alvo(s) na Battle List"); } catch { }
                    }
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
            if (r == null || !r.Set || r.W <= 0 || r.H <= 0) { error = "região não calibrada"; return false; }
            double expected = (double)r.ReferenceWidth / r.ReferenceHeight, current = (double)c.Width / c.Height;
            if (Math.Abs(current / expected - 1.0) > 0.15) { error = "aspect ratio do cliente difere da calibração"; return false; }
            int left = c.Left + (int)Math.Round(r.X * c.Width), top = c.Top + (int)Math.Round(r.Y * c.Height);
            int right = c.Left + (int)Math.Round((r.X + r.W) * c.Width), bottom = c.Top + (int)Math.Round((r.Y + r.H) * c.Height);
            int width = right - left, height = bottom - top;
            if (width < 8 || height < 8) { error = "região colapsou"; return false; }
            roi = new Rectangle(left, top, width, height); return true;
        }

        static int ClampSensitivity(int value) { return value < MinSensitivity ? MinSensitivity : value > MaxSensitivity ? MaxSensitivity : value; }
    }
}
