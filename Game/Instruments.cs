using System;
using Godot;
using static System.MathF;
using P=Godot.Vector2;

public partial class Instruments:Node2D
{
    public Pass Course;
    public CarState Car;
    public Controls In;
    public int Index,View,Lap;
    public float Pedal,Side,LapTime,ScaleMouse,Mouse;
    public bool Start,Pause,Help,MouseMode,HideDisplay;
    public string Info;
    readonly Font face=new SystemFont{FontNames=["Bahnschrift","Segoe UI"],FontWeight=600};
    readonly Font regular=new SystemFont{FontNames=["Segoe UI","Arial"],FontWeight=500};
    static readonly Color white=new("fcfcf8"),gold=new("ffd055"),muted=new("c3ced6"),alert=new("ff6246"),ink=new("0a1118");
    void Label(string words,float x,float y,int size,Color color,int align=0,bool normal=false,bool shade=true)
    {
        Font f=normal?regular:face;
        var pos=new P(x,y);
        if(align!=0)pos.X-=f.GetStringSize(words,fontSize:size).X*(align==1?.5f:1f);
        if(shade){
            DrawStringOutline(f,pos+P.Down,words,fontSize:size,size:4,modulate:new Color(0,0,0,.46f));
        }
        DrawString(f,pos,words,fontSize:size,modulate:color);
    }
    void Bar(float x,float y,float w,float h,Color c)=>DrawRect(new Rect2(x,y,w,h),c);
    void Dial()
    {
        P c=new(1721,885);float from=PI*.784f,to=PI*2.18f;
        Color soft=new(1,1,1,.62f);
        DrawCircle(c,126,new Color(ink,.48f),true,-1,true);
        DrawArc(c,116,from,to,100,new Color(0,0,0,.65f),13,true);
        DrawArc(c,116,from,to,100,new Color(white,.34f),8,true);
        int ticks=(int)Ceiling(Fleet.Limit/1000)*5;
        float a=Mathf.Lerp(from,to,Math.Clamp(Car.Rpm/(ticks*200),0,1));
        DrawArc(c,116,from,a,80,Car.Rpm<Fleet.Limit*.917f?gold:alert,8,true);
        for(int i=0;i<=ticks;i++){
            P axis=P.FromAngle(Mathf.Lerp(from,to,i/(float)ticks));
            float len=i%5==0?9:4;
            DrawLine(c+axis*(104-len),c+axis*104,i*200>=Fleet.Limit*.91f?alert:soft,i%5==0?2:1,true);
            if(i%5==0){
                P p=c+axis*83;
                Label((i/5).ToString(),p.X,p.Y+6,15,i*200>=Fleet.Limit*.91f?alert:white,1,false,false);
            }
        }
        Label(((int)Round(Car.Speed*3.6f)).ToString(),c.X,c.Y+14,62,white,1);
        Label("KM/H",c.X,c.Y+35,15,muted,1);
        string gear=Car.Gear==0?"R":Car.Gear.ToString();
        Label((In.Auto==1?"D":"M")+" "+gear,c.X,c.Y+84,32,gold,1);
        for(int i=0;i<2;i++){
            float x=i==0?1564:1872;
            Bar(x,877,6,95,new Color(ink,.66f));
            float h=95*(i==0?Car.Brake:Car.Throttle);
            Bar(x,972-h,6,h,i==0?alert:new Color("a9e4be"));
        }
    }
    void AssistStrip(){
        P c=new(1721,885);
        // TC and stability assistance can both reduce requested drive.
        // Show the shared reduction separately from the enabled switch.
        if(Force.PanelReady||In.Tc==0)
            Label(In.Tc==0?"TC OFF":"TC ON",c.X,1037,18,In.Tc==0?gold:white,1);
        if(In.Abs==0)Label("ABS OFF",c.X-93,1037,16,gold,1);
        else if(Car.FL.AbsScale<.95f||Car.FR.AbsScale<.95f)
            Label("ABS",c.X-93,1037,16,gold,1);
        if(In.Stability==0)Label("ESC OFF",c.X+93,1037,16,gold,1);
        if(Car.Throttle>.04f&&Car.TcScale<.97f){
            float cut=Math.Clamp(1-Car.TcScale,0,1);
            Label("CUT",c.X-42,1062,14,gold,2);
            Bar(c.X-34,1053,110,6,new Color(ink,.55f));
            Bar(c.X-34,1053,110*cut,6,gold);
        }
    }
    void Route()
    {
        float a=-Car.Yaw;
        P o=new(173,925);
        var line=routePoints;
        for(int i=0;i<line.Length;i++){
            var sample=Course.Get(Index+i*4-80);
            var v=new P(sample.X-Car.X,Car.Z-sample.Z).Rotated(a);
            line[i]=o+v*.815f;
        }
        DrawPolyline(line,new Color(ink,.66f),9,true);
        DrawPolyline(line,new Color(white,.82f),4,true);
        DrawColoredPolygon(routeArrow,gold);
        if(!Trial.Enabled)Label(LapTime<0?"–:––.–":TimeSpan.FromSeconds(LapTime).ToString(@"m\:ss\.ff"),55,1021,27,white);
        if(!Trial.Enabled&&Trial.FreeBest is double free){
            if(free!=cachedFree){cachedFree=free;freeText="FREE PB    "+TimeAttack.TimeText(free);}
            Label(freeText,55,1052,18,gold);
        }
        if(!Trial.Enabled&&Trial.Error!="")Label(Trial.Error,55,820,18,alert);
        if(lastStation!=Index){
            lastStation=Index;
            roadText=$"{Index*Course.Ds/1000:F2} / {Course.Length/1000:F2} km";
        }
        Label(roadText,181,1019,17,white,0,true);
        if(MouseMode) {
            Bar(871,992,178,3,new Color(ink,.63f));Bar(959,987,2,13,white);
            // White tick shows the held mouse position during key takeover.
            // The moving marker follows the actual, speed-limited rack.
            if(In.Mouse==0&&Abs(Mouse)>.01f)Bar(958+89*Mouse,981,4,6,white);
            float rack=Math.Clamp(Car.Steer/Car.MaxSteer,-1,1);
            bool limit=Feedback.Tyres.Scrubbing||Feedback.Tyres.RearLoose;
            Bar(957+89*rack,986,6,15,limit?alert:gold);
            if(limit){
                Label(Feedback.Tyres.RearLoose?"REAR SLIP":"FRONT SLIP",960,1023,15,alert,1);
            }
        }
    }
    void Prompt()
    {
        Bar(36,36,568,144,new Color(ink,.41f));Bar(55,55,4,102,gold);
        Label("STRADA    /    SP 41",77,75,19,gold);
        Label("Passo del Vento",75,119,40,white);
        Label(Fleet.Name+"     •     "+Fleet.Engines[Fleet.Id],77,150,19,white,0,true);
        Label("1–5   car      Scroll or W / S   pedals      Mouse or A / D   steer      C   view      L   time attack      J   records      F1   controls",960,1015,20,white,1,true);
    }
    void Guide()
    {
        Bar(0,0,1920,1080,new Color(ink,Pause?.74f:.58f));
        Bar(450,82,1020,908,new Color(ink,.94f));Bar(450,82,1020,4,gold);
        Label(Pause?"Paused":"Driving controls",500,155,43,white);
        Label("STRADA    /    SP 41",1415,149,18,gold,2);
        (string,string)[] rows=[
            ("Change car    /    stopped or paused","1    RS     2    R35     3    C7     4    NSX     5    C110"),
            ("Time attack    /    Records    /    Ghost","L    /    J    /    G"),
            ("Accelerate    /    Brake","W    /    S    or    ↑    /    ↓"),
            ("Wheel pedals    •    middle click to coast","Shift 1%    /    5%    /    Ctrl 20%"),
            ("Thumb wheel    /    Hold left mouse","±1%    /    Service brake"),
            ("Back    /    Forward buttons",In.Auto==1?"Hold steering    /    Full throttle":"Shift down    /    Shift up"),
            ("Neutral catch                      "+(Pedals.Catch?"On":"Off"),"F4"),
            ("Haptics    ·    "+Feedback.Label+"    ·    "+Feedback.Route,"F5   Mode     F6   Test     Shift + F6   Tyres"),
            ("MX    ·    "+Force.ModeName+"    ·    "+Force.Label,"F7   On / off     Shift + F7   Mode     − / +   Force"),
            ("MX thumb panel    ·    "+Force.PanelLabel,"Shift + F10    Link to traction control"),
            ("Steer    /    Centre mouse","Mouse or A, D    /    Right click"),
            ("Shift down    /    Up     •     Q at rest for reverse","Q    /    E"),
            ("Transmission                          "+(In.Auto==1?"Automatic":"Manual"),"M"),
            ("Mouse sensitivity                   "+ScaleMouse.ToString("F1")+"×","[    /    ]"),
            ("Steering response                  "+Round(In.Smoothing*1000)+" ms",",    /    ."),
            ("ABS    /    Traction    /    Stability         "+Mode(In.Abs)+"    "+Mode(In.Tc)+"    "+Mode(In.Stability),"B    /    T    /    Y"),
            ("Camera    /    Front view    /    HUD","C    /    hold Tab    /    H"),
            ("Orbit while stopped","Hold Tab + left drag"),
            ("Recover    /    Restart course","R    /    Home"),
            ("Fullscreen / VSync / Guide / Lens / Inertia","F11 / V / F1 / F2 / F3")];
        for(int i=0;i<rows.Length;i++){
            float y=201+35*i;
            Label(rows[i].Item1,500,y,21,white,0,true,false);
            Label(rows[i].Item2,1415,y,22,gold,2,false,false);
            Bar(500,y+12,915,1,new Color(white,.117f));
        }
        Label(Pause?"Esc    Resume                                                    Enter    Quit":"F1    Close                                                     Esc    Pause",500,949,22,white);
    }
    static string Mode(int v)=>v!=0?"On":"Off";
    int lastStation=-1;
    string roadText="",freeText="";
    double cachedFree;
    readonly P[] routeArrow=[new P(173,910),new P(184,936),new P(173,931),new P(162,936)];
    public bool MouseCheck;
    public int MouseFlags;
    public string MouseInput;
    const int PanelX=84;
    void MouseTest(){
        // Remain legible on the sunlit straight. The middle mark is neutral.
        int x=PanelX,y=230;
        Color mint=new("70e2c1");
        Bar(x-32,y-48,580,650,new Color(ink,.92f));
        Bar(x-32,y-48,580,4,gold);
        Label("MX MASTER 4    /    PARKED",x,y,22,gold);
        Label("STRADA",x+516,y,20,muted,2);
        Label("F6   Pulse     Shift + F6   Preview",x,y+57,22,white);
        Label(Feedback.Route,x+516,y+57,24,Feedback.Device==1||Force.MotorReady?mint:muted,2);
        Label("F7    Wheel control",x,y+99,26,white);
        Label(Force.Label,x+516,y+99,24,Force.Ready?mint:muted,2);
        Label("Shift + F7    "+Force.ModeName,x,y+139,21,muted,0,true);
        if(Force.Mode!=WheelForce.Profile.Free)
            Label("− / +   Fixed "+Force.LightForce+"%",x+516,y+139,21,muted,2,true);
        else Label("No ratchet",x+516,y+139,21,muted,2,true);
        y+=56;
        Bar(x,y+118,516,1,new Color(white,.23f));
        float demand=Pedals.Brake?-100:Pedals.Boost?100:Pedal;
        Label(demand==0?"Coast":(demand>0?"Throttle  ":"Brake  ")+Abs(demand).ToString("0.#")+"%",x,y+167,28,demand<0?alert:white);
        Label(MouseInput,x+516,y+167,21,muted,2,true);
        Bar(x,y+191,516,10,new Color(white,.16f));
        Bar(x+258+Min(0,demand)*2.58f,y+191,Abs(demand)*2.58f,10,demand<0?alert:mint);
        Bar(x+256,y+185,4,22,Pedals.Flash>0?gold:white);
        Label("Steering",x,y+245,22,white);
        Bar(x+142,y+234,374,4,new Color(white,.25f));
        Bar(x+328,y+229,2,14,muted);Bar(x+325+183*Mouse,y+227,8,18,gold);
        void Check(int bit,string text,int col,int row){
            int px=x+col*179,py=y+293+row*36;bool hit=(MouseFlags&bit)==bit;
            DrawCircle(new P(px+6,py-7),5,hit?mint:muted,hit,hit?-1:1.5f,true);
            Label(text,px+22,py,20,hit?white:muted,0,true,false);
        }
        Check(3,"Up + down",0,0);Check(4,"Middle",1,0);Check(8,"Thumb wheel",2,0);
        Check(16,"Back",0,1);Check(32,"Forward",1,1);Check(192,"Left + right",2,1);
        Bar(x,y+355,516,1,new Color(white,.23f));
        Label("Shift + F10    Thumb panel",x,y+393,22,white);
        Label(Force.PanelReady?"TC "+Mode(In.Tc):Force.PanelLabel,x+516,y+393,22,
            (MouseFlags&256)!=0&&Force.PanelReady?mint:muted,2);
        Label(Force.PanelReady?"Press the panel or T to toggle traction control.":"Pause at zero to cross. Middle click to coast.",x,y+427,21,white,0,true);
        Label("ENTER    Start driving",x,y+494,25,gold);
        Label("ESC    Pause",x+516,y+494,22,muted,2);
    }
    int lastG=int.MinValue;
    string longitudinal="";
    void SteeringReadout(){
        var tyres=Feedback.Tyres;
        int g=(int)Round(Math.Clamp(tyres.Accel,-3,3)*100);
        if(g!=lastG){lastG=g;longitudinal=(g*.01f).ToString("+0.00;-0.00;0.00")+" g";}
        int x=48,y=Trial.Enabled?356:Trial.Ghost.Visible&&Trial.Ghost.Available?128:46;
        var hue=tyres.RearLoose?alert:tyres.Scrubbing?gold:good;
        Bar(x,y,343,130,new Color(ink,.84f));Bar(x,y,4,130,hue);
        Label(tyres.Status,x+19,y+32,22,hue);
        Label("Steering load",x+19,y+65,18,muted,0,true);
        Bar(x+150,y+54,172,7,new Color(white,.15f));
        Bar(x+150,y+54,172*Math.Clamp(tyres.Effort/.8f,0,1),7,hue);
        Label("Acceleration",x+19,y+103,18,muted,0,true);
        Label(longitudinal,x+322,y+103,23,g<0?alert:white,2);
    }
    readonly P[] routePoints=new P[80];
    public override void _Draw()
    {
        var size=GetViewportRect().Size;
        var origin=(size-new P(1920,1080))*.5f;
        DrawSetTransform(origin);
        if(Trial.Board){Records();return;}
        if(MouseCheck&&!Pause&&!Help){
            MouseTest();
            if(!string.IsNullOrEmpty(Info))Label(Info,960,84,25,white,1);
            return;
        }
        if(!HideDisplay){
            if(View!=2)Dial();
            AssistStrip();
            Route();
            if(Start)Prompt();
            PedalStrip();
            if(Trial.Enabled&&!Trial.Moving)Label("Accelerate to start    ·    J   Records    ·    L   Free drive",960,1018,21,white,1);
            // In right-hand-drive cockpits the rear-view mirror occupies the upper left.
            bool right=View==2&&Fleet.RightHand;
            if(right)DrawSetTransform(origin+new P(1920-2*48-400,0));
            if(!Start&&Feedback.Tyres.Show)SteeringReadout();
            if(Trial.Enabled)Timing();
            GhostSplit();
            if(right)DrawSetTransform(origin);
            if(!string.IsNullOrEmpty(Info))Label(Info,960,84,25,white,1);
        }
        if(Pause||Help)Guide();
    }
}
