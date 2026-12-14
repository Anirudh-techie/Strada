"""Project the Poly Haven canopy geometry in the exact space used by bake_canopy.py.

Build an RGB + A field per species. R,G encode a normal in silhouette space,
B the front of the crown relative to its pivot and A a skylight estimate.
These data drive lighting and parallax on the Cycles canopy renders.
"""
from pathlib import Path
import numpy as np
from scipy.ndimage import gaussian_filter, maximum_filter, distance_transform_edt
import timberline as t

height,width=512,320
catalogue=[('fir_tree_01','Fir'),('pine_tree_01','Scots'),
           ('fir_sapling_medium','Spruce'),('pine_sapling_medium','Pinus')]

def project(primitives):
    boxes=[t.d['accessors'][pr['attributes']['POSITION']] for pr in primitives]
    # Camera at y=-80, looking in Blender +Y (glTF -Z), centre at 49% of frame.
    extent=max(max(box['max'][1], 3.2*abs(box['min'][0]),3.2*abs(box['max'][0])) for box in boxes)*1.02
    size=height/extent
    front=np.full((height,width),-height,dtype='f4')
    density=np.zeros_like(front)
    for pr in primitives:
        xyz=t.get(pr['attributes']['POSITION'])
        px=np.clip((xyz[:,0]*size+width*.5).astype('i4'),0,width-1)
        py=np.clip((.99*height-xyz[:,1]*size).astype('i4'),0,height-1)
        np.maximum.at(front,(py,px),xyz[:,2]*size)
        np.add.at(density,(py,px),1.)
    # Fill gaps between the fine needles and fit a smooth envelope to each spray.
    solid=front>-height
    gap,idx=distance_transform_edt(~solid,return_indices=True)
    z=np.maximum(maximum_filter(front,5),front[tuple(idx)])
    z*=np.clip(1-(gap-1)/13,0,1)
    detail=gaussian_filter(z,3.5)
    mass=gaussian_filter(z,11)
    gy,gx=np.gradient(detail*.26+mass*.74)
    # Orient the crown surface towards the sky. Include a radial term so side
    # lighting is still visible when the texture resolves to only a dozen pixels.
    rx=np.arange(width)/width-.5
    d=np.maximum(.04,np.sqrt(rx*rx+(mass/width)**2))
    normal=t.normalized(np.stack([-.44*gx+.58*rx/d,.35*gy+.68,.51+.38*mass/width/d],axis=2))
    bulk=gaussian_filter(density,10)
    shadow=bulk/(np.percentile(bulk[solid],85)+.001)
    open_sky=.7+.30*np.clip(1.28-shadow*.74+(.024*(detail-mass)),0,1)
    channels=np.stack([.5+.5*normal[:,:,0],.5+.5*normal[:,:,1],.5+detail/height*1.47,open_sky],axis=-1)
    assert np.isfinite(channels).all()
    return np.round(np.clip(channels,0,1)*255).astype('u1')

if __name__=='__main__':
    data=bytearray()
    for key,label in catalogue:
        t.tree(key)
        for i,model in enumerate(sorted(t.d['nodes'],key=lambda item:item['name'])):
            pr=t.d['meshes'][model['mesh']]['primitives']
            q=project(pr)
            print(label+str(i),model['name'],'depth range',q[:,:,2].min(),q[:,:,2].max(),flush=True)
            data.extend(q.tobytes())
    assert len(data)==width*height*12*4
    Path('Game/Art/CrownRelief.bin').write_bytes(data)
