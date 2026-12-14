using Godot;
using System;
using static System.MathF;
using static TimeAttack;
public partial class Instruments
{
    public TimeAttack Trial;
    public DriveMouse Pedals;
    public RoadFeedback Feedback;
    public WheelForce Force;
    static readonly Color good=new("94edc3");
    static string Clock(Result value)=>value==null?"—":TimeText(value.Time);
    static readonly string[] keys=Array.ConvertAll(Fleet.Codes,x=>x.ToUpperInvariant());
    static readonly string[] gates=["S1 / 3","S2 / 3","S3 / 3"];
    Result displayedBest;
    string bestText="—";
    void Timing(){
        var c=Trial.Category;
        var hue=Trial.Invalid?alert:gold;
        Bar(48,45,334,132,new Color(ink,.83f));Bar(48,45,4,132,hue);
        Label(Trial.Invalid?"INVALID   /   HOME TO RETRY":Trial.Flying?"FLYING LAP":"STANDING START",69,77,18,hue);
        Label(gates[Trial.Gate],360,77,18,white,2);
        Label(TimeText(Trial.Elapsed),68,125,45,white);
        Label(keys[Fleet.Id],359,122,20,muted,2);
        Label(Trial.Flying?"FLYING PB":"STANDING PB",69,157,15,muted);
        if(!ReferenceEquals(displayedBest,c.Best)){displayedBest=c.Best;bestText=Clock(c.Best);}
        Label(bestText,358,158,21,white,2);
        for(int k=0;k<3;k++){
            float f=Math.Clamp(Index*3f/Course.N-k,0,1);
            Bar(54+110*k,175,107,3,new Color(white,.24f));Bar(54+110*k,175,107*f,3,hue);
        }
        if(!Trial.Moving)Label("Accelerate to start    ·    J   Records    ·    L   Free drive",960,1018,21,white,1);
        if(Trial.Hold>0){
            Bar(48,186,400,47,new Color(ink,.85f));
            Label(Trial.Notice,68,217,21,Trial.Record||Trial.Delta<0?good:Trial.Invalid?alert:white);
        }
        if(Trial.Error!="")Label(Trial.Error,68,337,18,alert);
    }
    void GhostSplit(){
        var ghost=Trial.Ghost;
        if(!ghost.Visible||Trial.Invalid&&Trial.Enabled||!Trial.Enabled&&LapTime<0)return;
        if(!ghost.Available){
            if(Trial.Enabled&&!Trial.Moving)Label("G    /    No ghost yet    ·    Set a clean lap",57,211,17,muted);
            return;
        }
        int y=Trial.Enabled?186:46;
        if(Trial.Enabled&&Trial.Hold>0)y+=53;
        Bar(48,y,334,71,new Color(ink,.83f));
        Bar(48,y,4,71,new Color("71d9fc"));
        Label(ghost.IsBest?"G    /    PB GHOST":"G    /    RECORDED LAP",68,y+26,16,new Color("92e1ff"));
        Label(TimeText(ghost.Duration),362,y+26,18,white,2);
        if(float.IsFinite(ghost.Gap)){
            Label(Diff(ghost.Gap),67,y+58,27,ghost.Gap<0?good:ghost.Gap>0?alert:white);
            if(float.IsFinite(ghost.Recent)){
                Label("100 m",241,y+55,15,muted,2);
                Label(Diff(ghost.Recent),362,y+56,20,ghost.Recent<0?good:ghost.Recent>0?alert:white,2);
            }
        }else Label("Same distance    ·    Negative is faster",68,y+55,16,white);
    }
    void Records(){
        Bar(0,0,1920,1080,new Color(ink,.68f));
        Bar(334,188,1252,704,new Color(ink,.95f));Bar(334,188,1252,4,gold);
        Label("SP 41    /    PASSO DEL VENTO     •     3.804 KM",393,249,19,gold);
        Label("Personal records",391,310,49,white);
        Label("LOCAL    /    BY CAR",1524,304,19,muted,2);
        Label("CAR",392,376,18,muted);
        Label("FREE PB",935,376,17,muted,2);Label("STANDING PB",1090,376,17,muted,2);Label("FLYING PB",1240,376,17,muted,2);
        Label("LAST TIMED",1390,376,17,muted,2);Label("CLEAN LAPS",1526,376,17,muted,2);
        for(int j=0;j<Fleet.Codes.Length;j++){
            var row=Trial.Get(Fleet.Codes[j]);
            var start=row.Standing;var fly=row.Flying;
            bool recent=string.CompareOrdinal(start.Last?.When,fly.Last?.When)>=0;
            float y=437+67*j;
            if(j==Fleet.Id)Bar(376,y-39,1167,57,new Color(gold,.084f));
            Bar(393,y-18,6,20,new Color(Fleet.Paint[j]));
            Label("0"+(j+1),420,y,22,muted);
            Label(Fleet.Titles[j],480,y,27,j==Fleet.Id?gold:white);
            Label(row.FreeBest is double best?TimeText(best):"—",935,y,24,row.FreeBest==null?muted:white,2);
            Label(Clock(start.Best),1090,y,24,start.Best==null?muted:white,2);
            Label(Clock(fly.Best),1240,y,24,fly.Best==null?muted:white,2);
            Label(Clock(recent?start.Last:fly.Last),1390,y,23,muted,2);
            Label((start.Count+fly.Count).ToString(),1526,y,25,muted,2);
            Bar(393,y+23,1133,1,new Color(white,.14f));
        }
        Label("L    Time attack from the grid      /      Home    New attempt      /      J    Close records",393,787,22,white);
        Label(Trial.Error!=""?Trial.Error:"G    Ghost on / off     •     Free, standing and flying laps each have a separate ghost.",393,836,20,Trial.Error!=""?alert:muted,0,true);
    }
    void PedalStrip(){
        if(Pedals.Clutch)Label("STEERING HELD",960,1039,17,gold,1);
        float demand=Pedals.Brake?-100:Pedals.Boost?100:Pedal;
        if(Abs(demand)<.001f&&Pedals.Flash<=0)return;
        var color=demand>0?good:demand<0?alert:gold;
        Bar(832,911,256,59,new Color(ink,.81f));
        Bar(844,955,232,4,new Color(white,.16f));
        Bar(960+Min(demand,0)*1.16f,955,Abs(demand)*1.16f,4,color);
        Bar(958,951,4,12,gold);
        var text=demand==0?"COAST":(demand>0?"THROTTLE    ":"BRAKE    ")+Abs(demand).ToString("0.#")+"%";
        Label(text,960,942,21,color,1);
    }
}
