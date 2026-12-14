"""Test the shipping vehicle DLL through its public C ABI without a renderer."""
import ctypes as c
import math
import hashlib
from pathlib import Path

ROOT=Path(__file__).resolve().parent.parent
F,I=c.c_float,c.c_int
def fields(keys,kind=F):
    return [(k,kind) for k in keys.split()]
class Wheel(c.Structure):
    _fields_=fields('omega phase slip angle load compression mod steer loss')
class State(c.Structure):
    _fields_=fields('x z y yaw u v rate vy pitch roll pitchRate rollRate rpm steer throttle brake shift lock tc ax ay down drag')+[('gear',I),('w',Wheel*4),('crush',F*6)]
class Input(c.Structure):
    _fields_=fields('steer throttle brake smoothing')+fields('auto tc abs shift esc mouse',I)
class Road(c.Structure):
    _fields_=[('h',F*4),('mu',F*4)]+fields('grade bank')
class Hit(c.Structure):
    _fields_=fields('x z nx nz closing slide impulse loss dv side')
dll=ROOT/'Alta'/'StradaPhysics.dll'
engine=c.CDLL(str(dll))
assert engine.stateBytes()==c.sizeof(State)
step=engine.advance
step.argtypes=[c.POINTER(State),c.POINTER(Input),c.POINTER(Road)]
step.restype=None
hit=engine.railContact
hit.argtypes=[c.POINTER(State),F,F,F,c.POINTER(Hit)]
hit.restype=None
def begin(kph,grip=1):
    s=State()
    s.u=kph/3.6
    s.gear=3 if kph>=72 else 2 if kph>=40 else 1
    s.rpm=970
    s.tc=1
    for i,w in enumerate(s.w):
        w.mod=1
        w.omega=s.u/(.342 if i<2 else .358)
    r=Road()
    r.mu[:]=[grip]*4
    return s,Input(0,0,0,.074,1,1,1,0,1,0),r

def rack(kph,mouse,seconds,fixed=False):
    s,u,r=begin(kph)
    u.mouse=mouse
    u.smoothing=seconds
    u.steer=.23 if mouse else 1
    u.throttle=.07
    if fixed:
        s.steer=(.047+.514/(1+.0062*s.u*s.u))*u.steer
    else:
        for _ in range(120):step(s,u,r)
    initial=s.steer
    assert initial>0
    u.steer=-u.steer
    crossed=half=None
    for k in range(1,201):
        step(s,u,r)
        if crossed is None and s.steer<0:crossed=k*2.5
        if half is None and s.steer<-.5*initial:half=k*2.5
    assert crossed is not None and half is not None
    return crossed,half,round(math.degrees(initial),3)
def script(fps):
    # The same time-indexed input samples are supplied to the native ticks. This
    # isolates the integrator from different schedules for grouping the ticks.
    s,u,r=begin(0)
    ticks=0
    for frame in range(1,12*fps+1):
        stop=frame*400//fps
        while ticks<stop:
            u.throttle=float(ticks<3400)
            u.steer=.17*math.sin(.0055*ticks) if ticks>=1200 else 0
            u.brake=.65 if ticks>3590 else 0
            for i in range(4):
                r.mu[i]=.73 if 2300+i*3<=ticks<3350+i*3 else 1
            step(s,u,r)
            ticks+=1
    return bytes(s)
def stop(grip):
    s,u,r=begin(100,grip)
    u.brake=1
    peak=0
    for tick in range(4000):
        step(s,u,r)
        peak=max(peak,sum(w.load for w in s.w[:2])/max(1,sum(w.load for w in s.w)))
        if s.u<.05:break
    assert tick<3999
    return round(s.z,3),round(peak*100,2)
def collisions():
    worst=0
    tests=0
    for speed in (5,12,25,35,58,77):
        for deg in range(2,180,2):
            states=[]
            for sign in [-1,1]:
                s,u,r=begin(3.6*speed)
                s.yaw=math.radians(deg)*sign
                result=Hit()
                hit(s,5.26*sign,0,1,result)
                assert result.impulse>0 and result.loss>0
                states.append((s.u,sign*s.v,sign*s.rate,s.crush[0],s.crush[1],result.loss))
                for _ in range(24):step(s,u,r)
                assert all(math.isfinite(f) for f in (s.x,s.z,s.rate,s.y,s.u,s.v))
                tests+=1
            worst=max(worst,max(abs(x-y) for x,y in zip(*states)))
    assert worst<.001
    print(tests,'mirrored rail impacts including 60 ms post-contact motion. Maximum absolute mismatch in impact pairs',worst)
def coast_after_crash():
    # Isolate permanent damage by transferring just the deformations into an
    # otherwise identical straight-ahead state. There is no residual impact yaw.
    runs=[]
    print('80 km/h straight coast for one second, zero input. Damage from independent 90 km/h oblique impacts')
    for side in [0,-1,1]:
        damaged,_,_=begin(90)
        damaged.yaw=.917*side
        response=Hit()
        hit(damaged,5.26*side,0,1,response)
        s,u,r=begin(80)
        s.crush[:]=damaged.crush[:]
        step(s,u,r)
        down,drag,toe=s.down,s.drag,math.degrees(s.w[0 if side==-1 else 1].steer)
        for _ in range(399):
            step(s,u,r)
        runs.append((s.x,down,drag))
        print('Side',side,'toe (deg), initial downforce and drag (N), final lateral position (m), yaw (deg)',
              *(round(x,4) for x in (toe,down,drag,s.x,math.degrees(s.yaw))))
    assert abs(runs[0][0])<1e-5
    assert runs[1][0]<-.01 and abs(runs[1][0]+runs[2][0])<1e-4
    assert all(down<runs[0][1] and drag>runs[0][2] for _,down,drag in runs[1:])

def corner_response():
    # Constant requested rack fraction, flat road, closed loop speed control.
    maxima=[]
    for grip in (1,.74):
        print('Grip',grip,'after 3 s of cornering. Command, km/h, mean rack deg, lateral g, absolute left front/rear slip deg')
        curve=[]
        for demand in (.08,.15,.25,.32,.4,.5,.6,.7,.8,1):
            s,u,r=begin(80,grip)
            u.steer=demand
            for _ in range(1200):
                u.throttle=min(1,max(0,.1+.75*(80/3.6-s.u)))
                step(s,u,r)
            sample=(s.u*3.6,math.degrees(s.steer),s.ay/9.80665,
                    abs(math.degrees(s.w[0].angle)),abs(math.degrees(s.w[2].angle)))
            print(demand,*(round(v,3) for v in sample))
            assert 78<sample[0]<82
            curve.append(sample)
        maxima.append(max(v[2] for v in curve))
        assert maxima[-1]>curve[-1][2]+.01 and curve[-1][3]>curve[-1][4]
    assert maxima[0]>maxima[1]
    # Identical, deliberately aggressive throttle steps. No steering correction.
    for grip in (1,.74):
        results=[]
        for aids in (0,1):
            s,u,r=begin(75,grip)
            u.steer=.32
            u.auto=0
            u.tc=u.esc=aids
            s.gear=2
            for _ in range(800):
                u.throttle=min(1,max(0,.1+.75*(75/3.6-s.u)))
                step(s,u,r)
            u.throttle=1
            peak=0
            for _ in range(600):
                step(s,u,r)
                peak=max(peak,abs(math.degrees(math.atan2(s.v,s.u))))
            print('75 km/h target, 32% rack, second gear, then full throttle for 1.5 s. Grip',grip,'TC/ESC',aids,'peak absolute body slip (deg)',round(peak,3))
            results.append(peak)
        assert results[0]>results[1]
def check_tyre_readout():
    sensed=engine.advanceSensed
    sensed.argtypes=step.argtypes+[c.POINTER(F)]
    sensed.restype=None
    f=(F*3)()
    try:
        for model in range(5):
            assert engine.selectCar(model)
            a,u,r=begin(107)
            b=State.from_buffer_copy(a)
            high=0
            for k in range(4800):
                u.steer=.54*math.sin(k*.004)
                u.throttle=.65 if k%1600<1200 else 0
                u.brake=0 if u.throttle else .49
                r.mu[:]=([.76]*4 if k>2200 else [1]*4)
                step(a,u,r)
                sensed(b,u,r,f)
                assert bytes(a)==bytes(b),(model,k)
                assert all(math.isfinite(v) for v in f) and f[2]>3000
                high=max(high,abs(f[0]+f[1]))
            assert high>1500
            print('Tyre feedback',model,'4800 identical physics steps. Peak front lateral N',round(high))
    finally:
        engine.selectCar(0)

def run():
    check_tyre_readout()
    print(hashlib.sha256(dll.read_bytes()).hexdigest(),dll.name)
    print('Reversal after 300 ms of input. First sign change and 50% opposite angle in ms, initial angle in degrees')
    for speed in [30,80,140]:
        for mouse in [0,1]:
            current=rack(speed,mouse,.074)
            slow=rack(speed,mouse,.127)
            print(speed,'km/h','mouse' if mouse else 'keys','74 ms setting',current,'127 ms setting',slow)
            assert current[0]<current[1] and slow[0]<slow[1]
    print('Same starting rack angle and speed on both runs')
    for speed in [30,80,140]:
        for mouse in [0,1]:
            current=rack(speed,mouse,.074,True)
            slow=rack(speed,mouse,.127,True)
            print(speed,'km/h','mouse' if mouse else 'keys','74 ms setting',current,'127 ms setting',slow)
            assert current[2]==slow[2]
            assert current[0]<=slow[0] and current[1]<=slow[1]
    data=[script(fps) for fps in [30,60,75,120,144,240]]
    assert len(set(data))==1
    print('Identical final states for 4,800 ticks grouped at 30, 60, 75, 120, 144, 240 frames per second')
    distances=[]
    for grip in [1,.9,.8,.7,.6]:
        braking,front=stop(grip)
        print('100 km/h keyboard stop, grip',grip,'distance',braking,'m. Peak front load fraction',front,'%')
        distances.append(braking)
    assert all(b>a for a,b in zip(distances,distances[1:]))
    collisions()
    coast_after_crash()
    corner_response()
if __name__=='__main__':run()
