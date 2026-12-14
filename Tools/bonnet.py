"""Resurface the front clip of the yellow coupe before the visibility bake."""
import numpy as np
from scipy.spatial import Delaunay
from scipy.ndimage import gaussian_filter
from scipy.interpolate import RectBivariateSpline

# All parts below would intersect the new skin or leave baked shadows on it.
replaced=('Rear engine grille','Rear quarter brake cooling inlet','Wing endplate','Wheel wake blade','Front bumper dive plane',
          'Mirror glass','Mirror mounting arm','Carbon mirror housing','Front radiator woven',
          'Front carbon intake upper lip','Front splitter edge','Front full width dark intake',
          'Front intake sculpted divider','Continuous red taillight','Rear lamp dark housing','Outer lower taillight ribbon',
          'Rear smoked outer','Rear bumper reflector','Rear license plate base','Rear plate legend',
          'Rear model designation','Rear Porsche lettering','Door shutline','GT3 RS side decal',
          'Exposed carbon hood','Carbon hood extractor','Hood panel seam','Hood vertical guide',
          'Hood yellow accent','Porsche hood crest','Radiator airflow bridge','Front fender vent',
          'Front fender louver','Day running','Daylight black','Headlamp LED perimeter','Oval headlamp outer trim')

def step(a,b,x):
    t=np.clip((x-a)/(b-a),0,1)
    return t*t*(3-2*t)

def resurface(data,buf,read):
    def store(val,kind,component=5126,index=False):
        val=np.ascontiguousarray(val,dtype='<u4' if index else '<f4')
        view=len(data['bufferViews'])
        buf.extend(b'\0'*(-len(buf)%4))
        data['bufferViews'].append(dict(buffer=0,byteOffset=len(buf),byteLength=val.nbytes,target=34963 if index else 34962))
        buf.extend(val.tobytes())
        acc=dict(bufferView=view,componentType=component,count=len(val),type=kind)
        if kind=='VEC3':
            acc.update(min=val.min(axis=0).tolist(),max=val.max(axis=0).tolist())
        data['accessors'].append(acc)
        return len(data['accessors'])-1
    mesh=next(node['mesh'] for node in data['nodes'] if node['name']=='Sculpted widebody shell')
    prim=data['meshes'][mesh]['primitives'][0]
    attr=prim['attributes']
    scale=np.array([-.964,.982,-.993])
    offset=np.array([0,.001,-.205])
    p=read(attr['POSITION'])*scale+offset
    n=read(attr['NORMAL']).astype(float)
    f=read(prim['indices']).astype('i4').reshape(-1,3)
    # Keep the ring shared with the wheel arches and nose. The first seven
    # stations include UV splits and a 3 mm sliver at the bumper transition.
    mid=np.flatnonzero((abs(p[:,0])<1e-5)&(p[:,1]>.55)&(n[:,1]>.72)&(p[:,2]<-.68))[7:]
    rows=mid[:,None]+np.arange(-10,11)
    skin=np.isin(f,rows).all(1)
    assert skin.sum()==40*(len(mid)-1) and not (np.isin(f,rows[1:-1,1:-1]).any(1)&~skin).any()
    source=p[rows]
    # The original model's flat wheel tub spans the entire car just below
    # the bonnet. Provide radiator clearance over the unoccupied centre.
    x,y,z=p.T
    p[:,1]-=.087*step(.63,.47,abs(x))*step(.39,.64,y)*step(-1.14,-1.39,z)*step(-2.19,-2.04,z)*step(-.1,-.72,n[:,1])
    u=np.arange(21)
    # The donor has extra control rows only 3 to 9 mm apart. Interpolation
    # by row number folds the skin back on itself and breaks the reflections.
    v=(p[mid,2]-p[mid[0],2])/.019
    uf=np.linspace(0,20,20*11+1)
    vf=np.linspace(0,v[-1],(len(mid)-1)*3+1)
    a,b=np.meshgrid(uf,vf)
    hull=np.stack([RectBivariateSpline(v,u,source[:,:,i])(vf,uf) for i in range(3)],axis=-1)
    inside=(a>0)&(a<20)&(b>0)&(b<v[-1])
    blend=step(0,1.7,np.minimum(a,20-a))*step(0,5,np.minimum(b,v[-1]-b))
    x,y,z=hull.transpose(2,0,1)
    # Suppress the centreline cusp and ripples at the original loft stations.
    y+=blend*(gaussian_filter(y,(3.1,6.5))-y)
    # Twin swept radiator outlets, with a rolled outer lip, a rising exit
    # ramp and an inset grille. Coordinates are in metres before the arch warp.
    q=np.clip((z+2.012)/.552,0,1)
    d=np.abs(np.abs(x)-(.288+.009*q))-(.144+.037*q)
    t=np.abs(z+1.736)-.276
    r=.046
    sdf=np.hypot(np.maximum(0,d+r),np.maximum(0,t+r))+np.minimum(np.maximum(d+r,t+r),0)-r
    h=step(-.025,.006,sdf)*(1-step(.006,.056,sdf))
    y+=.010*h*(.62+.38*q)
    y-=step(.003,-.036,sdf)*(.005+.052*step(0,.74,q))
    y+=.0065*np.exp(-(x/.085)**2)*step(-2.18,-1.93,z)*step(-1.08,-1.47,z)
    assert np.all(np.diff(z[:,12:-12],axis=0)>0), 'fold in loft'
    dv,du=np.gradient(hull,axis=(0,1))
    norms=np.cross(du,dv)*scale
    norms/=np.linalg.norm(norms,axis=-1,keepdims=True)
    # Constrain triangulation to original perimeter vertices. The outside
    # ring is never split, leaving no T junctions when the crash mesh moves.
    ids=np.full(a.shape,-1,dtype=int)
    ids[::3,::11]=rows
    b[::3,0]=b[::3,-1]=v
    ids[inside]=np.arange(len(p),len(p)+inside.sum())
    keep=ids>=0
    coords=np.column_stack((a[keep]*4,b[keep]))
    tri=Delaunay(coords).simplices
    faces=ids[keep][tri]
    assert len(np.unique(faces))==keep.sum()
    assert len(faces)==2*inside.sum()+2*len(v)+2*len(u)-6
    p=np.vstack((p,hull[inside]))
    n=np.vstack((n,norms[inside]))
    # Preserve rest coordinates continuously over the entire shell, including
    # the shared edge where the fine grid joins the untouched front clip.
    from skins import refine
    p,n,f=refine(p,n,np.vstack((f[~skin],faces)),scale)
    uv=p[:,[0,2]].copy()
    alive,new_idx=np.unique(f.ravel(),return_inverse=True)
    assert not np.any(np.isnan(n)) and np.min(np.linalg.norm(n,axis=1))>.95
    attr['POSITION']=store((p[alive]-offset)/scale,'VEC3')
    attr['NORMAL']=store(n[alive],'VEC3')
    attr['TEXCOORD_0']=store(uv[alive],'VEC2')
    prim['indices']=store(new_idx.ravel(),'SCALAR',5125,True)
    print('Loft',len(alive),'vertices,',len(faces),'new faces, lowest vent base',round(y[sdf<-.01].min(),4),flush=True)
