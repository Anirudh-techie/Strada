using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using V=Godot.Vector3;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;

// The exterior view has a different field of view and a curved screen. Reuse
// the cockpit's blade sections, drive timing and water history on this pane.
public sealed partial class Coupe
{
    internal void AttachWipers(WiperLinkage linkage){
        var pane=screenGlass;
        var coat=screenCoat;
        var axis=new V(.602795f,.797896f,0);
        if(Fleet.Original){
            pane=body.FindChild("Curved front windshield*",true,false) as MeshInstance3D;
            coat=glass;
            foreach(Node3D donor in body.FindChildren("Windshield wiper*","Node3D",true,false))donor.Hide();
        }else{
            // Tangent of the centreline from cowl to header. The grid stores
            // the measured transverse curvature, including the corners.
            var (rise,run,y,z)=Fleet.Id switch{
                1=>(.390f,.788f,.924f,-.827f),2=>(.360f,.800f,.821f,-.814f),
                3=>(.344f,.795f,.771f,-1.271f),_=>(.334f,.454f,.945f,-.568f)};
            axis=new V(rise,run,0).Normalized();
            axis.Z=axis.X*y+axis.Y*z+.202f;
            coat.SetShaderParameter("pane_axis",axis);
        }
        if(pane==null)return;
        pane.SetInstanceShaderParameter("front_pane",true);
        var height=FitPane(pane,axis);
        for(int i=0;i<2;i++){
            float scale=Fleet.Id==4?(i==0?.586f:.54f):i==0?.762f:.67f;
            var track=linkage.ProfileTrack(i);
            var arc=new Vector4(i==0?-.350f:.135f,i==0?-.219f:-.226f,track.Z*scale,track.W*scale);
            if(!Fleet.Original)arc.Y=Fleet.Id==4?-.181f:i==0?-.151f:-.144f;
            var blade=Scenery.Shader("ExteriorBlade");
            blade.SetShaderParameter("contour",height);
            blade.SetShaderParameter("pane_axis",axis);
            linkage.Attach(coat,i,blade,arc);
            var mesh=BladeMesh(linkage.Arm(i),scale,blade);
            pivot.AddChild(new MeshInstance3D{Mesh=mesh,Layers=2,CastShadow=Shadow.Off,
                CustomAabb=new Aabb(new V(-.78f,.69f,-1.35f),new V(1.56f,.73f,1.62f))});
        }
    }

    // PrepareBody has already applied Shape() to each vertex. Rasterise that
    // double-sided glass once at startup and keep the outward-most depth.
    // A 10 mm sampling pitch is finer than the source pane's triangulation.
    ImageTexture FitPane(MeshInstance3D pane,V axis){
        const int w=137,h=81;
        var transform=pivot.GlobalTransform.AffineInverse()*pane.GlobalTransform;
        using var arrays=pane.Mesh.SurfaceGetArrays(0);
        V[] point=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        int[] ix=arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
        float[] depth=new float[w*h];
        for(int i=0;i<point.Length;i++){
            V p=transform*point[i];
            point[i]=new V(p.X*100+68,(axis.X*p.Y+axis.Y*p.Z-axis.Z)*100+28,axis.Y*p.Y-axis.X*p.Z);
        }
        for(int t=0;t<ix.Length;t+=3){
            V a=point[ix[t]],b=point[ix[t+1]],c=point[ix[t+2]];
            V u=b-a,v=c-a;
            float det=u.X*v.Y-u.Y*v.X;
            if(Abs(det)<.00001f)continue;
            V lo=a.Min(b).Min(c),hi=a.Max(b).Max(c);
            int endX=Math.Min(w-1,(int)hi.X),endY=Math.Min(h-1,(int)hi.Y);
            for(int y=Math.Max(0,(int)lo.Y);y<=endY;y++)
            for(int x=Math.Max(0,(int)lo.X);x<=endX;x++){
                float s=((x-a.X)*v.Y-(y-a.Y)*v.X)/det;
                float r=((y-a.Y)*u.X-(x-a.X)*u.Y)/det;
                if(s<-.0001f||r<-.0001f||s+r>1.0001f)continue;
                int j=x+y*w;
                depth[j]=Max(depth[j],a.Z+u.Z*s+v.Z*r);
            }
        }
        // Extend just beyond the lower edge to support the fixed hinge.
        for(int x=0;x<w;x++)for(int y=h-2;y>=0;y--){
            int j=x+y*w;
            if(depth[j]==0)depth[j]=depth[j+w];
        }
        using var image=Image.CreateFromData(w,h,false,Image.Format.Rf,
            System.Runtime.InteropServices.MemoryMarshal.AsBytes(depth.AsSpan()).ToArray());
        return ImageTexture.CreateFromImage(image);
    }

    // Bake the articulated profile parts down to one draw per exterior arm.
    static ArrayMesh BladeMesh(Node3D arm,float scale,ShaderMaterial shader){
        var p=new List<V>();var n=new List<V>();var indices=new List<int>();
        var colour=new List<Color>();var finish=new List<Vector2>();
        foreach(MeshInstance3D part in arm.FindChildren("*","MeshInstance3D",true,false)){
            var local=part.Transform;
            if(part.GetParent() is Node3D lip && lip!=arm)local=new Transform3D(Basis.Identity,lip.Position)*local;
            var mat=(StandardMaterial3D)part.Mesh.SurfaceGetMaterial(0);
            using var a=part.Mesh.SurfaceGetArrays(0);
            int start=p.Count;
            foreach(int k in a[(int)Mesh.ArrayType.Index].AsInt32Array())indices.Add(start+k);
            foreach(V vertex in a[(int)Mesh.ArrayType.Vertex].AsVector3Array()){
                V v=local*vertex;
                p.Add(new V(v.X*scale,v.Y*.91f,v.Z*.94f));
                colour.Add(mat.AlbedoColor);
                finish.Add(new Vector2(mat.Roughness,mat.Metallic));
            }
            foreach(V normal in a[(int)Mesh.ArrayType.Normal].AsVector3Array())
                n.Add((local.Basis*normal/new V(scale,.91f,.94f)).Normalized());
        }
        using var output=new Godot.Collections.Array();output.Resize((int)Mesh.ArrayType.Max);
        output[(int)Mesh.ArrayType.Vertex]=p.ToArray();
        output[(int)Mesh.ArrayType.Normal]=n.ToArray();
        output[(int)Mesh.ArrayType.Index]=indices.ToArray();
        output[(int)Mesh.ArrayType.TexUV]=finish.ToArray();
        output[(int)Mesh.ArrayType.Color]=colour.ToArray();
        var result=new ArrayMesh();
        result.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,output);
        result.SurfaceSetMaterial(0,shader);
        return result;
    }
}
