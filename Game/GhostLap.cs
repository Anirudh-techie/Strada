using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Godot;

// One chronological path per class. The time lookup follows every manoeuvre.
// The distance lookup compares first arrivals, even across a spin or a stop.
public sealed class GhostLap
{
    [StructLayout(LayoutKind.Sequential)]
    readonly record struct Pose(float T,float D,float X,float Y,float Z,float Yaw,float Pitch,float Roll)
    {
        public Pose(float t,float d,in CarState s):this(t,d,s.X,s.Y,-s.Z,s.Yaw,s.Pitch,s.Roll){}
        public bool Safe=>float.IsFinite(T+D+X+Y+Z+Yaw+Pitch+Roll)&&
            Math.Abs(X)+Math.Abs(Y)+Math.Abs(Z)<10000&&Math.Abs(Pitch)+Math.Abs(Roll)<20;
    }
    const int Max=45002; // 30 minutes at 25 Hz
    readonly List<Pose> capture=new(5400);
    Pose[] route=Array.Empty<Pose>();
    string loaded;
    float elapsed,furthest;
    bool active,overflow;
    public bool Visible=true;
    public bool Available=>route.Length>1;
    public bool IsBest{get;private set;}
    public float Duration=>Available?route[^1].T:0;
    public float Gap{get;private set;}=float.NaN;
    public float Recent{get;private set;}=float.NaN;
    public bool Running=>active&&elapsed>0;
    public void Start(string saved,double? best,float length,in CarState car,bool valid){
        if(loaded!=saved){
            route=Array.Empty<Pose>();loaded=saved;
            if(saved!=null&&saved.StartsWith("SP41-1/")&&saved.Length<Max*44){
                try{
                    var bytes=Convert.FromBase64String(saved[7..]);
                    if(bytes.Length%32==0&&bytes.Length>=64){
                        var list=MemoryMarshal.Cast<byte,Pose>(bytes);
                        bool ok=list.Length<=Max&&list[0].T==0&&list[0].D==0&&list[^1].D==length;
                        for(int i=0;ok&&i<list.Length;i++)ok=list[i].Safe&&list[i].D<=length&&
                            (i==0||list[i].T>list[i-1].T&&list[i].D>=list[i-1].D);
                        if(ok)route=list.ToArray();
                    }
                }catch(FormatException){} // Retain the official PB if the optional route is corrupt.
            }
        }
        IsBest=Available&&best.HasValue&&Math.Abs(Duration-best.Value)<.0005;
        capture.Clear();elapsed=furthest=0;overflow=false;
        Gap=Recent=float.NaN;active=valid;
        if(valid)capture.Add(new Pose(0,0,car));
    }
    public void Cancel(){active=false;Gap=Recent=float.NaN;}
    public void Update(double time,double distance,float length,in CarState car){
        if(!active)return;
        elapsed=(float)time;
        furthest=Math.Clamp((float)distance,furthest,length-.001f);
        if(overflow||elapsed-capture[^1].T<.0399f)return;
        if(capture.Count>=Max-1){overflow=true;return;}
        capture.Add(new Pose(elapsed,furthest,car));
        if(!Available)return;
        Gap=elapsed-AtDistance(route,furthest);
        if(furthest>100){
            float past=furthest-100;
            Recent=Gap-(AtDistance(capture,past)-AtDistance(route,past));
        }
    }
    public string Finish(double time,float length,in CarState car,bool personalBest){
        if(!active||overflow||capture.Count<2||!double.IsFinite(time)||time<=0||
            (!personalBest&&Available&&(float)time>=Duration))return null;
        if(capture[^1].T>=(float)time)capture.RemoveAt(capture.Count-1);
        capture.Add(new Pose((float)time,length,car));
        return "SP41-1/"+Convert.ToBase64String(MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(capture)));
    }
    static float AtDistance(IReadOnlyList<Pose> samples,float d){
        int a=0,b=samples.Count-1;
        while(b-a>1){int m=(a+b)/2;if(samples[m].D<d)a=m;else b=m;}
        var x=samples[a];var y=samples[b];
        return x.D==y.D?x.T:Mathf.Lerp(x.T,y.T,(d-x.D)/(y.D-x.D));
    }
    public bool Playback(out Transform3D transform){
        transform=Transform3D.Identity;
        if(!Visible||!Available||!Running||elapsed>=Duration)return false;
        int a=0,b=route.Length-1;
        while(b-a>1){int m=(a+b)/2;if(route[m].T<elapsed)a=m;else b=m;}
        var x=route[a];var y=route[b];
        float t=(elapsed-x.T)/(y.T-x.T);
        var rot=new Basis(Vector3.Up,-Mathf.LerpAngle(x.Yaw,y.Yaw,t))*
            new Basis(Vector3.Right,Mathf.LerpAngle(x.Pitch,y.Pitch,t))*
            new Basis(Vector3.Back,Mathf.LerpAngle(x.Roll,y.Roll,t));
        transform=new Transform3D(rot,new Vector3(x.X,x.Y,x.Z).Lerp(new Vector3(y.X,y.Y,y.Z),t));
        return true;
    }
}
