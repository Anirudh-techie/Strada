using Godot;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using static System.MathF;
using V=Godot.Vector3;

public sealed partial class Scenery
{
    const int soilResolution=3072;
    byte[] contacts=new byte[soilResolution*soilResolution];

    // Precompute a contact field for static trunks, outcrops and ground cover.
    // Pixel centres use the same world origin and handedness as the terrain.
    void RootShade(V p,float radius,float strength)
    {
        float x=2*p.X+soilResolution*.5f-.5f,z=2*p.Z+soilResolution*.5f-.5f;
        float r=Max(1.65f,2*radius);
        for(int j=Math.Max(0,(int)(z-r));j<=Min(soilResolution-1,z+r);j++)
        for(int i=Math.Max(0,(int)(x-r));i<=Min(soilResolution-1,x+r);i++){
            float f=Max(0,1-((x-i)*(x-i)+(z-j)*(z-j))/(r*r));
            int k=i+j*soilResolution;
            contacts[k]+=(byte)((255-contacts[k])*strength*f*f);
        }
    }
    void Soil()
    {
        using var field=Image.CreateFromData(soilResolution,soilResolution,false,Image.Format.R8,contacts);
        field.GenerateMipmaps();
        land.SetShaderParameter("root_shade",ImageTexture.CreateFromImage(field));
        contacts=null;
    }

    (Mesh wood,Mesh leaves,float height)[] Conifers()
    {
        var bark=Shader("Bole",("bark","knotted_pine_bark_Diffuse.jpg"),("grain","knotted_pine_bark_nor_gl.jpg"));
        var needles=Shader("Bough",("sprays","sprig.png"));
        var data=FileAccess.GetFileAsBytes("res://Art/Conifers.bin");
        int offset=0;
        T[] Read<T>(int n) where T:unmanaged{
            int count=Marshal.SizeOf<T>()*n;
            var values=MemoryMarshal.Cast<byte,T>(data.AsSpan(offset,count)).ToArray();
            offset+=count;
            return values;
        }
        Mesh Part(bool foliage,float treeHeight)
        {
            int vs=Read<int>(1)[0],count=Read<int>(1)[0];
            var points=Read<V>(vs);var normals=Read<V>(vs);var uv=Read<Vector2>(vs);
            var tris=Read<int>(count);
            var color=new Color[vs];
            for(int i=0;i<vs;i++){
                float openness=normals[i].Length();
                normals[i]=normals[i].Normalized();
                color[i]=new Color(openness,openness,openness,1);
            }
            var attr=new Godot.Collections.Array();
            attr.Resize((int)Mesh.ArrayType.Max);
            attr[(int)Mesh.ArrayType.Vertex]=points;
            attr[(int)Mesh.ArrayType.Normal]=normals;
            attr[(int)Mesh.ArrayType.TexUV]=uv;
            attr[(int)Mesh.ArrayType.Color]=color;
            attr[(int)Mesh.ArrayType.Index]=tris;
            var mesh=new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,attr);
            var finish=(ShaderMaterial)(foliage?needles:bark).Duplicate();
            finish.SetShaderParameter("native_height",treeHeight);
            mesh.SurfaceSetMaterial(0,finish);
            return mesh;
        }
        var library=new (Mesh,Mesh,float)[6];
        for(int i=0;i<library.Length;i++){
            float height=Read<float>(1)[0];
            library[i]=(Part(false,height),Part(true,height),height);
        }
        if(offset!=data.Length)throw new InvalidOperationException("Conifer data size mismatch");
        return library;
    }

    void Understory()
    {
        var trees=Conifers();
        var crowns=MatchedTrees(trees);
        var reflections=new[]{Tree("Fir0"),Tree("Fir1"),Tree("Fir2"),Tree("Scots1")};
        var detail=Models("grass_medium_01")[3];
        var choice=new Random(221);
        int planted=0;
        for(int j=0;j<route.N;j+=32){
            var grass=new List<Transform3D>();
            var set=new List<Transform3D>[] {new(),new(),new(),new()};
            for(int i=j;i<Math.Min(route.N,j+32);i++){
                var p=route.Get(i);float d=i*route.Ds;
                for(int s=-1;s<=1;s+=2){
                    if(s>0&&Wall(d))continue;
                    for(int k=0;k<2;k++){
                        float u=R(6.14f,11.2f);
                        var v=p.At(s*u)+p.Forward*R(-.4f,.4f);
                        float size=R(.66f,1.68f);
                        v.Y=route.Height(v.X,-v.Z)-.027f;
                        grass.Add(new(Basis.FromScale(new V(size*1.41f,size*1.28f,size*1.3f)).Rotated(V.Up,R(0,6.28f)),v));
                    }
                    if(s<0 && d<530 && !(d>21&&d<82) && !(d>316&&d<357))continue;
                    if(R(0,1)>.166f+.105f*Sin(d*.073f+s))continue;
                    float x=R(9.75f,24);
                    V foot=p.At(s*x);
                    float h=R(.77f,1.42f);
                    int type=choice.Next(4);
                    var orientation=new Basis(V.Up,R(0,Tau))*new Basis(V.Right,R(-.04f,.046f));
                    float sizeFactor=h*14.6f/trees[type].height;
                    var b=orientation*Basis.FromScale(V.One*sizeFactor);
                    float floor=route.Height(foot.X,-foot.Z);
                    if(floor<1.4f)continue;
                    // Push the root flare under the downhill edge of the actual hillside.
                    for(int k=0;k<6;k++){
                        float angle=k*Tau/6;
                        floor=Min(floor,route.Height(foot.X+.32f*Cos(angle),-foot.Z+.32f*Sin(angle)));
                    }
                    foot.Y=floor-.115f;
                    RootShade(foot,.93f*sizeFactor,.83f);
                    RootShade(foot,3.36f*h,.5f);
                    set[type].Add(new(b,foot));planted++;
                }
            }
            for(int k=0;k<4;k++){
                Instances(trees[k].wood,set[k],80);
                Instances(trees[k].leaves,set[k],80);
                var far=new List<Transform3D>();var colours=new List<Color>();
                foreach(var t in set[k]){
                    float size=trees[k].height*t.Basis.Y.Length();
                    far.Add(new(Basis.FromScale(new V(size*.88f,size,size*.88f)),t.Origin));
                    colours.Add(k==3?new Color(1.38f,1.56f,1.52f):new Color(2.08f,2.27f,2.23f));
                }
                // Mirrors and reflected rays use a full silhouette at every distance.
                var tint=colours.ToArray();
                Instances(crowns[k],set[k],525,true,null,0,8);
                Instances(reflections[k],far,392,false,tint,0,32);
                ReflectStand(far,k==3?4:k);
            }
            Instances(detail,grass,79,false);
        }

        var saplings=new Random(3387);
        int young=0;
        float Pick(float a,float b)=>a+(b-a)*saplings.NextSingle();
        for(int j=0;j<route.N;j+=26){
            var small=new List<Transform3D>[] {new(),new()};
            for(int i=j;i<Math.Min(route.N,j+26);i++){
                float d=i*route.Ds;var s=route.Get(i);
                for(int side=-1;side<=1;side+=2){
                    if(side<0&&d<525&&d>76)continue;
                    float edge=Wall(d)&&side>0?10.9f:8.1f;
                    float patch=Sin(d*.104f-1.23f*side)+.6f*Cos(d*.242f);
                    if(Pick(0,1)>.275f+.172f*patch)continue;
                    float x=Pick(edge,29);
                    float high=Pick(1.4f,5.6f);
                    int count=saplings.Next(2,6);
                    for(int k=0;k<count;k++){
                        var p=s.At(side*Max(edge,x+Pick(-2.79f,2.79f)))+s.Forward*Pick(-3.8f,3.8f);
                        float h=route.Height(p.X,-p.Z);
                        if(h<1.6f)continue;
                        int kind=saplings.Next(2);
                        float ht=high*Pick(.46f,1.11f);
                        float w=Pick(1.03f,1.61f);
                        p.Y=h-.067f*ht;
                        RootShade(p,.44f*ht,.68f);
                        var basis=new Basis(V.Up,Pick(-PI,PI))*new Basis(V.Right,Pick(-.105f,.105f));
                        small[kind].Add(new(basis*Basis.FromScale(new V(w,1,w)*ht/trees[kind+4].height),p));
                        young++;
                    }
                }
            }
            for(int i=0;i<2;i++){
                Instances(trees[i+4].wood,small[i],61,false);
                Instances(trees[i+4].leaves,small[i],61,false);
                var far=new List<Transform3D>(small[i].Count);
                var colour=new Color[small[i].Count];
                foreach(var t in small[i]){
                    float h=trees[i+4].height*t.Basis.Y.Length();
                    float w=trees[i+4].height*t.Basis.X.Length();
                    colour[far.Count]=i==0?new Color(1.8f,1.91f,1.76f):new Color(1.58f,1.72f,1.45f);
                    far.Add(new(Basis.FromScale(new V(w,h,w)),t.Origin));
                }
                Instances(crowns[i+4],small[i],267,false,null,0,8);
                ReflectStand(far,i==0?6:10);
            }
        }
        plates=null;
        GD.Print("Roadside 3D conifers ",planted," young ",young);
    }
}
