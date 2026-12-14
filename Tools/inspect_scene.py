import bpy
from mathutils import Vector
import numpy as np,os
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.abspath('.cache/yellow.glb'))
for o in bpy.context.scene.objects:
 if o.type!='MESH': continue
 b=np.array([o.matrix_world@Vector(x) for x in o.bound_box])
 print(o.name, np.round(b.min(0),3),np.round(b.max(0),3))
im=bpy.data.images.load(os.path.abspath('.cache/alps_field.hdr'))
w,h=im.size
pixel=np.empty(w*h*4,'f')
im.pixels.foreach_get(pixel)
x=pixel.reshape(h,w,4)[:,:,:3]
print('sun xy from bottom',np.unravel_index(x[:,:,0].argmax(),x.shape[:2]),w,h,'RGB',np.percentile(x[h//2::8,::8], [10,50,80,95,99,100],axis=(0,1)))
