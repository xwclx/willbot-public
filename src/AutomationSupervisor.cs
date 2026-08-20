using System;
using System.Collections.Generic;

namespace UOPilotNew {
    public enum AutomationSupervisorState { Running,Paused,PauseFaulted }
    public sealed class AutomationResumePlan {public bool General,Fishing,Slime,Monk,Move,Walk;public bool[] GeneralMacros=new bool[4];public IntPtr Hwnd;public uint Pid;public string Profile="";public long Generation;}
    public interface IAutomationSupervisorHost {
        bool GeneralRunning{get;}bool FishingRunning{get;}bool SlimeRunning{get;}bool MonkRunning{get;}bool MoveArmed{get;}bool WalkArmed{get;}bool[] GeneralEnables{get;}
        IntPtr TargetHwnd{get;}uint TargetPid{get;}string ProfileName{get;}long Generation{get;}
        bool StopGeneralForPause();bool StopFishingForPause();bool StopSlimeForPause();bool StopMonkForPause();bool StopTrainerForPause();void CloseOverlays();bool Validate(AutomationResumePlan plan,out string error);
        bool StartGeneralFromPause(AutomationResumePlan plan);bool StartFishingFromPause(AutomationResumePlan plan);bool StartSlimeFromPause(AutomationResumePlan plan);bool StartMonkFromPause(AutomationResumePlan plan);bool StartMoveFromPause(AutomationResumePlan plan);bool StartWalkFromPause(AutomationResumePlan plan);
        bool StopGeneralForRollback();bool StopFishingForRollback();bool StopSlimeForRollback();bool StopMonkForRollback();bool StopMoveForRollback();bool StopWalkForRollback();
    }
    public sealed class AutomationSupervisor {
        readonly IAutomationSupervisorHost host;AutomationResumePlan plan;AutomationSupervisorState state;
        public AutomationSupervisor(IAutomationSupervisorHost host){if(host==null)throw new ArgumentNullException("host");this.host=host;}
        public AutomationSupervisorState State{get{return state;}}public bool BlocksNonHealStarts{get{return state!=AutomationSupervisorState.Running;}}public AutomationResumePlan ResumePlan{get{return plan;}}
        public bool Toggle(out string error){return state==AutomationSupervisorState.Paused?Resume(out error):Pause(out error);}
        public bool Pause(out string error){if(state==AutomationSupervisorState.Running)plan=new AutomationResumePlan{General=host.GeneralRunning,Fishing=host.FishingRunning,Slime=host.SlimeRunning,Monk=host.MonkRunning,Move=host.MoveArmed,Walk=host.WalkArmed,GeneralMacros=Copy(host.GeneralEnables),Hwnd=host.TargetHwnd,Pid=host.TargetPid,Profile=host.ProfileName??"",Generation=host.Generation};host.CloseOverlays();bool ok=host.StopTrainerForPause()&host.StopGeneralForPause()&host.StopFishingForPause()&host.StopSlimeForPause()&host.StopMonkForPause();if(!ok){state=AutomationSupervisorState.PauseFaulted;error="cleanup não confirmado; nova hotkey tentará novamente sem recapturar o plano";return false;}state=AutomationSupervisorState.Paused;error="";return true;}
        public bool Resume(out string error){if(state!=AutomationSupervisorState.Paused){error="supervisor não está pausado";return false;}if(plan==null){error="plano de retomada ausente";return false;}if(!host.Validate(plan,out error))return false;List<int> started=new List<int>();bool ok=true;if(plan.General){ok=host.StartGeneralFromPause(plan);if(ok)started.Add(0);}if(ok&&plan.Fishing){ok=host.StartFishingFromPause(plan);if(ok)started.Add(1);}if(ok&&plan.Slime){ok=host.StartSlimeFromPause(plan);if(ok)started.Add(2);}if(ok&&plan.Monk){ok=host.StartMonkFromPause(plan);if(ok)started.Add(3);}if(ok&&plan.Move){ok=host.StartMoveFromPause(plan);if(ok)started.Add(4);}if(ok&&plan.Walk){ok=host.StartWalkFromPause(plan);if(ok)started.Add(5);}if(!ok){bool rollback=true;for(int i=started.Count-1;i>=0;i--){int x=started[i];bool stopped=x==0?host.StopGeneralForRollback():x==1?host.StopFishingForRollback():x==2?host.StopSlimeForRollback():x==3?host.StopMonkForRollback():x==4?host.StopMoveForRollback():host.StopWalkForRollback();rollback=stopped&&rollback;}state=rollback?AutomationSupervisorState.Paused:AutomationSupervisorState.PauseFaulted;error=rollback?"retomada falhou; módulos iniciados revertidos e plano preservado":"retomada falhou e rollback não foi confirmado";return false;}plan=null;state=AutomationSupervisorState.Running;error="";return true;}
        static bool[] Copy(bool[] source){bool[] x=new bool[4];if(source!=null)Array.Copy(source,x,Math.Min(4,source.Length));return x;}
        public void StopAll(){plan=null;state=AutomationSupervisorState.Running;}
    }
}
