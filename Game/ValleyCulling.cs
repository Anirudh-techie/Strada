using System;
using Godot;
using V=Godot.Vector3;

public sealed partial class Scenery
{
    void ValleyCulling()
    {
        if(Array.Exists(OS.GetCmdlineUserArgs(),arg=>arg=="--no-terrain-cull"))return;
        // Match the terrain diagonal at both resolutions. Every small triangle
        // falls within one coarse triangle, so its highest interpolation error
        // occurs at a vertex. Lower the four corners by the largest error in
        // any adjacent cell. The hull always sits under the visible terrain.
        const int step=8;
        int count=route.Grid/step+1;
        var points=new V[count*count];
        var drop=new float[points.Length];
        for(int j=0;j<count;j++)for(int i=0;i<count;i++){
            int x=i*step,z=j*step;
            points[j*count+i]=new((x-route.Grid/2)*route.Unit,route.Ground(x,z),-(z-route.Grid/2)*route.Unit);
        }
        for(int j=0;j<count-1;j++)for(int i=0;i<count-1;i++){
            int k=j*count+i;
            float a=points[k].Y,b=points[k+1].Y,c=points[k+count].Y,d=points[k+count+1].Y;
            float error=0;
            for(int z=0;z<=step;z++)for(int x=0;x<=step;x++){
                float h=x+z<=step?a*(step-x-z)+b*x+c*z:d*(x+z-step)+b*(step-z)+c*(step-x);
                error=Math.Max(error,h/step-route.Ground(i*step+x,j*step+z));
            }
            drop[k]=Math.Max(drop[k],error);
            drop[k+1]=Math.Max(drop[k+1],error);
            drop[k+count]=Math.Max(drop[k+count],error);
            drop[k+count+1]=Math.Max(drop[k+count+1],error);
        }
        for(int i=0;i<points.Length;i++)points[i].Y-=drop[i]+.32f;
        var mesh=new ArrayOccluder3D();
        mesh.SetArrays(points,Grid(count,count));
        world.AddChild(new OccluderInstance3D{Occluder=mesh});
        RenderingServer.ViewportSetUseOcclusionCulling(world.GetViewport().GetViewportRid(),true);
        GD.Print("Valley occlusion ",(count-1)*(count-1)*2," triangles");
    }
}
