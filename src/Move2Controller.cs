using System;
using System.Drawing;
using System.Threading;

namespace UOPilotNew {
    // Move 2 (Targeting): vigia uma região do BATTLE separada. Quando o
    // conteúdo muda (monstro apareceu), envia a tecla de ataque (espaço)
    // repetidamente a cada TargetingAttackIntervalMs. Quando o conteúdo volta
    // ao baseline original ("battle original"), executa a sequência de move
    // (tecla1 → intervalo1 → tecla2 → intervalo2) e continua a cada
    // TargetingMoveIntervalMs enquanto a região permanecer limpa.
    //
    // Input em background via PostMessage direto ao HWND (como o Move 1), sem
    // foreground lock. Não adquire lease nem toca o InputCoordinator.
    public sealed class Move2Controller : IDisposable {
        readonly object gate = new object();
        readonly IAlarmPlatform platform;
        readonly Func<IntPtr, ushort, bool, string> backgroundSender;
        Thread worker;
        volatile bool disposed;
        volatile bool running;
        // Snapshot da configuração publicada no Start.
        IntPtr hwnd;
        uint pid;
        long generation;
        Func<long> currentGeneration;
        Func<bool> stopRequested;
        NormalizedClientRectangle region;
        Rectangle clientRect;
        ushort attackVk;
        int attackIntervalMs;
        ushort vk1, vk2;
        int interval1Ms, interval2Ms;
        int moveIntervalMs;
        string attackName, key1Name, key2Name;
        byte[] baseline;
        int sensitivity = 2;
        string lastError = "";
        public event Action<string> Fired;

        public bool IsRunning { get { lock (gate) return running; } }
        public string LastError { get { lock (gate) return lastError; } }

        public Move2Controller() : this(new NativeAlarmPlatform(), null) { }
        public Move2Controller(IAlarmPlatform platform, Func<IntPtr, ushort, bool, string> backgroundSender) {
            if (platform == null) throw new ArgumentNullException("platform");
            this.platform = platform;
            this.backgroundSender = backgroundSender != null ? backgroundSender : DefaultBackgroundSender;
        }
        static string DefaultBackgroundSender(IntPtr hwnd, ushort vk, bool up) {
            int error;
            bool ok = Native.PostKey(hwnd, vk, up, out error);
            return ok ? "" : "PostMessage recusado (código " + error + ")";
        }

        public void SetSensitivity(int value) { lock (gate) { sensitivity = value < 1 ? 1 : value > 10 ? 10 : value; } }

        public bool Start(IntPtr targetHwnd, uint targetPid, Rectangle client, NormalizedClientRectangle targetingRegion, ushort attackKey, int attackInterval, ushort moveKey1, int interval1, ushort moveKey2, int interval2, int moveInterval, int sens, long generationValue, Func<long> current, Func<bool> stop, out string error) {
            error = "";
            if (targetHwnd == IntPtr.Zero || targetPid == 0) { error = "alvo/PID ausente"; return false; }
            if (targetingRegion == null || !targetingRegion.Set || targetingRegion.ReferenceWidth <= 0 || targetingRegion.ReferenceHeight <= 0 || targetingRegion.W <= 0 || targetingRegion.H <= 0) { error = "região de Targeting não calibrada"; return false; }
            if (client.Width <= 0 || client.Height <= 0) { error = "área cliente inválida"; return false; }
            string an = GeneralController.KeyNameFor(attackKey);
            string n1 = GeneralController.KeyNameFor(moveKey1), n2 = GeneralController.KeyNameFor(moveKey2);
            if (an.Length == 0 || n1.Length == 0 || n2.Length == 0) { error = "tecla de ataque/move inválida"; return false; }
            if (attackInterval < 50) attackInterval = 50; if (attackInterval > 60000) attackInterval = 60000;
            if (interval1 < 1) interval1 = 1; if (interval1 > 60000) interval1 = 60000;
            if (interval2 < 1) interval2 = 1; if (interval2 > 60000) interval2 = 60000;
            if (moveInterval < 100) moveInterval = 100; if (moveInterval > 60000) moveInterval = 60000;
            lock (gate) {
                if (disposed) { error = "controller Move 2 encerrado"; return false; }
                if (running || worker != null) { error = "Move 2 já está ativo"; return false; }
                hwnd = targetHwnd; pid = targetPid; clientRect = client; region = targetingRegion.Copy();
                attackVk = attackKey; attackIntervalMs = attackInterval;
                vk1 = moveKey1; vk2 = moveKey2; interval1Ms = interval1; interval2Ms = interval2; moveIntervalMs = moveInterval;
                attackName = an; key1Name = n1; key2Name = n2;
                sensitivity = sens < 1 ? 1 : sens > 10 ? 10 : sens;
                generation = generationValue; currentGeneration = current; stopRequested = stop;
                baseline = null; lastError = "";
                running = true;
                worker = new Thread(new ThreadStart(Run)); worker.IsBackground = true; worker.Name = "Move2";
            }
            try { worker.Start(); } catch (Exception ex) { lock (gate) { running = false; worker = null; } error = "falha ao iniciar worker Move 2: " + ex.Message; return false; }
            return true;
        }

        public bool Stop() {
            Thread t;
            lock (gate) { running = false; t = worker; }
            if (t != null && t != Thread.CurrentThread) { try { if (!t.Join(3000)) return false; } catch (ThreadStateException) { return false; } }
            lock (gate) return worker == null;
        }

        public void Dispose() {
            lock (gate) disposed = true;
            Stop();
        }

        void Run() {
            try {
                // Baseline do "battle original": primeiro frame capturado com sucesso.
                while (true) {
                    if (!Authorized()) return;
                    Bitmap frame; string err;
                    if (!Capture(out frame, out err)) { lastError = err; if (!Sleep(500)) return; continue; }
                    try {
                        byte[] b = RegionChangeDetector.CaptureBaseline(frame);
                        if (b != null && b.Length > 0) { lock (gate) baseline = b; break; }
                    } finally { frame.Dispose(); }
                    if (!Sleep(500)) return;
                }
                Publish("Move 2 (Targeting) iniciado — baseline do battle capturado");
                bool inCombat = false;
                while (true) {
                    if (!Authorized()) return;
                    Bitmap current; string err2;
                    if (!Capture(out current, out err2)) { lastError = err2; if (!Sleep(500)) return; continue; }
                    bool changed = false;
                    try {
                        byte[] baseCopy; int sens;
                        lock (gate) { baseCopy = baseline; sens = sensitivity; }
                        if (baseCopy == null || baseCopy.Length == 0) {
                            lock (gate) baseline = RegionChangeDetector.CaptureBaseline(current);
                        } else {
                            int cp; string de;
                            changed = RegionChangeDetector.HasSignificantChange(current, baseCopy, current.Width, current.Height, sens * 0.05, out cp, out de);
                            if (de.Length > 0) lastError = de;
                        }
                    } finally { current.Dispose(); }
                    if (changed) {
                        if (!inCombat) { inCombat = true; Publish("battle mudou — combatendo (" + attackName + ")"); }
                        SendKey(attackVk, attackName);
                        if (!Sleep(attackIntervalMs)) return;
                    } else {
                        if (inCombat) { inCombat = false; Publish("battle original — retomando comandos de move"); }
                        RunMoveSequence();
                        if (!Sleep(moveIntervalMs)) return;
                    }
                }
            } catch (Exception ex) {
                lock (gate) lastError = "Move 2 falhou seguro: " + ex.Message;
            } finally {
                lock (gate) { if (worker == Thread.CurrentThread) worker = null; running = false; }
            }
        }

        bool RunMoveSequence() {
            Publish("move: " + key1Name + " → " + interval1Ms + " ms → " + key2Name + " → " + interval2Ms + " ms");
            bool ok1 = SendKey(vk1, key1Name);
            if (ok1) {
                if (!Sleep(interval1Ms)) return false;
                if (Authorized()) {
                    SendKey(vk2, key2Name);
                    if (!Sleep(interval2Ms)) return false;
                }
            }
            return true;
        }

        bool SendKey(ushort vk, string name) {
            if (!Authorized()) return false;
            IntPtr h;
            lock (gate) h = hwnd;
            string down = backgroundSender(h, vk, false);
            if (down.Length > 0) { lock (gate) lastError = "Move 2: down " + name + " falhou — " + down; return false; }
            for (int i = 0; i < 4; i++) {
                if (!Authorized()) return false;
                string up = backgroundSender(h, vk, true);
                if (up.Length == 0) return true;
                if (i + 1 < 4) Thread.Sleep(15);
            }
            lock (gate) lastError = "CRÍTICA: UP de " + name + " não confirmado após DOWN; cleanup pendente";
            return false;
        }

        bool Capture(out Bitmap bitmap, out string error) {
            bitmap = null; error = "";
            if (!Authorized()) { error = "autorização perdida"; return false; }
            Rectangle roi;
            if (!ResolveRoi(out roi, out error)) return false;
            Rectangle fresh;
            if (platform.TryGetClient(hwnd, pid, out fresh)) lock (gate) clientRect = fresh;
            if (!ResolveRoi(out roi, out error)) return false;
            return platform.CaptureScreen(roi, out bitmap, out error);
        }

        bool ResolveRoi(out Rectangle roi, out string error) {
            roi = Rectangle.Empty; error = "";
            NormalizedClientRectangle r; Rectangle c;
            lock (gate) { r = region; c = clientRect; }
            if (r == null || !r.Set || r.W <= 0 || r.H <= 0) { error = "região de Targeting não calibrada"; return false; }
            if (c.Width <= 0 || c.Height <= 0) { error = "área cliente inválida"; return false; }
            double expected = (double)r.ReferenceWidth / r.ReferenceHeight, current = (double)c.Width / c.Height;
            if (Math.Abs(current / expected - 1.0) > 0.15) { error = "aspect ratio do cliente difere da calibração do Targeting"; return false; }
            int left = c.Left + (int)Math.Round(r.X * c.Width), top = c.Top + (int)Math.Round(r.Y * c.Height);
            int right = c.Left + (int)Math.Round((r.X + r.W) * c.Width), bottom = c.Top + (int)Math.Round((r.Y + r.H) * c.Height);
            int width = right - left, height = bottom - top;
            if (width < 8 || height < 8) { error = "região de Targeting colapsou"; return false; }
            roi = new Rectangle(left, top, width, height); return true;
        }

        bool Sleep(int ms) {
            int elapsed = 0;
            while (elapsed < ms) {
                if (!Authorized()) return false;
                Thread.Sleep(Math.Min(50, ms - elapsed)); elapsed += 50;
            }
            return Authorized();
        }

        bool Authorized() {
            lock (gate) { if (!running || disposed) return false; }
            try { if (stopRequested != null && stopRequested()) return false; } catch { return false; }
            try { if (currentGeneration != null && currentGeneration() != generation) return false; } catch { return false; }
            return true;
        }

        void Publish(string message) {
            Action<string> h = Fired;
            if (h != null) try { h(message); } catch { }
        }
    }
}