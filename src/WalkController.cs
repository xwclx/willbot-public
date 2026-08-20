using System;
using System.Threading;

namespace UOPilotNew {
    // Walk (aba Tools): loop infinito de setas (etapas 1..6, na ordem, pulando
    // etapas desativadas). Para cada etapa ativa: PostKey(DOWN) na seta da
    // etapa, segura por HoldSeconds, PostKey(UP), espera StepIntervalMs e passa
    // à próxima; depois da etapa 6 volta para a etapa 1.
    //
    // Não adquire lease nem toca o InputCoordinator (como Move, Alarme e
    // Deslogar). Cada tecla é postada DOWN/UP via PostMessage direto ao HWND
    // anexado (funciona minimizado), sem depender do foreground lock.
    public sealed class WalkController : IDisposable {
        readonly object gate = new object();
        readonly Func<IntPtr, ushort, bool, string> backgroundSender;
        readonly Func<IntPtr, uint, bool> targetValidator;
        Thread worker;
        volatile bool disposed;
        volatile bool running;
        // Snapshot da configuração publicada no Start.
        IntPtr hwnd;
        uint pid;
        long generation;
        Func<long> currentGeneration;
        Func<bool> stopRequested;
        bool[] enabled = new bool[6];
        ushort[] vk = new ushort[6];
        string[] names = new string[6];
        int[] holdMs = new int[6];
        int intervalMs;
        // Rastreia a tecla atualmente segurada para garantir o UP no cleanup.
        bool keyHeld;
        ushort heldVk;
        string lastError = "";
        public event Action<string> StatusChanged;

        public bool IsRunning { get { lock (gate) return running; } }
        public string LastError { get { lock (gate) return lastError; } }

        public WalkController() : this(null, null) { }
        public WalkController(Func<IntPtr, ushort, bool, string> backgroundSender) : this(backgroundSender, null) { }
        public WalkController(Func<IntPtr, ushort, bool, string> backgroundSender, Func<IntPtr, uint, bool> targetValidator) {
            this.backgroundSender = backgroundSender != null ? backgroundSender : DefaultBackgroundSender;
            this.targetValidator = targetValidator != null ? targetValidator : DefaultTargetValidator;
        }
        static string DefaultBackgroundSender(IntPtr hwnd, ushort vk, bool up) {
            int error;
            bool ok = Native.PostKey(hwnd, vk, up, out error);
            return ok ? "" : "PostMessage recusado (código " + error + ")";
        }
        static bool DefaultTargetValidator(IntPtr hwnd, uint expectedPid) {
            if (hwnd == IntPtr.Zero || expectedPid == 0 || !Native.IsWindow(hwnd)) return false;
            uint actual; Native.GetWindowThreadProcessId(hwnd, out actual);
            return actual == expectedPid;
        }

        // Atualiza o intervalo entre etapas ao vivo (espelha MoveCooldownChanged).
        public void SetIntervalMs(int value) {
            lock (gate) { intervalMs = value < 1 ? 1 : value > 60000 ? 60000 : value; }
        }

        public bool Start(IntPtr targetHwnd, uint targetPid, WalkSettings settings, long generationValue, Func<long> current, Func<bool> stop, out string error) {
            error = "";
            if (targetHwnd == IntPtr.Zero || targetPid == 0) { error = "alvo/PID ausente"; return false; }
            if (settings == null) { error = "configuração de Walk ausente"; return false; }
            Thread t;
            lock (gate) {
                if (disposed) { error = "controller Walk encerrado"; return false; }
                if (running || worker != null) { error = "Walk já está ativo"; return false; }
                WalkStep[] src = settings.Steps;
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
                int interval = settings.StepIntervalMs; if (interval < 1) interval = 1; if (interval > 60000) interval = 60000;
                intervalMs = interval;
                hwnd = targetHwnd; pid = targetPid; generation = generationValue; currentGeneration = current; stopRequested = stop;
                keyHeld = false; heldVk = 0; lastError = "";
                running = true;
                t = new Thread(new ThreadStart(Run)); t.IsBackground = true; t.Name = "WalkController"; worker = t;
            }
            try { t.Start(); } catch (Exception ex) { lock (gate) { running = false; worker = null; } error = "falha ao iniciar worker do Walk: " + ex.Message; return false; }
            return true;
        }

        public bool Stop() {
            Thread t;
            lock (gate) { running = false; t = worker; }
            if (t != null && t != Thread.CurrentThread) {
                try { if (!t.Join(3000)) { ReleaseHeld(); return false; } } catch (ThreadStateException) { ReleaseHeld(); return false; }
            }
            // Safety net: nunca deixar uma seta presa, mesmo se o worker falhou.
            ReleaseHeld();
            lock (gate) return worker == null;
        }

        public void Dispose() {
            lock (gate) disposed = true;
            Stop();
        }

        void Run() {
            try { RunLoop(); }
            catch (Exception ex) { lock (gate) lastError = "Walk falhou seguro: " + ex.Message; ReleaseHeld(); }
            finally { lock (gate) { if (worker == Thread.CurrentThread) worker = null; } }
        }

        void RunLoop() {
            while (true) {
                bool any = false;
                for (int i = 0; i < 6; i++) {
                    bool en; ushort v; string n; int hold;
                    lock (gate) { en = enabled[i]; v = vk[i]; n = names[i]; hold = holdMs[i]; }
                    if (!Authorized()) return;
                    if (!en) continue;
                    any = true;
                    if (!TargetValid()) { lock (gate) lastError = "alvo/PID inválido antes da etapa " + (i + 1); return; }
                    Publish("etapa " + (i + 1) + " — segurando " + n + " (" + (hold / 1000) + "s)");
                    string down = SendKey(v, false);
                    if (down.Length > 0) { lock (gate) lastError = "down de " + n + " falhou — " + down; return; }
                    SetHeld(v);
                    bool kept = Hold(hold);
                    bool released = ReleaseHeld();
                    if (!released) return; // lastError já publicado
                    Publish("soltou " + n);
                    if (!kept) return;
                    if (!SleepInterval()) return;
                }
                // Nenhuma etapa ativa: evita busy-spin e continua verificando Authorized.
                if (!any) { if (!Hold(50)) return; }
                // depois da etapa 6, volta para a etapa 1 (loop infinito).
            }
        }

        string SendKey(ushort v, bool up) {
            IntPtr h;
            lock (gate) h = hwnd;
            return backgroundSender(h, v, up);
        }

        void SetHeld(ushort v) { lock (gate) { heldVk = v; keyHeld = true; } }

        // Envia UP para a seta atualmente segurada (idempotente) e limpa o rastro.
        bool ReleaseHeld() {
            ushort v; IntPtr h; bool held;
            lock (gate) { held = keyHeld; v = heldVk; h = hwnd; if (held) { keyHeld = false; heldVk = 0; } }
            if (!held) return true;
            string err = backgroundSender(h, v, true);
            if (err.Length > 0) { lock (gate) lastError = "CRÍTICA: UP de " + GeneralController.KeyNameFor(v) + " não confirmado após DOWN; cleanup pendente: " + err; return false; }
            return true;
        }

        bool Hold(int ms) {
            int elapsed = 0;
            while (elapsed < ms) {
                if (!Authorized()) return false;
                Thread.Sleep(Math.Min(50, ms - elapsed));
                elapsed += 50;
            }
            return Authorized();
        }

        bool SleepInterval() {
            int ms;
            lock (gate) ms = intervalMs;
            return Hold(ms);
        }

        bool Authorized() {
            lock (gate) { if (!running || disposed) return false; }
            try { if (stopRequested != null && stopRequested()) return false; } catch { return false; }
            try { if (currentGeneration != null && currentGeneration() != generation) return false; } catch { return false; }
            return true;
        }

        bool TargetValid() {
            IntPtr h; uint p;
            lock (gate) { h = hwnd; p = pid; }
            try { return targetValidator(h, p); } catch { return false; }
        }

        void Publish(string message) {
            Action<string> h = StatusChanged;
            if (h != null) try { h(message); } catch { }
        }
    }
}
