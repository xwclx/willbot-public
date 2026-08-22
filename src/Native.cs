using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Drawing;

namespace UOPilotNew {
    static class Native {
        public const int WM_HOTKEY = 0x0312, MOD_NOREPEAT = 0x4000, VK_F12 = 0x7B, VK_LBUTTON=0x01, VK_RBUTTON=0x02;
        public const int WH_KEYBOARD_LL = 13, LLKHF_INJECTED=0x10;
        public const int WH_MOUSE_LL = 14;
        public const uint WM_MOUSEMOVE = 0x0200;
        public const uint WM_LBUTTONDOWN = 0x0201, WM_LBUTTONUP = 0x0202;
        public const uint WM_RBUTTONDOWN = 0x0204, WM_RBUTTONUP = 0x0205;
        public const uint MK_LBUTTON = 0x0001, MK_RBUTTON = 0x0002;
        public const uint LLMHF_INJECTED = 0x00000001;
        public const uint SW_RESTORE = 9, INPUT_MOUSE = 0, INPUT_KEYBOARD = 1, KEYEVENTF_KEYUP = 2, KEYEVENTF_EXTENDEDKEY = 0x0001, KEYEVENTF_SCANCODE = 0x0008;
        public const uint WM_KEYDOWN = 0x0100, WM_KEYUP = 0x0101, WM_SYSKEYDOWN = 0x0104, WM_SYSKEYUP = 0x0105;
        public const uint MOUSEEVENTF_MOVE=0x0001,MOUSEEVENTF_LEFTDOWN=0x0002,MOUSEEVENTF_LEFTUP=0x0004,MOUSEEVENTF_RIGHTDOWN=0x0008,MOUSEEVENTF_RIGHTUP=0x0010,MOUSEEVENTF_VIRTUALDESK=0x4000,MOUSEEVENTF_ABSOLUTE=0x8000;
        const int SM_XVIRTUALSCREEN=76,SM_YVIRTUALSCREEN=77,SM_CXVIRTUALSCREEN=78,SM_CYVIRTUALSCREEN=79;
        [DllImport("user32.dll", SetLastError=true)] public static extern bool RegisterHotKey(IntPtr hWnd, int id, int modifiers, int vk);
        [DllImport("user32.dll", SetLastError=true)] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT point);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll", SetLastError=true)] public static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll", SetLastError=true)] public static extern bool ShowWindow(IntPtr hWnd,int nCmdShow);
        [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint idAttach,uint idAttachTo,bool fAttach);
        [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
        [DllImport("user32.dll", SetLastError=true)] public static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] public static extern uint MapVirtualKey(uint uCode, uint uMapType);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr hWnd, out RECT rect);
        [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr hWnd, ref POINT point);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
        [DllImport("user32.dll", CharSet=CharSet.Auto)] public static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int max);
        public delegate bool EnumProc(IntPtr hwnd, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc callback, IntPtr extra);
        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        public delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll", SetLastError=true)] public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll", SetLastError=true)] public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll", SetLastError=true)] public static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string lpModuleName);
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] public struct INPUT { public uint type; public INPUTUNION U; }
        [StructLayout(LayoutKind.Explicit)] public struct INPUTUNION { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; [FieldOffset(0)] public HARDWAREINPUT hi; }
        [StructLayout(LayoutKind.Sequential)] public struct MOUSEINPUT { public int dx,dy; public uint mouseData,dwFlags,time; public IntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Sequential)] public struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Sequential)] public struct HARDWAREINPUT { public uint uMsg; public ushort wParamL,wParamH; }
        [StructLayout(LayoutKind.Sequential)] public struct KBDLLHOOKSTRUCT { public uint vkCode; public uint scanCode; public uint flags; public uint time; public IntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Sequential)] public struct MSLLHOOKSTRUCT { public POINT pt; public uint mouseData; public uint flags; public uint time; public IntPtr dwExtraInfo; }
        [DllImport("user32.dll",EntryPoint="SendInput",SetLastError=true)] static extern uint SendInputNative(uint count, INPUT[] input, int size);
        static readonly object sendInputGate=new object();static bool nativeMouseHeld;
        // Compatibility entry point used by the UI. It intentionally breaks
        // batches into confirmed single events and cleans potential partial
        // keyboard downs in reverse order.
        public static uint SendInput(uint count,INPUT[] input,int size){if(input==null||count==0)return 0;uint sent=0;System.Collections.Generic.List<ushort> keys=new System.Collections.Generic.List<ushort>();lock(sendInputGate){for(uint i=0;i<count&&i<input.Length;i++){INPUT one=input[i];uint flags=one.type==INPUT_MOUSE?one.U.mi.dwFlags:one.type==INPUT_KEYBOARD?one.U.ki.dwFlags:0;bool mouseUp=one.type==INPUT_MOUSE&&(flags&(MOUSEEVENTF_LEFTUP|MOUSEEVENTF_RIGHTUP))!=0;if(ShouldBlock(one.type,flags,nativeMouseHeld)){CleanupKeys(keys,size);return sent;}INPUT[] single=new INPUT[]{one};uint n=SendInputNative(1,single,size);if(n!=1){if(one.type==INPUT_MOUSE&&(flags&(MOUSEEVENTF_LEFTDOWN|MOUSEEVENTF_RIGHTDOWN))!=0){INPUT cleanup=new INPUT();cleanup.type=INPUT_MOUSE;cleanup.U.mi.dwFlags=(flags&MOUSEEVENTF_RIGHTDOWN)!=0?MOUSEEVENTF_RIGHTUP:MOUSEEVENTF_LEFTUP;SendInputNative(1,new INPUT[]{cleanup},size);}CleanupKeys(keys,size);return sent;}sent++;if(one.type==INPUT_MOUSE){if((flags&(MOUSEEVENTF_LEFTDOWN|MOUSEEVENTF_RIGHTDOWN))!=0)nativeMouseHeld=true;if(mouseUp)nativeMouseHeld=false;}else if(one.type==INPUT_KEYBOARD){if((flags&KEYEVENTF_KEYUP)==0)keys.Add(one.U.ki.wVk);else for(int k=keys.Count-1;k>=0;k--)if(keys[k]==one.U.ki.wVk){keys.RemoveAt(k);break;}}}return sent;}}
        // Pure, testable guard for the SendInput wrapper. It deliberately permits
        // MOUSEEVENTF_MOVE while a synthetic mouse button is held: that is the
        // drag use case (move with the button down). A fresh DOWN while held is
        // still blocked (no duplicate down) and keyboard input stays blocked
        // until the hold is released.
        internal static bool ShouldBlock(uint type,uint flags,bool mouseHeld){
            if(!mouseHeld)return false;
            if(type==INPUT_MOUSE){
                if((flags&(MOUSEEVENTF_LEFTDOWN|MOUSEEVENTF_RIGHTDOWN))!=0)return true; // DOWN prevails over MOVE in the same event
                if((flags&(MOUSEEVENTF_LEFTUP|MOUSEEVENTF_RIGHTUP))!=0)return false;     // UP always allowed: clears the hold
                if((flags&MOUSEEVENTF_MOVE)!=0)return false;                             // MOVE with button held = drag
                return true;                                                             // unrecognized mouse event while held: conservative
            }
            return true;                                                                 // keyboard (or unknown type) while mouse held
        }
        static void CleanupKeys(System.Collections.Generic.List<ushort> keys,int size){for(int i=keys.Count-1;i>=0;i--){INPUT up=new INPUT();up.type=INPUT_KEYBOARD;up.U.ki.wVk=keys[i];up.U.ki.dwFlags=KEYEVENTF_KEYUP;SendInputNative(1,new INPUT[]{up},size);}keys.Clear();}
        [DllImport("user32.dll")] public static extern int GetSystemMetrics(int index);
        public static string Title(IntPtr h) { StringBuilder b=new StringBuilder(512); GetWindowText(h,b,b.Capacity); return b.ToString(); }
        public static bool Client(IntPtr h, out Rectangle r) { r=Rectangle.Empty; RECT cr; if(!GetClientRect(h,out cr)) return false; POINT p=new POINT(); if(!ClientToScreen(h,ref p)) return false; r=new Rectangle(p.X,p.Y,cr.Right-cr.Left,cr.Bottom-cr.Top); return r.Width>0 && r.Height>0; }
        // Deliberately separate calls: after a possibly-partial down every
        // failure path performs an up cleanup instead of trusting batch count.
        public static bool MouseClick(Point screen,bool right,out int win32Error){
            win32Error=0;if((GetAsyncKeyState(right?VK_RBUTTON:VK_LBUTTON)&0x8000)!=0){win32Error=170;return false;}if(!MouseMove(screen,out win32Error))return false;bool down=MouseButtonDown(right,out win32Error);if(!down){int cleanup;for(int i=0;i<3;i++)if(MouseButtonUp(right,out cleanup))break;return false;}if(MouseButtonUp(right,out win32Error))return true;int last=win32Error;for(int i=0;i<4;i++){System.Threading.Thread.Sleep(10);if(MouseButtonUp(right,out win32Error))return false;last=win32Error;}win32Error=last;return false;
        }
        static bool SendMouse(uint flags,int dx,int dy,out int win32Error){
            INPUT[] input=new INPUT[1];input[0].type=INPUT_MOUSE;input[0].U.mi.dx=dx;input[0].U.mi.dy=dy;input[0].U.mi.dwFlags=flags;
            uint sent=SendInput(1,input,Marshal.SizeOf(typeof(INPUT)));win32Error=sent==1?0:Marshal.GetLastWin32Error();if(sent!=1&&win32Error==0)win32Error=31;return sent==1;
        }
        public static bool MouseMove(Point screen,out int win32Error){
            int left=GetSystemMetrics(SM_XVIRTUALSCREEN),top=GetSystemMetrics(SM_YVIRTUALSCREEN),width=GetSystemMetrics(SM_CXVIRTUALSCREEN),height=GetSystemMetrics(SM_CYVIRTUALSCREEN);
            if(width<=1||height<=1||screen.X<left||screen.X>=left+width||screen.Y<top||screen.Y>=top+height){win32Error=87;return false;}
            int nx=(int)(((long)(screen.X-left)*65535L)/(width-1)),ny=(int)(((long)(screen.Y-top)*65535L)/(height-1));
            return SendMouse(MOUSEEVENTF_MOVE|MOUSEEVENTF_ABSOLUTE|MOUSEEVENTF_VIRTUALDESK,nx,ny,out win32Error);
        }
        public static bool MouseLeftDown(out int win32Error){return SendMouse(MOUSEEVENTF_LEFTDOWN,0,0,out win32Error);}
        public static bool MouseLeftUp(out int win32Error){return SendMouse(MOUSEEVENTF_LEFTUP,0,0,out win32Error);}
        public static bool MouseButtonDown(bool right,out int win32Error){return SendMouse(right?MOUSEEVENTF_RIGHTDOWN:MOUSEEVENTF_LEFTDOWN,0,0,out win32Error);}
        public static bool MouseButtonUp(bool right,out int win32Error){return SendMouse(right?MOUSEEVENTF_RIGHTUP:MOUSEEVENTF_LEFTUP,0,0,out win32Error);}
        public static bool Keyboard(ushort key,bool up,out int win32Error){INPUT[] input=new INPUT[1];input[0].type=INPUT_KEYBOARD;input[0].U.ki.wVk=key;input[0].U.ki.wScan=(ushort)(MapVirtualKey(key,0)&0xFF);uint flags=KEYEVENTF_SCANCODE;if(IsExtendedKey(key))flags|=KEYEVENTF_EXTENDEDKEY;if(up)flags|=KEYEVENTF_KEYUP;input[0].U.ki.dwFlags=flags;uint sent=SendInput(1,input,Marshal.SizeOf(typeof(INPUT)));win32Error=sent==1?0:Marshal.GetLastWin32Error();if(sent!=1&&win32Error==0)win32Error=31;return sent==1;}
        // Keys that live on the extended keyboard: the second byte of the scan
        // code is injected via the extended-key flag (bit 24) in WM_KEYDOWN/UP.
        public static bool IsExtendedKey(ushort vk){
            switch(vk){
                case 0x25:case 0x26:case 0x27:case 0x28: // Left/Up/Right/Down
                case 0x2D:case 0x2E:                      // Insert/Delete
                case 0x24:case 0x23:                      // Home/End
                case 0x21:case 0x22:                      // PageUp/PageDown
                    return true;
                default:
                    return false;
            }
        }
        // Posts a single WM_KEYDOWN/WM_KEYUP directly to a window. Unlike
        // SendInput this works while the target window is minimized/background
        // (the same idea as the UOPilot 'post' command). lParam layout:
        //   bits  0-15  repeat count (1)
        //   bits 16-23  hardware scan code (MapVirtualKey MAPVK_VK_TO_VSC)
        //   bit  24     extended key flag (0x01000000)
        //   bit  30     previous key state (1 = key was down; set on key-up)
        //   bit  31     transition state (1 = key-up, 0 = key-down)
        public static bool PostKey(IntPtr hwnd,ushort vk,bool up,out int win32Error){
            win32Error=0;
            if(hwnd==IntPtr.Zero){win32Error=1400;return false;}
            int scanCode=(int)(MapVirtualKey(vk,0)&0xFF);
            uint lParam=1u|((uint)scanCode<<16);
            if(IsExtendedKey(vk))lParam|=0x01000000;
            if(up)lParam|=0xC0000000;
            bool ok=PostMessage(hwnd,up?WM_KEYUP:WM_KEYDOWN,(IntPtr)vk,(IntPtr)lParam);
            if(!ok){win32Error=Marshal.GetLastWin32Error();if(win32Error==0)win32Error=5;return false;}
            return true;
        }
        public static bool IsOnVirtualDesktop(Point p){int x=GetSystemMetrics(SM_XVIRTUALSCREEN),y=GetSystemMetrics(SM_YVIRTUALSCREEN),w=GetSystemMetrics(SM_CXVIRTUALSCREEN),h=GetSystemMetrics(SM_CYVIRTUALSCREEN);return w>0&&h>0&&p.X>=x&&p.X<x+w&&p.Y>=y&&p.Y<y+h;}
        // Cursor virtual (PostMessage): envia WM_MOUSEMOVE + clique direto à
        // janela sem mover o cursor real e sem exigir foco (funciona em
        // background). lParam carrega coordenadas CLIENTE; a entrada screen é
        // convertida via o retângulo cliente atual. Há um pequeno hold entre
        // DOWN e UP para o cliente enxergar um clique real.
        public static bool PostMouseClick(IntPtr hwnd,Point screen,bool right,out int win32Error){
            win32Error=0;
            if(hwnd==IntPtr.Zero){win32Error=1400;return false;}
            Rectangle client;
            if(!Client(hwnd,out client)){win32Error=1400;return false;}
            int x=screen.X-client.Left,y=screen.Y-client.Top;
            if(x<0||y<0){win32Error=1419;return false;}
            IntPtr lParam=(IntPtr)((y<<16)|(x&0xFFFF));
            uint down=right?WM_RBUTTONDOWN:WM_LBUTTONDOWN,up=right?WM_RBUTTONUP:WM_LBUTTONUP;
            uint mk=right?MK_RBUTTON:MK_LBUTTON;
            if(!PostMessage(hwnd,WM_MOUSEMOVE,IntPtr.Zero,lParam)){win32Error=Marshal.GetLastWin32Error();if(win32Error==0)win32Error=5;return false;}
            if(!PostMessage(hwnd,down,(IntPtr)mk,lParam)){win32Error=Marshal.GetLastWin32Error();if(win32Error==0)win32Error=5;return false;}
            System.Threading.Thread.Sleep(30);
            if(!PostMessage(hwnd,up,IntPtr.Zero,lParam)){win32Error=Marshal.GetLastWin32Error();if(win32Error==0)win32Error=5;return false;}
            return true;
        }
        // Sends a full Ctrl+L chord directly to a window via PostMessage
        // (WM_KEYDOWN/WM_KEYUP). This is the classic UOPilot "post" approach:
        // unlike SendInput it works even when the target window is in the
        // background or minimized, and it never depends on the Windows
        // foreground lock. lParam uses the correct scan code and extended-key
        // bit, so the game client receives a realistic key event.
        public static bool PostKeyChord(IntPtr hwnd,ushort key,bool control,bool alt,bool shift,out int win32Error){
            win32Error=0;
            ushort[] keys={0x11,0x12,0x10,key};
            bool[] use={control,alt,shift,true};
            for(int i=0;i<keys.Length;i++){
                if(!use[i])continue;
                if(!PostKey(hwnd,keys[i],false,out win32Error))return false;
                System.Threading.Thread.Sleep(30);
            }
            for(int i=keys.Length-1;i>=0;i--){
                if(!use[i])continue;
                if(!PostKey(hwnd,keys[i],true,out win32Error))return false;
                System.Threading.Thread.Sleep(30);
            }
            return true;
        }
        // Brings a window to the foreground even when this process is in the
        // background, using the classic AttachThreadInput workaround for the
        // Windows foreground lock.
        public static bool ForceForeground(IntPtr hwnd){
            if(hwnd==IntPtr.Zero)return false;
            if(IsIconic(hwnd))ShowWindow(hwnd,(int)SW_RESTORE);
            uint targetThread;GetWindowThreadProcessId(hwnd,out targetThread);
            uint currentThread=GetCurrentThreadId();
            bool attached=AttachThreadInput(currentThread,targetThread,true);
            bool ok=SetForegroundWindow(hwnd);BringWindowToTop(hwnd);
            if(attached)AttachThreadInput(currentThread,targetThread,false);
            return ok||GetForegroundWindow()==hwnd;
        }
    }
    // Global low-level keyboard hook (WH_KEYBOARD_LL). Installed on the calling
    // thread (dwThreadId=0), so the process needs a running message pump for the
    // hook proc to fire. The proc delegate is kept in a field so the GC never
    // collects the unmanaged callback while the hook is installed. The hook is
    // intentionally transparent: it never swallows keys and every message is
    // forwarded through CallNextHookEx.
    public sealed class GlobalKeyboardHook : IDisposable {
        public delegate bool HookUninstaller(IntPtr value);
        Native.LowLevelKeyboardProc proc;
        IntPtr hook = IntPtr.Zero;
        Action<int> onKeyDown;
        public Action<int,bool,bool> BeforeDetailedKeyEvent {get;set;}
        Action<int,bool> onKeyEvent;Action<int,bool,bool> onDetailedKeyEvent;
        readonly HookUninstaller uninstaller;
        public GlobalKeyboardHook():this(delegate(IntPtr value){return Native.UnhookWindowsHookEx(value);}){}
        public GlobalKeyboardHook(HookUninstaller uninstaller){if(uninstaller==null)throw new ArgumentNullException("uninstaller");this.uninstaller=uninstaller;}
        public bool IsInstalled { get { return hook != IntPtr.Zero; } }
        public bool Install(Action<int> callback) {
            if (hook != IntPtr.Zero) return true;
            onKeyDown = callback;
            onKeyEvent = null;
            return InstallCore();
        }
        public bool Install(Action<int,bool> callback) {
            if (hook != IntPtr.Zero) return true;
            onKeyDown = null;
            onKeyEvent = callback;
            return InstallCore();
        }
        public bool Install(Action<int,bool,bool> callback){if(hook!=IntPtr.Zero)return true;onKeyDown=null;onKeyEvent=null;onDetailedKeyEvent=callback;return InstallCore();}
        bool InstallCore() {
            proc = HookProc;
            hook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, proc, Native.GetModuleHandle(null), 0);
            return hook != IntPtr.Zero;
        }
        IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam) {
            int message = wParam.ToInt32();
            bool down = IsDownMessage(message), up = IsUpMessage(message);
            if (nCode >= 0 && (down || up)) {
                try {
                    Native.KBDLLHOOKSTRUCT data = (Native.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.KBDLLHOOKSTRUCT));
                    bool injected=(data.flags&Native.LLKHF_INJECTED)!=0;if(BeforeDetailedKeyEvent!=null)BeforeDetailedKeyEvent((int)data.vkCode,up,injected);if(onDetailedKeyEvent!=null)onDetailedKeyEvent((int)data.vkCode,up,injected);
                    if (onKeyEvent != null) onKeyEvent((int)data.vkCode, up);
                    if (down && onKeyDown != null) onKeyDown((int)data.vkCode);
                } catch (Exception) {
                    // Never let an exception escape into the native hook chain.
                }
            }
            return Native.CallNextHookEx(hook, nCode, wParam, lParam);
        }
        // Pure, testable parser for a low-level keyboard message. Returns true
        // when the message is a key-down with a parsesable KBDLLHOOKSTRUCT and
        // hands the virtual key code to sink. Used by HookProc at runtime and by
        // the F12HookSmoke test to verify recognition without a real hook.
        public static bool IsF12Down(int nCode, IntPtr wParam, IntPtr lParam, Action<int> sink) {
            if (nCode < 0 || !IsDownMessage(wParam.ToInt32())) return false;
            Native.KBDLLHOOKSTRUCT data = (Native.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.KBDLLHOOKSTRUCT));
            if (sink != null) sink((int)data.vkCode);
            return true;
        }
        // Pure parser used by smoke tests and by consumers that need key-up.
        public static bool DispatchKeyEvent(int nCode, IntPtr wParam, IntPtr lParam, Action<int,bool> sink) {
            int message = wParam.ToInt32();
            bool down = IsDownMessage(message), up = IsUpMessage(message);
            if (nCode < 0 || (!down && !up)) return false;
            Native.KBDLLHOOKSTRUCT data = (Native.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.KBDLLHOOKSTRUCT));
            if (sink != null) sink((int)data.vkCode, up);
            return true;
        }
        static bool IsDownMessage(int message) { return message == Native.WM_KEYDOWN || message == Native.WM_SYSKEYDOWN; }
        static bool IsUpMessage(int message) { return message == Native.WM_KEYUP || message == Native.WM_SYSKEYUP; }
        // Returns true only for the first F12 down after an F12 up.
        public static bool UpdateF12Latch(int virtualKey, bool up, ref bool latched) {
            if (virtualKey != Native.VK_F12) return false;
            if (up) { latched = false; return false; }
            if (latched) return false;
            latched = true;
            return true;
        }
        public bool Unhook() {
            if (hook == IntPtr.Zero) { onKeyDown = null; onKeyEvent = null;onDetailedKeyEvent=null; proc = null; return true; }
            bool removed;
            try { removed = uninstaller(hook); } catch { return false; }
            if (!removed) return false;
            hook = IntPtr.Zero;
            onKeyDown = null;
            onKeyEvent = null;
            onDetailedKeyEvent=null;
            proc = null;
            return true;
        }
        public void Dispose() {
            Unhook();
        }
    }

    // Precisão do timer (winmm). O Windows, por padrão, tem resolução de
    // timer de ~15,6 ms. Por isso Thread.Sleep(n)/WaitOne(n) com n pequeno
    // (ex.: 1-30 ms) não respeitam o valor configurado. timeBeginPeriod(1)
    // aumenta a resolução do timer do sistema para 1 ms, fazendo o Sleep
    // respeitar o ms que o usuário configurou (ex.: Push Loot/General/Eat
    // Food). timeEndPeriod(1) restaura ao fechar. Usa contagem de referências
    // para ativar/desativar de forma segura mesmo com múltiplas chamadas.
    static class TimerPrecision {
        [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint uMilliseconds);
        [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint uMilliseconds);
        static readonly object gate = new object();
        static int depth;

        public static void Enable() {
            lock (gate) {
                if (depth == 0) timeBeginPeriod(1);
                depth++;
            }
        }
        public static void Disable() {
            lock (gate) {
                if (depth <= 0) return;
                depth--;
                if (depth == 0) timeEndPeriod(1);
            }
        }
    }
}
