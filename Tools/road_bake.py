"""Prepare road models in body coordinates. No imported executable scene or scripts.
Run from project root after fetch_coupes.py. All dimensions in metres.
"""
from road_mesh import Model, Path, np, struct
from embreex.rtcore_scene import EmbreeScene
from embreex.mesh_construction import TriangleMesh
import sys, time

# id, tire material, source center, floor, roof, half shell width excluding mirrors,
# rear and front extremities, wheelbase, front fraction, length, width, height,
# F/R tracks, radii, section widths. Skyline faces -Z, others +Z.
models={
'r35': ('c8cd27c',17,-2.1425,-.324,1.021,.902,-1.396,3.121,
        2.780,.54,4.650,1.895,1.370,(1.590,1.600),(.356,.354),(.255,.285)),
'c7':  ('2b509d1',4,.102,4.84,251.807,185.8,-444.14,449.36,
        2.710,.49,4.493,1.877,1.239,(1.600,1.568),(.327,.338),(.245,.285)),
'nsx': ('1cc1562',11,.001,.519,1.305,.618,-.623,2.365,
        2.530,.42,4.430,1.810,1.170,(1.510,1.530),(.303,.305),(.205,.225)),
'c110':('1a950b8',2,0,10.75,597.118,397.84,-982.852,1002.2,
        2.610,.54,4.460,1.695,1.380,(1.395,1.375),(.317,.317),(.208,.208))
}
# Material remapping is explicit. Unlisted surfaces use neutral dark trim.
finish={
'r35': {0:'glass',1:'charcoal',2:'black',3:'polymer',4:'chrome',5:'stop',6:'reflector',7:'red',
        8:'stop',9:'paint',10:'lens',11:'metal',12:'caliper',13:'disc',14:'chrome',15:'red',
        17:'rubber',18:'forged',19:'amber',20:'metal',21:'disc',22:'metal',23:'charcoal',
        24:'mirror',25:'cabin',26:'grille',27:'cabin',29:'silver',30:'silver',31:'weave',32:'leather'},
'c7':{0:'forged',1:'chrome',2:'badge',3:'disc',4:'rubber',5:'caliper',6:'black',7:'charcoal',
      8:'polymer',9:'black',10:'polymer',11:'chrome',12:'void',13:'grille',14:'mirror',
      15:'reflector',16:'lens',17:'stop',18:'drl',19:'stop',20:'projector',21:'lens',
      22:'red',23:'amber',24:'glass',25:'lens',26:'pipe',27:'metal',28:'void',29:'paint',
      30:'black',31:'void',32:'charcoal',33:'plate'},
'nsx':{0:'sidelight',1:'paint',2:'glass',3:'black',4:'charcoal',5:'tail',6:'void',
       7:'lens',8:'charcoal',9:'chrome',10:'projector',11:'rubber',12:'chrome',
       13:'metal',14:'silver',15:'mirror',16:'pipe',17:'plate',18:'black',19:'lens'},
'c110':{0:'rim',1:'charcoal',2:'rubber',3:'disc',4:'paint',5:'polymer',6:'chrome',
        7:'badge',8:'badge',9:'void',10:'lens',11:'vintage',12:'mirror',13:'metal',
        14:'polymer',15:'decal',16:'pipe',17:'glass'}
}
def wheel(name,i,k):
    if name=='c7' and i<24:return 2 if k==5 else 1
    if name=='nsx' and k in range(11,15):return 1
    if name=='c110' and k<4:return 1
    if name=='r35':
        if i in [71,72,83,84]:return 2
        if i in [70,73,74,75,76,77,78,82,85]:return 1
    return 0

def shade(groups):
    scene=EmbreeScene()
    for (kind,texture,loc),(v,n,t,u) in groups.items():
        if kind not in ('glass','lens','decal'): TriangleMesh(scene,v,t)
    for (kind,texture,loc),(v,n,t,u) in groups.items():
        if kind=='lens' or kind=='glass':yield np.ones(len(v),'u1')*255;continue
        base=v+n*.0023
        b=np.cross(n,np.eye(3,dtype='f')[np.argmin(abs(n),axis=1)])
        b/=np.maximum(1e-8,np.linalg.norm(b,axis=1,keepdims=True))
        tangent=np.cross(b,n)
        obscured=np.zeros(len(v),'f')
        count=48 if kind in ('paint','chrome','silver','forged','black','rim') else 20
        for j in range(count):
            angle=2.399963*j
            f=(j+.5)/count
            d=n*np.float32(np.sqrt(1-f))+tangent*np.float32(np.cos(angle)*np.sqrt(f))+b*np.float32(np.sin(angle)*np.sqrt(f))
            dist=scene.run(base,d,query='DISTANCE')
            obscured+=np.clip(1-dist/.41,0,1)**1.5/count
        yield np.clip(255-272*obscured,8,255).astype('u1')

def bake(name):
    start=time.time()
    key,tire,x0,base,top,shell,tail,nose,wb,f,length,width,height,tracks,radii,sections=models[name]
    m=Model(key)
    orient=1 if name=='c110' else -1
    def align(v):
        return (v-[x0,base,0])*[orient,1,orient]
    rubber=np.concatenate([align(o[3]) for i,o in enumerate(m.objects) if o[0]==tire and i!=76])
    centres=[]
    for j in range(4):
        p=rubber[((rubber[:,0]>0)==(j%2==1))&((rubber[:,2]>-(nose+tail)/2)==(j>1))]
        centres.append(((p.min(0)+p.max(0))*.5,np.ptp(p,axis=0)))
    front_z,rear_z=[np.mean([centres[i][0][2] for i in pair]) for pair in [(0,1),(2,3)]]
    over=(front_z+nose)/(nose+tail*-1-rear_z+front_z)*(length-wb)
    front=wb*(1-f)
    zsrc=[-nose,front_z,rear_z,-tail]
    zdst=[-front-over,-front,wb*f,-front-over+length]
    print(name, 'nose, axles, tail',np.round(zdst,4),'source',np.round(zsrc,4),flush=True)
    parts={}
    for i,(k,obj,parent,verts,normals,tri,uv) in enumerate(m.objects):
        if name=='c110' and k in (13,14,18):continue # replace static arms, remove display shadow
        if name=='c7' and k==10:continue
        if name=='r35' and (i==67 or i==76):continue # isolated triangle and duplicate rear tyre
        role=wheel(name,i,k)
        kind=finish[name].get(k,'cabin')
        if name=='r35' and i==125:kind='lens'
        if name=='r35' and i in (111,112,99,101,105):kind='halo'
        if name=='r35' and i in (98,102):kind='optic'
        if name=='r35' and not role and k==13:kind='metal'
        pic=m.mat[k].get('pbrMetallicRoughness',{}).get('baseColorTexture',{}).get('index',-1)
        if kind not in ('rubber','plate','badge','disc','tail','decal','vintage','rim','forged','polymer','pipe','cabin','leather','grille','caliper'):pic=-1
        if name=='r35' and kind in ('polymer','cabin','leather','disc','caliper','grille','pipe'):pic=-1
        local=align(verts)
        normal=normals*[orient,1,orient]
        if role:
            c=local[tri].mean(1)
            index=2*(c[:,2]>(front_z+rear_z)/2).astype(int)+(c[:,0]>0).astype(int)
        for j in range(4 if role else 1):
            tris=tri[index==j] if role else tri
            if not len(tris):continue
            keep,t=np.unique(tris.ravel(),return_inverse=True)
            p=local[keep]
            if role:
                centre,span=centres[j]
                a=j//2
                scale=np.array([sections[a]/span[0],2*radii[a]/span[1],2*radii[a]/span[2]])
                p=(p-centre)*scale+[(-.5 if j%2==0 else .5)*tracks[a],radii[a],zdst[a+1]]
            else:
                scale=np.array([.5*width/shell,height/(top-base),wb/(rear_z-front_z)])
                z=np.interp(p[:,2],zsrc,zdst)
                p*=scale
                p[:,2]=z
            n=normal[keep]/scale
            n/=np.maximum(1.e-8,np.linalg.norm(n,axis=1,keepdims=True))
            group=(kind,pic,0 if not role else j+(1 if role==1 else 5))
            parts.setdefault(group,[]).append((p,n,t.reshape(-1,3),uv[keep]))
    groups={}
    for g,l in parts.items():
        off=np.cumsum([0]+[len(o[0]) for o in l])
        groups[g]=tuple(np.concatenate([x[a]+(off[i] if a==2 else 0) for i,x in enumerate(l)]).astype('i4' if a==2 else 'f') for a in range(4))
    ao=list(shade(groups))
    pics=sorted(set(g[1] for g in groups if g[1]>=0))
    out=Path('Game/Art')/(name+'.bin')
    with out.open('wb') as stream:
        def emit(form,*x):stream.write(struct.pack('<'+form,*x))
        emit('4s10fi',b'CAR1',*zdst,*tracks,*radii,width,height,len(pics))
        for pi in pics:
            pic=m.g['images'][m.g['textures'][pi]['source']]
            v=m.g['bufferViews'][pic['bufferView']]
            emit('i',v['byteLength'])
            stream.write(m.buf[v['byteOffset']:v['byteOffset']+v['byteLength']])
        emit('i',len(groups))
        for ((kind,tex,loc),(p,n,t,u)),c in zip(groups.items(),ao):
            emit('B',len(kind));stream.write(kind.encode())
            emit('4i',pics.index(tex) if tex>=0 else -1,loc,len(p),t.size)
            for data in (p,n,u,c,t[:,::-1]):stream.write(data.tobytes())
    print(name,out.stat().st_size//1024,'KiB',len(groups),'parts',sum(len(g[2]) for g in groups.values()),'triangles',round(time.time()-start,1),'s',flush=True)

if __name__=='__main__':
    for name in sys.argv[1:] or models:bake(name)
