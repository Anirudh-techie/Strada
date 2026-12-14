"""Build a compact conifer library from the cached Poly Haven glTF originals.
Preserve the woody structure and place folded needle fans along branch centrelines.
The shared sprig atlas is derived from fir_tree_01. Units are metres.
"""
from pathlib import Path
import struct,json
import numpy as np
import meshoptimizer as mo
from scipy.sparse import coo_matrix,csgraph
from scipy.spatial import cKDTree

def tree(name):
    global d,buf
    folder=Path(".cache")/name
    d=json.loads((folder/(name+'.gltf')).read_text())
    buf=np.memmap(folder/d['buffers'][0]['uri'],dtype='u1',mode='r')

def get(i):
    ac=d['accessors'][i]; b=d['bufferViews'][ac['bufferView']]
    n={'VEC3':3,'VEC2':2,'SCALAR':1}[ac['type']]
    return np.frombuffer(buf,{5126:'<f4',5125:'<u4',5123:'<u2'}[ac['componentType']],ac['count']*n,offset=b.get('byteOffset',0)+ac.get('byteOffset',0)).reshape(-1,n)

def normalized(v):return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-7)

def write(out,vs,ns,tex,ix):
    f=np.ascontiguousarray(ix,dtype=np.uint32).reshape(-1,3)
    assert f.max()<len(vs)
    out.write(struct.pack('<ii',len(vs),f.size))
    # Native stream, positions in metres, normals and UV coordinates.
    for array in (vs,ns,tex):
        assert np.isfinite(array).all()
        out.write(np.asarray(array,dtype='<f4').tobytes())
    out.write(f[:,[0,2,1]].astype('<u4').tobytes())

def wood(primitives,out):
    vertices=[]; normals=[];uvs=[];indices=[];paths=[];total=0
    for prim in primitives:
        material=d['materials'][prim['material']]['name']
        if 'twig' in material:continue
        attr=prim['attributes']
        pos=get(attr['POSITION'])
        nor=get(attr['NORMAL'])
        uv=get(attr['TEXCOORD_0']) if 'TEXCOORD_0' in attr else np.zeros((len(pos),2))
        f=np.ascontiguousarray(get(prim['indices']).astype('u4').reshape(-1,3))
        if material.endswith(('bark','medium_branches')):
            # Connected islands are tapered, swept tubes. U identifies each ring.
            n,c=csgraph.connected_components(coo_matrix((np.ones(f.size,'u1'),(f.ravel(),f[:,[1,2,0]].ravel())),shape=(len(pos),len(pos))),directed=False)
            for ids in np.split(np.argsort(c),np.cumsum(np.bincount(c))[:-1]):
                levels,ring=np.unique(uv[ids,0].round(5),return_inverse=True)
                if len(levels)<2:continue
                path=np.zeros((len(levels),3))
                np.add.at(path,ring,pos[ids])
                path/=np.bincount(ring)[:,None]
                if np.linalg.norm(path[0,[0,2]])>np.linalg.norm(path[-1,[0,2]]):path=path[::-1]
                paths.append(path)
        # Preserve trunk silhouette, knots and dead-branch stubs. Weld the
        # donor's UV seams first, since the bark shader uses local triplanar UVs.
        _,unique,mapping=np.unique(pos.round(5),axis=0,return_index=True,return_inverse=True)
        points=np.ascontiguousarray(pos[unique],dtype='f4')
        av=np.zeros_like(points)
        np.add.at(av,mapping,nor)
        av=normalized(av)
        f=np.ascontiguousarray(mapping[f].ravel(),dtype='u4')
        dest=np.empty_like(f)
        target=1750 if 'trunk' in material else 5500 if 'dead' not in material else 1080
        young='sapling_medium' in material
        if young:target=310 if 'dead' in material else 1460
        count=mo.simplify(dest,f,points,target_index_count=target*3,target_error=.014 if young else .004 if 'trunk' in material else .00074)
        used,compact=np.unique(dest[:count],return_inverse=True)
        vertices.append(points[used]);normals.append(av[used]);uvs.append(uv[unique[used]])
        indices.append(compact+total);total+=len(used)
    ix=np.concatenate(indices)
    write(out,np.vstack(vertices),np.vstack(normals),np.vstack(uvs),ix)
    return paths,len(ix)//3

def shoots(paths,top,out,rng,pine,young=False):
    samples=[];vectors=[];sizes=[]
    for path in paths:
        delta=np.diff(path,axis=0)
        arclen=np.r_[0,np.cumsum(np.linalg.norm(delta,axis=1))]
        span=arclen[-1]
        if span<.09:continue
        count=max(2,int(span*4.5))
        start=.21 if span>1.5 else .03
        def point(t):return np.stack([np.interp(t*span,arclen,axis) for axis in path.T],axis=1)
        ts=np.linspace(start,1.,count)
        pos=point(ts);tangent=normalized(pos-point(ts-.061))
        length=rng.uniform(.52,.94,count)*np.clip((top-pos[:,1])*.39+.43,.47,1.)
        for side in [-1,1]:
            turn=np.cross(tangent,[0,1,0])*side
            aim=normalized(tangent*.79+turn*rng.uniform(.27,.87,(count,1))+rng.normal(0,.117,(count,3))+
                           np.array([0,.03 if pine else -.23,0]))
            samples.append(pos);vectors.append(aim);sizes.append(length)
    p=np.vstack(samples);vec=np.vstack(vectors);L=np.concatenate(sizes)
    # Suppress overdraw at bough intersections but retain exposed twig tips.
    voxel=[.36,.34,.36] if young else [.219,.177,.219]
    keep=np.unique(np.floor((p+vec*L[:,None]*.35)/voxel),axis=0,return_index=True)[1]
    p=p[keep];vec=vec[keep];L=L[keep]
    N=len(p)
    side=normalized(np.cross(vec,[0.,1.,0.]))
    tilt=rng.uniform(-1.15,1.15,(N,1))
    across=side*np.cos(tilt)+np.cross(side,vec)*np.sin(tilt)
    uv_boxes=np.array([[.300,.656,.783,.393],[.632,.968,.842,.438],[.641,.948,.376,.033],[.185,.438,.315,.035]])
    atlas=uv_boxes[rng.choice(4,N,p=[.42,.29,.18,.11])]
    crown=normalized(p*[1.,0.,1.])
    density=cKDTree(p+vec*.28).query_ball_point(p+vec*.28,.79,return_length=True)
    exposure=np.exp(-.019*density)
    cols=[];norm=[];uv=[]
    for row,(v,w) in enumerate([(0.,.23),(.47,.50),(1.,.36)]):
        for f in [-1,1]:
            end=p+L[:,None]*(v*vec+f*across*w+np.array([0,-.078*v*v,0]))
            cols.append(end)
            normal=normalized(crown*.49+np.array([0,.79,0])+vec*.29+across*f*.29)
            # Normal magnitude carries the local hemispherical openness into the
            # importer, which separates it into the vertex colour channel.
            norm.append(normal*(.32+.68*exposure[:,None])*(.73+.27*v))
            uv.append(np.stack((atlas[:,0 if f<0 else 1],(1-v)*atlas[:,2]+v*atlas[:,3]),axis=-1))
    f=np.array([[0,1,2],[1,3,2],[2,3,4],[3,5,4]])
    write(out,np.vstack(cols),np.vstack(norm),np.vstack(uv),N*f[None]+np.arange(N)[:,None,None])
    return N
if __name__=='__main__':
    rng=np.random.default_rng(120319)
    with open('Game/Art/Conifers.bin','wb') as out:
        for i,(kind,idx) in enumerate([('fir_tree_01',0),('fir_tree_01',1),('fir_tree_01',2),('pine_tree_01',1),
                                     ('fir_sapling_medium',0),('pine_sapling_medium',1)]):
            tree(kind)
            prim=d['meshes'][idx]['primitives']
            h=max(d['accessors'][pr['attributes']['POSITION']]['max'][1] for pr in prim)
            out.write(struct.pack('<f',h))
            paths,faces=wood(prim,out)
            fans=shoots(paths,h,out,rng,i in (3,5),i>=4)
            print(kind,idx,'height',round(h,2),'woody triangles',faces,'branches',len(paths),'sprays',fans,flush=True)
