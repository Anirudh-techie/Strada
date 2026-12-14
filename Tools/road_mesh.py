"""Access licensed glTF downloads in their original mesh coordinates and in metres."""
from pathlib import Path
import numpy as np
import json, struct
from scipy.spatial.transform import Rotation
root=Path('.cache/coupes')
class Model:
    def __init__(self,key):
        self.key=key
        raw=(root/(key+'.glb')).read_bytes()
        end=20+struct.unpack_from('<I',raw,12)[0]
        self.g=g=json.loads(raw[20:end])
        self.buf=memoryview(raw)[end+8:]
        self.mat=g.get('materials',[])
        self.names=[m.get('name','') for m in self.mat]
        self.objects=[]
        def process(i,T,parent):
            node=g['nodes'][i]; name=node.get('name','?')
            if 'matrix' in node:local=np.array(node['matrix']).reshape((4,4)).T
            else:
                local=np.eye(4)
                local[:3,:3]=Rotation.from_quat(node.get('rotation',[0,0,0,1])).as_matrix()@np.diag(node.get('scale',[1.]*3))
                local[:3,3]=node.get('translation',[0.]*3)
            t=T@local
            if 'mesh' in node:
                mesh=g['meshes'][node['mesh']]
                for prim in mesh['primitives']:
                    attrs=prim['attributes']
                    v=self.read(attrs['POSITION'])@t[:3,:3].T+t[:3,3]
                    if 'indices' in prim:ix=self.read(prim['indices']).astype('i4').reshape(-1,3)
                    else:ix=np.arange(len(v)).reshape(-1,3)
                    if np.linalg.det(t[:3,:3])<0:ix=ix[:,::-1]
                    normal=self.read(attrs['NORMAL'])@np.linalg.inv(t[:3,:3]) if 'NORMAL' in attrs else np.zeros_like(v)
                    normal/=np.maximum(1e-9,np.linalg.norm(normal,axis=1,keepdims=True))
                    uv=self.read(attrs['TEXCOORD_0']) if 'TEXCOORD_0' in attrs else np.zeros((len(v),2))
                    self.objects.append((prim.get('material',0),name,parent,v,normal,ix,uv))
            for k in node.get('children',[]):process(k,t,name)
        for i in g['scenes'][g.get('scene',0)]['nodes']:process(i,np.eye(4),'')
    def read(self,i):
        g=self.g
        a=g['accessors'][i];v=g['bufferViews'][a['bufferView']]
        dim={'VEC2':2,'VEC3':3,'VEC4':4,'SCALAR':1}[a['type']]
        dtype=np.dtype({5121:'u1',5122:'<i2',5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']])
        x=np.ndarray((a['count'],dim),dtype,buffer=self.buf,offset=a.get('byteOffset',0)+v.get('byteOffset',0),strides=(v.get('byteStride',dim*dtype.itemsize),dtype.itemsize))
        return x/np.iinfo(dtype).max if a.get('normalized') else x
    def summary(self):
        def fmt(v):return ' '.join('%g'%x for x in v.round(3))
        print(self.g['asset'].get('extras',{}))
        for k,m in enumerate(self.mat):
            p=m.get('pbrMetallicRoughness',{})
            ids=[i for i,o in enumerate(self.objects) if o[0]==k]
            if not ids:continue
            v=np.concatenate([self.objects[i][3] for i in ids])
            print(k,self.names[k][:35],len(ids),len(v),fmt(v.min(0)),'/',fmt(v.max(0)),fmt(np.array(p.get('baseColorFactor',[1,1,1,1]))),p.get('baseColorTexture',{}).get('index',''),m.get('alphaMode',''))
if __name__=='__main__':
    import sys
    for k in sys.argv[1:]:
        m=Model(k)
        m.summary()
        for j,(mat,name,parent,v,n,t,u) in enumerate(m.objects):
            print(j,name[:41],parent[:24],mat,len(t),*(round(x,3) for x in [*v.min(0),*v.max(0)]))
