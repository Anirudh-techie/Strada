"""Check the packed forest records and conservatism of ValleyCulling.cs."""
from pathlib import Path
import struct
import numpy as np

art=Path('Game/Art')
road=(art/'Pass.bin').read_bytes()
n,ds,size,unit=struct.unpack_from('<ifif',road)
ground=np.frombuffer(road,offset=16+n*32,dtype='<f4').reshape(size+1,size+1)
raw=(art/'Peaks.bin').read_bytes()
w=struct.unpack_from('<i',raw)[0]
peaks=np.frombuffer(raw,dtype='<f4',offset=4).reshape(w,w,8)
relief=np.fromfile(art/'CrownRelief.bin',dtype='u1').reshape(12,512,320,4)
assert np.all(relief[:,:,:,:3].std(axis=(1,2))>1)
assert np.min(relief[:,:,:,3])>=176
tile=np.fromfile(art/'HighForest.bin',dtype='u1').reshape(1024,1024,2)
assert np.allclose(tile.mean(axis=(0,1))/255,[.531,.307],atol=.01)

data=(art/'Groves.bin').read_bytes()
offset=0
batch=[]
while offset<len(data):
    kind,count=struct.unpack_from('<ii',data,offset)
    offset+=8
    assert 0<=kind<6 and 0<count<=441
    batch.append(np.frombuffer(data,offset=offset,dtype='<f4',count=count*6).reshape(-1,6))
    offset+=count*24
assert len(data)==offset
tx,ty,tz,height,width,tint=np.vstack(batch).T
assert np.all((tint>0)&(height>2)&(height<34)&(abs(width)>.5))
extent=np.maximum(abs(tx),abs(tz))
assert np.min(extent)>=768 and np.max(extent)<=1710

def interpolate(values,x,z):
    i=x.astype(int)
    j=z.astype(int)
    u=x-i
    v=z-j
    a,b,c,d=values[j,i],values[j,i+1],values[j+1,i],values[j+1,i+1]
    return np.where(u+v<=1,a*(1-u-v)+b*u+c*v,d*(u+v-1)+b*(1-v)+c*(1-u))

inner=extent<unit*size*.5
y=np.empty_like(ty)
y[inner]=interpolate(ground,tx[inner]/unit+size*.5,-tz[inner]/unit+size*.5)
ticks=peaks[0,:,0]
u=np.interp(tx[~inner],ticks,np.arange(w))
v=np.interp(-tz[~inner],ticks,np.arange(w))
y[~inner]=interpolate(peaks[:,:,1],u,v)
assert np.all((y>ty)&(abs(y-height*.066-ty)<.001))
print(f'{len(batch)} stands, {len(tx)} trees. All trunk bases are within the visible terrain.')

# Evaluate every fine vertex against the two coarse triangles covering it.
step=8
def expand(grid):
    u,v=np.meshgrid(np.arange(step+1)/step,np.arange(step+1)/step)
    u,v=u.astype('f4'),v.astype('f4')
    a,b,c,d=(block[:,:,None,None] for block in
             (grid[:-1,:-1],grid[:-1,1:],grid[1:,:-1],grid[1:,1:]))
    return np.where(u+v<=1,a*(1-u-v)+b*u+c*v,d*(u+v-1)+b*(1-v)+c*(1-u))
fine=np.lib.stride_tricks.sliding_window_view(ground,(step+1,step+1))[::step,::step]
grid=ground[::step,::step]
drop=np.zeros_like(grid)
error=np.max(expand(grid)-fine,axis=(2,3))
for x in (0,1):
    for z in (0,1):
        sub=drop[z:z+len(grid)-1,x:x+len(grid)-1]
        np.maximum(sub,error,out=sub)
minimum=(fine-expand(grid-(drop+.32))).min()
assert minimum>.319
print(f'{ground.size} ground samples. Minimum clearance over the occlusion mesh {minimum:.4f} m.')
