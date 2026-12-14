using System;
using System.Runtime.InteropServices;
using Godot;
using static System.MathF;

[StructLayout(LayoutKind.Sequential)]
public struct Wheel
{
    public float Omega, Phase, Slip, Angle, Load, Compression, AbsScale, Steer, Power;
}

[StructLayout(LayoutKind.Sequential)]
public struct CarState
{
    public float X,Z,Y,Yaw,U,V,YawRate,Vy,Pitch,Roll,PitchRate,RollRate;
    public float Rpm,Steer,Throttle,Brake,Shift,Lockout,TcScale,Ax,Ay,Down,Drag;
    public int Gear;
    public Wheel FL,FR,RL,RR;
    public float Nose,Rear,LeftFront,RightFront,LeftRear,RightRear;
    public readonly float Damage=>Nose+Rear+LeftFront+RightFront+LeftRear+RightRear;
    public readonly float Bend(int i)=>i switch{0=>LeftFront,1=>RightFront,2=>LeftRear,_=>RightRear};
    public readonly Wheel Corner(int i) => i switch { 0=>FL, 1=>FR, 2=>RL, _=>RR };
    public readonly Vector3 Position => new(X,Y,-Z);
    public readonly float Speed => Sqrt(U*U+V*V);
    public readonly float MaxSteer => .047f+.514f/(1+U*U*.0062f);
}
[StructLayout(LayoutKind.Sequential)]
public struct Controls
{
    public float Steer,Throttle,Brake,Smoothing;
    public int Auto,Tc,Abs,Request,Stability,Mouse;
}
[StructLayout(LayoutKind.Sequential)]
public unsafe struct RoadInput
{
    public fixed float H[4], Grip[4];
    public float Grade,Bank;
}
[StructLayout(LayoutKind.Sequential)]
public struct RailHit
{
    public float X,Z,Nx,Nz,Closing,Slide,Impulse,Work,Delta,Side;
}
public static unsafe class Dynamics
{
    public const double Dt=.0025;
    internal static readonly float[] Shape=new float[11];
    public static float Front=>Shape[0];
    public static float Back=>Shape[1];
    public static float HalfTrack(int j)=>Shape[j<2?2:3];
    public static float Radius(int j)=>Shape[j<2?4:5];
    internal static readonly delegate* unmanaged[Cdecl]<int,float,int> mouseHaptic;
    internal static readonly delegate* unmanaged[Cdecl]<float,float> engineNm;
    internal static readonly delegate* unmanaged[Cdecl]<nint> wheelOpen;
    internal static readonly delegate* unmanaged[Cdecl]<nint,int,int> wheelPulse;
    internal static readonly delegate* unmanaged[Cdecl]<nint,int,int> wheelPanel;
    internal static readonly delegate* unmanaged[Cdecl]<nint,nint,int,int> wheelWait;
    internal static readonly delegate* unmanaged[Cdecl]<nint,int> wheelMotor;
    internal static readonly delegate* unmanaged[Cdecl]<nint,int> wheelFreeSpin;
    internal static readonly delegate* unmanaged[Cdecl]<nint,int,int> wheelTorque;
    internal static readonly delegate* unmanaged[Cdecl]<nint,int> wheelClose;
    static readonly delegate* unmanaged[Cdecl]<int,int> choose;
    static readonly delegate* unmanaged[Cdecl]<float*,void> geometry;
    internal static void Select(int i){
        if(choose(i)==0)throw new ArgumentOutOfRangeException(nameof(i));
        fixed(float* p=Shape)geometry(p);
    }
    static readonly delegate* unmanaged[Cdecl]<CarState*,Controls*,RoadInput*,Vector3*,void> tick;
    static readonly delegate* unmanaged[Cdecl]<CarState*,float,float,float,RailHit*,void> contact;
    static Dynamics()
    {
        string dir=OS.HasFeature("editor")?ProjectSettings.GlobalizePath("res://"):OS.GetExecutablePath().GetBaseDir();
        var file=OperatingSystem.IsMacOS()?"StradaPhysics-"+(RuntimeInformation.ProcessArchitecture==Architecture.Arm64?"arm64":"x64")+".dylib":"StradaPhysics.dll";
        if(OperatingSystem.IsMacOS()&&!OS.HasFeature("editor"))dir=System.IO.Path.GetFullPath(System.IO.Path.Combine(dir,"..","Frameworks"));
        var dll=NativeLibrary.Load(System.IO.Path.Combine(dir,file));
        mouseHaptic=(delegate* unmanaged[Cdecl]<int,float,int>)NativeLibrary.GetExport(dll,"mouseHaptic");
        engineNm=(delegate* unmanaged[Cdecl]<float,float>)NativeLibrary.GetExport(dll,"engineNm");
        wheelOpen=(delegate* unmanaged[Cdecl]<nint>)NativeLibrary.GetExport(dll,"wheelOpen");
        wheelPanel=(delegate* unmanaged[Cdecl]<nint,int,int>)NativeLibrary.GetExport(dll,"wheelPanel");
        wheelWait=(delegate* unmanaged[Cdecl]<nint,nint,int,int>)NativeLibrary.GetExport(dll,"wheelWait");
        wheelMotor=(delegate* unmanaged[Cdecl]<nint,int>)NativeLibrary.GetExport(dll,"wheelMotor");
        wheelPulse=(delegate* unmanaged[Cdecl]<nint,int,int>)NativeLibrary.GetExport(dll,"wheelPulse");
        wheelFreeSpin=(delegate* unmanaged[Cdecl]<nint,int>)NativeLibrary.GetExport(dll,"wheelFreeSpin");
        wheelTorque=(delegate* unmanaged[Cdecl]<nint,int,int>)NativeLibrary.GetExport(dll,"wheelTorque");
        wheelClose=(delegate* unmanaged[Cdecl]<nint,int>)NativeLibrary.GetExport(dll,"wheelClose");
        choose=(delegate* unmanaged[Cdecl]<int,int>)NativeLibrary.GetExport(dll,"selectCar");
        geometry=(delegate* unmanaged[Cdecl]<float*,void>)NativeLibrary.GetExport(dll,"geometry");
        contact=(delegate* unmanaged[Cdecl]<CarState*,float,float,float,RailHit*,void>)NativeLibrary.GetExport(dll,"railContact");
        var size=(delegate* unmanaged[Cdecl]<int>)NativeLibrary.GetExport(dll,"stateBytes");
        if(size()!=sizeof(CarState)) throw new Exception("Rebuild StradaPhysics.dll");
        tick=(delegate* unmanaged[Cdecl]<CarState*,Controls*,RoadInput*,Vector3*,void>)NativeLibrary.GetExport(dll,"advanceSensed");
    }
    public static RailHit Contact(ref CarState s,float gap,float dx,float dz){
        RailHit result=default;
        fixed(CarState* p=&s)contact(p,gap,dx,dz,&result);
        return result;
    }
    // Front lateral forces in N, followed by the static front axle load in N.
    public static Vector3 Tick(ref CarState state,Controls input,RoadInput road)
    {
        Vector3 front;
        fixed(CarState* s=&state) tick(s,&input,&road,&front);
        return front;
    }
}

public readonly struct Station
{
    public readonly float X,Z,H,Dx,Dz,Grade,Bank,K;
    public Station(ReadOnlySpan<float> data)
    {
        X=data[0];Z=data[1];H=data[2];Dx=data[3];Dz=data[4];Grade=data[5];Bank=data[6];K=data[7];
    }
    public Vector3 Right => new(Dz,0,Dx);
    public Vector3 Forward => new(Dx,0,-Dz);
    public float Yaw => Atan2(Dx,Dz);
    public float Side(float x,float z)=>(x-X)*Dz-(z-Z)*Dx;
    public float Along(float x,float z)=>(x-X)*Dx+(z-Z)*Dz;
    public Vector3 At(float side=0,float up=0)=>new(X+side*Dz,H+up+Bank*side-.00145f*side*side,-Z+side*Dx);
}
public sealed class Pass
{
    public readonly Station[] Road;
    public readonly int N, Grid;
    public readonly float Ds,Unit;
    public readonly float[] Heights;
    public float Length=>N*Ds;
    public Pass()
    {
        var bytes=FileAccess.GetFileAsBytes("res://Art/Pass.bin");
        var f=MemoryMarshal.Cast<byte,float>(bytes.AsSpan());
        N=BitConverter.ToInt32(bytes,0);Ds=f[1];Grid=BitConverter.ToInt32(bytes,8);Unit=f[3];
        Road=new Station[N];
        for(int i=0;i<N;i++) Road[i]=new Station(f.Slice(4+8*i,8));
        Heights=f.Slice(4+8*N).ToArray();
    }
    public float Ground(int i,int j)=>Heights[i+j*(Grid+1)];
    public float Height(float x,float z)
    {
        float ix=x/Unit+Grid/2,iz=z/Unit+Grid/2;
        int i=Math.Clamp((int)ix,0,Grid-1),j=Math.Clamp((int)iz,0,Grid-1);
        // Match the actual two triangles in Scenery.Grid, including their diagonal.
        float u=ix-i,v=iz-j;
        float e=Ground(i+1,j),s=Ground(i,j+1);
        return u+v<=1 ? Ground(i,j)*(1-u-v)+e*u+s*v
                      : Ground(i+1,j+1)*(u+v-1)+e*(1-v)+s*(1-u);
    }
    public int Wrap(int i)=>(i%N+N)%N;
    public Station Get(int i)=>Road[Wrap(i)];
    public int Index(float m)=>Wrap((int)Round(m/Ds));
    public int Nearest(int i,float x,float z)
    {
        int j=i;
        for(int n=0;n<3;n++){
            var r=Road[j];
            int delta=(int)Round(r.Along(x,z)/Ds);
            if(delta==0)break;
            j=Wrap(j+delta);
        }
        return j;
    }
    public static float Ripple(float d,float side)
    {
        return .0017f*Sin(d*1.46f+side*.9f)+.0008f*Sin(3.1f*d-side*1.8f)+.0024f*Sin(.62f*d)
            +.00048f*Sin(d*5.4f+2*side);
    }
    public unsafe RoadInput Sample(in CarState s,int nearest,out float grit)
    {
        var r=Road[nearest];
        float gap=r.Side(s.X,s.Z);
        float sin=Sin(s.Yaw),cos=Cos(s.Yaw);
        float g=r.Grade/(1-r.K*gap),b=r.Bank-.0029f*gap;
        float c=cos*r.Dz+sin*r.Dx,t=sin*r.Dz-cos*r.Dx;
        RoadInput outp=new(){Grade=g*c+b*t,Bank=b*c-g*t};
        grit=0;
        for(int j=0;j<4;j++){
            float l=j<2?Dynamics.Front:-Dynamics.Back;
            float side=(j%2==0?-1:1)*Dynamics.HalfTrack(j);
            float x=s.X+l*sin+side*cos,z=s.Z+l*cos-side*sin;
            int k=Nearest(nearest,x,z);
            var p=Road[k];
            float v=p.Side(x,z),d=p.Along(x,z)/(1-p.K*v),dist=k*Ds+d;
            float gravel=Math.Clamp((Abs(v)-4.53f)*4,0,1);
            outp.H[j]=p.H+p.Grade*d+p.Bank*v-.00145f*v*v+Ripple(dist,v)*(1+gravel*2.2f);
            outp.Grip[j]=(1-gravel*.53f)*Weather.Grip(v,dist,s.Speed);
            grit+=gravel*.25f;
        }
        return outp;
    }
    public ShaderMaterial RailSurface;
    readonly Vector4[] folds=new Vector4[8];
    int foldCount,nextFold;
    public void ClearRail(){
        nextFold=foldCount=0;
        RailSurface.SetShaderParameter(Uniform.Count,0);
    }
    public RailHit Guard(ref CarState s,int i)
    {
        var r=Road[i];
        float gap=r.Side(s.X,s.Z);
        if(Abs(gap)<2.88f)return default;
        float deflection=0;
        var rail=r.At(Sign(gap)*5.83f);
        for(int j=0;j<foldCount;j++){
            var f=folds[j];
            float dist=new Vector2(rail.X-f.X,rail.Z-f.Y).Length();
            if(dist<3.8f)deflection+=(1-Mathf.SmoothStep(.04f,3.8f,dist))*new Vector2(f.Z,f.W).Length();
        }
        var hit=Dynamics.Contact(ref s,gap-Sign(gap)*deflection,r.Dx,r.Dz);
        if(hit.Closing>3&&hit.Work>4200){
            float bend=Math.Clamp(hit.Impulse*.000021f,.023f,.256f);
            var point=s.Position+new Basis(Vector3.Up,-s.Yaw)*new Vector3(hit.X,0,-hit.Z);
            var where=Get(Nearest(i,point.X,-point.Z));
            var centre=where.At(Sign(gap)*5.83f);
            var push=where.Right*Sign(gap)*bend;
            folds[nextFold]=new Vector4(centre.X,centre.Z,push.X,push.Z);
            nextFold=(nextFold+1)%folds.Length;
            foldCount=Math.Min(folds.Length,foldCount+1);
            RailSurface.SetShaderParameter(Uniform.Impacts,folds);
            RailSurface.SetShaderParameter(Uniform.Count,foldCount);
        }
        return hit;
    }
}
