using Godot;
using System;
using System.IO;
using System.Runtime.InteropServices;

public sealed partial class Coupe
{
    // Offline only. Freeze the visible exterior at rest in chassis coordinates.
    // Bake separate corner groups so the browser can still animate the wheels.
    public void BakeShell(string folder){
        using var output=new BinaryWriter(File.Create(Path.Combine(folder,Fleet.Code+".shell")));
        // Preserve the original per-corner normals for the higher detail browser body.
        using var normals=new BinaryWriter(File.Create(Path.Combine(folder,Fleet.Code+".normals")));
        void Visit(Node3D node,Transform3D transform,int corner){
            if(!node.Visible)return;
            transform*=node.Transform;
            for(int i=0;i<4;i++)if(node==hub[i])corner=i+1;
            if(node is MeshInstance3D item&&item.Mesh is Mesh mesh){
                for(int i=0;i<mesh.GetSurfaceCount();i++){
                    using var a=mesh.SurfaceGetArrays(i);
                    var v=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    var index=a[(int)Mesh.ArrayType.Index].AsInt32Array();
                    if(v==null||v.Length<3)continue;
                    var mat=item.GetActiveMaterial(i);
                    string kind=mat is ShaderMaterial shader?shader.Shader?.ResourcePath??"":mat is BaseMaterial3D std?std.AlbedoColor.ToHtml(false):"";
                    string label=(item.Name+"|"+mesh.SurfaceGetMaterial(i)?.ResourceName+"|"+kind).ToLowerInvariant();
                    if(index==null||index.Length==0){index=new int[v.Length];for(int j=0;j<v.Length;j++)index[j]=j;}
                    for(int j=0;j<v.Length;j++)v[j]=transform*v[j];
                    // Godot uses clockwise triangles, WebGL uses counterclockwise.
                    if(transform.Basis.Determinant()>0)for(int j=0;j+2<index.Length;j+=3)(index[j+1],index[j+2])=(index[j+2],index[j+1]);
                    var n=a[(int)Mesh.ArrayType.Normal].AsVector3Array();
                    var basis=transform.Basis.Inverse().Transposed();
                    if(n==null||n.Length!=v.Length)n=new Vector3[v.Length];
                    for(int j=0;j<n.Length;j++)n[j]=(basis*n[j]).Normalized();
                    normals.Write(MemoryMarshal.AsBytes(n.AsSpan()));
                    output.Write(label+"\n");output.Write(corner);output.Write(v.Length);output.Write(index.Length);
                    output.Write(MemoryMarshal.AsBytes(v.AsSpan()));
                    output.Write(MemoryMarshal.AsBytes(index.AsSpan()));
                }
            }
            foreach(var child in node.GetChildren())if(child is Node3D part)Visit(part,transform,corner);
        }
        foreach(var child in pivot.GetChildren())if(child is Node3D part)Visit(part,Transform3D.Identity,0);
    }
}
