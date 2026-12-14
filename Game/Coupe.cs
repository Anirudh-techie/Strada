using System;
using Godot;
using static System.MathF;
using static Scenery;
using V=Godot.Vector3;

public sealed partial class Coupe
{
    readonly Node3D pivot=new(),driverNose=new(){Visible=false},body;
    readonly Node3D[] hub=new Node3D[4];
    readonly V[] rest=new V[4];
    readonly MeshInstance3D shade;
    readonly StandardMaterial3D lamp;
    readonly ShaderMaterial lightBar=Shader("RearOptics");
    readonly ShaderMaterial[] reflective;
    static readonly StringName BodyX=new("body_x"),BodyY=new("body_y"),BodyZ=new("body_z"),PlaneParam=new("road_plane"),AxisParam=new("road_axis"),CoverParam=new("ray_cover"),StationParam=new("road_station");
    public void TraceTest(bool enable){
        foreach(var m in reflective)m.SetShaderParameter("ray_on",enable);
    }
    public void ReflectionWeather(float sky){
        foreach(var m in reflective)m.SetShaderParameter(CoverParam,sky);
    }
    readonly ShaderMaterial paint,carbon,glass,lightCover=Shader("LightCover");
    readonly ShaderMaterial frontRubber=Shader("Tyre",("size_band","Sidewall.svg"),("mould","asphalt_track_Rough.jpg"));
    readonly ShaderMaterial rearRubber=Shader("Tyre",("size_band","Sidewall.svg"),("mould","asphalt_track_Rough.jpg"));
    public void Water(float f,float speed,float t,Vector2 air){
        if(!Fleet.Original){
            foreach(var m in reflective)Weather.Coat(m,f,speed,t,air);
            foreach(var m in tyres)m.SetShaderParameter(Uniform.Film,f);
            return;
        }
        frontRubber.SetShaderParameter(Uniform.Film,f);rearRubber.SetShaderParameter(Uniform.Film,f);
        Weather.Coat(gloss,f,speed,t,air);Weather.Coat(paint,f,speed,t,air);Weather.Coat(carbon,f,speed,t,air);Weather.Coat(glass,f,speed,t,air);Weather.Coat(lightCover,f,speed,t,air);
    }
    public Coupe(Node3D root,Scenery scene)
    {
        root.AddChild(pivot);root.AddChild(driverNose);
        if(!Fleet.Original){
            reflective=LoadRoadCar();
            scene.BindSpecularScene(reflective);
            var shadow=Shader("Shadow");
            shadow.SetShaderParameter("axles",new Vector4(Dynamics.Front,Dynamics.Back,Dynamics.HalfTrack(0),Dynamics.HalfTrack(2)));
            shadow.SetShaderParameter("shell",new V(Fleet.Nose,Fleet.Tail,Dynamics.Shape[8]));
            shade=new MeshInstance3D{Mesh=new PlaneMesh{Size=new Vector2(2.85f,5.66f),Material=shadow},CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            root.AddChild(shade);
            return;
        }
        body=GD.Load<PackedScene>("res://Art/RS.glb").Instantiate<Node3D>();
        pivot.AddChild(body);body.Scale=new V(.964f,.982f,.993f);
        body.Rotation=new V(0,PI,0);body.Position=new V(0,.001f,-.205f);
        paint=Shader("Paint",("cloth_map","RS_carbon_weave.png"),("shield_map","RS_porsche_crest.png"),("stripe_map","RS_gt3rs_graphic.png"));
        paint.SetShaderParameter("coachwork",true);
        carbon=Shader("Weave",("fibre","RS_carbon_weave.png"));
        glass=Shader("Glass");
        rearRubber.SetShaderParameter("radius",.373f);
        var trim=Material("27292d",.41f,.27f);
        var polymer=Material("2d3033",.41f,.15f);
        polymer.EmissionEnabled=true;polymer.Emission=new Color("131519");
        var alloy=Shader("Forged");
        var discs=Shader("Rotor");
        var tip=Shader("Tailpipe");
        var radiator=Material("42464a",.41f,.68f);
        radiator.EmissionEnabled=true;radiator.Emission=new Color("1a1a1a");
        var mirror=Material("afb5bd",.073f,1f);
        lamp=Material("b5100b",.17f,.27f);lamp.EmissionEnabled=true;lamp.Emission=new Color("ff1c04");
        foreach(Node n in body.FindChildren("*","Node3D",true,false)){
            string key=n.Name.ToString();
            if(key.StartsWith("Day running")||key.StartsWith("Daylight black")||key.StartsWith("Radiator airflow bridge")||
                key.StartsWith("Continuous red taillight")||key.StartsWith("Rear lamp dark housing")||
                key.StartsWith("Rear license plate base")||key.StartsWith("Rear plate legend")||
                key.StartsWith("Rear smoked outer")||key.StartsWith("Outer lower taillight")||
                key.StartsWith("Rear diffuser strake")||key.StartsWith("Swan neck upright")||key.StartsWith("Rear wing adjustable")||
                key.Contains("Rear Porsche lettering")||key.Contains("Rear bumper reflector")||key.Contains("Rear model designation"))((Node3D)n).Visible=false;
            int k=key switch{"wheel_front_R"=>0,"wheel_front_L"=>1,"wheel_rear_R"=>2,"wheel_rear_L"=>3,_=>-1};
            if(k>=0){hub[k]=(Node3D)n;rest[k]=hub[k].Position;}
            if(n is not MeshInstance3D o || o.Mesh==null)continue;
            o.Layers=2;
            // Resurfaced and integrated during the coachwork bake. Omit the
            // floating appliqués and redundant light rings from the donor.
            if(key.StartsWith("Door shutline")||key.StartsWith("GT3 RS side decal")||
               key.StartsWith("Exposed carbon hood")||key.StartsWith("Carbon hood extractor")||
               key.StartsWith("Porsche hood crest")||key.StartsWith("Hood ")||
               key.StartsWith("Front fender vent")||key.StartsWith("Front fender louver")||
               key.StartsWith("Headlamp LED perimeter")||key.StartsWith("Oval headlamp outer trim")||
               key.StartsWith("Headlight projector")||key.StartsWith("Four point LED signature")||
               key.StartsWith("Headlamp smoked"))o.Visible=false;
            if(key.StartsWith("Red brake caliper")){
                int slot=(key.Contains("front")?0:2)+(key.EndsWith("_R")?0:1);fixedBrake[slot]=o;
            }
            if(key.StartsWith("Wheel wake blade")||key.StartsWith("Front bumper dive plane")||
               key.StartsWith("Front carbon intake")||key.StartsWith("Front full width")||key.StartsWith("Front intake sculpted")||
               key.StartsWith("Front radiator woven")||key.StartsWith("Front splitter edge")||key.StartsWith("Rear quarter brake")||
               key.StartsWith("Mirror mounting")||key.StartsWith("Mirror glass")||key.StartsWith("Carbon mirror")||
               key.StartsWith("Rear engine grille")||key.StartsWith("Wing endplate")) o.Visible=false;
            if(key.StartsWith("Front radiator woven"))o.Position+=V.Back*.009f;
            for(int i=0;i<o.Mesh.GetSurfaceCount();i++){
                var m=o.Mesh.SurfaceGetMaterial(i);
                if(m==null)continue;
                string name=m.ResourceName;
                Material replace=null;
                if(name.Contains("yellow"))replace=paint;
                if(name.Contains("carbon"))replace=carbon;
                if(name.Contains("glazing"))replace=glass;
                if(name.Contains("red tail"))replace=lamp;
                if(name.Contains("tire"))replace=key.Contains("rear")?rearRubber:frontRubber;
                if(name.Contains("Forged"))replace=alloy;
                if(key.Contains("_assembly")&&name.Contains("Brushed brake steel"))replace=discs;
                if(key.StartsWith("Titanium exhaust rim"))replace=tip;
                if(name.Contains("Satin"))replace=trim;
                if(key.Contains("Mirror glass"))replace=mirror;
                if(key.Contains("diffuser") || key.Contains("Rear wing"))replace=key.Contains("wing")?carbon:polymer;
                if(key.StartsWith("Front radiator woven"))replace=radiator;
                if(replace is StandardMaterial3D sm && sm!=lamp)sm.VertexColorUseAsAlbedo=true;
                if(replace!=null)o.SetSurfaceOverrideMaterial(i,replace);
                if(key.Contains("shell")||key.Contains("taillight"))GD.Print(key," ",name);
            }
        }
        Tail();FinishBody();SportTrim();Aerokit();PrepareBody();
        GD.Print("Animated wheel pivots ",Array.FindAll(hub,h=>h!=null).Length);
        shade=new MeshInstance3D{Mesh=new PlaneMesh{Size=new Vector2(2.85f,5.66f),Material=Shader("Shadow")},CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        root.AddChild(shade);
        reflective=[paint,carbon,gloss,glass,lightCover,silver,alloy,lightBar,tip];
        scene.BindSpecularScene(reflective);
    }
    void Tail()
    {
        var black=Material("141416",.32f,.46f);
        var enamel=Material("d9dbd6",.39f,.18f);
        var blue=Material("103888");
        V plate=new V(0,.412f,2.14f);
        void Block(V p,V size,Material m,float angle=0){
            pivot.AddChild(new MeshInstance3D{Mesh=new BoxMesh{Size=size,Material=m},Position=p,
              Rotation=new V(0,angle,0),Layers=2,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
        Block(plate,new V(.513f,.122f,.028f),black);
        Block(plate+V.Back*.015f,new V(.491f,.103f,.005f),enamel);
        Block(plate+new V(-.221f,0,.019f),new V(.045f,.104f,.004f),blue);
        var face=new SystemFont{FontNames=["Bahnschrift"],FontWeight=700};
        var label=Letter(pivot,"S • RS 992",face,plate+new V(.021f,.001f,.021f),Basis.Identity,.079f,Colors.Black);
        label.Shaded=false;label.Layers=2;
        enamel.EmissionEnabled=true;enamel.Emission=new Color("646467");
        var region=Letter(pivot,"D",face,plate+new V(-.221f,-.012f,.022f),Basis.Identity,.035f,Colors.White);
        region.Shaded=false;region.Layers=2;
    }
    public void Update(CarState car,Station r,int camera,float station)
    {
        var rot=new Basis(V.Up,-car.Yaw)*new Basis(V.Right,car.Pitch)*new Basis(V.Back,car.Roll);
        pivot.Transform=new Transform3D(rot,car.Position);
        var inverse=pivot.Transform.Inverse();
        if(Fleet.Original){
            var b=inverse.Basis;
            var t=inverse.Origin;
            var x=new Vector4(b.X.X,b.Y.X,b.Z.X,t.X);
            var y=new Vector4(b.X.Y,b.Y.Y,b.Z.Y,t.Y);
            var z=new Vector4(b.X.Z,b.Y.Z,b.Z.Z,t.Z);
            paint.SetShaderParameter(BodyX,x);paint.SetShaderParameter(BodyY,y);paint.SetShaderParameter(BodyZ,z);
            glass.SetShaderParameter(BodyX,x);glass.SetShaderParameter(BodyY,y);glass.SetShaderParameter(BodyZ,z);
        }
        Deform(car);
        pivot.Visible=camera!=2 && camera!=3;
        if(driverNose.Visible!=(camera==2))driverNose.Visible=camera==2;
        if(camera==2)driverNose.Transform=pivot.Transform;
        for(int i=0;i<4;i++)if(hub[i]!=null){
            Wheel w=car.Corner(i);
            float bend=car.Bend(i);
            hub[i].Position=rest[i]+new V((i%2==0?-1:1)*bend*.35f,w.Compression+.118f*bend,(i<2?-1:1)*bend*.31f);
            Basis steering=new Basis(V.Back,bend*(i%2==0?1:-1)*.74f)*new Basis(V.Up,-w.Steer);
            hub[i].Basis=steering*new Basis(V.Right,Fleet.Original?w.Phase:-w.Phase);
            fixedBrake[i].Basis=steering;
            fixedBrake[i].Position=hub[i].Position+steering*brakeOffset[i];
        }
        if(Fleet.Original){
            lamp.EmissionEnergyMultiplier=car.Brake>.04f?5.4f:.91f;
            lightBar.SetShaderParameter(Uniform.Brake,Mathf.SmoothStep(.014f,.12f,car.Brake));
        }else foreach(var m in lamps)m.SetShaderParameter(Uniform.Brake,Mathf.SmoothStep(.014f,.12f,car.Brake));
        float gap=r.Side(car.X,car.Z);
        shade.Transform=new Transform3D(Axis(r)*new Basis(V.Up,r.Yaw-car.Yaw),
              r.At(gap,.034f)+r.Forward*r.Along(car.X,car.Z)+V.Up*r.Grade*r.Along(car.X,car.Z));
        var n=(V.Up-r.Right*r.Bank-r.Forward*r.Grade).Normalized();
        var datum=new Vector4(n.X,n.Y,n.Z,-n.Dot(r.At()));
        var axis=new Vector4(r.X,-r.Z,r.Dz,r.Dx);
        foreach(var m in reflective){m.SetShaderParameter(PlaneParam,datum);m.SetShaderParameter(AxisParam,axis);m.SetShaderParameter(StationParam,station);}
    }
    static Basis Axis(Station s)=>new Basis(V.Up,-s.Yaw)*new Basis(V.Right,s.Grade)*new Basis(V.Back,s.Bank);
}
