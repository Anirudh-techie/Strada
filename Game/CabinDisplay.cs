using Godot;
using System;
using static System.MathF;
using P=Godot.Vector2;

public partial class CabinDisplay:Node2D
{
    public SenderPack Senders;
    public CarState Data;
    public float Time;
    readonly Font font=new SystemFont{FontNames=["Bahnschrift","Segoe UI"],FontWeight=600};
    static readonly Color white=new("eff1eb"),red=new("ec4125"),blue=new("54b8fa"),dim=new("98adb9"),gold=new("ffb957");
    void Text(string text,float x,float y,int size,Color color)=>DrawString(font,new P(x-320,y),text,HorizontalAlignment.Center,640,size,color);
    void PaintClock(int index,string name,float value,string low,string high){
        P o=new(128+256*index,128);
        Color lit=new("e2d8ac");
        DrawCircle(o,123,new Color("10100e"));
        DrawArc(o,88,0,Tau,72,new Color("737467"),2,true);
        bool clock=index==0;
        int n=clock?12:8;
        float start=PI*(clock?1.5f:1.22f);
        float span=PI*(clock?2:.56f);
        for(int j=0;j<=n;j++){
            var d=P.FromAngle(start+span*j/n);
            DrawLine(o+d*83,o+d*(j%2==0?68:74),lit,3,true);
        }
        if(clock){
            Text("60",o.X,82,22,lit);
            var seconds=P.FromAngle(start+Time*Tau/60);
            DrawLine(o-seconds*13,o+seconds*66,gold,4,true);
            DrawLine(o,o+P.FromAngle(start+Time*Tau/3600)*41,lit,6,true);
            Text(name,o.X,174,21,lit);
        }else{
            Text(name,o.X,158,26,lit);Text(low,o.X-56,111,22,lit);Text(high,o.X+56,111,22,lit);
            var dir=P.FromAngle(start+Math.Clamp(value,0,1)*span);
            DrawLine(o+new P(0,31),o+dir*76,red,4,true);
            DrawCircle(o+new P(0,31),10,new Color("626360"));
        }
    }
    static readonly Color scanline=new("0e2032"),gaugeLine=new("081324"),trackFill=new("2a3846");
    static readonly string[] labels=PercentLabels();
    static string[] PercentLabels(){
        var a=new string[101];
        for(int i=0;i<=100;i++)a[i]=i+" %";
        return a;
    }
    int lastTenth=-1;
    string clockText;
    public override void _Draw(){
        var tenth=(int)(Time*10);
        if(tenth!=lastTenth||clockText==null){
            lastTenth=tenth;clockText=TimeSpan.FromSeconds(Time).ToString(@"m\:ss\.f");
        }
        if(Fleet.Id==4){
            PaintClock(0,"LAP",0,"","");
            PaintClock(1,"AMP",.5f+Senders.Amps/60,"−","+");
            PaintClock(2,"OIL",Senders.OilBar/8,"0","8");
            PaintClock(3,"TEMP",Senders.Water,"C","H");
            PaintClock(4,"FUEL",Senders.Fuel,"E","F");return;
        }
        DrawRect(new(0,0,672,336),new Color("07101a"));
        if(Fleet.Id==3){
            Text(clockText,336,260,207,gold);return;
        }
        bool r=Fleet.Id==1;
        var accent=r?red:blue;
        for(int i=0;i<336;i+=4)DrawLine(new(0,i),new(672,i),scanline,2);
        DrawRect(new(0,0,672,54),new Color(r?"24272e":"173454"));
        DrawRect(new(0,54,672,4),accent);
        Text(r?"MULTI FUNCTION METER":"PERFORMANCE",221,40,31,white);
        Text(clockText,565,40,34,white);
        P c=new(r?170:498,191);
        for(int j=1;j<=3;j++)DrawArc(c,37*j,0,Tau,68,dim,2,true);
        DrawLine(c-P.Right*124,c+P.Right*124,dim,2);
        DrawLine(c-P.Down*120,c+P.Down*120,dim,2);
        var g=new P(Data.Ay,-Data.Ax)/9.80665f;
        var pos=c+g.LimitLength(1.5f)*74;
        DrawCircle(pos,16,accent);DrawCircle(pos,8,white);
        var stack=r?322:40;
        Text($"{g.Length():F2}   G",stack+149,139,64,white);
        for(int k=0;k<2;k++){
            int y=206+70*k;
            var v=k==0?Data.Throttle:Data.Brake;
            Text(k==0?"THROTTLE":"BRAKE",stack+74,y,26,dim);
            Text(labels[Math.Clamp((int)Round(100*v),0,100)],stack+252,y,31,white);
            DrawRect(new(stack,y+8,299,18),trackFill);
            DrawRect(new(stack,y+8,299*v,18),k==0?accent:gold);
            for(int i=1;i<20;i++)DrawRect(new(stack+15*i,y+8,2,18),gaugeLine);
        }
    }
}
