// Road frame convention: X right, Z forward, positive yaw to the right.
// SI units, radians. Each call advances exactly one 400 Hz tick.
#include <algorithm>
#include <cmath>
#include <cstdint>
#if defined(_WIN32)
#define STRADA_API __declspec(dllexport)
#else
#define STRADA_API __attribute__((visibility("default")))
#endif
using namespace std;
namespace rs {
constexpr float step=.0025f,g=9.80665f,pi=3.14159265f;
#include "fleet.inl"
struct Wheel {
    float omega, phase, slip, angle, load, compression, absScale, steer, power;
};
struct State {
    float x,z,y,yaw, u,v,yawRate, vy,pitch,roll,pitchRate,rollRate;
    float rpm,steer,throttle,brake,shift,lockout,tcScale,ax,ay,down,drag;
    int gear;
    Wheel wheels[4];
    float crush[6]; // front, rear, left front, right front, left rear, right rear, metres
};
struct Input {
    float steer,throttle,brake,smoothing;
    int automatic, tc, abs, request, stability, mouse;
};
struct Road {
    float height[4], grip[4], grade, bank;
};
float approach(float x,float target,float amount) { return x+clamp(target-x,-amount,amount); }
float torque(float rpm) {
    const auto& r=spec.rpm;
    const auto& t=spec.nm;
    for(int i=1;i<13;i++) if(rpm<r[i]) return t[i-1]+(rpm-r[i-1])/(r[i]-r[i-1])*(t[i]-t[i-1]);
    return 0;
}
float speedSteer(float speed) {
    return .047f+.514f/(1+speed*speed*.0062f);
}
void update(State& s, const Input& in, const Road& road, float* frontForces=nullptr) {
    const float speed=fabs(s.u);
    s.throttle=approach(s.throttle,in.throttle,step*(in.throttle>s.throttle?6.6f:10));
    s.brake=approach(s.brake,in.brake,step*(in.brake>s.brake?7.8f:11));
    float target=in.steer*speedSteer(speed);
    float tau=max(.008f,in.smoothing)*(in.mouse?.66f:1.f);
    // Fast rack unwind and reversal, gentle initial key-in. The tyre model remains unmodified.
    if(s.steer*target<0)tau*=.53f;
    else if(fabs(target)<fabs(s.steer))tau*=.68f;
    if(!in.mouse && fabs(in.steer)>.99f && fabs(s.steer)<.36f*fabs(target))tau*=1.27f;
    s.steer=approach(s.steer,target,min(step*2.3f,step*fabs(target-s.steer)/tau));
    float wheelRPM=max(0.f,(s.wheels[2].omega+s.wheels[3].omega)*.5f*(60/(2*pi))*(s.gear?1:-1));
    const auto& gearRatio=spec.ratios;
    float rpm=wheelRPM*spec.finalDrive*fabs(gearRatio[s.gear]);
    s.lockout=max(0.f,s.lockout-step);
    s.shift=max(0.f,s.shift-step);
    int next=s.gear;
    if(!s.lockout) {
        if(in.request && (s.gear+in.request>0 && s.gear>0 || speed<1.2f))
            next=clamp(s.gear+in.request,0,spec.gears);
        else if(in.automatic&&s.gear>0) {
            if(rpm>spec.limit*(.566667f+s.throttle*.414444f) && s.gear<spec.gears && s.brake<.05f) ++next;
            else if(s.gear>1 && rpm<spec.limit*(.272222f+.25f*s.throttle+.133333f*s.brake) && (!model || rpm*gearRatio[s.gear-1]/gearRatio[s.gear]<spec.limit*(.54f+.39f*s.throttle+.05f*s.brake))) --next;
        }
        if(next!=s.gear && wheelRPM*fabs(gearRatio[next])*spec.finalDrive < spec.limit-80) {
            s.gear=next; s.shift=spec.shiftTime; s.lockout=spec.shiftTime+.176f;
        }
    }
    const float ratio=gearRatio[s.gear]*spec.finalDrive;
    float coupledRPM=wheelRPM*fabs(ratio);
    float clutchTarget=spec.idle+(s.gear<=1?spec.clutch:450.f)*s.throttle;
    s.rpm=clamp(approach(s.rpm,max(clutchTarget,coupledRPM),step*(s.shift?35000.f:23500.f)),spec.idle-20,spec.limit+90);
    float spin=s.gear?max(s.wheels[2].slip,s.wheels[3].slip):-min(s.wheels[2].slip,s.wheels[3].slip);
    float desiredCut=(in.tc && spin>.105f)?clamp((spin-.105f)*5.5f,0.f,1.f):0.f;
    // With stability assist, reduce drive when the rear tyres are already
    // cornering near their peak. Pure wheelspin detection misses this during
    // a wet, loaded exit. No change to tyre force or unconstrained mode.
    if(model && in.stability && s.u>8.f){
        float rearSlip=fabs(.5f*(s.wheels[2].angle+s.wheels[3].angle));
        float frontSlip=fabs(.5f*(s.wheels[0].angle+s.wheels[1].angle));
        float reserve=clamp((rearSlip-.061f)*10.5f,0.f,.73f);
        float oversteer=clamp((rearSlip-frontSlip-.017f)*7.3f,0.f,.39f);
        desiredCut=max(desiredCut,min(.91f,reserve+oversteer));
    }
    s.tcScale=approach(s.tcScale,1-desiredCut,step*(desiredCut>1-s.tcScale?26.f:5.f));
    float demand=s.throttle*s.tcScale*(s.shift?(model<2?.24f:.035f):1.f)*clamp((spec.limit+40-max(s.rpm,coupledRPM))*.018f,0.f,1.f);
    float engineBrake=(1-s.throttle)*min(1.f,coupledRPM/1800)*(14+.008f*s.rpm);
    float drive=(demand*torque(s.rpm)*(1.f-.44f*s.crush[1])-engineBrake)*ratio*(model==1?.866f:.932f);
    // Approximate a rear-biased coupling. Pre-load on power, with up to half
    // of positive torque sent to the front when the rear axle outruns it.
    float frontDrive=0;
    if(model==1 && demand>.01f){
        float rearLead=(s.wheels[2].slip+s.wheels[3].slip-s.wheels[0].slip-s.wheels[1].slip)*.5f;
        frontDrive=drive*clamp(.035f+.276f*demand+1.6f*(s.gear?rearLead:-rearLead),0.f,.50f);
        drive-=frontDrive;
    }
    float lock=65+fabs(drive)*spec.lock;
    float diff=clamp((s.wheels[3].omega-s.wheels[2].omega)*24,-lock,lock);
    float speed2=s.u*s.u+s.v*s.v;
    s.down=speed2*spec.lift*(1-.27f*s.crush[0]-.51f*s.crush[1]);  // 409 kgf at 200 km/h, high-downforce configuration
    s.drag=(spec.drag+.162f*s.crush[0]+.132f*s.crush[1])*s.u*speed;
    float sumY=-mass*g-s.down, pitchMoment=-s.down*(spec.balance*a-(1-spec.balance)*b), rollMoment=0;
    float sumX=0,sumZ=0,yawMoment=0;
    float compression[4],old[4];
    for(int i=0;i<4;i++){
        old[i]=s.wheels[i].compression;
        compression[i]=road.height[i]-s.y-s.pitch*lz[i]-s.roll*lx[i];
    }
    for(int i=0;i<4;i++) {
        Wheel& w=s.wheels[i];
        const bool rear=i>1;
        const float x=lx[i],z=lz[i],rad=radii[i];
        float normal0=mass*g*(rear?1-front:front)*.5f;
        float travel=compression[i];
        float piston=clamp((travel-old[i])/step,-2.f,2.f);
        float k=rear?spec.springR:spec.springF;
        float damper=(rear?spec.damperR:spec.damperF)*(piston<0?1.18f:.88f);
        float bar=(rear?spec.barR:spec.barF)*(travel-compression[i^1]);
        float bump=260000*max(0.f,travel-(model?.084f:.059f));
        float fz=clamp(normal0+travel*k+piston*damper+bar+bump,0.f,26000.f);
        w.compression=travel; w.load=fz;
        sumY+=fz; pitchMoment+=fz*z; rollMoment+=fz*x;
        float rack=tan(s.steer);
        // Partial Ackermann and speed-dependent rear steering.
        float delta=rear?(model?0.f:s.steer*clamp((speed-16)*.005f,-.062f,.047f)):atan(rack/(1-.82f*x*rack/wb));
        float bend=s.crush[2+i];
        float toe=clamp((bend-.032f)*.184f,0.f,.086f);
        delta+=copysign(toe,x);
        w.steer=delta;
        float c=cos(delta), sn=sin(delta);
        float U=s.u-x*s.yawRate, V=s.v+z*s.yawRate;
        float longitudinal=c*U+sn*V, lateral=c*V-sn*U;
        float denom=max(2.5f,fabs(longitudinal));
        float slipAngle=atan2(lateral,denom);
        w.angle=slipAngle;
        float brakeTorque=(rear?2520.f:3950.f)*s.brake*spec.brake;
        // Estimated brake-based yaw stabilisation. Adds torque to a single front wheel.
        if(in.stability && s.u>8 && !rear) {
            float ref=clamp(s.u*tan(s.steer)/wb,-13/s.u,13/s.u);
            float err=s.yawRate-ref;
            if(x*err<0 && s.yawRate*err>0) brakeTorque+=clamp((fabs(err)-.13f)*2700,0.f,900.f);
        }
        float brakingSlip=longitudinal>=0?-w.slip:w.slip;
        if(in.abs && brakeTorque>0 && fabs(longitudinal)>1.9f) {
            w.absScale=clamp(w.absScale+step*(brakingSlip>.118f?-22.f:brakingSlip<.085f?8.f:0.f),0.f,1.f);
        } else w.absScale=1;
        brakeTorque*=w.absScale;
        const float hub=rear?drive*.5f+(i==2?diff:-diff):frontDrive*.5f;
        float mu=spec.grip*road.grip[i]*(1-.49f*bend)*clamp(1-.095f*(fz/normal0-1),.72f,1.09f);
        // Geometric camber gain with compression. Limit penalty for outside shoulder loading.
        float camber=s.roll*(x>0?1:-1)-travel*(rear?.60f:.77f);
        float gripY=mu*(rear?1.321f:1.295f)*clamp(1-.65f*fabs(camber),.88f,1.f);
        // Separate peak friction in braking and traction, selected by contact slip.
        float gripX=mu*spec.longitudinal*((w.omega*rad-longitudinal)*longitudinal<0 ? 1.226f : 1.284f);
        float sy=-slipAngle/(rear?.120f:.124f);
        float inertia=(rear?2.12f:1.54f)*spec.inertia;
        float fx=0,fy=0;
        // Refine the stiff carcass / wheel speed loop at low speeds.
        int n=denom<6?12:denom<15?6:denom<32?3:2;
        for(int j=0;j<n;j++) {
            float slip=(w.omega*rad-longitudinal)/denom;
            float sx=slip/.115f;
            float mag=sqrt(sx*sx+sy*sy+.0000001f);
            float force=fz*sin(1.58f*atan(1.54f*mag))/mag;
            float tire=force*gripX*sx;
            fx+=tire; fy+=force*gripY*sy;
            w.omega=approach(w.omega+(hub-tire*rad)*(step/n)/inertia,0,(step/n)*brakeTorque/inertia);
            w.slip=slip;
        }
        fx/=n; fy/=n;
        // Read the force that actually enters this tick, after wheel substeps,
        // combined slip, load, camber, surface and damage. Feedback is passive.
        if(frontForces&&!rear)frontForces[i]=fy;
        w.phase=remainder(w.phase+step*w.omega,2*pi);
        w.power=fabs(fx*(w.omega*rad-longitudinal))+fabs(fy*lateral);
        float rr=(.013f+.011f*(1-road.grip[i])+.105f*max(0.f,.72f-road.grip[i])+.31f*bend*bend)*fz*clamp(longitudinal,-1.f,1.f);
        float Fz=c*(fx-rr)-sn*fy, Fx=sn*(fx-rr)+c*fy;
        sumZ+=Fz; sumX+=Fx;
        yawMoment+=Fx*z-Fz*x;
    }
    s.ax=(sumZ-s.drag)/mass-road.grade*g;
    s.ay=sumX/mass-road.bank*g;
    s.pitchRate+=step*(pitchMoment+cg*sumZ)/spec.pitchI;
    s.rollRate+=step*(rollMoment+cg*sumX)/spec.rollI;
    s.vy+=step*sumY/mass;
    s.y+=step*s.vy; s.pitch+=step*s.pitchRate; s.roll+=step*s.rollRate;
    s.yawRate+=step*yawMoment/spec.yawI;
    s.yaw=remainder(s.yaw+step*s.yawRate,2*pi);
    float ang=step*s.yawRate;
    float u=s.u+s.ax*step,v=s.v+s.ay*step;
    s.u=u*cos(ang)+v*sin(ang); s.v=v*cos(ang)-u*sin(ang);
    if(speed<.1f && fabs(s.v)<.12f && s.throttle<.01f && (s.brake>.1f || in.automatic)) {
        s.u=s.v=s.yawRate=0;
        for(auto& w:s.wheels)w.omega=0;
    }
    s.x+=(s.u*sin(s.yaw)+s.v*cos(s.yaw))*step;
    s.z+=(s.u*cos(s.yaw)-s.v*sin(s.yaw))*step;
}
}
extern "C" STRADA_API void advance(rs::State* s,const rs::Input* in,const rs::Road* road){
    rs::update(*s,*in,*road);
}
extern "C" STRADA_API void advanceSensed(rs::State* s,const rs::Input* in,const rs::Road* road,float* forces){
    rs::update(*s,*in,*road,forces);
    forces[2]=rs::mass*rs::g*rs::front;
}
// The instruments use the same unscaled full-load curve as the driveline.
extern "C" STRADA_API float engineNm(float rpm){return rs::torque(rpm);}
extern "C" STRADA_API int stateBytes(){ return sizeof(rs::State); }
#include "impact.inl"
