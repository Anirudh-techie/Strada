"""Road survey in metres. Build the elevation grid, camber and arclength table."""
import numpy as np, struct
from scipy.interpolate import CubicSpline
from scipy.spatial import cKDTree
from scipy.ndimage import map_coordinates
# X east / Z north / elevation above the water. Clockwise, starting above the lake.
survey=np.array([
[-317,-339,39],[-321,-215,40],[-324,-65,45],[-328,69,50],[-326,155,52],
[-300,215,53],[-246,249,57],[-203,304,65],[-216,371,72],[-278,448,78],
[-289,507,81],[-259,554,83],[-183,577,87],[-102,543,90],[-45,460,92],
[12,440,94],[87,476,92],[181,540,89],[254,537,86],[295,482,82],
[307,378,75],[285,303,70],[225,246,68],[136,192,63],[95,141,62],
[104,92,60],[151,66,57],[218,77,53],[279,106,51],[346,104,47],
[399,55,41],[403,-31,35],[346,-120,30],[327,-202,26],[353,-322,24],
[326,-423,23],[251,-489,24],[148,-505,26],[24,-469,30],[-50,-471,32],
[-137,-515,34],[-230,-510,36],[-296,-454,38],[-317,-339,39]],float)
q=np.r_[0,np.cumsum(np.linalg.norm(np.diff(survey[:,:2],axis=0),axis=1))]
spline=CubicSpline(q,survey,bc_type='periodic')
fine=np.linspace(0,q[-1],40001)
d=np.r_[0,np.cumsum(np.linalg.norm(np.diff(spline(fine)[:,:2],axis=0),axis=1))]
length=d[-1]
count=round(length/.95)
ds=length/count
dist=np.arange(count)*ds
p=np.interp(dist,d,fine)
x,z,h=spline(p).T
dx,dz,dh=spline(p,1).T
ax,az,_=spline(p,2).T
sp=np.hypot(dx,dz)
turn=(dz*ax-dx*az)/sp**3
# Centre crown and patches of frost heave are evaluated continuously at wheel contact.
bank=-.062*np.tanh(65*turn)
road=np.array([x,z,h,dx/sp,dz/sp,dh/sp,bank,turn]).T.astype('<f4')
print('length',length,'rise',np.ptp(h),'min radius',1/max(abs(turn)),'grade',max(abs(dh/sp)))
for i in np.arange(0,count,round(100/ds)):
 print('%4.0fm (%4.0f,%4.0f) h%3.0f  k%.3f'%(dist[i],x[i],z[i],h[i],turn[i]))
rng=np.random.default_rng(341)
def noise(x,z,span):
    field=rng.standard_normal((149,149))
    return map_coordinates(field,[x/span,z/span],mode='grid-wrap',order=3)
def smooth(l,r,x):
    t=np.clip((x-l)/(r-l),0,1)
    return t*t*(3-2*t)
tree=cKDTree(road[:,:2])
def terrain(X,Z):
    dist,i=tree.query(np.stack([X,Z],axis=-1),workers=6)
    side=np.sign((X-x[i])*dz[i]-(Z-z[i])*dx[i])
    slope=side*.31+.28*noise(X,Z,86)+.11*noise(X,Z,37)
    # Excavated rock cuts on the east bank and the upper saddle.
    cut=smooth(130,195,i*ds)*(1-smooth(490,550,i*ds))+smooth(1600,1720,i*ds)*(1-smooth(2100,2200,i*ds))
    slope+=cut*(side>0)*.87
    d=np.maximum(dist-6.7,0)
    rim=h[i]+bank[i]*side*np.minimum(dist,7)-.20+np.minimum(d,19)*slope
    ridge=104+26*noise(X,Z,174)+8*noise(X,Z,74)
    outer=33+.36*(X-130)+19*noise(X,Z,135)+.13*np.maximum(Z-240,0)
    land=np.where(side>0,ridge,outer)
    interp=smooth(14,103,dist)
    base=rim*(1-interp)+land*interp
    # Blend away seams at concave Voronoi boundaries between survey stations.
    from scipy.ndimage import gaussian_filter
    sm=gaussian_filter(base,5)
    base+=(sm-base)*smooth(10,35,dist)
    grain=1.5*noise(X,Z,9)+.53*noise(X,Z,4)+.22*noise(X,Z,2)
    # The western basin has a settled far shore and a rising treeline, not an infinite plane.
    valley=-X-630+38*np.sin(Z/111)+noise(X,Z,59)*19
    shore=valley*.16+smooth(65,215,valley)*(102+21*noise(X,Z,92))
    base=base+(shore-base)*smooth(515,616,-X)
    shelf=Z-615+20*noise(X,Z,81)
    ridge2=31+.34*shelf+noise(X,Z,88)*19
    base=np.maximum(base,ridge2*smooth(612,723,Z)-210*(1-smooth(612,723,Z)))
    return (base+grain*smooth(7,28,dist)).astype('<f4')
N=896
unit=2
Z,X=np.mgrid[-N//2:N//2+1,-N//2:N//2+1]*unit
ground=terrain(X,Z)
with open('Game/Art/Pass.bin','wb') as file:
    file.write(struct.pack('<ifif',count,ds,N,unit))
    road.tofile(file)
    ground.tofile(file)
