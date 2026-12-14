using Godot;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using static System.MathF;
using V=Godot.Vector3;

// Apply six deformation fields to the original, uncompressed vertices. The combined
// fields are evaluated in body space so imported seams and added grille parts agree.
public sealed partial class Coupe
{
    readonly List<Panel> panels=new();
    readonly List<(Label3D label,V rest)> lettering=new();
    float displayed;
    sealed class Panel
    {
        readonly ArrayMesh mesh;
        readonly int index;
        readonly V[] rest,shifted;
        readonly float[] end,left,right,width;
        readonly bool[] front;
        readonly V[] buckle,side;
        public Panel(ArrayMesh surface,int slot,Transform3D transform,V[] vertices)
        {
            mesh=surface;index=slot;
            int n=vertices.Length;
            rest=vertices;shifted=new V[n];
            end=new float[n];left=new float[n];right=new float[n];width=new float[n];front=new bool[n];
            buckle=new V[n];side=new V[n];
            var inverse=transform.Basis.Inverse();
            for(int i=0;i<n;i++){
                V p=transform*vertices[i];
                bool nose=front[i]=p.Z<0;
                float zone=Mathf.SmoothStep(nose?1.05f:.78f,nose?2.56f:2.17f,Abs(p.Z));
                float shoulder=Mathf.SmoothStep(.28f,.96f,Abs(p.X));
                float ridge=Sin(29*p.Y+6.1f*p.X+2*p.Z)*Sin(13*p.Z-5*p.X);
                // The bumper compresses nearly flat. Above it thin panels buckle along diagonal folds.
                float hood=Mathf.SmoothStep(.46f,.84f,p.Y);
                float crease=hood*(.114f*ridge+.88f*Max(0,1-Abs(Abs(p.Z)+.163f*p.X-1.97f)*6.4f));
                width[i]=Math.Clamp(p.X*1.54f,-1,1);
                float belt=1-.64f*Mathf.SmoothStep(.69f,1.26f,p.Y);
                end[i]=zone*(p.Y>1.25f?.74f:1);
                float sideZone=shoulder*belt*(.57f+.43f*Cos((Abs(p.Z)-(nose?1.52f:1.12f))*1.67f));
                left[i]=p.X<0?sideZone:0;
                right[i]=p.X>0?sideZone:0;
                buckle[i]=inverse*new V(crease*.056f,.035f+crease*.49f+.035f*ridge,(nose?1:-1)*(.87f+.074f*ridge));
                side[i]=inverse*new V(-Sign(p.X)*(.706f+.126f*ridge),.19f*crease,.09f*crease);
            }
        }
        public void Change(in CarState state){
            float biasN=Math.Clamp((state.RightFront-state.LeftFront)*7,-1,1);
            float biasR=Math.Clamp((state.RightRear-state.LeftRear)*7,-1,1);
            for(int i=0;i<rest.Length;i++){
                float dent=front[i]?state.LeftFront*left[i]+state.RightFront*right[i]:state.LeftRear*left[i]+state.RightRear*right[i];
                float k=front[i]?biasN:biasR;
                float shorten=(front[i]?state.Nose:state.Rear)*end[i]*(1-.39f*(Abs(k)-width[i]*k));
                shifted[i]=rest[i]+buckle[i]*shorten+side[i]*dent;
            }
            mesh.SurfaceUpdateVertexRegion(index,0,MemoryMarshal.AsBytes(shifted.AsSpan()));
        }
    }
    void PrepareBody(){
        var root=pivot.GlobalTransform.AffineInverse();
        float nose=0,tail=0,width=0,span=0,roof=0,top=0;
        foreach(Node child in pivot.FindChildren("*","Node3D",true,false)){
            if(child is Label3D lab){lab.Position=Shape(lab.Position);lettering.Add((lab,lab.Position));continue;}
            if(child is not MeshInstance3D node || node.Mesh==null)continue;
            bool rolling=false;
            foreach(var tyre in hub) if(tyre!=null&&(tyre==node||tyre.IsAncestorOf(node)))rolling=true;
            if(rolling||node.Name.ToString().Contains("caliper"))continue;
            if(!node.IsVisibleInTree())continue;
            var rest=node.Mesh;
            var deformable=new ArrayMesh();
            int count=rest.GetSurfaceCount();
            for(int i=0;i<count;i++){
                var a=rest.SurfaceGetArrays(i);
                var verts=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var transform=root*node.GlobalTransform;
                if(node.Name.ToString().StartsWith("Sculpted widebody shell")){
                    // Millimetre-scale details must follow the panel on deformation.
                    Vector2[] section=new Vector2[verts.Length];
                    for(int k=0;k<verts.Length;k++){
                        var p=transform*verts[k];section[k]=new(p.X,p.Y);
                    }
                    a[(int)Mesh.ArrayType.TexUV2]=section;
                }
                if(a[(int)Mesh.ArrayType.Normal].VariantType!=Variant.Type.Nil){
                    var normals=a[(int)Mesh.ArrayType.Normal].AsVector3Array();
                    FormPanels(verts,normals,transform);
                    bool skin=node.Name.ToString().StartsWith("Sculpted widebody shell");
                    bool crown=node.Name.ToString().StartsWith("Carbon roof");
                    foreach(V vertex in verts){
                        V g=transform*vertex;
                        nose=Min(nose,g.Z);tail=Max(tail,g.Z);span=Max(span,Abs(g.X));top=Max(top,g.Y);
                        if(skin)width=Max(width,Abs(g.X));
                        if(crown)roof=Max(roof,g.Y);
                    }
                    a[(int)Mesh.ArrayType.Vertex]=verts;
                    a[(int)Mesh.ArrayType.Normal]=normals;
                }
                deformable.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,a,flags:Mesh.ArrayFormat.FlagUseDynamicUpdate);
                deformable.SurfaceSetMaterial(i,node.GetActiveMaterial(i));
                panels.Add(new Panel(deformable,i,root*node.GlobalTransform,verts));
            }
            node.Mesh=deformable;
            node.ExtraCullMargin=.65f;
            // Reuse the real exterior mesh, including its updated vertex buffer
            // and wet finish, from the driver seat. Omit the external cabin.
            var placement=root*node.GlobalTransform;
            if(node.Name.ToString().StartsWith("Sculpted widebody shell")){
                // Offsetting the caster in body space keeps broad, shallow panels
                // from self-shadowing in stripes at grazing incidence. It shares
                // the deformed vertices and still casts on the ground and wheels.
                V anchor=new V(0,.51f,-.183f);
                var inset=Basis.FromScale(new V(.978f,.927f,.989f));
                var caster=new MeshInstance3D{Mesh=deformable,Layers=2,ExtraCullMargin=.65f,
                    Transform=new Transform3D(inset,anchor-inset*anchor)*placement,
                    CastShadow=GeometryInstance3D.ShadowCastingSetting.ShadowsOnly,
                    MaterialOverride=new StandardMaterial3D{CullMode=BaseMaterial3D.CullModeEnum.Disabled}};
                node.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
                pivot.AddChild(caster);
            }
            var extents=placement*deformable.GetAabb();
            if(node.Name.ToString().StartsWith("Sculpted widebody shell")||
                (extents.End.Z< -1.12f && extents.Position.Y>.55f))
            {
                var visiblePart=new MeshInstance3D{Mesh=deformable,Transform=placement,Layers=2,
                    ExtraCullMargin=.65f,CastShadow=node.CastShadow};
                driverNose.AddChild(visiblePart);
                if(node.Name.ToString().StartsWith("Sculpted widebody shell"))
                    visiblePart.SetInstanceShaderParameter("driver_view",true);
            }
        }
        GD.Print("Body panels ",panels.Count);
        GD.Print(FormattableString.Invariant($"Rest dimensions (m) length={tail-nose:F4} shell={2*width:F4} span={2*span:F4} roof={roof:F4} top={top:F4} wheelbase={Abs(rest[0].Z-rest[2].Z)*body.Scale.Z:F4} tracks={Abs(rest[0].X-rest[1].X)*body.Scale.X:F4}/{Abs(rest[2].X-rest[3].X)*body.Scale.X:F4}"));
    }
    void Deform(in CarState car){
        if(Abs(car.Damage-displayed)<.001f)return;
        displayed=car.Damage;
        foreach(var part in panels)part.Change(car);
        foreach(var (label,rest) in lettering){
            if(rest.Y>1.26f){
                label.Visible=car.Rear<.009f&&car.LeftRear<.009f&&car.RightRear<.009f;
                continue;
            }
            label.Position=rest-new V(0,-.08f,.86f)*car.Rear;
            label.Visible=car.Rear<.148f;
        }
        if(plateMount!=null)plateMount.Visible=car.Rear<.036f;
        if(!Fleet.Original){
            foreach(var m in reflective){
                m.SetShaderParameter(Uniform.Crush,new Vector2(car.Nose,car.Rear));
                m.SetShaderParameter(Uniform.Corners,new Vector4(car.LeftFront,car.RightFront,car.LeftRear,car.RightRear));
            }
            return;
        }
        paint.SetShaderParameter(Uniform.Crush,new Vector2(car.Nose,car.Rear));
        paint.SetShaderParameter(Uniform.Corners,new Vector4(car.LeftFront,car.RightFront,car.LeftRear,car.RightRear));
    }
}
