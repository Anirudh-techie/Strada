"""Bake a non-uniform height grid from the Mapzen elevation tile around Cortina."""
from pathlib import Path
import gzip,hashlib,struct
import numpy as np
from scipy.ndimage import map_coordinates,gaussian_filter
raw=Path('.cache/Cortina.hgt.gz').read_bytes()
assert hashlib.sha256(raw).hexdigest()=='e7b756c2026e98a80c2d1caf405869f7a91be333defeeb49dfa2a1e2b0eac523'
dem=np.frombuffer(gzip.decompress(raw),'>i2').reshape(3601,3601).astype('f4')
road=Path('Game/Art/Pass.bin').read_bytes()
n,ds,size,unit=struct.unpack_from('<ifif',road)
ground=np.frombuffer(road,offset=16+n*32,dtype='<f4').reshape(size+1,size+1)
def smooth(x):
    x=np.clip(x,0,1)
    return x*x*(3-2*x)
def noise(x,y,scale,rng):
    a=rng.standard_normal((256,256))
    return map_coordinates(a,[x/scale,y/scale],mode='grid-wrap',order=3)
# 9.33 m near the valley, widening to 40 m. Denser interpolation and surface
# variation improve silhouette continuity without increasing source DEM precision.
s=np.linspace(-384,384,1153,dtype='f4')
positions=s*14+np.sign(s)*np.clip(abs(s)-64,0,320)**2*.072
z,x=np.meshgrid(positions,positions,indexing='ij')
phi=np.deg2rad(-67.)
u=x*np.cos(phi)+z*np.sin(phi)
v=z*np.cos(phi)-x*np.sin(phi)
heights=map_coordinates(dem,[(47-46.54)*3600-v/30.87,(12.136-12)*3600+u/21.29],order=3)
def match_edge(a):
    return np.clip((a/unit+size/2),0,size)
extent=np.maximum(abs(x),abs(z))
edge=map_coordinates(ground,[match_edge(z),match_edge(x)],order=1)
rng=np.random.default_rng(9127)
transition=smooth((extent-897)/695)
# Preserve the topography of the mountain faces, with only the base rescaled and
# rotated into the fictional track coordinate system. Relief ratio is adjustable.
base=heights-1224
height=edge*(1-transition)+(base*1.055+38)*transition
height+=smooth((extent-924)/340)*(noise(x,z,63,rng)*6.3+noise(x,z,33,rng)*3.9+noise(x,z,156,rng)*10.8)
lift=smooth((extent-1050)/910)*smooth((height-360)/640)
height+=lift*(noise(x,z,41,rng)*4.2+noise(x,z,117,rng)*6.4)
height-=22*smooth((898-extent)/68)
height=np.maximum(-16,height)
dz,dx=np.gradient(height,positions,positions)
nl=np.stack([-dx,np.ones_like(dx),dz],axis=-1)
nl/=np.linalg.norm(nl,axis=-1,keepdims=True)
# Mountains occlude the fixed sun. Several samples also estimate sky accessibility
# along the slope to separate ridges and gorges in the distance.
def sample(a):return np.interp(a,positions,np.arange(len(positions)))
horizon=np.zeros_like(height)
for dist in np.geomspace(32,4900,58):
    other=map_coordinates(height,[sample(z-dist*.58168),sample(x-dist*.81342)],order=1,mode='nearest')
    horizon=np.maximum(horizon,(other-height)/dist)
# Match the 0.324 rad pitch used by the sky and directional key.
sun=smooth((np.tan(.324)+.047-horizon)/.094)
valley=np.zeros_like(height)
for blur in (2,5,13,28):
    low=gaussian_filter(height,blur*1.5)
    valley+=np.clip((height-low)/(blur*18),-1,1)
bake=np.stack([x,height,-z,nl[:,:,0],nl[:,:,1],nl[:,:,2],sun,np.clip(.72+.22*valley,.11,1)],axis=-1)
assert np.isfinite(bake).all()
Path('Game/Art/Peaks.bin').write_bytes(struct.pack('<I',len(s))+bake.astype('<f4').tobytes())
print('Alpine grid',height.shape,'bounds',positions[-1],'elevations',height.min(),height.max())
