using Godot;
using static Scenery;
using V=Godot.Vector3;

public sealed partial class Coupe
{
    readonly MeshInstance3D[] fixedBrake=new MeshInstance3D[4];
    readonly V[] brakeOffset=new V[4];
    readonly ShaderMaterial gloss=Shader("Weave",("fibre","RS_carbon_weave.png"));
    readonly ShaderMaterial silver=Shader("Silvered");
    void Aerokit(){
        var kit=GD.Load<PackedScene>("res://Art/Aerokit.glb").Instantiate<Node3D>();
        pivot.AddChild(kit);
        gloss.SetShaderParameter("lacquer",1f);
        var cut=Shader("ScreenMesh");
        var marker=Material("b6a078",.13f,.6f);
        var satin=Material("232529",.36f,.25f);
        var steel=Material("92999d",.23f,.82f);

        var felt=Material("090a0b",.96f,.03f);
        felt.CullMode=BaseMaterial3D.CullModeEnum.Disabled;
        foreach(var n in kit.FindChildren("*","MeshInstance3D",true,false)){
            var part=(MeshInstance3D)n;
            part.Layers=2;
            part.MaterialOverride=part.Name.ToString() switch{
                "Deck"=>cut,"Carbon"=>carbon,"Gloss"=>gloss,"Screen"=>cut,"Marker"=>marker,
                "Alloy"=>steel,"Silvered"=>silver,"Felt"=>felt,"Satin"=>satin,
                _=>throw new System.InvalidOperationException("Unassigned trim "+part.Name)};
            if(part.MaterialOverride==felt||part.MaterialOverride==cut)
                part.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        }
        var lockFace=Shader("CentreLock",("crest","RS_porsche_crest.png"));
        var cap=new CylinderMesh{TopRadius=.051f,BottomRadius=.056f,Height=.013f,RadialSegments=48,Rings=1,Material=lockFace};
        var lip=new TorusMesh{InnerRadius=.048f,OuterRadius=.054f,Rings=56,RingSegments=10,Material=steel};
        // The caliper follows compression and steer, never disc rotation.
        for(int k=0;k<4;k++){
            var h=hub[k];
            brakeOffset[k]=fixedBrake[k].Position-h.Position;
            float track=k<2?.815f:.791f, longitudinal=k<2?1.49877f:-.95823f;
            h.Position=rest[k]=new V(System.MathF.CopySign(track/.964f,h.Position.X),h.Position.Y,(longitudinal-.205f)/.993f);
            fixedBrake[k].Position=h.Position+brakeOffset[k];
            int hand=h.Position.X<0?-1:1;
            float distance=((k<2?.9418f:.9736f)-(k<2?.78759f:.79048f))/.964f;
            var axis=new Basis(V.Back,-hand*Godot.Mathf.Pi*.5f);
            foreach(var mesh in new Mesh[]{cap,lip}){
                var center=V.Right*(hand*(distance+(mesh==lip?.010f:.003f)));
                h.AddChild(new MeshInstance3D{Mesh=mesh,Transform=new Transform3D(axis,center),Layers=2,
                    CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
            }
        }
    }
}
