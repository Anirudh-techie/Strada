using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Godot;
using static Scenery;
using V=Godot.Vector3;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;

// A CAR1 file contains only geometry, vertex occlusion and the selected source
// textures. Construct one moving assembly per corner, with separate uprights.
public sealed partial class Coupe
{
    MeshInstance3D screenGlass;
    ShaderMaterial screenCoat;
    readonly List<ShaderMaterial> lamps=new(), tyres=new();
    static T[] Block<T>(BinaryReader r,int count) where T:unmanaged {
        var data=new T[count];
        r.BaseStream.ReadExactly(MemoryMarshal.AsBytes(data.AsSpan()));
        return data;
    }
    ShaderMaterial[] LoadRoadCar(){
        using var stream=new MemoryStream(Godot.FileAccess.GetFileAsBytes("res://Art/"+Fleet.Code+".bin"));
        using var reader=new BinaryReader(stream);
        if(reader.ReadInt32()!=0x31524143)throw new InvalidDataException("Car header");
        var shape=Block<float>(reader,10);
        float[] reference=[-Fleet.Nose,-Dynamics.Front,Dynamics.Back,Fleet.Tail,2*Dynamics.HalfTrack(0),2*Dynamics.HalfTrack(2),
            Dynamics.Radius(0),Dynamics.Radius(2),Dynamics.Shape[8]];
        for(int n=0;n<reference.Length;n++)
            if(Math.Abs(reference[n]-shape[n])>.0005f)throw new InvalidDataException($"Dynamics and mesh disagree, dimension {n}");
        var maps=new Texture2D[reader.ReadInt32()];
        for(int i=0;i<maps.Length;i++){
            using var img=new Image();
            var bytes=reader.ReadBytes(reader.ReadInt32());
            var ok=bytes[0]==137?img.LoadPngFromBuffer(bytes):img.LoadJpgFromBuffer(bytes);
            if(ok!=Error.Ok)throw new InvalidDataException("Invalid car texture");
            img.GenerateMipmaps();
            maps[i]=ImageTexture.CreateFromImage(img);
        }
        for(int i=0;i<4;i++){
            rest[i]=new((i%2==0?-1:1)*Dynamics.HalfTrack(i),Dynamics.Radius(i),i<2?-Dynamics.Front:Dynamics.Back);
            pivot.AddChild(hub[i]=new Node3D());
            pivot.AddChild(fixedBrake[i]=new MeshInstance3D());
        }
        var finishes=new List<ShaderMaterial>();
        var library=new Dictionary<(string,int),Material>();
        int count=reader.ReadInt32(),triangles=0;
        for(int i=0;i<count;i++){
            var name=reader.ReadString();
            int pic=reader.ReadInt32(),location=reader.ReadInt32(),nv=reader.ReadInt32(),ni=reader.ReadInt32();
            var v=Block<V>(reader,nv);var normal=Block<V>(reader,nv);var uv=Block<Vector2>(reader,nv);
            var c=reader.ReadBytes(nv);var colors=new Color[nv];var indices=Block<int>(reader,ni);
            for(int j=0;j<nv;j++)colors[j]=new Color(c[j]/255f,1,1);
            if(location>0)for(int j=0;j<nv;j++)v[j]-=rest[(location-1)%4];
            if(!library.TryGetValue((name,pic),out var material)){
                material=MakeFinish(name,pic<0?null:maps[pic],finishes);
                library.Add((name,pic),material);
            }
            using var a=new Godot.Collections.Array();
            a.Resize((int)Mesh.ArrayType.Max);
            a[(int)Mesh.ArrayType.Vertex]=v;a[(int)Mesh.ArrayType.Normal]=normal;
            a[(int)Mesh.ArrayType.TexUV]=uv;a[(int)Mesh.ArrayType.Color]=colors;a[(int)Mesh.ArrayType.Index]=indices;
            var surface=new ArrayMesh();
            surface.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,a,flags:Mesh.ArrayFormat.FlagUseDynamicUpdate);
            surface.SurfaceSetMaterial(0,material);
            var obj=new MeshInstance3D{Mesh=surface,Layers=2,Name=name,CastShadow=name=="lens"?Shadow.Off:Shadow.DoubleSided};
            var owner=location==0?pivot:location<=4?hub[location-1]:fixedBrake[location-5];
            owner.AddChild(obj);
            if(location==0)panels.Add(new Panel(surface,0,Transform3D.Identity,v));
            if(name=="glass"){
                screenGlass=obj;
                screenCoat=(ShaderMaterial)material;
            }
            if(name=="paint"){
                var hood=new MeshInstance3D{Mesh=surface,Layers=2,CastShadow=Shadow.Off};
                driverNose.AddChild(hood);
                hood.SetInstanceShaderParameter("cowl",Fleet.Id switch{1=>-.99f,2=>-.786f,3=>-1.293f,_=>-.78f});
            }
            triangles+=ni/3;
        }
        if(Fleet.Id==1)NissanPlate();
        else MountCabin();
        GD.Print($"Road car {Fleet.Code}, {triangles} triangles, {count} groups, {maps.Length} texture maps");
        return finishes.ToArray();
    }
    // Shallow instrument binnacles, seats and parcel shelf in body space.
    // Use the existing interior supplied with the R35. The separate,
    // fully instrumented driving view remains exclusive to the driver camera.
    void MountCabin(){
        var salon=GD.Load<PackedScene>("res://Art/Greenhouse"+Fleet.Code+".glb").Instantiate<Node3D>();
        pivot.AddChild(salon);
        var finishes=new Dictionary<string,Material>();
        foreach(Node node in salon.FindChildren("*","MeshInstance3D",true,false)){
            var m=(MeshInstance3D)node;
            string name=m.Name.ToString().Split('.','_')[0].TrimEnd('0','1','2','3','4','5','6','7','8','9');
            if(!finishes.TryGetValue(name,out var material)){
                var dye=name switch{
                    "leather"=>"27272b","shell"=>"1e2023","graphite"=>"44474a",
                    "stitch"=>"706752","tan"=>"7e4426",_=>"0b0c0e"};
                var cover=Scenery.Material(dye,name=="shell"?.37f:.61f,name=="graphite"?.43f:.076f);
                cover.VertexColorUseAsAlbedo=true;cover.MetallicSpecular=.26f;material=cover;
                finishes[name]=material;
            }
            m.Layers=2;m.MaterialOverride=material;m.CastShadow=Shadow.DoubleSided;
        }
    }
    Node3D plateMount;
    void NissanPlate(){
        plateMount=new Node3D{Position=new(0,.653f,2.464f),Rotation=new(.113f,0,0)};
        pivot.AddChild(plateMount);
        void Part(V pos,V size,string tone){
            var finish=Scenery.Material(tone,.309f,.24f);
            plateMount.AddChild(new MeshInstance3D{Position=pos,Layers=2,CastShadow=Shadow.Off,
                Mesh=new BoxMesh{Size=size,Material=finish}});
        }
        Part(V.Zero,new(.472f,.136f,.034f),"131519");
        Part(new(0,0,.018f),new(.459f,.124f,.004f),"d4d4c8");
        Part(new(-.207f,0,.021f),new(.04f,.124f,.003f),"1c3f87");
        var font=new SystemFont{FontNames=["Bahnschrift"],FontWeight=700};
        var lab=Letter(plateMount,"R  •  35  GT",font,new(.02f,0,.022f),Basis.Identity,.085f,Colors.Black);
        lab.Layers=2;lab.Shaded=false;
        for(int i=-1;i<=1;i+=2)Part(new(.173f*i,.034f,.021f),new(.008f,.008f,.004f),"5b5a53");
    }
    Material MakeFinish(string name,Texture2D image,List<ShaderMaterial> mirrors){
        int layer=name switch{"paint"=>0,"black"=>2,"chrome"=>3,"mirror"=>4,_=>-1};
        if(layer>=0){
            var coat=Shader("RoadFinish");
            coat.SetShaderParameter("enamel",new Color(layer switch{
                0=>Fleet.Paint[Fleet.Id],2=>"17181b",3=>"c8ccd0",4=>"ced7da",_=>"151a1c"}));
            coat.SetShaderParameter("layer_id",layer);

            mirrors.Add(coat);return coat;
        }
        if(name=="glass"){
            var pane=Shader("Greenhouse");mirrors.Add(pane);return pane;
        }
        if(name=="lens"){
            var cover=Shader("RoadLens");
            cover.SetShaderParameter("model",Fleet.Id);
            mirrors.Add(cover);return cover;
        }
        var (color,rough,metal,function)=name switch{
            "rubber"=>(image==null?"1e2125":"737577",.64f,.02f,1),
            "halo"=>("a71412",.135f,.245f,8),
            "optic"=>("65676c",.29f,.65f,9),
            "stop"=>("bf0c0d",.151f,.191f,2),
            "tail"=>("ffffff",.18f,.13f,3),
            "vintage"=>("ffffff",.14f,.31f,4),
            "drl"=>("dde9ff",.168f,.21f,5),
            "decal"=>("ffffff",.41f,.28f,6),
            "projector"=>("708295",.083f,.6f,7),
            "sidelight"=>("ead9b8",.16f,.36f,7),
            "amber"=>("fc5914",.175f,.48f,0),
            "red"=>("ce1017",.183f,.41f,0),
            "silver"=>("b8b8b6",.225f,.72f,0),
            "rim"=>("eeeeec",.218f,.77f,0),
            "forged"=>(image==null?"545961":"f5f5f5",.244f,.74f,0),
            "caliper"=>(Fleet.Id==1?"d97822":"b71e19",.27f,.21f,0),
            "disc"=>(image==null?"797d82":"dedede",.42f,.68f,0),
            "badge"=>("ffffff",.24f,.37f,0),
            "plate"=>("ffffff",.37f,.16f,0),
            "reflector"=>("b3b8bf",.121f,.9f,0),
            "pipe"=>(image==null?"a2a49f":"eeeeee",.209f,.87f,0),
            "metal"=>("76777c",.331f,.72f,0),
            "polymer"=>(image==null?"23252a":"eeeeee",.454f,.15f,0),
            "charcoal"=>("25282c",.291f,.19f,0),
            "void"=>("08090a",.93f,.01f,0),
            "leather"=>("323337",.584f,.03f,0),
            _=>("17181c",.55f,.11f,0)
        };
        var m=Shader("RoadTrim");
        m.SetShaderParameter("tint",new Color(color));
        m.SetShaderParameter("rough",rough);m.SetShaderParameter("metal",metal);
        m.SetShaderParameter("function_id",function);
        m.SetShaderParameter("model",Fleet.Id);
        if(image!=null)m.SetShaderParameter("colour_map",image);
        if(function==1)tyres.Add(m);
        if(function>=2&&function<=4||function==8)lamps.Add(m);
        return m;
    }
}
