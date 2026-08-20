using System;
using System.Collections.Generic;
using System.Threading;
using UOPilotNew;

// Smoke sintético do WalkController (aba Tools, loop infinito de setas) com
// backgroundSender fake que grava (vk, up) e targetValidator fake (sempre
// válido): envia down->hold->up na ordem das etapas, pula etapas desativadas,
// respeita StepIntervalMs e libera a seta segurada no Stop.
class WalkControllerSmoke {
    sealed class Recorder {
        readonly object gate = new object();
        readonly List<ushort> vks = new List<ushort>();
        readonly List<bool> ups = new List<bool>();
        readonly List<long> ticks = new List<long>();
        public string Send(IntPtr hwnd, ushort vk, bool up) {
            lock (gate) { vks.Add(vk); ups.Add(up); ticks.Add(DateTime.UtcNow.Ticks); }
            return "";
        }
        public int Count { get { lock (gate) return vks.Count; } }
        public ushort VkAt(int i) { lock (gate) return vks[i]; }
        public bool UpAt(int i) { lock (gate) return ups[i]; }
        public long TickAt(int i) { lock (gate) return ticks[i]; }
        public int IndexOf(ushort vk, bool up, int from) { lock (gate) { for (int i = from; i < vks.Count; i++) if (vks[i] == vk && ups[i] == up) return i; } return -1; }
    }
    static void Need(bool v, string m) { if (!v) throw new Exception(m); }
    static WalkSettings Settings(int hold0, bool enable1, int hold2, int interval) {
        WalkSettings s = new WalkSettings();
        s.Steps[0].Enabled = true; s.Steps[0].KeyName = "Up"; s.Steps[0].KeyVk = 0x26; s.Steps[0].HoldSeconds = hold0;
        s.Steps[1].Enabled = enable1; s.Steps[1].KeyName = "Down"; s.Steps[1].KeyVk = 0x28; s.Steps[1].HoldSeconds = 1;
        s.Steps[2].Enabled = true; s.Steps[2].KeyName = "Right"; s.Steps[2].KeyVk = 0x27; s.Steps[2].HoldSeconds = hold2;
        s.Steps[3].Enabled = false; s.Steps[4].Enabled = false; s.Steps[5].Enabled = false;
        s.StepIntervalMs = interval;
        return s;
    }
    static bool WaitCount(Recorder r, int n, int ms) {
        for (int i = 0; i < ms / 20; i++) { if (r.Count >= n) return true; Thread.Sleep(20); }
        return r.Count >= n;
    }
    static string Log(Recorder r) {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < r.Count; i++) { if (i > 0) sb.Append(","); sb.Append(r.VkAt(i).ToString("X") + (r.UpAt(i) ? "U" : "D")); }
        return sb.ToString();
    }
    static int Main() {
        try {
            // 1) Ordem down->hold->up, pula desativadas, respeita StepIntervalMs.
            Recorder rec = new Recorder();
            using (WalkController c = new WalkController(rec.Send, delegate(IntPtr h, uint p) { return true; })) {
                string error;
                Need(c.Start(new IntPtr(7), 42, Settings(1, false, 1, 200), 1, delegate { return 1; }, null, out error), error);
                Need(WaitCount(rec, 4, 6000), "não enviou down/up na ordem (count=" + rec.Count + "): " + Log(rec));
                int upD = rec.IndexOf(0x26, false, 0);
                int upU = rec.IndexOf(0x26, true, 0);
                int rightD = rec.IndexOf(0x27, false, 0);
                int rightU = rec.IndexOf(0x27, true, 0);
                Need(upD >= 0 && upU > upD && rightD > upU && rightU > rightD, "ordem down->hold->up errada: " + Log(rec));
                long holdGap = rec.TickAt(upU) - rec.TickAt(upD);
                Need(holdGap >= 800 * TimeSpan.TicksPerMillisecond, "hold não segurou ~1s: " + holdGap);
                long intervalGap = rec.TickAt(rightD) - rec.TickAt(upU);
                Need(intervalGap >= 150 * TimeSpan.TicksPerMillisecond, "StepIntervalMs não respeitado: " + intervalGap);
                Need(rec.IndexOf(0x28, false, 0) < 0, "etapa desativada enviou input");
                Need(c.Stop(), "Stop falhou");
            }
            // 2) Stop durante o hold libera a seta segurada (cleanup crítico).
            Recorder rec2 = new Recorder();
            using (WalkController c = new WalkController(rec2.Send, delegate(IntPtr h, uint p) { return true; })) {
                string error;
                Need(c.Start(new IntPtr(7), 42, Settings(5, false, 5, 100), 2, delegate { return 2; }, null, out error), error);
                Need(WaitCount(rec2, 1, 3000), "não enviou down inicial");
                Need(rec2.VkAt(0) == 0x26 && !rec2.UpAt(0), "primeiro evento não é Up down");
                bool stopped = c.Stop();
                Need(stopped, "Stop não confirmou parada");
                Need(WaitCount(rec2, 2, 2000), "Stop não liberou a seta segurada: " + Log(rec2));
                Need(rec2.VkAt(1) == 0x26 && rec2.UpAt(1), "evento de liberação não é Up up");
                int after = rec2.Count;
                Thread.Sleep(200);
                Need(rec2.Count == after, "input após Stop/liberação");
            }
            Console.WriteLine("WALK CONTROLLER SMOKE OK: down->hold->up, skip desativadas, intervalo e liberação no Stop.");
            return 0;
        } catch (Exception ex) { Console.Error.WriteLine("WALK CONTROLLER SMOKE FAIL: " + ex); return 1; }
    }
}
