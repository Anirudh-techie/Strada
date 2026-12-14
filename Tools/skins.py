"""Adaptive conforming refinement of painted panels before the visibility bake."""
import numpy as np


def refine(p, n, triangles, scale):
    """Hermite midpoints on long edges, with a single split shared by adjacent faces."""
    eps = 1.e-8
    for level in range(6):
        edges, refs = np.unique(np.sort(np.stack((triangles, np.roll(triangles,-1,axis=1)),axis=2),
                                        axis=2).reshape(-1,2),axis=0,return_inverse=True)
        a,b = p[edges.T]
        center = (a+b)*.5
        span = np.linalg.norm(a-b,axis=1)
        # The vent loft already has millimetre spacing. Preserve the flat
        # undertray and internal structure, including its hard normals.
        # Resolve the fast normal changes above the wheel openings.
        limit=np.where((abs(center[:,0])>.71)&(center[:,1]>.24),.029,.051)
        use = (span>limit) & (center[:,1]>.188) & ((abs(center[:,0])>.626) | (abs(center[:,2])>1.7))
        if not use.any():break
        ix = np.full(len(edges), -1, dtype='i4')
        ix[use] = np.arange(use.sum())+len(p)
        joins = ix[refs].reshape(-1,3)
        parts = []
        for count in range(4):
            ok = (joins>=0).sum(1)==count
            abc, mid = triangles[ok], joins[ok]
            if count==0:
                parts.append(abc)
                continue
            if count<3:
                start = (mid>=0).argmax(1) if count==1 else ((mid<0).argmax(1)+1)%3
                rot = (start[:,None]+np.arange(3))%3
                abc = np.take_along_axis(abc,rot,axis=1)
                mid = np.take_along_axis(mid,rot,axis=1)
            x,y,z = abc.T
            u,v,w = mid.T
            patterns = [[(x,u,z),(u,y,z)],[(x,u,z),(u,y,v),(u,v,z)],
                        [(x,u,w),(u,y,v),(w,v,z),(u,v,w)]]
            parts.extend(np.column_stack(tri) for tri in patterns[count-1])
        triangles = np.vstack(parts)
        left,right = n[edges[use].T]
        mean = left+right
        ln = np.linalg.norm(mean,axis=1,keepdims=True)
        mean = np.where(ln>eps,mean/np.maximum(eps,ln),left)
        n = np.vstack((n,mean))
        d = b[use]-a[use]
        pos = center[use]
        def projection(normal):
            t = normal/scale
            return t*((t*d).sum(1)/(t*t).sum(1))[:,None]
        curve = (projection(right)-projection(left))*.125
        # Restrict displacement to exterior flanks. Retain exact registration
        # at the fitted lenses, bonnet and diffuser. No bowing of flat ends.
        strength = np.clip((abs(pos[:,0])-.69)*8,0,1)*np.clip((1.97-abs(pos[:,2]))*7,0,1)
        strength *= np.clip((pos[:,1]-.26)*4,0,1)*np.clip(((left*right).sum(1)-.45)*2.5,0,1)
        strength *= np.minimum(1.,.005/np.maximum(eps,np.linalg.norm(curve,axis=1)))
        p = np.vstack((p,pos+curve*strength[:,None]))
    assert triangles.max()<len(p) and triangles.min()>=0
    assert np.all(np.isfinite(p)) and np.all(np.isfinite(n))
    # Fit a first-order normal field over the sparse flank stations. A weighted
    # local plane avoids pulling the highlight away from the shoulder line at
    # borders or UV splits. Do not touch the deliberately tight extractor lips.
    from scipy.spatial import cKDTree
    candidates=np.flatnonzero(((abs(p[:,0])>.59)|(p[:,2]>1.43)|(p[:,2]<-2.25))&(p[:,1]>.18))
    tree=cKDTree(p)
    m=n/scale
    m/=np.linalg.norm(m,axis=1,keepdims=True)
    softened=m.copy()
    for start in range(0,len(candidates),2048):
        ids=candidates[start:start+2048]
        d,ix=tree.query(p[ids],k=192)
        normals=m[ids]
        align=(m[ix]*normals[:,None]).sum(2)
        point=p[ix]-p[ids,None]
        t=np.cross(normals,np.eye(3)[np.argmin(abs(normals),axis=1)])
        t/=np.linalg.norm(t,axis=1,keepdims=True)
        b=np.cross(t,normals)
        u=(point*t[:,None]).sum(2)/.055
        v=(point*b[:,None]).sum(2)/.055
        tangent_dist=(point*normals[:,None]).sum(2)
        weights=np.exp(-.5*(d/.057)**2-((1-align)/.134)**2-(tangent_dist/.022)**2)
        a=np.stack([np.ones_like(u),u,v],axis=2)
        atw=np.swapaxes(a*weights[:,:,None],1,2)
        coeff=np.linalg.solve(atw@a+np.diag([0,.39,.39]),atw@m[ix])
        softened[ids]=coeff[:,0]
    # Curvature from independently split diagonals produced a row of
    # scallops in grazing light. Project them to a common quadratic patch
    # using physical distances, guarding the arch, duct and bumper seams.
    flank=np.flatnonzero((abs(p[:,0])>.71)&(p[:,1]>.213)&(p[:,1]<.889)&(abs(m[:,0])>.53))
    project=p.copy()
    for start in range(0,len(flank),1024):
        ids=flank[start:start+1024]
        d,ix=tree.query(p[ids],k=256)
        normals=m[ids]
        align=(m[ix]*normals[:,None]).sum(2)
        q=p[ix]-p[ids,None]
        u,v=q[:,:,2]/.061,q[:,:,1]/.061
        h=(q*normals[:,None]).sum(2)
        w=np.exp(-.5*(d/.060)**2-((1-align)/.164)**2-(h/.022)**2)
        a=np.stack([np.ones_like(u),u,v,u*v,v*v,u*u],axis=2)
        atw=np.swapaxes(a*w[:,:,None],1,2)
        target=np.concatenate([m[ix],h[:,:,None]],axis=2)
        coefficients=np.linalg.solve(atw@a+np.diag([0,.14,.14,.57,.58,.58]),atw@target)
        fit=coefficients[:,0]
        t=np.clip((abs(p[ids,0])-.715)/.08,0,1)*np.clip((abs(normals[:,0])-.56)*4,0,1)
        softened[ids]+=t[:,None]*(fit[:,:3]-softened[ids])
        # Do not move shared UV-split vertices independently.
        # The imported face-weighted normals at the tops of the flanks
        # lean almost 30 degrees further skyward than their tangents. Use
        # slopes of the fitted surface to avoid a collapsed reflection band.
        geometric=normals.copy()
        geometric[:,1]-=coefficients[:,2,3]/.061
        geometric[:,2]-=coefficients[:,1,3]/.061
        geometric/=np.linalg.norm(geometric,axis=1,keepdims=True)
        side=t*np.clip((abs(normals[:,0])-.62)/.22,0,1)*np.clip((p[ids,1]-.27)/.095,0,1)
        side*=np.clip((2.-abs(p[ids,2]))/.26,0,1)
        softened[ids]+=.81*side[:,None]*(geometric-softened[ids])
        project[ids]+=normals*(t*np.clip(fit[:,3],-.002,.002))[:,None]
    p=project
    n=softened*scale
    n/=np.linalg.norm(n,axis=1,keepdims=True)
    return p,n,triangles
