"""Run after Blender's cockpit.py. Hemispherical accessibility over two cavity radii."""
import json, struct
from pathlib import Path
import numpy as np
from embreex.rtcore_scene import EmbreeScene
from embreex.mesh_construction import TriangleMesh

import sys
target=Path('Game/Art')/((sys.argv[1] if len(sys.argv)>1 else 'SportCockpit')+'.glb')
blob=target.read_bytes()
end=20+struct.unpack_from('<I',blob,12)[0]
g=json.loads(blob[20:end])
buf=bytearray(blob[end+8:])
scene=EmbreeScene()
def read(i):
    acc=g['accessors'][i]
    view=g['bufferViews'][acc['bufferView']]
    offset=view.get('byteOffset',0)+acc.get('byteOffset',0)
    n=3 if acc['type']=='VEC3' else 1
    return np.frombuffer(buf,{5123:'<u2',5125:'<u4',5126:'<f4'}[acc['componentType']],acc['count']*n,offset).copy().reshape(-1,3)

parts=[]
for o in g['nodes']:
    assert set(o)<=set(['name','mesh'])
    for part in g['meshes'][o['mesh']]['primitives']:
        a=part['attributes']
        assert 'COLOR_0' not in a, 'Re-export the source from Blender first'
        pts=read(a['POSITION'])
        TriangleMesh(scene,pts,read(part['indices']).astype('i4'))
        parts.append((a,pts,read(a['NORMAL'])))
p=np.concatenate([v[1] for v in parts])
n=np.concatenate([v[2] for v in parts])
t=np.cross(n,np.eye(3,dtype='f4')[np.argmin(abs(n),axis=1)])
t/=np.maximum(.001,np.linalg.norm(t,axis=1,keepdims=True))
b=np.cross(n,t)
rng=np.random.default_rng(11517)
phase=rng.random((len(n),1),dtype='f4')*6.283185
blocked=np.zeros(len(n))
base=p+.00016*n
for j in range(80):
    angle=phase+j*2.39996
    v=(j+.5)/80
    ray=n*np.float32(np.sqrt(1-v))+(t*np.cos(angle)+b*np.sin(angle))*np.float32(np.sqrt(v))
    d=scene.run(base,ray,query='DISTANCE')
    blocked+=(.63*np.clip(1-d/.048,0,1)+.37*np.clip(1-d/.238,0,1))/80
tone=np.clip(1-1.36*blocked,.126,1)
offset=0
for a,points,_ in parts:
    count=len(points)
    val=np.full((count,4),255,'u1')
    val[:,:3]=np.round(tone[offset:offset+count,None]*255).astype('u1')
    offset+=count
    view=len(g['bufferViews'])
    g['bufferViews'].append(dict(buffer=0,byteOffset=len(buf),byteLength=val.nbytes,target=34962))
    buf.extend(val.tobytes())
    a['COLOR_0']=len(g['accessors'])
    g['accessors'].append(dict(bufferView=view,componentType=5121,count=count,type='VEC4',normalized=True))
g['buffers'][0]['byteLength']=len(buf)
doc=json.dumps(g,separators=(',',':')).encode()
doc+=b' '*(-len(doc)%4)
target.write_bytes(struct.pack('<4sIII4s',b'glTF',2,28+len(doc)+len(buf),len(doc),b'JSON')+doc+struct.pack('<I4s',len(buf),b'BIN\0')+buf)
print(len(p),'vertices, ambient accessibility',np.percentile(tone,[5,50,95]))
