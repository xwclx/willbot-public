using System;
using System.Threading;

namespace UOPilotNew {
    public enum AutomationMode { None,Spells,Fishing,Trainer,General,PushLoot,EatFood,AimLock }
    public delegate bool AutomationStopCallback();

    public sealed class AutomationLease : IDisposable {
        readonly AutomationCoordinator coordinator;internal readonly long Owner;internal readonly long Generation;internal readonly AutomationMode Mode;int released;
        internal AutomationLease(AutomationCoordinator coordinator,AutomationMode mode,long owner,long generation){this.coordinator=coordinator;Mode=mode;Owner=owner;Generation=generation;}
        public void Dispose(){if(Interlocked.Exchange(ref released,1)==0)coordinator.Release(this);}
    }

    public sealed class AutomationCoordinator : IDisposable {
        readonly object transitionGate=new object(),stateGate=new object();AutomationMode mode;long owner,generation,ownerSeed;AutomationStopCallback stopAndWait;bool disposed;
        public AutomationMode Mode{get{lock(stateGate)return mode;}}public long Generation{get{lock(stateGate)return generation;}}public long Owner{get{lock(stateGate)return owner;}}
        public long NextOwnerId(){return Interlocked.Increment(ref ownerSeed);}
        public bool TryAcquire(AutomationMode requested,long requestedGeneration,AutomationStopCallback requestedStop,out AutomationLease lease,out string error){
            lease=null;error="";if(requested==AutomationMode.None){error="modo inválido";return false;}
            lock(transitionGate){AutomationStopCallback previous;long previousOwner;lock(stateGate){if(disposed){error="coordenador encerrado";return false;}if(owner!=0&&mode==requested){error=requested+" já está ativo";return false;}previous=stopAndWait;previousOwner=owner;}
                if(previous!=null){bool stopped=false;try{stopped=previous();}catch(Exception ex){error="stop da automação anterior lançou: "+ex.Message;return false;}if(!stopped){error="automação anterior não confirmou término/liberação";return false;}}
                lock(stateGate){if(disposed){error="coordenador encerrado";return false;}if(owner!=0){error=owner==previousOwner?"owner anterior preservado: lease não liberada":"owner mudou durante transição";return false;}long id=NextOwnerId();generation=Math.Max(generation+1,requestedGeneration);mode=requested;owner=id;stopAndWait=requestedStop;lease=new AutomationLease(this,requested,id,generation);return true;}}
        }
        internal void Release(AutomationLease lease){lock(stateGate){if(lease!=null&&owner==lease.Owner&&mode==lease.Mode){owner=0;mode=AutomationMode.None;stopAndWait=null;}}}
        public bool CancelAll(out string error){error="";lock(transitionGate){AutomationStopCallback stop;long old;lock(stateGate){generation++;stop=stopAndWait;old=owner;}if(old==0)return true;bool stopped=false;try{stopped=stop!=null&&stop();}catch(Exception ex){error="stop global lançou: "+ex.Message;return false;}if(!stopped){error="stop global não confirmou término/liberação; owner "+old+" preservado";return false;}lock(stateGate){if(owner!=0){error=owner==old?"lease do owner "+old+" ainda não foi liberada":"owner novo detectado; cancelamento antigo descartado";return false;}return true;}}}
        public bool CancelAll(){string ignored;return CancelAll(out ignored);}
        public void Dispose(){string ignored;if(!CancelAll(out ignored))return;lock(transitionGate)lock(stateGate)disposed=true;}
    }
}
