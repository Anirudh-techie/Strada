"""Pack desktop bodies with the original smooth normals, baked AO and texture maps."""
from pathlib import Path
import io,struct,gzip
from collections import defaultdict
import numpy as np
base=Path(__file__).resolve().parents[1]
out=base/'Web/dist'
out.mkdir(exist_ok=True)
def integer(f):
    return struct.unpack('<i',f.read(4))[0]
def data(f,n,cols):
    return np.fromfile(f,'<f4',n*cols).reshape(-1,cols)
def text(f):
    n=f.read(1)[0]
    if n&128:n=(n&127)+128*f.read(1)[0]
    return f.read(n).decode()
def road(code,groups):
    with (base/'Game/Art'/(code+'.bin')).open('rb') as f:
        assert f.read(4)==b'CAR1'
        shape=data(f,10,1).ravel()
        images=[f.read(integer(f)) for _ in range(integer(f))]
        for _ in range(integer(f)):
            mat=text(f)
            tex,hub,n,ni=struct.unpack('<4i',f.read(16))
            p=data(f,n,3)
            normal=data(f,n,3)
            uv=data(f,n,2)
            ao=np.fromfile(f,'u1',n)
            index=np.fromfile(f,'<u4',ni).reshape(-1,3)[:,::-1]
            if mat in ('cabin','leather'):continue
            groups[hub,mat,tex].append((p,normal,uv,ao,index))
    return images

def porsche(groups):
    shell=base/'.cache/shells/rs.shell'
    names={'paint':'paint','glass':'glass','rearoptics':'rear','diode':'drl','tyre':'rubber','tailpipe':'pipe','rotor':'disc','silvered':'chrome','weave':'weave','lightcover':'lens','valance':'charcoal','forged':'forged','b5100b':'stop','d71d18':'caliper','92999d':'silver','a4a3a0':'chrome','3b3b3c':'metal','cad3d9':'reflector','b6a078':'metal'}
    with shell.open('rb') as f,shell.with_suffix('.normals').open('rb') as g:
        while f.tell()<shell.stat().st_size:
            label=text(f).strip()
            hub,n,ni=struct.unpack('<3i',f.read(12))
            p=data(f,n,3)
            normal=data(g,n,3)
            index=np.fromfile(f,'<u4',ni).reshape(-1,3)
            kind=label.split('|')[-1].split('/')[-1].split('.')[0]
            if kind=='ffffff':continue # shadow-only mesh
            mat=names.get(kind,'polymer')
            groups[hub,mat,-1].append((p,normal,np.zeros((n,2)),np.full(n,255,'u1'),index))
    return []

for code in ['rs','r35','nsx','c110','c7']:
    groups=defaultdict(list)
    pics=porsche(groups) if code=='rs' else road(code,groups)
    buf=io.BytesIO()
    def write(*numbers):buf.write(struct.pack('<%di'%len(numbers),*numbers))
    write(len(pics))
    for pic in pics:
        write(len(pic));buf.write(pic)
    write(len(groups))
    count=0
    for (hub,mat,tex),items in groups.items():
        pos,norm,uv,ao,ind=zip(*items)
        offset=np.cumsum([0]+[len(v) for v in pos])
        ids=np.concatenate([f+i for f,i in zip(ind,offset)]).ravel()
        norm=np.concatenate(norm)
        norm/=np.maximum(1e-7,np.linalg.norm(norm,axis=1,keepdims=True))
        pos=np.concatenate(pos)
        assert abs(pos).max()<3.27
        uv=np.concatenate(uv) if tex>=0 else np.zeros((len(pos),2))
        assert abs(uv).max()<7.99
        write(hub,tex,len(pos),len(ids),len(mat))
        buf.write(mat.encode())
        # 0.1 mm position quantization. Preserve seam splits authored in Blender.
        for field in (pos*10000,norm*32767,uv*4096):
            buf.write(field.round().astype('<i2').tobytes())
        buf.write(np.concatenate(ao).tobytes())
        buf.write(ids.astype('<u2' if len(pos)<=65535 else '<u4').tobytes())
        count+=len(ids)//3
    packed=gzip.compress(buf.getvalue(),compresslevel=3,mtime=0)
    (out/(code+'-body.bin')).write_bytes(packed)
    print(code,count,len(packed),flush=True)


# Read only the geometry and first UV set. The offline page supplies the original
# albedo atlases separately, avoiding embedded copies of unused texture channels.
import json
def plant(source,idx):
    with (base/'Game/Art'/(source+'.glb')).open('rb') as f:
        f.seek(12)
        length,kind=struct.unpack('<2I',f.read(8));doc=json.loads(f.read(length))
        f.read(8);body=f.read()
    attrs=doc['meshes'][idx]['primitives'][0]
    def read(key,width):
        a=doc['accessors'][attrs['indices'] if key=='index' else attrs['attributes'][key]]
        v=doc['bufferViews'][a['bufferView']]
        dtype={5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[a['componentType']]
        size=np.dtype(dtype).itemsize
        return np.ndarray((a['count'],width),dtype,body,offset=v.get('byteOffset',0)+a.get('byteOffset',0),strides=(v.get('byteStride',size*width),size))
    p=read('POSITION',3)
    uv=read('TEXCOORD_0',2)
    i=read('index',1)
    if source=='shrub_01':
        # The scanned collection contains a row of bushes. Instance only the one at the origin.
        i=i.reshape(-1,3)
        i=i[p[i,0].min(axis=1)>-.166]
    buf.write(struct.pack('<ii',len(p),i.size))
    for a in [p,read('NORMAL',3),uv]:buf.write(a.astype('<f4').tobytes())
    buf.write(i.astype('<u4').tobytes())
buf=io.BytesIO()
for source,idx in [('grass_medium_01',3),('grass_medium_01',11),('shrub_01',0),('rock_moss_set_01',0),('rock_moss_set_01',2),('rock_face_01',0),('flower_heliophila',2)]:
    plant(source,idx)
(out/'ground.bin').write_bytes(buf.getvalue())
