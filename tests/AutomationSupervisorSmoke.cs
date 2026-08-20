using System;
using System.Collections.Generic;
using UOPilotNew;

class AutomationSupervisorSmoke {
    sealed class H:IAutomationSupervisorHost {
        public bool g=true,f=true,s,m,move=true,walk,failStop,valid=true,failFishingStart,failMoveStart,failWalkStart,failRollback;
        public readonly List<string> log=new List<string>();
        public bool GeneralRunning{get{return g;}}
        public bool FishingRunning{get{return f;}}
        public bool SlimeRunning{get{return s;}}
        public bool MonkRunning{get{return m;}}
        public bool MoveArmed{get{return move;}}
        public bool WalkArmed{get{return walk;}}
        public bool[] GeneralEnables{get{return new bool[]{true,false,true,false};}}
        public IntPtr TargetHwnd{get{return new IntPtr(4);}}
        public uint TargetPid{get{return 7;}}
        public string ProfileName{get{return "P";}}
        public long Generation{get{return 9;}}
        bool Stop(string n,ref bool x){log.Add(n);x=false;return !failStop;}
        public bool StopGeneralForPause(){return Stop("sg",ref g);}
        public bool StopFishingForPause(){return Stop("sf",ref f);}
        public bool StopSlimeForPause(){return Stop("ss",ref s);}
        public bool StopMonkForPause(){return Stop("sm",ref m);}
        // Move is stopped by the MainForm trainer/tools pause hook, but its armed
        // intent remains true until resume or a permanent stop.
        public bool StopTrainerForPause(){log.Add("st");return !failStop;}
        public void CloseOverlays(){}
        public bool Validate(AutomationResumePlan p,out string e){e=valid?"":"inválido";return valid;}
        public bool StartGeneralFromPause(AutomationResumePlan p){g=true;log.Add("G");return true;}
        public bool StartFishingFromPause(AutomationResumePlan p){log.Add("F");if(failFishingStart)return false;f=true;return true;}
        public bool StartSlimeFromPause(AutomationResumePlan p){s=true;return true;}
        public bool StartMonkFromPause(AutomationResumePlan p){m=true;return true;}
        public bool StartMoveFromPause(AutomationResumePlan p){log.Add("M");if(failMoveStart)return false;move=true;return true;}
        public bool StartWalkFromPause(AutomationResumePlan p){log.Add("W");if(failWalkStart)return false;walk=true;return true;}
        public bool StopGeneralForRollback(){log.Add("RG");g=false;return !failRollback;}
        public bool StopFishingForRollback(){f=false;return !failRollback;}
        public bool StopSlimeForRollback(){s=false;return !failRollback;}
        public bool StopMonkForRollback(){m=false;return !failRollback;}
        public bool StopMoveForRollback(){log.Add("RM");move=true;return !failRollback;}
        public bool StopWalkForRollback(){log.Add("RW");walk=true;return !failRollback;}
    }
    static void N(bool x,string m){if(!x)throw new Exception(m);}
    static int Main(){try{
        H h=new H();AutomationSupervisor a=new AutomationSupervisor(h);string e;
        h.failStop=true;N(!a.Pause(out e)&&a.State==AutomationSupervisorState.PauseFaulted&&a.ResumePlan!=null&&a.ResumePlan.Move,"stop fault real scenario / Move plan");
        h.failStop=false;N(a.Pause(out e)&&a.State==AutomationSupervisorState.Paused,"stop fault retry");
        a.StopAll();h.g=true;h.f=true;h.move=true;
        N(a.Pause(out e)&&a.ResumePlan.GeneralMacros[0]&&!a.ResumePlan.GeneralMacros[1]&&a.ResumePlan.Move,"pause captures armed Move");
        h.failFishingStart=true;N(!a.Resume(out e)&&a.State==AutomationSupervisorState.Paused&&!h.g&&a.ResumePlan!=null&&h.log[h.log.Count-1]=="RG","resume rollback");
        h.failFishingStart=false;N(a.Resume(out e)&&a.State==AutomationSupervisorState.Running&&h.move&&h.log.Contains("M"),"Move did not resume");
        a.StopAll();h.g=false;h.f=false;h.move=true;N(a.Pause(out e),"Move-only pause");
        h.failMoveStart=true;N(!a.Resume(out e)&&a.State==AutomationSupervisorState.Paused&&a.ResumePlan.Move,"Move start failure must preserve plan");
        h.failMoveStart=false;N(a.Resume(out e),"Move resume retry");
        a.StopAll();h.g=true;h.f=true;h.move=false;N(a.Pause(out e),"rollback setup");h.failFishingStart=true;h.failRollback=true;N(!a.Resume(out e)&&a.State==AutomationSupervisorState.PauseFaulted,"rollback fault");
        h.failRollback=false;h.failFishingStart=false;N(a.Pause(out e)&&a.State==AutomationSupervisorState.Paused,"fault cleanup retry");
        a.StopAll();N(a.State==AutomationSupervisorState.Running&&a.ResumePlan==null,"stop plan");
        // Walk armado também entra no plano e retoma (espelho do Move).
        a.StopAll();h.g=false;h.f=false;h.move=false;h.walk=true;N(a.Pause(out e)&&a.ResumePlan.Walk,"Walk armed não capturado no plano");
        N(a.Resume(out e)&&a.State==AutomationSupervisorState.Running&&h.walk&&h.log.Contains("W"),"Walk não retomou");
        Console.WriteLine("AUTOMATION SUPERVISOR SMOKE OK: Move/Walk armed pause/resume/rollback");return 0;
    }catch(Exception ex){Console.Error.WriteLine(ex.Message);return 1;}}
}
