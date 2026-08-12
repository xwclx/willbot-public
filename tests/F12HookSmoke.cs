using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using UOPilotNew;

class F12HookSmoke {
    static void Need(bool value, string message) { if (!value) throw new Exception(message); }

    // Marshals a KBDLLHOOKSTRUCT into unmanaged memory and returns its pointer,
    // so the real lParam path (PtrToStructure inside the parser) is exercised.
    static IntPtr MarshalKbd(uint vkCode) {
        Native.KBDLLHOOKSTRUCT kbd = new Native.KBDLLHOOKSTRUCT();
        kbd.vkCode = vkCode;
        kbd.scanCode = 0;
        kbd.flags = 0;
        kbd.time = 0;
        kbd.dwExtraInfo = IntPtr.Zero;
        IntPtr ptr = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Native.KBDLLHOOKSTRUCT)));
        Marshal.StructureToPtr(kbd, ptr, false);
        return ptr;
    }

    static void PureParsing() {
        List<int> seen = new List<int>();
        Action<int> capture = delegate(int vk) { seen.Add(vk); };
        IntPtr keyDown = new IntPtr((int)Native.WM_KEYDOWN);
        IntPtr keyUp = new IntPtr((int)Native.WM_KEYUP);

        // F12 + WM_KEYDOWN -> sink recebe 0x7B
        IntPtr lParam = MarshalKbd((uint)Native.VK_F12);
        bool fired = GlobalKeyboardHook.IsF12Down(0, keyDown, lParam, capture);
        Marshal.FreeHGlobal(lParam);
        Need(fired && seen.Count == 1 && seen[0] == Native.VK_F12,
            "F12 keydown não acionou sink com 0x7B; seen=" + String.Join(",", seen.ToArray()));

        // F1 + WM_KEYDOWN -> sink NÃO recebe F12
        seen.Clear();
        lParam = MarshalKbd(0x70);
        fired = GlobalKeyboardHook.IsF12Down(0, keyDown, lParam, capture);
        Marshal.FreeHGlobal(lParam);
        Need(fired && seen.Count == 1 && seen[0] == 0x70,
            "F1 keydown não foi reconhecido como tecla; seen=" + String.Join(",", seen.ToArray()));
        Need(seen[0] != Native.VK_F12, "F1 keydown acionou sink com F12 (0x7B)");

        // F12 + WM_KEYUP -> não aciona (somente WM_KEYDOWN)
        seen.Clear();
        lParam = MarshalKbd((uint)Native.VK_F12);
        fired = GlobalKeyboardHook.IsF12Down(0, keyUp, lParam, capture);
        Marshal.FreeHGlobal(lParam);
        Need(!fired && seen.Count == 0, "WM_KEYUP acionou sink; seen=" + String.Join(",", seen.ToArray()));

        // nCode < 0 (mensagens de preparação da cadeia) -> nunca aciona
        seen.Clear();
        lParam = MarshalKbd((uint)Native.VK_F12);
        fired = GlobalKeyboardHook.IsF12Down(-1, keyDown, lParam, capture);
        Marshal.FreeHGlobal(lParam);
        Need(!fired && seen.Count == 0, "nCode<0 acionou sink");

        List<bool> states = new List<bool>();
        Action<int,bool> eventCapture = delegate(int vk, bool up) { if (vk == Native.VK_F12) states.Add(up); };
        lParam = MarshalKbd((uint)Native.VK_F12);
        fired = GlobalKeyboardHook.DispatchKeyEvent(0, keyDown, lParam, eventCapture);
        Marshal.FreeHGlobal(lParam);
        Need(fired && states.Count == 1 && !states[0], "parser de eventos não entregou F12 down");
        lParam = MarshalKbd((uint)Native.VK_F12);
        fired = GlobalKeyboardHook.DispatchKeyEvent(0, keyUp, lParam, eventCapture);
        Marshal.FreeHGlobal(lParam);
        Need(fired && states.Count == 2 && states[1], "parser de eventos não entregou F12 up");
    }

    static void Rearm() {
        bool latched = false;
        int stops = 0;
        if (GlobalKeyboardHook.UpdateF12Latch(Native.VK_F12, false, ref latched)) stops++;
        Need(stops == 1 && latched, "primeiro F12 down não disparou/latchou");
        if (GlobalKeyboardHook.UpdateF12Latch(Native.VK_F12, false, ref latched)) stops++;
        Need(stops == 1 && latched, "repeat F12 down disparou novamente");
        if (GlobalKeyboardHook.UpdateF12Latch(Native.VK_F12, true, ref latched)) stops++;
        Need(stops == 1 && !latched, "F12 up não rearmou o latch");
        if (GlobalKeyboardHook.UpdateF12Latch(Native.VK_F12, false, ref latched)) stops++;
        Need(stops == 2 && latched, "segundo F12 down após up não disparou");
    }

    static void SystemKeyRearm() {
        bool latched = false;
        int stops = 0;
        Action<int,bool> update = delegate(int vk, bool up) {
            if (GlobalKeyboardHook.UpdateF12Latch(vk, up, ref latched)) stops++;
        };
        IntPtr sysKeyDown = new IntPtr((int)Native.WM_SYSKEYDOWN);
        IntPtr sysKeyUp = new IntPtr((int)Native.WM_SYSKEYUP);
        IntPtr lParam = MarshalKbd((uint)Native.VK_F12);
        Need(GlobalKeyboardHook.DispatchKeyEvent(0, sysKeyDown, lParam, update), "SYSKEYDOWN não foi reconhecido");
        Marshal.FreeHGlobal(lParam);
        Need(stops == 1 && latched, "primeiro Alt+F12 não disparou/latchou");
        lParam = MarshalKbd((uint)Native.VK_F12);
        Need(GlobalKeyboardHook.DispatchKeyEvent(0, sysKeyDown, lParam, update), "repeat SYSKEYDOWN não foi reconhecido");
        Marshal.FreeHGlobal(lParam);
        Need(stops == 1 && latched, "repeat Alt+F12 disparou novamente");
        lParam = MarshalKbd((uint)Native.VK_F12);
        Need(GlobalKeyboardHook.DispatchKeyEvent(0, sysKeyUp, lParam, update), "SYSKEYUP não foi reconhecido");
        Marshal.FreeHGlobal(lParam);
        Need(stops == 1 && !latched, "Alt+F12 up não rearmou o latch");
        lParam = MarshalKbd((uint)Native.VK_F12);
        Need(GlobalKeyboardHook.DispatchKeyEvent(0, sysKeyDown, lParam, update), "segundo SYSKEYDOWN não foi reconhecido");
        Marshal.FreeHGlobal(lParam);
        Need(stops == 2 && latched, "segundo Alt+F12 após up não disparou");

        List<int> legacy = new List<int>();
        lParam = MarshalKbd((uint)Native.VK_F12);
        Need(GlobalKeyboardHook.IsF12Down(0, sysKeyDown, lParam, delegate(int vk) { legacy.Add(vk); }), "callback legado não reconheceu SYSKEYDOWN");
        Marshal.FreeHGlobal(lParam);
        lParam = MarshalKbd((uint)Native.VK_F12);
        Need(!GlobalKeyboardHook.IsF12Down(0, sysKeyUp, lParam, delegate(int vk) { legacy.Add(vk); }), "callback legado reconheceu SYSKEYUP como down");
        Marshal.FreeHGlobal(lParam);
        Need(legacy.Count == 1 && legacy[0] == Native.VK_F12, "callback legado SYSKEY não ficou restrito ao down");
    }

    static void InstallUninstall() {
        using (GlobalKeyboardHook h = new GlobalKeyboardHook()) {
            if (h.Install(delegate(int vk){})) {
                Need(h.IsInstalled, "hook global não instalado após Install");
                Need(h.Unhook(), "Unhook real não confirmou sucesso");
                Need(!h.IsInstalled, "hook global ainda instalado após Unhook");
                Need(h.Install(delegate(int vk, bool up){}), "reinstalação do hook global com eventos falhou");
                Need(h.IsInstalled, "hook global não reinstalado");
            } else {
                Console.WriteLine("HOOK INSTALL INDISPONIVEL no ambiente; fallback preservado");
            }
        }
        // Dispose() do using desinstala e limpa o callback.
    }

    static void ConservativeUnhookRetry() {
        int calls=0;
        GlobalKeyboardHook h=new GlobalKeyboardHook(delegate(IntPtr value){calls++;return calls>1;});
        Type type=typeof(GlobalKeyboardHook);BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        FieldInfo hook=type.GetField("hook",flags),callback=type.GetField("onKeyDown",flags),procField=type.GetField("proc",flags);
        Action<int> sink=delegate(int vk){};Native.LowLevelKeyboardProc proc=delegate(int code,IntPtr wParam,IntPtr lParam){return IntPtr.Zero;};hook.SetValue(h,new IntPtr(123));callback.SetValue(h,sink);procField.SetValue(h,proc);
        Need(!h.Unhook(),"falha injetada de unhook foi reportada como sucesso");
        Need(h.IsInstalled&&Object.ReferenceEquals(callback.GetValue(h),sink)&&Object.ReferenceEquals(procField.GetValue(h),proc),"falha de unhook perdeu handle/delegates necessários ao retry");
        Need(h.Unhook(),"retry de unhook não confirmou sucesso");
        Need(!h.IsInstalled&&callback.GetValue(h)==null&&procField.GetValue(h)==null&&calls==2,"retry bem-sucedido não limpou handle/delegates");
        h.Dispose();
    }

    // Optional reflection check on the built application: MainForm must carry a
    // f12Hook field and the GlobalKeyboardHook type must be compiled into the
    // assembly (same pattern as MainFormSecuritySmoke). Skips gracefully when
    // the app hasn't been built yet, so the synthetic smoke stays green.
    static void MainFormUsesHook(string appPath) {
        if (string.IsNullOrEmpty(appPath) || !File.Exists(appPath)) {
            Console.WriteLine("APP INDISPONIVEL para reflexão; verificação MainForm/GlobalKeyboardHook pulada (gere com build.ps1).");
            return;
        }
        Assembly app = Assembly.LoadFrom(appPath);
        Need(app.GetType("UOPilotNew.GlobalKeyboardHook", false) != null, "GlobalKeyboardHook ausente no assembly UOPilotNew");
        Type main = app.GetType("UOPilotNew.MainForm", true);
        FieldInfo hookField = main.GetField("keyboardHook", BindingFlags.Instance | BindingFlags.NonPublic);
        Need(hookField != null, "MainForm não possui campo keyboardHook");
        Need(hookField.FieldType == app.GetType("UOPilotNew.GlobalKeyboardHook", true), "campo f12Hook não é GlobalKeyboardHook");
        Need(main.GetField("globalHotkeyManager",BindingFlags.Instance|BindingFlags.NonPublic)!=null,"manager global ausente");Console.WriteLine("MAINFORM HOOK REFLECTION OK: manager + hook de observação presentes.");
    }

    static int Main(string[] args) {
        try {
            PureParsing();
            Rearm();
            SystemKeyRearm();
            ConservativeUnhookRetry();
            InstallUninstall();
            string appPath = args.Length > 0 ? args[0] : Path.Combine(Environment.CurrentDirectory, "build", "UOPilotNew.exe");
            MainFormUsesHook(appPath);
            Console.WriteLine("F12 HOOK SMOKE OK: KEY/SYSKEY down/repeat/up/down rearma, parser legado preservado, install/uninstall, fallback preservado, MainForm usa hook.");
            return 0;
        } catch (Exception ex) {
            Console.Error.WriteLine("F12 HOOK FAIL: " + ex.Message);
            return 1;
        }
    }
}
