using Godot;
using System;
using static Scenery;
using static System.MathF;
using V=Godot.Vector3;

public sealed partial class Coupe
{
    void SportTrim(){
        var pocket=Material("07090b",.64f);
        var dark=Material("1a1d21",.29f,.58f);
        var alloy=Material("63666b",.27f,.74f);
        var running=Shader("Diode");
        var valance=Shader("Valance");
        var projector=Shader("Projector");
        var cup=Shader("Reflector");
        var guide=Material("cad3d9",.26f,.35f);
        guide.EmissionEnabled=true;guide.Emission=new Color("c8e5f7");guide.EmissionEnergyMultiplier=.58f;
        void Fit(Mesh mesh,V pos,Basis orient,bool shadow=false){
            pivot.AddChild(new MeshInstance3D{Mesh=mesh,Transform=new(orient,pos),Layers=2,
               CastShadow=shadow?GeometryInstance3D.ShadowCastingSetting.On:GeometryInstance3D.ShadowCastingSetting.Off});
        }
        void Fastener(V a,V b,float radius,Material m){
            Fit(new CylinderMesh{Height=(b-a).Length(),TopRadius=radius,BottomRadius=radius,RadialSegments=12,Rings=1,Material=m},(a+b)*.5f,new Basis(new Quaternion(V.Up,(b-a).Normalized())));
        }
        void Patch(int nx,int ny,Func<float,float,V> shape,Material material,int face=1,bool shadow=false){
            int w=nx+1;
            var pts=new V[w*(ny+1)];var normals=new V[pts.Length];var uv=new Vector2[pts.Length];
            for(int j=0,i=0;j<=ny;j++)for(int k=0;k<=nx;k++,i++){
                float x=k/(float)nx,y=j/(float)ny;
                pts[i]=shape(x,y);uv[i]=new Vector2(x,1-y);
            }
            for(int j=0,i=0;j<=ny;j++)for(int k=0;k<=nx;k++,i++){
                V h=pts[k==nx?i:i+1]-pts[k==0?i:i-1];
                V v=pts[j==ny?i:i+w]-pts[j==0?i:i-w];
                normals[i]=face*h.Cross(v).Normalized();
            }
            var indices=Grid(w,ny+1);
            if(face<0)Array.Reverse(indices);
            Fit(Surface(pts,normals,uv,indices,material),V.Zero,Basis.Identity,shadow);
        }
        // Two-skin trailing element with a rounded leading edge.
        Patch(64,28,(u,v)=>{
            float a=u*2-1,b=v*Tau,d=.5f-.5f*Cos(b);
            return new V(.967f*a,1.365f+.067f*d+.013f*Sin(b)*(1-.59f*d)+.008f*a*a,1.762f+.237f*d+.011f*a*a);
        },carbon,1,true);
        // Seat the lens around the measured quartic section of the rear panel.
        // Roll the perimeter into the shell so its side walls stay closed.
        Patch(208,26,(u,v)=>{
            float a=2*u-1,x=.849f*a;
            float outboard=Mathf.SmoothStep(.52f,.77f,Abs(x));
            float end=Mathf.SmoothStep(.949f,1,Abs(a));
            float y=.692f+.012f*a*a+(.092f+.013f*outboard)*(v-.5f)*(1-.52f*end);
            float rim=Mathf.SmoothStep(.795f,1,Abs(2*v-1));
            float sink=end+rim-end*rim;
            float z=2.119f-.23f*Pow(x,4)+.0052f*Sin(v*PI)-.031f*sink;
            return new V(x,y,z);
        },lightBar);
        for(int side=-1;side<=1;side+=2){
            int s=side;
            // Height fit to downward ray intersections with our body shell
            // in pivot space. The added surfaces receive the same arch warp as
            // the fenders and follow their displacement field on impact.
            V Brow(float x,float z,float off){
                float a=x-.8f,b=z+1.55f;
                float y=.89211f+.10541f*a+.00086f*b-.6056f*a*a-.34088f*b*b-.10198f*a*b
                       -1.26165f*a*a*a+.25383f*b*b*b+.0514f*a*a*b-.66629f*a*b*b-.10181f*b*b*b*b;
                return new V(s*x,y+off,z);
            }
            V Recess(float u,float v,float scale,float depth){
                float k=v*2-1;
                float z=-1.548f+k*.224f*scale;
                float halfWidth=.087f*scale*(1-.46f*Pow(Abs(k),6))*(1-.098f*k);
                return Brow(.803f-.024f*k+(2*u-1)*halfWidth,z,depth);
            }
            // One set of curved louvres. Each leading edge rolls into the
            // recess and both ends disappear under the carbon surround.
            Patch(32,64,(u,v)=>Recess(u,v,1,.0071f),carbon,-s);
            Patch(32,64,(u,v)=>Recess(u,v,.925f,.009f),pocket,-s);
            for(int i=0;i<3;i++){
                int j=i;
                Patch(44,26,(u,v)=>{
                    float f=2*u-1;
                    float t=.092f+j*.276f+v*.222f-.018f*f*f;
                    float rise=.004f+.024f*Sin(PI*.69f*v)+.002f*v;
                    float wall=1-Mathf.SmoothStep(.79f,.995f,Abs(f));
                    return Recess(.5f+.493f*f,t,.948f,.0058f+rise*wall);
                },carbon,-s,true);
                Patch(44,6,(u,v)=>{
                    float f=2*u-1;
                    float t=.314f+j*.276f-.018f*f*f+.004f*v;
                    float wall=1-Mathf.SmoothStep(.79f,.995f,Abs(f));
                    return Recess(.5f+.493f*f,t,.948f,.0058f+(.006f+.024f*Sin(PI*.69f))*wall*(1-v));
                },dark,-s);
            }
            // Closed swan-neck support, shaped along its neutral axis.
            V Support(float t){
                float a=1-t;
                return new V(s*(.446f+.019f*t),.885f*a*a*a+3*1.229f*a*a*t+3*1.492f*a*t*t+1.347f*t*t*t,
                       1.503f*a*a*a+3*1.234f*a*a*t+3*1.124f*a*t*t+1.597f*t*t*t);
            }
            Patch(18,46,(u,v)=>{
                V n=Support(v+.001f)-Support(v-.001f);
                V z=new V(0,-n.Z,n.Y).Normalized();
                return Support(v)+V.Right*(.017f*Cos(Tau*u))+z*((.037f+.052f*(1-v)*(1-v))*Sin(Tau*u));
            },carbon,-1,true);
            Patch(30,12,(u,v)=>{
                float a=Tau*u;
                return new V(s*.446f+.069f*Cos(a)*(1-.26f*v),.864f+.057f*v-.018f*Sin(a),1.493f+.207f*Sin(a)*(1-.32f*v));
            },dark,-1);
            for(int i=0;i<3;i++){
                V pos=Support(.39f+.257f*i);
                Fastener(pos-V.Right*.022f,pos+V.Right*.022f,.009f,alloy);
            }
            // Domed polycarbonate with a stepped gasket, light guide and four projectors beneath it.
            V Lens(float angle,float radius,float depth){
                V c=new(s*.693f,.761f,-2.091f);
                V across=new(s*.9985f,.0462f,-.0298f);
                V vertical=new(s*.0124f,.3386f,.9408f);
                V normal=new(-s*.0536f,.9398f,-.3375f);
                return c+across*(.14f*radius*Cos(angle))+vertical*(.23f*radius*Sin(angle))+normal*depth;
            }
            // Fluted bowl, four separate matrix projectors and a continuous
            // seal. The lens domes sit inside the clear protective cover.
            Patch(112,24,(u,v)=>{
                float k=1.013f*(1-.9998f*v);
                return Lens(u*Tau,k,.012f+.0048f*k*k);
            },cup,-s);
            foreach(float dx in new[]{-.059f,.059f})foreach(float dz in new[]{-.083f,.083f}){
                V center=Lens(0,0,.012f)+new V(s*.9985f,.0462f,-.0298f)*dx+new V(s*.0124f,.3386f,.9408f)*dz;
                Patch(52,24,(u,v)=>{
                    float k=1-.9999f*v;
                    float h=.0248f-.011f*k*k+.0057f*Exp(-Pow((k-.76f)/.086f,2))-.012f*Pow(k,10);
                    V axis=new(-s*.0536f,.9398f,-.3375f);
                    V radial=new V(s*.9985f,.0462f,-.0298f)*Cos(u*Tau)+new V(s*.0124f,.3386f,.9408f)*Sin(u*Tau);
                    return center+radial*(k*.039f)+axis*h;
                },projector,-s);
            }
            Patch(112,12,(u,v)=>Lens(u*Tau,1.032f+.057f*Cos(v*Tau),.004f+.019f*Sin(v*Tau)),dark,s);
            Patch(112,10,(u,v)=>Lens(u*Tau,.953f+.028f*Cos(v*Tau),.019f+.004f*Sin(v*Tau)),alloy,s);
            Patch(112,8,(u,v)=>Lens(u*Tau,.893f+.017f*Cos(v*Tau),.023f+.003f*Sin(v*Tau)),guide,s);
            Patch(112,16,(u,v)=>{
                float r=1.041f*(1-.999f*v);
                return Lens(u*Tau,r,.015f+.048f*(1-r*r));
            },lightCover,-s);
            // Upper lighting element, centred on the scanned bumper's varying radius.
            float Front(float x)=>-2.509f+.062f*x*x+.381f*Pow(x,4);
            // The emitter, optical channel and housing share a continuous
            // surface. A stepped stack of thin strips could clip at the tips.
            Patch(68,14,(u,v)=>{
                float x=.525f+u*.252f;
                float h=Min(1,Min(u,1-u)*9f);
                float taper=.06f+.94f*Sqrt(h*(2-h));
                return new V(s*x,.469f+.022f*u+.044f*taper*(v-.5f),Front(x)-.013f-.006f*Sin(v*PI)*taper);
            },running,-s);
            // A moulded surround with a rolled return, extending into the fascia.
            Patch(72,36,(u,v)=>{
                float round=1-.34f*Pow(Abs(2*u-1),12);
                float x=.515f+.495f*(u-.5f)+.028f*(v-.5f);
                float y=.403f+.017f*u*u+.205f*(v-.5f)*round;
                float wall=Max(Mathf.SmoothStep(.85f,1,Abs(2*u-1)),Mathf.SmoothStep(.77f,1,Abs(2*v-1)));
                float z=2.139f-.233f*Pow(x,4)-.032f*wall+.002f*Sin(PI*v);
                return new V(s*x,y,z);
            },valance,s);
            // Corner vents return into the bumper at both sides.
            Patch(28,42,(u,v)=>{
                float x=.768f+.066f*u+.018f*v;
                float y=.323f+.165f*v*(1-.22f*Pow(Abs(2*u-1),6));
                float wall=Max(Mathf.SmoothStep(.68f,1,Abs(2*u-1)),Mathf.SmoothStep(.83f,1,Abs(2*v-1)));
                float rib=Mathf.SmoothStep(.63f,1,Sin(v*Tau*6));
                float z=2.134f-.222f*Pow(x,4)+rib*.0038f-.026f*wall;
                return new V(s*x,y,z);
            },dark,s);
            for(int k=0;k<3;k++){
                int j=k;
                Patch(16,10,(u,v)=>{
                    float a=v*Tau;
                    return new V(s*(.247f+.198f*j+.033f*u+.007f*Cos(a)),.159f+.003f*u+.016f*j+.075f*Sin(a)*(.46f+u*.54f),1.612f+.552f*u-.033f*j);
                },dark,1,true);
            }
        }
    }
}
