"""Scatter deterministic subalpine stands onto the actual Pass and Peaks meshes.
Run from the repository root after building Pass.bin and Peaks.bin.
"""
from pathlib import Path
import struct
import numpy as np

art=Path('Game/Art')
road=(art/'Pass.bin').read_bytes()
n,ds,size,unit=struct.unpack_from('<ifif',road)
ground=np.frombuffer(road,offset=16+n*32,dtype='<f4').reshape(size+1,size+1)
raw=(art/'Peaks.bin').read_bytes()
w=struct.unpack_from('<i',raw)[0]
v=np.frombuffer(raw,dtype='<f4',offset=4).reshape(w,w,8)
ticks=v[0,:,0]
assert np.allclose(ticks,-v[:,0,2])
assert ticks[480]==-size*unit*.5 and ticks[672]==size*unit*.5

def interpolate(values,x,z):
    i=np.floor(x).astype('i4')
    j=np.floor(z).astype('i4')
    u=x-i
    v=z-j
    a,b,c,d=values[j,i],values[j,i+1],values[j+1,i],values[j+1,i+1]
    # Follow exactly the split used by Scenery.Grid.
    return np.where(u+v<=1,a*(1-u-v)+b*u+c*v,d*(u+v-1)+b*(1-v)+c*(1-u))

rng=np.random.default_rng(408182)
output=bytearray()
counts=[]
for a in range(-9,9):
    for b in range(-9,9):
        if -4<=a<4 and -4<=b<4:continue
        # Use smaller spacing close to the high-resolution valley, where
        # individual trees have a visible silhouette and an exposed trunk.
        cells=21 if max(abs(a+.5),abs(b+.5))<6 else 15
        i,j=np.mgrid[:cells,:cells]
        x=(a+(i.ravel()+rng.random(i.size))/cells)*192
        z=(b+(j.ravel()+rng.random(i.size))/cells)*192
        distance=np.maximum(abs(x),abs(z))
        inside=distance<size*unit*.5
        u=np.interp(x,ticks,np.arange(w))
        vj=np.interp(z,ticks,np.arange(w))
        h=interpolate(v[:,:,1],u,vj)
        sun=interpolate(v[:,:,6],u,vj)
        slope=interpolate(v[:,:,4],u,vj)
        if inside.any():
            gx=x[inside]/unit+size*.5
            gz=z[inside]/unit+size*.5
            h[inside]=interpolate(ground,gx,gz)
            main=ground[gz.astype(int),gx.astype(int)]
            dx=main-ground[gz.astype(int),gx.astype(int)+1]
            dz=main-ground[gz.astype(int)+1,gx.astype(int)]
            slope[inside]=1/np.sqrt(1+(dx*dx+dz*dz)/unit**2)
            sun[inside]=1
        patch=np.sin(x*.064+np.cos(z*.035)*2)+np.sin(z*.038-x*.031)+.55*np.sin(z*.092+x*.09)
        weather=np.sin(x*.021+z*.012)+np.cos(z*.029-.016*x)
        # Wind-stunted pines occupy sheltered ledges below the treeline. Avoid
        # a parallel row of same-height trunks at the top of steeper cuts.
        ledge=inside&(slope>.427)&(slope<=.62)&(patch+.53*weather>-.34)
        keep=(h>2.3)&(((slope>.62)&(patch+.45*weather>-.62))|ledge)
        keep&=rng.random(i.size)<np.clip((1710-distance)/440,0,1)
        if not keep.any():continue
        lift=np.clip((weather+2)/4,0,1)
        height=rng.uniform(13,25,i.size)*(.85+.26*lift)
        height*=np.where(ledge,np.clip(.41+1.64*(slope-.427),.41,.74),1.)
        # Test the mid-crown against the actual western ridge, including the
        # near slope and its transition to the DEM. Sheltered trees must not
        # glow like full-sun trees on the shaded cliff above the lake.
        if inside.any():
            px,pz=x[inside,None],z[inside,None]
            steps=np.geomspace(5,860,34)
            qx=px-.813*steps
            qz=pz-.582*steps
            near=np.maximum(abs(qx),abs(qz))<size*unit*.5
            blocker=interpolate(v[:,:,1],np.interp(qx,ticks,np.arange(w)),np.interp(qz,ticks,np.arange(w)))
            blocker[near]=interpolate(ground,qx[near]/unit+size*.5,qz[near]/unit+size*.5)
            horizon=np.max(blocker-.336*steps,axis=1)
            sun[inside]=np.clip(.5+(h[inside]+.63*height[inside]-horizon)*.095,0,1)
        # Use a soft transition across the crest for the taller crowns.
        kind=int(rng.integers(0,6))
        scale=rng.uniform(.9,1.36,i.size)*rng.choice([-1,1],i.size)
        tint=rng.uniform(1.35,2.24,i.size)*(.46+.54*sun)*(1.22 if kind<3 else .96)
        batch=np.column_stack((x,h-height*.066,-z,height,scale,tint))[keep]
        assert np.isfinite(batch).all()
        counts.append(len(batch))
        output.extend(struct.pack('<ii',kind,len(batch)))
        output.extend(batch.astype('<f4').tobytes())
print(f'{sum(counts)} trees in {len(counts)} stands, {len(output)} bytes')
(art/'Groves.bin').write_bytes(output)
