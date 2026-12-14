"""Model the visible parts of the three cabins supplied with opaque glass.
In vehicle space Y is up and the nose points towards negative Z.
Run in Blender from the repository root.
"""
import os,sys
sys.path.insert(0,os.path.dirname(__file__))
from coach_shapes import *
def wheel(p,diam):
    b=at(*p,-.324)
    r=diam/2
    annulus("leather",b,[(r+.017*cos(a*pi/12),.018*sin(a*pi/12)) for a in range(24)])
    for j in range(3):
        a=(j*.5+1)*pi
        block("graphite",(0,0,0),(r,.032,.018),.006,b@Matrix.Rotation(a,4,'Z')@at(r*.5,0,0))
    block("leather",(0,0,.003),(.135,.093,.043),.019,b)
    block("shadow",(0,0,-.082),(.075,.07,.14),.015,b)

def chair(x,top,z,k):
    # Closed reclining shell, rolled shoulders and stitched piping.
    m=at(x,top,z,.217)
    trim="tan" if k=="c7" else "leather"
    shoulder=.215 if k!="c110" else .196
    rows=[]
    for h,w,thick in [(-.61,.16,.057),(-.54,shoulder,.063),(-.40,shoulder,.067),(-.319,shoulder,.062),
                      (-.241,shoulder*.965,.057),(-.185,shoulder*.87,.049),(-.154,.118,.041),
                      (-.141,.095,.032),(-.14,.068,.023)]:
        rows.append([(a,h,b) for a,b,_ in rounded(w,thick,min(.027,thick*.82),0)])
    loft("shell",m,rows)
    block("leather",(0,-.371,-.068),(.265,.388,.059),.029,m)
    for s in [-1,1]:
        block(trim,(s*.158,-.371,-.075),(.079,.358,.098),.034,m@Matrix.Rotation(-s*.055,4,'Z'))
        block("stitch",(s*.127,-.347,-.108),(.0036,.306,.0045),.0015,m)
        block("graphite",(s*.058,-.155,0),(.014,.098,.012),.005,m)
        if k=="c7":
            block("shadow",(s*.071,-.215,-.096),(.061,.037,.018),.008,m)
    block(trim,(0,-.082,0),(.221,.16,.121),.043,m)
    block("leather",(0,-.082,.022),(.207,.152,.096),.034,m)
    if k!="c110":
        for s in [-1,1]:
            block("stitch",(s*.085,-.08,-.054),(.0023,.092,.0027),.001,m)

for code,top,z,dash,cap,back,drive in [
        ("c7",1.119,.394,-.484,.797,1.631,-1),
        ("nsx",1.072,-.055,-.859,.762,.636,1),
        ("c110",1.17,.495,-.309,.887,1.627,1)]:
    bpy.ops.wm.read_factory_settings(use_empty=True);batches.clear()
    block("shadow",(0,.416,(back+dash)*.5),(1.29,.254,back-dash+.12),.056)
    block("leather",(0,cap-.165,dash),(1.302,.323,.353),.053)
    block("shadow",(0,cap-.021,dash-.108),(1.236,.043,.188),.015)
    block("shell",(.33*drive,cap-.017,dash+.034),(.382,.152,.239),.054)
    block("shadow",(0,cap-.169,(z+back)*.5),(1.244,.284,back-z),.044)
    block("leather",(0,.591,(dash+z)*.5),(.226,.147,z-dash),.041)
    for s in [-1,1]:
        chair(.326*s,top,z,code)
        block("shadow",(.627*s,cap-.145,(z+dash)*.5),(.066,.224,z-dash+.19),.028)
    wheel((drive*.326,cap-.054,dash+.292),.341)
    mirror=at(0,top-.064,dash+(.421 if code=='c7' else .373),-.108)
    block("graphite",(0,0,0),(.226,.061,.022),.01,mirror)
    block("shadow",(0,.039,.037),(.024,.084,.033),.009,mirror)
    publish("Greenhouse"+code)
