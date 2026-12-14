using Godot;
using System;
using static System.MathF;
using V=Godot.Vector3;

// Ground cover follows the cut, exposed rock and the sheltered face of the pass.
public sealed partial class Scenery
{
    void ForestFloor()
    {
        var outcrops=Models("rock_face_02")[0];
        var lichen=Models("rock_moss_set_02");
        var fescue=Models("grass_medium_02");
        var moss=Models("rock_moss_set_01");
        var young=Models("fir_sapling");
        var flowers=Models("flower_heliophila");
        var stones=Models("namaqualand_stones_01");
        var brush=Models("shrub_01")[0];
        var stems=Models("grass_medium_01")[0];
        for(int j=0;j<route.N;j+=44){
            for(int i=j;i<Math.Min(j+44,route.N);i++){
                var s=route.Get(i);
                float d=i*route.Ds;
                foreach(int side in new[]{-1,1}){
                    bool retainingWall=side>0&&Wall(d);
                    float density=.5f+.25f*Sin(.056f*d+side)+.26f*Cos(.171f*d+side*1.82f);
                    bool lakeview=d<523&&side<0;
                    for(int k=0;k<2;k++){
                        float u=R(8.2f,36);
                        if(lakeview&&u>13)continue;
                        if(retainingWall&&u<12)continue;
                        var p=s.At(u*side)+s.Forward*R(-1.2f,1.2f);
                        p.Y=route.Height(p.X,-p.Z);
                        if(p.Y<1.6f)continue;
                        float slope=route.Height(p.X+1,-p.Z)-route.Height(p.X-1,-p.Z);
                        var turn=new Basis(V.Up,R(0,Tau));
                        if(R(0,1)<.16f+.12f*density+Min(.39f,Abs(slope)*.15f)){
                            float size=R(.25f,1.06f)*(u>13?1.6f:1);
                            RootShade(p,1.22f*size,.78f);
                            Add(moss[((j/44)+k)%moss.Count],turn*Basis.FromScale(new V(size,size*R(.62f,1.25f),size)),p-V.Up*.24f*size);
                        }else if(R(0,1)<.075f+density*.245f&&!lakeview){
                            float size=R(.91f,3.32f);
                            RootShade(p,.81f*size,.57f);
                            Add(young[(j/44)%young.Count],turn*Basis.FromScale(V.One*size),p-V.Up*.088f*size);
                        }else if(R(0,1)<.32f){
                            float size=R(.82f,1.62f);
                            // The source scan is a 2.58 m long row, oriented along local X.
                            var along=Axes(s)*new Basis(V.Up,PI*.5f+R(-.064f,.064f))*Basis.FromScale(new V(size,size,size));
                            RootShade(p,1.45f*size,.51f);
                            Add(brush,along,p+along.X*1.16f-V.Up*.044f*size);
                        }
                    }
                }
            }
            Flush(124,false);
            for(int i=j;i<Math.Min(j+44,route.N);i++){
                var s=route.Get(i);
                float d=i*route.Ds;
                foreach(int side in new[]{-1,1}){
                    float patch=Sin(d*.114f+side*3.81f)+.43f*Sin(d*.295f-side);
                    for(int k=0;k<5;k++){
                        float u=R(4.62f,5.77f);
                        var p=s.At(u*side,-.005f-(u-4.62f)*.022f)+s.Forward*R(-.43f,.43f);
                        var m=stones[(j/44+k%2)%stones.Count];
                        float a=R(.16f,.74f);
                        if(k<3)Add(m,Axes(s)*Basis.FromScale(V.One*a),p-Axes(s)*m.GetAabb().GetCenter()*a+V.Up*.009f);
                        if(side>0&&Wall(d)||patch<.11f)continue;
                        u=R(6.34f,13.5f);
                        var foot=s.At(u*side)+s.Forward*R(-.44f,.44f);
                        foot.Y=route.Height(foot.X,-foot.Z)-.068f;
                        var yaw=new Basis(V.Up,R(0,Tau));
                        if(k==0&&patch>.73f)
                            Add(flowers[2],yaw*Basis.FromScale(V.One*R(1.06f,1.84f)),foot+V.Up*.049f);
                        else Add(stems,yaw*Basis.FromScale(new V(1.53f,R(.68f,1.38f),1.46f)),foot);
                    }
                }
            }
            Flush(62,false);
            for(int i=j;i<Math.Min(j+44,route.N);i++){
                var s=route.Get(i);
                float d=i*route.Ds;
                for(int side=-1;side<=1;side+=2){
                    if(side<0&&d<523)continue;
                    float edge=side>0&&Wall(d)?9.75f:6.4f;
                    float slope=Sin(.031f*d+side*1.74f)+.46f*Sin(.18f*d);
                    if((i%5)==0&&slope>-.67f){
                        float offset=R(edge+6,36);
                        var p=s.At(offset*side);
                        float h=route.Height(p.X,-p.Z);
                        var inner=s.At((offset-3)*side);
                        if(h>4&&h-route.Height(inner.X,-inner.Z)>1.01f){
                            float scale=R(.84f,2.76f);
                            var axis=Axes(s).Rotated(V.Up,-side*PI*.5f+R(-.46f,.46f))*Basis.FromScale(new V(scale,scale*R(.74f,1.53f),scale));
                            RootShade(p,2.7f*scale,.93f);
                            Add(outcrops,axis,new V(p.X,h-scale*1.2f,p.Z)-axis.X*(-.89f));
                            for(int k=0;k<4;k++){
                                var stone=s.At((offset-R(2.1f,5.3f))*side)+s.Forward*R(-3.5f,3.5f);
                                float a=R(.42f,2.52f);
                                stone.Y=route.Height(stone.X,-stone.Z)-a*.22f;
                                RootShade(stone,1.04f*a,.82f);
                                Add(lichen[(j/44+k%2)%lichen.Count],new Basis(V.Up,R(0,Tau))*Basis.FromScale(V.One*a),stone);
                            }
                        }
                    }
                }
            }
            Flush(234);
            for(int i=j;i<Math.Min(j+44,route.N);i++){
                var s=route.Get(i);
                float d=i*route.Ds;
                for(int side=-1;side<=1;side+=2){
                    if(side>0&&Wall(d))continue;
                    for(int region=0;region<5;region++){
                        float edge=region==0?R(5.34f,6.2f):R(6.3f,side<0&&d<523?8.6f:25f);
                        float group=R(.82f,2.2f)+.42f*Sin(.142f*d-.91f*edge);
                        for(int k=0;k<6;k++){
                            float u=edge+R(-.46f,.46f);
                            var p=s.At(side*u)+s.Forward*R(-.91f,.91f);
                            p.Y=u<6.3f?s.At(side*u,-.053f).Y:route.Height(p.X,-p.Z)-.036f;
                            if(p.Y<.36f)continue;
                            float a=R(.53f,1.14f)*group*(u<6.3f?.67f:1);
                            Add(fescue[(region%2+j/44)%fescue.Count],new Basis(V.Up,R(0,Tau))*Basis.FromScale(new V(a*1.24f,a,a*1.21f)),p);
                        }
                    }
                }
            }
            Flush(73,false);
        }
    }
}
