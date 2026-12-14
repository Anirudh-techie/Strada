"""Reflect driver rays in the sloped windscreen and intersect the installed trim.
Run after interior_bake.py. R is the indirect response, G is top illumination,
B is the distance behind the glass and A is coverage. All units are metres.
"""
from pathlib import Path
import numpy as np
from scipy.ndimage import gaussian_filter
from embreex.rtcore_scene import EmbreeScene
from embreex.mesh_construction import TriangleMesh
import json,struct
import sys
code=sys.argv[1] if len(sys.argv)>1 else ''
data=Path("Game/Art/"+("Cabin"+code if code else "SportCockpit")+".glb").read_bytes()
end=20+struct.unpack_from('<I',data,12)[0]
g=json.loads(data[20:end])
def array(i):
    a=g['accessors'][i]
    view=g['bufferViews'][a['bufferView']]
    pos=end+8+view.get('byteOffset',0)+a.get('byteOffset',0)
    count={'SCALAR':1,'VEC3':3,'VEC4':4}[a['type']]
    return np.frombuffer(data,{5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']],count*a['count'],pos).reshape(-1,count)

v=[];ids=[];materials=[]
offset=0
for node in g['nodes']:
    name=node['name'].split('.')[0]
    if name.startswith('wheel'):continue
    for part in g['meshes'][node['mesh']]['primitives']:
        att=part['attributes']
        p=array(att['POSITION'])
        n=array(att['NORMAL'])
        triangles=array(part['indices']).astype('i4').reshape(-1,3)
        occlusion=array(att['COLOR_0'])[:,0]/255.
        pigment={'hide':.126,'shadow':.012,'nickel':.86,'rim':.46,'thread':.595,
                 'graphite':.084,'carbon':.115,'inset':.051,'grille':.046,'tan':.39,'metal':.64,'piano':.062,'ink':.021}.get(name,.1)
        lit=pigment*(.48+.52*occlusion)
        materials.append(np.c_[lit,lit*np.clip(n[:,1],0,1)][triangles].mean(1))
        ids.append(triangles+offset);v.append(p);offset+=len(p)
scene=EmbreeScene()
TriangleMesh(scene,np.concatenate(v),np.concatenate(ids))
table=np.concatenate(materials)
C,S=np.cos(.623),np.sin(.623)
W,H=1536,640
x,y=np.meshgrid((np.arange(W)+.5)*2.32/W-.82,.98-(np.arange(H)+.5)*.98/H)
if code in ('c110','nsx'):x=-x
p=np.stack([x,-.267+C*y,-1.037+S*y],axis=-1).reshape(-1,3).astype('f4')
normal=np.array([0,-S,C],'f4')
ray=p-2*(p@normal)[:,None]*normal
ray/=np.linalg.norm(ray,axis=1,keepdims=True)
hit=scene.run(p,ray,query='INTERSECT')
distance=scene.run(p,ray,query='DISTANCE')
good=(hit>=0)&(distance>0)&(distance<1.2)
field=np.zeros((len(p),4),'f4')
field[good,:2]=table[hit[good]]
field[good,2]=distance[good]*(ray[good]@normal)
field[good,3]=1
field=gaussian_filter(field.reshape(H,W,4),(.83,.83,0))
Path("Game/Art/DashReturn"+code+".bin").write_bytes(np.uint8(np.round(np.clip(field,0,1)*255)).tobytes())
print('Windscreen hits',good.sum(),len(p),'return',field[:,:,:2].max(axis=(0,1)))
