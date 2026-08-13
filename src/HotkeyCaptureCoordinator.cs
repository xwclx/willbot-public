using System;
using System.Collections.Generic;

namespace UOPilotNew {
    public enum HotkeyCaptureState { Idle,Capturing }
    public enum HotkeyCaptureOrigin { Hotkeys,Tools }
    public delegate void HotkeyCaptureCommit(GlobalHotkeyAction action,GlobalHotkeyBinding binding,HotkeyCaptureOrigin origin);
    public sealed class HotkeyCaptureCoordinator : IDisposable {
        readonly HashSet<int> down=new HashSet<int>();HotkeyCaptureState state;GlobalHotkeyAction action;HotkeyCaptureOrigin origin;GlobalHotkeyModifiers modifiers,capturedModifiers;int primary;bool primaryReleased,disposed;
        public event Action StateChanged;public event HotkeyCaptureCommit CommitRequested;public event Action<GlobalHotkeyAction,string> Rejected;
        public HotkeyCaptureState State{get{return state;}}public bool IsCapturing{get{return state==HotkeyCaptureState.Capturing;}}public GlobalHotkeyAction Action{get{return action;}}public HotkeyCaptureOrigin Origin{get{return origin;}}public int PendingVirtualKey{get{return primary;}}public GlobalHotkeyModifiers PendingModifiers{get{return capturedModifiers;}}
        public void Begin(GlobalHotkeyAction value,HotkeyCaptureOrigin source){if(disposed)return;action=value;origin=source;primary=0;primaryReleased=false;capturedModifiers=GlobalHotkeyModifiers.None;state=HotkeyCaptureState.Capturing;RaiseState();}
        public void Cancel(){if(state==HotkeyCaptureState.Idle)return;state=HotkeyCaptureState.Idle;primary=0;primaryReleased=false;capturedModifiers=GlobalHotkeyModifiers.None;RaiseState();}
        public void HandlePhysicalKey(int vk,bool up,bool injected){if(disposed||injected)return;GlobalHotkeyModifiers bit=Modifier(vk);bool modifier=bit!=GlobalHotkeyModifiers.None;if(!up){if(down.Contains(vk))return;down.Add(vk);if(modifier){modifiers|=bit;return;}}else{down.Remove(vk);if(modifier){modifiers&=~bit;TryCommit();return;}}if(state!=HotkeyCaptureState.Capturing)return;if(!up&&vk==0x1B){Cancel();return;}if(modifier)return;if(!up){if(primary==0){primary=vk;capturedModifiers=modifiers;}return;}if(vk==primary){primaryReleased=true;TryCommit();}}
        // WinForms may deliver only the completed chord through ProcessCmdKey
        // (not reliable modifier down/up pairs). This path commits that local
        // snapshot atomically and is used only when the global hook is absent.
        public bool HandleLocalChord(int vk,GlobalHotkeyModifiers chordModifiers){
            if(disposed||state!=HotkeyCaptureState.Capturing)return false;
            if(vk==0x1B){Cancel();return true;}
            if(vk==0||Modifier(vk)!=GlobalHotkeyModifiers.None)return true;
            chordModifiers&=GlobalHotkeyModifiers.Alt|GlobalHotkeyModifiers.Ctrl|GlobalHotkeyModifiers.Shift|GlobalHotkeyModifiers.Win;
            GlobalHotkeyAction a=action;HotkeyCaptureOrigin o=origin;GlobalHotkeyBinding b=new GlobalHotkeyBinding{Enabled=true,VirtualKey=vk,Modifiers=chordModifiers};
            string rejectReason;
            if(!GlobalHotkeyManager.IsValidGlobalHotkeyBinding(b,out rejectReason)){state=HotkeyCaptureState.Idle;primary=0;primaryReleased=false;capturedModifiers=GlobalHotkeyModifiers.None;RaiseState();Action<GlobalHotkeyAction,string> rj=Rejected;if(rj!=null)rj(a,rejectReason);return true;}
            state=HotkeyCaptureState.Idle;primary=0;primaryReleased=false;capturedModifiers=GlobalHotkeyModifiers.None;RaiseState();HotkeyCaptureCommit h=CommitRequested;if(h!=null)h(a,b,o);return true;
        }
        void TryCommit(){if(state!=HotkeyCaptureState.Capturing||primary==0||!primaryReleased||(modifiers&capturedModifiers)!=0)return;GlobalHotkeyAction a=action;HotkeyCaptureOrigin o=origin;GlobalHotkeyBinding b=new GlobalHotkeyBinding{Enabled=true,VirtualKey=primary,Modifiers=capturedModifiers};string rejectReason;if(!GlobalHotkeyManager.IsValidGlobalHotkeyBinding(b,out rejectReason)){state=HotkeyCaptureState.Idle;primary=0;primaryReleased=false;capturedModifiers=GlobalHotkeyModifiers.None;RaiseState();Action<GlobalHotkeyAction,string> rj=Rejected;if(rj!=null)rj(a,rejectReason);return;}state=HotkeyCaptureState.Idle;primary=0;primaryReleased=false;capturedModifiers=GlobalHotkeyModifiers.None;RaiseState();HotkeyCaptureCommit h=CommitRequested;if(h!=null)h(a,b,o);}
        public bool ShouldSuppressRuntime(GlobalHotkeyAction value,GlobalHotkeyBinding binding){if(!IsCapturing||value==GlobalHotkeyAction.StopAll)return false;if(value==action)return true;return primary!=0&&binding!=null&&binding.Enabled&&binding.VirtualKey==primary&&binding.Modifiers==capturedModifiers;}
        static GlobalHotkeyModifiers Modifier(int vk){if(vk==0x10||vk==0xA0||vk==0xA1)return GlobalHotkeyModifiers.Shift;if(vk==0x11||vk==0xA2||vk==0xA3)return GlobalHotkeyModifiers.Ctrl;if(vk==0x12||vk==0xA4||vk==0xA5)return GlobalHotkeyModifiers.Alt;if(vk==0x5B||vk==0x5C)return GlobalHotkeyModifiers.Win;return GlobalHotkeyModifiers.None;}
        void RaiseState(){Action h=StateChanged;if(h!=null)h();}public void Dispose(){if(disposed)return;Cancel();disposed=true;down.Clear();}
    }
}
