using System;
using System.Threading;
using GD=Godot.GD;

// All HID++ traffic runs on one dedicated worker. Never block the window or
// physics thread on the mouse. Panel input and haptic replies share one handle.
public sealed class WheelForce:IDisposable
{
    readonly AutoResetEvent changed=new(false);
    Thread worker;
    volatile int request,confirmed;
    volatile bool quit,release;
    int status,notice,pending,test;
    volatile int liveGrip;
    public void GripState(bool front,bool rear)=>liveGrip=rear?(int)Rhythm.Cue.Rear:front?(int)Rhythm.Cue.Front:0;
    long posted,playingUntil;
    static long Clock=>System.Diagnostics.Stopwatch.GetElapsedTime(0).Ticks/TimeSpan.TicksPerMillisecond;
    public bool Playing=>Interlocked.Read(ref playingUntil)>Clock||Volatile.Read(ref pending)>0;
    volatile bool direct,wantPanel,bound;
    int presses,panelNotice;
    public bool PanelEnabled {get;private set;}
    public bool PanelReady=>bound&&wantPanel&&PanelEnabled;
    public string PanelLabel=>!PanelEnabled?"Off":PanelReady?"Linked":suspended?"Paused":"Linking";
    public string TogglePanel(){
        PanelEnabled=!PanelEnabled;
        ClearPanel();
        return PanelEnabled?"MX thumb panel    ·    Linking to traction control":"MX thumb panel    ·    Off";
    }
    public void ClearPanel()=>Interlocked.Exchange(ref presses,0);
    public bool TakePanel()=> (Interlocked.Exchange(ref presses,0)&1)!=0&&PanelReady;
    volatile int motor;
    bool suspended;
    public int Confirmed=>confirmed;
    public string MotorLabel=>motor switch {1=>"MX ready",2=>"Checking",-1=>"Unavailable",_=>"Idle"};
    public bool MotorReady=>motor==1;
    public bool Diagnostics;
    public bool Armed {get;private set;}=true;
    public enum Profile { Free, Light }
    // Zero always releases ownership. Free-spin is a specific physical mode,
    // and is never sent as a torque percentage.
    public const int FreeSpin=-1;
    public Profile Mode {get;private set;}
    public int LightForce {get;private set;}=6;
    public void Configure(bool armed,bool clicks,int resistance,bool panel){
        Armed=armed;Mode=clicks?Profile.Light:Profile.Free;
        LightForce=Math.Clamp(resistance,2,15);PanelEnabled=panel;
    }
    public string ModeName=>Mode==Profile.Free?"Free spin":"Light clicks";
    public bool FreeStart=>Armed&&Mode==Profile.Free;
    public int Target=>!Armed?0:Mode==Profile.Free?FreeSpin:LightForce;
    public bool Ready=>confirmed!=0;
    public string Label{
        get{
            int current=confirmed;
            if(!Armed)return "Off";
            if(current==FreeSpin)return "Free spin";
            if(current>0)return current+"% force";
            return request==0?"Standby":"Connecting";
        }
    }
    public string Cycle(){
        Mode=Mode==Profile.Free?Profile.Light:Profile.Free;
        return "MX    ·    "+ModeName+(Armed?"":"    ·    F7 to enable");
    }
    public string Adjust(int delta){
        if(Mode==Profile.Free)return "Free spin    ·    Shift + F7 for light clicks";
        LightForce=Math.Clamp(LightForce+Math.Sign(delta),2,15);
        return "MX    ·    Fixed resistance "+LightForce+"%"+(Armed?"":"    ·    F7 to enable");
    }
    void Start(){
        if(quit||worker!=null)return;
        worker=new Thread(Serve){IsBackground=true,Name="MX feedback"};
        worker.Start();
    }
    public void Toggle(){
        Armed=!Armed;
        if(!Armed){request=0;release=true;changed.Set();}
    }
    public void Suspend(){
        liveGrip=0;request=0;direct=wantPanel=false;suspended=true;ClearPanel();
        CancelPulses();
        if(worker==null||quit)return;
        release=true;changed.Set();
    }
    public void CancelPulses(){
        Interlocked.Exchange(ref pending,-1);
        Interlocked.Exchange(ref playingUntil,0);
        if(worker!=null&&!quit)changed.Set();
        Interlocked.Exchange(ref test,0);
    }
    public void TestMotor(){
        if(quit||suspended)return;
        Start();
        direct=true;
        Interlocked.Exchange(ref test,1);changed.Set();
    }
    public void Play(Rhythm.Cue cue){
        if(!direct||motor!=1||quit||suspended)return;
        Interlocked.Exchange(ref posted,Clock);
        Interlocked.Exchange(ref pending,(int)cue);changed.Set();
    }
    public string Frame(bool paused,bool nativeMotor){
        if(quit)return null;
        suspended=paused;
        int result=Interlocked.Exchange(ref status,0);
        int pulse=Interlocked.Exchange(ref notice,0);
        int panel=Interlocked.Exchange(ref panelNotice,0);
        if(panel<0)PanelEnabled=false;
        if(result<0)Armed=false;
        int next=paused?0:Target;
        bool want=nativeMotor&&!paused;
        bool capture=PanelEnabled&&!paused;
        if(next!=request||want!=direct||capture!=wantPanel){
            if(!want)CancelPulses();
            direct=want;request=next;wantPanel=capture;
            Start();changed.Set();
        }
        if(pulse!=0)GD.Print("MX test pulse ",pulse==1?"acknowledged":"unavailable");
        if(result!=0)GD.Print("MX wheel result ",result);
        if(panel!=0)GD.Print("MX thumb panel ",panel);
        if(panel<0)return panel==-2?"Panel release unconfirmed    ·    Reconnect mouse":"Panel busy or unavailable    ·    Use T for traction";
        if(panel>0&&PanelReady)return "MX thumb panel    ·    Traction control linked";
        return result switch{
            -1=>"No compatible MX wheel    ·    F7 to retry",
            -2=>"Wheel did not confirm force    ·    Wheel control off",
            -3=>"Mouse disconnected    ·    Check settings in Options+",
            _ when pulse==1=>"MX Master 4    ·    Test pulse acknowledged",
            _ when pulse<0=>"No MX pulse    ·    Check the mouse and haptic settings",
            1 when Armed=>"MX    ·    "+Label,
            _=>null
        };
    }
    unsafe void Serve(){
        nint link=0;
        Rhythm pattern=new();
        void Close(int reason=0){
            bool restore=confirmed!=0;
            if(link!=0&&Dynamics.wheelClose(link)!=1){
                reason=-3;
                if(bound)Interlocked.Exchange(ref panelNotice,-2);
            }
            else if(restore)GD.Print("MX desktop force restored");
            bound=false;ClearPanel();
            Interlocked.Exchange(ref playingUntil,0);
            pattern.Clear();link=0;confirmed=0;motor=0;
            if(reason!=0){request=0;Interlocked.Exchange(ref status,reason);}
        }
        try{
            while(!quit){
                int delay=pattern.Wait(Clock);
                if(bound){
                    int key=Dynamics.wheelWait(link,changed.SafeWaitHandle.DangerousGetHandle(),delay);
                    if(key<0){wantPanel=false;Interlocked.Exchange(ref panelNotice,-1);Close(-3);continue;}
                    if(key==1&&wantPanel&&!release)Interlocked.Increment(ref presses);
                }else changed.WaitOne(delay);
                if(quit)break;
                if(release){release=false;Close();}
                if(request==0&&!direct&&!wantPanel){Close();continue;}
                bool check=Volatile.Read(ref test)!=0;
                if(link==0){
                    motor=2;
                    link=Dynamics.wheelOpen();
                    if(link==0){
                        if(wantPanel){wantPanel=false;Interlocked.Exchange(ref panelNotice,-1);}
                        if(request!=0)Close(-1);
                        motor=-1;
                        if(Interlocked.Exchange(ref test,0)!=0)Interlocked.Exchange(ref notice,-1);
                        continue;
                    }
                }
                if(quit||release)continue;
                bool capture=wantPanel;
                if(capture!=bound){
                    if(Dynamics.wheelPanel(link,capture?1:0)==1){
                        bound=capture;
                        if(bound)Interlocked.Exchange(ref panelNotice,1);
                    }else{
                        wantPanel=false;Interlocked.Exchange(ref panelNotice,capture?-1:-2);
                        if(!capture){Close(-3);continue;}
                    }
                }
                if(quit||release)continue;
                if(direct&&(motor==0||motor==2||check&&motor!=1)){
                    motor=Dynamics.wheelMotor(link)==1?1:-1;
                    GD.Print("MX motor ",motor==1?"ready":"unavailable");
                }
                if(quit||release)continue;
                int item=Interlocked.Exchange(ref pending,0);
                bool testing=Interlocked.Exchange(ref test,0)!=0;
                long now=Clock;
                if(item<0||testing||!direct)pattern.Clear();
                // A load tap may wake an idle mouse. If grip is still lost
                // when that call returns, deliver the higher priority warning.
                long age=now-Interlocked.Read(ref posted);
                if(item>0&&direct&&(age<100||item==liveGrip&&age<500))
                    pattern.Begin((Rhythm.Cue)item,now);
                var beat=pattern.Due(now);
                if(pattern.Active==Rhythm.Cue.None&&beat==Rhythm.Cue.None&&Interlocked.Read(ref playingUntil)==long.MaxValue)
                    Interlocked.Exchange(ref playingUntil,0);
                if(direct&&(testing||beat!=Rhythm.Cue.None)){
                    int waveform=testing?1:Rhythm.Wave(beat);
                    Interlocked.Exchange(ref playingUntil,long.MaxValue);
                    bool ok=motor==1&&Dynamics.wheelPulse(link,waveform)==1;
                    long reply=Clock;
                    if(ok)pattern.Acknowledged(now,reply);
                    Interlocked.Exchange(ref playingUntil,ok&&pattern.Active!=Rhythm.Cue.None?long.MaxValue:reply+130);
                    if(!ok){pattern.Clear();motor=-1;}
                    if(testing)Interlocked.Exchange(ref notice,ok?1:-1);
                    if(!ok&&request==0&&!bound){Close();motor=-1;continue;}
                }
                int target=request;
                if(quit||release||target==0||target==confirmed)continue;
                int applied=target==FreeSpin?Dynamics.wheelFreeSpin(link):Dynamics.wheelTorque(link,target);
                if(applied!=1){Close(-2);continue;}
                if(confirmed==0)Interlocked.Exchange(ref status,1);
                confirmed=target;
                if(Diagnostics)GD.Print("MX wheel readback ",target==FreeSpin?"free spin":target+"%");
                // Only mode changes send a wheel command. Pedal input never does.
            }
        }catch(Exception e){GD.Print("MX worker ",e.Message);Close(-2);}
        finally{Close();}
    }
    public void Dispose(){
        if(quit)return;
        quit=true;changed.Set();worker?.Join();changed.Dispose();
    }
}
