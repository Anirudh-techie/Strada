using Godot;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using static System.MathF;
using V=Godot.Vector3;
using Cell=Godot.Vector4;

// Static scene for reflected rays. XZ grid, each cell carries the road segments
// crossing it, followed by the trees whose crown could overlap it in any view.
// The primary view still uses the full geometry. Only secondary rays see these.
public sealed partial class Scenery
{
    const int binCount=256;
    const float binWidth=8;
    readonly List<(Cell a,Cell b)>[] visibility=new List<(Cell,Cell)>[binCount*binCount];
    static int Tile(float v)=>Math.Clamp((int)Floor(v/binWidth)+binCount/2,0,binCount-1);
    void AddReflector(Cell data,Cell shape,float x0,float z0,float x1,float z1){
        for(int j=Tile(z0);j<=Tile(z1);j++)for(int i=Tile(x0);i<=Tile(x1);i++){
            var cell=visibility[i+binCount*j]??=new();
            cell.Add((data,shape));
        }
    }
    public void ReflectStand(List<Transform3D> set,int species){
        foreach(var t in set){
            var p=t.Origin;
            float w=t.Basis.X.Length(),h=t.Basis.Y.Length();
            float r=.33f*w;
            int id=t.Basis.X.X<0?-species-1:species+1;
            AddReflector(new(p.X,p.Y,p.Z,h),new(w,id,0,0),p.X-r,p.Z-r,p.X+r,p.Z+r);
        }
    }
    // The sun is fixed on this pass. Trace the crown silhouettes towards
    // the sun at build time, then pack four transmission values per chord.
    // Shared end points give continuous shade on the reflected rail.
    float RailSun(V p){
        float transmission=1;
        const float dx=-.8134155f,dz=.5816831f,slope=.335833f;
        for(float t=0;t<88&&transmission>.04f;t+=4){
            float x=p.X+t*dx,z=p.Z+t*dz;
            if(t>4&&route.Height(x,-z)>p.Y+.72f+t*slope)return .01f;
            var items=visibility[Tile(x)+binCount*Tile(z)];
            if(items==null)continue;
            foreach(var e in items){
                if(e.a.W<=0)continue;
                float u=e.a.X-p.X,v=e.a.Z-p.Z;
                float along=dx*u+dz*v;
                if(along<t||along>=t+4)continue;
                float rel=(p.Y+.5f+along*slope-e.a.Y)/e.a.W;
                if(rel<0||rel>1)continue;
                float w=e.b.X*(.082f+.175f*Mathf.SmoothStep(.04f,.38f,rel))*(1-.80f*Mathf.SmoothStep(.48f,1,rel));
                float distance=Abs(u*dz-v*dx);
                float edge=1-Mathf.SmoothStep(.42f*w,w+.21f,distance);
                transmission*=1-edge*(.23f+.64f*Mathf.SmoothStep(.12f,.5f,rel));
            }
        }
        return transmission;
    }
    byte[] roadLight;
    public float InteriorSun(V p,float d){
        int j=route.Index(d);
        var r=route.Get(j);
        int offset=Math.Clamp((int)(24+2*r.Side(p.X,-p.Z)),1,46);
        float Read(int station){
            int k=route.Wrap(station)*48+offset;
            return (roadLight[k-1]+roadLight[k]*2+roadLight[k+1])/1020f;
        }
        float along=Math.Clamp(r.Along(p.X,-p.Z)/route.Ds,-1,1);
        return Mathf.Lerp(Read(j),Read(j+Math.Sign(along)),Abs(along));
    }
    ImageTexture BakeRoadLight(){
        const int across=48;
        var mask=new byte[route.N*across];
        // This field is also used by the rear cameras. Half-metre samples
        // across each station share sun occluders with the guardrail.
        System.Threading.Tasks.Parallel.For(0,route.N,j=>{
            var station=route.Get(j);
            for(int i=0;i<across;i++){
                var p=station.At((i+.5f)*.5f-12,-.44f);
                mask[j*across+i]=(byte)Round(RailSun(p)*255);
            }
        });
        roadLight=mask;
        using var image=Image.CreateFromData(across,route.N,false,Image.Format.R8,mask);
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }
    static ImageTexture Floats(int width,int height,ReadOnlySpan<Cell> data){
        using var img=Image.CreateFromData(width,height,false,Image.Format.Rgbaf,MemoryMarshal.AsBytes(data).ToArray());
        return ImageTexture.CreateFromImage(img);
    }
    Action<ShaderMaterial> bindScene;
    public void BindSpecularScene(params ShaderMaterial[] materials){
        if(bindScene!=null){foreach(var material in materials)bindScene(material);return;}
        // 2.85 m chords. Interpolate height between endpoints to follow the
        // cambers. A negative height code distinguishes rail, wall and kerb.
        void Segment(int j,int k,float x,float kind){
            var a=route.Get(j).At(x); var b=route.Get(k).At(x);
            int shade=0;
            if(kind==1)for(int n=0;n<4;n++)
                shade|=(int)Round(63*RailSun(a.Lerp(b,n/3f)))<<(6*n);
            AddReflector(new(a.X,a.Y,a.Z,-kind),new(b.X,b.Y,b.Z,kind==1?shade:j*route.Ds),
                Min(a.X,b.X)-.03f,Min(a.Z,b.Z)-.03f,Max(a.X,b.X)+.03f,Max(a.Z,b.Z)+.03f);
        }
        for(int j=0;j<route.N;j+=3){
            int end=Math.Min(route.N,j+3);
            Segment(j,end,-5.84f,1);Segment(j,end,5.84f,1);
            if(Wall((j+1)*route.Ds))Segment(j,end,6.54f,2);
        }
        var illumination=BakeRoadLight();
        SurfaceMat.SetShaderParameter("lane_sun",illumination);
        SurfaceMat.SetShaderParameter("lane_length",route.Length);
        var index=new Cell[visibility.Length];
        var data=new List<Cell>();
        int largest=0;
        for(int i=0;i<index.Length;i++){
            var cell=visibility[i];
            if(cell==null)continue;
            int start=data.Count;
            float high=-2000f,low=2000f;
            foreach(var elem in cell){
                data.Add(elem.a);data.Add(elem.b);
                high=Max(high,elem.a.Y+Max(3.2f,elem.a.W));
                low=Min(low,elem.a.Y-1.1f);
            }
            index[i]=new(start,cell.Count,low,high);
            largest=Math.Max(largest,cell.Count);
            visibility[i]=null;
        }
        if(data.Count>=1<<24||largest>128)throw new InvalidOperationException("Specular grid overflow");
        GD.Print("Reflection cells ",data.Count/2," entries, max ",largest);
        const int line=2048;
        while(data.Count%line!=0)data.Add(default);
        var grid=Floats(binCount,binCount,index);
        var primitives=Floats(line,data.Count/line,CollectionsMarshal.AsSpan(data));
        using var field=Image.CreateFromData(route.Grid+1,route.Grid+1,false,Image.Format.Rf,
            MemoryMarshal.AsBytes(route.Heights.AsSpan()).ToArray());
        var height=ImageTexture.CreateFromImage(field);
        var images=new Godot.Collections.Array<Image>();
        foreach(string family in new[]{"Fir","Scots","Spruce","Pinus"})for(int i=0;i<3;i++){
            using var source=Map(family+i+".png").GetImage();
            // One shared secondary texture array, at a quarter of base height.
            var payload=source.GetData();
            var im=Image.CreateFromData(source.GetWidth()/4,source.GetHeight()/4,false,source.GetFormat(),
                payload[(int)source.GetMipmapOffset(2)..(int)source.GetMipmapOffset(3)]);
            if(im.IsCompressed()&&im.Decompress()!=Error.Ok)throw new InvalidOperationException("Crown decode");
            im.Convert(Image.Format.Rgba8);
            if(im.GetHeight()!=512)im.Resize(320,512,Image.Interpolation.Bilinear);
            im.GenerateMipmaps();
            images.Add(im);
        }
        var foliage=new Texture2DArray();
        if(foliage.CreateFromImages(images)!=Error.Ok)throw new InvalidOperationException("Crown array");
        foreach(var bits in images)bits.Dispose();
        bool trace=!Array.Exists(OS.GetCmdlineUserArgs(),arg=>arg=="--sky-only");
        bindScene=material=>{
            material.SetShaderParameter("ray_alps",Map("Alpi.hdr"));
            material.SetShaderParameter("ray_clouds",Map("kloofendal_38d_partly_cloudy_puresky.hdr"));
            material.SetShaderParameter("ray_grey",Map("kloofendal_overcast_puresky.hdr"));
            material.SetShaderParameter("ray_index",grid);
            material.SetShaderParameter("ray_data",primitives);
            material.SetShaderParameter("ray_terrain",height);
            material.SetShaderParameter("ray_cliff",Map("rock_face_03_Diffuse.jpg"));
            material.SetShaderParameter("ray_humus",Map("forest_ground_05_Diffuse.jpg"));
            material.SetShaderParameter("ray_wall",Map("rock_wall_08_Diffuse.jpg"));
            material.SetShaderParameter("ray_step",route.Unit);
            material.SetShaderParameter("ray_forest",foliage);
            material.SetShaderParameter("ray_on",trace);
            material.SetShaderParameter("ray_lane",illumination);
            material.SetShaderParameter("ray_length",route.Length);
            material.SetShaderParameter("ray_stone",Map("asphalt_track_Diffuse.jpg"));
        };
        foreach(var material in materials)bindScene(material);
    }
}
