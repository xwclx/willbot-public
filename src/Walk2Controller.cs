using System;
using System.Drawing;
using System.Threading;

namespace UOPilotNew {
    // Walk 2 (Targeting): combina o loop de setas do Walk com um observador de
    // BATTLE. Quando a região do battle muda (monstro apareceu), envia a tecla
    // de ataque (espaço) repetidamente a cada TargetingAttackIntervalMs. Quando
    // o conteúdo volta ao baseline original, retoma o loop de setas do Walk
    // (etapas 1..6, na ordem, pulando desativadas).
    //
    // Input em background via PostMessage direto ao HWND (como o Walk), sem
    // foreground lock. Não adquire lease nem toca o InputCoordinator.
    public sealed class Walk2Controller : IDisposable {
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
        string attackName;
        // Walk steps (mesma configuração do Walk 1).
        bool[] enabled = new bool[6];
        ushort[] vk = new ushort[6];
        string[] names = new string[6];
        int[] holdMs = new int[6];
        int stepIntervalMs;
        byte[] baseline;
        int sensitivity = 2;
        string lastError = "";
        public event Action<string> Fired;

        public bool IsRunning { get { lock (gate) return running; } }
        public string LastError { get { lock (gate) return lastError; } }

        public Walk2Controller() : this(new NativeAlarmPlatform(), null) { }
        public Walk2Controller(IAlarmPlatform platform, Func<IntPtr, ushort, bool, string> backgroundSender) {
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

        public bool Start(IntPtr targetHwnd, uint targetPid, Rectangle client, NormalizedClientRectangle targetingRegion, ushort attackKey, int attackInterval, WalkSettings walk, int sens, long generationValue, Func<long> current, Func<bool> stop, out string error) {
            error = "";
            if (targetHwnd == IntPtr.Zero || targetPid == 0) { error = "alvo/PID ausente"; return false; }
            if (targetingRegion == null || !targetingRegion.Set || targetingRegion.ReferenceWidth <= 0 || targetingRegion.ReferenceHeight <= 0 || targetingRegion.W <= 0 || targetingRegion.H <= 0) { error = "região de Targeting não calibrada"; return false; }
            if (client.Width <= 0 || client.Height <= 0) { error = "área cliente inválida"; return false; }
            string an = GeneralController.KeyNameFor(attackKey);
            if (an.Length == 0) { error = "tecla de ataque inválida"; return false; }
            if (attackInterval < 50) attackInterval = 50; if (attackInterval > 60000) attackInterval = 60000;
            if (walk == null) { error = "configuração de Walk ausente"; return false; }
            lock (gate) {
                if (disposed) { error = "controller Walk 2 encerrado"; return false; }
                if (running || worker != null) { error = "Walk 2 já está ativo"; return false; }
                WalkStep[] src = walk.Steps;
                for (int i = 0; i < 6; i++) {
                    WalkStep s = (src != null && i < src.Length) ? src[i] : null;
                    if (s == null) { enabled[i] = false; vk[i] = 0x26; names[i] = "Up"; holdMs[i] = 1000; continue; }
                    int v = s.KeyVk;
                    if (v != 0x25 && v != 0x26 && v != 0x27 && v != 0x28) { enabled[i] = false; v = 0x26; }
                    string n = GeneralController.KeyNameFor(v);
                    if (n.Length == 0) n = "Up";
                    int h = s.HoldSeconds; if (h < 1) h = 1; if (h > 600) h = 600;
                    enabled[i] = s.Enabled; vk[i] = (ushort)v; names[i] = n; holdMs[i] = h * 1000;
                }
                int interval = walk.StepIntervalMs; if (interval < 1) interval = 1; if (interval > 60000) interval = 60000;
                stepIntervalMs = interval;
                hwnd = targetHwnd; pid = targetPid; clientRect = client; region = targetingRegion.Copy();
                attackVk = attackKey; attackIntervalMs = attackInterval; attackName = an;
                sensitivity = sens < 1 ? 1 : sens > 10 ? 10 : sens;
                generation = generationValue; currentGeneration = current; stopRequested = stop;
                baseline = null; lastError = "";
                running = true;
                worker = new Thread(new ThreadStart(Run)); worker.IsBackground = true; worker.Name = "Walk2";
            }
            try { worker.Start(); } catch (Exception ex) { lock (gate) { running = false; worker = null; } error = "falha ao iniciar worker Walk 2: " + ex.Message; return false; }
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
                Publish("Walk 2 (Targeting) iniciado — baseline do battle capturado");
                bool inCombat = false;
                int step = 0;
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
                        PressKey(attackVk, attackName);
                        if (!Sleep(attackIntervalMs)) return;
                    } else {
                        if (inCombat) { inCombat = false; Publish("battle original — retomando walk"); }
                        int next = RunWalkStep(step);
                        if (next < 0) return;
                        step = next;
                    }
                }
            } catch (Exception ex) {
                lock (gate) lastError = "Walk 2 falhou seguro: " + ex.Message;
            } finally {
                lock (gate) { if (worker == Thread.CurrentThread) worker = null; running = false; }
            }
        }

        // Executa uma etapa do Walk (a próxima ativa a partir de startIdx) e
        // retorna o índice da PRÓXIMA etapa; -1 em caso de parada/erro.
        int RunWalkStep(int startIdx) {
            for (int attempt = 0; attempt < 6; attempt++) {
                int i = (startIdx + attempt) % 6;
                bool en; ushort v; string n; int hold;
                lock (gate) { en = enabled[i]; v = vk[i]; n = names[i]; hold = holdMs[i]; }
                if (!en) continue;
                if (!Authorized()) return -1;
                Publish("etapa " + (i + 1) + " — segurando " + n + " (" + (hold / 1000) + "s)");
                string down = SendKey(v, false);
                if (down.Length > 0) { lock (gate) lastError = "down de " + n + " falhou — " + down; return -1; }
                bool kept = Hold(hold);
                string up = SendKey(v, true);
                if (up.Length > 0) { lock (gate) lastError = "CRÍTICA: UP de " + n + " não confirmado — " + up; return -1; }
                Publish("soltou " + n);
                if (!kept) return -1;
                if (!Sleep(stepIntervalMs)) return -1;
                return (i + 1) % 6;
            }
            if (!Sleep(100)) return -1;
            return startIdx;
        }

        string SendKey(ushort v, bool up) {
            IntPtr h;
            lock (gate) h = hwnd;
            return backgroundSender(h, v, up);
        }

        // Aperta a tecla de ataque (DOWN + UP) com retry no UP.
        void PressKey(ushort v, string name) {
            if (!Authorized()) return;
            string down = SendKey(v, false);
            if (down.Length > 0) { lock (gate) lastError = "down de " + name + " falhou — " + down; return; }
            for (int i = 0; i < 4; i++) {
                if (!Authorized()) return;
                string up = SendKey(v, true);
                if (up.Length == 0) return;
                if (i + 1 < 4) Thread.Sleep(15);
            }
            lock (gate) lastError = "CRÍTICA: UP de " + name + " não confirmado após DOWN; cleanup pendente";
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

        bool Hold(int ms) {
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