"""Blender lattice in the car frame. Bake once for the GLB and all runtime trim.
Run blender -b --python-exit-code 1 -P Tools/coach_lattice.py from the project.
"""
import bpy, numpy as np
from pathlib import Path
from math import exp
from mathutils import Vector

bpy.ops.wm.read_factory_settings(use_empty=True)
def ramp(a,b,x):
    t=min(1,max(0,(x-a)/(b-a)))
    return t*t*(3-2*t)
def bell(d,r):return exp(-(d/r)**2)
def dress(P):
    x,y,z=P
    side=1 if x>=0 else -1
    x=abs(x)
    # Keep suspension stations fixed. Compress just the two overhangs.
    far=ramp(1.60,2.57,-z)
    tail=ramp(1.23,2.17,z)
    dz=.086*far-.039*tail
    rear=ramp(.23,.98,z)
    aft=ramp(1.21,2.05,z)
    forward=ramp(1.9,2.48,-z)
    f=ramp(.20,.65,y)
    outer=ramp(.52,.94,x)
    rim=ramp(.24,.82,x)
    high=ramp(.72,1.,y)
    # Roller sweep of lower returns, plus a shallow crown at the waist.
    dx=outer*(-.068*aft-.033*forward)*(1-f)
    dx-=.01235*ramp(.65,.945,x)*rear
    dy=(1-high)*(aft*rim*(.064*(1-f)+.021*ramp(.39,.71,y))+.012*forward*outer*(1-f))
    dz+=(1-high)*(aft*(-.039*(1-f)-.044*rim*rim+.012*ramp(.54,.72,y))
                 +forward*(.037*rim+.03*ramp(.45,.662,y)))
    # A lower nose, defined peaks over the tyres and a tapered rear deck.
    frontarch=bell(z+1.50,.51)
    backarch=bell(z-.96,.52)
    arch=frontarch+backarch
    dx+=outer*(.018*frontarch+.005*backarch)*bell(y-.664,.237)
    dy+=arch*(.019*outer-.03*(1-rim))*ramp(.41,.8,y)*(1-high)
    dy-=ramp(-.68,-2.34,z)*ramp(.31,.73,y)*(.033+.038*(1-rim))
    dy-=ramp(1.09,1.76,z)*ramp(.32,.87,y)*(.028+.027*outer)*(1-ramp(.91,1.2,y))
    # Pull down the rolled lip at the crown of each wheel opening.
    # Zero transfer to the tyre, sill and suspension hardpoints.
    flange=ramp(.659,.90,x)*bell(y-.764,.115)
    dy-=flange*(.021*bell(z+1.497,.35)+.031*bell(z-.955,.371))
    dx+=flange*(.0042*frontarch+.005*backarch)
    # The kick in the rear quarter catches a narrow reflection above
    # the shoulder without creating a crease in the side inlet.
    dx+=outer*bell(z-.97,.55)*(.007*bell(y-.819,.082)-.005*bell(y-.535,.143))
    # Draw a broad convex door crown between the tucked rocker and waist.
    # This leaves the top edge under the A-pillar and the handle in register.
    waist=ramp(-1.25,-.79,z)*ramp(.676,.162,z)
    dx+=outer*waist*(.039*bell(y-.500,.206)-.015*bell(y-.29,.127)+.004*bell(y-.76,.092))
    dx-=outer*.0042*bell(y-.685,.062)*waist*ramp(.14,-.36,z)
    # Stretch the roof arch rearwards over the seats. Keep the boot shutline.
    cabin=ramp(.812,1.274,y)*ramp(-1.14,-.51,z)*ramp(1.36,.6,z)
    dz+=cabin*.098
    dy+=cabin*.00695
    dx+=.014*cabin*rim
    # The aerofoil clears the crown of the roof. The uprights follow the
    # same cage, including the attachment points and adjustment hardware.
    wing=ramp(.93,1.405,y)*ramp(.88,1.293,z)
    dy-=wing*.108
    dx-=wing*ramp(.61,.99,x)*.033
    return Vector((side*dx,dy,dz))

# Local coordinates are x right, y vertical, z towards rear, in metres.
# Blender's smooth lattice modifier is evaluated on a dense positive half-grid.
l=bpy.data.lattices.new("RS proportions")
cage=bpy.data.objects.new("RS proportions",l)
bpy.context.collection.objects.link(cage)
l.points_u,l.points_v,l.points_w=25,21,59
l.interpolation_type_u=l.interpolation_type_v=l.interpolation_type_w='KEY_BSPLINE'
cage.location=(0,.8,-.2)
bpy.context.view_layer.update()
extent=l.points[-1].co-l.points[0].co
cage.scale=tuple(width/abs(x) for width,x in zip((2.4,1.8,5.22),extent))
bpy.context.view_layer.update()
m=cage.matrix_world.copy()
for pt in l.points:
    pos=m@pt.co
    pt.co_deform=pt.co+m.inverted().to_3x3()@dress(pos)
w,h,d=49,65,193
k,j,i=np.indices((d,h,w),dtype=np.float32)
co=np.stack([i,j,k-104],axis=-1).reshape(-1,3)*np.float32(.025)
mesh=bpy.data.meshes.new("Transfer")
mesh.vertices.add(len(co))
mesh.vertices.foreach_set('co',co.ravel())
mesh.update()
o=bpy.data.objects.new('Panel transfer',mesh)
bpy.context.collection.objects.link(o)
mod=o.modifiers.new('Proportion fit','LATTICE');mod.object=cage
deps=bpy.context.evaluated_depsgraph_get()
ev=o.evaluated_get(deps)
out=np.empty_like(co)
ev.data.vertices.foreach_get('co',out.ravel())
offset=out-co
print("Blender cage",m,"displacements",offset.min(0),offset.max(0))
assert np.max(np.abs(offset))<.186 and np.max(offset[:,2])>.06 and offset[:,1].min()<-.094
# signed int16, 5 micrometres per code.
np.round(offset*200000).astype('<i2').tofile('Game/Art/PanelFit.bin')
bpy.data.objects.remove(o,do_unlink=True)
bpy.data.meshes.remove(mesh)
bpy.ops.wm.save_as_mainfile(filepath=str(Path('.cache/PanelFit.blend').resolve()),compress=True)
