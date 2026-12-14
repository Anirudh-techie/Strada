using System;
using Godot;
using static System.MathF;
using V=Godot.Vector3;

public sealed class Tracks
{
    readonly Pass track;
    readonly ShaderMaterial mat=Scenery.Shader("Marks");
    readonly V[] last=new V[4];
    readonly MultiMesh mm;
    float time;
    int next;
    const int Capacity=1792;
    public Tracks(Node3D world,Pass course){
        track=course;
        mm=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
            Mesh=new PlaneMesh{Size=Vector2.One,Material=mat},UseCustomData=true,InstanceCount=Capacity,VisibleInstanceCount=0};
        world.AddChild(new MultiMeshInstance3D{Multimesh=mm,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,Layers=8});
    }
    public void Clear(){
        next=0;mm.VisibleInstanceCount=0;Array.Clear(last);
    }
    public void Update(in CarState s,int station,float wet,float dt){
        if(dt<=0)return;
        time+=dt;mat.SetShaderParameter(Uniform.Age,time);
        var axis=new Basis(V.Up,-s.Yaw);
        for(int j=0;j<4;j++){
            var wheel=s.Corner(j);
            float power=Math.Clamp((wheel.Power-1500)/14500,0,1);
            float slip=Math.Clamp((Max(Abs(wheel.Slip),Abs(wheel.Angle))-.064f)*6,0,1);
            float opacity=Math.Clamp(.72f*power*slip+.24f*wet,0,.72f);
            if(opacity<.027f||s.Speed<1.13f||wheel.Load<240){last[j]=V.Zero;continue;}
            var hub=s.Position+axis*new V((j%2==0?-1:1)*Dynamics.HalfTrack(j),0,j<2?-Dynamics.Front:Dynamics.Back);
            int k=track.Nearest(station,hub.X,-hub.Z);
            var r=track.Get(k);
            float gap=r.Side(hub.X,-hub.Z);
            if(Abs(gap)>4.58f){last[j]=V.Zero;continue;}
            hub.Y=r.At(gap).Y+r.Along(hub.X,-hub.Z)*r.Grade+.014f+Pass.Ripple(k*track.Ds,gap);
            var prev=last[j];
            if(prev==V.Zero){last[j]=hub;continue;}
            var d=hub-prev;
            if(d.LengthSquared()<.26f)continue;
            last[j]=hub;
            var up=new V(-r.Dz*r.Bank-r.Dx*r.Grade,1,-r.Dx*r.Bank+r.Dz*r.Grade).Normalized();
            var b=new Basis(d.Cross(up).Normalized()*(j<2?.273f:.326f),up,-d*1.038f);
            mm.SetInstanceTransform(next,new(b,(prev+hub)*.5f));
            mm.SetInstanceCustomData(next,new Color(opacity,0,wet,time));
            next=(next+1)%Capacity;
            if(mm.VisibleInstanceCount<Capacity)mm.VisibleInstanceCount++;
        }
    }
}
