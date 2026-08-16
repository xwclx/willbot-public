using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;

namespace UOPilotNew {
    // Plataforma mínima do Eat Food: sem SendInput próprio, apenas leitura de
    // cursor/cliente/foco. O clique direito em si passa pelo InputCoordinator
    // (lane global + guard físico), igual ao Push Loot.
    public interface IEatFoodPlatform {
        bool GetCursor(out Point screen, out string error);
        bool TryGetClient(IntPtr hwnd, uint pid, out Rectangle client, out string error);
        bool Focus(IntPtr hwnd, out string error);
        bool IsForeground(IntPtr hwnd);
        bool IsOnVirtualDesktop(Point p);
    }
    public sealed class NativeEatFoodPlatform : IEatFoodPlatform {
        readonly NativeTrainerInputPlatform inner = new NativeTrainerInputPlatform();
        public bool GetCursor(out Point p, out string e) { Native.POINT n; if (!Native.GetCursorPos(out n)) { p = Point.Empty; e = "posição física do mouse indisponível"; return false; } p = new Point(n.X, n.Y); e = ""; return true; }
        public bool TryGetClient(IntPtr h, uint p, out Rectangle c, out string e) { return inner.TryGetClient(h, p, out c, out e); }
        public bool Focus(IntPtr h, out string e) { return inner.Focus(h, out e); }
        public bool IsForeground(IntPtr h) { return inner.IsForeground(h); }
        public bool IsOnVirtualDesktop(Point p) { return inner.IsOnVirtualDesktop(p); }
    }
    public sealed class EatFoodRequest {
        public readonly IntPtr Hwnd;
        public readonly uint Pid;
        public readonly long Generation;
        public readonly NormalizedClientPoint FoodPoint;
        public readonly int IntervalMs;
        public readonly Func<long> CurrentGeneration;
        public readonly Func<bool> StopRequested;
        public readonly CancellationToken Cancellation;
        public readonly Action<EatFoodStatus> Status;
        public EatFoodRequest(IntPtr hwnd, uint pid, long generation, NormalizedClientPoint foodPoint, int intervalMs, Func<long> currentGeneration, Func<bool> stopRequested, CancellationToken cancellation, Action<EatFoodStatus> status) {
            Hwnd = hwnd; Pid = pid; Generation = generation;
            FoodPoint = foodPoint == null ? null : foodPoint.Copy();
            IntervalMs = intervalMs;
            CurrentGeneration = currentGeneration; StopRequested = stopRequested; Cancellation = cancellation; Status = status;
        }
    }
    public sealed class EatFoodStatus {
        public readonly bool Running, Success;
        public readonly int Clicks;
        public readonly string Message;
        public EatFoodStatus(bool running, bool success, int clicks, string message) { Running = running; Success = success; Clicks = clicks; Message = message ?? ""; }
    }
    // Worker thread no padrão do PushLootController/SlimeTrainerController:
    // adquire AutomationMode.EatFood, clica com botão DIREITO no slot da comida
    // a cada intervalo, restaura o cursor à origem e libera via EmergencyRelease.
    public sealed class EatFoodController : IDisposable {
        readonly object gate = new object();
        readonly IEatFoodPlatform platform;
        readonly InputCoordinator input;
        readonly AutomationCoordinator automation;
        readonly ITrainerThreadStarter starter;
        readonly ManualResetEvent done = new ManualResetEvent(false);
        Thread worker;
        CancellationTokenSource cancellation;
        AutomationLease lease;
        Action<EatFoodStatus> statusCallback;
        long operation;
        bool running, disposed, disposePending, resourcesDisposed, lastSuccess;
        string lastError = "";
        int clicks;
        public event Action<EatFoodStatus> StatusChanged;

        public EatFoodController() : this(new NativeEatFoodPlatform(), AutomationRuntime.Input, AutomationRuntime.Coordinator, new TrainerThreadStarter()) { }
        public EatFoodController(IEatFoodPlatform platform, InputCoordinator input, AutomationCoordinator automation, ITrainerThreadStarter starter) {
            if (platform == null || input == null || automation == null || starter == null) throw new ArgumentNullException();
            this.platform = platform; this.input = input; this.automation = automation; this.starter = starter;
        }
        public bool IsRunning { get { lock (gate) return running; } }
        public long OperationId { get { lock (gate) return operation; } }

        public bool Start(EatFoodRequest request, out string error) {
            error = Validate(request);
            if (error.Length != 0) return false;
            AutomationLease acquired; CancellationTokenSource cts; Thread t; long op;
            lock (gate) {
                if (disposed) { error = "controller Eat Food encerrado"; return false; }
                if (running || worker != null || lease != null || operation != 0) { error = "Eat Food já está executando/encerrando ou possui cleanup pendente"; return false; }
                cts = CancellationTokenSource.CreateLinkedTokenSource(request.Cancellation);
                if (!automation.TryAcquire(AutomationMode.EatFood, request.Generation, delegate { return Stop(); }, out acquired, out error)) { cts.Dispose(); return false; }
                op = input.NextOperationId();
                operation = op; cancellation = cts; lease = acquired; running = true;
                clicks = 0; lastSuccess = false; lastError = ""; statusCallback = request.Status; done.Reset();
                t = new Thread(new ThreadStart(delegate { Run(request, op, cts.Token); }));
                t.IsBackground = true; t.Name = "EatFood-" + op; worker = t;
                try { starter.Start(t); } catch (Exception ex) {
                    worker = null; running = false; operation = 0; cancellation = null; lease = null;
                    cts.Dispose(); acquired.Dispose(); done.Set();
                    error = "falha ao iniciar worker Eat Food: " + ex.Message; return false;
                }
            }
            Notify(true, false, 0, "Eat Food iniciado");
            return true;
        }

        void Run(EatFoodRequest r, long op, CancellationToken token) {
            string error = "";
            try {
                Loop(r, op, token, out error);
                if (string.IsNullOrEmpty(error) && !Authorized(r, token, op)) error = "cancelado";
            } catch (Exception ex) {
                error = "falha segura no Eat Food: " + ex.Message;
            } finally {
                Finish(op, r.Generation, string.IsNullOrEmpty(error), error);
            }
        }

        bool Loop(EatFoodRequest r, long op, CancellationToken token, out string error) {
            Rectangle initial;
            if (!ResolveClient(r, op, token, out initial, out error)) return false;
            // Best-effort: traz o jogo para a frente uma vez para que o pixel fique
            // visível. Se falhar, seguimos tentando — o clique é entregue à janela
            // que estiver sob o cursor na posição do pixel.
            string focusError;
            if (!platform.Focus(r.Hwnd, out focusError)) {
                Notify(true, false, 0, "Eat Food: " + focusError);
            }
            int consecutiveFaults = 0;
            while (Authorized(r, token, op)) {
                string clickError;
                bool clicked = ClickFood(r, token, op, out clickError);
                if (clicked) {
                    clicks++;
                    consecutiveFaults = 0;
                    Notify(true, true, clicks, "clique direito #" + clicks + " enviado no pixel");
                } else {
                    // Falha transitória (alvo inválido/micro-movimento do cliente):
                    // NÃO encerra o worker — registra com moderação e tenta de novo no
                    // próximo intervalo. Erros permanentes (alvo inválido) já são
                    // recusados no Start/Validate.
                    consecutiveFaults++;
                    if (consecutiveFaults == 1 || consecutiveFaults % 20 == 0) {
                        Notify(true, false, clicks, "Eat Food: " + clickError + " — tentando novamente");
                    }
                }
                if (token.WaitHandle.WaitOne(r.IntervalMs)) { error = "cancelado"; break; }
            }
            if (clicks == 0 && string.IsNullOrEmpty(error)) error = "nenhum clique Eat Food enviado";
            return string.IsNullOrEmpty(error);
        }

        bool ClickFood(EatFoodRequest r, CancellationToken token, long op, out string error) {
            // Tenta trazer o jogo para a frente antes do clique (best-effort): o
            // clique via SendInput vai para a janela sob o cursor, então se o jogo
            // estiver visível, funciona mesmo sem foco.
            string focusError;
            if (!platform.Focus(r.Hwnd, out focusError)) {
                // Não é fatal: só registra para diagnóstico; o clique ainda é tentado.
            }
            Func<bool> guard = delegate { return Authorized(r, token, op); };
            InputPointResolver resolver = delegate(out Point p, out string e) {
                Rectangle c;
                if (!Authorized(r, token, op)) { p = Point.Empty; e = "cancelado"; return false; }
                if (!platform.TryGetClient(r.Hwnd, r.Pid, out c, out e)) { p = Point.Empty; return false; }
                if (c.Width <= 1 || c.Height <= 1) { p = Point.Empty; e = "área cliente inválida"; return false; }
                p = Screen(r.FoodPoint, c);
                if (!c.Contains(p) || !platform.IsOnVirtualDesktop(p)) { e = "ponto da food fora do cliente/desktop virtual"; return false; }
                return true;
            };
            return input.Click(op, resolver, InputMouseButton.Right, guard, out error);
        }

        bool ResolveClient(EatFoodRequest r, long op, CancellationToken token, out Rectangle client, out string error) {
            client = Rectangle.Empty;
            if (!Authorized(r, token, op)) { error = "cancelado"; return false; }
            if (!platform.TryGetClient(r.Hwnd, r.Pid, out client, out error)) return false;
            if (client.Width <= 1 || client.Height <= 1) { error = "área cliente inválida"; return false; }
            return true;
        }

        static Point Screen(NormalizedClientPoint p, Rectangle c) {
            return new Point(c.Left + (int)Math.Round(p.X * (c.Width - 1)), c.Top + (int)Math.Round(p.Y * (c.Height - 1)));
        }
        bool Authorized(EatFoodRequest r, CancellationToken token, long op) {
            lock (gate) { if (!running || operation != op) return false; }
            return !token.IsCancellationRequested && (r.StopRequested == null || !r.StopRequested()) && (r.CurrentGeneration == null || r.CurrentGeneration() == r.Generation);
        }
        static bool ValidPoint(NormalizedClientPoint p) {
            return p != null && p.Set && p.ReferenceWidth > 0 && p.ReferenceHeight > 0 && p.X >= 0 && p.X <= 1 && p.Y >= 0 && p.Y <= 1 && !float.IsNaN(p.X) && !float.IsNaN(p.Y) && !float.IsInfinity(p.X) && !float.IsInfinity(p.Y);
        }
        static string Validate(EatFoodRequest r) {
            if (r == null) return "requisição Eat Food ausente";
            if (r.Hwnd == IntPtr.Zero || r.Pid == 0) return "alvo/PID ausente";
            if (!ValidPoint(r.FoodPoint)) {
                return "ponto da comida não calibrado";
            }
            if (r.IntervalMs < 300 || r.IntervalMs > 30000) return "intervalo Eat Food deve estar entre 300 e 30000 ms";
            return "";
        }

        void Finish(long op, long generation, bool ok, string error) {
            string cleanup;
            bool released = input.EmergencyRelease(op, out cleanup);
            if (!released) error = string.IsNullOrEmpty(error) ? cleanup : error + "; " + cleanup;
            AutomationLease oldLease = null; CancellationTokenSource oldCancellation = null;
            bool completed = false, cleanupAfter = false;
            lock (gate) {
                if (operation == op) {
                    completed = true; running = false; worker = null;
                    if (released) { operation = 0; oldLease = lease; lease = null; }
                    oldCancellation = cancellation; cancellation = null;
                    lastSuccess = ok && released;
                    lastError = lastSuccess ? (string.IsNullOrEmpty(error) ? "Eat Food concluído" : error) : released ? error : "CRÍTICA: cleanup pendente da operação " + op + "; " + error;
                    cleanupAfter = disposePending && released;
                }
            }
            if (oldCancellation != null) oldCancellation.Dispose();
            if (oldLease != null) oldLease.Dispose();
            if (completed) try { done.Set(); } catch (ObjectDisposedException) { }
            Notify(false, lastSuccess, clicks, lastError);
            if (cleanupAfter) CleanupResources();
        }

        bool CleanupCompleted(long op, out string error) {
            error = "";
            if (op == 0) return true;
            if (!input.EmergencyRelease(op, out error)) return false;
            AutomationLease old = null; bool cleanupAfter = false;
            lock (gate) {
                if (worker == null && operation == op) { operation = 0; old = lease; lease = null; cleanupAfter = disposePending; }
            }
            if (old != null) old.Dispose();
            if (cleanupAfter) CleanupResources();
            lock (gate) return operation == 0;
        }

        void Notify(bool active, bool success, int count, string message) {
            Action<EatFoodStatus> cb;
            lock (gate) cb = statusCallback;
            Action<EatFoodStatus> h = StatusChanged;
            if (h != null) try { h(new EatFoodStatus(active, success, count, message)); } catch { }
            if (cb != null) try { cb(new EatFoodStatus(active, success, count, message)); } catch { }
        }

        public bool Stop() {
            Thread t; CancellationTokenSource c; long op;
            lock (gate) {
                running = false; t = worker; c = cancellation; op = operation;
                if (c != null) try { c.Cancel(); } catch (ObjectDisposedException) { }
            }
            string ignored;
            if (op != 0) input.EmergencyRelease(op, out ignored);
            if (t != null && t != Thread.CurrentThread) { try { if (!t.Join(2500)) return false; } catch (ThreadStateException) { return false; } }
            lock (gate) op = operation;
            string final;
            bool stopped = CleanupCompleted(op, out final);
            if (!stopped) Notify(false, false, clicks, "CRÍTICA: cleanup pendente; F12 deve tentar novamente: " + final);
            return stopped;
        }

        void CleanupResources() {
            lock (gate) { if (resourcesDisposed || worker != null || operation != 0) return; resourcesDisposed = true; }
            try { done.Close(); } catch (ObjectDisposedException) { }
        }

        public void Dispose() {
            lock (gate) { if (!disposed) disposed = true; disposePending = true; }
            if (!Stop()) return;
            CleanupResources();
        }
    }
}
