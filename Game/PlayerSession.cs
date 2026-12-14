using System;
using Godot;
using static System.MathF;

public partial class Passo
{
    readonly DriveMouse pedals=new();
    readonly RoadFeedback feedback=new();
    readonly WheelForce force=new();
    TimeAttack attack;
    bool boardPause,feedbackCheck,mouseCheck;
    string mouseInput="Move the mouse to steer";
    int mouseFlags,previewCue,loggedSignals;
    int loggedBeats;
    bool captureFeel;
    // Both entry points write the exact flag sampled by the car and lap timer.
    // The panel does not keep a second copy of the assist setting.
    void ToggleTraction(bool thumb){
        if(thumb&&paused)return;
        controls.Tc^=1;Remember(prefs with{Traction=controls.Tc==1});
        string text=controls.Tc==1?"Traction control   On":"Traction control   Off";
        Alert(text);
        if(mouseCheck){
            mouseInput=text;
            if(thumb)mouseFlags|=256;
        }
        if(thumb)GD.Print("MX panel ",Fleet.Code," TC ",controls.Tc);
    }
    void PreviewTyre(){
        if(!mouseCheck){
            feedback.Tyres.Show=!feedback.Tyres.Show;
            Remember(prefs with{TyreDisplay=feedback.Tyres.Show});
            Alert(feedback.Tyres.Show?"Tyre and acceleration display on":"Tyre display off");return;
        }
        if(paused){Alert("Resume to preview feedback");return;}
        if(feedback.Mode!=2){Alert("Choose Driving with F5");return;}
        if(feedback.Device!=1&&!force.MotorReady){Alert("Press F6 to connect the mouse first");return;}
        ReadOnlySpan<Rhythm.Cue> demos=[Rhythm.Cue.Coast,Rhythm.Cue.Accel,Rhythm.Cue.Load,
            Rhythm.Cue.Front,Rhythm.Cue.Rear,Rhythm.Cue.Brake];
        var cue=demos[previewCue%demos.Length];
        if(!feedback.Play(cue,true))return;
        previewCue=previewCue%demos.Length+1;
        Alert(previewCue+" / "+demos.Length+"    ·    "+Rhythm.Name(cue));
    }
    float pedalPercent=>pedals.Pedal;
    double retry;
    void InitSession(){
        feedbackCheck=Array.Exists(args,x=>x=="--controls-check");
        feedback.Simulation=bench||scout;
        feedback.Link=force;
        mouseCheck=!feedback.Simulation&&Array.Exists(args,x=>x=="--mouse-check");
        force.Diagnostics=mouseCheck;
        captureFeel=bench&&Array.Exists(args,x=>x=="--feel-report");
        feedback.Tyres.Show=mouseCheck||captureFeel||prefs.TyreDisplay;
        if(!feedback.Simulation)feedback.Probe();
        GD.Print("Windows haptics ",feedback.Simulation?"test mode":feedback.Device.ToString());
        string data=bench||scout?System.IO.Path.Combine(path,"test-times"):ProjectSettings.GlobalizePath("user://times-v1-SP41");
        bool timed=Array.Exists(args,x=>x=="--time-attack")||
            (prefs.Timed&&!Array.Exists(args,x=>x.StartsWith("--start=")||x=="--free-drive"||x=="--mouse-check"));
        attack=new TimeAttack(data){Enabled=timed};
        attack.Ghost.Visible=prefs.ShowGhost;
        foreach(var code in Fleet.Codes)attack.Get(code);
        if(attack.Enabled)startIndex=0;
    }
    void Scoreboard(){
        if(attack.Board){
            attack.Board=false;
            if(boardPause&&paused)TogglePause();
            boardPause=false;return;
        }
        attack.Board=true;boardPause=!paused;
        if(!paused)TogglePause();
    }
    void RunTimer(in RailHit hit){
        if(!attack.Enabled)return;
        Station here=track.Road[station];
        double d=station*track.Ds+here.Along(state.X,state.Z);
        bool off=hit.Impulse>0||Abs(here.Side(state.X,state.Z))>4.65f;
        if(attack.Tick(d,Dynamics.Dt,controls.Throttle>.005f||state.Speed>.35f,off,controls.Auto,controls.Abs+2*controls.Tc+4*controls.Stability,state)){
            GD.Print("Timed ",Fleet.Code," ",attack.Notice);
        }
    }
    void Button(InputEventMouseButton b){
        pedals.FreeWheel=force.FreeStart;
        if(!b.Pressed){pedals.Release(b.ButtonIndex);return;}
        if(paused){if(b.ButtonIndex==MouseButton.Left)TogglePause();return;}
        ulong now=Time.GetTicksMsec();
        if(mouseCheck){
            string prev=mouseInput;
            (mouseInput,int bit)=b.ButtonIndex switch{
                MouseButton.WheelUp=>("Main wheel up",1),
                MouseButton.WheelDown=>("Main wheel down",2),
                MouseButton.Middle=>("Coast",4),
                MouseButton.WheelLeft=>("Thumb wheel left",8),
                MouseButton.WheelRight=>("Thumb wheel right",8),
                MouseButton.Xbutton1=>("Back",16),
                MouseButton.Xbutton2=>("Forward",32),
                MouseButton.Left=>("Brake",64),
                MouseButton.Right=>("Steering centred",128),
                _=>(prev,0)
            };
            mouseFlags|=bit;
            if(prev!=mouseInput)GD.Print("MX input ",mouseInput);
        }
        switch(b.ButtonIndex){
            case MouseButton.Right:mouse=0;break;
            case MouseButton.Left:
                if(!FrontHeld){pedals.Coast(now);pedals.Brake=true;}
                break;
            case MouseButton.Middle:pedals.Coast(now,true);feedback.Centre();break;
            case MouseButton.Xbutton1:
                if(controls.Auto==0)controls.Request=-1;
                else pedals.Clutch=true;
                break;
            case MouseButton.Xbutton2:
                if(controls.Auto==0)controls.Request=1;
                else if(!pedals.Brake){
                    if(pedalPercent<0)pedals.Coast(now);
                    pedals.Boost=true;
                }
                break;
            case MouseButton.WheelLeft:case MouseButton.WheelRight:
            case MouseButton.WheelUp:case MouseButton.WheelDown:
                bool thumb=b.ButtonIndex is MouseButton.WheelLeft or MouseButton.WheelRight;
                int dir=b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelRight?1:-1;
                var edge=pedals.Turn(dir,b.Factor>0?b.Factor:1,b.ShiftPressed,b.CtrlPressed,thumb,now);
                if(edge==DriveMouse.Edge.Centre||edge==DriveMouse.Edge.Cross)feedback.Centre();
                break;
        }
    }
    void SessionUpdate(float delta){
        pedals.Flash=Max(0,pedals.Flash-delta);
        if(!paused&&!scout)feedback.Motion(state);
        if(captureFeel&&feedback.Tyres.Count!=loggedSignals){
            var tyre=feedback.Tyres;loggedSignals=tyre.Count;
            GD.Print(FormattableString.Invariant($"FEEL {clock:F3} {tyre.Last} {state.Speed*3.6f:F1} {tyre.Accel:F3} {tyre.Effort:F3} {tyre.Front:F3} {state.Ay/9.80665f:F3}"));
        }
        if(captureFeel&&feedback.Events!=loggedBeats){
            loggedBeats=feedback.Events;
            GD.Print(FormattableString.Invariant($"RHYTHM {clock:F3} {feedback.Last} {controls.Tc} {state.TcScale:F3}"));
        }
        if(!bench&&!scout&&force.Frame(paused,feedback.Direct) is string status)Alert(status);
        hud.MouseCheck=mouseCheck;hud.MouseInput=mouseInput;hud.MouseFlags=mouseFlags;
        SaveDriver();
        if(attack.Service(clock>=retry))retry=clock+2;
    }
}
