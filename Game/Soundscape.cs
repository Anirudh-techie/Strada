using System;
using Godot;
using static System.MathF;

public sealed class Soundscape
{
    readonly Node root;
    readonly FlatSix engine;
    readonly AudioStreamPlayer rasp,rainRoof,water,wipe,grind,clatter,crumple;
    float scraping;
    public void Rub(float slide,float impulse){
        scraping=Max(scraping,Math.Clamp(slide*.031f*Min(1,impulse/39),0,1));
    }
    public void Weather(float intensity,float film,float speed,bool cabin){
        rainRoof.VolumeDb=Level(intensity*(cabin?.229f:.125f)*(.71f+speed*.36f));
        water.VolumeDb=Level(film*speed*(cabin?.137f:.34f));
        water.PitchScale=.81f+speed*.34f;
    }
    public void Wiper(){wipe.VolumeDb=-19;wipe.Play();}
    readonly AudioStreamPlayer wind,road,stones,skid,scrub,shift,impact;
    readonly AudioEffectPanner scrubPan=new();
    readonly AudioEffectLowPassFilter treadFilter=new(){CutoffHz=4600,Resonance=.08f};
    readonly AudioEffectLowPassFilter exhaust=new(){CutoffHz=4000,Resonance=.12f};
    readonly AudioEffectDelay returns=new(){Dry=1,Tap1DelayMs=46,Tap1Pan=-.73f,Tap2DelayMs=132,Tap2Pan=.65f,FeedbackActive=false};
    readonly AudioEffectRecord recorder;
    int lastGear=1;
    float voice=970, wallAmount,smoothedSlip,hitTime;
    bool mute;
    AudioStreamPlayer Player(string key,bool loop=true,string bus="Master")
    {
        var sample=GD.Load<AudioStreamWav>("res://Sound/"+key+".wav");
        if(loop){
            sample.LoopMode=AudioStreamWav.LoopModeEnum.Forward;
            sample.LoopBegin=0;sample.LoopEnd=(int)Math.Round(sample.GetLength()*sample.MixRate);
        }
        var p=new AudioStreamPlayer{Stream=sample,VolumeDb=-80,Bus=bus};
        root.AddChild(p);
        if(loop)p.Play();
        return p;
    }
    public Soundscape(Node owner,bool record)
    {
        root=owner;
        AudioServer.AddBus();
        int i=AudioServer.BusCount-1;
        AudioServer.SetBusName(i,"Flat six");
        AudioServer.AddBusEffect(i,exhaust);
        AudioServer.AddBusEffect(i,returns);
        AudioServer.AddBus();
        int tyres=AudioServer.BusCount-1;
        AudioServer.SetBusName(tyres,"Front tyres");
        AudioServer.AddBusEffect(tyres,treadFilter);
        AudioServer.AddBusEffect(tyres,scrubPan);
        AudioServer.AddBusEffect(0,new AudioEffectHardLimiter{CeilingDb=-2});
        engine=new FlatSix(root);
        rasp=Player("426",true,"Flat six");
        road=Player("Tarmac");grind=Player("Rail");clatter=Player("Clatter",false);crumple=Player("Crush",false);
        rainRoof=Player("RainRoof");water=Player("Spray");wipe=Player("Wipe",false);
        wind=Player("Air");stones=Player("Gravel");skid=Player("Slip");scrub=Player("Scrub",true,"Front tyres");
        shift=Player("Shift",false,"Flat six");impact=Player("Contact",false);
        if(record){
            recorder=new AudioEffectRecord{Format=AudioStreamWav.FormatEnum.Format16Bits};
            AudioServer.AddBusEffect(0,recorder);
        }
        GD.Print("Audio mix ",AudioServer.GetMixRate()," Hz  output latency estimate ",AudioServer.GetOutputLatency()*1000," ms");
    }
    public void Park(){
        engine.Park();lastGear=1;voice=850;
        rasp.VolumeDb=skid.VolumeDb=scrub.VolumeDb=-80;smoothedSlip=0;
        shift.Stop();impact.Stop();clatter.Stop();crumple.Stop();
    }
    public void Stop()
    {
        grind.Stop();clatter.Stop();crumple.Stop();engine.Stop();rainRoof.Stop();water.Stop();wipe.Stop();rasp.Stop();scrub.Stop();
        road.Stop();stones.Stop();wind.Stop();skid.Stop();impact.Stop();shift.Stop();
        AudioServer.SetBusMute(0,false);
    }
    public int StreamSkips=>engine.Skips;
    public void JoinAudio()=>engine.Join();
    public void Record(){engine.MarkWarm();recorder?.SetRecordingActive(true);}
    public void Finish(string path)
    {
        engine.MarkEnd();
        if(recorder==null)return;
        recorder.SetRecordingActive(false);
        var clip=recorder.GetRecording();clip?.SaveToWav(path+"/Drive.wav");
    }
    public void Contact(float speed)
    {
        if(hitTime>0||speed<.8f)return;
        hitTime=.24f;impact.PitchScale=Math.Clamp(1-speed*.012f,.66f,1f);
        impact.VolumeDb=-13+Min(speed,11);
        impact.Play();
        clatter.VolumeDb=-14+Min(12,speed);
        clatter.PitchScale=.95f-Min(.28f,speed*.01f);clatter.Play();
        if(speed>2){
            crumple.VolumeDb=-10+Min(speed,9);
            crumple.PitchScale=1.14f-Min(.44f,.022f*speed);
            crumple.Play();
        }
    }
    static float Level(float x)=>Mathf.LinearToDb(Max(.0001f,x));
    // Low tread noise precedes the four-tyre slide layer. Keep it present
    // in the cabin, with a softer top end on a wet road.
    internal static float TreadLevel(float scrub,float slide,float wet,float grit,bool cockpit)
        =>Max(slide*.151f,scrub*(cockpit?.232f:.202f)*(1-.26f*wet)*(1-grit));
    public void Mix(CarState car,TyreSignals front,float grit,float dt,float distance,float side,bool cockpit,bool paused)
    {
        if(paused!=mute){mute=paused;AudioServer.SetBusMute(0,mute);}
        engine.Mix(car,cockpit);
        if(mute)return;
        hitTime-=dt;
        float v=car.Speed;
        if(lastGear!=car.Gear){
            shift.PitchScale=(lastGear<car.Gear?1f:1.23f)*(Fleet.Id switch{1=>.91f,2=>.75f,3=>1.09f,4=>.68f,_=>1});
            shift.VolumeDb=-9;shift.Play();lastGear=car.Gear;
        }
        grind.VolumeDb=Level(scraping*.43f);grind.PitchScale=.68f+.66f*scraping;
        scraping*=Exp(-dt*13);
        voice+=(car.Rpm-voice)*(1-Exp(-dt*56));
        float rpm=voice/Fleet.Limit;
        float load=car.Throttle*car.TcScale*(car.Shift>0?.33f:1);
        rasp.PitchScale=Math.Clamp(voice*(Fleet.Id==2?1.33333f:1)/8510,.56f,1.12f);
        rasp.VolumeDb=Level(Mathf.SmoothStep(.51f,.97f,rpm)*(.09f+.18f*load)*(cockpit?.82f:1));
        float level=(.27f+.19f*rpm+.34f*load)*(cockpit?.92f:1);
        exhaust.CutoffHz=(1690+rpm*4350+load*6450)*(cockpit?.61f:1);
        bool canyon=distance is >155 and <432 or >780 and <991 or >1660 and <1990 or >2590 and <2790 or >3380 and <3580;
        wallAmount+=((canyon?1:0)-wallAmount)*(1-Exp(-dt*6));
        returns.Tap1LevelDb=-29+wallAmount*15+side*.6f;
        returns.Tap2LevelDb=-24+wallAmount*4;
        float speed=Math.Clamp(v/64,0,1.28f);
        wind.VolumeDb=Level(speed*speed*(cockpit?.15f:.295f));
        wind.PitchScale=.68f+.54f*speed;
        road.VolumeDb=Level((.126f+.138f*speed)*Min(v/9,1));
        road.PitchScale=.62f+speed*.87f;
        stones.VolumeDb=Level(grit*Min(1,v/15)*.44f);
        stones.PitchScale=.8f+speed*.42f;
        float tire=0;
        for(int j=0;j<4;j++){
            Wheel w=car.Corner(j);
            float angle=Max(Abs(w.Angle),Abs(w.Slip));
            tire+=Math.Clamp((angle-.058f)*7,0,1)*Min(1,w.Power/5500);
        }
        smoothedSlip+=(Min(1,tire*.52f)*(1-grit)*Min(1,v/7)-smoothedSlip)*(1-Exp(-dt*22));
        skid.VolumeDb=Level(smoothedSlip*.314f*(.41f+.59f*speed));
        float wet=global::Weather.Film(distance);
        scrub.VolumeDb=Level(TreadLevel(front.Scrub,smoothedSlip,wet,grit,cockpit));
        scrub.PitchScale=.58f+speed*.42f+.115f*front.Scrub;
        scrubPan.Pan=.46f*front.Balance;
        treadFilter.CutoffHz=(cockpit?3400:4700)+1600*front.Scrub-wet*1150;
        skid.PitchScale=.76f+.28f*smoothedSlip+.19f*speed;
    }
}
