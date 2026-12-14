using Godot;
using System;
using static System.MathF;
using static Scenery;
using V=Godot.Vector3;

// A bounded pool of loose trim, paint and grinding sparks. Every piece travels
// independently and bounces against the local banked road.
public sealed class Debris
{
    readonly Random random=new(177);
    readonly Pass track;
    struct Piece{public V P,Vel,Spin; public float Left,Size; public int Station;public Basis Angle;public MeshInstance3D Node;}
    readonly Piece[] bits=new Piece[146];
    readonly Material[] finishes;
    float R()=>random.NextSingle();
    int cursor;
    public Debris(Node3D world,Pass road){
        track=road;
        var red=Material("af1e09",.21f,.21f);
        var spark=Material("ffe196");spark.EmissionEnabled=true;spark.Emission=new Color("ff8c26");spark.EmissionEnergyMultiplier=7.6f;
        finishes=[Material("111317",.43f), Material("eba60e",.3f,.24f),Material("88827b",.43f,.78f),red,spark];
        var mesh=new BoxMesh{Size=V.One};
        for(int i=0;i<bits.Length;i++){
            var node=new MeshInstance3D{Mesh=mesh,Visible=false,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,Layers=8};
            world.AddChild(node);
            bits[i].Node=node;
        }
    }
    public void Clear(){
        for(int i=0;i<bits.Length;i++){bits[i].Left=0;bits[i].Node.Visible=false;}
    }
    public void Spawn(in CarState state,RailHit hit,int index){
        var a=new Basis(V.Up,-state.Yaw);
        var where=state.Position+a*new V(hit.X,.48f,-hit.Z);
        var inward=track.Get(index).Right*(-hit.Side);
        var tangential=track.Get(index).Forward*hit.Slide;
        float v=Min(hit.Closing,22);
        int count=Math.Min(112,(int)(v*5+hit.Work*.00017f));
        for(int j=0;j<count;j++){
            ref var b=ref bits[cursor++%bits.Length];
            bool hot=Abs(hit.Slide)>4&&R()<.75f;
            b.Node.MaterialOverride=finishes[hot?4:v<4?0:random.Next(4)];
            b.P=where+V.Up*(R()-.5f)*.17f;
            b.Station=index;
            b.Vel=tangential*(.23f+.5f*R())+inward*R()*(.61f+.3f*v)+V.Up*(R()*(3+v*.29f)-1.25f);
            b.Spin=new V(R()-.5f,R()-.5f,R()-.5f)*43;
            b.Angle=a;
            b.Left=hot?.12f+R()*.48f:4+R()*3;
            b.Size=hot?-.0042f:.014f+.049f*R()*Min(1,v*.16f);
            b.Node.Visible=true;
        }
    }
    public void Update(float dt){
        for(int j=0;j<bits.Length;j++){
            ref var b=ref bits[j];
            if(b.Left<=0)continue;
            b.Left-=dt;
            if(b.Left<=0){b.Node.Visible=false;continue;}
            b.Vel.Y-=dt*9.81f;
            b.Vel*=Exp(-dt*.48f);
            b.P+=b.Vel*dt;
            b.Station=track.Nearest(b.Station,b.P.X,-b.P.Z);
            var r=track.Get(b.Station);
            float gap=r.Side(b.P.X,-b.P.Z);
            float ground=r.At(gap).Y+r.Grade*r.Along(b.P.X,-b.P.Z)+.013f;
            if(b.P.Y<ground){
                b.P.Y=ground;
                b.Vel.Y=Abs(b.Vel.Y)*.35f;b.Vel*=.65f;b.Spin*=.45f;
            }
            if(b.Size<0){
                var axis=new Basis(new Quaternion(V.Back,b.Vel.Normalized()));
                float w=-b.Size*Math.Min(1,b.Left*7);
                b.Node.Transform=new(axis*Basis.FromScale(new V(w,w,.009f*b.Vel.Length())),b.P);
            }else{
                b.Angle=new Basis(Quaternion.FromEuler(b.Spin*dt))*b.Angle;
                b.Node.Transform=new(b.Angle*Basis.FromScale(new V(1,.19f,1.75f)*b.Size),b.P);
            }
        }
    }
}
