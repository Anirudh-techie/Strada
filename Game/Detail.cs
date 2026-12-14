using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using V=Godot.Vector3;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;

public sealed partial class Scenery
{
    readonly Dictionary<Mesh,List<Transform3D>> batches=new();
    void Add(Mesh mesh,Basis rot,V origin)
    {
        if(!batches.TryGetValue(mesh,out var list)) batches[mesh]=list=new();
        list.Add(new(rot,origin));
    }
    void Flush(float distance,bool shadows=true)
    {
        foreach(var b in batches)Instances(b.Key,b.Value,distance,shadows);
        batches.Clear();
    }
    static BoxMesh Block(float w,float h,float d,Material m)=>new(){Size=new V(w,h,d),Material=m};
    void Hamlet()
    {
        var render=new[]{Material("e2d7c2"),Material("c1a788"),Material("e0d8c9"),Material("ae947a")};
        var tile=new[]{Material("754434"),Material("413e39"),Material("8b5741")};
        var timber=Material("43392e");
        var unit=Block(1,1,1,timber);
        var homes=Array.ConvertAll(render,m=>Block(1,1,1,m));
        var roofs=Array.ConvertAll(tile,m=>Block(1,1,1,m));
        var panes=Block(.83f,1.32f,.095f,Material("2e383c",.19f,.3f));
        void House(float x,float z,float angle,float scale)
        {
            float y=route.Height(x,z);
            if(y<2||Abs(route.Height(x+4,z)-route.Height(x-4,z))>4.5f||Abs(route.Height(x,z+4)-route.Height(x,z-4))>4.3f)return;
            V c=new(x,y,-z);
            Basis b=new Basis(V.Up,angle)*Basis.FromScale(V.One*scale);
            var roof=roofs[rand.Next(3)];
            var home=homes[rand.Next(4)];
            void Put(Mesh m,V pos,V size,float pitch=0) =>Add(m,b*new Basis(V.Right,pitch)*Basis.FromScale(size),c+b*pos);
            Put(home,new(0,-1,0),new(9,14,6.8f));
            for(int s=-1;s<=1;s+=2) {
                Put(roof,new(0,6.9f,1.97f*s),new(10.35f,.39f,4.58f),s*.45f);
                for(int k=0;k<2;k++) for(int l=0;l<4;l++) {
                    var p=new V(-3.16f+2.11f*l,1.76f+2.86f*k,3.47f*s);
                    Put(panes,p,V.One);Put(unit,p+V.Up*.68f,new(1.14f,.12f,.28f));
                }
                Put(unit,new(0,3.45f,3.87f*s),new(9.3f,.18f,1.34f));
                Put(unit,new(0,4.05f,4.34f*s),new(9.3f,.57f,.12f));
            }
            Put(home,new(0,6.66f,0),new(8.96f,1.45f,3.67f));
            Put(home,new(-2.6f,7.18f,-1),new(.8f,3.25f,.85f));
        }
        for(int i=0;i<78;i++)House(R(-765,-673),R(-182,186),R(-.32f,.32f)+PI*.5f,R(.79f,1.3f));
        for(int i=0;i<22;i++)House(R(-233,-59),R(618,695),R(-.52f,.42f),R(.81f,1.16f));
        Flush(825,false);
        var tower=new V(-724,route.Height(-724,67),-67);
        var stucco=Material("e7dec8");
        Place(Block(6,35,6,stucco),tower+V.Up*13);
        Place(Block(6.9f,1.2f,6.9f,timber),tower+V.Up*25);
        for(int s=-1;s<=1;s+=2)Place(Block(6.2f,3.1f,1.46f,timber),tower+new V(0,28,1.17f*s));
        Place(new CylinderMesh{BottomRadius=5.7f,TopRadius=.06f,Height=14,RadialSegments=4,Material=Material("575d57")},tower+V.Up*37.5f).Rotation=new V(0,PI/4,0);
        for(int k=0;k<4;k++){
            int i=route.Index(new float[]{746,1210,2340,3165}[k]);
            var p=route.Get(i);
            V c=p.At(-26);
            House(c.X,-c.Z,-p.Yaw+PI/2,.93f);
            Flush(372);
        }
    }
    readonly Font signFont=new SystemFont{FontNames=["Arial"],FontWeight=700};
    public static Label3D Letter(Node3D root,string text,Font font,V p,Basis b,float scale,Color color)
    {
        var label=new Label3D{Font=font,Text=text,PixelSize=scale/64,FontSize=64,Modulate=color,OutlineSize=0,DoubleSided=false,
            AlphaCut=Label3D.AlphaCutMode.Discard,CastShadow=Shadow.Off,VisibilityRangeEnd=186,Shaded=true};
        root.AddChild(label);label.Transform=new(b,p);return label;
    }
    void CourseSigns()
    {
        var white=Material("e6e4da");var dark=Material("141d23");var blue=Material("07559a");
        var metal=Material("85868a",.41f,.61f);
        var post=Block(.086f,2.41f,.09f,metal);
        foreach(var (s,name,height) in new (int,string,int)[]{(52,"Lago Alto",1135),(1185,"Passo del Vento",1188),(2528,"Pian della Croce",1134)}){
            var r=route.Get(route.Index(s));var b=Axes(r).Rotated(V.Up,-.21f);V p=r.At(6.34f,2.18f);
            foreach(int t in new[]{-1,1})Place(post,p+b*new V(t*1.14f,-1.01f,-.11f));
            Place(Block(3.56f,1.22f,.132f,white),p).Basis=b;
            Place(Block(3.47f,1.14f,.138f,blue),p).Basis=b;
            Letter(world,name,signFont,p+b*new V(0,.16f,.076f),b,.34f,Colors.White);
            Letter(world,$"SP 41     •     {height} m",signFont,p+b*new V(0,-.264f,.079f),b,.176f,Colors.White);
        }
        foreach(int corner in new[]{519,699,924,1280,1576,2105,2430,2970,3560}){
            for(int j=1;j<=3;j++){
                var s=route.Get(route.Index(corner-j*50));V p=s.At(6.096f,1.43f);
                var b=Axes(s).Rotated(V.Up,-.22f);
                Place(Block(.075f,1.68f,.08f,metal),p-V.Up*.82f).Basis=b;
                Place(Block(1.04f,.55f,.12f,white),p).Basis=b;
                Letter(world,(j*50).ToString(),signFont,p+b.Z*.066f,b,.448f,Colors.Black);
            }
        }
        var s0=route.Get(0);
        for(int s=-1;s<=1;s+=2){
            V p=s0.At(s*6.21f,1.86f)+s0.Forward*5;
            var b=Axes(s0).Rotated(V.Up,s*-.26f);
            Place(Block(.1f,3.85f,.1f,metal),p-b.Z*.1f).Basis=b;
            Place(Block(.95f,2.77f,.103f,dark),p+V.Up*.5f).Basis=b;
            Place(Block(.96f,.13f,.106f,Material("edb83a")),p+V.Up*1.77f).Basis=b;
            Letter(world,"S\nT\nR\nA\nD\nA",signFont,p+b*new V(0,.46f,.069f),b,.31f,Colors.White);
        }
    }
}
