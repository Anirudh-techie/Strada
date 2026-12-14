using Godot;
using System;
using static Scenery;
using static System.MathF;
using V=Godot.Vector3;

// Added parts are in sprung-body coordinates with x right and +z rearward.
public sealed partial class Coupe
{
    void FinishBody()
    {
        var shadow=Material("090c0e",.54f);
        var satin=Material("3b3b3c",.34f,.63f);
        var pin=Material("a4a3a0",.24f,.89f);
        var trim=Material("202225",.33f,.44f);
        var hotLip=Shader("Tailpipe");
        var well=Material("060607");
        
        void Part(Mesh mesh, V at, Basis b){
            pivot.AddChild(new MeshInstance3D{Mesh=mesh,Transform=new(b,at),Layers=2,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
        void Piece(V p,V dim,Material mat,float angle=0){
            Part(new BoxMesh{Size=dim,Material=mat},p,new Basis(V.Up,angle));
        }
        void Ring(V p,float radius,float r,Material mat) {
            Part(new TorusMesh{InnerRadius=radius-r,OuterRadius=radius+r,Material=mat,Rings=64,RingSegments=10},p,new Basis(V.Right,PI/2));
        }
        void Rod(V p,V q,float radius,Material mat){
            Part(new CylinderMesh{TopRadius=radius,BottomRadius=radius,RadialSegments=10,Material=mat,Height=p.DistanceTo(q)},(p+q)*.5f,new Basis(new Quaternion(V.Up,(q-p).Normalized())));
        }
        // Curved mouldings follow the wraparound tail. Points are at the centre of each strip.
        void Spline(float half,float y,float z,float wrap,float sag,float width,Material paint,float depth=.008f){
            const int n=64;
            V[] points=new V[(n+1)*4], normals=new V[points.Length];
            Vector2[] uv=new Vector2[points.Length];
            for(int i=0;i<=n;i++){
                float t=i*2f/n-1,f=Pow(Abs(t),3.46f),a=t*half;
                V centre=new(a,y+sag*t*t,z-wrap*f);
                var normal=new V(3.46f*wrap*CopySign(Pow(Abs(t),2.46f),t)/half,0,1).Normalized();
                for(int j=0;j<4;j++){
                    float v=j/3f;
                    points[4*i+j]=centre+V.Up*(v-.5f)*width+normal*(j is 1 or 2?depth*.4f:-depth);
                    normals[4*i+j]=(normal+V.Up*(v-.5f)*1.68f).Normalized();
                    uv[4*i+j]=new(t,v);
                }
            }
            Part(Surface(points,normals,uv,Grid(4,n+1),paint),V.Zero,Basis.Identity);
        }
        Spline(.425f,.903f,1.191f,.078f,.012f,.016f,shadow);
        Spline(.181f,1.202f,.512f,.006f,.001f,.014f,lamp);
        var font=new SystemFont{FontNames=["Arial"],FontWeight=700};
        var lab=Letter(pivot,"P O R S C H E",font,new V(0,.672f,2.1295f),Basis.Identity,.035f,new Color("d9d6ca"));
        lab.Layers=2; lab.Shaded=false;
        var badge=Letter(pivot,"GT3 RS",new SystemFont{FontNames=["Bahnschrift"],FontWeight=760,FontItalic=true},new V(0,.592f,2.108f),Basis.Identity,.049f,new Color("0b0b0a"));
        badge.Layers=2;badge.Shaded=false;
        for(int i=-1;i<=1;i+=2) {
            float s=i;
            Ring(new(s*.098f,.271f,2.143f),.063f,.006f,satin);
            Ring(new(s*.098f,.271f,2.148f),.058f,.003f,hotLip);
            Ring(new(s*.098f,.271f,2.157f),.0605f,.0026f,hotLip);
            Ring(new(s*.098f,.271f,2.153f),.055f,.0021f,satin);
            Ring(new(s*.098f,.271f,2.141f),.05f,.004f,trim);
            Rod(new(s*.204f,.418f,2.159f),new(s*.204f,.418f,2.163f),.006f,satin);
            Piece(new(s*.19f,.489f,2.131f),new(.089f,.011f,.017f),well);
            Piece(new(s*.19f,.487f,2.139f),new(.065f,.004f,.008f),pin);
            // Outer plates clamped to the carbon span and adjustable trailing flap.
            for(int bolt=0;bolt<4;bolt++){
                float z=1.455f+.146f*bolt;
                var p=new V(s*.981f,1.349f+.014f*bolt,z);
                Rod(p,p+V.Right*(s*.004f),.0097f,satin);
                Rod(p+V.Right*(s*.004f),p+V.Right*(s*.005f),.0056f,pin);
            }
            var logo=Letter(pivot,"RS",new SystemFont{FontNames=["Bahnschrift"],FontWeight=830,FontItalic=true},
                new V(s*.987f,1.422f,1.707f),new Basis(V.Up,s*PI*.5f),.071f,new Color("959798"));
            logo.Layers=2;logo.Shaded=true;
            // Recessed fasteners at the bottom of the swan neck.
            for(int j=0;j<2;j++) {
                var foot=new V(s*.484f,.896f,1.42f+j*.104f);
                Rod(foot,foot+V.Up*.018f,.009f,satin);
                Rod(foot+V.Up*.018f,foot+V.Up*.021f,.006f,pin);
            }
        }
    }
}
