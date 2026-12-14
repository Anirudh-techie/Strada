using Godot;
using System;
using System.Collections.Generic;
using V=Godot.Vector3;

public sealed partial class Scenery
{
    // Keep only one mip pyramid per source tree across all ranges and cameras.
    const int plateWidth=320,plateHeight=512,plateBytes=plateWidth*plateHeight*4;
    byte[] plates;
    readonly ImageTexture[] reliefMaps=new ImageTexture[12];
    ImageTexture CanopyMap(int layer)
    {
        if(reliefMaps[layer]!=null)return reliefMaps[layer];
        plates??=FileAccess.GetFileAsBytes("res://Art/CrownRelief.bin");
        if(plates.Length!=plateBytes*12)throw new InvalidOperationException("Bad crown relief atlas");
        var bytes=plates.AsSpan(plateBytes*layer,plateBytes).ToArray();
        using var img=Image.CreateFromData(plateWidth,plateHeight,false,Image.Format.Rgba8,bytes);
        img.GenerateMipmaps();
        return reliefMaps[layer]=ImageTexture.CreateFromImage(img);
    }
    float Envelope(int layer,Vector2 uv)
    {
        int u=Math.Clamp((int)(uv.X*plateWidth),6,plateWidth-7);
        int v=Math.Clamp((int)(uv.Y*plateHeight),6,plateHeight-7);
        float sum=0;
        for(int j=-6;j<=6;j+=6)for(int i=-6;i<=6;i+=6)
            sum+=plates[layer*plateBytes+4*((j+v)*plateWidth+u+i)+2];
        // Keep a shallow shell at the silhouette. Extreme depth excursions can
        // cause folded triangles when looking up from the bottom of the slope.
        return Math.Clamp((sum/(9*255)-.5f)/1.47f,-.027f,.151f);
    }
    // Same metre grid across the close slope and the DEM. Extending past the
    // valley prevents clamp-to-edge from projecting bark across the lake shore.
    static void CrownShade(byte[] canopy,int width,float x,float z,float r)
    {
        float cx=x+width*.5f,cz=z+width*.5f,rr=r*r;
        for(int j=Math.Max(0,(int)(cz-r));j<=Math.Min(width-1,(int)(cz+r));j++)
        for(int i=Math.Max(0,(int)(cx-r));i<=Math.Min(width-1,(int)(cx+r));i++){
            float dx=i+.5f-cx,dz=j+.5f-cz;
            float a=Math.Max(0,1-(dx*dx+dz*dz)/rr);
            canopy[j*width+i]=(byte)Math.Min(255,canopy[j*width+i]+a*a*214);
        }
    }
    void UpperForest(byte[] canopy,int width)
    {
        // Beyond individual silhouettes use the one-metre overhead bake.
        using var high=Image.CreateFromData(1024,1024,false,Image.Format.Rg8,
            FileAccess.GetFileAsBytes("res://Art/HighForest.bin"));
        high.GenerateMipmaps();
        PeaksMat.SetShaderParameter("crowns",ImageTexture.CreateFromImage(high));
        string[] ids=["Fir0","Fir1","Fir2","Scots0","Scots1","Scots2"];
        var meshes=Array.ConvertAll(ids,id=>Tree(id,1620));
        var raw=FileAccess.GetFileAsBytes("res://Art/Groves.bin");
        int at=0,total=0;
        float Next(){float f=BitConverter.ToSingle(raw,at);at+=4;return f;}
        while(at<raw.Length){
            int kind=BitConverter.ToInt32(raw,at),count=BitConverter.ToInt32(raw,at+4);
            at+=8;
            var batch=new List<Transform3D>(count);
            var tint=new Color[count];
            for(int i=0;i<count;i++){
                var foot=new V(Next(),Next(),Next());
                float h=Next(),w=h*Next(),l=Next();
                batch.Add(new(Basis.FromScale(new V(w,h,w)),foot));
                CrownShade(canopy,width,foot.X,foot.Z,Math.Min(7.1f,Math.Abs(w)*.26f));
                tint[i]=new Color(l*1.09f,l*1.25f,l*1.34f);
            }
            // Only the main camera sees this far. No shadow pass or probe draws.
            Instances(meshes[kind],batch,1840,false,tint,0,8);
            total+=count;
        }
        GD.Print("Upper forest ",total);
    }
}
