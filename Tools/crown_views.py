"""Render sixteen aligned colour and surface layers from each near-tree mesh."""
import ctypes as c
import struct, numpy as np
from pathlib import Path
from PIL import Image
from concurrent.futures import ThreadPoolExecutor
class Mesh(c.Structure):
    _fields_=[('n',c.c_int),('ni',c.c_int)]+[(s,c.c_void_p) for s in ['p','norm','uv','idx']]
lib=c.CDLL(str(Path('.cache/CrownViews.dll').resolve()))
lib.bake.argtypes=[c.POINTER(Mesh),c.c_void_p,c.c_int,c.c_float,c.c_float,c.c_int,c.c_int,c.c_void_p]
lib.bake.restype=None
sprig=np.ascontiguousarray(Image.open('Game/Art/sprig.png').convert('RGBA'),dtype='u1')
width,height,count=320,448,16
with open('Game/Art/Conifers.bin','rb') as f,open('Game/Art/CrownViews.bin','wb') as out:
    out.write(struct.pack('<iii',width,height,count))
    for model in range(6):
        size=struct.unpack('<f',f.read(4))[0]
        memory=[]
        meshes=(Mesh*2)()
        for part in range(2):
            n,ni=struct.unpack('<ii',f.read(8))
            arrays=[np.fromfile(f,t,k) for t,k in [('<f4',3*n),('<f4',3*n),('<f4',2*n),('<i4',ni)]]
            assert len(arrays[-1])==ni and arrays[-1].max()<n
            meshes[part]=Mesh(n,ni,*(a.ctypes.data for a in arrays))
            memory+=arrays
        def render(i):
            dst=np.zeros((2,height,width,4),dtype='u1')
            lib.bake(meshes,sprig.ctypes.data,len(sprig),size,2*np.pi*i/count,width,height,dst.ctypes.data)
            return dst
        with ThreadPoolExecutor(6) as pool:
            images=np.stack(list(pool.map(render,range(count))))
        coverage=images[:,0,:,:,3].mean((1,2))/255
        assert coverage.min()>.008 and coverage.max()<.65
        print('Tree',model,'silhouette area',np.round(coverage[[0,4,8,12]],3),flush=True)
        out.write(images.tobytes())
    assert not f.read()
