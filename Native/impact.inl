// Rigid-body impulse against the local road rail. Directions are expressed in
// body right / forward coordinates. Contact height is near the centre of mass.
namespace rs {
struct Hit {
    float x,z,nx,nz,closing,slide,impulse,lost,delta,side;
};
float kinetic(const State& s){
    return .5f*(mass*(s.u*s.u+s.v*s.v)+spec.yawI*s.yawRate*s.yawRate);
}
Hit collide(State& s,float offset,float roadSin,float roadCos){
    Hit h{};
    if(fabs(offset)<2.88f)return h;
    const float side=offset>=0?1.f:-1.f;
    const float nx=side*(cos(s.yaw)*roadCos+sin(s.yaw)*roadSin);
    const float nz=side*(sin(s.yaw)*roadCos-cos(s.yaw)*roadSin);
    const float tx=-nz,tz=nx;
    // Bevelled planform. Account for earlier permanent shortening of the contact zone.
    float edge=-1,x=0,z=0;
    int wheel=0;
    for(int j=0;j<4;j++){
        bool rear=j>1;float sign=(j%2==0?-1.f:1.f);
        float w=.5f*spec.width-.46f*s.crush[2+j],nose=(rear?-1.f:1.f)*((rear?spec.tail:spec.nose)-.84f*s.crush[rear?1:0]);
        for(int k=0;k<=2;k++){
            float px=sign*(w-(k==2?.282f:k==1?.084f:0.f));
            float pz=nose*(k==0?.694f:k==1?.941f:1.f);
            float extent=px*nx+pz*nz;
            if(extent>edge){edge=extent;x=px;z=pz;wheel=j;}
        }
    }
    float pen=fabs(offset)+edge-5.785f;
    if(pen<=0)return h;
    s.x-=side*pen*roadCos;s.z+=side*pen*roadSin;
    if(fabs(nx)<.07f)x*=fabs(nx)/.07f;
    float arm=z*nx-x*nz,tArm=z*tx-x*tz;
    float vn=s.v*nx+s.u*nz+s.yawRate*arm;
    float vt=s.v*tx+s.u*tz+s.yawRate*tArm;
    if(vn<.0001f)return h;
    float before=kinetic(s);
    const float invI=1/spec.yawI;
    float bounce=.052f+.19f*exp(-vn*.24f);
    float jn=(1+bounce)*vn/(1/mass+arm*arm*invI);
    // Coulomb impulse is capped at zero tangential velocity to prevent reversal.
    float afterNormal=vt-jn*arm*tArm*invI;
    float jt=clamp(afterNormal/(1/mass+tArm*tArm*invI),-.295f*jn,.295f*jn);
    float ix=-jn*nx-jt*tx,iz=-jn*nz-jt*tz;
    s.v+=ix/mass;s.u+=iz/mass;
    s.yawRate+=(z*ix-x*iz)*invI;
    // Small sprung-body kick from a rail contact close to CG height.
    s.pitchRate+=clamp(.048f*iz/spec.pitchI,-.54f,.54f);
    s.rollRate+=clamp(.042f*ix/spec.rollI,-.75f,.75f);
    float work=max(0.f,before-kinetic(s));
    h={x,z,nx,nz,vn,vt,jn,work,sqrt(ix*ix+iz*iz)/mass,side};
    if(vn>1.15f&&work>625){
        // Only normal work drives crush, excluding sliding drag. A fraction is
        // dissipated in the rail itself. These stiffnesses are tuning estimates.
        float absorbed=.68f*max(0.f,.5f*jn*vn*(1-bounce)-410.f);
        int end=z>0?0:1;
        auto load=[&](int zone,float joules,float stiffness,float stop){
            s.crush[zone]=min(stop,sqrt(s.crush[zone]*s.crush[zone]+2*joules/stiffness));
        };
        load(end,absorbed*nz*nz,1930000.f,end?.51f:.69f);
        float lateral=absorbed*nx*nx;
        load(2+wheel,lateral+.054f*absorbed*nz*nz,2480000.f,.403f);
        if(fabs(nx)<.22f)load(2+(wheel^1),.054f*absorbed*nz*nz,2480000.f,.403f);
    }
    return h;
}
}
extern "C" STRADA_API void railContact(rs::State* s,float offset,float dx,float dz,rs::Hit* result){
    *result=rs::collide(*s,offset,dx,dz);
}
