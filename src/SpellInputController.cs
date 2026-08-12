using System;
using System.Threading;

namespace UOPilotNew {
    public sealed class SpellInputController : IDisposable {
        const int StopWaitMilliseconds=2500;
        readonly object stateGate=new object(),sendGate=new object();readonly InputCoordinator input;readonly AutomationCoordinator automation;long operation,cancelGeneration;bool active;
        public SpellInputController():this(AutomationRuntime.Input,AutomationRuntime.Coordinator){}
        public SpellInputController(InputCoordinator input,AutomationCoordinator automation){if(input==null)throw new ArgumentNullException("input");if(automation==null)throw new ArgumentNullException("automation");this.input=input;this.automation=automation;}
        public bool IsActive{get{lock(stateGate)return active;}}
        public bool Start(long generation,AutomationStopCallback stopAndWait,out string error){lock(stateGate){if(active){error="Magias já está ativo ou possui cleanup pendente";return false;}cancelGeneration++;active=true;}error="";return true;}

        // Lock order is sendGate -> stateGate. Stop only marks state while it
        // holds stateGate, releases it, and then waits for sendGate. Therefore
        // coordinator callbacks cannot deadlock with a Send already in flight.
        public bool Send(ushort key,bool control,bool alt,bool shift,Func<bool> guard,out string error){
            error="";Monitor.Enter(sendGate);try{long op,authorizedGeneration;lock(stateGate){if(!active){error="Magias não está ativo";return false;}authorizedGeneration=cancelGeneration;op=input.NextOperationId();operation=op;}Func<bool> combined=delegate{lock(stateGate){if(!active||cancelGeneration!=authorizedGeneration||operation!=op)return false;}return guard==null||guard();};bool ok=input.SendChord(op,key,control,alt,shift,combined,out error);lock(stateGate){if(operation==op&&!input.HasFault)operation=0;}return ok;}finally{Monitor.Exit(sendGate);}
        }

        public bool Stop(){
            // Linearization point: after this state update no queued Send can
            // authorize itself, even if it was waiting for sendGate already.
            lock(stateGate){active=false;cancelGeneration++;}
            bool entered=false;try{entered=Monitor.TryEnter(sendGate,StopWaitMilliseconds);if(!entered)return false;long op;lock(stateGate)op=operation;string cleanup="";bool released=op==0||input.EmergencyRelease(op,out cleanup);if(!released)return false;lock(stateGate)operation=0;return true;}finally{if(entered)Monitor.Exit(sendGate);}
        }
        public void Dispose(){Stop();}
    }
}
