"""Bake cosine-weighted short-range occlusion into the CC0 coupe mesh."""
import struct, json
import numpy as np
from pathlib import Path
from scipy.spatial.transform import Rotation
from embreex.rtcore_scene import EmbreeScene
from embreex.mesh_construction import TriangleMesh

raw=Path('.cache/yellow.glb').read_bytes()
end=20+struct.unpack_from('<I',raw,12)[0]
data=json.loads(raw[20:end])
buf=bytearray(raw[end+8:])
def read(i):
    a=data['accessors'][i]
    ofs=data['bufferViews'][a['bufferView']].get('byteOffset',0)+a.get('byteOffset',0)
    n={'VEC3':3,'SCALAR':1}[a['type']]
    return np.frombuffer(buf,dtype={5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']],count=a['count']*n,offset=ofs).reshape(-1,n).copy()
from bonnet import resurface,replaced
resurface(data,buf,read)
rays,dirs,regions=[],[],[]
scene=EmbreeScene()
def add(index,m):
    node=data['nodes'][index]
    local=np.eye(4)
    local[:3,:3]=Rotation.from_quat(node.get('rotation',[0,0,0,1])).as_matrix()*np.array(node.get('scale',[1,1,1]))
    local[:3,3]=node.get('translation',[0,0,0])
    m=m@local
    if 'mesh' in node:
        for prim in data['meshes'][node['mesh']]['primitives']:
            attrs=prim['attributes']
            p=(read(attrs['POSITION'])@m[:3,:3].T+m[:3,3]).astype(np.float32)
            n=read(attrs['NORMAL'])@np.linalg.inv(m[:3,:3])
            n/=np.maximum(1e-8,np.linalg.norm(n,axis=1,keepdims=True))
            i=read(prim['indices']).reshape(-1,3).astype('i4')
            if not node['name'].startswith(replaced):TriangleMesh(scene,p,i)
            rays.append(p)
            dirs.append(n.astype(np.float32))
            regions.append((attrs,len(p),node['name']))
    for child in node.get('children',[]):add(child,m)
for j in data['scenes'][0]['nodes']:add(j,np.eye(4))
p=np.concatenate(rays);n=np.concatenate(dirs)
rng=np.random.default_rng(772)
base=p+.0021*n
t=np.cross(n,np.roll(np.eye(3,dtype='f4')[np.argmin(abs(n),axis=1)],0,axis=0))
t=t/np.maximum(.001,np.linalg.norm(t,axis=1,keepdims=True))
b=np.cross(n,t)
phase=rng.random((len(n),1),dtype='f4')*6.283185
ao=np.zeros(len(p))
print('baking',len(p),'vertices',flush=True)
for j in range(128):
    angle=phase+j*2.39996
    f=(j+.5)/128
    direction=n*np.float32(np.sqrt(1-f))+(t*np.cos(angle)+b*np.sin(angle))*np.float32(np.sqrt(f))
    dis=scene.run(base,direction,query='DISTANCE')
    ao+=np.clip(1-dis/.52,0,1)**1.7/128
start=0
for attrs,count,name in regions:
    weight=1-np.clip(ao[start:start+count],0,.93)*.87
    start+=count
    if name=='Sculpted widebody shell':
        from scipy.spatial import cKDTree
        coords=p[start-count:start]
        normals=n[start-count:start]
        tree=cKDTree(coords)
        filtered=weight.copy()
        for j in range(0,count,4096):
            batch=slice(j,j+4096)
            dist,k=tree.query(coords[batch],k=26)
            kernel=np.exp(-.5*(dist/.039)**2-((weight[batch,None]-weight[k])/.117)**2)
            kernel*=np.clip((normals[batch,None]*normals[k]).sum(2),0,1)**6
            filtered[batch]=(weight[k]*kernel).sum(1)/kernel.sum(1)
        weight=filtered
    val=np.full((count,4),255,dtype='u1')
    val[:,:3]=np.round(weight[:,None]*255).astype('u1')
    i=len(data['bufferViews'])
    data['bufferViews'].append(dict(buffer=0,byteOffset=len(buf),byteLength=val.nbytes,target=34962))
    buf.extend(val.tobytes())
    attrs['COLOR_0']=len(data['accessors'])
    data['accessors'].append(dict(bufferView=i,componentType=5121,count=count,type='VEC4',normalized=True))
    if 'shell' in name or 'rear windscreen' in name:print(name,np.percentile(weight,[0,20,50,90,100]))
data['buffers'][0]['byteLength']=len(buf)
jsondata=json.dumps(data,separators=(',',':')).encode()
jsondata+=b' '*(-len(jsondata)%4)
Path('Game/Art/RS.glb').write_bytes(struct.pack('<4sIII4s',b'glTF',2,28+len(jsondata)+len(buf),len(jsondata),b'JSON')+jsondata+struct.pack('<I4s',len(buf),b'BIN\0')+buf)
