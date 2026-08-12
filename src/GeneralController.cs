using System;
using System.Threading;

namespace UOPilotNew {
    public sealed class GeneralStatus {
        public readonly long OperationId,Generation;
        public readonly bool Running;
        public readonly string KeyName,Message;
        public GeneralStatus(long operationId,long generation,bool running,string keyName,string message){OperationId=operationId;Generation=generation;Running=running;KeyName=keyName??"";Message=message??"";}
    }
    // Every macro is posted DOWN+UP to BackgroundHwnd. There is no foreground
    // fallback; IntPtr.Zero is fail-safe and produces status only.
    public sealed class GeneralRequest {
        public readonly GeneralSettings Settings;
        public readonly Func<bool> StopRequested;
        public readonly Func<long> CurrentGeneration;
        public readonly long Generation;
        public readonly CancellationToken Cancellation;
        public readonly Action<GeneralStatus> Status;
        public readonly IntPtr BackgroundHwnd;
        public readonly uint ExpectedPid;
        public readonly Func<IntPtr,uint,bool> TargetValidator;
        public GeneralRequest(GeneralSettings settings,Func<bool> stopRequested,Func<long> currentGeneration,long generation,CancellationToken cancellation,Action<GeneralStatus> status):this(settings,stopRequested,currentGeneration,generation,cancellation,status,IntPtr.Zero,0,null){}
        public GeneralRequest(GeneralSettings settings,Func<bool> stopRequested,Func<long> currentGeneration,long generation,CancellationToken cancellation,Action<GeneralStatus> status,IntPtr backgroundHwnd):this(settings,stopRequested,currentGeneration,generation,cancellation,status,backgroundHwnd,0,null){}
        public GeneralRequest(GeneralSettings settings,Func<bool> stopRequested,Func<long> currentGeneration,long generation,CancellationToken cancellation,Action<GeneralStatus> status,IntPtr backgroundHwnd,uint expectedPid,Func<IntPtr,uint,bool> targetValidator){Settings=settings;StopRequested=stopRequested;CurrentGeneration=currentGeneration;Generation=generation;Cancellation=cancellation;Status=status;BackgroundHwnd=backgroundHwnd;ExpectedPid=expectedPid;TargetValidator=targetValidator!=null?targetValidator:DefaultTargetValidator;}
        static bool DefaultTargetValidator(IntPtr hwnd,uint expectedPid){if(hwnd==IntPtr.Zero||expectedPid==0||!Native.IsWindow(hwnd))return false;uint actual;Native.GetWindowThreadProcessId(hwnd,out actual);return actual==expectedPid;}
    }
    public sealed class GeneralController:IDisposable {
        readonly object gate=new object();
        readonly InputCoordinator input;
        readonly AutomationCoordinator automation;
        readonly ITrainerThreadStarter starter;
        readonly Func<IntPtr,ushort,bool,string> backgroundSender;
        readonly ManualResetEvent done=new ManualResetEvent(false);
        Thread worker;
        CancellationTokenSource cancellation;
        AutomationLease lease;
        long operation;
        bool running,disposed,disposePending,resourcesDisposed;
        volatile bool workerEntered;
        string lastError="";
        Action<GeneralStatus> statusCallback;
        sealed class PendingKeyUp {public IntPtr Hwnd;public uint Pid;public ushort Vk;public GeneralRequest Request;}
        PendingKeyUp pendingKeyUp;
        public event Action<GeneralStatus> StatusChanged;
        // Key map: F1..F12 (0x70..0x7B), Backspace(0x08), Delete(0x2E), Insert(0x2D),
        // Enter(0x0D), Tab(0x09), Escape(0x1B), Space(0x20), Home(0x24), End(0x23),
        // PageUp(0x21), PageDown(0x22), Up/Down/Left/Right (0x26/0x28/0x25/0x27),
        // A..Z (0x41..0x5A), 0..9 (0x30..0x39).
        static readonly string[] SpecialNames={"Backspace","Tab","Enter","Escape","Space","PageUp","PageDown","End","Home","Insert","Delete","Up","Down","Left","Right"};
        static readonly int[] SpecialVks={0x08,0x09,0x0D,0x1B,0x20,0x21,0x22,0x23,0x24,0x2D,0x2E,0x26,0x28,0x25,0x27};
        public GeneralController():this(AutomationRuntime.Input,AutomationRuntime.Coordinator,new TrainerThreadStarter(),null){}
        public GeneralController(InputCoordinator input,AutomationCoordinator automation,ITrainerThreadStarter starter):this(input,automation,starter,null){}
        public GeneralController(InputCoordinator input,AutomationCoordinator automation,ITrainerThreadStarter starter,Func<IntPtr,ushort,bool,string> backgroundSender){if(input==null||automation==null||starter==null)throw new ArgumentNullException();this.input=input;this.automation=automation;this.starter=starter;this.backgroundSender=backgroundSender!=null?backgroundSender:DefaultBackgroundSender;}
        static string DefaultBackgroundSender(IntPtr hwnd,ushort vk,bool up){
            int error;
            bool ok=Native.PostKey(hwnd,vk,up,out error);
            return ok?"":"PostMessage recusado (código "+error+")";
        }
        public bool IsRunning{get{lock(gate)return running;}}public long OperationId{get{lock(gate)return operation;}}
        public static string KeyNameFor(int vk){
            if(vk>=0x30&&vk<=0x39)return ((char)('0'+(vk-0x30))).ToString();
            if(vk>=0x41&&vk<=0x5A)return ((char)('A'+(vk-0x41))).ToString();
            if(vk>=0x70&&vk<=0x7B)return "F"+(vk-0x6F);
            for(int i=0;i<SpecialVks.Length;i++)if(SpecialVks[i]==vk)return SpecialNames[i];
            return "";
        }
        public static int KeyVkFor(string name){
            if(name==null)return -1;
            name=name.Trim();
            if(name.Length==0)return -1;
            for(int i=0;i<SpecialNames.Length;i++)if(string.Equals(name,SpecialNames[i],StringComparison.OrdinalIgnoreCase))return SpecialVks[i];
            if(name.Length>=2&&(name[0]=='F'||name[0]=='f')){
                int n;
                if(int.TryParse(name.Substring(1),out n)&&n>=1&&n<=12)return 0x6F+n;
            }
            if(name.Length==1){
                char c=name[0];
                if(c>='a'&&c<='z')return 0x41+(c-'a');
                if(c>='A'&&c<='Z')return 0x41+(c-'A');
                if(c>='0'&&c<='9')return 0x30+(c-'0');
            }
            return -1;
        }
        public bool Start(GeneralRequest r,out string error){return Start(r,null,out error);}
        public bool Start(GeneralRequest r,Action<long> operationAllocated,out string error){
            error=Validate(r);
            if(error.Length>0)return false;
            CancellationTokenSource c;Thread t;long op;
            lock(gate){
                if(disposed){error="controller General encerrado";return false;}
                if(worker!=null||operation!=0||lease!=null){error="General já está executando/encerrando ou possui cleanup pendente";return false;}
                c=CancellationTokenSource.CreateLinkedTokenSource(r.Cancellation);
                op=input.NextOperationId();operation=op;cancellation=c;running=true;workerEntered=false;
                lastError="";done.Reset();statusCallback=r.Status;
                t=new Thread(new ThreadStart(delegate{Run(r,op,c.Token);}));
                t.IsBackground=true;t.Name="General-"+op;worker=t;
                try{if(operationAllocated!=null)operationAllocated(op);}
                catch(Exception ex){RollbackBeforeStart(op,r.Generation,c,"publicação do operationId General falhou: "+ex.Message);error=lastError;return false;}
            }
            Publish(op,r.Generation,true,"","General publicado; aquisição pendente");
            try{starter.Start(t);}
            catch(Exception ex){
                string message="falha ao iniciar worker General após publicar operação "+op+": "+ex.Message;
                bool entered;
                lock(gate)entered=workerEntered;
                if(!entered&&(t.ThreadState&ThreadState.Unstarted)!=0){
                    // Provably never started: the worker cannot have taken the lease
                    // or the operation; roll back the pre-start publication.
                    RollbackBeforeStart(op,r.Generation,c,message);error=lastError;return false;
                }
                // The worker entered (or was started and may begin any moment): do
                // NOT rollback pre-start. Cancel and wait for the worker's Finish so
                // it releases the lease/operation itself, then the controller is
                // reusable. This also avoids the inline-completion race.
                try{c.Cancel();}catch{}
                if(t!=Thread.CurrentThread){
                    int remaining=4000;
                    while((t.ThreadState&ThreadState.Unstarted)!=0&&remaining>0){Thread.Sleep(5);remaining-=5;}
                    if(remaining>0)try{t.Join(remaining);}catch(ThreadStateException){}
                }
                bool released;
                lock(gate)released=operation==0&&worker==null;
                if(!released){string cleanupError;CleanupCompleted(op,out cleanupError);}
                error=string.IsNullOrEmpty(lastError)?message:message+"; "+lastError;
                return false;
            }
            return true;
        }
        void RollbackBeforeStart(long op,long generation,CancellationTokenSource c,string message){
            lock(gate){if(operation==op){worker=null;running=false;operation=0;cancellation=null;lastError=message;}}
            try{c.Cancel();}catch{}
            c.Dispose();
            try{done.Set();}catch{}
            Publish(op,generation,false,"",message);
        }
        void Run(GeneralRequest r,long op,CancellationToken token){
            workerEntered=true;string error="";AutomationLease acquired;
            if(!Authorized(r,token,op)){Finish(op,r.Generation,"cancelado antes de adquirir AutomationMode.General");return;}
            if(!automation.TryAcquire(AutomationMode.General,r.Generation,delegate{return Stop();},out acquired,out error)){Finish(op,r.Generation,"aquisição General recusada: "+error);return;}
            lock(gate){if(operation==op&&running&&!token.IsCancellationRequested){lease=acquired;acquired=null;}}
            if(acquired!=null){acquired.Dispose();Finish(op,r.Generation,"cancelado antes de confirmar lease General");return;}
            RunLoop(r,op,token);
        }
        void RunLoop(GeneralRequest r,long op,CancellationToken token){
            string final="cancelado";
            try{
                const int count=4;long[] next=new long[count];int[] lastVk=new int[count],lastInterval=new int[count];bool[] lastEnabled=new bool[count],invalidReported=new bool[count];
                while(Authorized(r,token,op)){
                    long current=NowMs();int fire=-1;GeneralMacro selected=null;
                    for(int i=0;i<count;i++){
                        GeneralMacro m=SnapshotMacro(r,i);bool enabled=m!=null&&m.Enabled;
                        if(!enabled){lastEnabled[i]=false;next[i]=0;invalidReported[i]=false;continue;}
                        if(KeyNameFor(m.KeyVk).Length==0){if(!invalidReported[i])Publish(op,r.Generation,true,m.KeyName,"macro "+(i+1)+" ignorada: tecla inválida");invalidReported[i]=true;continue;}
                        invalidReported[i]=false;
                        if(!lastEnabled[i]||lastVk[i]!=m.KeyVk||lastInterval[i]!=m.IntervalMs){next[i]=current+m.IntervalMs;lastVk[i]=m.KeyVk;lastInterval[i]=m.IntervalMs;lastEnabled[i]=true;}
                        if(next[i]<=current&&fire<0){fire=i;selected=m;}
                    }
                    if(fire>=0){
                        GeneralMacro m=selected;
                        if(!TargetValid(r)){final="alvo General inválido ou PID alterado antes do macro; envio encerrado";Publish(op,r.Generation,true,m.KeyName,final);break;}
                        if(r.BackgroundHwnd!=IntPtr.Zero){
                            bool terminate;string bgError=SendBackground(r,m,op,token,out terminate);
                            if(bgError.Length==0)Publish(op,r.Generation,true,m.KeyName,"tecla "+m.KeyName+" enviada ao cliente anexado");
                            else Publish(op,r.Generation,true,m.KeyName,"falha ao enviar "+m.KeyName+" ao cliente anexado: "+bgError);
                            if(terminate){final=bgError;break;}
                        }else Publish(op,r.Generation,true,m.KeyName,"janela anexada ausente; nenhum input enviado");
                        next[fire]=NowMs()+m.IntervalMs;
                        continue;
                    }
                    // Sleep in small chunks checking cancellation/stop/generation.
                    if(token.WaitHandle.WaitOne(10))break;
                }
                if(!Authorized(r,token,op))final="cancelado";
            }catch(Exception ex){final="falha segura General: "+ex.Message;}
            finally{Finish(op,r.Generation,final);}
        }
        static GeneralMacro SnapshotMacro(GeneralRequest r,int index){GeneralMacro[] src=r.Settings==null?null:r.Settings.Macros;if(src==null||index<0||index>=src.Length)return null;GeneralMacro m=src[index];if(m==null)return null;return new GeneralMacro{Enabled=m.Enabled,KeyName=m.KeyName,KeyVk=m.KeyVk,IntervalMs=m.IntervalMs};}
        static GeneralMacro[] SnapshotMacros(GeneralRequest r){
            GeneralMacro[] src=r.Settings==null?null:r.Settings.Macros;
            if(src==null)return new GeneralMacro[0];
            int length=Math.Min(4,src.Length);GeneralMacro[] copy=new GeneralMacro[length];
            for(int i=0;i<length;i++){
                GeneralMacro m=src[i];
                if(m==null)continue;
                copy[i]=new GeneralMacro{Enabled=m.Enabled,KeyName=m.KeyName,KeyVk=m.KeyVk,IntervalMs=m.IntervalMs};
            }
            return copy;
        }
        // Posts DOWN then UP to the attached window without touching the global
        // InputCoordinator/lane. Returns "" on success or an error message.
        string SendBackground(GeneralRequest r,GeneralMacro m,long op,CancellationToken token,out bool terminate){
            terminate=false;
            if(!Authorized(r,token,op)||!TargetValid(r)){terminate=true;return "alvo/execução invalidado antes de DOWN; nenhum input enviado";}
            string down=backgroundSender(r.BackgroundHwnd,(ushort)m.KeyVk,false);
            if(down.Length>0)return "down: "+down;
            lock(gate)pendingKeyUp=new PendingKeyUp{Hwnd=r.BackgroundHwnd,Pid=r.ExpectedPid,Vk=(ushort)m.KeyVk,Request=r};
            string up;
            if(!RetryPendingKeyUp(4,out up)){terminate=true;return "CRÍTICA: UP não confirmado após DOWN; cleanup pendente: "+up;}
            return "";
        }
        bool RetryPendingKeyUp(int attempts,out string error){error="";for(int i=0;i<attempts;i++){PendingKeyUp p;lock(gate)p=pendingKeyUp;if(p==null)return true;bool valid=false;try{valid=p.Request.TargetValidator(p.Hwnd,p.Pid);}catch{}if(!valid){error="HWND/PID não corresponde mais ao alvo original; UP não enviado";return false;}string sent=backgroundSender(p.Hwnd,p.Vk,true);if(sent.Length==0){lock(gate){if(pendingKeyUp==p)pendingKeyUp=null;}return true;}error=sent;if(i+1<attempts)Thread.Sleep(15);}return false;}
        static bool TargetValid(GeneralRequest r){try{return r.TargetValidator!=null&&r.TargetValidator(r.BackgroundHwnd,r.ExpectedPid);}catch{return false;}}
        static long NowMs(){return DateTime.UtcNow.Ticks/TimeSpan.TicksPerMillisecond;}
        bool Authorized(GeneralRequest r,CancellationToken t,long op){
            lock(gate){if(!running||operation!=op)return false;}
            return !t.IsCancellationRequested&&(r.StopRequested==null||!r.StopRequested())&&(r.CurrentGeneration==null||r.CurrentGeneration()==r.Generation);
        }
        static string Validate(GeneralRequest r){
            if(r==null)return "requisição General ausente";
            if(r.Settings==null)return "configuração de macros gerais ausente";
            if(r.Settings.Macros==null||r.Settings.Macros.Length==0)return "configure ao menos uma macro";
            return "";
        }
        void Finish(long op,long generation,string message){
            string cleanup="";
            string keyCleanup;bool keyReleased=RetryPendingKeyUp(1,out keyCleanup);
            bool released=keyReleased&&input.EmergencyRelease(op,out cleanup);if(!keyReleased)cleanup="UP General pendente: "+keyCleanup;
            if(!released)message=string.IsNullOrEmpty(message)?cleanup:message+"; "+cleanup;
            AutomationLease old=null;
            CancellationTokenSource c=null;
            bool current=false,cleanupAfter=false;
            lock(gate){
                if(operation==op){
                    current=true;running=false;worker=null;
                    if(released){operation=0;old=lease;lease=null;}
                    c=cancellation;cancellation=null;
                    lastError=released?message:"CRÍTICA: cleanup pendente da operação "+op+"; "+message;
                    cleanupAfter=disposePending&&released;
                }
            }
            if(c!=null)c.Dispose();
            if(old!=null)old.Dispose();
            if(current)try{done.Set();}catch{}
            if(current)Publish(op,generation,false,"",lastError);
            if(cleanupAfter)CleanupResources();
        }
        bool CleanupCompleted(long op,out string error){
            error="";
            if(op==0)return true;
            if(!RetryPendingKeyUp(4,out error))return false;
            if(!input.EmergencyRelease(op,out error))return false;
            AutomationLease old=null;
            bool cleanupAfter=false;
            lock(gate){
                if(worker==null&&operation==op){
                    operation=0;old=lease;lease=null;
                    cleanupAfter=disposePending;
                }
            }
            if(old!=null)old.Dispose();
            if(cleanupAfter)CleanupResources();
            lock(gate)return operation==0;
        }
        void Publish(long op,long generation,bool active,string keyName,string message){
            Action<GeneralStatus> cb;
            lock(gate)cb=statusCallback;
            Action<GeneralStatus> h=StatusChanged;
            if(cb==null&&h==null)return;
            GeneralStatus s=new GeneralStatus(op,generation,active,keyName,message);
            if(h!=null)try{h(s);}catch{}
            if(cb!=null)try{cb(s);}catch{}
        }
        public bool Stop(){
            Thread t;CancellationTokenSource c;long op;
            lock(gate){running=false;t=worker;c=cancellation;op=operation;if(c!=null)try{c.Cancel();}catch(ObjectDisposedException){}}
            string ignored;
            if(op!=0)input.EmergencyRelease(op,out ignored);
            if(t!=null&&t!=Thread.CurrentThread){try{if(!t.Join(2500))return false;}catch(ThreadStateException){return false;}}
            lock(gate)op=operation;
            string final;
            bool stopped=CleanupCompleted(op,out final);
            if(!stopped)Publish(op,0,false,"","CRÍTICA: cleanup pendente; F12 deve tentar novamente: "+final);
            return stopped;
        }
        void CleanupResources(){
            lock(gate){if(resourcesDisposed||worker!=null||operation!=0)return;resourcesDisposed=true;}
            try{done.Close();}catch(ObjectDisposedException){}
        }
        public void Dispose(){lock(gate){disposed=true;disposePending=true;}if(!Stop())return;CleanupResources();}
    }
}
