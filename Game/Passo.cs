using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Godot;
using static System.MathF;
using V=Godot.Vector3;
using IO=System.IO;

public partial class Passo : Node3D
{
    readonly Pass track=new();
    CarState state;
    Controls controls=new(){Auto=1,Abs=1,Tc=1,Stability=1,Smoothing=.074f};
    Coupe rs;
    Scenery scenery;
    Node3D vehicleRoot;
    bool cycleCheck;
    int pending=-1;
    void ChangeCar(int id){
        if(id==Fleet.Id){Alert(Fleet.Name);return;}
        if(!paused&&state.Speed>.33f){Alert("Stop or pause to change cars");return;}
        var root=new Node3D();
        AddChild(root);
        int old=Fleet.Id;
        sound.Park();
        try {
            Fleet.Activate(id);
            var next=new Coupe(root,scenery);
            weather.Change(next);
            rs=next;
        }catch(Exception error){
            Fleet.Activate(old);
            root.QueueFree();
            GD.PushError(error.ToString());
            Alert("Could not load "+Fleet.Titles[id]);return;
        }
        vehicleRoot.Hide();vehicleRoot.QueueFree();vehicleRoot=root;
        cabin.SelectModel();
        Reset(attack.Enabled?0:station);
        Remember(prefs with{Car=Fleet.Code});laps=0;
        Alert($"{Fleet.Name}     /     {Fleet.Engines[id]}");
    }
    Soundscape sound;
    Instruments hud;
    readonly SenderPack senders=new();
    Cabin cabin;
    Weather weather;
    int startIndex;
    Camera3D cam;
    DirectionalLight3D daylight;
    Shutter shutter;
    readonly CameraAttributesPractical opticsFocus=new(){
        DofBlurFarDistance=8.55f,DofBlurFarTransition=22.8f,DofBlurAmount=.073f
    };
    bool focused;
    ShaderMaterial optics;
    ColorRect finish;
    bool lensOn=true,inertia=true;
    Vector2 gOffset,gRate;
    float travelBack,flow,lookIn,heave;
    // Keep the aim near the direction of travel. Only the driver's head
    // moves relative to the cabin, so the sightline survives rapid corrections.
    static float FlowAt(float speed)=>Mathf.SmoothStep(5,52,speed);
    static float LookAtTurn(float yawRate,float speed)=>Math.Clamp(yawRate*.091f,-.049f,.049f)*Mathf.SmoothStep(4,16,speed);
    // Critically damped head/boom response, evaluated on every physics tick.
    // X is forward acceleration and Y is rightward acceleration, both in g.
    void CameraLoad(){
        float t=(float)Dynamics.Dt;
        flow+=(FlowAt(state.Speed)-flow)*.0124f;
        lookIn+=(LookAtTurn(state.YawRate,state.Speed)-lookIn)*.0215f;
        // Remove road grade before feeding suspension travel to the head.
        float vertical=state.Vy-state.U*track.Road[station].Grade;
        heave+=(Math.Clamp(vertical,-.84f,.84f)-heave)*.035f;
        float load=Mathf.SmoothStep(0,.97f,state.Speed)/9.80665f;
        var target=new Vector2(Math.Clamp(state.Ax*load,-1.22f,1.07f),Math.Clamp(state.Ay*load,-1.37f,1.37f));
        float omega=17.8f;
        var error=gOffset-target;
        var v=gRate+omega*error;
        float decay=Exp(-omega*t);
        gRate=(gRate-v*(omega*t))*decay;
        gOffset=target+(error+t*v)*decay;
    }
    float exposureTime;
    int station, camera, frames, impacts, steps, laps;
    float mouse, sensitivity=1, camYaw, camPitch, camRoll, grit, messageTime, lapTime, totalTravel;
    double accumulator,clock;
    bool touring,photos,rig,crash,invalidLap, verify, film, record, preview, paused, useMouse, help, noHud, scout, bench, started, finished;
    string message="",path;
    readonly int[] checkpoints={0,0,270,655,940,1250,1675,2140,2550,3050,3530,0,1510,1770,2100,1940,404,1675,2600,3070,620,1550,0,0,1580,620,425,2600,94,762,1025,515,3125,691,2907,217,2952};
    int[] inspection={22,23,20,24,1,21,11,12,0,16,18,25,26,27,28,29,30,31,32,33,34,35,36};
    bool panels,interiorCheck,glassCheck;
    readonly List<FrameLog> timings=new(36000);
    ulong sampleTime,firstTick,postFrame,updateStart,updateEnd;
    bool stallCheck,lightCheck,shadowTest;
    float inputMagnitude;
    int benchmarkFrames;
    float duration=36;
    float damageShake,damageClock;
    Debris fragments;
    Tracks marks;
    int impactFrame=-1;
    string[] args;
    public override void _Ready()
    {
        GetTree().AutoAcceptQuit=false;
        args=OS.GetCmdlineUserArgs();
        cycleCheck=Array.Exists(args,x=>x=="--cycle-check");
        verify=Array.Exists(args,x=>x=="--verify");
        touring=Array.Exists(args,x=>x=="--touring");
        rig=Array.Exists(args,x=>x=="--rig");photos=Array.Exists(args,x=>x=="--photos");
        crash=rig||Array.Exists(args,x=>x=="--crash");
        film=Array.Exists(args,x=>x=="--film");
        record=Array.Exists(args,x=>x=="--record");
        bench=verify||film||Array.Exists(args,x=>x=="--bench");
        stallCheck=bench&&record&&Array.Exists(args,x=>x=="--stall-check");
        if(Array.Exists(args,x=>x=="--inside"))camera=2;
        interiorCheck=Array.Exists(args,x=>x=="--interior-check");
        glassCheck=Array.Exists(args,x=>x=="--glass-check");
        if(glassCheck)interiorCheck=true;
        preview=interiorCheck||Array.Exists(args,x=>x=="--cabin");
        panels=Array.Exists(args,x=>x=="--panels");
        if(Array.Exists(args,x=>x=="--garage-check")){panels=true;inspection=[1,20,16,0,11,12,21,25,29,30];}
        lightCheck=Array.Exists(args,x=>x=="--light-check");
        shadowTest=Array.Exists(args,x=>x=="--shadow-check");
        if(shadowTest)lightCheck=true;
        if(lightCheck){panels=true;inspection=[20,20,20,20,20,20];}
        scout=preview||panels||Array.Exists(args,x=>x=="--scout");
        path=OS.HasFeature("editor")?ProjectSettings.GlobalizePath("res://../Reports"):OS.GetExecutablePath().GetBaseDir()+"/../Reports";
        foreach(string a in args){
            if(a.StartsWith("--seconds="))duration=float.Parse(a[10..],System.Globalization.CultureInfo.InvariantCulture);
            if(a.StartsWith("--out="))path=a[6..];
            if(a.StartsWith("--start="))startIndex=track.Index(float.Parse(a[8..],System.Globalization.CultureInfo.InvariantCulture));
        }
        int selected=LoadDriver();
        try{Fleet.Activate(selected);}
        catch(Exception ex){
            GD.PushError("Check that the native physics library matches this build. "+ex);
            finished=true;SetProcess(false);SetProcessInput(false);GetTree().Quit(1);return;
        }
        if((scout||bench)&&Array.Exists(args,x=>x=="--offscreen"))DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.NoFocus,true);
        if(scout||bench){IO.Directory.CreateDirectory(path);DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);Engine.MaxFps=0;}
        else {Input.MouseMode=Input.MouseModeEnum.Captured;Engine.MaxFps=158;}
        Input.UseAccumulatedInput=false;
        GD.Print(RenderingServer.GetVideoAdapterName()," ",GetViewport().GetVisibleRect().Size," ",OS.GetProcessId());
        if(Array.Exists(args,x=>x=="--test1440")){
            GetWindow().ContentScaleSize=new Vector2I(2560,1440);
            GetWindow().ContentScaleMode=Window.ContentScaleModeEnum.Viewport;
        }
        GetViewport().TextureMipmapBias=-.31f;
        if(Array.Exists(args,x=>x=="--upscale"||x=="--test1440")||DisplayServer.WindowGetSize().Y>=1400){
            GetViewport().UseTaa=false;
            GetViewport().Scaling3DMode=Viewport.Scaling3DModeEnum.Fsr2;
            GetViewport().Scaling3DScale=.75f;
            GetViewport().FsrSharpness=.31f;
        }else if(DisplayServer.WindowGetSize().Y<=1080&&!Array.Exists(args,x=>x=="--native")){
            float sampleScale=1.15f;
            foreach(var arg in args) if(arg.StartsWith("--scale="))sampleScale=Mathf.Clamp(float.Parse(arg[8..],System.Globalization.CultureInfo.InvariantCulture),1,2);
            GetViewport().Scaling3DScale=sampleScale;
            GetViewport().UseTaa=Array.Exists(args,x=>x=="--taa");
            if(!GetViewport().UseTaa)GetViewport().ScreenSpaceAA=Viewport.ScreenSpaceAAEnum.Smaa;
        }
        GD.Print("Swapchain ",DisplayServer.WindowGetSize()," / scaling ",GetViewport().Scaling3DMode," ",GetViewport().Scaling3DScale);
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(),true);
        scenery=new Scenery(this,track);
        daylight=scenery.Sun;
        vehicleRoot=new Node3D();AddChild(vehicleRoot);
        rs=new Coupe(vehicleRoot,scenery);
        if(bench&&Array.Exists(args,a=>a=="--bake-shell"))rs.BakeShell(path);
        cabin=new Cabin(this,senders);
        sound=new Soundscape(this,record);
        if(bench&&record&&Array.Exists(args,x=>x=="--quiet-device"))AudioServer.SetBusVolumeDb(0,-79);
        cam=new Camera3D{CullMask=31,Near=.08f,Far=1800,Fov=52,Current=true};
        AddChild(cam);
        shutter=new Shutter();
        cam.Attributes=opticsFocus;
        cam.Compositor=new Compositor{CompositorEffects=new Godot.Collections.Array<CompositorEffect>{shutter}};
        optics=Scenery.Shader("Optics");
        lensOn=prefs.Finish&&!Array.Exists(args,x=>x=="--clean");
        inertia=prefs.Inertia&&!Array.Exists(args,x=>x=="--fixed-camera");
        finish=new ColorRect{Material=optics,MouseFilter=Control.MouseFilterEnum.Ignore,Visible=lensOn};
        AddChild(finish);
        finish.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        if(GetViewport().Scaling3DMode==Viewport.Scaling3DModeEnum.Fsr2)
            optics.SetShaderParameter("clarity",.42f);
        fragments=new Debris(this,track);marks=new Tracks(this,track);
        weather=new Weather(this,scenery,rs,cabin,sound);
        InitSession();
        hud=new Instruments{Course=track,Trial=attack,Pedals=pedals,Feedback=feedback,Force=force};AddChild(hud);
        Reset(startIndex);
        if(DisplayServer.GetName()!="headless"){
            // Retire temporary import buffers and promote the live scene before
            // the first lap. Keep normal background collections available.
            GC.Collect(GC.MaxGeneration,GCCollectionMode.Forced,true);
            System.Runtime.GCSettings.LatencyMode=System.Runtime.GCLatencyMode.SustainedLowLatency;
        }
        RenderingServer.FramePostDraw+=AfterDraw;
        GD.Print("Scene ready");
    }
    void Reset(int index)
    {
        var s=track.Get(index);station=track.Wrap(index);
        state=new CarState{X=s.X,Z=s.Z,Y=s.H,Yaw=s.Yaw,Pitch=s.Grade,Roll=s.Bank,Gear=1,Rpm=Fleet.Idle,TcScale=1};
        camYaw=s.Yaw;camPitch=s.Grade;camRoll=s.Bank;
        gOffset=gRate=Vector2.Zero;flow=lookIn=heave=0;
        pedals.Clear();feedback.Reset();force.ClearPanel();loggedSignals=0;attack.Grid(Fleet.Code,track.Length);
        mouse=0;useMouse=false;controls.Steer=0;controls.Request=0;controls.Throttle=controls.Brake=0;accumulator=0;
        weather.Reset(station*track.Ds);fragments.Clear();marks.Clear();track.ClearRail();damageShake=damageClock=0;impactFrame=-1;
        for(int i=0;i<84;i++)Dynamics.Tick(ref state,new Controls{Auto=1,Tc=1,Abs=1,Smoothing=.12f},track.Sample(state,station,out grit));
        senders.Reset();started=false;invalidLap=station!=0;totalTravel=lapTime=0;
        attack.StartGhost(state,!invalidLap);
        if(bench&&attack.Ghost.Available)GD.Print("Loaded ghost ",Fleet.Code," ",attack.Ghost.Duration);
    }
    public override void _Notification(int what)
    {
        if(what==NotificationWMCloseRequest){Shutdown();return;}
        if(what==NotificationApplicationFocusOut&&!scout&&!bench&&IsNodeReady()){
            pedals.Clear();feedback.Cancel();force.Suspend();boardPause=false;paused=true;Input.MouseMode=Input.MouseModeEnum.Visible;
            Engine.MaxFps=15;SaveSession();
        }
    }
    void Alert(string text){message=text;messageTime=2.3f;}
    void TogglePause()
    {
        paused=!paused;if(paused){feedback.Cancel();force.Suspend();SaveSession();}pedals.Clear();controls.Request=0;
        if(!scout&&!bench)Engine.MaxFps=paused?36:158;
        if(!bench)Input.MouseMode=paused?Input.MouseModeEnum.Visible:Input.MouseModeEnum.Captured;
    }
    float orbit,orbitLift;
    bool inspecting;
    bool FrontHeld=>Held(Key.Tab)&&!scout&&(!bench||verify)&&camera!=2;
    public override void _Input(InputEvent ev)
    {
        if(finished||scout||bench&&!verify&&!cycleCheck)return;
        if(attack.Board){
            if(ev is InputEventKey {Pressed:true,Echo:false} press){
                if(press.Keycode is Key.J or Key.Escape or Key.P)Scoreboard();
                if(press.Keycode is Key.L or Key.Home){
                    Scoreboard();attack.Enabled=true;Remember(prefs with{Timed=true});Reset(0);
                    if(paused)TogglePause();
                }
            }
            return;
        }
        if(ev is InputEventMouseMotion m && !paused){
            if(pedals.Clutch||SteeringKey()!=0)return;
            // A parked inspection drag never changes the held steering angle.
            if(FrontHeld&&state.Speed<1.5f&&(m.ButtonMask&MouseButtonMask.Left)!=0){
                orbit+=m.ScreenRelative.X*.0056f;
                orbitLift=Math.Clamp(orbitLift-m.ScreenRelative.Y*.0041f,-1.5f,1.2f);
                inspecting=true;
                return;
            }
            if(Abs(m.ScreenRelative.X)>.001f){
                mouse=Math.Clamp(mouse+m.ScreenRelative.X*sensitivity/316f,-1,1);
                useMouse=true;
            }
        }
        if(ev is InputEventMouseButton b){Button(b);return;}
        if(ev is InputEventKey {Echo:false,Pressed:true,ShiftPressed:true,Keycode:Key.F10}){
            if(!feedback.Simulation||ProfileTest){
                if(paused)Alert("Resume to link the thumb panel");
                else{Alert(force.TogglePanel());Remember(prefs with{ThumbPanel=force.PanelEnabled});}
            }
            return;
        }
        // Key equivalents for Options+ profiles that reserve the thumb controls.
        if(ev is InputEventKey {Echo:false} extra&&extra.Keycode is Key.F8 or Key.F9 or Key.F10){
            if(!paused)Button(new InputEventMouseButton{Pressed=extra.Pressed,ButtonIndex=extra.Keycode switch{
                Key.F8=>MouseButton.Xbutton1,Key.F9=>MouseButton.Xbutton2,_=>MouseButton.Middle}});
            return;
        }
        if(ev is not InputEventKey {Pressed:true,Echo:false} k)return;
        if(k.Keycode>=Key.Key1&&k.Keycode<=Key.Key5){pending=(int)k.Keycode-(int)Key.Key1;return;}
        switch(k.Keycode){
            case Key.Escape: case Key.P:TogglePause();break;
            case Key.J:Scoreboard();break;
            case Key.G:
                attack.Ghost.Visible=!attack.Ghost.Visible;
                Remember(prefs with{ShowGhost=attack.Ghost.Visible});
                Alert(!attack.Ghost.Visible?"Ghost off":attack.Ghost.Available?"Ghost on":"Ghost on    ·    Complete a lap to record");
                break;
            case Key.L:
                attack.Enabled=!attack.Enabled;Remember(prefs with{Timed=attack.Enabled});
                if(attack.Enabled)Reset(0);
                else{if(attack.Moving)invalidLap=true;attack.Save();attack.StartGhost(state,!invalidLap);}
                help=false;if(attack.Enabled)messageTime=0;else Alert("Free drive");
                break;
            case Key.F4:pedals.Catch=!pedals.Catch;Remember(prefs with{NeutralCatch=pedals.Catch});Alert(pedals.Catch?"Neutral catch    On":"Neutral catch    Off");break;
            case Key.F5:feedback.Cancel();feedback.Mode=(feedback.Mode+1)%3;Remember(prefs with{Haptics=feedback.Mode});Alert("Haptics    "+feedback.Label);break;
            case Key.F7:
                if(!feedback.Simulation||ProfileTest){
                    if(k.ShiftPressed){Alert(force.Cycle());Remember(prefs with{LightClicks=force.Mode==WheelForce.Profile.Light});}
                    else{force.Toggle();Remember(prefs with{WheelControl=force.Armed});Alert(force.Armed?"MX    ·    "+force.ModeName+"    ·    Connecting":"MX wheel control off");}
                }
                break;
            case Key.Minus:case Key.KpSubtract:case Key.Equal:case Key.Plus:case Key.KpAdd:
                if(!feedback.Simulation||ProfileTest){
                    Alert(force.Adjust(k.Keycode is Key.Minus or Key.KpSubtract?-5:5));Remember(prefs with{Resistance=force.LightForce});
                }
                break;
            case Key.F6:
                if(k.ShiftPressed&&(!feedback.Simulation||ProfileTest))PreviewTyre();
                else Alert(feedback.Simulation?"Test mode":paused?"Resume to test haptics":feedback.Test());
                break;
            case Key.F1: help=!help;break;
            case Key.F2: lensOn=!lensOn;Remember(prefs with{Finish=lensOn});finish.Visible=lensOn;Alert(lensOn?"Camera finish   On":"Camera finish   Off");break;
            case Key.H:noHud=!noHud;Remember(prefs with{HideHud=noHud});break;
            case Key.F3: inertia=!inertia;Remember(prefs with{Inertia=inertia});Alert(inertia?"Camera inertia   On":"Camera inertia   Off");break;
            case Key.C:camera=(camera+1)%3;Remember(prefs with{Camera=camera});break;
            case Key.R:Reset(attack.Enabled?0:station);Alert(attack.Enabled?"New attempt    ·    Accelerate to start":"Repaired and back on course");break;
            case Key.Home:Reset(0);break;
            case Key.M:pedals.Boost=pedals.Clutch=false;controls.Auto^=1;Remember(prefs with{Automatic=controls.Auto==1});Alert(controls.Auto==1?"Automatic shifting":"Manual shifting");break;
            case Key.E:controls.Request=1;break;
            case Key.Q:controls.Request=-1;break;
            case Key.T:ToggleTraction(false);break;
            case Key.B:controls.Abs^=1;Remember(prefs with{Abs=controls.Abs==1});Alert(controls.Abs==1?"ABS   On":"ABS   Off");break;
            case Key.Y:controls.Stability^=1;Remember(prefs with{Stability=controls.Stability==1});Alert(controls.Stability==1?"Stability control   On":"Stability control   Off");break;
            case Key.Bracketleft:case Key.Bracketright:
                sensitivity=Math.Clamp(sensitivity+(k.Keycode==Key.Bracketleft?-.1f:.1f),.2f,3);
                Remember(prefs with{Sensitivity=sensitivity});
                Alert($"Sensitivity   {sensitivity:F1}×");break;
            case Key.Comma:case Key.Period:
                controls.Smoothing=Math.Clamp(controls.Smoothing+(k.Keycode==Key.Comma?-.015f:.015f),.022f,.36f);
                Remember(prefs with{Smoothing=controls.Smoothing});
                Alert($"Steering response   {controls.Smoothing*1000:F0} ms");break;
            case Key.Enter:
                if(paused)Shutdown();
                else if(mouseCheck){
                    mouseCheck=false;force.Diagnostics=false;help=false;
                    pedals.Clear();mouse=0;controls.Request=0;accumulator=0;
                    GD.Print("MX check completed, input flags ",mouseFlags);
                    Alert("Ready to drive");
                }
                break;
            case Key.V:
                var sync=ProfileTest?!prefs.VSync:DisplayServer.WindowGetVsyncMode()==DisplayServer.VSyncMode.Disabled;
                Remember(prefs with{VSync=sync});
                if(!ProfileTest)DisplayServer.WindowSetVsyncMode(sync?DisplayServer.VSyncMode.Enabled:DisplayServer.VSyncMode.Disabled);
                Alert(sync?"VSync   On":"VSync   Off");break;
            case Key.F11:
                bool full=ProfileTest?!prefs.Fullscreen:DisplayServer.WindowGetMode()==DisplayServer.WindowMode.Windowed;
                Remember(prefs with{Fullscreen=full});
                if(!ProfileTest)DisplayServer.WindowSetMode(full?DisplayServer.WindowMode.Fullscreen:DisplayServer.WindowMode.Windowed);
                break;
        }
    }
    static bool Held(Key key)=>Input.IsPhysicalKeyPressed(key);
    static int SteeringKey()=>(Held(Key.D)||Held(Key.Right)?1:0)-(Held(Key.A)||Held(Key.Left)?1:0);
    void SteerDriver(int key){
        // The keyboard temporarily owns the rack. The stored analogue angle
        // is independent and the normal steering response smooths handover.
        controls.Mouse=key==0&&useMouse?1:0;
        controls.Steer=controls.Mouse==1?mouse*(.49f+.51f*Abs(mouse)):key;
    }
    void InputDriver()
    {
        SteerDriver(SteeringKey());
        bool accelerate=Held(Key.W)||Held(Key.Up);
        bool brake=Held(Key.S)||Held(Key.Down)||Held(Key.Space);
        // Never restore an old wheel command when a keyboard pedal is released.
        if(accelerate||brake)pedals.Coast(Time.GetTicksMsec());
        brake|=pedals.Brake;
        accelerate|=pedals.Boost;
        if(attack.Enabled&&!attack.Moving&&!accelerate&&pedalPercent<=0)brake=true;
        controls.Throttle=brake?0:accelerate?1:Max(0,pedalPercent)*.01f;
        controls.Brake=brake?1:Max(0,-pedalPercent)*.01f;
    }
    // A lookahead controller drives the same pedals and steering rack for repeatable performance runs.
    void TestDriver()
    {
        if(rig){controls.Brake=impactFrame>=0?1:0;return;}
        if(crash){
            controls.Throttle=impactFrame<0?1:0;
            controls.Brake=impactFrame>=0&&frames-impactFrame>26?1:0;
            controls.Steer=clock>4.25&&impactFrame<0?1:0;
            return;
        }
        float speed=Max(1,state.U), look=Max(12,speed*.61f);
        var r=track.Get(station+(int)(look/track.Ds));
        float yaw=Atan2(r.X-state.X,r.Z-state.Z);
        float alpha=Mathf.AngleDifference(state.Yaw,yaw);
        float steer=Atan(2*(Dynamics.Front+Dynamics.Back)*Sin(alpha)/look)+.006f*state.YawRate;
        controls.Steer=Math.Clamp(steer/state.MaxSteer,-1,1);
        float target=63;
        for(int d=0;d<=230;d+=5){
            int index=track.Wrap(station+(int)(d/track.Ds));
            float k=Abs(track.Get(index).K);
            float limit=(1-.34f*Weather.Film(index*track.Ds))*(Fleet.Id switch{1=>.91f,2=>.87f,3=>.82f,4=>.67f,_=>1});
            target=Min(target,Sqrt(limit*(8.25f/Max(.001f,k)+Max(0,d-16)*15)));
        }
        controls.Throttle=Math.Clamp((target-speed)*.36f+.18f,0,1);
        controls.Brake=Math.Clamp((speed-target)*.55f,0,1);
        if(!Fleet.Original){
            // Apply maintenance throttle until the chassis is straightening.
            // This is only the repeatable test driver, never a player input filter.
            float slip=Abs((state.RL.Angle+state.RR.Angle)*.5f);
            float cap=1-.75f*Mathf.SmoothStep(.03f,.103f,slip);
            controls.Throttle=Min(controls.Throttle,cap);
        }
    }
    void Step()
    {
        int old=station;
        float before=state.Steer;
        var tyreForces=Dynamics.Tick(ref state,controls,track.Sample(state,station,out grit));
        feedback.Tyres.Sample(state,tyreForces);
        senders.Tick(state,weather.Rain);
        CameraLoad();
        if(firstTick==0 && Abs(state.Steer-before)>.0000001f)firstTick=Time.GetTicksUsec();
        controls.Request=0;steps++;
        station=track.Nearest(old,state.X,state.Z);
        var hit=track.Guard(ref state,station);
        if(hit.Closing>1.0f){
            if(impactFrame<0)impactFrame=frames;
            feedback.Impact(hit.Closing);
            impacts++;sound.Contact(hit.Closing);
            damageShake=Max(damageShake,Math.Clamp(hit.Delta*.012f,0,.119f));
            damageClock=0;
            fragments.Spawn(state,hit,station);weather.Impact(hit);
            if(bench)GD.Print(FormattableString.Invariant($"Rail {clock:F3} s at {station*track.Ds:F1} m closing {hit.Closing:F2} m/s loss {hit.Work*.001f:F2} kJ change {hit.Delta:F2} m/s deflection {state.Nose:F3} {state.Rear:F3} {state.LeftFront:F3} {state.RightFront:F3} {state.LeftRear:F3} {state.RightRear:F3}"));
        }
        if(hit.Impulse>0&&Abs(hit.Slide)>3) sound.Rub(Abs(hit.Slide),hit.Impulse);
        RunTimer(hit);
        if(!started&&state.Speed>.28f)started=true;
        if(started){
            lapTime+=(float)Dynamics.Dt;
            int travelled=track.Wrap(station-old+track.N/2)-track.N/2;
            totalTravel+=travelled*track.Ds;
            if(station<old-track.N/2 && invalidLap){
                invalidLap=false;lapTime=0;totalTravel=0;
                if(!attack.Enabled)attack.StartGhost(state);
            }
            else if(station<old-track.N/2 && totalTravel>.987f*track.Length){
                laps++;
                if(!attack.Enabled){
                    bool pb=attack.FinishFree(lapTime,state);
                    attack.StartGhost(state);
                    Alert($"Lap {laps}    {TimeAttack.TimeText(lapTime)}    "+(pb?"New free-drive PB":"Best    "+TimeAttack.TimeText(attack.FreeBest.Value)));
                }
                lapTime=0;totalTravel=0;
            }
            if(!attack.Enabled&&!invalidLap&&lapTime>0)
                attack.Ghost.Update(lapTime,totalTravel+track.Road[station].Along(state.X,state.Z),track.Length,state);
        }
    }
    void Camera(float dt)
    {
        var r=track.Road[station];
        float speed=state.Speed;
        float slip=Atan2(state.V,Max(4,Abs(state.U)));
        camYaw=Mathf.LerpAngle(camYaw,state.Yaw+.43f*slip,1-Exp(-dt*9.6f));
        camPitch=Mathf.Lerp(camPitch,state.Pitch*.42f+r.Grade*.58f,1-Exp(-dt*6));
        camRoll=Mathf.Lerp(camRoll,state.Roll,1-Exp(-dt*5.8f));
         
        var forward=new V(Sin(camYaw),0,-Cos(camYaw));
        var center=state.Position;
        float distance=camera==0?6.37f:7.78f;
        float elevation=camera==0?1.682f:3.49f;
        var force=inertia?gOffset:Vector2.Zero;
        var right=new V(Cos(camYaw),0,Sin(camYaw));
        float fore=force.X, sideLoad=force.Y;
        float rush=inertia?flow:0;
        travelBack=fore*(fore>0?.535f:.357f)*(camera==0?1:.73f);
        distance+=travelBack;
        elevation+=.056f*fore;
        rs.Update(state,r,camera,station*track.Ds);
        var ghost=scout?default:rs.ShowGhost(attack.Ghost,state.Position,camera);
        cabin.Update(camera==2,state,controls,attack.Enabled?(float)attack.Elapsed:lapTime,ghost);
        V eye=center-forward*distance+V.Up*(elevation-camPitch*distance)-right*(sideLoad*.165f);
        V aim=center+forward*5.1f+V.Up*(.36f+camPitch*5.1f);
        cam.Fov=(camera==0?44.5f:52)+Min(speed*.052f,4)+1.65f*rush+.78f*fore;
        bool frontAngle=FrontHeld;
        if(!frontAngle||speed>=1.5f||paused){orbit=orbitLift=0;inspecting=false;}
        bool portrait=scout&&(scoutIndex==1||scoutIndex>=16);
        bool focus=lensOn&&(frontAngle||portrait||touring&&camera==0);
        if(focus!=focused){opticsFocus.DofBlurFarEnabled=focus;focused=focus;}
        if(camera==2){
            var a=cabin.Frame.Basis;
            travelBack=.052f*fore+.016f*rush;
            float lift=inertia?-.012f*heave-.006f*Abs(fore):0;
            eye=cabin.Frame.Position+a*new V(-.032f*sideLoad,lift,travelBack);
            float gaze=inertia?lookIn:0;
            aim=eye-a.Z*10-a.Y*(1.54f-.10f*fore)+a.X*(10*gaze+.04f*sideLoad);
            cam.Fov=62+3.6f*rush;
        } else if(portrait||frontAngle){
            travelBack=0;
            int shot=frontAngle||scoutIndex==22?20:scoutIndex;
            float range=shot switch {29=>-2.72f,30=>3.44f,31=>-3.57f,32=>1.56f,33=>4.79f,34=>-.13f,35=>2.68f,36=>-2.9f,25=>.15f,26=>-4.42f,27=>5.32f,28=>5.24f,16=>-5.13f,17=>-4.48f,18=>5.48f,19=>-5.39f,20=>5.01f,21=>4.88f,23 or 24=>3.94f,_=>4.87f};
            float side=shot switch {29=>2.89f,30=>-2.66f,31=>.78f,32=>3.21f,33=>-3.42f,34=>-3.69f,35=>2.51f,36=>-3.19f,25=>6.12f,26=>3.96f,27=>-.22f,28=>-3.65f,16=>-3.26f,17=>2.8f,18=>-2.76f,19=>-2.14f,20=>3.25f,21=>-3.15f,23 or 24=>1.62f,_=>3.1f};
            float high=shot switch {29=>1.48f,30=>1.39f,31=>1.73f,32=>1.19f,33=>.82f,34=>.82f,35=>1.45f,36=>1.07f,25=>.82f,26=>1.41f,27=>1.12f,28=>1.23f,16=>1.02f,17=>.84f,18=>.8f,19=>1.56f,20=>2.12f,21=>1.77f,23 or 24=>2.01f,_=>1.21f};
            eye=center+forward*range+r.Right*side+V.Up*(high+camPitch*range);
            aim=center+V.Up*.74f;cam.Fov=shot==1?35:32.7f;
            if(frontAngle&&inspecting){
                float angle=Atan2(3.25f,5.01f)+orbit;
                float x=Sin(angle),z=Cos(angle);
                float radius=5.972f-1.18f*Mathf.SmoothStep(.55f,1,Abs(x));
                var offset=(forward*z+right*x)*radius;
                float lift=offset.Dot(r.Forward)*r.Grade+offset.Dot(r.Right)*r.Bank;
                eye=center+offset+V.Up*(2.12f+orbitLift+lift);
            }
            if(shot>=29){
                aim+=forward*(shot switch{29 or 36=>-.946f,30 or 35=>1.156f,31=>-1.445f,32=>.707f,_=>0});
                cam.Fov=shot switch{31=>35,32=>30,33=>39,34=>26,_=>32};
            }
            if(shot==25){aim+=forward*.089f;cam.Fov=30.25f;}
            if(shot==23||shot==24){
                aim+=forward*1.73f;
                cam.Fov=24;
            }
        }
        if(damageShake>.0002f){
            if(!paused){damageClock+=dt;damageShake*=Exp(-dt*6.4f);}
            float kick=damageShake*(camera==2?.44f:1);
            eye+=new V(Sin(damageClock*58),Cos(damageClock*73),Sin(damageClock*37))*kick;
            aim+=V.Up*kick*3*Sin(damageClock*43);
        }
        if(rig&&camera!=2&&clock>1.2){
            eye=center+forward*4.74f+r.Right*(-2.01f)+V.Up*(1.52f+camPitch*4.74f);
            aim=center+V.Up*.755f;cam.Fov=37;
        }
        if(touring&&bench&&!crash&&camera==0){
            // A tracking shot for comparing materials under moving light.
            float t=(float)clock;
            float sign=startIndex==0?-1:1;
            float angle=sign*(.38f+.52f*Sin(t*.41f));
            float side=3.56f*Sin(angle);
            float offset=t<4&&startIndex==0?5.27f:-5.56f;
            eye=center+forward*offset+r.Right*side+V.Up*(1.153f+.26f*Cos(t*.6f)+(offset>0?.74f:0)+camPitch*offset);
            aim=center+V.Up*.699f+forward*(offset>0?.46f:-.35f);
            cam.Fov=36.1f;
        }
        cam.LookAtFromPosition(eye,aim,V.Up);
        float lean=portrait||frontAngle||rig||touring?0:sideLoad*(camera==2?.009f:.006f);
        cam.RotateObjectLocal(V.Back,camRoll*(camera==2?.88f:.17f)+lean);
    }
     
    int scoutIndex;
    // Inject only into this process, through Godot's normal input event pipeline.
    void VerifyInput()
    {
        void KeyEvent(Key key, bool down){
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=down});
        }
        void Tap(Key key){KeyEvent(key,true);KeyEvent(key,false);}
        int f=frames-100;
        if(f==1)KeyEvent(Key.W,true);
        if(f==61)KeyEvent(Key.D,true);
        if(f==84)KeyEvent(Key.D,false);
        if(f==100)Input.ParseInputEvent(new InputEventMouseMotion{Relative=new Vector2(-111,0),ScreenRelative=new Vector2(-111,0)});
        if(f==141)Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=true});
        if(f==153){Tap(Key.M);}
        if(f==164||f==181)Tap(Key.F2);
        if(f==119||f==148)Tap(Key.F3);
        if(f==127||f==157)GD.Print($"INERTIA {f} active={inertia} offset={travelBack:F4}");
        if(f==168||f==187)GD.Print($"LENS {f} active={lensOn} visible={finish.Visible}");
        if(f==174)Tap(Key.E);
        if(f==204){Tap(Key.C);Tap(Key.C);Tap(Key.T);Tap(Key.B);Tap(Key.Y);}
        if(f==240){KeyEvent(Key.W,false);KeyEvent(Key.S,true);}
        if(f==410){KeyEvent(Key.S,false);Tap(Key.R);}
        if(f==425)Tap(Key.Q);
        if(f==459)KeyEvent(Key.W,true);
        if(f==529)KeyEvent(Key.W,false);
        if(f==575){Tap(Key.Home);Tap(Key.C);}
        if(f==603){Tap(Key.F1);}
        if(f==631){Tap(Key.F1);Tap(Key.Escape);}
        if(f==660){Tap(Key.Escape);}
        void Wheel(MouseButton button,float factor=1,bool shift=false,bool ctrl=false){
            Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=button,Pressed=true,Factor=factor,ShiftPressed=shift,CtrlPressed=ctrl});
            if(button==MouseButton.Middle)Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=button,Pressed=false});
        }
        if(f==680)Wheel(MouseButton.WheelUp,7);
        if(f==706)Wheel(MouseButton.WheelUp,2,true);
        if(f==740)Wheel(MouseButton.WheelDown,3,false,true);
        if(f==780)Wheel(MouseButton.Middle);
        if(f==800)Wheel(MouseButton.WheelUp,9,false,true);
        if(f==817)KeyEvent(Key.S,true);
        if(f==835)KeyEvent(Key.S,false);
        if(f==850)Wheel(MouseButton.WheelUp,3);
        if(f==856||f==866)Tap(Key.Escape);
        if(f==880)Wheel(MouseButton.WheelDown,7);
        if(f==894)Tap(Key.R);
        if(f==918){camera=0;KeyEvent(Key.Tab,true);}
        if(f==923)Input.ParseInputEvent(new InputEventMouseMotion{ButtonMask=MouseButtonMask.Left,Relative=new Vector2(195,133),ScreenRelative=new Vector2(195,133)});
        if(f==939||f==962)GD.Print(FormattableString.Invariant($"ORBIT {f} {inspecting} {orbit:F3} {orbitLift:F3} {mouse:F2}"));
        if(f==943)KeyEvent(Key.Tab,false);
        if(f is 704 or 737 or 777 or 798 or 814 or 830 or 848 or 875 or 892 or 902)
            GD.Print(FormattableString.Invariant($"PEDAL {f} {pedalPercent:F2} {controls.Throttle:F2} {controls.Brake:F2} {state.Throttle:F3} {state.Brake:F3}"));
        if(f==615 || f==640 || f==668)GD.Print($"UI {f} help={help} paused={paused}");
        if(f>=0&&f<=600&&f%10==0)GD.Print(FormattableString.Invariant($"VERIFY {f} {state.U:F3} {state.Steer:F4} {state.Throttle:F2} {state.Brake:F2} {mouse:F2} {state.Gear} {camera} {controls.Tc}{controls.Abs}{controls.Stability}{controls.Auto}"));
    }
    public override void _Process(double dt)
    {
        if(finished)return;
        if(bench)updateStart=Time.GetTicksUsec();
        if(stallCheck&&frames==450){GD.Print("Injected 110 ms on main thread");OS.DelayMsec(110);}
        if(cycleCheck&&frames%80==40&&frames<=360){
            Reset(station);
            _Input(new InputEventKey{Keycode=(Key)((int)Key.Key1+(frames/80+1)%5),Pressed=true});
        }
        if(pending>=0){
            ChangeCar(pending);pending=-1;
        }
        frames++;clock+=dt;messageTime-=(float)dt;
        if(scout){
            scoutIndex=(frames-1)/22+(preview&&!panels?11:0);
            if(scoutIndex>=(panels?inspection.Length:interiorCheck?15:checkpoints.Length)){Shutdown();return;}
            if(panels)scoutIndex=inspection[scoutIndex];
            if((frames-1)%22==0){ Reset(track.Index(glassCheck?1510:checkpoints[scoutIndex]));camera=scoutIndex==11||scoutIndex>=12&&scoutIndex<15?2:0;}
        }
        float delta=(float)Math.Min(.1,dt);
        if(bench && frames==100){GD.Print("Render buffer ",GetViewport().GetTexture().GetSize());sound.Record();Reset(startIndex);clock=0;steps=0;impacts=0;
            if(rig){
                // A repeatable oblique barrier fixture. Initial speed 90 km/h.
                state.Yaw+=.917f;state.U=25;state.Gear=2;state.Rpm=6780;
                state.FL.Omega=state.FR.Omega=25/Dynamics.Radius(0);state.RL.Omega=state.RR.Omega=25/Dynamics.Radius(2);
            }}
        sampleTime=Time.GetTicksUsec();firstTick=0;
        if(verify){
            if(ProfileTest)ProfileChecks(frames-100);
            else if(feedbackCheck)SessionChecks(frames-100);
            else VerifyInput();
        }
        else if(!scout&&!bench){
            Input.FlushBufferedEvents();
            if(force.TakePanel())ToggleTraction(true);
        }
        if(!paused&&!scout&&!mouseCheck){
            float prev=controls.Steer;
            if(bench&&!verify){if(frames>=100)TestDriver();}
            else InputDriver();
            inputMagnitude=Abs(controls.Steer-prev);
            accumulator+=delta;
            while(accumulator>=Dynamics.Dt){Step();accumulator-=Dynamics.Dt;}
        }
        SessionUpdate(delta);
        if(film){
            if(touring)camera=0;
            else if(!crash)camera=startIndex==0?(clock<8?0:2):(clock<6?0:clock<19?2:0);
            noHud=touring||clock>7||crash||startIndex!=0;
        }
        Camera(delta);
        fragments.Update(paused?0:delta);
        marks.Update(state,station,weather.WaterLevel,paused?0:delta);
        if(scout&&glassCheck){
            var testState=state;testState.U=scoutIndex switch{11=>0,12=>15,13=>27,_=>43};
            weather.Update(testState,cam,station*track.Ds,2,1f/60);
        }else weather.Update(state,cam,station*track.Ds,camera,paused?0:delta);
        optics.SetShaderParameter(Uniform.Cover,weather.CloudCover);
        if(lensOn){
            V sun=daylight.GlobalBasis.Z;
            var sunUV=cam.GlobalBasis.Z.Dot(sun)<-.1f && weather.CloudCover<.91f
                ?cam.UnprojectPosition(cam.Position+sun*100)/GetViewport().GetVisibleRect().Size:new Vector2(-1,-1);
            optics.SetShaderParameter(Uniform.SunUV,sunUV);
            optics.SetShaderParameter(Uniform.Cabin,camera==2?1f:0f);
        }
        float fraction=Math.Clamp((.0038f+.0016f*flow)/Max(.001f,delta),.05f,.76f);
        exposureTime=Mathf.Lerp(exposureTime,fraction,1-Exp(-15*delta));
        shutter.Exposure=exposureTime;
        shutter.Strength=!lensOn||paused||scout?0:Mathf.SmoothStep(7,26,state.Speed)*(camera==2?.48f+.23f*flow:.62f+.14f*flow);
        hud.Pedal=pedalPercent;hud.Car=state;hud.Index=station;hud.In=controls;hud.LapTime=attack.Enabled?(float)attack.Elapsed:invalidLap?-1:lapTime;hud.MouseMode=useMouse||controls.Steer!=0;hud.Mouse=mouse;
        hud.Start=!attack.Enabled&&!started&&(!scout||scoutIndex==0)&&!bench;hud.HideDisplay=noHud||scout&&scoutIndex!=0;hud.Info=messageTime>0?message:"";
        hud.Pause=paused;hud.Help=help;hud.View=camera;hud.ScaleMouse=sensitivity;hud.QueueRedraw();
        sound.Mix(state,feedback.Tyres,grit,delta,station*track.Ds,track.Road[station].Side(state.X,state.Z),camera==2,paused||scout||bench&&!record&&!film);
        if(lightCheck){
            int variant=(frames-1)/22;
            if(shadowTest){
                scenery.Sun.ShadowNormalBias=variant switch{0=>.37f,1=>.71f,2=>1f,3=>1.34f,4=>1.7f,_=>2.16f};
                scenery.Sun.ShadowBias=variant switch{0=>.018f,1=>.029f,2=>.04f,3=>.057f,4=>.075f,_=>.104f};
            }else{
                scenery.Air.SsilEnabled=variant!=1;
                scenery.Air.SsaoEnabled=variant!=2;
                scenery.Sun.ShadowEnabled=variant!=3;
                rs.TraceTest(variant!=4);
                GetViewport().DebugDraw=variant==5?Viewport.DebugDrawEnum.Unshaded:Viewport.DebugDrawEnum.Disabled;
            }
        }
        if(bench)updateEnd=Time.GetTicksUsec();
        if(bench && frames>=100 && clock>duration){
            sound.Finish(path);
            FrameLog.Save(path+"/frames.csv",timings);
            GD.Print($"Finished {clock:F2}s {steps} ticks {benchmarkFrames} frames {impacts} impacts {totalTravel:F1}m {laps} laps");
            Shutdown();
        }
    }
    async void Shutdown()
    {
        if(finished)return;
        finished=true;
        bool accelerated=DisplayServer.GetName()=="headless";
        SaveSession();force.Dispose();
        sound?.Stop();
        shutter?.Release();
        // --fixed-fps advances simulation timers without giving the native
        // audio server real time to retire its queued work. Allow independent
        // mix cycles at either end of scene deletion in headless replays.
        if(accelerated){GD.Print("Draining headless playback");OS.DelayMsec(128);}
        foreach(Node n in GetChildren()) if(n is not AudioStreamPlayer)n.QueueFree();
        await ToSignal(GetTree().CreateTimer(.16),SceneTreeTimer.SignalName.Timeout);
        // Drop managed references to scene resources before Vulkan tears down.
        weather=null;rs=null;cabin=null;fragments=null;marks=null;hud=null;
        if(accelerated){GD.Print("Scene released");OS.DelayMsec(64);}
        GC.Collect();GC.WaitForPendingFinalizers();
        await ToSignal(GetTree().CreateTimer(.12),SceneTreeTimer.SignalName.Timeout);
        if(accelerated){OS.DelayMsec(64);GD.Print("Headless shutdown");}
        GetTree().Quit();
    }
    void AfterDraw()
    {
        if(finished)return;
        ulong now=Time.GetTicksUsec();
        if(scout && frames>0 && frames%22==0){
            var pic=GetViewport().GetTexture().GetImage();
            pic.SavePng(path+"/view"+(lightCheck?(frames-1)/22:scoutIndex)+".png");
        }
        if(photos&&feedbackCheck&&frames is 136 or 188 or 217 or 248 or 267)
            GetViewport().GetTexture().GetImage().SavePng(path+"/session"+frames+".png");
        if(photos&&!feedbackCheck&&bench&&!crash&&frames is 200 or 244 or 300 or 380 or 490 or 550 or 704 or 737 or 777 or 798 or 804 or 837 or 877 or 898)
            GetViewport().GetTexture().GetImage().SavePng(path+"/motion"+frames+".png");
        if(photos&&crash&&impactFrame>=0&&(frames-impactFrame is 0 or 4 or 15 or 42 or 90 or 165 or 308)&&!film)GetViewport().GetTexture().GetImage().SavePng(path+"/event"+(frames-impactFrame)+".png");
        if(bench && frames>=100){
            var rid=GetViewport().GetViewportRid();
            double gpu=RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid);
            double cpu=RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid)+RenderingServer.GetFrameSetupTimeCpu();
            cabin.Costs(ref cpu,ref gpu);
            ulong bytes=RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed);
            benchmarkFrames++;
            float gap=track.Road[station].Side(state.X,state.Z);
            double response=firstTick>0?(firstTick-sampleTime)*.001:-1;
            timings.Add(new(frames,clock,(now-postFrame)*.001,gpu,cpu,bytes/1048576.0,response,(now-sampleTime)*.001,
                inputMagnitude,state.Speed*3.6,totalTravel,gap,state.Gear,state.Rpm,state.Steer,controls.Steer,state.Throttle,
                state.Brake,steps,weather.WaterLevel,weather.Rain,weather.Beads,weather.Sweep,
                Weather.Grip(gap,station*track.Ds,state.Speed),state.Damage,impacts,
                GC.CollectionCount(0),GC.CollectionCount(1),GC.CollectionCount(2),state.Ax,state.Ay,camera,
                rig||touring?0:travelBack,(updateStart-postFrame)*.001,(updateEnd-updateStart)*.001,(now-updateEnd)*.001,
                RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame),
                RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame),
                RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsDraw)+
                RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsMesh)+
                RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsSurface)+
                RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsSpecialization)+
                RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsCanvas),sound.StreamSkips,
                GC.GetTotalPauseDuration().TotalMilliseconds,GC.GetTotalAllocatedBytes()));
        }
        postFrame=now;
    }
    public override void _ExitTree(){RenderingServer.FramePostDraw-=AfterDraw;SaveSession();sound?.JoinAudio();force.Dispose();}
}
