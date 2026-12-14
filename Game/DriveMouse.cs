using System;
using Godot;
using static System.MathF;

// The virtual pedal has a single signed set point. Fine wheel clicks can be
// fractional on Windows. Preserve them until the value hits an actual stop.
public sealed class DriveMouse
{
    public float Pedal {get;private set;}
    public bool Catch=true, Clutch, Boost, Brake, FreeWheel;
    public float Flash;
    ulong neutralUntil;
    int lastMotion;
    bool middle;
    public void Clear(){
        Pedal=0;Clutch=Boost=Brake=middle=false;
        neutralUntil=0;lastMotion=0;Flash=0;
    }
    public void Coast(ulong now,bool press=false){
        Pedal=0;Boost=false;middle=press;
        if(press){Flash=.52f;neutralUntil=now+175;lastMotion=0;}
    }
    public void Release(MouseButton key){
        if(key==MouseButton.Left)Brake=false;
        if(key==MouseButton.Middle)middle=false;
        if(key==MouseButton.Xbutton1)Clutch=false;
        if(key==MouseButton.Xbutton2)Boost=false;
    }
    public enum Edge { None, Centre, Limit, Cross }
    public Edge Turn(int direction,float increments,bool fine,bool fast,bool thumb,ulong now){
        if(increments<=0||!float.IsFinite(increments))return Edge.None;
        if(middle||Brake||Boost){
            if(FreeWheel&&!thumb&&Pedal==0){neutralUntil=now+180;lastMotion=0;}
            return Edge.None;
        }
        bool latch=Catch&&!fast&&!fine&&!thumb;
        // Stop a coasting wheel from leaking small residual scroll messages.
        // Reversing the wheel lets the driver leave the stop immediately.
        if(latch&&now<neutralUntil&&(lastMotion==0||direction==lastMotion)){
            // Keep the coast stop while an unlatched wheel winds down.
            neutralUntil=FreeWheel?Math.Max(neutralUntil,now+180):now+82;
            return Edge.None;
        }
        neutralUntil=0;
        float before=Pedal;
        float amount=(fine||thumb?1:fast?20:5)*increments;
        float target=Math.Clamp(before+direction*amount,-100,100);
        if(Abs(target)<.001f)target=0;
        bool crossed=(before>0&&target<=0)||(before<0&&target>=0);
        if(crossed&&latch){
            Pedal=0;Flash=.54f;lastMotion=direction;neutralUntil=now+(FreeWheel?180UL:112UL);
            return Edge.Centre;
        }
        Pedal=target;
        if(crossed){Flash=target==0?.48f:0;return Edge.Cross;}
        if(Abs(target)==100&&before!=target)return Edge.Limit;
        return Edge.None;
    }
}

// A rhythm is identified by spacing and tap count. All times in milliseconds.
// Both Windows and the MX worker run this same single-voice scheduler.
public sealed class Rhythm
{
    public enum Cue { None, Coast, Accel, Front, Rear, Brake, Impact, Load }
    static readonly int[][] beats=[[],[0],[0,340],[0,115,230],[0,108,415,523],[0,82,164,246,328],[0],[0]];
    static readonly string[] labels=["","Coast    ·    one tap","Acceleration    ·    two spaced taps",
        "Front grip    ·    three taps","Rear slide    ·    two pairs","Braking    ·    five quick taps","Impact","Steering load    ·    soft tap"];
    public static string Name(Cue cue)=>labels[(int)cue];
    public static ReadOnlySpan<int> Times(Cue cue)=>beats[(int)cue];
    public static int Rank(Cue cue)=>cue switch{
        Cue.Impact=>7,Cue.Rear=>6,Cue.Front=>5,Cue.Brake=>4,Cue.Load=>3,Cue.Coast=>2,Cue.Accel=>1,_=>0
    };
    public static int Wave(Cue cue)=>cue switch{
        Cue.Impact or Cue.Rear=>2,Cue.Coast=>12,Cue.Brake or Cue.Load=>4,_=>0
    };
    public static int Duration(Cue cue)=>Times(cue)[^1]+180;
    long at;
    int index;
    public Cue Active {get;private set;}
    public void Clear(){Active=Cue.None;index=0;}
    public void Begin(Cue cue,long now){Active=cue;at=now;index=0;}
    // A sleeping radio can acknowledge the first tap several hundred ms
    // late. Keep the next interval intact, without replaying a backlog.
    public void Acknowledged(long sent,long reply){
        if(Active!=Cue.None&&reply-sent>45)at+=reply-sent;
    }
    public int Wait(long now)=>Active==Cue.None?-1:(int)Math.Clamp(at-now,0,1000);
    public Cue Due(long now){
        var cue=Active;
        if(cue==Cue.None||now<at)return Cue.None;
        // A late Bluetooth wake must never squeeze overdue taps together.
        if(now-at>70&&index>0){Clear();return Cue.None;}
        var pattern=Times(cue);
        if(++index==pattern.Length)Clear();
        else at=now+pattern[index]-pattern[index-1];
        return cue;
    }
}

public sealed class RoadFeedback
{
    public readonly TyreSignals Tyres=new();
    readonly Rhythm windows=new();
    public int Mode=2;
    public WheelForce Link;
    public bool Direct=>Device!=1&&Mode!=0&&!Simulation;
    public string Route=>Simulation?"Test":Mode==0?"Off":Device==1?"Windows":Link?.MotorLabel??"Idle";
    public bool Simulation;
    public int Device {get;private set;}
    public string Label=>Mode==0?"Off":Mode==1?"Coast only":"Driving";
    public int Events {get;private set;}
    public Rhythm.Cue Last {get;private set;}
    long checkAt,until,accelAfter,brakeAfter,gripAfter,loadAfter;
    bool abs;
    static unsafe int Send(int shape,float level)=>Dynamics.mouseHaptic(shape,level);
    public void Cancel(){
        windows.Clear();Link?.CancelPulses();until=0;Last=Rhythm.Cue.None;
    }
    public void Reset(){
        abs=false;accelAfter=brakeAfter=gripAfter=loadAfter=0;Cancel();Tyres.Reset();
    }
    public void Probe(){
        Device=Send(0,0);
        checkAt=System.Environment.TickCount64+4000;
    }
    public string Test(){
        Cancel();Probe();
        if(Mode==0)return "Haptics are off    ·    F5 to enable";
        int result=Device==1?Send(1,.94f):Device;
        if(result!=2&&Link!=null&&!Simulation){
            Device=0;Link.TestMotor();
            return "Testing MX haptics…";
        }
        return result==2?"Windows accepted the pulse":"No haptic device detected";
    }
    public void Pump(){
        var cue=windows.Due(System.Environment.TickCount64);
        if(cue==Rhythm.Cue.None||Mode==0||Simulation)return;
        int shape=cue switch{Rhythm.Cue.Coast=>1,Rhythm.Cue.Rear or Rhythm.Cue.Impact=>3,_=>2};
        if(Send(shape,cue==Rhythm.Cue.Load?.35f:cue==Rhythm.Cue.Brake?.62f:.92f)!=2){
            windows.Clear();Device=0;checkAt=System.Environment.TickCount64+1800;
        }
    }
    public bool Play(Rhythm.Cue cue,bool preview=false){
        if(Mode==0||cue==Rhythm.Cue.None||Mode==1&&cue!=Rhythm.Cue.Coast)return false;
        long now=Simulation?Tyres.Milliseconds:System.Environment.TickCount64;
        // A BLE wake can extend a train past its nominal duration. Protect
        // the actual final tap as well, even if the simulation has moved on.
        bool busy=now<until||(Direct&&Link!=null&&Link.Playing);
        if(busy&&(preview||Rhythm.Rank(cue)<=Rhythm.Rank(Last)))return false;
        if(!preview){
            if(Mode==2&&(cue is Rhythm.Cue.Coast or Rhythm.Cue.Accel)&&
               (Tyres.Scrubbing||Tyres.RearLoose||now<gripAfter))return false;
            if(cue==Rhythm.Cue.Load){
                if(now<loadAfter||now<gripAfter||Tyres.Scrubbing||Tyres.RearLoose)return false;
                loadAfter=now+2200;
            }
            if(cue==Rhythm.Cue.Accel&&now<accelAfter)return false;
            if(cue==Rhythm.Cue.Brake&&now<brakeAfter)return false;
            if(cue is Rhythm.Cue.Front or Rhythm.Cue.Rear){
                if(now<gripAfter&&!(cue==Rhythm.Cue.Rear&&Last==Rhythm.Cue.Front))return false;
                gripAfter=now+1250;
            }
        }
        if(cue==Rhythm.Cue.Accel)accelAfter=now+1900;
        if(cue==Rhythm.Cue.Brake)brakeAfter=now+1450;
        until=now+Rhythm.Duration(cue);Last=cue;Events++;
        if(Simulation)return true;
        if(Direct&&Link!=null&&Link.MotorReady){Link.Play(cue);return true;}
        if(Device<=0&&now>=checkAt)Probe();
        if(Device!=1)return false;
        windows.Begin(cue,now);Pump();return true;
    }
    public void Centre()=>Play(Rhythm.Cue.Coast);
    public void Impact(float closing){if(closing>2)Play(Rhythm.Cue.Impact);}
    public void Motion(in CarState s){
        bool unlocking=s.Speed>3&&s.Brake>.08f&&Min(Min(s.FL.AbsScale,s.FR.AbsScale),Min(s.RL.AbsScale,s.RR.AbsScale))<.69f;
        var signal=Tyres.Take();
        if(Direct)Link?.GripState(Tyres.Scrubbing,Tyres.RearLoose);
        if(Mode==2){
            if(signal==TyreSignals.Event.RearSlide)Play(Rhythm.Cue.Rear);
            else if(signal==TyreSignals.Event.FrontScrub)Play(Rhythm.Cue.Front);
            else if(unlocking&&!abs||signal==TyreSignals.Event.Braking)Play(Rhythm.Cue.Brake);
            else if(signal==TyreSignals.Event.Loaded)Play(Rhythm.Cue.Load);
            else if(signal is TyreSignals.Event.Drive or TyreSignals.Event.Surge)Play(Rhythm.Cue.Accel);
        }
        abs=unlocking;
        Pump();
    }
}

// Telemetry and tactile events are downstream of the tyre solver. Values are
// sampled on the fixed clock. No hardware calls, allocations or time queries here.
public sealed class TyreSignals
{
    public enum Event { None, TurnIn, Loaded, FrontScrub, Recovery, RearSlide, Drive, Surge, Braking }
    public float Effort {get;private set;}
    public float Front {get;private set;}
    public float Scrub {get;private set;}
    public float Balance {get;private set;}
    public float Accel {get;private set;}
    public bool Scrubbing {get;private set;}
    public bool RearLoose {get;private set;}
    public Event Last {get;private set;}
    public int Count {get;private set;}
    public bool Show;
    public long Milliseconds=>(long)tick*5/2;
    float corner,rearSlip;
    int loadStage,driveStage,tick,rearm,repeat,next,lastAt,expires,lightTicks,coastTicks,recoveryUntil;
    Event pending;
    public string Status=>Last!=Event.None&&tick-lastAt<340?Caption(Last):"Tyre feedback";
    public static string Caption(Event e)=>e switch{
        Event.TurnIn=>"Front tyres loading",Event.Loaded=>"Steering loaded",
        Event.FrontScrub=>"Front grip limit",Event.Recovery=>"Front grip returning",
        Event.RearSlide=>"Rear sliding",Event.Drive=>"Accelerating",Event.Surge=>"Strong acceleration",
        Event.Braking=>"Hard braking",_=>"Tyre feedback"
    };
    public void Reset(){
        Effort=Front=Accel=Scrub=Balance=corner=rearSlip=0;
        loadStage=driveStage=tick=rearm=repeat=next=lastAt=expires=Count=0;
        lightTicks=coastTicks=recoveryUntil=0;
        Scrubbing=RearLoose=false;Last=pending=Event.None;
    }
    public static int Rank(Event e)=>e switch{
        Event.RearSlide=>5,Event.FrontScrub=>4,Event.Recovery=>3,
        Event.Loaded or Event.TurnIn=>2,Event.None=>0,_=>1
    };
    void Mark(Event e,int gap){
        if(tick<next&&Rank(e)<3)return;
        if(tick<=expires&&Rank(e)<Rank(pending))return;
        pending=Last=e;Count++;lastAt=tick;expires=tick+40;next=tick+gap;
    }
    public Event Take(){
        Event value=tick<=expires?pending:Event.None;
        pending=Event.None;
        return value;
    }
    static float Combined(in Wheel w){
        float x=w.Slip/.115f,y=w.Angle/.124f;
        return Sqrt(x*x+y*y);
    }
    // Dimensionless approximation of pneumatic trail falloff. This is a cue
    // for the rise and release of effort, never a calibrated steering torque.
    static float Trail(float u)=>1/(1+1.95f*u*u);
    public void Sample(in CarState s,Vector3 forces){
        tick++;
        float a=Combined(s.FL),b=Combined(s.FR);
        float load=Max(500,s.FL.Load+s.FR.Load);
        float effort=Abs(forces.X*Trail(a)+forces.Y*Trail(b))/Max(500,forces.Z);
        float lateral=Abs(s.FL.Angle*s.FL.Load+s.FR.Angle*s.FR.Load)/(.124f*load);
        float back=Abs(s.RL.Angle*s.RL.Load+s.RR.Angle*s.RR.Load)/(.120f*Max(500,s.RL.Load+s.RR.Load));
        // 400 Hz single-pole filters. Reject single-tick slip and suspension spikes.
        Effort+=.061f*(effort-Effort);
        Front+=.068f*((a*s.FL.Load+b*s.FR.Load)/load-Front);
        corner+=.068f*(lateral-corner);
        rearSlip+=.068f*(back-rearSlip);
        Accel+=.034f*(s.Ax/9.80665f-Accel);
        // Front tread noise grows ahead of peak slip. Weight by vertical load
        // and lateral slip, so ABS in a straight line never plays this layer.
        float sideSlip=(Abs(s.FL.Angle)*s.FL.Load+Abs(s.FR.Angle)*s.FR.Load)/(.124f*load);
        float tread=Mathf.SmoothStep(.245f,.93f,sideSlip)*Mathf.SmoothStep(4,14,s.U)
            *Mathf.SmoothStep(600,2400,load);
        Scrub+=(tread-Scrub)*(tread>Scrub?.079f:.024f);
        Balance+=.039f*((s.FR.Load-s.FL.Load)/load-Balance);
        if(s.U<4){
            Scrubbing=RearLoose=false;loadStage=driveStage=0;recoveryUntil=0;pending=Event.None;
            return;
        }
        // Short unloads over a crest must not restart the same turn or launch.
        if(load<1000){pending=Event.None;return;}
        bool oldRear=RearLoose,oldFront=Scrubbing;
        RearLoose=rearSlip>(oldRear?.68f:.97f)&&rearSlip>corner+(oldRear?.015f:.12f);
        // Warn on the rising shoulder of the slip curve. Hysteresis excludes
        // short oscillations around the threshold and straight-line braking.
        Scrubbing=Front>(oldFront?.59f:.78f)&&corner>(oldFront?.31f:.48f);
        if(RearLoose||Scrubbing){
            recoveryUntil=0;
            if((!oldRear&&RearLoose)||(!oldFront&&!oldRear&&Scrubbing)||
               (tick>=repeat&&(RearLoose?rearSlip>.97f:Front>.88f))){
                Mark(RearLoose?Event.RearSlide:Event.FrontScrub,88);
                repeat=tick+(RearLoose?158:136);
            }
            loadStage=2;rearm=tick+90;
        }else{
            if(oldFront&&!oldRear)recoveryUntil=tick+95;
            if(tick<=recoveryUntil&&tick-lastAt>=72&&corner>.25f&&Effort>.19f){
                Mark(Event.Recovery,98);recoveryUntil=0;
            }
            lightTicks=Effort<.13f||corner<.07f?lightTicks+1:0;
            if(lightTicks>=44)loadStage=0;
            else if(loadStage==2&&Effort<.24f)loadStage=1;
            if(tick>=rearm&&tick>=next&&corner>.09f){
                if(loadStage<2&&corner>.32f&&Effort>.31f&&Front<.76f){
                    loadStage=2;Mark(Event.Loaded,88);
                }
                else if(loadStage==0&&Effort>.28f){loadStage=1;Mark(Event.TurnIn,84);}
            }
        }
        // Acceleration is the simulated vehicle response, not pedal position.
        // Avoid chatter during shifts, cornering, TC cuts and ABS intervention.
        coastTicks=Accel<.12f&&Accel>-.24f?coastTicks+1:0;
        if(coastTicks>=56)driveStage=0;
        if(tick<next||RearLoose||Scrubbing||corner>.16f||Effort>.26f||s.Shift>0||s.TcScale<.8f)return;
        if(Accel<-.58f&&s.Brake>.32f&&driveStage!=-1){driveStage=-1;Mark(Event.Braking,118);}
        else if(Accel>.55f&&s.Throttle>.36f&&driveStage<2){driveStage=2;Mark(Event.Surge,108);}
        else if(Accel>.23f&&s.Throttle>.15f&&driveStage<=0){driveStage=1;Mark(Event.Drive,76);}
    }
}
