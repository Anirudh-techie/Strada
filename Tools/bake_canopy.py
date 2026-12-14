"""Bake the three full-density Poly Haven firs as distant forest impostors, using Blender Cycles."""
import bpy,math,os,sys
kind,mask,out=sys.argv[-3:]
from mathutils import Vector
path=os.path.abspath
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=path(f'.cache/{kind}/{kind}.gltf'))
s=bpy.context.scene
trees=[a for a in s.objects if a.type=='MESH']
for mat in bpy.data.materials:
    if not 'twig' in mat.name:continue
    g=mat.node_tree
    img=g.nodes.new('ShaderNodeTexImage')
    size='4k' if kind=='fir_tree_01' else '2k'
    img.image=bpy.data.images.load(path(f'.cache/optics/{kind}_{mask}_{size}.png'))
    for tex in g.nodes:
        if tex.type=='TEX_IMAGE' and tex.image and '_diff_' in tex.image.name:
            tex.image=bpy.data.images.load(path(f'.cache/optics/{kind}_{mask.replace("alpha","diff")}_{size}.jpg'))
    img.image.colorspace_settings.name='Non-Color'
    node=next(x for x in g.nodes if x.type=='BSDF_PRINCIPLED')
    g.links.new(img.outputs[0],node.inputs['Alpha'])
s.world=bpy.data.worlds.new('diffuse sky')
s.world.color=(.81,.9,1.)
bpy.ops.object.light_add(type='SUN')
sun=bpy.context.object
sun.rotation_euler=(.72,-.44,-.55)
sun.data.energy=2.7
sun.data.angle=.35
bpy.ops.object.camera_add()
cam=bpy.context.object
cam.rotation_euler=(math.pi*.5,0,0)
s.camera=cam
cam.data.type='ORTHO'
s.render.engine='CYCLES'
s.cycles.samples=18
s.cycles.use_denoising=False
s.cycles.max_bounces=1
s.cycles.transparent_max_bounces=28
s.render.film_transparent=True
s.render.resolution_percentage=100
s.render.resolution_x=1600 if out in ('Fir','Scots') else 1280
s.render.resolution_y=s.render.resolution_x*8//5
s.render.image_settings.file_format='PNG'
s.render.image_settings.color_mode='RGBA'
s.view_settings.view_transform='Standard'
for i,tree in enumerate(sorted(trees,key=lambda o:o.name)):
    for obj in trees:obj.hide_render=obj!=tree
    box=[tree.matrix_world@Vector(x) for x in tree.bound_box]
    height=max(p.z for p in box)
    width=max(abs(p.x-tree.location.x) for p in box)*2
    cam.data.ortho_scale=max(height,width*1.6)*1.02
    cam.location=(tree.location.x,tree.location.y-80,cam.data.ortho_scale*.49)
    print('Tree',i,height,width,cam.data.ortho_scale,flush=True)
    s.render.filepath=path('.cache/opticTrees/'+out+str(i)+'.png')
    bpy.ops.render.render(write_still=True)
