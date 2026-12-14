"""Porsche 992 cockpit. Run from the project root in Blender 5.x."""
import sys,os
sys.path.insert(0,os.path.dirname(__file__))
from coach_shapes import *
dash=at(0,-.308,-.713,-.275)
# Double radius brow and a recessed aluminium lip.
arch('hide',dash,.233,.024,[(.068,-.102),(.106,-.094),(.115,-.053),(.11,.006),(.1,.043),(.082,.085),(.075,.086),(.068,.077),(.061,.021)],.004)
arch('graphite',dash,.225,.02,[(.069,.078),(.072,.085),(.068,.086),(.062,.072)],.0012)
arch('nickel',dash,.216,.02,[(.069,.086),(.071,.085),(.071,.0865),(.069,.087)],.0004)
for j in range(79):
    t=j/39-1
    block('thread',(t*.224,.089+.024*(1-t*t)-.014*t**12,.073-.035*t*t),(.0037,.0013,.0034),.00045,dash)
block('graphite',(0,-.008,.001),(.452,.179,.067),.023,dash)
# Loft closed contours for the rolled pads, vent reveals and chronometer.
# Cross-sections are in driver space to keep exact registration with the dials.
# Dashboard stopwatch under a curved leather cowl. The moving hand and the
# numerals in the calibrated face stream are added by the runtime.
clock=at(.34,-.209,-.826)@Matrix.Rotation(-.302,4,'Y')@Matrix.Rotation(-.204,4,'X')
rings=[]
for rad,z,floor in [(.064,-.155,-.148),(.073,-.095,-.032),(.068,-.043,-.007),
                    (.0605,-.006,-.002),(.058,.007,0),(.055,.013,0),
                    (.051,.014,0),(.049,.011,0),(.048,-.018,0),(.056,-.116,-.152)]:
    ring=[]
    for i in range(96):
        t=i*pi/48
        below=max(0,-sin(t))
        ring.append((rad*cos(t)*(1+.84*below),rad*sin(t)*(1+.47*below)+floor,
                     z-.016*below-.052*below**2))
    rings.append(ring)
loft('hide',clock,rings)
annulus('shadow',clock,[(.051,-.021),(.051,.008),(.047,.011),(.041,.009),(.041,-.019)])
annulus('nickel',clock,[(.048,.009),(.0477,.012),(.047,.0127),(.046,.0129),(.045,.0124),(.044,.011),(.044,.009)])
annulus('inset',clock,[(.0443,.012),(.0437,.012),(.042,.009),(.0418,.004),(.036,.002),(.038,-.008),(.044,-.009)])
for i in range(-13,14):
    a=i*.105
    loc=clock@Matrix.Rotation(a,4,'Z')
    block('thread',(0,.056,.0117),(.0035,.0011,.0011),.00032,loc)

# A continuous fascia beneath the instrument hood, following the glass edge.
loft('inset',dash,[rounded(*v) for v in [
    (.227,.086,.019,.014),(.225,.084,.017,.037),(.222,.081,.016,.047),
    (.216,.074,.013,.051),(.212,.071,.012,.049),(.208,.067,.011,.044),
    (.209,.068,.011,.033),(.217,.077,.016,.01)]])
loft('rim',dash,[rounded(*v) for v in [
    (.218,.076,.014,.048),(.217,.075,.014,.0515),(.216,.074,.013,.052),
    (.215,.073,.013,.051),(.215,.073,.013,.048)]])

# Recessed ducts with a machined bezel, pitched vanes and fluted aluminium tab.
for c in [-.283,.304]:
    sign=1 if c>0 else -1
    vent=at(c,-.319,-.566)@Matrix.Rotation(-sign*.142,4,'Y')@Matrix.Rotation(-.245,4,'X')
    def reveal(name,prof):
        loft(name,vent,[rounded(rx,ry,r,z,.102*sign) for rx,ry,r,z in prof])
    reveal('hide',[(.105,.087,.033,-.189),(.105,.083,.034,-.092),
          (.094,.072,.027,-.026),(.09,.065,.023,.003),(.085,.058,.019,.012),
          (.077,.052,.017,.014),(.07,.048,.014,.01),(.069,.05,.017,-.152)])
    reveal('graphite',[(.082,.054,.016,-.029),(.081,.054,.016,.009),
          (.08,.053,.016,.018),(.076,.05,.015,.0235),(.071,.046,.011,.024),(.066,.042,.011,.021),
          (.065,.042,.009,-.024)])
    reveal('nickel',[(.076,.05,.014,.022),(.075,.049,.014,.0245),(.074,.048,.013,.025),
          (.073,.047,.012,.025),(.072,.046,.012,.024),(.072,.046,.012,.021)])
    reveal('shadow',[(.072,.046,.011,.021),(.071,.045,.011,.024),(.068,.042,.009,.022),
          (.066,.04,.009,.019),(.065,.039,.009,-.015),(.069,.042,.009,-.024)])
    block('shadow',(0,0,-.018),(.148,.094,.007),.003,vent)
    for j in range(-3,4):
        r=.126-.0016*abs(j)
        block('inset',(.001*j*sign,.0104*j,.008),(r,.0035,.023),.0016,vent,-.133)
        block('rim',(.001*j*sign,.0104*j+.0018,.019),(r-.002,.00085,.0018),.0004,vent,-.133)
    for j in range(-5,6):
        block('inset',(.0113*j,0,-.006),(.0018,.078,.006),.00073,vent)
    block('shadow',(0,0,.018),(.045,.012,.011),.004,vent)
    block('nickel',(0,.0008,.022),(.041,.0087,.009),.0031,vent)
    block('inset',(0,.0008,.026),(.033,.006,.004),.0018,vent)
    for j in range(-6,7):
        block('rim',(.00225*j,.0008,.028),(.00067,.004,.00094),.00031,vent)
    for j in range(-4,5):
        block('shadow',(.0066*j,-.050,-.001),(.004,.002,.005),.0006,vent)
    # Moulded roller housing below the final vane. The groove and each
    # raised flute share the same axle and wrap behind the escutcheon.
    roller=vent@at(0,-.0536,.018)
    block('shadow',(0,0,.0005),(.054,.009,.006),.0035,roller)
    block('rim',(0,0,.0021),(.044,.006,.005),.0023,roller)
    for j in range(-10,11):
        block('inset',(.00197*j,0,.0042),(.00112,.0056,.002),.00043,roller)
    for j in (-1,1):
        block('nickel',(.028*j,0,.003),(.0031,.0011,.001),.00037,roller)
    block('nickel',(.028,0,.0031),(.0011,.0031,.001),.0004,roller)
# Brushed inlay and switch strip along the passenger-side dash.
block('graphite',(.705,-.364,-.674),(.915,.123,.063),.019,angle=-.2)
block('carbon',(.72,-.365,-.641),(.904,.107,.019),.0082,angle=-.21)
block('rim',(.72,-.319,-.631),(.914,.0032,.011),.0014,angle=-.21)
for j in range(80):
    x=.38+.008*j
    block('thread',(x,-.31,-.628),(.0053,.00093,.0013),.00036)
# Brushed finisher under the driver's side and passenger panel.
block('shadow',(.712,-.411,-.634),(.882,.021,.019),.005,angle=-.21)
block('nickel',(.712,-.407,-.624),(.882,.0022,.005),.00103,angle=-.21)
block('carbon',(.712,-.432,-.648),(.885,.037,.014),.004,angle=-.25)
# A moulded door rail and dark rubber reveal inside the driver's side glass.
block('hide',(-.488,-.341,-.383),(.151,.211,.780),.043)
block('inset',(-.416,-.284,-.368),(.031,.075,.706),.0145)
block('carbon',(-.404,-.286,-.359),(.017,.052,.684),.0072)
block('rim',(-.395,-.264,-.361),(.007,.0031,.666),.00135)
block('nickel',(-.395,-.309,-.361),(.004,.0021,.659),.00092)
for i in range(80):block('thread',(-.409,-.253,-.663+i*.0078),(.002,.0011,.0053),.00052)
# Continuous leather crash pad, inset dash seam, demister frame and layered A-post.
# The lower lip returns behind the vent pods and the instrument binnacle.
first_pad=len(batches['hide',.0031][0])
arch('hide',at(.34,0,0),.803,.014,[(-.366,-.747),(-.313,-.649),(-.293,-.642),
      (-.282,-.645),(-.270,-.659),(-.257,-.713),(-.246,-.804),(-.245,-.961),
      (-.25,-1.13),(-.269,-1.245),(-.294,-1.256),(-.353,-1.118)],.0031)
# Recess the forward face around the instrument pack. Return the pad behind
# the display before it intersects the illuminated glass.
pad=batches['hide',.0031][0]
for i in range(first_pad,len(pad)):
    x,minus_z,y=pad[i]
    a=max(0,min(1,(.312-abs(x))/.087))
    c=max(0,min(1,(1.106-minus_z)/.265))
    pad[i]=(x,minus_z+.207*c*a*a*(3-2*a),y-.043)
for row in range(2):
    for j in range(184):
        t=j/92.-1
        x=.34+.801*t
        if -.312<x<.312:continue
        block('thread' if row==0 else 'graphite',(x,-.3096+.014*(1-t*t)-.017*t**12+.0018*row,
            -.669-.035*t*t-.007*row),(.00575,.00143,.00158),.00053,angle=.205)
arch('shadow',at(.34,-.052,0),.788,.012,[(-.260,-1.11),(-.233,-1.112),(-.234,-1.174),(-.258,-1.181)],.0025)
arch('rim',at(.34,-.052,0),.788,.012,[(-.255,-1.106),(-.231,-1.109),(-.231,-1.114),(-.256,-1.118)],.0011)
for i in range(146):
    t=i/73.-1
    block('graphite',(.34+t*.783,-.285+.012*(1-t*t)-.017*t**12,-1.145-.035*t*t),
          (.0038,.006,.06),.00097)
# Padded pillar with a narrow return, adjacent windshield gasket and two stepped door seals.
for s in [-1,1]:
    top=Vector((.337+s*.591,.194,-.075))
    foot=Vector((.337+s*.758,-.307,-.755))
    d=foot-top
    trans=Matrix.Translation((top+foot)*.5)@d.to_track_quat('Z','Y').to_matrix().to_4x4()
    block('hide',(0,0,0),(.102,.089,d.length+.041),.037,trans)
    block('shadow',(-s*.046,.013,0),(.022,.043,d.length+.037),.009,trans)
    block('rim',(-s*.041,.031,.009),(.004,.0031,d.length),.0014,trans)
    for i in range(103):
        block('graphite',(-s*.019,.0447,.0043+(i-52)*.008),(.0018,.0017,.0048),.00063,trans)
    block('shadow',(.34+s*.798,-.248,-.382),(.039,.027,.755),.008)
    block('rim',(.34+s*.779,-.244,-.382),(.006,.006,.746),.0024)
    # A padded return underneath the A-pillar covers the edge of the dash.
    knee=at(.34+s*.798,-.3,-.752,-.03)
    block('hide',(0,0,0),(.122,.123,.26),.042,knee)
    block('shadow',(0,-.058,.009),(.124,.017,.24),.007,knee)
# Steering-wheel hardware bakes in its installed position, then follows
# the animated wheel pivot. The paddles flare towards the fingertip, with
# a stepped return and a narrow cooler highlight on their leading edge.
steering=at(0,-.345,-.498,-.275)
for side in (-1,1):
    wing=steering@Matrix.Rotation(.098*side,4,'Z')
    def spoke(material,rows):
        contours=[]
        for x,y,depth,radius,offset in rows:
            contour=[]
            for a,b,z in rounded(depth,y,radius,x):
                contour.append((side*z,b,a+offset))
            contours.append(contour)
        loft(material,wing,contours)
    spoke('wheelcarbon',[(.039,.024,.014,.009,0),(.068,.026,.014,.009,0),
            (.093,.025,.012,.006,.002),(.129,.023,.012,.006,.003),(.153,.021,.011,.007,.003),
            (.156,.018,.005,.004,0),(.081,.014,.005,.003,0)])
    for j in [-1,1]:
        block('wheelnickel',(.1*side,.0219*j,.012),(.083,.0016,.0032),.0007,wing)
    # A lower bowl and two retaining clips for the satellite controls.
    block('wheelrim',(.096*side,-.034,.001),(.054,.043,.021),.009,steering)
    block('wheelinset',(.096*side,-.034,.003),(.051,.04,.022),.008,steering)
    centre=steering@at(side*.102,.001,.015)
    annulus('wheelrim',centre,[(.018,-.004),(.018,.009),(.017,.011),(.015,.012),(.013,.011),(.013,-.004)])
    for i in range(36):
        block('wheelinset',(0,.01795,.006),(.00086,.0014,.0064),.00029,centre@Matrix.Rotation(2*pi*i/36,4,'Z'))
    blade=steering@at(side*.121,.039,-.043)@Matrix.Rotation(.165*side,4,'Z')
    loft('wheelrim',blade,[rounded(x,y,r,z) for x,y,r,z in [
        (.011,.061,.008,-.005),(.013,.064,.009,-.004),(.013,.063,.01,.003),(.012,.062,.009,.005),
        (.009,.059,.007,.005),(.01,.06,.007,-.001)]])
    block('wheelinset',(0,0,.003),(.021,.121,.006),.003,blade)
    block('wheelnickel',(0,.039,.0064),(.012,.0022,.001),.00032,blade)
    if side==1:block('wheelnickel',(0,.039,.0066),(.0022,.012,.001),.00032,blade)
    for i in range(5):block('wheelshadow',(0,.014-.005*i,.006),(.013,.0015,.001),.00041,blade)
    # Distinct controls retain the fixed switch face when the index moves.
    control=steering@at(side*.102,-.047,.024)
    annulus('wheelrim',control,[(.023,-.009),(.024,-.002),(.0228,.001),(.0215,.0009),(.021,-.007)])
    for i in range(48):
        block('wheelgraphite',(0,.0225,.0001),(.00121,.002,.0027),.00046,control@Matrix.Rotation(pi*i/24,4,'Z'))
    for j in range(4):
        block('wheelnickel',(0,.0193,.0028),(.00096,.0023,.0008),.00024,centre@Matrix.Rotation((j-1.5)*.268,4,'Z'))
    # Paddle extends from a satin hinge into the recess behind the spokes.
    block('wheelgraphite',(.115*side,.011,-.027),(.044,.035,.039),.008,steering)
    for j in range(4):
        block('wheelnickel',(side*.009,.014-.005*j,.0051),(.0012,.002,.00081),.0003,blade)
# Hand-sewn radial welt in the leather horn pad. Follow its elliptic dome.
for i in range(98):
    a=2*pi*i/98
    if abs(a-pi)<.31:continue
    stitch=steering@Matrix.Rotation(a,4,'Z')@at(0,.0547,.0285,-.445)
    block('wheelthread',(0,0,0),(.00256,.00055,.00063),.000212,stitch)
annulus('wheelshadow',steering,[(.058,.0264),(.059,.0262),(.0587,.027),(.0581,.0271)])
annulus('wheelnickel',steering,[(.062,.027),(.0623,.028),(.0627,.0281),(.0629,.027)])
# Pillar tweeters. An inset radial screen is backed by the acoustic cup.
for s in [-1,1]:
    tweeter=at(.34+s*.687,-.248,-.889,-1.196)@Matrix.Rotation(s*.061,4,'Y')
    annulus('graphite',tweeter,[(.043,-.039),(.044,-.011),(.041,-.001),(.036,.002),(.033,.001),(.034,-.037)])
    annulus('inset',tweeter,[(.038,-.003),(.037,.001),(.036,.0017),(.035,.0015),(.0347,.0006),(.035,-.003)])
    annulus('grille',tweeter,[(.0001,-.006),(.035,-.005),(.035,0),(.021,.0017),(.0001,.002)])
    block('rim',(0,-.028,.0015),(.012,.0021,.0012),.0005,tweeter)
# Parallel seam follows the crowned top of the cluster, two retained ends.
for j in range(79):
    t=j/39-1
    block('inset',(t*.224,.086+.024*(1-t*t)-.014*t**12,.078-.035*t*t),(.0039,.0012,.0015),.00042,dash)
# Brushed ring and a ribbed retaining nut inside the chrono housing.
annulus('rim',clock,[(.041,.009),(.041,.0105),(.0404,.0107),(.0401,.01),(.0407,.007)])
for j in range(66):
    block('graphite',(0,.0431,.012),(.0011,.0016,.001),.00036,clock@Matrix.Rotation(2*pi*j/66,4,'Z'))
publish('SportCockpit')
