using Godot;
using System;
using Shadow=Godot.GeometryInstance3D.ShadowCastingSetting;

public sealed partial class Cabin
{
    readonly DirectionalLight3D rearSun=new(){ShadowEnabled=false};
    readonly MeshInstance3D rearGhost=new(){
        Visible=false,Layers=1,CastShadow=Shadow.Off,GIMode=GeometryInstance3D.GIModeEnum.Disabled
    };
    readonly ShaderMaterial rearTint=Scenery.Shader("Ghost");
    bool UpdateRearGhost(Coupe.GhostView ghost){
        bool changed=rearGhost.Mesh!=ghost.Mesh;
        if(changed){
            rearGhost.Mesh=ghost.Mesh;
            rearGhost.Visible=ghost.Mesh!=null;
        }
        if(ghost.Mesh!=null){
            rearGhost.Transform=ghost.Pose;
            // Both pieces of tinted glass attenuate the small, translucent silhouette.
            rearTint.SetShaderParameter("fade",1.65f*ghost.Fade);
        }
        return changed;
    }
    // Both rear cameras share a lightweight world. Reference the actual road
    // and foliage batches, without rebuilding four sun cascades behind the car.
    // The driver's windshield still gets the full forward lighting pass.
    void RearScene(Node3D root){
        var world=new World3D{Environment=back.Environment};
        mirror.World3D=world;
        sideMirror.World3D=world;
        var scene=new Node3D();
        mirror.AddChild(scene);
        scene.AddChild(rearSun);
        rearGhost.MaterialOverride=rearTint;
        scene.AddChild(rearGhost);
        foreach(Node n in root.GetChildren()){
            if(n is DirectionalLight3D light)rearSun.Basis=light.Basis;
            if(n is not GeometryInstance3D src||(src.Layers&33)==0||!src.Visible||src.CastShadow==Shadow.ShadowsOnly)continue;
            GeometryInstance3D copy;
            if(src is MeshInstance3D mesh)copy=new MeshInstance3D{Mesh=mesh.Mesh};
            else if(src is MultiMeshInstance3D batch)copy=new MultiMeshInstance3D{Multimesh=batch.Multimesh};
            else continue;
            copy.Transform=src.Transform;copy.Layers=src.Layers;
            copy.MaterialOverride=src.MaterialOverride;
            copy.VisibilityRangeEnd=src.VisibilityRangeEnd;
            copy.VisibilityRangeBegin=src.VisibilityRangeBegin;
            copy.CastShadow=Shadow.Off;
            copy.LodBias=.43f;
            scene.AddChild(copy);
            if(copy is MeshInstance3D road && road.Mesh.GetSurfaceCount()>0 &&
                road.Mesh.SurfaceGetMaterial(0) is ShaderMaterial mat &&
                mat.Shader.ResourcePath=="res://Art/PassRoad.gdshader")
                road.SetInstanceShaderParameter("rear_view",true);
        }
        GD.Print("Rear scene batches ",scene.GetChildCount()-1);
    }
}
