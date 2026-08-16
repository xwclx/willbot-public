using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace UOPilotNew {
    public enum GlobalHotkeyAction { StopAll,PauseExceptHeal,PushLoot,AimLock }
    public enum GlobalHotkeyStatus { Registered,Disabled,Conflict,InternalConflict,Blocked,Fault }
    public delegate bool GlobalHotkeyBindingValidator(GlobalHotkeyAction action,GlobalHotkeyBinding binding,out string error);
    public interface IGlobalHotkeyPlatform {bool Register(IntPtr hwnd,int id,int modifiers,int key);bool Unregister(IntPtr hwnd,int id);int LastError{get;}}
    public sealed class NativeGlobalHotkeyPlatform:IGlobalHotkeyPlatform {public bool Register(IntPtr h,int id,int m,int k){return Native.RegisterHotKey(h,id,m,k);}public bool Unregister(IntPtr h,int id){return Native.UnregisterHotKey(h,id);}public int LastError{get{return Marshal.GetLastWin32Error();}}}

    public static class GlobalHotkeyConflict {
        public static bool SameChord(int virtualKey,GlobalHotkeyModifiers modifiers,GlobalHotkeyBinding binding){return binding!=null&&binding.Enabled&&binding.VirtualKey==virtualKey&&binding.Modifiers==modifiers;}
        public static bool Conflicts(int virtualKey,GlobalHotkeyModifiers modifiers,IEnumerable<GlobalHotkeyBinding> bindings){if(bindings==null)return false;foreach(GlobalHotkeyBinding b in bindings)if(SameChord(virtualKey,modifiers,b))return true;return false;}
        public static bool ConflictsWithHeal(int packedKey,GlobalHotkeyBinding binding){System.Windows.Forms.Keys k=(System.Windows.Forms.Keys)packedKey;GlobalHotkeyModifiers m=GlobalHotkeyModifiers.None;if((k&System.Windows.Forms.Keys.Control)!=0)m|=GlobalHotkeyModifiers.Ctrl;if((k&System.Windows.Forms.Keys.Alt)!=0)m|=GlobalHotkeyModifiers.Alt;if((k&System.Windows.Forms.Keys.Shift)!=0)m|=GlobalHotkeyModifiers.Shift;return SameChord((int)(k&System.Windows.Forms.Keys.KeyCode),m,binding);}
    }

    public sealed class GlobalHotkeyManager:IDisposable {
        sealed class Registration {public IntPtr Handle;public int Id;public Registration(IntPtr h,int id){Handle=h;Id=id;}}
        sealed class Entry {public GlobalHotkeyBinding Binding=new GlobalHotkeyBinding();public GlobalHotkeyBinding PendingRollback;public GlobalHotkeyStatus Status=GlobalHotkeyStatus.Disabled;public Registration Active;public bool Latched;public readonly List<Registration> Extras=new List<Registration>();}
        static readonly GlobalHotkeyAction[] Actions={GlobalHotkeyAction.StopAll,GlobalHotkeyAction.PauseExceptHeal,GlobalHotkeyAction.PushLoot,GlobalHotkeyAction.AimLock};
        readonly IGlobalHotkeyPlatform platform;readonly Dictionary<GlobalHotkeyAction,Entry> entries=new Dictionary<GlobalHotkeyAction,Entry>();IntPtr hwnd;int nextId=9100;bool disposed,cleanupBlocked;GlobalHotkeyBindingValidator validator;
        public event Action<GlobalHotkeyAction> Triggered;public Func<GlobalHotkeyAction,bool> TriggerFilter{get;set;}
        public GlobalHotkeyManager():this(new NativeGlobalHotkeyPlatform()){}
        public GlobalHotkeyManager(IGlobalHotkeyPlatform platform){if(platform==null)throw new ArgumentNullException("platform");this.platform=platform;for(int i=0;i<Actions.Length;i++)entries[Actions[i]]=new Entry();}
        public GlobalHotkeyBindingValidator Validator{get{return validator;}set{validator=value;}}
        public bool CleanupPending{get{return cleanupBlocked;}}public IntPtr ReceiverHandle{get{return hwnd;}}public int TrackedRegistrationCount{get{int n=0;foreach(Entry e in entries.Values)n+=(e.Active==null?0:1)+e.Extras.Count;return n;}}
        static int NativeModifiers(GlobalHotkeyModifiers m){int n=Native.MOD_NOREPEAT;if((m&GlobalHotkeyModifiers.Alt)!=0)n|=1;if((m&GlobalHotkeyModifiers.Ctrl)!=0)n|=2;if((m&GlobalHotkeyModifiers.Shift)!=0)n|=4;if((m&GlobalHotkeyModifiers.Win)!=0)n|=8;return n;}
        // Segurança: hotkeys globais NUNCA podem capturar teclas de digitação sem
        // modificador (letras, números e espaço). RegisterHotKey sem modificador
        // rouba a tecla do sistema inteiro — o usuário deixa de digitar a tecla.
        // F-keys e teclas especiais continuam permitidas sem modificador.
        public static bool IsDangerousUnmodified(int vk){return (vk>=0x30&&vk<=0x39)||(vk>=0x41&&vk<=0x5A)||vk==0x20;}
        public static bool IsDangerousUnmodifiedChord(int vk,GlobalHotkeyModifiers modifiers){return modifiers==GlobalHotkeyModifiers.None&&IsDangerousUnmodified(vk);}
        public static string DangerousUnmodifiedReason{get{return "Tecla sem modificador captura o sistema — use Ctrl/Alt/Shift/Win + tecla";}}
        public static bool IsValidGlobalHotkeyBinding(GlobalHotkeyBinding b,out string reason){reason="";if(b==null||!b.Enabled)return true;if(IsDangerousUnmodifiedChord(b.VirtualKey,b.Modifiers)){reason=DangerousUnmodifiedReason;return false;}return true;}
        public GlobalHotkeyBinding Binding(GlobalHotkeyAction a){return entries[a].Binding.Copy();}public GlobalHotkeyStatus Status(GlobalHotkeyAction a){return entries[a].Status;}
        public bool LoadBindingWithoutRegister(GlobalHotkeyAction action,GlobalHotkeyBinding value,out string error){
            error="";if(disposed){error="manager encerrado";return false;}if(cleanupBlocked){error="cleanup de hotkey pendente";return false;}Entry e=entries[action];if(e.Active!=null||e.Extras.Count!=0){error="binding só pode ser carregado antes do registro";return false;}            GlobalHotkeyBinding b=value==null?new GlobalHotkeyBinding():value.Copy();b.Normalize();e.Binding=b;string safetyReason;bool safe=IsValidGlobalHotkeyBinding(b,out safetyReason);e.Status=b.Enabled?(safe?GlobalHotkeyStatus.Fault:GlobalHotkeyStatus.Blocked):GlobalHotkeyStatus.Disabled;e.Latched=false;return true;
        }
        public bool Apply(GlobalHotkeyAction action,GlobalHotkeyBinding value,out string error){
            error="";if(disposed){error="manager encerrado";return false;}if(cleanupBlocked){error="cleanup de hotkey pendente; execute CleanupPendingRegistrations antes de alterar";return false;}            GlobalHotkeyBinding b=value==null?new GlobalHotkeyBinding():value.Copy();b.Normalize();if(!b.Enabled)return DisablePreserving(action,b,out error);
            string safetyReason;
            if(!IsValidGlobalHotkeyBinding(b,out safetyReason)){error=safetyReason;return false;}
            if(validator!=null&&!validator(action,b,out error))return false;Entry e=entries[action];if(Same(e.Binding,b)&&e.Active!=null){e.Status=GlobalHotkeyStatus.Registered;return true;}if(hwnd==IntPtr.Zero){error="handle indisponível";return false;}
            int candidate=++nextId;if(!platform.Register(hwnd,candidate,NativeModifiers(b.Modifiers),b.VirtualKey)){int code=platform.LastError;error=(code==1409?"em uso":"falha ao registrar")+" (erro "+code+")";return false;}
            Registration proposed=new Registration(hwnd,candidate),old=e.Active;
            if(old!=null&&!platform.Unregister(old.Handle,old.Id)){int removeCode=platform.LastError;if(platform.Unregister(proposed.Handle,proposed.Id)){error="falha ao remover registro anterior (erro "+removeCode+"); candidato revertido";return false;}int rollbackCode=platform.LastError;e.Extras.Add(proposed);e.Status=GlobalHotkeyStatus.Fault;cleanupBlocked=true;error="falha ao remover registro anterior (erro "+removeCode+") e rollback do candidato (erro "+rollbackCode+"); ambos rastreados";return false;}
            e.Active=proposed;e.Binding=b;e.Status=GlobalHotkeyStatus.Registered;e.Latched=false;return true;
        }
        public bool RollbackAfterPersistenceFailure(GlobalHotkeyAction action,GlobalHotkeyBinding previous,out string error){
            GlobalHotkeyBinding target=previous==null?new GlobalHotkeyBinding():previous.Copy();
            if(Apply(action,target,out error)){entries[action].PendingRollback=null;return true;}
            Entry e=entries[action];e.PendingRollback=target;e.Status=GlobalHotkeyStatus.Fault;cleanupBlocked=true;error="rollback runtime pendente: "+error;return false;
        }
        public bool Disable(GlobalHotkeyAction action,out string error){Entry e=entries[action];GlobalHotkeyBinding preserved=e.Binding.Copy();preserved.Enabled=false;return DisablePreserving(action,preserved,out error);}
        bool DisablePreserving(GlobalHotkeyAction action,GlobalHotkeyBinding binding,out string error){error="";if(disposed){error="manager encerrado";return false;}if(cleanupBlocked){error="cleanup de hotkey pendente";return false;}Entry e=entries[action];if(e.Active!=null&&!platform.Unregister(e.Active.Handle,e.Active.Id)){int code=platform.LastError;error="falha ao remover hotkey (erro "+code+")";return false;}e.Active=null;e.Binding=binding==null?new GlobalHotkeyBinding():binding.Copy();e.Binding.Enabled=false;e.Status=GlobalHotkeyStatus.Disabled;e.Latched=false;return true;}
        public bool ReRegisterAll(IntPtr newHandle,out string error){return ReRegisterAll(newHandle,false,out error);}
        public bool ReRegisterAll(IntPtr newHandle,bool oldHandleDestroyed,out string error){
            error="";if(disposed){error="manager encerrado";return false;}if(cleanupBlocked){error="cleanup de hotkey pendente";return false;}
            if(oldHandleDestroyed){foreach(Entry e in entries.Values){e.Active=null;e.Extras.Clear();e.Status=e.Binding.Enabled?GlobalHotkeyStatus.Fault:GlobalHotkeyStatus.Disabled;}hwnd=IntPtr.Zero;if(newHandle==IntPtr.Zero){error="handle antigo destruído; aguardando novo handle";return true;}}
            if(newHandle==IntPtr.Zero){error="novo handle indisponível";return false;}
            // A associação ao receptor é independente do resultado de cada binding.
            // Assim uma colisão não torna as demais ações impossíveis de editar/aplicar.
            hwnd=newHandle;bool allOk=true;
            for(int i=0;i<Actions.Length;i++){
                GlobalHotkeyAction action=Actions[i];Entry e=entries[action];
                if(!e.Binding.Enabled){e.Status=GlobalHotkeyStatus.Disabled;continue;}
                string safetyReason;
                if(!IsValidGlobalHotkeyBinding(e.Binding,out safetyReason)){allOk=false;e.Status=GlobalHotkeyStatus.Blocked;AppendError(ref error,action+": "+safetyReason);if(e.Active!=null&&e.Active.Handle==newHandle){if(!platform.Unregister(e.Active.Handle,e.Active.Id)){cleanupBlocked=true;e.Status=GlobalHotkeyStatus.Fault;AppendError(ref error,action+": falha ao remover registro bloqueado (erro "+platform.LastError+")");}else e.Active=null;}continue;}
                string validationError;
                if(validator!=null&&!validator(action,e.Binding,out validationError)){
                    allOk=false;e.Status=GlobalHotkeyStatus.InternalConflict;AppendError(ref error,action+": conflito interno — "+validationError);
                    if(e.Active!=null&&e.Active.Handle==newHandle){if(!platform.Unregister(e.Active.Handle,e.Active.Id)){cleanupBlocked=true;e.Status=GlobalHotkeyStatus.Fault;AppendError(ref error,action+": falha ao remover registro conflitante (erro "+platform.LastError+")");}else e.Active=null;}
                    continue;
                }
                // Revalidação no mesmo HWND não cria um segundo registro.
                if(e.Active!=null&&e.Active.Handle==newHandle){e.Status=GlobalHotkeyStatus.Registered;continue;}
                int id=++nextId;
                if(!platform.Register(newHandle,id,NativeModifiers(e.Binding.Modifiers),e.Binding.VirtualKey)){
                    int code=platform.LastError;allOk=false;e.Status=code==1409?GlobalHotkeyStatus.Conflict:GlobalHotkeyStatus.Fault;AppendError(ref error,action+": "+(code==1409?"em uso":"falha")+" (erro "+code+")");continue;
                }
                Registration old=e.Active;e.Active=new Registration(newHandle,id);e.Status=GlobalHotkeyStatus.Registered;e.Latched=false;
                if(old!=null&&!oldHandleDestroyed&&!platform.Unregister(old.Handle,old.Id)){allOk=false;cleanupBlocked=true;e.Extras.Add(old);e.Status=GlobalHotkeyStatus.Fault;AppendError(ref error,action+": registro antigo não removido (erro "+platform.LastError+")");}
            }
            return allOk&&!cleanupBlocked;
        }
        static void AppendError(ref string error,string value){if(error.Length>0)error+="; ";error+=value;}
        void TrackExtra(Registration r){foreach(Entry e in entries.Values){e.Extras.Add(r);return;}}
        void MarkFaults(){foreach(Entry e in entries.Values)if(e.Binding.Enabled)e.Status=GlobalHotkeyStatus.Fault;}
        public bool CleanupPendingRegistrations(out string error){error="";bool ok=true;foreach(Entry e in entries.Values)for(int i=e.Extras.Count-1;i>=0;i--){Registration r=e.Extras[i];if(platform.Unregister(r.Handle,r.Id))e.Extras.RemoveAt(i);else{int code=platform.LastError;ok=false;if(error.Length>0)error+="; ";error+="id "+r.Id+" erro "+code;}}if(!ok){cleanupBlocked=true;return false;}cleanupBlocked=false;for(int n=0;n<Actions.Length;n++){Entry e=entries[Actions[n]];if(e.PendingRollback==null)continue;GlobalHotkeyBinding target=e.PendingRollback.Copy();string rollbackError;if(!Apply(Actions[n],target,out rollbackError)){e.Status=GlobalHotkeyStatus.Fault;cleanupBlocked=true;ok=false;if(error.Length>0)error+="; ";error+=Actions[n]+" "+rollbackError;}else e.PendingRollback=null;}if(ok)foreach(Entry e in entries.Values)e.Status=e.Active!=null?GlobalHotkeyStatus.Registered:GlobalHotkeyStatus.Disabled;return ok;}
        public bool TryGetAction(int id,out GlobalHotkeyAction action){foreach(KeyValuePair<GlobalHotkeyAction,Entry> p in entries)if(p.Value.Active!=null&&p.Value.Active.Id==id){action=p.Key;return true;}action=GlobalHotkeyAction.StopAll;return false;}
        public bool HandleAction(GlobalHotkeyAction action){if(!entries.ContainsKey(action))return false;Raise(action);return true;}
        public bool HandleHotkey(int id){GlobalHotkeyAction action;if(!TryGetAction(id,out action))return false;return HandleAction(action);}
        public bool ObserveKey(int vk,bool up,GlobalHotkeyModifiers physicalModifiers,bool injected){if(injected)return false;bool fired=false;foreach(KeyValuePair<GlobalHotkeyAction,Entry> p in entries){Entry e=p.Value;bool stopAll=p.Key==GlobalHotkeyAction.StopAll;if(!e.Binding.Enabled||e.Active!=null||e.Status==GlobalHotkeyStatus.Blocked||(!stopAll&&e.Status==GlobalHotkeyStatus.Conflict)||e.Status==GlobalHotkeyStatus.InternalConflict)continue;if(vk!=e.Binding.VirtualKey)continue;if(up){e.Latched=false;continue;}if(e.Latched||physicalModifiers!=e.Binding.Modifiers)continue;e.Latched=true;Raise(p.Key);fired=true;}return fired;}
        void Raise(GlobalHotkeyAction action){Func<GlobalHotkeyAction,bool> filter=TriggerFilter;if(filter!=null&&!filter(action))return;Action<GlobalHotkeyAction> h=Triggered;if(h!=null)try{h(action);}catch{}}
        static bool Same(GlobalHotkeyBinding a,GlobalHotkeyBinding b){return a.Enabled==b.Enabled&&a.VirtualKey==b.VirtualKey&&a.Modifiers==b.Modifiers;}
        public static string Format(GlobalHotkeyBinding b){if(b==null||b.VirtualKey==0)return "Sem hotkey";string s="";if((b.Modifiers&GlobalHotkeyModifiers.Ctrl)!=0)s+="Ctrl+";if((b.Modifiers&GlobalHotkeyModifiers.Alt)!=0)s+="Alt+";if((b.Modifiers&GlobalHotkeyModifiers.Shift)!=0)s+="Shift+";if((b.Modifiers&GlobalHotkeyModifiers.Win)!=0)s+="Win+";string key=GeneralController.KeyNameFor(b.VirtualKey);if(key.Length==0)key="VK "+b.VirtualKey;return s+key;}
        public void Dispose(){if(disposed)return;foreach(Entry e in entries.Values){if(e.Active!=null)platform.Unregister(e.Active.Handle,e.Active.Id);for(int i=0;i<e.Extras.Count;i++)platform.Unregister(e.Extras[i].Handle,e.Extras[i].Id);}disposed=true;}
    }
}
