#include "vehicle.cpp"
#include <cstdio>
#include <chrono>
#include <cassert>
using namespace rs;
Road flat{{0,0,0,0},{1,1,1,1},0,0};
State fresh(float speed=0) {
    State s{};s.rpm=970; s.gear=1; s.tcScale=1;s.u=speed;
    for(int i=0;i<4;i++) {s.wheels[i].absScale=1;s.wheels[i].omega=speed/radii[i];}
    return s;
}
int main(){
    Input drive{0,1,0,.12f,1,1,1,0,1};
    auto s=fresh();
    float last=0;
    for(int t=1;t<=400*60;t++) {
        update(s,drive,flat);
        assert(isfinite(s.u)&&abs(s.roll)<.15f);
        for(float k:{100.f,160.f,200.f}) if(last<k&&s.u*3.6f>=k) printf("0-%.0f km/h   %.3f s\n",k,t*step);
        if(t%400==0 && t<=2400) printf("  %.1f s  %5.1f km/h  %4.0f rpm  gear %d   slip %.3f   %.2f g   loads %.0f/%.0f\n",t*step,s.u*3.6,s.rpm,s.gear,s.wheels[2].slip,s.ax/g,2*s.wheels[0].load,2*s.wheels[2].load);
        last=s.u*3.6f;
    }
    printf("60 s speed (high downforce)  %.2f km/h\n",last);
    assert(last>230 && last<315);
    Input stop{0,0,1,.1f,1,1,1,0,0};
    for(int mode:{0,1,2}){
        s=fresh(70*.44704f);s.gear=3;stop.abs=mode!=0;
        if(mode==2) s.brake=1;
        int t=0;
        while(s.u>.05f && t++<4000) update(s,stop,flat);
        printf("70-0 mph (ABS %d, %s)  %.2f m  %.2f ft  %.2f s\n",stop.abs,mode==2?"instant":"keyboard",s.z,s.z/.3048,t*step);
        assert(t<4000);
    }
    float best=0;
    for(int i=1;i<=52;i++) {
        s=fresh(22);s.gear=2;
        Input corner{i/52.f,0,0,.14f,0,1,1,0,0};
        float low=4;
        for(int t=0;t<2000;t++) {
            corner.throttle=clamp((22-s.u)*.8f+.10f,0.f,1.f);
            update(s,corner,flat);
            if(t>1200) low=min(low,s.ay/g);
        }
        if(abs(s.v)<4 && abs(s.u-22)<1) best=max(best,low);
    }
    printf("Sustained lateral sweep near 22 m/s, minimum over final 2 s  %.3f g\n",best);
    assert(best>.95f && best<1.55f);
    for(float grip:{1.f,.76f,.64f}){
        auto r=flat;for(auto& gripAtWheel:r.grip)gripAtWheel=grip;
        s=fresh(100/3.6f);s.gear=3;s.brake=1;stop.abs=1;
        int t=0;
        while(s.u>.06f && t++<3000)update(s,stop,r);
        printf("100-0 km/h grip factor %.2f %.2f m %.2f s\n",grip,s.z,t*step);
        assert(t<3000);
    }
    float maxGrowth=0;
    for(float speed:{6.f,15.f,30.f,47.f,72.f}){
        for(int k=-180;k<=180;k++){
            s=fresh(speed);s.yaw=k*pi/180;s.yawRate=sin(k*.5f)*2;
            float before=kinetic(s);
            auto hit=collide(s,5.56f,0,1);
            float after=kinetic(s);
            maxGrowth=max(maxGrowth,after-before);
            assert(isfinite(after)&&after<=before+.5f);
            if(speed==30&&(k==7||k==30||k==90))
                printf("30 m/s, rail at %d deg, closing %.2f m/s, planar loss %.1f kJ, yaw %.2f rad/s, front/side %.3f/%.3f m\n",k,hit.closing,hit.lost*.001f,s.yawRate,s.crush[0],s.crush[3]);
        }
    }
    printf("1805 rail cases, maximum planar KE increase %.4f J\n",maxGrowth);
    for(float direction:{-1.f,1.f}){
        s=fresh(30);s.yaw=direction*pi/2;
        auto hit=collide(s,direction*3.5f,0,1);
        assert(s.u<0&&fabs(s.yawRate)<.01f&&s.crush[0]>.35f);
        assert(hit.lost>500000.f&&s.crush[1]==0);
    }
    auto start=chrono::steady_clock::now();
    s=fresh();float peak=0;
    for(int t=0;t<400*600;t++) {
        drive.steer=.8f*sin(t*.002f);
        drive.throttle=float((t/1250)%2);drive.brake=1-drive.throttle;
        Road test=flat;
        for(int i=0;i<4;i++) {
            test.height[i]=.012f*sin(.121f*t+i);
            test.grip[i]=(t/773+i)%4 ? 1.f:.45f;
        }
        update(s,drive,test);
        peak=max(peak,abs(s.roll));
        assert(isfinite(s.x+s.z+s.y+s.pitch+s.roll+s.u+s.v));
        assert(abs(s.roll)<.35f && abs(s.pitch)<.30f && abs(s.y)<.30f);
    }
    double time=chrono::duration<double>(chrono::steady_clock::now()-start).count();
    printf("240000 mixed-surface stress ticks, peak roll %.2f deg, %.3f us/tick, finite\n",peak*180/pi,time*1e6/240000);
    assert(selectCar(-1)==0&&selectCar(5)==0);
    for(int car=0;car<5;car++){
        assert(selectCar(car));
        drive=Input{0,1,0,.074f,1,1,1,0,1};
        s=fresh();s.rpm=spec.idle;
        float to100=0,to60=0,launchSlip=0,frontSpin=0,quarter=0;
        for(int t=1;t<=400*30;t++){
            update(s,drive,flat);
            if(!to60&&s.u>=26.8224f)to60=t*step;
            if(!to100&&s.u*3.6f>=100)to100=t*step;
            if(!quarter&&s.z>=402.336f)quarter=t*step;
            if(t<=800){
                launchSlip=max(launchSlip,s.wheels[2].slip);
                frontSpin=max(frontSpin,s.wheels[0].slip);
            }
            assert(s.gear>=1&&s.gear<=spec.gears&&s.rpm<=spec.limit+90);
            assert(isfinite(s.u+s.pitch+s.y)&&fabs(s.pitch)<.3f);
        }
        assert(to100>2.f&&to100<14.f&&quarter>8.f);
        if(car==1)assert(frontSpin>.01f);
        printf("Car %d 0-60 mph %.3fs 0-100 km/h %.3fs quarter %.3fs speed at 30s %.1f km/h gear %d launch slip F/R %.3f/%.3f\n",car,to60,to100,quarter,s.u*3.6f,s.gear,frontSpin,launchSlip);
        s=fresh(70*.44704f);s.gear=3;s.brake=1;
        for(int i=0;i<400*12&&s.u>.1f;i++)update(s,Input{0,0,1,.074f,1,1,1,0,1},flat);
        printf("Car %d 70-0 mph instantaneous ABS %.1f ft\n",car,s.z/.3048f);
        float dry=0;
        for(float mu:{1.f,.64f}){
            auto road=flat;
            for(float& k:road.grip)k=mu;
            s=fresh(100/3.6f);s.gear=3;
            for(int i=0;i<400*12&&s.u>.1f;i++)update(s,Input{0,0,1,.074f,1,1,1,0,1},road);
            assert(s.u<=.1f&&s.z>22&&s.z<120);
            if(mu==1)dry=s.z;
            else assert(s.z>dry*1.25f);
            printf("Car %d 100-0 km/h keyboard grip %.2f %.2fm\n",car,mu,s.z);
        }
        for(int i=0;i<=180;i++){
            s=fresh(30);s.yaw=i*pi/180;
            float before=kinetic(s);collide(s,5.4f,0,1);
            assert(kinetic(s)<=before+2);
        }
        s=fresh();
        for(int t=0;t<60000;t++){
            auto road=flat;
            for(int i=0;i<4;i++){
                road.grip[i]=((t/432+i)%4)?.97f:.52f;
                road.height[i]=.008f*sin(t*.061f+i);
            }
            drive.steer=sin(t*.0015f);
            drive.throttle=t%2300<1600?1.f:0.f;drive.brake=1-drive.throttle;
            update(s,drive,road);
            assert(isfinite(s.u+s.v+s.x+s.z+s.pitch+s.y+s.roll)&&abs(s.roll)<.4f&&abs(s.pitch)<.32f);
        }
        printf("Car %d 181 impacts and 60000 mixed-surface ticks passed\n",car);
    }
    selectCar(0);
}
