using Godot;
using System;
using static System.MathF;
using static Scenery;
using V=Godot.Vector3;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;

public sealed class Weather
{
    // Distances along the continuous alignment, including damp approaches.
    public static float Film(float d)=>Mathf.SmoothStep(1110,1360,d)*(1-Mathf.SmoothStep(2160,2460,d));
    public static float Shower(float d)=>Mathf.SmoothStep(1220,1440,d)*(1-Mathf.SmoothStep(2020,2280,d));
    public static float Water(float v,float d)=>Mathf.SmoothStep(.48f,.81f,.407f+.203f*Sin(v*3.17f+d*.162f+1.72f*Sin(.064f*d))+.168f*Sin(v*1.83f-d*.37f+2.3f*Sin(.279f*d))+.093f*Cos(v*5.3f+d*.081f)+.128f*Sin(v*.72f+.124f*d));
    // Fitted for a dry-biased sports tyre. Water-depth and speed terms are estimates.
    public static float Grip(float v,float d,float speed){
        float f=Film(d);
        if(f<=0)return 1;
        float k=Math.Clamp(speed/57,0,1);
        return 1-f*(.178f+.102f*k+.155f*Water(v,d)*k*k);
    }
    readonly ShaderMaterial glint=Shader("DashGlass");
    float sunExposure=1;
    readonly ShaderMaterial rainMaterial=Shader("Shower"), mistMaterial=Shader("Mist"),glass=Shader("Windscreen");
    readonly MeshInstance3D rain,spray,screen;
    readonly WiperLinkage linkage;
    readonly Node3D deck;
    static readonly StringName rainOrigin=new("bonnet"),rainAxis=new("heading"),sprayBrake=new("brake");
    readonly Scenery scene;
    readonly SpotLight3D head=new(){LightColor=new Color("e6f1ff"),SpotRange=47,SpotAngle=31,SpotAngleAttenuation=1.65f,SpotAttenuation=.93f,LightCullMask=9};
    readonly OmniLight3D stop=new(){LightColor=new Color("ff1505"),OmniRange=2.48f,OmniAttenuation=1.27f,LightCullMask=1};
    Coupe car;
    readonly Cabin cab;
    readonly Soundscape audio;
    float fracture,iris=-1;
    float age,film,cover=-1;
    int cloudTick=-1;
    Vector2 advection,slipstream,glassTravel,mistTravel,airShear;
    static readonly StringName glassWind=new("air_shear"),mistOffset=new("mist_offset");
    public float Rain,WaterLevel;
    public float Beads=>film;
    public float CloudCover=>Max(0,cover);
    public float Sweep=>linkage.Phase;
    
    static MeshInstance3D Cloud(Node3D owner,int count,ShaderMaterial mat,bool rainVolume=false){
        var v=new V[count*4];var n=new V[count*4];var uv=new Vector2[count*4];
        var ix=new int[count*6];var random=new Random(2872);
        for(int i=0;i<count;i++){
            float r=random.NextSingle(),s=random.NextSingle(),t=random.NextSingle();
            var seed=rainVolume?new V(r*38,s*18,t*38):new V(r,s,t);
            for(int j=0;j<4;j++){
                n[4*i+j]=V.Up;
                uv[4*i+j]=new Vector2(j%2,j/2);v[4*i+j]=seed;
            }
            int a=i*4;int b=i*6;
            ix[b]=a;ix[b+1]=a+1;ix[b+2]=a+2;ix[b+3]=a+1;ix[b+4]=a+3;ix[b+5]=a+2;
        }
        var cloud=new MeshInstance3D{Mesh=Surface(v,n,uv,ix,mat),CastShadow=Shadow.Off,Layers=16,
            CustomAabb=new Aabb(new V(-26,-26,-26),new V(52,52,52))};
        owner.AddChild(cloud);return cloud;
    }
    public Weather(Node3D world,Scenery scenery,Coupe coupe,Cabin driver,Soundscape sound){
        world.AddChild(head);world.AddChild(stop);
        scene=scenery;car=coupe;cab=driver;audio=sound;
        rain=Cloud(world,24300,rainMaterial,true);
        spray=Cloud(world,3600,mistMaterial);
        deck=new Node3D{Position=new V(0,-.267f,-1.037f),Rotation=new V(.623f,0,0)};
        driver.Frame.AddChild(deck);
        screen=new MeshInstance3D{Mesh=new QuadMesh{Size=new Vector2(2.32f,.98f),Material=glass},Position=new(.34f,.49f,0),CastShadow=Shadow.Off,Layers=4};
        deck.AddChild(screen);
        InstallGlass();
        glint.RenderPriority=1;
        deck.AddChild(new MeshInstance3D{Mesh=new QuadMesh{Size=new(2.32f,.98f),Material=glint},
            Position=new(.34f,.49f,.0003f),CastShadow=Shadow.Off,Layers=4});
        linkage=new WiperLinkage(deck,glass);
        coupe.AttachWipers(linkage);
    }
    void InstallGlass(){
        deck.Scale=new V(Fleet.RightHand?-1:1,1,1);
        string suffix=Fleet.Original?"":Fleet.Code;
        using var dashMap=Image.CreateFromData(1536,640,false,Image.Format.Rgba8,
            FileAccess.GetFileAsBytes($"res://Art/DashReturn{suffix}.bin"));
        dashMap.GenerateMipmaps();
        glint.SetShaderParameter("dash_map",ImageTexture.CreateFromImage(dashMap));
    }
    public void Change(Coupe next){
        InstallGlass();
        car=next;
        linkage.Detach();
        car.AttachWipers(linkage);
        car.ReflectionWeather(CloudCover);
    }
    public void Reset(float d){
        iris=-1;fracture=0;glass.SetShaderParameter(Uniform.FractureSize,0f);
        advection=slipstream=glassTravel=mistTravel=airShear=Vector2.Zero;
        film=Shower(d)*.85f;linkage.Reset();
    }
    public void Impact(RailHit hit){
        if(hit.Z<0||hit.Delta<7.5f)return;
        float next=Math.Clamp((hit.Delta-7.5f)*.044f,0,.33f);
        if(next<=fracture)return;
        fracture=next;
        glass.SetShaderParameter(Uniform.Fracture,new Vector2((hit.X>0)!=Fleet.RightHand?.513f:-.242f,.35f));
        glass.SetShaderParameter(Uniform.FractureSize,fracture);
    }
    public void Update(in CarState state,Camera3D cam,float d,int view,float dt){
        age+=dt;
        Rain=Shower(d);
        WaterLevel=Film(d);
        float sky=Mathf.SmoothStep(880,1375,d)*(1-Mathf.SmoothStep(2130,2680,d));
        if(Abs(sky-cover)>.002f||sky!=cover&&(sky==0||sky==1)){
            cover=sky;
            var env=scene.Air;
            car.ReflectionWeather(sky);
            // Cover changes before the first wet metres and outlasts the film.
            // Include the road visible ahead. Bodywork has its own ray pass.
            env.SsrEnabled=Max(WaterLevel,Film(d+80f))>.002f;
            scene.Sun.LightEnergy=3.82f-3.46f*sky;
            // As direct sunlight fades, keep the high-resolution contacts close to the road.
            scene.Sun.DirectionalShadowMaxDistance=123-69*Mathf.SmoothStep(.16f,.86f,sky);
            // Fade the last two percent out before paying for four cascades.
            float contact=1-Mathf.SmoothStep(.013f,.806f,sky);
            scene.Sun.ShadowOpacity=contact*Mathf.SmoothStep(.019f,.066f,contact);
            scene.Sun.LightSpecular=1-.94f*sky;
            scene.Sun.ShadowEnabled=contact>.019f;
            cam.Far=12500f/(1+33.8f*sky*sky*sky*sky);
            scene.PeaksMat.SetShaderParameter(Uniform.Cover,sky);
            cab.Haze(sky);
            // The first bounce is already strongly diffused under the heavy cloud deck.
            float bounce=1-Mathf.SmoothStep(.045f,.678f,sky);
            env.SsilIntensity=1.14f*bounce*Mathf.SmoothStep(.115f,.241f,bounce);
            env.SsilEnabled=bounce>.115f;
            scene.Sun.LightColor=new Color("ffdfb9").Lerp(new Color("ccd9ea"),sky);
            env.FogDensity=.000363f+.00275f*sky+.00136f*Rain;
            env.VolumetricFogDensity=.00063f+.00035f*sky;
            env.VolumetricFogAmbientInject=.23f+.35f*sky;
            env.FogLightColor=new Color("9db6ca").Lerp(new Color("8295a5"),sky);
            env.FogSkyAffect=.16f+.54f*sky;
            env.AmbientLightEnergy=1.243f+.164f*sky;
            env.AdjustmentSaturation=1.055f-.016f*sky;
            env.AdjustmentContrast=1.032f;
            env.GlowIntensity=.352f-.046f*sky;
            env.GlowHdrThreshold=2.11f-1.13f*sky;
            int step=(int)Round(sky*24);
            if(step!=cloudTick){
                cloudTick=step;
                scene.SkyMat.SetShaderParameter(Uniform.Cover,step/24f);
                cab.MirrorAir.FogDensity=env.FogDensity;
                cab.MirrorAir.FogSkyAffect=env.FogSkyAffect;
                cab.MirrorAir.FogLightColor=env.FogLightColor;
            }
        }
        // A slow aperture response towards backlight. Camera-space only,
        // independent of HUD and fast passing highlights on the body.
        float solarAngle=-cam.GlobalBasis.Z.Dot(scene.Sun.GlobalBasis.Z);
        float glare=Mathf.SmoothStep(.47f,.982f,solarAngle)*(1-sky);
        float target=1.018f+.408f*sky-.206f*glare;
        iris=iris<0?target:Mathf.Lerp(iris,target,1-Exp(-dt*(target<iris?5.4f:2.16f)));
        scene.Air.TonemapExposure=iris;
        cab.MirrorAir.TonemapExposure=1.004f+.389f*sky;
        float speed=state.Speed;
        float flow=Math.Clamp(speed/49f,0,1);
        var orient=new Basis(V.Up,-state.Yaw)*new Basis(V.Right,state.Pitch)*new Basis(V.Back,state.Roll);
        if(view==2){
            var local=orient.Transposed()*scene.Sun.GlobalBasis.Z;
            float targetSun=scene.InteriorSun(state.Position,d);
            sunExposure=Mathf.Lerp(sunExposure,targetSun,1-Exp(-18*dt));
            cab.Skylight(local,sky,sunExposure);
            glint.SetShaderParameter(Uniform.Sunlit,sunExposure*(1-sky)*(.43f+.57f*Mathf.SmoothStep(-.14f,.55f,-local.Z)));
        }
        head.Transform=new(orient*new Basis(V.Right,-.072f),state.Position+orient*new V(0,.618f,-Fleet.Nose-.02f));
        head.Visible=sky>.12f;
        head.LightEnergy=sky*6.8f;
        stop.Position=state.Position+orient*new V(0,.605f,Fleet.Tail+.23f);
        stop.Visible=view!=2&&(WaterLevel>.06f||state.Brake>.04f);
        stop.LightEnergy=(.012f+.092f*state.Brake)*(.25f+WaterLevel);
        scene.SurfaceMat.SetShaderParameter(Uniform.StopPower,view==2?0f:.34f+1.22f*state.Brake);
        if(view!=2&&WaterLevel>0){
            scene.SurfaceMat.SetShaderParameter(Uniform.Tail,state.Position+orient*new V(0,.715f,2.117f));
            scene.SurfaceMat.SetShaderParameter(Uniform.Lateral,orient.X);
            scene.SurfaceMat.SetShaderParameter(Uniform.BodyUp,orient.Y);
        }
        film=Math.Clamp(film+(1-film)*dt*Rain*(.97f+.55f*flow)-dt*(1-Rain)*(.013f+.029f*flow),0,1);
        rain.Visible=Rain>.0001f;
        if(rain.Visible){
            rain.Position=cam.Position;
            var v=new V(state.U*Sin(state.Yaw)+state.V*Cos(state.Yaw),state.Vy,-state.U*Cos(state.Yaw)+state.V*Sin(state.Yaw));
            rainMaterial.SetShaderParameter(Uniform.Motion,v);
            rainMaterial.SetShaderParameter(rainOrigin,head.Position);
            rainMaterial.SetShaderParameter(rainAxis,-head.Basis.Z);
            rainMaterial.SetShaderParameter(Uniform.Cabin,view==2?1f:0f);
            rainMaterial.SetShaderParameter(Uniform.Age,age);
            rainMaterial.SetShaderParameter(Uniform.Rain,Rain);
        }
        scene.SurfaceMat.SetShaderParameter(Uniform.Precip,Rain);
        scene.SurfaceMat.SetShaderParameter(Uniform.RainClock,age);
        spray.Visible=WaterLevel>.005f&&speed>3&&view!=2&&state.U>0;
        if(spray.Visible){
            spray.Transform=new(new Basis(V.Up,-state.Yaw)*new Basis(V.Right,state.Pitch)*new Basis(V.Back,state.Roll),state.Position);
            mistMaterial.SetShaderParameter(Uniform.Age,age);
            mistMaterial.SetShaderParameter(Uniform.Quantity,WaterLevel*Mathf.SmoothStep(3,42,speed));
            mistMaterial.SetShaderParameter(Uniform.Velocity,speed);
            mistMaterial.SetShaderParameter(sprayBrake,state.Brake);
            mistMaterial.SetShaderParameter(Uniform.Motion,new Vector2(state.V,state.YawRate));
        }
        // A film on the glass lags a gust. Integrating the displacement instead of
        // multiplying speed by the clock keeps droplets continuous under braking.
        float pressure=state.U*Abs(state.U);
        float lateral=-(state.V+.86f*state.YawRate)*Abs(state.U);
        Vector2 goal=new(Math.Clamp(.00018f*lateral,-.118f,.118f),Math.Clamp(.000107f*pressure,-.052f,.312f));
        slipstream=slipstream.Lerp(goal,1-Exp(-dt*7.8f));
        // Normalised dynamic pressure. Large drops depin first, short gusts move
        // their contact line before carrying small droplets across the glass.
        int side=Fleet.RightHand?-1:1;
        Vector2 shear=new(Math.Clamp(side*lateral/368f,-.43f,.43f),Math.Clamp(pressure/1500f,-.32f,1.26f));
        airShear=airShear.Lerp(shear,1-Exp(-dt*(shear.Y>airShear.Y?9.5f:5.8f)));
        if(film>.001f){
            advection+=slipstream*dt;
            Vector2 drive=new(slipstream.X*side,slipstream.Y);
            float strength=Abs(airShear.Y);
            glassTravel+=dt*(drive*(1.24f*Mathf.SmoothStep(.021f,.161f,strength))-new Vector2(0,.008f));
            mistTravel+=dt*(drive*(.493f*Mathf.SmoothStep(.127f,.54f,strength))-new Vector2(0,.0017f));
        }
        car.Water(film,flow,age,advection);
        linkage.Step(Rain,flow,dt,view==2,audio);
        screen.Visible=film>.004f||fracture>.001f;
        if(view==2&&screen.Visible){
            glass.SetShaderParameter(Uniform.Advection,glassTravel);
            glass.SetShaderParameter(mistOffset,mistTravel);
            glass.SetShaderParameter(glassWind,airShear);
            glass.SetShaderParameter(Uniform.Age,age);
            glass.SetShaderParameter(Uniform.Rain,Rain);
            glass.SetShaderParameter(Uniform.Soaked,film*(Rain>.01f?1: .58f));
            glass.SetShaderParameter(Uniform.Speed,flow);
        }
        audio.Weather(Rain,WaterLevel,flow,view==2);
    }
    public static void Coat(ShaderMaterial m,float amount,float speed,float time,Vector2 offset){
        m.SetShaderParameter(Uniform.Advection,offset);
        m.SetShaderParameter(Uniform.Film,amount);m.SetShaderParameter(Uniform.Flow,speed);m.SetShaderParameter(Uniform.RainClock,time);
    }
}
