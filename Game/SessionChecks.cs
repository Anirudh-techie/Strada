using System;
using System.IO;
using Godot;

// Only invoked on --verify --controls-check. Test storage is isolated from personal records.
public partial class Passo
{
    // Different invocations of the exported executable share an isolated
    // test folder. No hardware is activated by these input events.
    void ProfileChecks(int f){
        void Tap(Key key,bool shift=false)=>_Input(new InputEventKey{Keycode=key,Pressed=true,ShiftPressed=shift});
        static void Require(bool ok,string what){
            if(!ok)throw new InvalidOperationException("Driver profile check failed: "+what);
        }
        if(f<0||f>2)return;
        if(profileCheck=="--profile-check=write"){
            if(f==0)Tap(Key.Key4);
            if(f!=1)return;
            Require(Fleet.Code=="nsx","select NSX");
            Require(attack.FinishFree(139.875),"save a free lap");
            Tap(Key.L);Tap(Key.C);Tap(Key.H);Tap(Key.M);Tap(Key.B);Tap(Key.T);Tap(Key.Y);
            Tap(Key.Bracketleft);Tap(Key.Comma);Tap(Key.F2);Tap(Key.F3);Tap(Key.F4);Tap(Key.F5);
            Tap(Key.F6,true);Tap(Key.F7,true);Tap(Key.Plus);Tap(Key.F7);Tap(Key.F10,true);
            Tap(Key.F11);Tap(Key.V);
            // Exercise a queued update followed by a pending change on exit.
            saveAfter=0;SaveDriver();Tap(Key.Bracketleft);
            GD.Print("Profile test changed settings");
        }else if(f==0){
            bool shortcut=profileCheck=="--profile-check=override";
            Require(Fleet.Code==(shortcut?"r35":"nsx")&&camera==(shortcut?2:1),"car and camera");
            Require(attack.Enabled!=shortcut,"time attack and rain override");
            Require(prefs.Car=="nsx"&&prefs.Camera==1&&prefs.Timed,"saved preferences");
            Require(Math.Abs(sensitivity-.8f)<.0001&&Math.Abs(controls.Smoothing-.059f)<.0001,"steering");
            Require(controls.Auto+controls.Tc+controls.Abs+controls.Stability==0,"transmission and aids");
            Require(!lensOn&&!inertia&&noHud&&prefs.VSync&&!prefs.Fullscreen,"display");
            Require(!pedals.Catch&&feedback.Mode==0&&feedback.Tyres.Show,"haptics and telemetry");
            Require(!force.Armed&&force.PanelEnabled&&force.Mode==WheelForce.Profile.Light&&force.LightForce==7,"wheel and panel");
            Require(attack.Get("nsx").FreeBest==139.875&&attack.Get("r35").FreeBest==null,"free PB separation");
            Require(pedals.Pedal==0&&!pedals.Brake&&!pedals.Boost&&mouse==0,"neutral restart");
            if(profileCheck=="--profile-check=recover")Require(recoveredSettings,"backup fallback");
            GD.Print("Driver restart passed ",profileCheck," Porsche PB ",attack.Get("rs").Standing.Best?.Time);
        }
    }
    void SessionChecks(int f){
        void Check(bool yes,string name){
            if(!yes)throw new InvalidOperationException(name);
            GD.Print("Checked ",name);
        }
        void Click(MouseButton button,bool press=true,float n=1)=>_Input(new InputEventMouseButton{ButtonIndex=button,Pressed=press,Factor=n});
        void Tap(Key k)=>_Input(new InputEventKey{Keycode=k,Pressed=true});
        if(f==0){
            using(var settings=new WheelForce()){
                Check(settings.Target==WheelForce.FreeSpin&&settings.FreeStart,"starts in free spin");
                settings.Cycle();Check(settings.Target==6,"fixed light detent");
                for(int j=0;j<20;j++)settings.Adjust(-5);
                Check(settings.Target==2,"light detent minimum");
                for(int j=0;j<20;j++)settings.Adjust(5);
                Check(settings.Target==15,"light detent limit");
                settings.Toggle();Check(settings.Target==0,"desktop mode restored on disable");
                settings.Cycle();settings.Toggle();
                Check(settings.Target==WheelForce.FreeSpin,"switch back to free spin");
            }
            var train=new Rhythm();
            bool timing=true;
            foreach(var cue in new[]{Rhythm.Cue.Coast,Rhythm.Cue.Accel,Rhythm.Cue.Front,Rhythm.Cue.Rear,Rhythm.Cue.Brake,Rhythm.Cue.Load}){
                train.Begin(cue,1000);int ix=0;
                for(long ms=1000;ms<=1700;ms++){
                    if(train.Due(ms)==Rhythm.Cue.None)continue;
                    if(ix>=Rhythm.Times(cue).Length||ms-1000!=Rhythm.Times(cue)[ix++])timing=false;
                }
                if(ix!=Rhythm.Times(cue).Length||train.Wait(1700)!=-1)timing=false;
            }
            Check(timing,"six haptic schedules terminate on time");
            train.Begin(Rhythm.Cue.Front,0);train.Due(0);
            Check(train.Due(220)==Rhythm.Cue.None&&train.Wait(220)==-1,"stalled mouse cannot burst overdue taps");
            train.Begin(Rhythm.Cue.Front,0);train.Due(0);train.Acknowledged(0,389);
            Check(train.Wait(389)==115&&train.Due(504)==Rhythm.Cue.Front&&train.Due(619)==Rhythm.Cue.Front,"cold Bluetooth wake preserves remaining intervals");
            var tones=new RoadFeedback{Simulation=true};
            Check(tones.Play(Rhythm.Cue.Accel)&&!tones.Play(Rhythm.Cue.Front,true)&&tones.Play(Rhythm.Cue.Front)&&tones.Play(Rhythm.Cue.Rear)&&!tones.Play(Rhythm.Cue.Accel),"grip cues interrupt acceleration without overlap");
            Check(!tones.Play(Rhythm.Cue.Coast)&&tones.Last==Rhythm.Cue.Rear,"coast cannot interrupt rear warning");
            tones.Reset();
            Check(tones.Play(Rhythm.Cue.Load)&&tones.Play(Rhythm.Cue.Front)&&!tones.Play(Rhythm.Cue.Coast),"front warning supersedes load and protects against coast");
            Check(tones.Play(Rhythm.Cue.Impact)&&!tones.Play(Rhythm.Cue.Coast),"impact takes priority");
            tones.Mode=1;tones.Cancel();
            Check(!tones.Play(Rhythm.Cue.Brake)&&tones.Play(Rhythm.Cue.Coast),"coast only suppresses driving warnings");
            tones.Mode=0;tones.Cancel();
            Check(!tones.Play(Rhythm.Cue.Coast)&&tones.Last==Rhythm.Cue.None,"silence cancels cues");
            Check(FlowAt(0)==0&&FlowAt(30)>0&&FlowAt(30)<FlowAt(50)&&FlowAt(72)==1,"speed view bounded at rest and high speed");
            Check(LookAtTurn(.55f,0)==0&&Math.Abs(LookAtTurn(1.5f,32))<=.049f&&LookAtTurn(-1,20)<0,"head yaw bounded and follows turning direction");
            SteerDriver(-1);SteerDriver(0);
            Check(controls.Steer==0&&controls.Mouse==0,"keyboard alone recentres");
            foreach(int sign in new[]{-1,1}){
                _Input(new InputEventMouseMotion{ScreenRelative=new Vector2(sign*186,0)});
                SteerDriver(0);float savedAngle=controls.Steer;
                SteerDriver(sign);Check(controls.Steer==sign&&controls.Mouse==0,"temporary key override");
                SteerDriver(0);Check(controls.Mouse==1&&controls.Steer==savedAngle&&savedAngle*sign>.25f,"return to partial analogue angle");
                _Input(new InputEventMouseMotion{ScreenRelative=new Vector2(sign*600,0)});
                SteerDriver(sign);SteerDriver(0);Tap(Key.P);Tap(Key.P);SteerDriver(0);
                Check(controls.Steer==sign&&controls.Mouse==1,"full angle survives key release and pause");
                SteerDriver(-sign);Click(MouseButton.Right);SteerDriver(0);
                Check(controls.Steer==0,"right click clears saved steering during takeover");
            }
            int tc=controls.Tc;
            ToggleTraction(true);Check(controls.Tc!=tc,"thumb toggles car traction setting");
            Tap(Key.T);Check(controls.Tc==tc,"keyboard and panel share one traction setting");
            Tap(Key.P);ToggleTraction(true);Check(controls.Tc==tc,"no panel action while paused");Tap(Key.P);
            var rolling=new DriveMouse{FreeWheel=true};
            rolling.Turn(1,3,false,false,false,5);
            rolling.Turn(-1,8,false,false,false,15);
            for(ulong t=150;t<=900;t+=150)rolling.Turn(-1,5,false,false,false,t);
            Check(rolling.Pedal==0,"free-wheel inertia held at zero");
            rolling.Turn(-1,1,false,false,false,1082);
            Check(rolling.Pedal==-5,"brake after spin stops");
            rolling.Turn(1,2,false,false,false,1100);
            rolling.Turn(-1,1,false,false,false,1104);
            Check(rolling.Pedal==-5,"direct reversal exits free-wheel catch");
            rolling.Coast(1300,true);rolling.Turn(1,3,false,false,false,1600);rolling.Release(MouseButton.Middle);
            rolling.Turn(1,2,false,false,false,1720);
            Check(rolling.Pedal==0,"middle click rejects trailing rotation");
            var feel=new TyreSignals();
            var car=new CarState{U=26,Throttle=.75f,TcScale=1};
            car.FL.Load=car.FR.Load=car.RL.Load=car.RR.Load=3000;
            void Feed(int ticks,float front,float back,float fy,float ax=0){
                car.FL.Angle=car.FR.Angle=front;
                car.RL.Angle=car.RR.Angle=back;
                car.Ax=ax;
                for(int k=0;k<ticks;k++)feel.Sample(car,new Vector3(fy,fy,6000));
            }
            Feed(400,0,0,0);
            Check(feel.Count==0&&feel.Scrub==0,"quiet straight");
            car.FL.Slip=car.FR.Slip=-.14f;
            Feed(80,0,0,0);
            Check(feel.Scrub==0&&!feel.Scrubbing,"straight braking is not front corner scrub");
            car.FL.Slip=car.FR.Slip=0;
            Feed(140,.022f,.01f,1450);
            Check(feel.Last==TyreSignals.Event.TurnIn,"front tyres taking load");
            Feed(130,.055f,.03f,3100);
            Check(feel.Last==TyreSignals.Event.Loaded,"growing steering load");
            Check(feel.Scrub>.1f&&!feel.Scrubbing&&Soundscape.TreadLevel(feel.Scrub,0,0,0,true)>.02f,"scrub is audible before grip limit");
            float loaded=feel.Effort;
            Feed(150,.14f,.07f,3700);
            Check(feel.Scrubbing&&feel.Last==TyreSignals.Event.FrontScrub&&feel.Effort<loaded,"front scrub lightens the steering cue");
            Check(feel.Scrub>.9f&&Soundscape.TreadLevel(feel.Scrub,0,0,0,true)>Soundscape.TreadLevel(feel.Scrub,0,1,0,true),"progressive tread sound softens in rain");
            Feed(118,.064f,.033f,2800);
            Check(!feel.Scrubbing&&feel.Last==TyreSignals.Event.Recovery,"front grip recovery");
            Feed(98,.035f,.16f,2300);
            Check(feel.RearLoose&&feel.Last==TyreSignals.Event.RearSlide,"rear slip distinguishable");
            feel.Reset();Feed(250,0,0,0,0);
            Check(feel.Count==0,"throttle alone is silent");
            Feed(160,0,0,0,3.2f);Check(feel.Last==TyreSignals.Event.Drive,"forward acceleration onset");
            car.FL.Load=car.FR.Load=0;Feed(12,0,0,0,3.2f);
            car.FL.Load=car.FR.Load=3000;Feed(120,0,0,0,3.2f);
            Check(feel.Count==1,"crest does not repeat acceleration onset");
            Feed(230,0,0,0,7f);Check(feel.Last==TyreSignals.Event.Surge&&feel.Count==2,"surge without vibration spam");
            car.Brake=.8f;car.Throttle=0;Feed(180,0,0,0,-7.5f);
            Check(feel.Last==TyreSignals.Event.Braking,"hard braking cue");
            feel.Reset();car.U=0;Feed(200,.16f,.25f,3300,8);
            Check(feel.Count==0,"no false stationary slip");
            var wheel=new DriveMouse();
            wheel.Turn(1,.5f,false,false,false,10);
            Check(wheel.Pedal==2.5f,"fractional wheel");
            Check(wheel.Turn(-1,4,false,false,false,20)==DriveMouse.Edge.Centre,"overshoot");
            for(ulong t=25;t<=175;t+=10)wheel.Turn(-1,1,false,false,false,t);
            Check(wheel.Pedal==0,"coasting wheel");
            wheel.Turn(-1,1,false,false,false,265);
            Check(wheel.Pedal==-5,"quiet release");
            wheel.Turn(1,1,false,false,false,276);
            wheel.Turn(-1,1,false,false,false,278);
            Check(wheel.Pedal==-5,"reverse escape");
            wheel.Turn(1,1,false,true,false,279);
            Check(wheel.Pedal==15,"coarse override");
            var storage=Path.Combine(path,"fixtures",Guid.NewGuid().ToString("N"));
            var tt=new TimeAttack(storage){Enabled=true};
            void Lap(int steps,bool foul=false){
                for(int i=1;i<=steps;i++)tt.Tick(i*90.0/steps%90,.0025,true,foul&&i==34,0,7);
            }
            tt.Grid("a",90);
            tt.Tick(0,5,false,false,0,0);
            Check(tt.Elapsed==0,"grid hold");
            Lap(181,true);
            Check(tt.Finishes==0&&tt.Flying&&!tt.Dirty,"invalid standing lap");
            Lap(182);Lap(188);tt.Grid("b",90);
            for(int i=1;i<=180;i++)tt.Tick((180-i)*.5%90,.0025,true,false,1,0);
            Check(tt.Finishes==0,"reverse lap");
            tt.Grid("b",90);tt.StartGhost(default);Lap(192);tt.Save();
            Check(tt.Get("b").Standing.Replay!=null,"standing lap records a replay");
            tt.Ghost.Cancel();
            Check(!tt.FinishFree(1),"timed result cannot become free PB");
            tt.Enabled=false;
            Check(tt.FinishFree(133.42)&&!tt.FinishFree(145)&&!tt.FinishFree(double.NaN),"only faster valid free-drive times replace PB");
            tt.Service(true);tt.FinishFree(125.5);tt.Save();
            var check=new TimeAttack(storage);
            Check(check.Get("b").FreeBest==125.5&&check.Get("a").FreeBest==null,"in-flight save and faster free PB survive reload");
            Check(check.Get("b").Standing.Count==1&&check.Get("b").Flying.Count==0&&check.Get("a").Standing.Count==0,"car and start classes after reload");
            var fly=check.Get("a").Flying;
            Check(fly.Count==2&&Math.Abs(fly.Best.Time-.455)<.00001&&Math.Abs(fly.Last.Time-.47)<.00001&&Math.Abs(fly.Best.One-.455/3)<.00001,"interpolated sectors and faster best");
            var race=new GhostLap();
            race.Start(fly.Replay,fly.Best.Time,90,default,true);
            race.Update(.25,45,90,default);
            Check(race.IsBest&&race.Playback(out _)&&Math.Abs(race.Gap-.0225)<.0001,"reload faster flying ghost and compare same distance");
            race.Visible=false;
            Check(!race.Playback(out _),"hide the ghost");
            race.Start("SP41-1/broken",.4,90,default,true);
            Check(!race.Available,"ignore invalid pose data");
            var legacy=new TimeAttack(storage){Enabled=true};
            legacy.Grid("old",90);
            var prior=new TimeAttack.Result(.3,.1,.2,"then","");
            legacy.Category.Last=legacy.Category.Best=prior;legacy.Category.Count=1;
            legacy.StartGhost(default);
            for(int i=1;i<=200;i++)legacy.Tick(i*90.0/200%90,.0025,true,false,0,7);
            legacy.Grid("old",90);legacy.StartGhost(default);
            Check(legacy.Category.Best==prior&&legacy.Ghost.Available&&!legacy.Ghost.IsBest,"preserve a faster legacy PB without inventing its line");
            var damaged=Path.Combine(storage,"b.json");
            File.WriteAllText(damaged,"{");
            var recovered=new TimeAttack(storage);recovered.Grid("b",90);
            Check(recovered.FreeBest==133.42&&recovered.Category.Count==1,"recover previous PB from backup");
            recovered.FinishFree(122);recovered.Save();
            Check(new TimeAttack(storage).Get("b").FreeBest==122&&File.ReadAllText(damaged+".bak").Contains("133.42"),"keep good backup while repairing a corrupt save");
            Click(MouseButton.WheelUp,true,4);Click(MouseButton.WheelLeft);Click(MouseButton.WheelRight,true,4);
            Check(pedalPercent==23,"thumb wheel");
            Click(MouseButton.Xbutton2);InputDriver();
            Check(controls.Throttle==1,"momentary throttle");
            Click(MouseButton.Xbutton2,false);InputDriver();
            Check(Math.Abs(controls.Throttle-.23f)<.001,"stored command resumed");
            Click(MouseButton.Xbutton1);
            _Input(new InputEventMouseMotion{ScreenRelative=new Vector2(50,0)});
            Check(mouse==0&&pedals.Clutch,"mouse lift");
            Click(MouseButton.Xbutton1,false);Click(MouseButton.WheelDown,true,8);
            Check(pedalPercent==0&&feedback.Last==Rhythm.Cue.Coast,"centering cue");
            Click(MouseButton.Middle);Click(MouseButton.WheelUp);Click(MouseButton.Middle,false);
            Check(pedalPercent==0,"middle click");
            Click(MouseButton.WheelRight,true,17);Click(MouseButton.Left);InputDriver();
            Check(controls.Brake==1&&pedalPercent==0,"brake override");
            Click(MouseButton.Left,false);Tap(Key.M);Click(MouseButton.Xbutton2);
            Check(controls.Request==1,"manual up");
            Click(MouseButton.Xbutton1);Check(controls.Request==-1,"manual down");Tap(Key.M);
            Tap(Key.L);Check(attack.Enabled&&station==0,"time attack");
        }
        if(f==48)Click(MouseButton.WheelRight,true,46);
        if(f==95){
            Check(attack.Moving&&attack.Elapsed>0,"start on throttle");
            Tap(Key.J);Check(attack.Board&&paused,"timing board");
        }
        if(f==130){Tap(Key.J);Check(!attack.Board&&!paused,"close records");Tap(Key.Home);}
        if(f==139){Check(!attack.Moving&&attack.Elapsed==0,"grid restart");Tap(Key.L);Tap(Key.F1);}
        if(f==155){Tap(Key.F1);Click(MouseButton.WheelRight,true,61);}
        if(f==178){Click(MouseButton.Middle);Click(MouseButton.Middle,false);GD.Print("Session checks passed");}
    }
}
