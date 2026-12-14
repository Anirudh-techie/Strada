using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using V=Godot.Vector3;
using Env=Godot.Environment;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;
using Arr=Godot.Collections.Array;

public sealed partial class Scenery
{
    readonly Node3D world;
    readonly Pass route;
    readonly Random rand=new(7023);
    float R(float a,float b)=>a+(b-a)*rand.NextSingle();
    public static Texture2D Map(string file)=>GD.Load<Texture2D>("res://Art/"+file);
    public static ShaderMaterial Shader(string name,params (string,string)[] maps)
    {
        var mat=new ShaderMaterial{Shader=GD.Load<Shader>("res://Art/"+name+".gdshader")};
        foreach(var pair in maps)mat.SetShaderParameter(pair.Item1,Map(pair.Item2));
        return mat;
    }
    public static StandardMaterial3D Material(string color,float rough=.7f,float metal=0)=>new()
    {
        AlbedoColor=new Color(color),Roughness=rough,Metallic=metal,CullMode=BaseMaterial3D.CullModeEnum.Disabled,
        TextureFilter=BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic
    };
    public static ArrayMesh Surface(V[] v,V[] normals,Vector2[] uv,int[] indices,Material mat,float[] tangents=null)
    {
        var a=new Arr();a.Resize((int)Mesh.ArrayType.Max);
        a[(int)Mesh.ArrayType.Vertex]=v;
        a[(int)Mesh.ArrayType.Normal]=normals;
        a[(int)Mesh.ArrayType.TexUV]=uv;
        if(tangents!=null)a[(int)Mesh.ArrayType.Tangent]=tangents;
        a[(int)Mesh.ArrayType.Index]=indices;
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,a);
        mesh.SurfaceSetMaterial(0,mat);
        return mesh;
    }
    public static int[] Grid(int w,int h)
    {
        int[] idx=new int[(w-1)*(h-1)*6];
        int n=0;
        for(int j=0;j<h-1;j++)for(int i=0;i<w-1;i++){
            int k=j*w+i;
            idx[n++]=k;idx[n++]=k+w;idx[n++]=k+1;
            idx[n++]=k+1;idx[n++]=k+w;idx[n++]=k+w+1;
        }
        return idx;
    }
    MeshInstance3D Place(Mesh mesh,V center=default,bool shadow=true,float range=0)
    {
        var node=new MeshInstance3D{Mesh=mesh,Position=center,VisibilityRangeEnd=range,CastShadow=shadow?Shadow.On:Shadow.Off};
        world.AddChild(node);return node;
    }
    public Scenery(Node3D root,Pass course)
    {
        world=root;route=course;
        Light();
        Ground();
        Peaks();
        Tarmac();
        Vegetation();
        Markers();
        Hamlet();
        Understory();
        CourseSigns();
        Shoulders();
        ForestFloor();
        GroundCover();Drains();Soil();ValleyMist();
        FinishThickets();
    }
    void ValleyMist()
    {
        var lake=Shader("Vapour");
        var valley=Shader("Vapour");
        lake.SetShaderParameter("density",.0045f);
        valley.SetShaderParameter("density",.0021f);
        foreach(int d in new[]{54,161,288,431,519}){
            var s=route.Get(route.Index(d));
            var p=s.At(-59);p.Y=4.8f;
            world.AddChild(new FogVolume{Size=new V(156,18,177),Position=p,Material=lake});
        }
        foreach(var (d,side) in new[]{(653,-1),(781,-1),(1123,1),(1347,-1),(1632,1),(1966,-1),(2181,-1),(2765,1),(3062,-1),(3324,1),(3536,-1)}){
            var s=route.Get(route.Index(d));
            var p=s.At(26*side);
            p.Y=Min(s.At(0).Y+8,route.Height(p.X,-p.Z)+4.3f);
            world.AddChild(new FogVolume{Size=new V(122,27,132),Position=p,Material=valley});
        }
    }
    public DirectionalLight3D Sun;
    public Env Air;
    public ShaderMaterial SurfaceMat,SkyMat;
    void Light()
    {
        RenderingServer.EnvironmentSetVolumetricFogVolumeSize(108,64);
        SkyMat=Shader("Alpine",("panorama","Alpi.hdr"),("clouds","kloofendal_38d_partly_cloudy_puresky.hdr"),("stormcloud","kloofendal_overcast_puresky.hdr"));
        var sky=new Sky{SkyMaterial=SkyMat,ProcessMode=Sky.ProcessModeEnum.Incremental,RadianceSize=Sky.RadianceSizeEnum.Size512};
        var env=new Env{
            BackgroundMode=Env.BGMode.Sky,Sky=sky,
            TonemapMode=Env.ToneMapper.Agx,TonemapExposure=.966f,TonemapWhite=5.45f,
            AmbientLightSource=Env.AmbientSource.Sky,AmbientLightEnergy=1.17f,
            ReflectedLightSource=Env.ReflectionSource.Sky,
            SsrEnabled=true,SsrMaxSteps=55,SsrFadeOut=1.42f,SsrDepthTolerance=.094f,
            SsilEnabled=true,SsilRadius=2.75f,SsilIntensity=1.14f,
            SsaoDetail=.67f,SsaoEnabled=true,SsaoRadius=1.15f,SsaoIntensity=1.94f,SsaoPower=1.54f,SsaoLightAffect=.14f,
            FogEnabled=true,FogLightColor=new Color("98afba"),FogDensity=.00039f,FogSkyAffect=.16f,FogSunScatter=.143f,
            VolumetricFogEnabled=true,VolumetricFogDensity=.00056f,VolumetricFogLength=132,
            VolumetricFogAlbedo=new Color("edeff1"),VolumetricFogAmbientInject=.19f,
            VolumetricFogDetailSpread=1.63f,VolumetricFogAnisotropy=.582f,VolumetricFogSkyAffect=.28f,
            VolumetricFogTemporalReprojectionAmount=.71f,
            GlowEnabled=true,GlowIntensity=.322f,GlowHdrThreshold=1.68f,GlowHdrScale=1.34f,GlowBloom=.004f,
            AdjustmentEnabled=true,AdjustmentSaturation=.978f,AdjustmentContrast=1.017f
        };
        world.AddChild(new WorldEnvironment{Environment=env});
        var sun=new DirectionalLight3D{
            LightColor=new Color("ffe6cb"),LightEnergy=2.78f,ShadowEnabled=true,
            DirectionalShadowMaxDistance=188,DirectionalShadowBlendSplits=true,
            DirectionalShadowMode=DirectionalLight3D.ShadowMode.Parallel4Splits,DirectionalShadowSplit1=.068f,DirectionalShadowSplit2=.195f,DirectionalShadowSplit3=.48f,
            ShadowBias=.075f,ShadowNormalBias=1.7f,LightAngularDistance=0f,
            Rotation=new V(-.324f,-.95f,0)
        };
        world.AddChild(sun);Sun=sun;Air=env;
    }
    ShaderMaterial land;
    void Ground()
    {
        var mat=land=Shader("Land",("meadow","aerial_grass_rock_Diffuse.jpg"),("trail","grass_path_2_Diffuse.jpg"),("field","grass_ground_Diffuse.jpg"),("stone","rock_face_03_Diffuse.jpg"),("detail","grass_ground_nor_gl.jpg"),("loam","forest_ground_05_Diffuse.jpg"),("loam_normal","forest_ground_05_nor_gl.jpg"),("cliff","rock_face_03_nor_gl.jpg"));
        const int size=64;
        int N=route.Grid; float u=route.Unit;
        var ind=Grid(size+1,size+1);
        // Sample the fixed sun direction and the open sky in the four cardinal
        // directions on the actual height field. Only the terrain consumes this
        // extra data, packed into the otherwise unused UV channel.
        var horizon=new Vector2[(N+1)*(N+1)];
        int[] rings=[2,5,13,29];
        System.Threading.Tasks.Parallel.For(0,N+1,z=>{
            for(int x=0;x<=N;x++){
                float h=route.Ground(x,z);
                float west=0,east=0,north=0,south=0;
                foreach(int d in rings){
                    float q=1/(d*u);
                    west=MathF.Max(west,(route.Ground(Math.Max(0,x-d),z)-h)*q);
                    east=MathF.Max(east,(route.Ground(Math.Min(N,x+d),z)-h)*q);
                    north=MathF.Max(north,(route.Ground(x,Math.Max(0,z-d))-h)*q);
                    south=MathF.Max(south,(route.Ground(x,Math.Min(N,z+d))-h)*q);
                }
                float shelter=MathF.Min(1,(west+east+north+south)*.307f);
                float sun=-2;
                for(int d=2;d<=178;d+=1+(d>>3)){
                    int a=x-(int)(.8134f*d+.5f),b=z-(int)(.58168f*d+.5f);
                    if(a<0||b<0)break;
                    float slope=(route.Ground(a,b)-h-.27f)/(u*d);
                    sun=MathF.Max(sun,slope);
                }
                horizon[z*(N+1)+x]=new Vector2(shelter,Mathf.SmoothStep(.271f,.409f,sun));
            }
        });
        for(int j=0;j<N;j+=size) for(int i=0;i<N;i+=size){
            V[] vs=new V[(size+1)*(size+1)], ns=new V[vs.Length];
            Vector2[] uv=new Vector2[vs.Length];float[] tan=new float[vs.Length*4];
            for(int b=0,k=0;b<=size;b++) for(int a=0;a<=size;a++,k++){
                int x=i+a,z=j+b;
                float dx=(route.Ground(MinI(N,x+1),z)-route.Ground(Math.Max(x-1,0),z))/(2*u);
                float dz=(route.Ground(x,MinI(N,z+1))-route.Ground(x,Math.Max(z-1,0)))/(2*u);
                vs[k]=new((x-N/2)*u,route.Ground(x,z),-(z-N/2)*u);
                ns[k]=new V(-dx,1,dz).Normalized();uv[k]=horizon[z*(N+1)+x];
                var t=new V(1,dx,0).Normalized();
                tan[k*4]=t.X;tan[k*4+1]=t.Y;tan[k*4+3]=-1;
            }
            Place(Surface(vs,ns,uv,ind,mat,tan),shadow:true);
        }
        var lake=Shader("Lake");
        Place(new PlaneMesh{Size=new Vector2(3400,3400),Material=lake},shadow:false);
    }
    static int MinI(int a,int b)=>Math.Min(a,b);
    // Extrude a cross section along the surveyed alignment. Normals come from the section profile.
    void Strip(int start,int count,Material mat,(float side,float y)[] profile,float repeat=1,bool shadows=false,float range=0,bool road=false)
    {
        int width=profile.Length;
        V[] vs=new V[width*(count+1)],ns=new V[vs.Length];
        var uv=new Vector2[vs.Length];
        var tangent=new float[vs.Length*4];
        float[] arc=new float[width];
        for(int i=1;i<width;i++)arc[i]=arc[i-1]+new Vector2(profile[i].side-profile[i-1].side,profile[i].y-profile[i-1].y).Length();
        for(int i=0,k=0;i<=count;i++){
            var p=route.Get(start+i);
            float d=(start+i)*route.Ds;
            for(int j=0;j<width;j++,k++){
                var a=profile[Math.Max(0,j-1)];var b=profile[Math.Min(width-1,j+1)];
                float side=profile[j].side;
                vs[k]=p.At(side,profile[j].y+(road?Pass.Ripple(d,side):0));
                var t=(p.Right*(b.side-a.side)+V.Up*(b.y-a.y+(b.side-a.side)*(p.Bank-.0029f*side))).Normalized();
                ns[k]=t.Cross(p.Forward+V.Up*p.Grade).Normalized();
                uv[k]=road?new(side,d):new(d/repeat,arc[j]/repeat);
                if(!road)t=p.Forward;
                tangent[k*4]=t.X;tangent[k*4+1]=t.Y;tangent[k*4+2]=t.Z;tangent[k*4+3]=road?1:-1;
            }
        }
        Place(Surface(vs,ns,uv,Grid(width,count+1),mat,tangent),default,shadows,range);
    }
    static Basis Axes(Station s)=>new(s.Right,V.Up,-s.Forward);
    readonly List<(int,int)> walls=new(){(168,426),(792,959),(1670,1960),(2630,2770),(3410,3560)};
    bool Wall(float d)=>walls.Exists(p=>d>=p.Item1&&d<=p.Item2);
    void Drains()
    {
        // Cast frames recessed in the gravel lip below the wall. Cluster each
        // group so the slots and heads beyond the next bend cost no draw calls.
        var iron=Material("474742",.526f,.64f);
        var surround=Block(.454f,.016f,.664f,iron);
        var inset=Block(.407f,.005f,.616f,Material("0d0e0e",.95f));
        var slat=Block(.387f,.015f,.019f,iron);
        var spine=Block(.017f,.014f,.604f,iron);
        var plug=new CylinderMesh{TopRadius=.012f,BottomRadius=.012f,Height=.007f,
            RadialSegments=6,Material=Material("827862",.44f,.68f)};
        var lip=new CylinderMesh{TopRadius=.053f,BottomRadius=.053f,Height=.063f,
            RadialSegments=16,Material=iron};
        var drain=new CylinderMesh{TopRadius=.044f,BottomRadius=.044f,Height=.069f,
            RadialSegments=16,Material=Material("12110f",.91f)};
        foreach(var (low,high) in walls){
            for(int d=low+5;d<high;d+=16){
                var s=route.Get(route.Index(d));
                const float offset=4.947f;
                float bank=s.Bank-.0029f*offset-.024f;
                var basis=Axes(s)*new Basis(V.Right,s.Grade)*new Basis(V.Back,bank);
                var at=s.At(offset,Pass.Ripple(d,offset)-.004f);
                Add(surround,basis,at);
                Add(inset,basis,at+basis.Y*.009f);
                for(int j=-6;j<=6;j++)Add(slat,basis,at+basis.Y*.012f+basis.Z*(j*.045f));
                Add(spine,basis,at+basis.Y*.0135f);
                for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)
                    Add(plug,basis,at+basis*new V(a*.209f,.011f,b*.316f));
                var outlet=Axes(s)*new Basis(V.Back,PI*.5f-.09f);
                var mouth=s.At(6.496f,.94f);
                Add(lip,outlet,mouth);
                Add(drain,outlet,mouth);
            }
            Flush(112,false);
        }
    }
    void Tarmac()
    {
        var asphalt=Shader("PassRoad",("height_map","asphalt_04_Displacement.jpg"),("binder","asphalt_04_Diffuse.jpg"),("chip","asphalt_04_nor_gl.jpg"),("aggregate","asphalt_track_Diffuse.jpg"),("stone","asphalt_track_nor_gl.jpg"),("rough","asphalt_track_Rough.jpg"),("gravel","gravel_ground_01_Diffuse.jpg"),("grit","gravel_ground_01_nor_gl.jpg"));
        SurfaceMat=asphalt;
        var steel=Shader("Rail",("grains","asphalt_track_Rough.jpg"));
        steel.SetShaderParameter("spacing",3*route.Ds);
        route.RailSurface=steel;
        var uprights=Material("666b6b",.58f,.56f);
        var beams=new BoxMesh{Size=new V(.12f,1.07f,.14f),Material=uprights};
        var wall=Shader("Masonry",("height_map","rock_wall_08_Displacement.jpg"),("blocks","rock_wall_08_Diffuse.jpg"),("relief","rock_wall_08_nor_gl.jpg"),("leaching","grass_path_2_Diffuse.jpg"));
        var cement=Shader("Coping",("grain","asphalt_04_Diffuse.jpg"),("pores","asphalt_04_nor_gl.jpg"));
        for(int f=0;f<route.N;f+=96){
            int count=Math.Min(route.N-f,96);
            Strip(f,count,asphalt,[(-7.8f,-.43f),(-6.3f,-.04f),(-4.62f,0),(-2,0),(0,0),(2,0),(4.62f,0),(6.3f,-.04f),(7.8f,-.43f)],road:true);
            var posts=new List<Transform3D>();
            foreach(int side in new[]{-1,1}){
                (float,float)[] rail=[(5.96f,.331f),(5.941f,.332f),(5.846f,.358f),(5.822f,.367f),
                    (5.811f,.374f),(5.803f,.386f),(5.799f,.401f),(5.801f,.414f),(5.81f,.425f),
                    (5.871f,.473f),(5.882f,.483f),(5.884f,.493f),(5.882f,.502f),(5.871f,.512f),
                    (5.81f,.56f),(5.801f,.571f),(5.799f,.584f),(5.803f,.599f),(5.811f,.611f),
                    (5.822f,.618f),(5.846f,.627f),(5.941f,.653f),(5.96f,.654f)];
                if(side<0){for(int j=0;j<rail.Length;j++)rail[j].Item1*=-1;Array.Reverse(rail);}
                Strip(f,count,steel,rail,1,true,465);
                for(int j=f;j<f+count;j+=3){
                    var s=route.Get(j);posts.Add(new(Axes(s),s.At(side*5.99f,.12f)));
                }
            }
            Instances(beams,posts,245);
        }
        foreach(var (low,high) in walls){
            int f=route.Index(low),n=route.Index(high)-f;
            Strip(f,n,wall,[(6.35f,-.62f),(6.69f,2.62f)],3.4f,true);
            Strip(f,n,cement,[(6.64f,2.54f),(6.56f,2.56f),(6.552f,2.577f),(6.56f,2.706f),(6.58f,2.73f),(7.14f,2.73f),(7.15f,2.46f)],2,true);
        }
    }
    readonly Dictionary<(Mesh,float),Mesh> fading=new();
    Mesh VergeMaterial(Mesh mesh,float reach){
        if(fading.TryGetValue((mesh,reach),out var ready))return ready;
        var copy=(Mesh)mesh.Duplicate();
        for(int k=0;k<mesh.GetSurfaceCount();k++){
            if(mesh.SurfaceGetMaterial(k) is not BaseMaterial3D source)continue;
            var mat=(BaseMaterial3D)source.Duplicate();
            mat.DistanceFadeMode=BaseMaterial3D.DistanceFadeModeEnum.PixelDither;
            // The larger minimum reverses Godot's default near-camera fade.
            mat.DistanceFadeMinDistance=reach;
            mat.DistanceFadeMaxDistance=reach*.71f;
            copy.SurfaceSetMaterial(k,mat);
        }
        fading[(mesh,reach)]=copy;
        return copy;
    }
    // Source batches follow road station, which can put both hillsides and
    // multiple corners in one draw. Rebatch at load time in world space.
    readonly Dictionary<(Mesh mesh,float reach,bool shadow,int x,int z),List<Transform3D>> thickets=new();
    void FinishThickets(){
        foreach(var (group,items) in thickets){
            var bounds=group.mesh.GetAabb();
            var box=items[0]*bounds;
            for(int k=1;k<items.Count;k++)box=box.Merge(items[k]*bounds);
            // Godot tests the box centre, while the shader tests a trunk origin
            // or a surface point. Keep all instances until the last one fades.
            float radius=0;
            if(group.reach==61||group.reach==41){
                foreach(var tr in items)radius=MathF.Max(radius,tr.Origin.DistanceTo(box.GetCenter()));
            }else radius=box.Size.Length()*.5f;
            DrawBatch(group.mesh,items,group.reach+radius+1.4f,group.shadow,null,0,8);
        }
        thickets.Clear();
    }
    void Instances(Mesh mesh,List<Transform3D> list,float range,bool shadow=true,Color[] tint=null,float begin=0,uint layers=0)
    {
        if(list.Count==0)return;
        bool verge=!shadow&&mesh is ArrayMesh&&range is 62 or 67 or 73 or 79 or 98 or 124;
        if(tint==null&&begin==0&&(verge||range is 61 or 80)){
            float reach=verge?range-7:range==80?61:41;
            if(verge)mesh=VergeMaterial(mesh,reach);
            float cell=verge?(range>=98?28:22):21;
            foreach(var t in list){
                var key=(mesh,reach,shadow,(int)MathF.Floor(t.Origin.X/cell),(int)MathF.Floor(t.Origin.Z/cell));
                if(!thickets.TryGetValue(key,out var bin))thickets[key]=bin=new();
                bin.Add(t);
            }
            return;
        }
        DrawBatch(mesh,list,range,shadow,tint,begin,layers);
    }
    void DrawBatch(Mesh mesh,List<Transform3D> list,float range,bool shadow,Color[] tint,float begin,uint layers)
    {
        var mm=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=mesh,UseCustomData=tint!=null,InstanceCount=list.Count};
        for(int i=0;i<list.Count;i++){
            mm.SetInstanceTransform(i,list[i]);
            if(tint!=null)mm.SetInstanceCustomData(i,tint[i]);
        }
        world.AddChild(new MultiMeshInstance3D{Multimesh=mm,VisibilityRangeBegin=begin,VisibilityRangeEnd=range,Layers=layers!=0?layers:range<=132||range==194||range==201?8u:1u,CastShadow=shadow?Shadow.On:Shadow.Off});
    }
    static List<Mesh> Models(string key)
    {
        var scene=GD.Load<PackedScene>("res://Art/"+key+".glb").Instantiate<Node3D>();
        List<Mesh> result=new();
        foreach(var m in scene.FindChildren("*","MeshInstance3D",true,false)){
            var mesh=((MeshInstance3D)m).Mesh;
            result.Add(mesh);
        }
        scene.Free();return result;
    }
    Mesh Tree(string name,float reach=0)
    {
        int layer=name[^1]-'0'+(name.StartsWith("Fir")?0:name.StartsWith("Scots")?3:name.StartsWith("Spruce")?6:9);
        if(reach==0)reach=layer<6?815:453;
        var mat=Shader("Forest",("needles",name+".png"));
        mat.SetShaderParameter("relief",CanopyMap(layer));
        mat.SetShaderParameter("reach",reach);
        // Trapezoids cut away transparent space. Use the measured envelope to
        // curve the dense roadside crowns, fewer spans on distant slopes.
        var spans=Crown(name);
        int cols=reach>1200?2:3, rows=5;
        int count=rows*cols;
        var v=new V[count];var n=new V[count];var uv=new Vector2[count];
        for(int j=0;j<rows;j++)for(int i=0;i<cols;i++){
            int k=j*cols+i;
            float y=j/(float)(rows-1),f=i/(float)(cols-1)-.5f;
            float row=y*(spans.Length-1);
            float x=f*Mathf.Lerp(spans[(int)row],spans[(int)Ceiling(row)],row-(int)row);
            uv[k]=new(x+.5f,1-y);
            float depth=cols==2?0:Envelope(layer,uv[k])*(1-3.4f*f*f);
            v[k]=new(x*.625f,y,depth);
            n[k]=V.Back;
        }
        return Surface(v,n,uv,Grid(cols,rows),mat);
    }
    void Vegetation()
    {
        ValleyCulling();
        var pines=new[]{Tree("Fir0"),Tree("Fir1"),Tree("Fir2"),Tree("Scots0"),Tree("Scots1"),Tree("Scots2"),Tree("Spruce0"),Tree("Spruce1"),Tree("Spruce2"),Tree("Pinus0"),Tree("Pinus1"),Tree("Pinus2")};
        var shrubs=Models("shrub_02");var rocks=Models("rock_face_01");
        var grasses=Models("grass_medium_01");
        var grass=grasses[0];
        foreach(var m in grasses)if(m.GetFaces().Length<grass.GetFaces().Length)grass=m;
        var shrub=shrubs[0];
        GD.Print("Plant triangles ",grass.GetFaces().Length/3," ",shrub.GetFaces().Length/3);
        for(int j=0;j<route.N;j+=48){
            var rock=new List<Transform3D>();var scrub=new List<Transform3D>();var verge=new List<Transform3D>();
            for(int i=j;i<Math.Min(j+48,route.N);i++){
                var s=route.Get(i);
                float d=i*route.Ds;
                for(int side=-1;side<=1;side+=2){
                    for(int g=0;g<4;g++){
                        float u=R(5.13f,7.28f);
                        float size=R(.54f,2.8f)*(u<5.65f?.53f:1);
                        V v=s.At(side*u,-.025f-Max(0,u-6.3f)*.29f)+s.Forward*R(-.47f,.47f);
                        verge.Add(new(Basis.FromScale(new V(size,size*R(.65f,1.3f),size)).Rotated(V.Up,R(0,6.28f)),v));
                    }
                    if(R(0,1)<.42f){
                        float u=R(7.38f,14.5f),size=R(.46f,1.38f);
                        var p=s.At(side*u);
                        p.Y=route.Height(p.X,-p.Z)-.185f;
                        RootShade(p,size*.91f,.52f);
                        scrub.Add(new(Basis.FromScale(V.One*size).Rotated(V.Up,R(0,6.28f)),p));
                    }
                }
                if(i%4==0 && (Wall(d)|| d>1130&&d<1360 || d>2110&&d<2250 || d>2970&&d<3120)){
                    float u=R(10,14.5f);
                    V p=s.At(u);
                    p.Y=route.Height(p.X,-p.Z)-1.26f;
                    var axis=Axes(s).Rotated(V.Up,-PI/2+R(-.23f,.23f));
                    RootShade(p,3.18f,.72f);
                    rock.Add(new(axis*Basis.FromScale(new V(R(1.7f,3.2f),R(1.7f,3.9f),R(.89f,1.5f))),p));
                }
            }
            Instances(grass,verge,67,false);Instances(shrub,scrub,98,false);
            Instances(rocks[0],rock,412);
        }
        // Distance grid gives continuous forest clearings across switchbacks.
        const int edge=768, scale=3, W=edge*2/scale;
        var gap=new float[W*W];Array.Fill(gap,120);
        foreach(var p in route.Road){
            int x=(int)(p.X+edge)/scale,z=(int)(p.Z+edge)/scale;
            for(int k=z-10;k<=z+10;k++) for(int i=x-10;i<=x+10;i++){
                float dx=i*scale-edge-p.X,dz=k*scale-edge-p.Z;
                gap[k*W+i]=Min(gap[k*W+i],Sqrt(dx*dx+dz*dz));
            }
        }
        const int width=2304;
        var canopy=new byte[width*width];
        for(int b=0;b<W;b+=32)for(int a=0;a<W;a+=32){
            var trees=new List<Transform3D>[] {new(),new(),new()};
            var tint=new List<Color>[] {new(),new(),new()};
            int type=rand.Next(3);
            for(int k=0;k<437;k++){
                float x=(a+R(.1f,31.8f))*scale-edge,z=(b+R(.1f,31.8f))*scale-edge;
                float d=gap[(int)((z+edge)/scale)*W+(int)((x+edge)/scale)];
                if(d<17.5f)continue;
                float h=route.Height(x,z);
                if(h<2)continue;
                float patch=Sin(x*.064f+Cos(z*.035f)*2)+Sin(z*.038f-x*.031f)+.55f*Sin(z*.092f+x*.09f);
                if(x < -332 && z<250 && z>-385 && (z<-286||z>-178) && z<175)continue;
                if(patch<-.38f && d<50 || patch<-.75f || x<-480 && z>240 && x>-630)continue;
                int band=k%5<2?0:k%5<4?1:2;
                float size=band==0?R(10.6f,23.8f):band==1?R(13,27):R(4.4f,13.6f);
                float w=size*R(.83f,1.33f);
                float l=R(.84f,1.68f)*(band==0?1.52f:1);
                var axis=Basis.FromScale(new V(w,size,w)).Rotated(V.Up,R(0,6.28f));
                trees[band].Add(new(axis,new V(x,h-Min(1.12f,.08f*size),-z)));
                tint[band].Add(new Color(l*1.15f,l*1.20f,l*1.38f));
                CrownShade(canopy,width,x,-z,Min(w*.23f,6.4f));
            }
            ReflectStand(trees[0],type);
            ReflectStand(trees[1],3+(type+a/32)%3);
            ReflectStand(trees[2],6+(type+a/32+b/32)%6);
            Instances(pines[type],trees[0],890,true,tint[0].ToArray());
            Instances(pines[3+(type+a/32)%3],trees[1],890,true,tint[1].ToArray());
            Instances(pines[6+(type+a/32+b/32)%6],trees[2],528,true,tint[2].ToArray());
        }
        UpperForest(canopy,width);
        using var ao=Image.CreateFromData(width,width,false,Image.Format.R8,canopy);
        ao.GenerateMipmaps();
        var shade=ImageTexture.CreateFromImage(ao);
        land.SetShaderParameter("shade",shade);
        PeaksMat.SetShaderParameter("shade",shade);
    }
    void Markers()
    {
        var white=Material("e2ded3",.74f);white.MetallicSpecular=.19f;var black=Material("111318",.91f);black.MetallicSpecular=.095f;var orange=Material("ff5e1c");
        var pole=new BoxMesh{Size=new(.095f,1.31f,.12f),Material=white};
        var cap=new BoxMesh{Size=new(.102f,.245f,.13f),Material=black};
        var eye=new BoxMesh{Size=new(.058f,.106f,.139f),Material=orange};
        var chevron=new BoxMesh{Size=new(.56f,.151f,.041f),Material=white};
        var backing=new BoxMesh{Size=new(.86f,.92f,.065f),Material=black};
        for(int j=0;j<route.N;j+=192){
            List<Transform3D> poles=new(),caps=new(),eyes=new(),boards=new(),arrows=new();
            for(int i=j;i<Math.Min(j+192,route.N);i+=16){
                var s=route.Get(i);
                var axis=Axes(s);
                foreach(int side in new[]{-1,1}){
                    poles.Add(new(axis,s.At(side*6.13f,.517f)));caps.Add(new(axis,s.At(side*6.13f,1)));
                    eyes.Add(new(axis,s.At(side*6.13f,1)));
                }
                if(Abs(s.K)>.009f){
                    int side=Sign(s.K);
                    V center=s.At(-side*6.12f,1.43f);
                    axis=axis.Rotated(V.Up,side*.32f);
                    boards.Add(new(axis,center));
                    for(int sign=-1;sign<=1;sign+=2)
                        arrows.Add(new(axis*new Basis(V.Back,-sign*side*.66f),center+axis*new V(0,.15f*sign,.046f)));
                }
            }
            Instances(pole,poles,305);Instances(cap,caps,300,false);Instances(eye,eyes,283,false);
            Instances(backing,boards,380);Instances(chevron,arrows,369,false);
        }
    }
}
