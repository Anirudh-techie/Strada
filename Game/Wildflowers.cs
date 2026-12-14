using System;
using Godot;
using System.Collections.Generic;
using static System.MathF;
using V=Godot.Vector3;

public sealed partial class Scenery
{
    // One folded surface for the two faces of a leaf, with the midrib
    // in relief. Amber spikes and fireweed have a denser whorl at the tip.
    Mesh WildPlant(int variety,int seed){
        var random=new Random(seed);
        float Pick(float lo,float hi)=>lo+random.NextSingle()*(hi-lo);
        List<V> pos=new(),normal=new();
        List<Vector2> ink=new();
        List<int> tri=new();
        void Point(V v,V n,float part,float t){
            pos.Add(v);normal.Add(n.Normalized());ink.Add(new Vector2(part,t));
        }
        void Leaf(V a,V tip,V width,float part,float tone,float curl){
            var n=width.Cross(tip-a).Normalized();
            if(n.Y<0)n=-n;
            n=(n+V.Up*.37f).Normalized();
            var mid=a.Lerp(tip,.43f)+V.Up*curl;
            int i=pos.Count;
            var tilt=width.Normalized()*.36f;
            Point(a,n,part,.49f*tone);
            Point(mid-width,n-tilt,part,tone*.82f);
            Point(mid+n*width.Length()*.266f,n,part,tone);
            Point(mid+width,n+tilt,part,tone*.82f);
            Point(tip,n,part,1.19f*tone);
            tri.AddRange([i,i+1,i+2,i,i+2,i+3,i+1,i+4,i+2,i+2,i+4,i+3]);
        }
        void Stem(V a,V b,float radius,V side,float tone){
            int i=pos.Count;
            Point(a-side*radius,V.Up,0,tone*.54f);
            Point(a+side*radius,V.Up,0,tone*.54f);
            Point(b-side*radius*.74f,V.Up,0,tone);
            Point(b+side*radius*.74f,V.Up,0,tone);
            tri.AddRange([i,i+1,i+2,i+1,i+3,i+2]);
        }
        bool bracken=variety==0;
        int stems=bracken?7:variety==1?5:9;
        for(int j=0;j<stems;j++){
            float angle=2.39996f*j+Pick(-.49f,.49f);
            V axis=new(Cos(angle),0,Sin(angle)),across=new(-axis.Z,0,axis.X);
            V root=axis*Pick(.018f,.143f);
            float high=bracken?Pick(.31f,.73f):Pick(.42f,.86f);
            float lean=bracken?Pick(.41f,.594f):Pick(.07f,.32f);
            V At(float t)=>root+V.Up*high*(bracken?Sin(t*2.11f):t)+axis*lean*t*t;
            for(int k=0;k<5;k++){
                Stem(At(k*.2f),At(k*.2f+.2f),.0058f,across,.63f+.08f*k);
                if(!bracken)Stem(At(k*.2f),At(k*.2f+.2f),.0041f,axis,.63f+.08f*k);
            }
            if(bracken){
                for(int k=0;k<11;k++){
                    float t=.273f+.062f*k;
                    for(int sign=-1;sign<=1;sign+=2){
                        V a=At(t+(sign==1?.013f:0));
                        float len=(1-t*t)*Pick(.132f,.209f);
                        Leaf(a,a+(sign*across+axis*.71f+V.Up*Pick(-.44f,.21f))*len,
                            (axis*1.24f+V.Up*(.89f-t))*Min(.024f,len*.27f),0,.46f+.69f*t,.029f*(1-t));
                    }
                }
            }else{
                for(int k=0;k<6;k++){
                    float t=.09f+k*.097f;
                    V dir=axis*Cos(k*2.4f)+across*Sin(k*2.4f);
                    Leaf(At(t),At(t)+dir*Pick(.11f,.221f)+V.Up*Pick(-.037f,.187f),
                        dir.Cross(V.Up)*(variety==1?.027f:.011f),0,Pick(.62f,1.05f),.052f);
                }
                for(int k=0;k<13;k++){
                    float t=.711f+k*.023f;
                    V ray=axis*Cos(k*2.4f)+across*Sin(k*2.4f);
                    float a=1.23f-.054f*k;
                    Leaf(At(t),At(t)+a*(ray*.056f+V.Up*.039f),ray.Cross(V.Up)*(variety==1?.024f:.01f)*a,
                        variety,Pick(.78f,1.12f),.007f);
                }
            }
        }
        return Surface(pos.ToArray(),normal.ToArray(),ink.ToArray(),tri.ToArray(),Shader("Frond"));
    }

    void GroundCover(){
        var plants=new Mesh[6];
        for(int k=0;k<plants.Length;k++)plants[k]=WildPlant(k%3,8427+k);
        var rolls=new Random(44767);
        float Pick(float a,float b)=>a+rolls.NextSingle()*(b-a);
        int count=0;
        var stand=new Dictionary<(int type,int x,int z),List<Transform3D>>();
        for(int i=0;i<route.N;i++){
            var s=route.Get(i);
            float d=i*route.Ds;
            for(int side=-1;side<=1;side+=2){
                float edge=side>0&&Wall(d)?10.7f:6.15f;
                bool wood=d>2050&&d<3060||d>740&&d<1000;
                if(side<0&&d<515&&d>45)continue;
                float colony=Sin(.109f*d+side)+Sin(.253f*d-1.76f*side)+.61f*Cos(.521f*d);
                if(colony<Pick(-1.57f,1.26f))continue;
                float u=Pick(edge,Pick(edge+.7f,wood?22:17));
                float chance=rolls.NextSingle();
                int type=wood&&u>7.1f&&chance<.86f?0:colony>1.01f&&chance<.59f?1:2;
                float scale=Pick(.62f,1.13f)*(type==0?1.59f:1);
                int size=rolls.Next(3,type==1?10:7);
                for(int j=0;j<size;j++){
                    float lateral=Max(edge,u+Pick(-1.86f,1.86f));
                    var p=s.At(lateral*side)+s.Forward*Pick(-1.78f,1.78f);
                    float h=route.Height(p.X,-p.Z);
                    if(h<1.16f)continue;
                    V up=new V(h-route.Height(p.X+.5f,-p.Z),.5f,h-route.Height(p.X,-p.Z-.5f)).Normalized();
                    if(up.Y<.606f)continue;
                    p.Y=h-.046f;
                    float a=Pick(.66f,1.32f)*scale;
                    var basis=new Basis(new Quaternion(V.Up,up.Lerp(V.Up,.62f).Normalized()))*new Basis(V.Up,Pick(0,Tau));
                    var key=(type+3*rolls.Next(2),(int)Floor(p.X/22),(int)Floor(p.Z/22));
                    if(!stand.TryGetValue(key,out var group))stand[key]=group=new();
                    group.Add(new(basis*Basis.FromScale(new V(a,a*Pick(.76f,1.32f),a)),p));
                    RootShade(p,.47f*a,type==0?.54f:.29f);count++;
                }
            }
        }
        foreach(var (key,list) in stand)Instances(plants[key.type],list,77,false);
        GD.Print("Understory crowns ",count);
    }
}
