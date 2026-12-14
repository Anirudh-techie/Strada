"""Bake a seamless square kilometre of forest from the original Poly Haven
meshes. A directional shadow field and sky accessibility preserve crown-scale
lighting past the last individually rendered tree on the distant ridges.
"""
import numpy as np
from scipy.ndimage import maximum_filter,gaussian_filter
from pathlib import Path
import timberline as t

rng=np.random.default_rng(25164)
# One metre per pixel on the game XZ plane. Camera rotations never change
# the location, species, shadow or height of the subpixel crowns.
size=1024
grid=np.zeros((size,size),dtype='f4')
for key in ('fir_tree_01','pine_tree_01'):
    t.tree(key)
    for model in t.d['meshes']:
        xyz=np.vstack([t.get(pr['attributes']['POSITION']) for pr in model['primitives']])
        width=65
        crown=np.zeros((width,width),dtype='f4')
        norm=np.max(xyz[:,1])
        x=np.clip(np.rint(32+xyz[:,0]*80/norm).astype(int),0,width-1)
        z=np.clip(np.rint(32+xyz[:,2]*80/norm).astype(int),0,width-1)
        np.maximum.at(crown,(z,x),xyz[:,1]/norm)
        crown=gaussian_filter(maximum_filter(crown,3),.65)
        # A field of trees with independently sampled age, aspect and azimuth.
        n=4750
        px,pz=rng.integers(0,size,(2,n))
        h=rng.uniform(9.3,24.2,(n,1))
        sx,sz=rng.uniform(.84,1.24,(2,n,1))*h
        yaw=rng.uniform(0,np.pi*2,(n,1))
        c,s=np.cos(yaw),np.sin(yaw)
        dz,dx=np.mgrid[-10:11,-10:11].reshape(2,-1)
        u=np.clip(np.rint(32+(dx*c-dz*s)*80/sx).astype(int),0,width-1)
        v=np.clip(np.rint(32+(dx*s+dz*c)*80/sz).astype(int),0,width-1)
        np.maximum.at(grid,((pz[:,None]+dz)%size,(px[:,None]+dx)%size),crown[v,u]*h)
        print(key,model['name'],flush=True)

# A soft shadow and horizon at the same azimuth as the directional light.
grid=gaussian_filter(grid,.57,mode='wrap')
blocker=np.full_like(grid,-50.)
for d in range(1,72):
    other=np.roll(grid,(-round(.582*d),round(.813*d)),axis=(0,1))
    blocker=np.maximum(blocker,other-grid-d*.336)
sun=np.clip(.64-.31*blocker,0,1)
local=gaussian_filter(grid,6.,mode='wrap')
open_sky=np.clip(.51+(grid-local)*.071,0,1)
bake=np.stack([open_sky,sun],axis=-1)
assert np.isfinite(bake).all()
print('average openness and direct light',bake.mean(axis=(0,1)),flush=True)
Path('Game/Art/HighForest.bin').write_bytes(np.rint(bake*255).astype('u1').tobytes())
