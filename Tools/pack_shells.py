"""Bake compact, static material groups for the ghost and browser renderer."""
from collections import defaultdict
import pathlib, struct
import numpy as np
import fast_simplification
out=pathlib.Path('Game/Ghosts')
out.mkdir(exist_ok=True)
def material(label):
    name=label.split('|')[0]
    if name in ('cabin','leather','felt') or '||ffffff' in label:return -1
    if name=='paint' or '/paint.gdshader' in label:return 0
    if 'glass' in label or 'glazing' in label:return 1
    if 'rubber' in label or 'tire' in label:return 2
    if name in ('red','tail','brake','stop') or 'rearoptics' in label or 'red tail' in label:return 3
    if any(t in label for t in ['chrome','mirror','alloy','silver','polished','metal','steel','forged','tip','pipe']):return 4
    if name in ('lens','optic') or 'headlight' in label:return 5
    return 6
for source in pathlib.Path('.cache/shells').glob('*.shell'):
    groups=defaultdict(list)
    with source.open('rb') as f:
        while prefix:=f.read(1):
            while prefix[0]&128:prefix=f.read(1)
            mat=material(f.readline().decode().strip())
            corner,nv,ni=struct.unpack('<3i',f.read(12))
            vertices=np.fromfile(f,'<f4',nv*3).reshape(-1,3)
            index=np.fromfile(f,'<i4',ni).reshape(-1,3)
            if mat>=0: groups[corner,mat].append((vertices,index))
    count=0
    with (out/(source.stem+'.bin')).open('wb') as f:
        for (corner,mat),parts in sorted(groups.items()):
            ends=np.cumsum([0]+[len(v) for v,i in parts])
            v=np.concatenate([v for v,i in parts])
            i=np.concatenate([i+offset for offset,(_,i) in zip(ends,parts)])
            v,mapping=np.unique(v.round(5),axis=0,return_inverse=True)
            i=mapping.ravel()[i].astype('i4')
            target=max(240,min(37000 if mat==0 else 6500,int(len(i)*.42)))
            if len(i)>target:
                v,i=fast_simplification.simplify(v,i,target_count=target,agg=6)
            f.write(struct.pack('<4i',corner,mat,len(v),i.size))
            f.write(v.astype('<f4').tobytes());f.write(i.astype('<i4').tobytes())
            count+=len(i)
    print(source.stem,count,flush=True)
