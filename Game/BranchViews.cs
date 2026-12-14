using Godot;
using System;
using V=Godot.Vector3;

// Multi-angle capture of the exact meshes from Conifers.bin. Near and far
// instances share a transform including the trunk tilt and sapling proportions.
public sealed partial class Scenery
{
    Mesh[] MatchedTrees((Mesh wood,Mesh leaves,float height)[] models){
        var raw=FileAccess.GetFileAsBytes("res://Art/CrownViews.bin");
        int width=BitConverter.ToInt32(raw,0),height=BitConverter.ToInt32(raw,4),n=BitConverter.ToInt32(raw,8);
        int bytes=width*height*4;
        if(n!=16||raw.Length!=12+models.Length*n*2*bytes)throw new InvalidOperationException("Crown view data");
        Texture2DArray Library(int channel){
            var images=new Godot.Collections.Array<Image>();
            for(int i=0;i<models.Length*n;i++){
                var im=Image.CreateFromData(width,height,false,Image.Format.Rgba8,raw.AsSpan(12+(2*i+channel)*bytes,bytes).ToArray());
                im.GenerateMipmaps();images.Add(im);
            }
            var tex=new Texture2DArray();
            if(tex.CreateFromImages(images)!=Error.Ok)throw new InvalidOperationException("Crown view import");
            foreach(var im in images)im.Dispose();
            return tex;
        }
        var colour=Library(0);var relief=Library(1);
        var all=new Mesh[models.Length];
        for(int i=0;i<all.Length;i++){
            var mat=Shader("BranchViews");
            mat.SetShaderParameter("albedo_views",colour);
            mat.SetShaderParameter("normal_views",relief);
            mat.SetShaderParameter("base_slice",i*n);
            mat.SetShaderParameter("native_height",models[i].height);
            // Hull all sixteen views one scanline at a time. Conservative shared
            // endpoints cover the entire adjacent bands, so triangles never cut
            // off tips in the transition or the shadow pass.
            const int w=2,h=15;
            var radius=new float[h];
            for(int row=0;row<height;row++){
                int left=width,right=-1;
                for(int a=0;a<n;a++){
                    int offset=15+2*(i*n+a)*bytes+row*width*4;
                    for(int x=0;x<width;x++)if(raw[offset+x*4]>5){left=Math.Min(left,x);break;}
                    for(int x=width-1;x>=0;x--)if(raw[offset+x*4]>5){right=Math.Max(right,x);break;}
                }
                if(right<left)continue;
                float p=1f-(row+.5f)/height;
                float widthUV=Math.Max(width/2-left,right+1-width/2)/(float)width;
                // Two reprojections: up to .038 vertical shift, 22.5 degrees
                // of foreshortening, .063 depth per height and .0019 wind.
                for(int j=0;j<h;j++)if(Math.Abs(j/(float)(h-1)-p)<1f/(h-1)+.049f){
                    float apron=p<.08f?.023f:.054f;
                    radius[j]=Math.Max(radius[j],Math.Min(.5f,widthUV*1.137f+apron));
                }
            }
            V[] v=new V[w*h],ns=new V[w*h];Vector2[] uv=new Vector2[w*h];
            for(int j=0;j<h;j++)for(int k=0;k<w;k++){
                int id=k+w*j;
                float y=j/(float)(h-1);
                float x=k==0?-radius[j]:radius[j];
                uv[id]=new(x+.5f,1-y);
                v[id]=new V(x*.78f,1.05f*y-.025f,0)*models[i].height;
                ns[id]=V.Back;
            }
            all[i]=Surface(v,ns,uv,Grid(w,h),mat);
            // Include the rotations performed by the vertex shader in culling.
            float s=models[i].height;
            ((ArrayMesh)all[i]).CustomAabb=new Aabb(new V(-.405f,-.05f,-.405f)*s,new V(.81f,1.1f,.81f)*s);
        }
        GD.Print("Matched tree views ",models.Length*n," at ",width,"x",height);
        return all;
    }
}
