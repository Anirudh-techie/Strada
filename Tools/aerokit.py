"""Sculpt trim on the pre-lattice, sprung-body frame, one draw per finish.
blender -b --python-exit-code 1 -P Tools/aerokit.py
"""
from math import cos, sin, pi, copysign, sqrt
from mathutils import Vector
import bpy, bmesh, os
bpy.ops.wm.read_factory_settings(use_empty=True)
parts={}
def signed(a,p):return copysign(abs(a)**p,a)
def loft(name,rings):
    # A right-handed rotation into Blender coordinates.
    v,f=parts.setdefault(name,([],[]))
    n=len(rings[0])
    start=len(v)
    for j,ring in enumerate(rings):
        assert len(ring)==n
        k=len(v)
        v.extend((x,-z,y) for x,y,z in ring)
        if j:
            for i in range(n):
                a=k+i;b=k+(i+1)%n
                f.append((a-n,b-n,b,a))
    f.append(tuple(range(start+n-1,start-1,-1)))
    f.append(tuple(range(k,k+n)))
def tube(name,path,steps,radius,aspect=1,seed=(0,1,0),sides=12):
    rings=[]
    for j in range(steps+1):
        t=j/steps
        d=(Vector(path(min(1,t+.0001)))-Vector(path(max(0,t-.0001)))).normalized()
        u=d.cross(Vector(seed)).normalized()
        w=u.cross(d)
        p=Vector(path(t));r=radius(t) if callable(radius) else radius
        rings.append([p+u*(r*cos(2*pi*i/sides))+w*(r*aspect*sin(2*pi*i/sides)) for i in range(sides)])
    loft(name,rings)
def capsule(name,c,r,m=28,n=12):
    loft(name,[[(c[0]+r[0]*cos(a)*cos(b),c[1]+r[1]*sin(b),c[2]+r[2]*sin(a)*cos(b))
                for a in angles(m)] for b in [1.567*(j*2/n-1) for j in range(n+1)]])
def angles(n):return [2*pi*i/n for i in range(n)]
def seq(n):return [j/n for j in range(n+1)]
def section(name,path,n=32):
    loft(name,[path(t) for t in seq(n)])
for s in (-1,1):
    # Teardrop fairing in an overhung lip. Mirror insert sits inside the rolled rim.
    def mirror(a,r,z):
        u=signed(cos(a),.74);v=signed(sin(a),.78)
        return (s*(.904+.105*r*u+.007*v*r),.944+r*(.061*v*(1-.17*u)+.011*u),-.735+z-.030*u*r)
    loft("Gloss",[[mirror(a,r,z) for a in angles(64)] for r,z in
                    [(.004,-.154),(.23,-.151),(.45,-.142),(.66,-.126),(.81,-.108),(.924,-.084),(.993,-.057),(1,-.047)]])
    loft("Satin",[[mirror(a,r,z) for a in angles(64)] for r,z in
                    [(1.006,-.049),(1.009,-.044),(.985,-.028),(.945,-.005),(.914,.002),(.846,.002),(.826,-.004),(.82,-.016)]])
    loft("Silvered",[[mirror(a,r,-.003-.005*r*r) for a in angles(64)] for r in [.002,.22,.5,.68,.81,.86]])
    tube("Alloy",lambda t:mirror(2*pi*t,.851,.001),64,.0012)
    capsule("Satin",(s*.768,.853,-.777),(.045,.038,.093))
    for k in (-1,1):
        tube("Gloss",lambda t:(s*(.751+t*.151),.846+.054*t+.013*sin(t*pi),-.797+k*(.058-.036*t)-.016*t),
             20,lambda t:.018+.018*(1-t)**4+.009*t**5,.52,sides=18)
    # Roof strakes. Variable section, tangent to the carbon roof arch.
    def vane(t):
        z=-.376+.716*t
        x=.447+.017*(t-.5)
        h=1.265-.096*z-.542*z*z
        fin=.033*sin(pi*t)**.70
        return [(s*(x+u),h+v,z) for u,v in [(-.018,-.034),(-.016,.001),(-.008,.006),(-.003,fin+.003),(.003,fin+.003),(.009,.006),(.015,.001),(.018,-.034)]]
    section("Gloss",vane,52)
    # Side duct, with curved guide vanes and a recessed multilayer screen.
    def port(t):
        z=.391+.217*t
        bottom=.588-.034*sin(t*pi)+.067*t**4
        top=.787+.072*t-.042*(1-t)**6
        return (.896+.04*t+.012*sin(pi*t),bottom,top,z)
    def rim(t,u,v):
        x,low,hi,z=port(t)
        return s*(x+u), low+(hi-low)*v,z+.107*(.5-v)
    section("Carbon",lambda t:[rim(t,u,v) for u,v in [(-.066,0),(.003,0),(.009,.024),(.014,.88),(.011,.995),(-.051,1)]])
    section("Screen",lambda t:[rim(t*.86+.043,u,v) for u,v in [(.006,.105),(.017,.114),(.019,.889),(.008,.902)]])
    for k in range(4):
        tube("Satin",lambda t:rim(.06+.827*t,.019,.206+.197*k+.047*t),24,.004,.6)
    tube("Gloss",lambda t:rim(.042+.864*t,.015+.02*t,.924),32,.008,.54)
    # Broad outwash fences and returned sill, swept to the wheel circles.
    for rear in (False,True):
        def blade(t):
            x=(.95 if rear else .914)+.012*t-.019*t**4
            z=(1.369 if rear else -1.099)+(.192 if rear else .207)*(t**1.67)
            h=.149+t*(.486 if rear else .537)
            w=.061*(.66+.34*sin(pi*t))
            return [(s*(x+u),h,z+v*w) for u,v in [(-.075,-.14),(-.005,-.51),(.009,-.46),(.012,.02),(.009,.49),(-.009,.64),(-.122,1.94),(-.14,.88)]]
        section("Carbon",blade)
        tube("Satin",lambda t:blade(t)[3],32,.003,seed=(1,0,0))
        for j in range(2):
            p=blade(.15+.36*j)[3]
            capsule("Alloy",p,(.0038,.005,.005),12,6)
    section("Carbon",lambda t:[(s*(x-.019*sin(pi*t)),y+.014*t,-1.106+1.691*t) for x,y in
                       [(.803,.15),(.917,.129),(.936,.141),(.937,.155),(.923,.165),(.882,.174),(.845,.219),(.804,.19)]],52)
    # Thin cambered dive planes, with a rolled tip and an inset marker above.
    for j in range(2):
        def plane(t):
            x=.819+.093*t+.061*sin(t*pi*.8)
            y=.264+.093*j+.048*t-.014*sin(t*pi)
            z=-2.331+.398*t
            return [(s*(x+dx),y+dy,z) for dx,dy in [(-.119,-.023),(-.029,-.009),(.001,-.004),(.001,.003),(-.016,.005),(-.117,-.012)]]
        section("Carbon",plane)
    tube("Satin",lambda t:(s*(.889+.019*t),.528+.031*t,-2.077+.166*t),22,lambda t:.014*(.32+.68*sin(pi*t)**.4),.69)
    tube("Marker",lambda t:(s*(.9+.019*t),.528+.031*t,-2.071+.155*t),22,lambda t:.006*(.21+.79*sin(pi*t)**.4),.82)
    # Endplate faces wrap the flap and terminate in rounded trailing tips.
    def wing(t):
        bottom=1.296+.015*t+.048*(1-t)**7+.029*t**5
        top=1.467+.016*t-.113*(1-t)**8-.028*t**12
        return [(s*x,bottom+(top-bottom)*v,1.332+.698*t+.009*v) for x,v in [(.96,.028),(.964,0),(.98,0),(.983,.03),(.983,.969),(.98,1),(.965,1),(.96,.963)]]
    section("Carbon",wing,58)
    tube("Gloss",lambda t:wing(t)[5],60,.0033)
    for i in range(5):
        a=.021*i
        capsule("Alloy",(s*.984,1.423+a*.17,1.884+a),(.002,.003,.003),10,6)
    # Felt liners close the wheel tubs and stop the opposite background showing through the arches.
    for z,h,r in [(-1.498,.348,.404),(.955,.36,.424)]:
        def liner(t):
            a=(-.158+1.31*t)*pi
            return [(s*x,h+R*sin(a),z+R*cos(a)) for x,R in [(.421,r),(.849,r),(.852,r+.021),(.421,r+.026)]]
        section("Felt",liner,46)
        capsule("Felt",(s*.49,h+.015,z),(.026,r+.004,r+.013),36,14)

# The splitter, returns and perforations all follow the same quartic bow.
def bow(x):return -2.509+.062*x*x+.381*x**4
def fascia(t):
    x=1.63*(t-.5);r=abs(x)/.815
    b=.156+.016*r*r+.026*r**8
    h=.405+.023*r*r-.026*r**14
    return [(x,b+(h-b)*y,bow(x)+dz) for y,dz in [(.0,.065),(.0,-.025),(.03,-.033),(.11,-.027),(.185,-.011),(.824,-.011),(.94,-.029),(.997,-.029),(1,.012),(.89,.046)]]
section("Satin",fascia,144)
section("Screen",lambda t:[(x,y,z-.004) for x,y,z in [fascia(.011+.978*t)[k] for k in [3,4,5,6]]]+
        [(x,y,z+.002) for x,y,z in [fascia(.011+.978*t)[k] for k in [6,5,4,3]]],144)
def lip(t):
    x=1.814*(t-.5)
    r=abs(x)/.907
    return [(x,.145+.016*r*r+y,bow(x)+dz+.134*r**15) for y,dz in
            [(-.023,.217),(-.023,-.032),(-.016,-.041),(.008,-.039),(.014,-.023),(.021,.095),(.009,.214)]]
section("Carbon",lip,164)
for s in (-1,1):
    for i in range(2):
        def post(t):
            x=s*(.422+.078*t-.024*sin(pi*t)) if i==0 else s*(.81-.041*t)
            return [(x+s*dx,.158+.249*t+.005*i,bow(x+s*dx)+d) for dx,d in
                 [(-.069,.034),(-.029,-.041),(-.018,-.046),(.024,-.046),(.035,-.038),(.054,.044)]]
        section("Carbon",post,24)
    for j in range(3):
        h=.224+.059*j
        section("Satin",lambda t:[(s*x,h+y+.016*t*t,bow(x)+d) for x in [.468+.324*t] for y,d in
              [(-.009,.018),(-.006,-.031),(.002,-.038),(.005,-.032),(.009,.014)]],28)
    for j in range(2):
        x=s*(.156+.164*j)
        tube("Satin",lambda t:(x,.166+.239*t,bow(x)-.018),12,.0055,seed=(1,0,0))
# Louvered rear deck and wing flap attachment hardware. The twelve vanes
# sit above a recessed grille which follows the compound curvature of the lid.
def deck(x,z):
    return .884+.073*abs(x)-.134*(z-1.18)**2
section("Deck",lambda t:[(x,deck(x,z)+h,z) for z in [1.18+.51*t] for x,h in
           [(x,0) for x in [-.431,-.34,-.22,-.11,0,.11,.22,.34,.431]]+[(.431,-.028),(-.431,-.028)]],28)
for s in [-1,1]:
    for j in range(6):
        def rib(t):
            x=s*(.037+.066*j+.009*t)
            z=1.162+.546*t
            h=.027*(1-.36*t)*min(1,.02+min(t,1-t)*16)
            return [(x+u,deck(x,z)+v,z) for u,v in [(-.011,-.017),(-.009,.002),(-.006,h),(.005,h),(.011,.002),(.012,-.017)]]
        section("Gloss",rib,32)
    # Paired pivot cheeks, stainless axle and collars either side of the stay.
    for x in [.446,.49]:
        section("Satin",lambda t:[(s*(x+u),1.349+.052*t+v,1.597+.279*t)
            for u,v in [(-.006,-.028),(.006,-.028),(.006,.014+.015*sin(pi*t)),(-.006,.014+.015*sin(pi*t))]],26)
    for j in range(2):
        y=1.367+.024*j;z=1.744+.079*j
        tube("Alloy",lambda t:(s*(.431+.074*t),y,z),2,.007,sides=16)
        tube("Satin",lambda t:(s*(.452+.033*t),y,z),2,.014,sides=18)
    tube("Carbon",lambda t:(s*(.468-.022*t),1.389-.075*t+.018*sin(pi*t),1.828-.33*t),18,.015,.6)
    # Wing trailing edge, satin reinforcement at the foot of the upright.
    tube("Satin",lambda t:(s*.967*t,1.432+.008*t*t,1.999+.011*t*t),37,.004,.7)
    for j in range(2):
        x=s*(.415+.062*j)
        tube("Gloss",lambda t:(x,.916-.025*t,1.312+.334*t),15,.009,.66)
for name,(v,f) in parts.items():
    print(name,len(v),len(f))
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(v,[],f)
    mesh.update()
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    for face in bm.faces:face.smooth=True
    for edge in bm.edges:edge.smooth=edge.calc_face_angle(0)<.68
    bm.to_mesh(mesh);bm.free();mesh.update()
    mat=bpy.data.materials.new(name)
    mat.diffuse_color=(.06,.066,.074,1) if name!='Alloy' else (.5,.5,.52,1)
    obj.data.materials.append(mat)
    if name in ("Carbon","Satin"):
        bevel=obj.modifiers.new("Mould radius",'BEVEL')
        bevel.width=.0017;bevel.segments=3;bevel.angle_limit=.64
        bevel.use_clamp_overlap=False
        weight=obj.modifiers.new("Area normals",'WEIGHTED_NORMAL')
        weight.keep_sharp=True
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath('.cache/Aerokit.blend'),compress=True)
bpy.ops.export_scene.gltf(filepath=os.path.abspath('Game/Art/Aerokit.glb'),export_format='GLB',export_apply=True,export_yup=True,export_normals=True,export_materials='EXPORT')
