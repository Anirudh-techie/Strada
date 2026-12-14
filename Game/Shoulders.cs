using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using V=Godot.Vector3;

public sealed partial class Scenery
{
    void Shoulders()
    {
        // Compact opaque clusters avoid alpha-sorted layers at grazing angles.
        const int blades=73;
        V[] v=new V[blades*5],n=new V[v.Length];
        Vector2[] uv=new Vector2[v.Length];int[] idx=new int[blades*9];
        for(int i=0;i<blades;i++){
            float a=R(0,Tau);
            V d=new(Sin(a),0,Cos(a));
            V w=new V(d.Z,0,-d.X)*R(.003f,.011f),p=d*R(.008f,.355f);
            V tip=p+d*R(.043f,.198f)+V.Up*R(.106f,.333f);
            V mid=(p+tip)*.5f+V.Up*R(.016f,.046f);
            int k=i*5;
            v[k]=p-w;v[k+1]=p+w;v[k+2]=mid-w*.68f;v[k+3]=mid+w*.68f;v[k+4]=tip;
            for(int j=0;j<5;j++){n[k+j]=V.Up;uv[k+j]=new Vector2(j%2,j/2*.5f);}
            new int[]{k,k+1,k+2,k+1,k+3,k+2,k+2,k+3,k+4}.CopyTo(idx,9*i);
        }
        var meadow=Surface(v,n,uv,idx,Shader("Sedge"));
        for(int f=0;f<route.N;f+=40){
            List<Transform3D> tufts=new();List<Color> tints=new();
            for(int i=f;i<Math.Min(route.N,f+40);i++){
                var p=route.Get(i);
                for(int side=-1;side<=1;side+=2){
                    float patch=.62f+.24f*Sin(.135f*i+side)+.16f*Cos(.58f*i-side);
                    for(int k=0;k<11;k++){
                        if(R(0,.83f)>patch)continue;
                        float dist=R(5.3f,7.62f);
                        if(Wall(i*route.Ds)&&side==1&&dist>6.325f)continue;
                        var foot=p.At(side*dist,-.061f-Max(0,dist-6.3f)*.228f)+p.Forward*R(-.52f,.52f);
                        foot.Y=Max(foot.Y,route.Height(foot.X,-foot.Z)-.05f);
                        float size=R(.63f,1.53f);
                        var scale=new V(size,Max(.21f,(dist-5f)*.56f)*size*patch+.18f,size);
                        tufts.Add(new(new Basis(V.Up,R(0,Tau))*Basis.FromScale(scale),foot));
                        float light=R(.76f,1.34f);
                        tints.Add(new Color(light*R(.75f,1.31f),light*1.11f,light*.96f));
                    }
                }
            }
            CollectGrass(tufts,tints);
        }
        BankGrass(meadow);
        foreach(var group in swards.Values){
            var bounds=new Aabb(group.poses[0].Origin,V.Zero);
            foreach(var t in group.poses)bounds=bounds.Expand(t.Origin);
            Instances(meadow,group.poses,45+bounds.Size.Length()*.5f,false,group.tones.ToArray());
        }
        swards.Clear();
    }
    readonly Dictionary<(int,int),(List<Transform3D> poses,List<Color> tones)> swards=new();
    void CollectGrass(List<Transform3D> items,List<Color> colours){
        for(int k=0;k<items.Count;k++){
            var p=items[k].Origin;
            var key=((int)Floor(p.X/14),(int)Floor(p.Z/14));
            if(!swards.TryGetValue(key,out var group))swards[key]=group=(new(),new());
            group.poses.Add(items[k]);group.tones.Add(colours[k]);
        }
    }
    // Islands of short grass between talus and saplings. Independent stream so
    // changing a clump never moves a tree, a marker or a rock further up the pass.
    void BankGrass(Mesh meadow)
    {
        Random dice=new(844);
        float Next(float a,float b)=>a+(b-a)*dice.NextSingle();
        var young=Models("fir_sapling");
        for(int f=0;f<route.N;f+=26){
            List<Transform3D> cover=new(),cones=new();List<Color> hues=new();
            for(int i=f;i<Math.Min(route.N,f+26);i++){
                var s=route.Get(i);
                for(int side=-1;side<=1;side+=2){
                    bool water=i*route.Ds<523&&side<0;
                    float edge=side==1&&Wall(i*route.Ds)?10:6.86f;
                    for(int a=0;a<6;a++){
                        float u=Next(edge,water?11:31);
                        V c=s.At(side*u);
                        float patch=Sin(c.X*.47f+c.Z*.23f)+Sin(.13f*c.X-.42f*c.Z)+.56f*Cos(1.3f*c.X);
                        if(patch<-.63f)continue;
                        float temp=Next(.5f,1.04f)+patch*.092f;
                        if(!water&&u>10&&Next(0,1)<.065f){
                            float h=Next(.61f,2.46f);
                            c.Y=route.Height(c.X,-c.Z)-.13f*h;
                            if(c.Y>1.6f){
                                cones.Add(new(new Basis(V.Up,Next(0,Tau))*Basis.FromScale(V.One*h),c));
                                RootShade(c,h*.95f,.66f);
                            }
                        }
                        for(int j=0;j<6;j++){
                            V p=c+new V(Next(-1.06f,1.06f),0,Next(-1.08f,1.08f));
                            float h=route.Height(p.X,-p.Z);
                            if(h<.58f)continue;
                            V up=new V(h-route.Height(p.X+.58f,-p.Z),.58f,h-route.Height(p.X,-p.Z-.58f)).Normalized();
                            if(up.Y<.46f)continue;
                            p.Y=h-.042f;
                            float scale=Next(.77f,1.72f);
                            var b=new Basis(new Quaternion(V.Up,up))*new Basis(V.Up,Next(-PI,PI));
                            cover.Add(new(b*Basis.FromScale(new V(scale,scale*temp,scale)),p));
                            float lum=Next(.68f,1.19f);
                            hues.Add(new Color(lum*temp,lum*1.12f,lum*.85f));
                        }
                    }
                }
            }
            CollectGrass(cover,hues);
            Instances(young[(f/26)%young.Count],cones,90,false);
        }
    }
}
