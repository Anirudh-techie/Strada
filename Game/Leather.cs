using Godot;
using static System.MathF;
using static Scenery;
using V=Godot.Vector3;

public sealed partial class Cabin
{
    // A continuous wrap with palm swells, thumb scallops and a sunken join.
    // The same section defines the leather surface and all thread anchors.
    static V GripPoint(float a,float b,float height=0)
    {
        var radial=new V(Cos(a),Sin(a),0);
        float y=radial.Y;
        float palm=Exp(-Pow((y-.159f)/.315f,4));
        float thumb=Exp(-Pow((y-.311f)/.119f,2));
        float channel=Exp(-Pow((b-2.204f)/.093f,2));
        float radius=.161f-.0033f*palm-.0046f*thumb;
        float wall=.019f+.004f*palm+.001f*thumb-.00061f*channel+height;
        float front=.0204f+.0037f*palm-.0022f*thumb-.00061f*channel+height;
        var point=radial*(radius+Cos(b)*wall)+V.Back*(front*Sin(b)+.0029f*palm);
        point.Y+=.0062f*Pow(Max(-y,0),20);
        return point;
    }
    readonly ShaderMaterial gripMat=Shader("RaceGrip",("grain","leather_white_nor_gl.jpg"));
    readonly StandardMaterial3D stitch=Material("996422",.8f),thread=Material("b78328",.844f);
    void Grip()
    {
        const int w=97,h=289;
        V[] v=new V[w*h],n=new V[v.Length];Vector2[] uv=new Vector2[v.Length];
        for(int j=0;j<h;j++)for(int i=0;i<w;i++){
            int k=j*w+i;
            uv[k]=new(j/(h-1f),i/(w-1f));
            v[k]=GripPoint(Tau*uv[k].X,Tau*uv[k].Y);
        }
        for(int j=0;j<h;j++)for(int i=0;i<w;i++){
            var ring=v[j*w+(i+1)%(w-1)]-v[j*w+(i+w-2)%(w-1)];
            var arc=v[(j+1)%(h-1)*w+i]-v[(j+h-2)%(h-1)*w+i];
            n[j*w+i]=arc.Cross(ring).Normalized();
        }
        var ix=Grid(w,h);System.Array.Reverse(ix);
        Part(rim,Surface(v,n,uv,ix,gripMat),V.Zero);

        const int count=168;
        stitch.MetallicSpecular=.117f;
        var strands=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
            Mesh=new CylinderMesh{BottomRadius=.00046f,TopRadius=.00046f,Height=1,RadialSegments=6,Material=stitch},
            InstanceCount=4*count};
        int next=0;
        void Strand(V a,V b){
            var d=b-a;
            var rotation=new Basis(new Quaternion(V.Up,d.Normalized()));
            var scale=Basis.FromScale(new V(1,d.Length(),1));
            strands.SetInstanceTransform(next++,new Transform3D(rotation*scale,(a+b)*.5f));
        }
        for(int i=0;i<count;i++){
            float step=Tau/count,a=i*step;
            if(i==count/4-1||i==count/4)continue;
            var cinch=GripPoint(a+step*.71f,2.204f,.00046f);
            foreach(float flank in new[]{2.033f,2.375f}){
                var anchor=GripPoint(a+step*.085f,flank,.00004f);
                Strand(anchor,cinch);
                Strand(anchor,GripPoint(a+.81f*step,flank,.00006f));
            }
        }
        strands.VisibleInstanceCount=next;
        rim.AddChild(new MultiMeshInstance3D{Multimesh=strands,Layers=4,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }

    void Scuttle()
    {
        // One rolled surface from the weather seal to the soft dash pad.
        // Keep it on the cabin side of both the wipers and the exterior skin.
        const int w=181,h=63;
        var p=new V[w*h];var n=new V[p.Length];var uv=new Vector2[p.Length];
        for(int j=0;j<h;j++)for(int i=0;i<w;i++){
            float a=i*2f/(w-1)-1, t=j/(h-1f);
            float x=.34f+.885f*a;
            float z=-1.063f+.173f*t+.077f*a*a;
            float lip=.005f*Exp(-Pow((t-.104f)*19,2));
            float y=-.222f-.005f*a*a-.051f*Pow(t,1.42f)+lip;
            float aperture=Pow((x-.34f)/.117f,2)+Pow((t-.554f)/.268f,2);
            y+=.0034f*(1-Mathf.SmoothStep(.45f,1.3f,aperture));
            y-=.063f*(1-Mathf.SmoothStep(0,.09f,t))+.028f*Mathf.SmoothStep(.87f,1,t);
            p[j*w+i]=new V(x,y,z);
            uv[j*w+i]=new Vector2(x,t);
        }
        for(int j=0;j<h;j++)for(int i=0;i<w;i++){
            int k=j*w+i;
            var dx=p[i==w-1?k:k+1]-p[i==0?k:k-1];
            var dz=p[j==h-1?k:k+w]-p[j==0?k:k-w];
            n[k]=dz.Cross(dx).Normalized();
        }
        var indices=Grid(w,h);
        // Godot's front faces wind clockwise. This patch runs toward +Z.
        System.Array.Reverse(indices);
        Part(porsche,Surface(p,n,uv,indices,Shader("Scuttle",("grain","leather_white_nor_gl.jpg"))),V.Zero);
    }
    void Leather()
    {
        var grain=Material("212328",.61f);
        grain.NormalEnabled=true;grain.NormalTexture=Map("leather_white_nor_gl.jpg");
        grain.NormalScale=.52f;grain.Uv1Scale=new V(4,3,1);
        // Perforated centrefill speaker and a contoured brow over the instruments.
        // The centre grille and its gasket are integrated into the scuttle skin.
        Orb(gauge,new V(0,.025f,-.029f),new V(.244f,.088f,.055f),grain);
        for(int side=-1;side<=1;side+=2){
            // Brake and traction-control selectors sit inside the carbon spoke.
            V p=new V(side*.08f,.003f,.022f);
            Disk(rim,p,.007f,.008f,black);
            Hoop(rim,p+V.Back*.005f,.0065f,.00085f,satin);
            Box(rim,p+V.Back*.006f,new V(.0047f,.0011f,.001f),yellow);
        }
    }
}
