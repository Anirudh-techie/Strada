using Godot;
using System;
using static System.MathF;
using static Scenery;
using V=Godot.Vector3;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;

// Coordinates are metres in the same raked windscreen plane as the wet film.
// Two offset rockers share one motor. Each flexible lip meets the pane at z=0.
internal sealed class WiperLinkage
{
    readonly ShaderMaterial glass;
    ShaderMaterial external;
    readonly ShaderMaterial[] exteriorArm=[null,null];
    static readonly StringName rotation=new("rocker");
    internal Node3D Arm(int i)=>arm[i];
    internal Vector4 ProfileTrack(int i)=>track[i];
    internal void Detach(){external=null;Array.Clear(exteriorArm);}
    internal void Attach(ShaderMaterial pane,int i,ShaderMaterial blade,Vector4 arc){
        external=pane;
        exteriorArm[i]=blade;
        blade.SetShaderParameter(rotation,sweep[i].W);
        blade.SetShaderParameter("hinge",new Vector2(arc.X,arc.Y));
        pane.SetShaderParameter(i==0?"track_a":"track_b",arc);
    }
    static readonly StringName sweepA=new("sweep_a"), sweepB=new("sweep_b"), clock=new("motor");
    readonly Node3D[] arm=[new(),new()],lip=[new(),new()];
    readonly Vector4[] sweep=[new(.066f,1.873f,.522f,0),new(.077f,1.721f,.501f,0)];
    readonly Vector4[] track=[new(-.125f,-.045f,.115f,.776f),new(.515f,-.047f,.137f,.729f)];
    readonly StandardMaterial3D steel=Material("30363d",.31f,.57f);
    readonly StandardMaterial3D rail=Material("252c31",.39f,.39f);
    readonly StandardMaterial3D satin=Material("17191b",.42f,.16f);
    readonly StandardMaterial3D rubber=Material("0b0d10",.62f);
    readonly StandardMaterial3D pin=Material("62656a",.33f,.72f);

    // Carry the dwell through the following stroke. Until a point is wiped
    // again its last pass predates the pause at the foot of the glass.
    float frequency=.74f,parkTime=2,delay;
    bool primed;
    public float Phase{get;private set;}

    static void Place(Node3D node,Mesh mesh,V location=default,Basis? basis=null){
        node.AddChild(new MeshInstance3D{Mesh=mesh,Position=location,Basis=basis??Basis.Identity,
            Layers=4,CastShadow=Shadow.Off});
    }
    // Closed varying oval section swept along a curved spine. The rounded
    // rectangle profile leaves a continuous glint along the stamped edges.
    static void Profile(Node3D owner,Material m,Func<float,V> spine,Func<float,Vector2> radii,int rows=36){
        const int sides=20;
        int width=sides+1;
        var p=new V[width*(rows+1)];
        var n=new V[p.Length];var uv=new Vector2[p.Length];
        float RoundCorner(float v)=>CopySign(Pow(Abs(v),.47f),v);
        for(int j=0;j<=rows;j++){
            float t=j/(float)rows;
            V c=spine(t);var r=radii(t);
            float end=Clamp01(Min(t,1-t)*rows*.5f);
            float bevel=.001f+.999f*Sqrt(end*(2-end));
            for(int k=0;k<=sides;k++){
                float a=Tau*k/sides;
                int i=j*width+k;
                p[i]=c+bevel*new V(0,r.X*RoundCorner(Cos(a)),r.Y*RoundCorner(Sin(a)));
                uv[i]=new(t,a/Tau);
            }
        }
        for(int j=0;j<=rows;j++)for(int k=0;k<=sides;k++){
            V a=p[j*width+(k+1)%sides]-p[j*width+(k+sides-1)%sides];
            V b=p[Math.Min(j+1,rows)*width+k]-p[Math.Max(j-1,0)*width+k];
            n[j*width+k]=a.Cross(b).Normalized();
        }
        Place(owner,Surface(p,n,uv,Grid(width,rows+1),m));
    }
    static float Clamp01(float v)=>Math.Clamp(v,0f,1f);
    void Fastener(Node3D node,V p,float radius,float thickness,Material m){
        Place(node,new CylinderMesh{BottomRadius=radius,TopRadius=radius*.87f,Height=thickness,
            RadialSegments=20,Rings=1,Material=m},p,new Basis(V.Right,PI*.5f));
    }
    public WiperLinkage(Node3D deck,ShaderMaterial screen){
        glass=screen;
        for(int i=0;i<2;i++){
            var a=arm[i];deck.AddChild(a);
            Vector4 d=track[i];
            a.Position=new V(d.X,d.Y,0);
            float first=d.Z, end=d.W, mid=(first+end)*.5f;
            a.AddChild(lip[i]);
            lip[i].Position=new V(0,0,-.0053f);
            // Steel spring, aerofoil, and rubber wiping edge.
            float Along(float t)=>Mathf.Lerp(first,end,t);
            float Taper(float t)=>1-1.4f*(t-.5f)*(t-.5f);
            Profile(lip[i],rubber,t=>new V(Along(t),0,.00262f),t=>new Vector2(.00132f,.00258f),72);
            Profile(a,rail,t=>new V(Along(t),0,-.0061f),t=>new Vector2(.0062f*Taper(t),.00165f),74);
            Profile(a,satin,t=>new V(Along(t),-.0008f,-.0074f-.003f*Taper(t)),t=>new Vector2(.0054f*Taper(t),.0048f*Taper(t)),72);
            Profile(a,rubber,t=>new V(Along(t),.0026f,-.01f-.0048f*Taper(t)),t=>new Vector2(.00167f,.0036f*Taper(t)),72);
            // Kinked spring arm and offset drive lug. The strip passes beneath
            // the flexible beam and joins the centre clamp at its pivot.
            V Spine(float t)=>new V(mid*t,-.004f-.028f*Sin(t*PI)*(.76f+.42f*t),-.024f-.004f*Sin(t*PI));
            Profile(a,steel,Spine,t=>new Vector2(.0078f-.0044f*t,.0042f-.0017f*t));
            Profile(a,rail,t=>Spine(t*.34f)+new V(0,0,-.003f),t=>new Vector2(.0114f-.003f*t,.005f),24);
            Profile(a,satin,t=>new V(mid+.071f*(t-.5f),0,-.018f),t=>new Vector2(.0119f,.0109f),20);
            Profile(a,rail,t=>new V(mid+.044f*(t-.5f),0,-.0064f),t=>new Vector2(.0081f,.0034f),18);
            for(int j=-1;j<=1;j+=2){
                Profile(a,rubber,t=>new V((j<0?first:end)+.015f*(t-.5f),0,-.0069f),t=>new Vector2(.0059f,.0054f),12);
                Fastener(a,new V(mid+.023f*j,0,-.006f),.0033f,.0031f,pin);
            }
            Fastener(a,new V(.011f,0,-.013f),.016f,.023f,satin);
            Fastener(a,new V(.011f,0,-.0021f),.009f,.0031f,steel);
            Fastener(a,new V(mid,0,-.003f),.004f,.0024f,satin);
            glass.SetShaderParameter(i==0?"track_a":"track_b",d);
        }
        Reset();
    }
    public void Reset(){
        Phase=delay=0;parkTime=2;frequency=.74f;primed=false;
        Pose();
    }
    void Pose(){
        for(int i=0;i<2;i++){
            Vector4 s=sweep[i];
            bool up=Phase<s.Z;
            float travel=up?Phase/s.Z:(1-Phase)/(1-s.Z);
            float q=.5f-.5f*Cos(PI*travel);
            s.W=s.X+s.Y*q;
            sweep[i]=s;
            arm[i].Rotation=new V(0,0,s.W);
            exteriorArm[i]?.SetShaderParameter(rotation,s.W);
            // Elastomer bends after each reversal as friction changes sign.
            float flex=(up?1:-1)*Mathf.SmoothStep(0,.163f,Sin(PI*travel));
            lip[i].Rotation=new V(.377f*flex,0,0);
        }
    }
    public void Step(float rain,float flow,float dt,bool audible,Soundscape sound){
        frequency=Mathf.Lerp(frequency,.606f+.304f*rain+.159f*flow,1-Exp(-dt*5.38f));
        if(dt>0){
            delay=Min(delay,1.94f*(1-Mathf.SmoothStep(.04f,.486f,rain)));
            float active=dt-Min(delay,dt);
            delay=Max(0,delay-dt);
            if((Phase>0||rain>.042f)&&active>0){
                float previous=Phase;
                Phase+=active*frequency;
                if(Phase>=1){
                    parkTime=0;
                    primed=true;
                    delay=1.94f*(1-Mathf.SmoothStep(.04f,.486f,rain));
                    Phase=delay>0||rain<=.042f?0:Phase-1;
                    if(audible)sound.Wiper();
                }else if(previous<sweep[0].Z&&Phase>=sweep[0].Z&&audible)sound.Wiper();
                Pose();
            }else parkTime=Min(2,parkTime+dt);
        }
        var pane=audible?glass:external;
        if(pane==null)return;
        pane.SetShaderParameter(sweepA,sweep[0]);
        pane.SetShaderParameter(sweepB,sweep[1]);
        pane.SetShaderParameter(clock,new Vector2(frequency,parkTime));
        pane.SetShaderParameter(Uniform.Phase,Phase+(primed?1:0));
        pane.SetShaderParameter(Uniform.Wiping,primed||Phase>0?1f:0f);
    }
}
