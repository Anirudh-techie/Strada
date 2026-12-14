using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Scenery;
using V=Godot.Vector3;
using P=Godot.Vector2;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;

public sealed partial class Cabin
{
    readonly Node3D porsche=new(),mount=new(),housing=new(),roof=new(),posts=new();
    readonly StandardMaterial3D pixels;
    Node3D studio,roadWheel;
    SubViewport aux;
    CabinDisplay info;
    float hand;
    int refresh;
    static Basis Angle(float yaw,float pitch)=>new Basis(V.Up,yaw)*new Basis(V.Right,pitch);
    ShaderMaterial Hide(string dye,float metal=0){
        var mat=Shader("Coach",("grain","leather_white_nor_gl.jpg"));
        surfaces.Add(mat);
        mat.SetShaderParameter("dye",new Color(dye));mat.SetShaderParameter("metal",metal);
        return mat;
    }
    Material Aperture(Texture2D tex,bool bank){
        var m=Shader("DialMask");m.SetShaderParameter("clocks",tex);m.SetShaderParameter("bank",bank);
        return m;
    }
    void Flags(){
        // Raised pair of inlaid pennants, individual enamel and chrome facets.
        var white=Material("eeeeeb",.22f,.44f);
        for(int s=-1;s<=1;s+=2){
            var b=new Node3D{Transform=new(new Basis(V.Back,s*.546f),new V(s*.015f,.005f,.035f))};
            roadWheel.AddChild(b);
            Box(b,V.Zero,new(.035f,.0157f,.0023f),alloy);
            for(int i=0;i<6;i++)for(int j=0;j<3;j++){
                float y=.00453f*(j-1);
                var m=s<0?((i+j)%2==1?white:black):red;
                Box(b,new((i-2.5f)*.00536f+.29f*y,y,.0015f),new(.0054f,.00457f,.00081f),m);
            }
            if(s>0){
                Box(b,new(0,0,.0021f),new(.0101f,.002f,.0007f),white);
                Box(b,new(0,0,.0023f),new(.0042f,.0058f,.0007f),white);
            }
        }
    }
    public void SelectModel(){
        surfaces.Clear();surfaces.Add(suede);surfaces.Add(gripMat);surfaces.Add(instrumentLens);
        hand=Fleet.RightHand?-1:1;
        mount.Transform=new(new Basis(V.Up,-.19f*hand),new V(.317f*hand,.164f,-.549f));
        housing.Transform=new(new Basis(V.Up,.484f*hand),new V(-.627f*hand,-.237f,-.742f));
        posts.Scale=roof.Scale=new V(hand,1,1);
        window.Position=new V(-.48f*hand,.061f,-.41f);dash.Position=new V(.44f*hand,.08f,-.97f);
        bounce.Position=new V(-.19f*hand,.19f,-.22f);
        porsche.Visible=Fleet.Original;
        thread.AlbedoColor=new Color("b78328");stitch.AlbedoColor=new Color("996422");
        gripMat.SetShaderParameter("stripe",new Color("c8952c"));
        studio?.Hide();studio?.QueueFree();studio=roadWheel=null;
        aux?.QueueFree();aux=null;info=null;refresh=0;
        if(Fleet.Original)return;
        int id=Fleet.Id;
        studio=GD.Load<PackedScene>($"res://Art/Cabin{Fleet.Code}.glb").Instantiate<Node3D>();Frame.AddChild(studio);
        roadWheel=new Node3D{Position=id switch{1=>new(0,-.337f,-.532f),2=>new(0,-.336f,-.543f),3=>new(0,-.351f,-.536f),_=>new(0,-.357f,-.541f)}};
        studio.AddChild(roadWheel);
        StandardMaterial3D Solid(string col,float rough=.5f,float m=0){
            var mat=Material(col,rough,m);mat.VertexColorUseAsAlbedo=true;return mat;
        }
        var palette=new Dictionary<string,Material>{
            ["hide"]=id==2?suede:Hide(id==3?"282829":id==4?"282628":"23262a"),
            ["vinyl"]=Hide(id==4?"261f1a":"27282b"),["tan"]=Hide("904a27"),["metal"]=Hide("959698",.8f),
            ["piano"]=Solid("0b0e11",.173f,.25f),["shadow"]=Solid("09090b",.82f),
            ["nickel"]=Solid("bfc3c4",.23f,.83f),["graphite"]=Solid("2a2c2e",.47f,.22f),["rim"]=Solid("6c7277",.34f,.67f),
            ["inset"]=Solid("16181a",.5f),["thread"]=Solid(id switch{1=>"d13424",2=>"e8ba8f",3=>"5f6061",_=>"655446"}),
            ["grille"]=Shader("Tweeter"),["carbon"]=carbon,["amber"]=Solid("ff940b"),["white"]=Solid("f9f7ee")
        };
        foreach(Node n in studio.FindChildren("*","MeshInstance3D",true,false)){
            var part=(MeshInstance3D)n;part.Layers=4;
            string name=part.Name.ToString().Split('.','_')[0].TrimEnd('0','1','2','3','4','5','6','7','8','9');
            if(name.StartsWith("wheel",StringComparison.Ordinal)){part.Reparent(roadWheel,false);name=name[5..];}
            part.MaterialOverride=palette[name];
            part.CastShadow=name is "hide" or "vinyl" or "tan"?Shadow.On:Shadow.Off;
        }
        var dial=new Node3D{Transform=new(Angle(0,id==4?-.117f:-.235f),id switch{1=>new(0,-.304f,-.705f),2=>new(0,-.305f,-.699f),3=>new(0,-.312f,-.692f),_=>new(0,-.311f,-.725f)})};
        studio.AddChild(dial);
        float w=id switch{1=>.384f,2=>.409f,3=>.39f,_=>.351f};
        Part(dial,new QuadMesh{Material=id==4?Aperture(lcd.GetTexture(),false):pixels,Size=new(w,w/3)},new V(0,0,id==4?.029f:.0034f));
        if(id!=4)Part(dial,new QuadMesh{Material=instrumentLens,Size=new(w,w/3)},new V(0,0,.0178f));
        if(id==1||id==4){
            float front=id==1?.035f:.0284f;
            Label(roadWheel,"GT",new(0,.012f,front),.023f,new("d9dcdf"));
            Label(roadWheel,"R",new(0,-.008f,front+.0004f),.032f,new("f82728"));
        }
        if(id==2)Flags();
        if(id<=2){
            for(int s=-1;s<=1;s+=2)Label(roadWheel,id==1?(s==1?"SET":"VOL"):(s==1?"RES":"SRC"),new(s*.111f,-.005f+.009f*(id==1?1:-1),.016f),.0055f,new("e1dfdc"));
        }
        if(id!=4)Label(roadWheel,id==3?"S R S    A I R B A G":"AIRBAG",new(0,-.029f,.0357f),.006f,new("5b5c5e"));
        var box=new Node3D();studio.AddChild(box);
        box.Transform=id switch{
            1=>new(Angle(-.261f,-.236f),new(.353f,-.322f,-.644f)),
            2=>new(Angle(-.325f,-.275f),new(.364f,-.359f,-.657f)),
            3=>new(Angle(.218f,-.237f),new(-.365f,-.351f,-.67f)),
            _=>dial.Transform
        };
        if(id==3){
            Label(box,"A U T O     •     A / C",new(0,-.031f,.034f),.0065f,new("d49752"));
            foreach(int j in new[]{-1,1})Label(box,j<0?"TEMP":"FAN",new(.086f*j,-.024f,.039f),.006f,new("c6bdb1"));
        }
        aux=new SubViewport{Size=id==4?new(1280,256):new(672,336),Disable3D=true,RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled};
        Frame.GetParent().AddChild(aux);
        info=new CabinDisplay{Senders=panel.Senders};aux.AddChild(info);
        RenderingServer.ViewportSetMeasureRenderTime(aux.GetViewportRid(),true);
        var screen=Material("ffffff");
        screen.AlbedoTexture=aux.GetTexture();screen.ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded;
        Part(box,new QuadMesh{Material=id==4?Aperture(aux.GetTexture(),true):screen,
             Size=id switch{4=>new(.505f,.101f),3=>new(.091f,.021f),_=>new(.199f,.109f)}},
             id switch{4=>new(-.412f,0,.034f),3=>new(0,-.049f,.034f),_=>new(0,0,.024f)});
    }
    void RoadUpdate(in CarState state,Controls ctrl,float elapsed){
        if(roadWheel==null)return;
        float ratio=Fleet.Id switch{1=>15,2=>13.7f,3=>16.1f,_=>18.1f};
        roadWheel.Basis=new Basis(V.Right,Fleet.Id==4?-.224f:-.274f)*new Basis(V.Back,-state.Steer*ratio);
        if(both||refresh++%3==0){
            info.Data=state;info.Time=elapsed;info.QueueRedraw();
            aux.RenderTargetUpdateMode=SubViewport.UpdateMode.Always;
        }else aux.RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled;
    }
}
