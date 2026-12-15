using Godot;
using System;
using static System.MathF;
using static Scenery;
using V=Godot.Vector3;
using P=Godot.Vector2;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;

// Driver coordinates, origin at nominal eye point, metres. The instrument binnacle,
// wheel, paddles and secondary display are separate 3D parts.
public sealed partial class Cabin
{
    public readonly Node3D Frame=new();
    readonly Node3D rim=new(), gauge=new();
    readonly Node3D[] selectors=[new(),new()];
    readonly StandardMaterial3D[] switchLamps=[Material("171b1c"),Material("171b1c")];
    readonly ShaderMaterial stopwatch=Shader("Stopwatch");
    readonly Font font=new SystemFont{FontNames=["Bahnschrift","Segoe UI"],FontWeight=600};
    readonly ShaderMaterial suede=Shader("Suede",("grain","leather_white_nor_gl.jpg"));
    readonly StandardMaterial3D black=Material("090a0d",.55f);
    readonly StandardMaterial3D alloy=Material("7e8186",.25f,.82f);
    readonly StandardMaterial3D satin=Material("37393e",.41f,.44f);
    readonly StandardMaterial3D yellow=Material("ffbe1d",.48f);
    readonly StandardMaterial3D red=Material("bd2422",.48f);
    readonly Material carbon=Shader("Weave",("fibre","RS_carbon_weave.png"));
    readonly SubViewport lcd,mirror,sideMirror;
    readonly Camera3D back,leftRear;
    public Godot.Environment MirrorAir=>back.Environment;
    // Soft skylight reflected off the lining, bounded to the interior rendering layer.
    readonly OmniLight3D bounce=new(){
        LightColor=new Color("ebf4ff"),LightCullMask=4,LightSpecular=.32f,
        OmniRange=1.48f,OmniAttenuation=.88f,Position=new V(-.19f,.19f,-.22f)
    };
    // Broad sources just inside the glass approximate first reflections from
    // the dashboard and side glass. Neither light reaches the exterior layer.
    readonly OmniLight3D window=new(){
        LightColor=new Color("cee1ff"),LightCullMask=4,LightSpecular=.29f,
        OmniRange=1.31f,OmniAttenuation=.92f,Position=new V(-.48f,.061f,-.41f)
    };
    readonly OmniLight3D dash=new(){
        LightColor=new Color("ffe0b9"),LightCullMask=4,LightSpecular=.17f,
        OmniRange=1.55f,OmniAttenuation=.72f,Position=new V(.44f,.08f,-.97f)
    };
    readonly ShaderMaterial instrumentLens=Shader("InstrumentGlass");
    readonly System.Collections.Generic.List<ShaderMaterial> surfaces=new();
    static readonly StringName CabX=new("cabin_x"),CabY=new("cabin_y"),CabZ=new("cabin_z"),CabLight=new("cabin_light");
    public void Skylight(Vector3 sun,float cloud,float sunExposure){
        var toLocal=Frame.GlobalTransform.AffineInverse();
        // Local soft sources follow the physical windscreen and door openings.
        // Their colour and intensity are shared with the reflective dial covers.
        var light=new Vector4(hand,sunExposure,cloud,-sun.X*hand);
        // Three inline vector variants avoid allocating a managed native
        // resource wrapper per material for every full transform upload.
        var b=toLocal.Basis;
        var t=toLocal.Origin;
        var x=new Vector4(b.X.X,b.Y.X,b.Z.X,t.X);
        var y=new Vector4(b.X.Y,b.Y.Y,b.Z.Y,t.Y);
        var z=new Vector4(b.X.Z,b.Y.Z,b.Z.Z,t.Z);
        foreach(var surface in surfaces){
            surface.SetShaderParameter(CabX,x);
            surface.SetShaderParameter(CabY,y);
            surface.SetShaderParameter(CabZ,z);
            surface.SetShaderParameter(CabLight,light);
        }
        float throughSide=Mathf.SmoothStep(.05f,.92f,-sun.X*hand)*(1-cloud);
        float throughFront=Mathf.SmoothStep(.06f,.95f,-sun.Z)*(1-cloud);
        window.LightEnergy=.48f+.21f*sunExposure+1.12f*throughSide*sunExposure+.184f*cloud;
        window.LightColor=new Color("c4dcff").Lerp(new Color("ffdfa9"),throughSide);
        dash.LightEnergy=.286f+(.196f+.86f*throughFront)*sunExposure;
        dash.LightColor=new Color("dceaff").Lerp(new Color("ffdfa9"),.37f*(1-cloud)+.63f*throughFront);
    }
    public void Haze(float cover){
        rearSun.LightEnergy=3.09f-2.77f*cover;
        rearSun.LightColor=new Color("ffdfb9").Lerp(new Color("ccd9ea"),cover);
        back.Far=386/(1+1.42f*cover);
        leftRear.Far=257/(1+.59f*cover);
        bounce.LightEnergy=.445f+.044f*cover;
        bounce.LightColor=new Color("fff8e9").Lerp(new Color("d5e5ff"),cover);
    }
    readonly Face panel;
    readonly Basis tilt=new(V.Right,-.275f);
    MeshInstance3D Part(Node3D owner,Mesh mesh,V pos,Basis? rot=null)
    {
        var obj=new MeshInstance3D{Mesh=mesh,Transform=new(rot??Basis.Identity,pos),Layers=4,CastShadow=Shadow.Off};
        owner.AddChild(obj);return obj;
    }
    MeshInstance3D Box(Node3D owner,V pos,V extent,Material m,Basis? rot=null)
        =>Part(owner,new BoxMesh{Size=extent,Material=m},pos,rot);
    void Orb(Node3D owner,V pos,V extent,Material m,Basis? rot=null)
        =>Part(owner,new SphereMesh{Radius=1,Height=2,RadialSegments=56,Rings=26,Material=m},pos,(rot??Basis.Identity)*Basis.FromScale(extent));
    void Hoop(Node3D owner,V pos,float r,float section,Material m)
        =>Part(owner,new TorusMesh{InnerRadius=r-section,OuterRadius=r+section,RingSegments=36,Rings=144,Material=m},pos,new Basis(V.Right,PI*.5f));
    void Disk(Node3D owner,V pos,float r,float thick,Material m)
        =>Part(owner,new CylinderMesh{TopRadius=r,BottomRadius=r,Height=thick,RadialSegments=64,Material=m},pos,new Basis(V.Right,PI*.5f));
    void Label(Node3D node,string value,V pos,float size,Color color)
    {
        var lab=Letter(node,value,font,pos,Basis.Identity,size,color);
        lab.Shaded=false;lab.Layers=4;
    }
    MeshInstance3D Tube(Node3D node,V a,V b,float r,Material mat)
    {
        var d=b-a;
        Basis basis=new(new Quaternion(V.Up,d.Normalized()));
        return Part(node,new CylinderMesh{Height=d.Length(),BottomRadius=r,TopRadius=r,RadialSegments=20,Material=mat},(a+b)*.5f,basis);
    }
    public Cabin(Node3D owner,SenderPack senders)
    {
        owner.AddChild(Frame);
        Frame.AddChild(bounce);Frame.AddChild(window);Frame.AddChild(dash);
        // The external greenhouse is culled in first person. Keep the roof,
        // rear bulkhead and windscreen header in the sunlight shadow pass.
        void Occluder(V where,V size){
            Box(roof,where,size,black).CastShadow=Shadow.ShadowsOnly;
        }
        Frame.AddChild(roof);Frame.AddChild(porsche);Frame.AddChild(posts);
        Occluder(new(.34f,.195f,.49f),new(1.48f,.058f,1.537f));
        Occluder(new(.34f,-.16f,.61f),new(1.43f,.76f,.057f));
        Occluder(new(.34f,.169f,-.292f),new(1.4f,.058f,.08f));
        porsche.AddChild(rim);
        porsche.AddChild(gauge);
        Leather();
        Box(porsche,new(.34f,-.56f,-.926f),new(1.88f,.52f,.421f),suede);
        // Continuous lip and windshield gasket between the outer wings and
        // the upholstered binnacle, including the edge at either A-pillar.
        Scuttle();
        var mouldings=GD.Load<PackedScene>("res://Art/SportCockpit.glb").Instantiate<Node3D>();
        porsche.AddChild(mouldings);
        var restWheel=new Transform3D(tilt,new V(0,-.345f,-.498f));
        rim.Transform=restWheel;
        var rimMetal=Material("45484b",.32f,.74f);
        var lowLight=Material("050507",.83f);lowLight.MetallicSpecular=.09f;
        var inset=Material("191c20",.526f,.18f);inset.MetallicSpecular=.21f;
        var nickel=Material("88888a",.222f,.887f);
        var grille=Shader("Tweeter");
        var graphite=Material("202126",.48f,.29f);
        thread.MetallicSpecular=.154f;
        foreach(var material in new[]{rimMetal,lowLight,nickel,inset,graphite,thread})
            material.VertexColorUseAsAlbedo=true;
        foreach(Node n in mouldings.FindChildren("*","MeshInstance3D",true,false)){
            var part=(MeshInstance3D)n;part.Layers=4;part.CastShadow=Shadow.Off;
            var name=part.Name.ToString().Split('.', '_')[0].TrimEnd('0','1','2','3','4','5','6','7','8','9');
            if(name.StartsWith("wheel",StringComparison.Ordinal)){
                var atRest=restWheel.AffineInverse()*part.Transform;
                part.Reparent(rim,false);
                part.Transform=atRest;
                name=name.Substring(5);
            }
            if(name=="hide"||name=="graphite")part.CastShadow=Shadow.On;
            part.MaterialOverride=name switch{
                "hide"=>suede,"rim"=>rimMetal,"carbon"=>carbon,"thread"=>thread,"inset"=>inset,
                "nickel"=>nickel,"shadow"=>lowLight,"grille"=>grille,_=>graphite
            };
        }
        var chrono=new Node3D{Transform=new(new Basis(V.Up,-.302f)*new Basis(V.Right,-.204f),new V(.34f,-.209f,-.826f))};
        porsche.AddChild(chrono);
        Part(chrono,new QuadMesh{Size=new(.084f,.084f),Material=stopwatch},new(0,0,.006f));
        for(int i=0;i<4;i++){
            float a=i*PI*.5f;
            Label(chrono,i==0?"60":(15*i).ToString(),new V(.0276f*Sin(a),.0276f*Cos(a),.0066f),.0082f,new Color("d6d8d6"));
        }
        V passenger=new(.607f,-.361f,-.631f);
        var inscription=Shader("Emblem",("art","RS_gt3rs_graphic.png"));
        Part(porsche,new QuadMesh{Size=new(.111f,.021f),Material=inscription},passenger,new Basis(V.Right,-.21f));
        // The cabin is drawn in its own layer, excluded from the rear camera and the body probe.
        gauge.Transform=new(tilt,new V(0,-.308f,-.713f));
        Box(gauge,new V(0,-.028f,-.064f),new(.473f,.196f,.094f),black);
        Orb(gauge,new V(0,.025f,-.06f),new(.26f,.104f,.087f),suede);
        lcd=new SubViewport{Size=new Vector2I(2304,768),Disable3D=true,TransparentBg=false};
        owner.AddChild(lcd);
        panel=new Face{Senders=senders,Scale=new P(1.5f,1.5f)};lcd.AddChild(panel);
        pixels=Material("ffffff");
        pixels.AlbedoTexture=lcd.GetTexture();pixels.ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded;
        Part(gauge,new QuadMesh{Size=new P(.424f,.1413f),Material=pixels},new V(0,0,.0365f));
        Hoop(gauge,new V(0,0,.039f),.0618f,.0031f,rimMetal);
        Hoop(gauge,new V(0,0,.042f),.0591f,.00105f,nickel);
        Hoop(gauge,new V(0,0,.039f),.0647f,.0012f,black);
        // Rear glass is an actual second view with a horizontally mirrored image.
        mirror=new SubViewport{Size=new Vector2I(896,240),MeshLodThreshold=2.25f,Msaa3D=Viewport.Msaa.Disabled,UseTaa=false};
        owner.AddChild(mirror);back=new Camera3D{CullMask=33,Fov=25,Near=.5f,Far=580,Current=true};
        // Keep the same sky and exposure in the rear-view mirror. Fine vegetation,
        // multi-pass screen-space lighting and bloom only contribute in the driver's main view.
        foreach(Node n in owner.GetChildren()){
            if(n is not WorldEnvironment sky)continue;
            var env=(Godot.Environment)sky.Environment.Duplicate();
            env.VolumetricFogEnabled=false;env.SsilEnabled=false;env.SsrEnabled=false;env.SsaoEnabled=false;env.GlowEnabled=false;
            back.Environment=env;break;
        }
        mirror.AddChild(back);
        var reflect=Shader("MirrorGlass");
        reflect.SetShaderParameter("rear",mirror.GetTexture());
        Frame.AddChild(mount);
        Orb(mount,new V(0,0,-.009f),new V(.116f,.039f,.024f),black);
        Tube(mount,new V(-.018f,-.039f,.002f),new V(.018f,-.039f,.002f),.0056f,satin);
        Tube(mount,new V(0,0,-.031f),new V(0,.125f,-.089f),.019f,suede);
        Part(mount,new QuadMesh{Size=new P(.253f,.077f),Material=reflect},new V(0,0,.0182f));
        // A dedicated driver-side mirror sees a different stretch of the lane.
        // The glass sits in front of its painted shell on the door stalk.
        sideMirror=new SubViewport{Size=new Vector2I(480,224),MeshLodThreshold=3.3f,Msaa3D=Viewport.Msaa.Disabled,UseTaa=false};
        owner.AddChild(sideMirror);
        leftRear=new Camera3D{CullMask=33,Fov=32,Near=.33f,Far=317,Current=true,Environment=back.Environment};
        sideMirror.AddChild(leftRear);
        RearScene(owner);
        var sideGlass=Shader("WingMirror");
        sideGlass.SetShaderParameter("road",sideMirror.GetTexture());
        Frame.AddChild(housing);
        Tube(posts,new(-.398f,-.268f,-.676f),new(-.617f,-.262f,-.742f),.017f,satin);
        Tube(posts,new(-.398f,-.251f,-.721f),new(-.617f,-.253f,-.744f),.008f,black);
        Orb(housing,new(0,0,-.023f),new(.112f,.055f,.062f),carbon);
        Part(housing,new QuadMesh{Size=new(.195f,.091f),Material=sideGlass},new(0,0,.041f));
        // Glossed instrument glass over the emissive cluster, inside its hood.
        Part(gauge,new QuadMesh{Size=new(.425f,.143f),Material=instrumentLens},new(0,0,.048f));
        rim.Position=new V(0,-.345f,-.527f);
        Grip();
        Disk(rim,V.Zero,.066f,.041f,graphite);
        Hoop(rim,new(0,0,.017f),.0613f,.0057f,inset);
        Hoop(rim,new(0,0,.023f),.0643f,.0015f,rimMetal);
        Hoop(rim,new(0,0,.026f),.062f,.0021f,alloy);
        Orb(rim,new(0,0,.021f),new(.061f,.061f,.016f),suede);
        var crest=Material("ffffff",.25f,.32f);
        crest.AlbedoTexture=Map("RS_porsche_crest.png");crest.EmissionEnabled=true;crest.EmissionTexture=crest.AlbedoTexture;crest.Emission=new Color("565656");
        // Trace the shield edge in UV space. The supplied RGB map has no alpha channel.
        const int width=20;
        var pv=new V[width*2+2];var pn=new V[pv.Length];var tex=new P[pv.Length];
        for(int k=0;k<=width;k++){
            float t=k/(float)width;
            float u=.5f-Cos(t*PI)*.394f;
            float top=.006f+.074f*Pow(Abs(Cos(t*PI)),2.12f);
            float bottom=.984f-.209f*Abs(Cos(t*PI))-.31f*Pow(Abs(Cos(t*PI)),4.9f);
            for(int j=0;j<2;j++){
                int i=2*k+j;
                float v=j==0?top:bottom;
                tex[i]=new P(u,v);pv[i]=new V((u-.5f)*.032f,(.5f-v)*.033f,.0005f*Sin(t*PI));
                pn[i]=V.Back;
            }
        }
        Part(rim,Surface(pv,pn,tex,Grid(2,width+1),crest),new V(0,.006f,.038f));
        for(int j=-1;j<=1;j+=2){
            float x=.102f*j;
            Disk(rim,new(x,.001f,.021f),.016f,.01f,black);Hoop(rim,new(x,.001f,.027f),.015f,.0015f,satin);
            Label(rim,j==1?"TC":"ABS",new V(x,.001f,.0276f),.009f,Colors.White);
            Disk(rim,new(x,-.047f,.015f),.023f,.02f,black);
            Hoop(rim,new(x,-.047f,.023f),.02f,.0025f,j==1?red:yellow);
            int id=j<0?0:1;
            var knob=selectors[id];
            rim.AddChild(knob);knob.Position=new(x,-.047f,.032f);
            Box(knob,V.Zero,new(.009f,.024f,.01f),satin);
            Box(knob,new(0,.009f,.0052f),new(.002f,.005f,.0006f),alloy);
            var led=switchLamps[id];
            led.EmissionEnabled=true;
            Box(rim,new(x,.011f,.0271f),new(.0054f,.00125f,.0008f),led);
            Tube(rim,new V(.021f*j,-.05f,0),new V(.011f*j,-.156f,0),.009f,satin);
        }
        SelectModel();
        RenderingServer.ViewportSetMeasureRenderTime(mirror.GetViewportRid(),true);
        RenderingServer.ViewportSetMeasureRenderTime(sideMirror.GetViewportRid(),true);
        RenderingServer.ViewportSetMeasureRenderTime(lcd.GetViewportRid(),true);
        Frame.Visible=false;
        mirror.RenderTargetUpdateMode=sideMirror.RenderTargetUpdateMode=lcd.RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled;
    }
    bool both,refreshWing;
    public void Costs(ref double cpu,ref double gpu)
    {
        if(!Frame.Visible)return;
        var a=mirror.GetViewportRid();var b=lcd.GetViewportRid();
        var side=sideMirror.GetViewportRid();
        // Disabled viewports retain their last timings. Count a single mirror
        // during alternating updates, and both on entry to the cabin.
        var active=refreshWing?side:a;
        cpu+=RenderingServer.ViewportGetMeasuredRenderTimeCpu(active)+RenderingServer.ViewportGetMeasuredRenderTimeCpu(b);
        gpu+=RenderingServer.ViewportGetMeasuredRenderTimeGpu(active)+RenderingServer.ViewportGetMeasuredRenderTimeGpu(b);
        if(aux!=null&&aux.RenderTargetUpdateMode!=SubViewport.UpdateMode.Disabled){var v=aux.GetViewportRid();cpu+=RenderingServer.ViewportGetMeasuredRenderTimeCpu(v);gpu+=RenderingServer.ViewportGetMeasuredRenderTimeGpu(v);}
        if(both){
            cpu+=RenderingServer.ViewportGetMeasuredRenderTimeCpu(refreshWing?a:side);
            gpu+=RenderingServer.ViewportGetMeasuredRenderTimeGpu(refreshWing?a:side);
        }
    }
    public void Update(bool visible,CarState car,Controls controls,float lapTime,Coupe.GhostView ghost)
    {
        bool ghostChanged=UpdateRearGhost(visible?ghost:default);
        both=visible&&(!Frame.Visible||ghostChanged);
        if(visible!=Frame.Visible){
            Frame.Visible=visible;
            mirror.RenderTargetUpdateMode=sideMirror.RenderTargetUpdateMode=lcd.RenderTargetUpdateMode=visible?SubViewport.UpdateMode.Always:SubViewport.UpdateMode.Disabled;
        }
        if(!visible){if(aux!=null)aux.RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled;return;}
        // Each independent mirror gets a new perspective every other frame.
        // Prime both textures after a camera cut or ghost change, including G while paused.
        refreshWing=!refreshWing;
        mirror.RenderTargetUpdateMode=both||!refreshWing?SubViewport.UpdateMode.Always:SubViewport.UpdateMode.Disabled;
        sideMirror.RenderTargetUpdateMode=both||refreshWing?SubViewport.UpdateMode.Always:SubViewport.UpdateMode.Disabled;
        var a=new Basis(V.Up,-car.Yaw)*new Basis(V.Right,car.Pitch)*new Basis(V.Back,car.Roll);
        Frame.Transform=new(a,car.Position+a*new V(-.34f*hand,Fleet.Id switch{1=>1.14f,2=>1.065f,3=>1.017f,4=>1.155f,_=>1.132f},Fleet.Id switch{1=>.04f,2=>.16f,3=>-.37f,4=>.13f,_=>-.215f}));
        back.GlobalTransform=new(a*new Basis(V.Up,PI)*new Basis(V.Right,-.061f),car.Position+a*new V(0,1.16f,1.94f));
        // Keep the trailing lane in the exposed glass, clear of the inboard A-pillar.
        leftRear.GlobalTransform=new(a*new Basis(V.Up,PI-.092f*hand)*new Basis(V.Right,-.058f),car.Position+a*new V(-.998f*hand,.917f,-.935f));
        RoadUpdate(car,controls,lapTime);
        panel.Car=car;panel.In=controls;panel.Time=lapTime;panel.QueueRedraw();
        for(int k=0;k<2;k++){
            bool enabled=(k==0?controls.Abs:controls.Tc)==1;
            selectors[k].Rotation=new(0,0,enabled?-.355f:.355f);
            switchLamps[k].Emission=enabled?new Color("ffb22f"):new Color("401a0d");
        }
        stopwatch.SetShaderParameter(Uniform.Seconds,lapTime);
        rim.Basis=tilt*new Basis(V.Back,-car.Steer*14.1f)*Basis.FromScale(V.One*1.033f);
    }
}

public partial class Face:Node2D
{
    public SenderPack Senders;
    public CarState Car;
    public Controls In;
    public float Time;
    readonly Font face=new SystemFont{FontNames=["Bahnschrift","Arial"],FontWeight=600};
    void Text(string text,P p,int size,Color c)
    {
        DrawString(face,p-new P(172,0),text,HorizontalAlignment.Center,344,size,c);
    }
    static P Hand(float t)=>P.FromAngle(PI*(.773f+1.454f*t));
    static readonly Color ivory=new("ebedf0"),crimson=new("ff461b"),amber=new("ffd066"),
        cold=new("94a4af"),silver=new("627380"),night=new("0a0c10"),edge=new("262b30");
    void Graduations(P o,float r,int count,int every,float sweep,float start,Color lit,float warning=2)
    {
        for(int j=0;j<=count;j++){
            float t=j/(float)count;
            P radial=P.FromAngle(start+sweep*t);
            bool major=j%every==0;
            float length=major?r*.131f:r*.055f;
            DrawLine(o+r*radial,o+(r-length)*radial,t>=warning?crimson:lit,major?5:2.2f,true);
        }
    }
    void Satellite(P o,int side)
    {
        const float r=111;
        DrawCircle(o,r+5,new Color("030406"));
        DrawCircle(o,r,new Color("0e1419"));
        DrawArc(o,r,.73f*PI,2.28f*PI,70,silver,3,true);
        DrawArc(o,r-6,.73f*PI,2.28f*PI,70,edge,2,true);
        if(side<0){
            // Both axes are live body accelerations in the native simulation.
            for(int j=0;j<2;++j)
                DrawArc(o,31+j*31,0,Tau,44,silver,2,true);
            DrawLine(o+P.Up*74,o+P.Down*74,cold,2,true);
            DrawLine(o+P.Left*74,o+P.Right*74,cold,2,true);
            P force=new P(Car.Ay,-Car.Ax)/9.81f;
            DrawCircle(o+force.LimitLength(1.3f)*58,11,amber);
            Text($"{force.Length():F1} g",o+P.Down*98,27,ivory);
        }else{
            DrawLine(o+new P(-69,7),o+new P(69,7),silver,2);
            Text("LAP",o-P.Down*22,29,cold);
            Text(TimeSpan.FromSeconds(Time).ToString(@"m\:ss\.f"),o+P.Down*53,38,ivory);
        }
    }
    void Pedal(P o,bool brake)
    {
        float value=brake?Car.Brake:Car.Throttle;
        Color lit=brake?crimson:new Color("8ae2cb");
        DrawCircle(o,100,new Color("0e151a"));
        DrawArc(o,99,.59f*PI,2.41f*PI,52,silver,3,true);
        DrawArc(o,86,.76f*PI,2.24f*PI,52,edge,10,true);
        if(value>.001f)DrawArc(o,86,.76f*PI,(.76f+1.48f*value)*PI,52,lit,10,true);
        Graduations(o,94,10,5,PI*1.48f,.76f*PI,cold);
        Text(brake?"BRK":"THR",o-P.Down*19,30,cold);
        Text($"{value*100:F0}",o+P.Down*31,45,value>.002f?lit:ivory);
        Text(brake?"ABS":"TC",o+P.Down*91,27,(brake?In.Abs:In.Tc)==1?ivory:crimson);
    }
    public override void _Draw()
    {
        if(!Fleet.Original){RoadGauges();return;}
        DrawRect(new Rect2(0,0,1536,512),night);
        P center=new(768,256);
        for(int side=-1;side<=1;side+=2){
            Satellite(center+new P(565*side,1),side);
            Pedal(center+new P(312*side,16),side<0);
        }
        // Raised, physical metal lip outside the dial. The shaded rings below
        // belong to the gauge face and stay fixed under the moving pointer.
        DrawCircle(center,213,new Color("030509"));
        DrawCircle(center,206,new Color("24282d"));
        DrawArc(center,205,0,Tau,112,cold,3,true);
        DrawCircle(center,173,new Color("101419"));
        DrawArc(center,175,0,Tau,112,new Color("050608"),4,true);
        DrawArc(center,200,1.994f*PI,2.227f*PI,48,new Color("982e19"),13,true);
        Graduations(center,199,50,5,1.454f*PI,.773f*PI,ivory,.84f);
        for(int j=0;j<=10;j++)Text(j.ToString(),center+Hand(.1f*j)*148+P.Down*12,39,j>8?crimson:ivory);
        var n=Hand(Math.Clamp(Car.Rpm/10000,0,1));
        DrawLine(center+n*103+P.Down*5,center+n*199+P.Down*5,night,13,true);
        DrawLine(center+n*102,center+n*199,crimson,10,true);
        DrawLine(center+n*104,center+n*198,new Color("ffab76"),2.5f,true);
        DrawCircle(center,82,new Color("171b20"));
        DrawArc(center,83,0,Tau,72,silver,2,true);
        DrawCircle(center,78,new Color("0a0d11"));
        Text($"{Car.Speed*3.6f:F0}",center+P.Down*23,74,ivory);
        Text("km/h",center+P.Down*54,24,cold);
        Text(Car.Gear==0?"R":(In.Auto==1?"D":"M")+Car.Gear,center-P.Down*35,36,amber);
        Text("× 1000",center+P.Down*126,22,cold);
        // The centre hub partially masks the bottom of the tachometer.
        // Keep the shift lamps between the digits and the digital display.
        for(int i=0;i<11;i++){
            bool on=Car.Rpm>=5650+i*307;
            Color lit=i<5?new Color("63ff9f"):i<8?amber:crimson;
            if(Car.Rpm>8820&&((int)(Time*12)&1)==0)lit=ivory;
            var light=center+P.FromAngle(PI*(1.158f+.0684f*i))*99;
            DrawCircle(light,7.1f,night);
            DrawCircle(light,5.9f,on?lit:edge);
            if(on)DrawCircle(light,3.6f,lit.Lerp(ivory,.49f));
        }
    }
}
