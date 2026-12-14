"""Authored in driver eye space. Build bevelled, weighted-normal mouldings in Blender 5.x."""
import bpy,bmesh,math,os
from math import sin,cos,pi
from mathutils import Vector,Matrix
from collections import defaultdict

bpy.ops.wm.read_factory_settings(use_empty=True)
batches=defaultdict(lambda:([],[]))
def at(x,y,z,angle=0):
    return Matrix.Translation((x,y,z))@Matrix.Rotation(angle,4,'X')
def block(m,xyz,size,r=.0015,origin=Matrix.Identity(4),angle=0):
    verts,faces=batches[m,r]
    start=len(verts)
    transform=origin@at(*xyz,angle)
    for i in range(8):
        x,y,z=transform@Vector([size[k]*(.5 if i&(1<<k) else -.5) for k in range(3)])
        verts.append((x,-z,y))
    for f in [(0,4,6,2),(1,3,7,5),(0,1,5,4),(2,6,7,3),(0,2,3,1),(4,5,7,6)]:
        faces.append([i+start for i in f])
def arch(m,base,width,raise_y,sections,fillet=.001):
    verts,faces=batches[m,fillet]
    start=len(verts)
    # Continuous tangents through the leather profiles. A cyclic centripetal
    # spline keeps the short turned-under edges from buckling at corners.
    if m=='hide':
        curve=[]
        pts=list(map(Vector,sections))
        for i,a in enumerate(pts):
            b,c,d=pts[(i+1)%len(pts)],pts[(i+2)%len(pts)],pts[(i+3)%len(pts)]
            u,v,w=[math.sqrt((x-y).length) for x,y in [(a,b),(b,c),(c,d)]]
            m0=((b-a)/u-(c-a)/(u+v)+(c-b)/v)*v*.81
            m1=((c-b)/v-(d-b)/(v+w)+(d-c)/w)*v*.81
            for k in range(9):
                t=k/9
                curve.append((1-t)**2*((1+2*t)*b+t*m0)+t*t*((3-2*t)*c+(t-1)*m1))
        sections=curve
    n=len(sections)
    for j in range(73):
        t=j/36-1
        for y,z in sections:
            x,y,z=base@Vector((t*width,y+raise_y*(1-t*t)-.017*t**12,z-.035*t*t))
            verts.append((x,-z,y))
        if j:
            s=start+(j-1)*n
            for k in range(n):
                a=s+k;b=s+(k+1)%n
                faces.append((a,a+n,b+n,b))
    faces.append(tuple(start+i for i in range(n)))
    faces.append(tuple(start+72*n+i for i in reversed(range(n))))
def loft(name,origin,contours):
    verts,faces=batches[name,0]
    j0=len(verts)
    n=len(contours[0])
    for i,row in enumerate(contours):
        assert len(row)==n
        for v in row:
            x,y,z=origin@Vector(v)
            verts.append((x,-z,y))
        k=j0+i*n
        prev=j0+(i-1)%len(contours)*n
        for j in range(n):
            q=(j+1)%n
            faces.append((prev+j,prev+q,k+q,k+j))
def rounded(rx,ry,r,z,skew=0):
    path=[]
    for k in range(4):
        x0,y0=[(1,1),(-1,1),(-1,-1),(1,-1)][k]
        for f in range(10):
            a=pi*(k+f/9)/2
            h=(ry-r)*y0+r*sin(a)
            path.append(((rx-r)*x0+r*cos(a)+skew*h,h,z))
    return path
def annulus(name,origin,profile):
    loft(name,origin,[[(r*cos(j*pi/64),r*sin(j*pi/64),z) for j in range(128)] for r,z in profile])


def publish(asset):
    materials={}
    for (name,r),(vertices,polys) in batches.items():
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(vertices,[],polys)
        mesh.validate();mesh.update()
        bm=bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bm.to_mesh(mesh);bm.free()
        node=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(node)
        if name not in materials:materials[name]=bpy.data.materials.new(name)
        mesh.materials.append(materials[name])
        for p in mesh.polygons:p.use_smooth=True
        if not r:continue
        if name=='hide' and r in (.0031,.004):continue
        b=node.modifiers.new('Soft radius','BEVEL');b.width=r;b.segments=8 if r>=.003 else 4 if r>.00095 else 2;b.harden_normals=True
        b=node.modifiers.new('Weighted normals','WEIGHTED_NORMAL');b.keep_sharp=True
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(f'.cache/{asset}.blend'),compress=True)
    bpy.ops.export_scene.gltf(filepath=os.path.abspath(f'Game/Art/{asset}.glb'),export_format='GLB',export_apply=True,export_yup=True,export_materials='EXPORT',export_texcoords=False,export_normals=True)
