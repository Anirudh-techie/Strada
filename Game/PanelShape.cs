using Godot;
using static System.MathF;
using V=Godot.Vector3;

// Shape the bumpers and the haunches in car space so the imported panels,
// added surfaces and contact deformation share one set of seam positions.
public sealed partial class Coupe
{
    readonly short[] cage=System.Runtime.InteropServices.MemoryMarshal.Cast<byte,short>(
        FileAccess.GetFileAsBytes("res://Art/PanelFit.bin")).ToArray();
    V Offset(int i)=>new(cage[i],cage[i+1],cage[i+2]);
    V Plane(int i,float a,float b){
        const int stride=49*3;
        return Offset(i).Lerp(Offset(i+3),a).Lerp(Offset(i+stride).Lerp(Offset(i+stride+3),a),b);
    }
    // Symmetric 25 mm grid from the Blender lattice, stored at 5 um precision.
    V Shape(V p){
        float x=Min(48,Abs(p.X)*40), y=Mathf.Clamp(p.Y*40,0,64), z=Mathf.Clamp(p.Z*40+104,0,192);
        int i=System.Math.Min((int)x,47),j=System.Math.Min((int)y,63),k=System.Math.Min((int)z,191);
        int cell=3*(i+49*(j+65*k));
        V offset=Plane(cell,x-i,y-j).Lerp(Plane(cell+49*65*3,x-i,y-j),z-k);
        if(p.X<0)offset.X=-offset.X;
        return p+offset*.000005f;
    }
    static float Clamp01(float v)=>Max(0,Min(1,v));
    void FormPanels(V[] vertices,V[] normals,Transform3D local){
        var inverse=local.AffineInverse();
        var toWorld=inverse.Basis.Transposed();
        var toLocal=local.Basis.Transposed();
        const float h=.018f;
        for(int i=0;i<vertices.Length;i++){
            V p=local*vertices[i];
            V v=Shape(p);
            if((v-p).LengthSquared()<1e-13f)continue;
            // Cofactors of the local warp transport the original weighted normals.
            V dx=Shape(p+V.Right*h)-Shape(p-V.Right*h),dy=Shape(p+V.Up*h)-Shape(p-V.Up*h),dz=Shape(p+V.Back*h)-Shape(p-V.Back*h);
            V n=toWorld*normals[i];
            normals[i]=(toLocal*(dy.Cross(dz)*n.X+dz.Cross(dx)*n.Y+dx.Cross(dy)*n.Z)).Normalized();
            vertices[i]=inverse*v;
        }
    }
}
