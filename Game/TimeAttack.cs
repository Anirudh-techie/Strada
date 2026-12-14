using System;
using System.Collections.Generic;
using System.IO;

// Precision is tied to the 400 Hz simulation clock. Gate crossing times are
// interpolated between the last two signed centre-line measurements.
public sealed class TimeAttack
{
    public sealed record Result(double Time,double One,double Two,string When,string Setup);
    public sealed class Class
    {
        public Result Best{get;set;}
        public Result Last{get;set;}
        public int Count{get;set;}
        public string Replay{get;set;}
    }
    public sealed class CarTimes
    {
        public Class Standing{get;set;}=new();
        public Class Flying{get;set;}=new();
        // Optional for compatibility with records from earlier releases.
        public double? FreeBest{get;set;}
        public string FreeReplay{get;set;}
        public Class For(bool flying)=>flying?Flying:Standing;
    }
    public bool Enabled,Board;
    public bool Flying{get;private set;}
    public bool Moving{get;private set;}
    readonly HashSet<string> pending=new(),recovered=new();
    public bool Dirty=>pending.Count>0;
    public bool Invalid{get;private set;}
    public int Gate{get;private set;}
    public int Finishes{get;private set;}
    public double Elapsed{get;private set;}
    public double Delta{get;private set;}=double.NaN;
    public string Notice="";
    public float Hold;
    public bool Record;
    public string Error="";
    readonly string folder;
    string code;
    double length,progress,one,two;
    readonly Dictionary<string,CarTimes> scores=new();
    public TimeAttack(string storage){
        folder=storage;
        _=DateTimeOffset.Now;
    }
    string FileName(string key)=>Path.Combine(folder,key+".json");
    public CarTimes Get(string key){
        if(scores.TryGetValue(key,out var data))return data;
        data=LocalSave.Load<CarTimes>(FileName(key),Valid,out bool backup,out bool failed)??new();
        if(backup)recovered.Add(key);
        if(failed)Error="Could not read a lap file";
        scores[key]=data;
        return data;
    }
    static bool Valid(CarTimes times){
        static bool Lap(Result lap)=>lap!=null&&lap.One>0&&lap.One<lap.Two&&lap.Two<lap.Time&&double.IsFinite(lap.Time);
        static bool CategoryValid(Class v)=>v!=null&&(v.Count==0&&v.Best==null&&v.Last==null||
            v.Count>0&&Lap(v.Best)&&Lap(v.Last)&&v.Best.Time<=v.Last.Time);
        return CategoryValid(times.Standing)&&CategoryValid(times.Flying)&&
            (times.FreeBest==null||times.FreeBest>0&&double.IsFinite(times.FreeBest.Value));
    }
    public double? FreeBest=>Get(code).FreeBest;
    public readonly GhostLap Ghost=new();
    public void StartGhost(in CarState car,bool valid=true){
        var data=Get(code);
        Ghost.Start(Enabled?Category.Replay:data.FreeReplay,Enabled?Category.Best?.Time:data.FreeBest,(float)length,car,valid);
    }
    public bool FinishFree(double time,CarState car=default){
        if(Enabled||time<=0||!double.IsFinite(time))return false;
        var row=Get(code);
        bool pb=row.FreeBest==null||time<row.FreeBest;
        var replay=Ghost.Finish(time,(float)length,car,pb);
        if(replay!=null){row.FreeReplay=replay;pending.Add(code);}
        else if(pb)row.FreeReplay=null;
        if(!pb)return false;
        row.FreeBest=time;
        pending.Add(code);
        return true;
    }
    // The physics thread owns the score table. Give the writer immutable
    // result references and copies of both counters, never the live objects.
    static Class Snapshot(Class c)=>new(){Best=c.Best,Last=c.Last,Count=c.Count,Replay=c.Replay};
    System.Threading.Tasks.Task<bool> writing;
    string committing;
    void Complete(){
        if(writing.GetAwaiter().GetResult()){recovered.Remove(committing);Error="";}
        else{pending.Add(committing);Error="Lap held in memory · file unavailable";}
        writing=null;committing=null;
    }
    public bool Service(bool allowRetry){
        if(writing!=null){
            if(!writing.IsCompleted)return false;
            Complete();
        }
        if(!allowRetry||!Dirty)return false;
        return QueueWrite();
    }
    bool QueueWrite(){
        using var next=pending.GetEnumerator();
        if(!next.MoveNext())return false;
        committing=next.Current;
        var data=Get(committing);
        var snapshot=new CarTimes{Standing=Snapshot(data.Standing),Flying=Snapshot(data.Flying),FreeBest=data.FreeBest,FreeReplay=data.FreeReplay};
        bool preserve=recovered.Contains(committing);
        string path=FileName(committing);
        pending.Remove(committing);
        writing=System.Threading.Tasks.Task.Run(()=>LocalSave.Store(path,snapshot,preserve));
        return true;
    }
    // A reset, car switch or shutdown is a durability boundary. Wait here
    // even if the latest lap has already left the main-thread queue.
    public void Save(){
        if(writing!=null)Complete();
        if(!Dirty)return;
        foreach(var key in new List<string>(pending)){
            if(!LocalSave.Store(FileName(key),Get(key),recovered.Contains(key))){Error="Lap held in memory · file unavailable";return;}
            pending.Remove(key);recovered.Remove(key);
        }
        Error="";
    }
    public Class Category=>Get(code).For(Flying);
    public void Grid(string key,double metres){
        Save();code=key;length=metres;
        Get(key);
        Invalid=Moving=Flying=Record=false;Finishes=Gate=0;
        Notice="";Hold=0;progress=Elapsed=one=two=0;Delta=double.NaN;
    }
    public static string TimeText(double seconds){
        long ms=(long)Math.Round(seconds*1000);
        return $"{ms/60000}:{ms/1000%60:00}.{ms%1000:000}";
    }
    public static string Diff(double v)=>double.IsNaN(v)?"":v.ToString("+0.000;-0.000;±0.000");
    public void Invalidate(){
        if(!Moving||Invalid)return;
        Invalid=true;Ghost.Cancel();Record=false;Delta=double.NaN;Hold=4;
        Notice="Invalid lap    ·    Home to restart";
    }
    // d is signed course distance in [0,length). Only a forward crossing
    // through the ordered sectors counts. Backtracking undoes progress.
    public bool Tick(double d,double dt,bool launched,bool outside,int gearbox,int aids,in CarState car=default){
        if(!Enabled)return false;
        Hold=Math.Max(0,Hold-(float)dt);
        if(!Moving){
            if(!launched)return false;
            Moving=true;
        }
        double change=d-(progress%length);
        change-=Math.Round(change/length)*length;
        if(!double.IsFinite(change)||Math.Abs(change)>2){Invalidate();return false;}
        if(outside)Invalidate();
        progress+=change;Elapsed+=dt;
        double target=(Gate+1)*length/3;
        if(Gate!=2||change<=0||progress<target)Ghost.Update(Elapsed,progress,(float)length,car);
        if(change<=0||progress<target)return false;
        double carry=Math.Clamp((progress-target)/change,0,1)*dt;
        var time=Elapsed-carry;
        var table=Category;
        if(Gate<2){
            if(Gate==0)one=time;else two=time;
            Gate++;
            if(!Invalid){
                var best=table.Best;
                Delta=best==null?double.NaN:time-(Gate==1?best.One:best.Two);
                Notice="S"+Gate+"    "+TimeText(time)+"    "+Diff(Delta);
                Record=false;Hold=4;
            }
            return false;
        }
        bool valid=!Invalid&&one>0&&two>one&&time>two;
        if(valid){
            Finishes++;
            Delta=table.Best==null?double.NaN:time-table.Best.Time;
            Record=table.Best==null||time<table.Best.Time;
            string setup=(gearbox!=0?"Auto":"Manual")+(aids==0?" · unassisted":
                ((aids&1)!=0?"  ABS":"")+((aids&2)!=0?"  TC":"")+((aids&4)!=0?"  ESC":""));
            table.Last=new Result(time,one,two,DateTimeOffset.Now.ToString("O"),setup);
            table.Count++;
            var replay=Ghost.Finish(time,(float)length,car,Record);
            if(Record||replay!=null)table.Replay=replay;
            if(Record)table.Best=table.Last;
            pending.Add(code);
            Notice=(Flying?"Flying":"Standing")+"    "+TimeText(time)+(Record?"    PB":"    "+Diff(Delta));
        }else{Notice="Invalid lap    ·    Flying lap started";Record=false;Delta=double.NaN;}
        Hold=7;
        progress-=length;Elapsed=carry;Gate=0;one=two=0;
        Flying=true;Invalid=false;StartGhost(car);
        return valid;
    }
}
