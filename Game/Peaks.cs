using Godot;
using System;
using System.Runtime.InteropServices;
using V=Godot.Vector3;

public sealed partial class Scenery
{
    public ShaderMaterial PeaksMat;
    void Peaks()
    {
        PeaksMat=Shader("Ridges",("forest","aerial_grass_rock_Diffuse.jpg"),("talus","aerial_rocks_02_Diffuse.jpg"),("rock","rock_face_03_Diffuse.jpg"));
        var raw=FileAccess.GetFileAsBytes("res://Art/Peaks.bin");
        int w=BitConverter.ToInt32(raw);
        var data=MemoryMarshal.Cast<byte,float>(raw.AsSpan(4));
        const int cells=48;
        var idx=Grid(cells+1,cells+1);
        for(int iz=0;iz<w-1;iz+=cells)for(int ix=0;ix<w-1;ix+=cells){
            if(ix>=480&&ix<672&&iz>=480&&iz<672)continue;
            int count=(cells+1)*(cells+1);
            V[] p=new V[count],n=new V[count];
            var uv=new Vector2[count];
            for(int j=0,k=0;j<=cells;j++)for(int i=0;i<=cells;i++,k++){
                int a=((iz+j)*w+(ix+i))*8;
                p[k]=new V(data[a],data[a+1],data[a+2]);
                n[k]=new V(data[a+3],data[a+4],data[a+5]);
                uv[k]=new Vector2(data[a+6],data[a+7]);
            }
            Place(Surface(p,n,uv,idx,PeaksMat),shadow:false).Layers=8;
        }
    }
}
