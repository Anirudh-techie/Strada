using Godot;
using System;
using System.IO;
using System.Collections.Generic;

public sealed partial class Coupe
{
    MeshInstance3D phantom;
    ShaderMaterial spectral;
    // One immutable mesh, independent of the player's deforming body panels.
    // No body, collision shapes, shadow casters or reflection capture layers.
    void BuildGhost(){
        using var input=new MemoryStream(Godot.FileAccess.GetFileAsBytes("res://Ghosts/"+Fleet.Code+".bin"));
        using var reader=new BinaryReader(input);
        var verts=new List<Vector3>();
        var colors=new List<Color>();
        var indices=new List<int>();
        while(input.Position<input.Length){
            reader.ReadInt32();
            int mat=reader.ReadInt32(),nv=reader.ReadInt32(),ni=reader.ReadInt32(),offset=verts.Count;
            verts.AddRange(Block<Vector3>(reader,nv));
            var tint=mat switch{0=>Colors.White,1 or 2=>new Color(.31f,.31f,.31f),_=>new Color(.66f,.66f,.66f)};
            for(int i=0;i<nv;i++)colors.Add(tint);
            var group=Block<int>(reader,ni);
            for(int i=0;i<ni;i+=3){
                indices.Add(offset+group[i]);indices.Add(offset+group[i+2]);indices.Add(offset+group[i+1]);
            }
        }
        var normal=new Vector3[verts.Count];
        for(int i=0;i<indices.Count;i+=3){
            int a=indices[i],b=indices[i+1],c=indices[i+2];
            var n=(verts[c]-verts[a]).Cross(verts[b]-verts[a]);
            normal[a]+=n;normal[b]+=n;normal[c]+=n;
        }
        for(int i=0;i<normal.Length;i++)normal[i]=normal[i].Normalized();
        using var arrays=new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=verts.ToArray();arrays[(int)Mesh.ArrayType.Normal]=normal;
        arrays[(int)Mesh.ArrayType.Color]=colors.ToArray();arrays[(int)Mesh.ArrayType.Index]=indices.ToArray();
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        spectral=Scenery.Shader("Ghost");
        phantom=new MeshInstance3D{Mesh=mesh,MaterialOverride=spectral,Layers=2,Visible=false,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,GIMode=GeometryInstance3D.GIModeEnum.Disabled};
        pivot.GetParent().AddChild(phantom);
    }
    // Sample playback once. The main and rear worlds share the mesh and pose.
    public readonly record struct GhostView(Mesh Mesh,Transform3D Pose,float Fade);
    public GhostView ShowGhost(GhostLap lap,Vector3 here,int camera){
        if(phantom==null&&lap.Visible&&lap.Available)BuildGhost();
        if(phantom==null)return default;
        if(!lap.Playback(out var pose)){phantom.Hide();return default;}
        float dist=here.DistanceTo(pose.Origin);
        float alpha=Mathf.SmoothStep(camera==2?2.25f:1.35f,5.5f,dist)*(1-Mathf.SmoothStep(195,265,dist));
        phantom.Visible=alpha>.01f;
        if(!phantom.Visible)return default;
        phantom.Transform=pose;
        spectral.SetShaderParameter("fade",alpha);
        return new(phantom.Mesh,pose,alpha);
    }
}
