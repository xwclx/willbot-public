using System;
using System.Drawing;
using System.Threading;

namespace UOPilotNew {
    // Move (aba Tools): vigia a região do battle (mesma lógica do Alarme via
    // AlarmController interno) e, a cada mudança significativa, envia DOIS
    // macros de tecla única em sequência: tecla1 → aguarda intervalo1 → tecla2
    // → aguarda intervalo2. Continua vigiando e re-dispara a cada mudança
    // (decisão do usuário 1-a), respeitando o cooldown do observador.
    //
    // Não adquire lease nem toca o InputCoordinator (como Alarme e Deslogar).
    // Cada tecla é postada DOWN+UP via PostMessage direto ao HWND anexado (como
    // o General em background), sem depender do foreground lock. Se uma segunda
    // mudança ocorre enquanto a sequência anterior ainda está em andamento, ela
    // é descartada (o cooldown já limita a taxa de disparo).
    public sealed class MoveController : IDisposable {
        readonly object gate = new object();
        readonly AlarmController alarm;
        readonly Func<IntPtr, ushort, bool, string> backgroundSender;
        Thread sequenceWorker;
        volatile bool disposed;
        volatile bool running;
        volatile bool busy;
        // Snapshot da configuração publicada no Start.
        IntPtr hwnd;
        long generation;
        Func<long> currentGeneration;
        Func<bool> stopRequested;
        ushort vk1, vk2;
        int interval1Ms, interval2Ms;
        string key1Name, key2Name;
        string lastError = "";
        // Status/progresso (opcional): "sequência iniciada", teclas enviadas,
        // "sequência concluída". Nunca usado para input.
        public event Action<string> Fired;

        public bool IsRunning { get { lock (gate) return running; } }
        public bool IsBusy { get { lock (gate) return busy; } }
        public string LastError { get { lock (gate) return lastError; } }

        public MoveController() : this(new NativeAlarmPlatform(), null) { }
        public MoveController(IAlarmPlatform platform) : this(platform, null) { }
        public MoveController(IAlarmPlatform platform, Func<IntPtr, ushort, bool, string> backgroundSender) {
            if (platform == null) throw new ArgumentNullException("platform");
            alarm = new AlarmController(platform);
            alarm.AlarmFired += OnAlarmFired;
            this.backgroundSender = backgroundSender != null ? backgroundSender : DefaultBackgroundSender;
        }
        static string DefaultBackgroundSender(IntPtr hwnd, ushort vk, bool up) {
            int error;
            bool ok = Native.PostKey(hwnd, vk, up, out error);
            return ok ? "" : "PostMessage recusado (código " + error + ")";
        }

        public void SetSensitivity(int value) { alarm.SetSensitivity(value); }
        public void SetCooldownMs(int value) { alarm.SetCooldownMs(value); }
        public bool Calibrate(out string error) { return alarm.Calibrate(out error); }

        public bool Start(IntPtr targetHwnd, uint targetPid, Rectangle client, NormalizedClientRectangle region, int sensitivity, int cooldown, ushort keyVk1, int interval1, ushort keyVk2, int interval2, long generationValue, Func<long> current, Func<bool> stop, out string error) {
            error = "";
            if (targetHwnd == IntPtr.Zero || targetPid == 0) { error = "alvo/PID ausente"; return false; }
            if (region == null || !region.Set || region.ReferenceWidth <= 0 || region.ReferenceHeight <= 0 || region.W <= 0 || region.H <= 0) { error = "região do Move não calibrada"; return false; }
            string n1 = GeneralController.KeyNameFor(keyVk1), n2 = GeneralController.KeyNameFor(keyVk2);
            if (n1.Length == 0 || n2.Length == 0) { error = "tecla do Move inválida"; return false; }
            if (interval1 < 1) interval1 = 1; if (interval1 > 60000) interval1 = 60000;
            if (interval2 < 1) interval2 = 1; if (interval2 > 60000) interval2 = 60000;
            lock (gate) {
                if (disposed) { error = "controller Move encerrado"; return false; }
                if (running || sequenceWorker != null) { error = "Move já está ativo"; return false; }
                hwnd = targetHwnd;
                generation = generationValue; currentGeneration = current; stopRequested = stop;
                vk1 = keyVk1; vk2 = keyVk2; interval1Ms = interval1; interval2Ms = interval2;
                key1Name = n1; key2Name = n2; lastError = "";
                running = true; busy = false;
            }
            if (!alarm.Start(targetHwnd, targetPid, client, region, sensitivity, cooldown, generationValue, current, stop, out error)) {
                lock (gate) running = false;
                return false;
            }
            return true;
        }

        public bool Stop() {
            Thread t;
            lock (gate) { running = false; t = sequenceWorker; }
            // A sequência em andamento aborta sozinha (Authorized() falha no
            // próximo chunk do intervalo). Une para garantir que nenhum UP fique
            // pendente antes de liberar o observador.
            if (t != null && t != Thread.CurrentThread) { try { if (!t.Join(3000)) return false; } catch (ThreadStateException) { return false; } }
            bool ok = alarm.Stop();
            lock (gate) { if (sequenceWorker == null) running = false; }
            return ok;
        }

        public void Dispose() {
            lock (gate) disposed = true;
            Stop();
            alarm.Dispose();
        }

        // Chamado na thread do worker do AlarmController. Não bloqueia o
        // observador: dispara uma thread curta só para a sequência de 2 teclas.
        void OnAlarmFired(string message) {
            Thread t;
            lock (gate) {
                if (!running || busy) return;
                busy = true;
                t = new Thread(new ThreadStart(RunSequence));
                t.IsBackground = true; t.Name = "MoveSequence";
                sequenceWorker = t;
            }
            try { t.Start(); } catch { lock (gate) { if (sequenceWorker == t) sequenceWorker = null; busy = false; } }
        }

        void RunSequence() {
            try {
                Publish("sequência iniciada: " + key1Name + " → " + interval1Ms + " ms → " + key2Name + " → " + interval2Ms + " ms");
                bool ok1 = PostKey(1);
                if (ok1) {
                    WaitInterval(interval1Ms);
                    if (Authorized()) {
                        PostKey(2);
                        WaitInterval(interval2Ms);
                    }
                }
                Publish("sequência concluída");
            } catch (Exception ex) {
                lock (gate) lastError = "sequência Move falhou seguro: " + ex.Message;
            } finally {
                lock (gate) { if (sequenceWorker == Thread.CurrentThread) sequenceWorker = null; busy = false; }
            }
        }

        bool PostKey(int which) {
            ushort vk = which == 1 ? vk1 : vk2;
            string name = which == 1 ? key1Name : key2Name;
            if (!Authorized()) return false;
            IntPtr h;
            lock (gate) h = hwnd;
            string down = backgroundSender(h, vk, false);
            if (down.Length > 0) { lock (gate) lastError = "Move: down " + name + " falhou — " + down; return false; }
            Publish("tecla " + name + " enviada ao cliente anexado");
            for (int i = 0; i < 4; i++) {
                if (!Authorized()) return false;
                string up = backgroundSender(h, vk, true);
                if (up.Length == 0) return true;
                if (i + 1 < 4) Thread.Sleep(15);
            }
            lock (gate) lastError = "CRÍTICA: UP de " + name + " não confirmado após DOWN; cleanup pendente";
            return false;
        }

        void WaitInterval(int ms) {
            int elapsed = 0;
            while (elapsed < ms) {
                if (!Authorized()) return;
                Thread.Sleep(Math.Min(50, ms - elapsed)); elapsed += 50;
            }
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