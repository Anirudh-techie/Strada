"""Driver-space interior tooling. All coordinates in metres, +Z towards driver.
Blender 5.x --background --python-exit-code 1 --python Tools/tailor.py"""
import sys,os
sys.path.insert(0,os.path.dirname(__file__))
from coach_shapes import *
def yaw(a):return Matrix.Rotation(a,4,'Y')
def roll(a):return Matrix.Rotation(a,4,'Z')
def face(x,y,z,yaw_angle=0,tilt=-.23):return at(x,y,z)@yaw(yaw_angle)@Matrix.Rotation(tilt,4,'X')
def pad(name,base,w,h,r,z,depth,bevel=.0017):
    block(name,(0,0,z-depth/2),(2*w,2*h,depth),min(r,bevel,depth*.46),base)
def reveal(name,base,w,h,r,lip=0.003,z=0,slope=0):
    layers=[]
    for gap,depth in [(0,-.008),(0,-.001),(.18,.0002),(.5,.00076),(.85,.0002),(1,-.0007),(1,-.007)]:
        layers.append(rounded(w-gap*lip,h-gap*lip,max(.0006,r-lip*gap),z+depth,slope))
    loft(name,base,layers)
def ring(m,b,r,t=.002,z=0):
    annulus(m,b,[(r,z-.007),(r,z-.00091),(r-t*.12,z),(r-t*.43,z+.00029),(r-t*.86,z+.00019),(r-t,z-.00091),(r-t,z-.008)])
def puck(m,b,r,z=0,depth=.008):
    annulus(m,b,[(.0001,z-depth),(r,z-depth),(r,z-.001),(r-.00055,z),(r*.5,z+.00032),(.0001,z+.00037)])
def seam(base,name,width,y,z,step=.0065):
    for j in range(round(width/step)):
        block(name,(step*j-width*.5,y,z),(step*.673,.00117,.00129),.00042,base)
def span(name,p,q,w,h,r):
    start,end=Vector(p),Vector(q);v=end-start
    trans=Matrix.Translation((start+end)*.5)@v.to_track_quat('Z','Y').to_matrix().to_4x4()
    block(name,(0,0,0),(w,h,v.length),r,trans)
    return trans
def rotary(b,r,finish='nickel',cap='inset'):
    ring(finish,b,r,.0026,.011)
    puck(cap,b,r-.002,.011)
    for j in range(34):
        block('graphite',(0,r-.0006,.004),(.0013,.00165,.012),.00047,b@roll(j*pi/17))
    block('white',(0,r*.7,.01153),(.0012,r*.3,.0007),.00031,b)
def outlet(b,w,h,k=0,slope=0):
    # moulded return, rubber gasket, brushed frame, rear fins, main flaps, textured thumb tab
    reveal('hide',b,w+.012,h+.012,.016,.011,-.004,slope)
    reveal('inset',b,w+.005,h+.005,.013,.008,.001,slope)
    reveal('nickel' if k!=3 else 'rim',b,w+.003,h+.003,.012,.0032,.002,slope)
    reveal('shadow',b,w,h,.009,.004,.0006,slope)
    block('shadow',(0,0,-.024),(w*2.11,h*2.16,.012),.004,b)
    n=int((w-.004)/.012)
    for i in range(-n,n+1):block('graphite',(.012*i,0,-.009),(.00192,2*h-.009,.016),.00087,b)
    n=max(2,int(h/.011))
    for i in range(-n,n+1):
        v=(h-.008)*i/n
        block('inset',(slope*v,v,-.009),(2*w-.008,.0036,.018),.00116,b,-.112)
        block('rim',(slope*v,v+.001,0),(2*w-.009,.00098,.00113),.00038,b)
    block('nickel' if k!=3 else 'graphite',(0,0,.002),(.037,.009,.007),.0029,b)
    for i in range(-6,7):block('inset',(.00227*i,0,.00535),(.0016,.0049,.00135),.00041,b)
def turbine(b):
    annulus('hide',b,[(.078,-.138),(.084,-.095),(.078,-.052),(.073,-.022),(.065,-.004),(.059,.001),(.049,-.001),(.045,-.115)])
    ring('graphite',b,.064,.008,.003)
    ring('nickel',b,.059,.0034,.005)
    ring('rim',b,.055,.007,.0055)
    ring('nickel',b,.049,.0018,.004)
    puck('shadow',b,.05,-.026)
    for i in range(-4,5):
        w=math.sqrt(.049**2-(.0104*i)**2)
        block('graphite',(0,i*.0104,-.008),(2*w,.004,.018),.00173,b,-.146)
        block('rim',(0,i*.0104+.001,0),(2*w,.0011,.002),.00038,b)
        block('inset',(i*.0104,0,-.018),(.002,2*w,.008),.0008,b)
    block('nickel',(0,0,.004),(.043,.01,.008),.0031,b)
    block('shadow',(0,0,.007),(.035,.006,.004),.0014,b)
    for j in range(-7,8):block('rim',(.0021*j,0,.009),(.0011,.0052,.0015),.0004,b)
    for j in range(9):block('rim',(0,.053,.006),(.0011,.004,.001),.00039,b@roll(.105*(j-4)))
def base(k):
    side=1 if k<3 else -1
    # Upper cowl tangent to the glass, including a recessed lower flange.
    center=.34*side
    top=[0,-.251,-.255,-.264,-.267][k]
    front=[0,-.663,-.681,-.676,-.74][k]
    j0=len(batches['hide',.0031][0])
    arch('hide',at(center,top,0),.812,.011,[
        (-.174,front-.099),(-.112,front),(-.052,front+.002),(-.033,front-.003),
        (-.019,front-.032),(-.007,front-.088),(.002,-.858),(-.008,-1.036),
        (-.024,-1.169),(-.051,-1.214),(-.089,-1.218),(-.13,-1.064)],.0031)
    v=batches['hide',.0031][0]
    for j in range(j0,len(v)):
        x,d,y=v[j];q=max(0,min(1,(.291-abs(x))/.066))
        v[j]=(x,d+.148*q*q*(3-2*q)*max(0,min(1,(1.15-d)/.27)),y)
    block('shadow',(center,-.515,-.91),(1.65,.43,.29),.031)
    block('inset',(center,-.502,-.756),(1.578,.204,.181),.043)
    block('shadow',(center,-.293,-1.065),(1.62,.027,.042),.008)
    arch('shadow',at(center,top,0),.739,.011,[(-.01,-.974),(-.005,-.971),(-.001,-.976),(-.004,-1.013),(-.012,-1.016)],.002)
    for j in range(156):
        t=j/78-1
        block('rim',(center+t*.734,top-.004+.011*(1-t*t)-.017*t**12,-.994-.035*t*t),(.0028,.006,.033),.00078)
    for s in [-1,1]:
        w=[0,.094,.096,.063,.055][k]
        p=(center+s*[0,.594,.582,.616,.621][k],.203,-.104)
        q=(center+s*.765,-.32,[0,-.763,-.793,-.848,-.808][k])
        post=span('hide' if k!=4 else 'inset',p,q,w,w*.9,w*.358)
        h=(Vector(q)-Vector(p)).length
        block('shadow',(-s*w*.49,.004,0),(.023,.043,h+.014),.009,post)
        block('nickel' if k==4 else 'graphite',(-s*w*.423,.026,0),(.004,.0031,h),.0013,post)
        block('hide',(center+s*.8,-.319,-.794),(.135,.149,.26),.042)
        block('shadow',(center+s*.799,-.25,-.398),(.039,.026,.795),.007)
        block('rim',(center+s*.777,-.25,-.4),(.004,.005,.796),.0018)
        x=center+s*.822
        block('hide',(x,-.364,-.371),(.164,.219,.81),.047)
        # Continuous door card and footwell. The underside is in view when
        # the camera backs away under load. Overlap the sill and bulkhead.
        block('shadow',(x,-.607,-.364),(.167,.445,.944),.035)
        block('vinyl',(x-s*.091,-.506,-.436),(.054,.212,.732),.025)
        block('inset',(center+s*.711,-.511,-.736),(.172,.382,.27),.037)
        block('shadow',(center+s*.717,-.285,-.751),(.122,.067,.207),.022)
        block('graphite',(x-s*.098,-.397,-.436),(.018,.011,.704),.0043)
        block('shadow',(x-s*.095,-.389,-.436),(.022,.007,.692),.003)
        block('tan' if k==2 else 'inset',(x-s*.075,-.321,-.381),(.036,.095,.746),.014)
        block('rim' if k==3 else 'nickel',(x-s*.093,-.309,-.383),(.005,.003,.739),.0014)
        if k<3:
            seam(at(x-s*.092,-.298,-.394)@yaw(pi*.5),'thread',.745,0,0)
            tweeter=face(center+s*.65,top+.0005,-.887,.096*s,-1.46)
            ring('inset',tweeter,.044,.004,.006)
            ring('rim',tweeter,.041,.0011,.007)
            puck('grille',tweeter,.04,.0056)
    # Steering column shroud and stalks fixed on the dash.
    col=face(0,-.376,-.62,0,-.28)
    block('graphite',(0,0,0),(.144,.105,.176),.033,col)
    for s in [-1,1]:
        stalk=col@roll(s*.122)@at(.139*s,.007,0)@yaw(s*pi*.5)
        block('shadow',(0,0,-.05),(.021,.022,.105),.009,stalk)
        for j in range(3):
            puck('inset',stalk,.016,.003+.015*j,.0146)
            ring('rim',stalk,.0153,.0007,.003+.015*j)
        for j in range(7):block('white',(-.016,0,.006+j*.002),(.0008,.003,.001),.00027,stalk)
def cluster(k):
    x=[0,.384,.409,.39,.351][k]
    d=face(0,[0,-.304,-.305,-.312,-.311][k],[0,-.705,-.699,-.692,-.725][k],0,-.235 if k!=4 else -.117)
    w=x*.5;h=x/6
    block('shadow',(0,0,-.043),(x+.043,h*2+.038,.084),.019,d)
    if k==4:return d
    rise=[0,.029,.016,.011][k]
    arch('hide',d,w+.026,rise,[(h-.008,-.173),(h+.026,-.15),(h+.035,-.085),(h+.031,-.017),
        (h+.023,.019),(h+.012,.043),(h+.005,.045),(h-.001,.037),(h-.003,.011)],.004)
    arch('graphite',d,w+.022,rise,[(h+.002,.036),(h+.007,.044),(h+.004,.0455),(h+.001,.044),(h-.002,.031)],.00076)
    for j in range(-36,37):
        t=j/36
        block('thread' if k<=2 else 'inset',(t*(w+.022),h+.015+rise*(1-t*t)-.015*t**12,.0415-.035*t*t),(.004,.0013,.00172),.0004,d)
    reveal('inset',d,w+.016,h+.014,.027,.016,.014)
    reveal('rim' if k==3 else 'nickel',d,w+.003,h+.003,.016,.00197,.015)
    return d
def consoles(k,d):
    if k==1:
        # GT-R R35 twin stitched crash pad, turbine outlets, centre telemetry pod.
        turbine(face(-.303,-.315,-.605,.18))
        turbine(face(.559,-.32,-.64,-.2))
        b=face(.353,-.322,-.644,-.261,-.236)
        block('hide',(0,0,-.088),(.287,.215,.192),.039,b)
        block('rim',(0,-.093,-.003),(.245,.324,.041),.019,b)
        block('piano',(0,-.083,.009),(.23,.312,.024),.012,b)
        arch('hide',b,.136,.018,[(.059,-.119),(.094,-.096),(.09,-.027),(.083,.021),(.069,.047),(.064,.044),(.055,.004)],.004)
        reveal('nickel',b,.105,.06,.008,.002,.027)
        reveal('inset',b,.103,.058,.008,.005,.026)
        for s in [-1,1]:
            rotary(b@at(s*.087,-.082,.021),.015)
            for j in range(3):
                block('shadow',(s*(.014+j*.021),-.081,.024),(.0204,.016,.006),.002,b)
                block('white',(s*(.014+j*.021),-.081,.0271),(.007,.00158,.00067),.00028,b)
            outlet(b@at(.056*s,-.147,.05),.049,.031)
        for i in [0,1]:
            seam(at(.728,-.294-i*.005,-.667),'thread',.57,0,0)
        for x in (-.097,.097):
            ring('rim',d@at(x,.0009,0),.0398,.003,.011)
            ring('nickel',d@at(x,.0009,0),.0385,.00145,.012)
        ring('rim',d,.058,.004,.016)
        ring('nickel',d,.055,.00164,.016)
    if k==2:
        # C7 Kalahari trim, canted vent and an asymmetrical grab rail along the centre stack.
        b=face(.364,-.359,-.657,-.325,-.275)
        arch('tan',at(.764,-.325,-.643),.384,.025,[(-.201,-.129),(.005,-.111),(.018,-.067),(.025,-.009),(.016,.009),(-.173,.063)],.008)
        block('tan',(-.309,-.424,-.724),(.229,.306,.139),.043)
        # Blend the canted driver's vent into a stitched, recessed leather
        # pod. The diagonal outer flange used to terminate in open space.
        pod=face(-.303,-.319,-.559,.263,-.316)
        loft('tan',pod,[rounded(w,h,r,z,-.203) for w,h,r,z in [
             (.131,.122,.046,-.164),(.118,.109,.042,-.125),(.105,.103,.039,-.066),
             (.091,.093,.031,-.028),(.083,.086,.026,-.016),(.077,.078,.022,-.009),
             (.059,.06,.013,-.009)]])
        reveal('shadow',pod,.073,.076,.019,.005,-.008,-.203)
        outlet(pod,.058,.061,2,-.203)
        pocket=face(-.293,-.439,-.593,.268,-.24)
        block('tan',(0,0,-.052),(.189,.108,.094),.022,pocket)
        pad('piano',pocket,.076,.024,.01,0,.019,.008)
        reveal('graphite',pocket,.077,.024,.009,.002,.001)
        rotary(pocket@at(-.041,0,.002),.016)
        for j in range(3):
            block('inset',(.002+j*.021,0,.001),(.02,.026,.006),.002,pocket)
            block('white',(.002+j*.021,0,.0043),(.006,.0015,.0005),.00019,pocket)
        seam(pocket,'thread',.136,.029,-.0044)
        seam(pocket,'thread',.136,.033,-.0044)
        block('hide',(0,-.015,-.071),(.302,.268,.157),.034,b)
        block('carbon',(0,-.083,.006),(.256,.332,.029),.012,b)
        reveal('rim',b,.109,.068,.012,.008,.03)
        reveal('nickel',b,.104,.062,.007,.002,.031)
        reveal('shadow',b,.102,.06,.006,.004,.029)
        for s in [-1,1]:
            rotary(b@at(.092*s,-.085,.018),.015)
            for j in range(4):
                block('inset',(s*(.01+j*.019),-.085,.022),(.0182,.016,.009),.002,b)
                block('white',(s*(.01+j*.019),-.085,.027),(.006,.00135,.00068),.00029,b)
        outlet(face(.535,-.36,-.597,-.389,-.25),.033,.083,2,.097)
        # Swept, padded buttress around the passenger return. Cross-section stays round on the bend.
        pts=[(.169,-.258,-.746),(.272,-.231,-.668),(.427,-.233,-.616),(.526,-.255,-.55),(.578,-.334,-.482),(.559,-.481,-.372)]
        curve=[]
        for i in range(len(pts)-1):
            a,b1,c,e=[Vector(pts[max(0,min(j,len(pts)-1))]) for j in [i-1,i,i+1,i+2]]
            for t in (v/18 for v in range(18)):
                curve.append(b1+.5*t*(c-a+t*(2*a-5*b1+4*c-e+t*(3*(b1-c)+e-a))))
        for mat,rad,shift in [('tan',.021,0),('nickel',.004,-.0205),('shadow',.002,-.015)]:
            layers=[]
            for i,p in enumerate(curve):
                v=(curve[min(i+1,len(curve)-1)]-curve[max(i-1,0)]).normalized()
                u=Vector((0,0,1)).cross(v).normalized();w=v.cross(u)
                layer=[p+u*(shift+rad*cos(a*pi/16))+w*(rad*sin(a*pi/16)+(.011 if shift else 0)) for a in range(32)]
                if not shift and 1<i<len(curve)-1:span('thread',p+w*.02072+u*.003,p+w*.02072+u*.003+v*.0036,.0012,.0012,.00048)
                layers.append(layer)
            loft(mat,Matrix.Identity(4),layers+[[p for _ in range(32)] for p in (curve[-1],curve[0])])
        for j in [-1,1]:
            e=d@at(j*.124,.001,0)
            ring('rim',e,.049,.004,.011)
            ring('nickel',e,.046,.00155,.012)
        reveal('carbon',d,.074,.065,.034,.007,.008)
    if k==3:
        # NSX's low swept black binnacle and twin satellite switch nacelles.
        for s in [-1,1]:
            v=face(s*.221,-.333,-.603,-.343*s,-.277)
            block('hide',(0,0,-.062),(.081,.157,.131),.024,v)
            block('graphite',(0,-.006,0),(.065,.132,.031),.013,v)
            rotary(v@at(0,.029,.017),.019,'inset','graphite')
            for j in range(3):
                y=-.008-.019*j
                block('inset',(0,y,.018),(.048,.0174,.008),.0032,v)
                block('white',(-.006,y,.0222),(.012,.0011,.0006),.00025,v)
                block('amber',(.015,y,.0223),(.003,.003,.0009),.00039,v)
        outlet(face(.328,-.322,-.666,.146,-.2),.062,.037,3)
        b=face(-.365,-.351,-.67,.218,-.237)
        block('hide',(0,-.04,-.066),(.244,.311,.13),.026,b)
        block('graphite',(0,-.063,.002),(.229,.293,.031),.015,b)
        for s in [-1,1]:outlet(b@at(.054*s,.04,.036),.045,.029,3)
        block('shadow',(0,-.057,.02),(.208,.098,.015),.007,b)
        block('piano',(0,-.042,.029),(.147,.044,.006),.002,b)
        for s in [-1,1]:rotary(b@at(.087*s,-.05,.023),.013,'graphite')
        for j in range(-3,4):
            block('inset',(.024*j,-.084,.03),(.023,.021,.008),.002,b)
            block('amber',(.024*j,-.078,.0343),(.005,.0011,.0007),.00025,b)
        for j in [-1,1]:
            ring('shadow',d@at(j*.064,0,0),.054,.0027,.009)
        block('hide',(-.787,-.394,-.713),(.637,.226,.144),.04)
        block('rim',(-.787,-.36,-.64),(.639,.003,.003),.0012)
    if k==4:
        # KPGC110. Two deep main cans flanked by five smaller instruments in the turned fascia.
        block('hide',(-.344,-.359,-.795),(1.47,.246,.141),.041)
        arch('hide',at(-.25,-.241,-.736),.623,.003,[
            (-.021,-.177),(.003,-.145),(.006,-.042),(.004,.023),(-.005,.052),(-.018,.056),(-.025,.045)],.004)
        block('metal',(-.25,0,.004),(1.174,.154,.015),.007,d)
        reveal('nickel',d@at(-.25,0,0),.587,.077,.01,.003,.015)
        block('shadow',(-.25,-.089,.012),(1.18,.026,.018),.007,d)
        block('nickel',(-.25,-.081,.021),(1.172,.003,.004),.0012,d)
        for i in range(7):
            x=[.073,-.073,-.21,-.311,-.412,-.513,-.614][i]
            e=d@at(x,0,.016)
            r=.061 if i<2 else .041
            annulus('inset',e,[(r+.007,-.016),(r+.008,.004),(r+.005,.022),(r,.027),(r-.002,.022),(r-.006,.003),(r-.006,-.011)])
            ring('nickel',e,r+.004,.0032,.026)
            ring('rim',e,r-.001,.001,.022)
            for a in [-1,1]:
                screw=e@at(a*(r+.007),r*.746,-.002)
                puck('rim',screw,.0027)
                block('shadow',(0,0,.0006),(.0037,.00067,.00072),.00023,screw@roll(x*20))
        outlet(d@at(.243,0,.04),.054,.036,4)
        for i in range(7):
            e=d@at(.241-.08*i,-.122,.02)
            rotary(e,.015,'nickel')
            puck('white',e,.003,.012)
def steering(k):
    # The wheel is modelled about the column axis. Its entire local assembly is animated at runtime.
    r=[0,.163,.159,.17,.176][k]
    def center(a):
        x=r*cos(a);y=r*sin(a)
        if k==2:y=max(y,-.144)
        return Vector((x,y,0))
    def thick(a):
        rise=math.exp(-((abs(cos(a))-.92)/.083)**2) if sin(a)>0 else 0
        return [.017,.0186,.019,.016,.013][k]+rise*(.0047 if k<3 else .0013)
    def pt(a,t,offset=0):
        v=center(a);u=(center(a+.015)-center(a-.015)).normalized()
        amount=thick(a)+offset
        return v+Vector((u.y*amount*cos(t),-u.x*amount*cos(t),amount*1.088*sin(t)))
    def strip(a,offset=0):
        return [pt(a,i*pi/16,offset) for i in range(32)]
    loft('wheelhide' if k<4 else 'wheelvinyl',Matrix.Identity(4),[strip(j*pi/144) for j in range(288)])
    for j in range(153):
        a=2*pi*j/153
        # Cross-stitches along the inner channel and needle holes at the ends.
        for q in [-1,1]:
            g=2.46
            span('wheelthread',pt(a,g+.114*q,.00027),pt(a+.023,g-.114*q,.00027),.00089,.00098,.00031)
        if k==4 and j%9==0:puck('wheelrim',at(*pt(a,1.57)),.0026,.0007,.003)
    for j in [-1,1]:
        if k<=2:
            for a in [.79,-.66]:
                angle=(pi-a if j<0 else a)
                z=at(*center(angle))@roll(angle-pi/2)
                annulus('wheelinset',z@Matrix.Rotation(pi/2,4,'Y'),[(thick(angle)*s,t) for s,t in [(1,-.002),(1.094,-.0013),(1.094,.0013),(1,.002)]])
        if k<4:
            b=roll((.093 if k==1 else -.064)*j)
            block('wheelrim' if k!=3 else 'wheelhide',(j*.103,0,-.006),(.128,.054 if k!=3 else .048,.026),.011,b)
            block('wheelgraphite' if k!=3 else 'wheelinset',(j*.104,0,.003),(.088,.044,.014),.006,b)
            if k<=2:
                e=b@at(j*.105,.002,.011)
                reveal('wheelnickel',e,.036,.024,.011,.002)
                for i in [-1,0,1]:
                    block('wheelinset',(j*.007,.013*i,.0006),(.033,.0126,.006),.0022,e)
                    block('wheelwhite',(j*.007,.013*i,.0037),(.007,.0015,.0005),.00021,e)
                block('wheelrim',(-.021*j,0,.006),(.012,.035,.011),.004,e)
                for i in range(-5,6):block('wheelshadow',(-.021*j,.0023*i,.0114),(.009,.00073,.00089),.00028,e)
                paddle=at(j*.128,.043,-.044)@roll(j*.236)
                block('wheelshadow',(0,0,-.003),(.026,.135,.018),.008,paddle)
                block('wheelnickel',(0,0,.003),(.024,.132,.009),.004,paddle)
                block('wheelrim',(0,.044,.0074),(.016,.032,.004),.0016,paddle)
                block('wheelwhite',(0,.044,.0095),(.01,.0014,.0006),.00024,paddle)
                if j>0:block('wheelwhite',(0,.044,.0097),(.0014,.01,.00061),.00024,paddle)
                span('wheelrim' if k==1 else 'wheelnickel',(j*.028,-.04,0),(j*.013,-.151,-.002),.017,.015,.005)
            else:
                block('wheelshadow',(j*.111,.004,.012),(.039,.026,.01),.004,b)
                block('wheelwhite',(j*.111,.005,.017),(.011,.0014,.0006),.00021,b)
                span('wheelgraphite',(j*.047,-.045,0),(j*.058,-.16,-.001),.047,.028,.013)
    if k==4:
        for a in [-.189,pi+.189,-pi/2]:
            b=roll(a)
            # Pierced spokes. Two separate rails and machined semicircular shoulders.
            for s in [-1,1]:block('wheelrim',(.099,s*.013,0),(.157,.007,.0055),.0023,b)
            for i in range(4):
                e=b@at(.061+.029*i,0,0);r=.0097-i*.00039
                # Connect a rectangular envelope to the circular cut edge.
                loft('wheelrim',e,[rounded(.01452,.0149,.0016,z) for z in [-.0027,.0027]]+
                     [[(rad*cos(pi*(j+.06)/20),rad*sin(pi*(j+.06)/20),z) for j in range(40)] for rad,z in [(r+.0008,.0027),(r,.0023),(r,-.0022),(r+.0008,-.0027)]])
                ring('wheelnickel',e,r+.0008,.001,.0029)
        puck('wheelrim',at(0,0,0),.055,.009,.022)
        puck('wheelinset',at(0,0,0),.043,.027,.019)
        ring('wheelnickel',at(0,0,0),.044,.0015,.028)
        for j in range(6):puck('wheelnickel',roll(j*pi/3)@at(0,.049,.011),.0027)
    if k in (1,2):
        b=at(0,0,0)
        ring('wheelnickel',b,.069 if k==1 else .065,.0032,.023)
        annulus('wheelvinyl',b,[(.0001,-.018),(.061,-.015),(.067,.003),(.065,.021),(.062,.026),(.05,.031),(.026,.033),(.0001,.0337)])
        ring('wheelrim',b,.056,.0013,.0301)
        seam(at(0,-.045,.0325),'wheelgraphite',.042,0,0,.0041)
    if k==3:
        block('wheelvinyl',(0,-.009,.006),(.168,.118,.056),.026)
        reveal('wheelgraphite',at(0,-.009,0),.078,.052,.023,.0014,.034)
        reveal('wheelnickel',at(0,.008,0),.024,.019,.007,.0022,.035)
        for j in range(-1,2,2):block('wheelnickel',(.013*j,.008,.035),(.005,.027,.0025),.00092)
        block('wheelnickel',(0,.006,.035),(.026,.006,.0025),.00093)
for k,code in enumerate(['r35','c7','nsx','c110'],1):
    bpy.ops.wm.read_factory_settings(use_empty=True);batches.clear()
    base(k)
    consoles(k,cluster(k))
    steering(k)
    publish('Cabin'+code)
