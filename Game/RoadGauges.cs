using Godot;
using System;
using static System.MathF;
using P=Godot.Vector2;

// Virtual instrument packs. All dial units use live 400 Hz vehicle telemetry.
public partial class Face
{
    void RoadGauges(){
        int id=Fleet.Id;
        bool retro=id==4;
        Color lit=id switch{1=>new("fff3dd"),2=>new("80d9ff"),3=>new("fff4da"),_=>new("fbdd9f")};
        var needle=retro?new Color("f79351"):crimson;
        var speed=Car.Speed*3.6f;
        DrawRect(new(0,0,1536,512),new Color("06080a"));
        string gear=Car.Gear==0?"R":(In.Auto==1?"D":"M")+Car.Gear;
        void Analog(P center,float radius,bool rev,int max,int increment,bool number=false,bool pearl=false){
            var ink=pearl?new Color("161619"):lit;
            float end=rev?Fleet.Limit/(1000*max):2;
            float frac=Math.Clamp((rev?Car.Rpm/1000:speed)/max,0,1);
            DrawCircle(center,radius+12,new Color("171c21"));
            DrawCircle(center,radius,pearl?new Color("e2dfcf"):new Color(retro?"171512":"0d1015"));
            DrawArc(center,radius+5,0,Tau,128,retro?amber:silver,4,true);
            if(rev)DrawArc(center,radius-10,PI*(.773f+1.454f*end),2.227f*PI,48,new Color("aa2014"),15,true);
            int count=max/increment;
            Graduations(center,radius-6,5*count,5,1.454f*PI,.773f*PI,ink,end);
            for(int j=0;j<=count;j++)
                if(max!=340||j%2==0||j==count)
                Text((increment*j).ToString(),center+Hand(j/(float)count)*(radius*.742f)+P.Down*12,radius<165?23:rev?41:31,j/(float)count>=end?crimson:ink);
            Text(rev?"×1000 r/min":"km/h",center+P.Down*(radius*.58f),23,ink);
            var axis=Hand(frac);
            DrawLine(center+axis*(number?94:-37),center+axis*(radius-22),needle,10,true);
            DrawLine(center+axis*(number?95:9),center+axis*(radius-24),new Color("ffcb93"),3,true);
            DrawCircle(center,number?91:26,edge);
            DrawCircle(center,number?87:21,night);
            if(number){
                Text($"{speed:F0}",center+P.Down*24,78,ivory);
                Text(gear,center-P.Down*43,33,amber);
                Text("km/h",center+P.Down*58,24,lit);
            }
        }
        void Small(P centre,float r,string name,float value,string low,string high){
            DrawArc(centre,r,1.20f*PI,1.8f*PI,46,silver,3,true);
            Graduations(centre,r-2,8,4,PI*.60f,PI*1.20f,lit);
            var tip=P.FromAngle(PI*(1.2f+.60f*Math.Clamp(value,0,1)));
            DrawLine(centre,centre+tip*(r-7),crimson,6,true);
            DrawCircle(centre,10,edge);
            Text(name,centre+P.Down*31,22,lit);
            Text(low,centre+new P(-r*.84f,-r*.29f),22,lit);
            Text(high,centre+new P(r*.84f,-r*.29f),22,lit);
        }
        if(id==1){
            Analog(new(768,256),208,true,8,1,false,true);
            Analog(new(380,252),143,false,340,20);
            P aux=new(1156,252);
            DrawCircle(aux,147,new Color("0d0d10"));
            DrawArc(aux,143,PI*.77f,PI*2.23f,82,silver,3,true);
            Small(aux+P.Up*24,94,"TEMP",Senders.Water,"C","H");
            DrawRect(new(1057,275,198,55),night);
            Text($"{speed:F0} km/h",aux+P.Down*64,34,amber);
            Text("E",new(1075,354),20,amber);
            Text("F",new(1235,354),20,amber);
            for(int i=0;i<14;i++)DrawRect(new Rect2(1090+9.5f*i,339,7,12),i<Senders.Fuel*14?amber:edge);
            Text(gear,new(768,350),31,new Color("161819"));
        }else if(id==2){
            var c=new P(768,254);
            for(int i=0;i<80;i++){
                P u=Hand(i/80f);
                var col=i>=66?crimson:lit;
                DrawLine(c+u*173,c+u*209,i*100<Car.Rpm?col:edge,8,true);
                if(i%10==0)Text((i/10).ToString(),c+u*139+P.Down*11,36,i>=66?crimson:ivory);
            }
            DrawLine(c+Hand(Car.Rpm/8000)*111,c+Hand(Car.Rpm/8000)*218,crimson,9,true);
            Text($"{speed:F0}",c+P.Down*27,91,ivory);
            Text(gear,c-P.Down*57,41,lit);
            Text("km/h",c+P.Down*66,25,cold);
            Text("RPM   ×1000",c+P.Down*178,26,lit);
            Analog(new(302,252),164,false,320,40);
            Small(new(1234,223),119,"FUEL",Senders.Fuel,"E","F");
            Small(new(1234,382),119,"TEMP",Senders.Water,"C","H");
        }else if(id==3){
            Analog(new(516,256),190,false,180,20);
            Analog(new(1020,256),190,true,10,1);
            Text(gear,new(768,273),39,amber);
            Text($"{speed:F0}",new(768,218),31,ivory);
            Small(new(181,209),106,"VOLT",(Senders.Volts-8)/8,"8","16");
            Small(new(181,369),106,"TEMP",Senders.Water,"C","H");
            Small(new(1355,209),106,"OIL",Senders.OilBar/8,"0","8");
            Small(new(1355,369),106,"FUEL",Senders.Fuel,"E","F");
        }else{
            Analog(new(449,256),220,true,10,1);
            Analog(new(1087,256),220,false,240,20);
            Text("S 2 0",new(449,355),26,lit);
            Text(gear,new(1087,355),27,lit);
        }
    }
}
