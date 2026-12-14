#include "magspeed.h"
#include <cassert>
#include <cstdio>
using namespace magspeed;
struct Mouse final:Transport{
    bool capable=true,online=true,refuse=false;
    int writes=0,wrongReply=0,pulses=0,played=-1;
    bool revertOnce=false,dropOnce=false,badReadOnce=false;
    Settings desktop{2,27,62};
    Byte panelFlags=0,remap=0;
    int panelWrites=0;
    Byte hapticFlags=1,hapticState=0,mask=31;
    std::string model="MX Master 4";
    Settings state{1,16,45};
    bool exchange(const Report& cmd,Report& reply)override{
        assert(cmd[0]==0x11&&(cmd[3]&15)!=0);
        if(!online||cmd[1]!=3)return false;
        reply=cmd;
        int fn=cmd[3]>>4;
        if(cmd[2]==0)reply[4]=cmd[4]==0x1b&&cmd[5]==4?8:cmd[4]==0x21&&cmd[5]==0x11?20:cmd[4]==0x19&&cmd[5]==0xb0?11:cmd[4]==0&&cmd[5]==5?3:0;
        else if(cmd[2]==3&&fn==0)reply[4]=Byte(model.size());
        else if(cmd[2]==3&&fn==1){
            auto piece=model.substr(cmd[4],16);
            std::copy(piece.begin(),piece.end(),reply.begin()+4);
        }else if(cmd[2]==8){
            assert(cmd[4]==1&&cmd[5]==0xa0);
            if(fn==2){reply[6]=panelFlags;reply[8]=remap;}
            else{
                assert(fn==3&&(cmd[6]==2||cmd[6]==3)&&!cmd[7]&&!cmd[8]&&!cmd[9]);
                if(!refuse)panelFlags=cmd[6]&1;
                panelWrites++;
            }
        }else if(cmd[2]==11&&fn==0)reply[11]=mask;
        else if(cmd[2]==11&&fn==1){reply[4]=hapticFlags;reply[5]=45;}
        else if(cmd[2]==11&&fn==3)reply[4]=hapticState;
        else if(cmd[2]==11&&fn==4){played=cmd[4];pulses++;}
        else if(cmd[2]==20&&fn==0)reply[4]=capable?1:0;
        else if(cmd[2]==20&&fn==1){
            reply[4]=state.mode;reply[5]=state.release;reply[6]=state.strength;
            if(wrongReply>0){wrongReply--;reply[3]^=1;}
        }else if(cmd[2]==20&&fn==2){
            writes++;
            if(dropOnce){dropOnce=false;return false;}
            if(revertOnce){revertOnce=false;state=desktop;return false;}
            if(!refuse)state={cmd[4],cmd[5],cmd[6]};
            if(badReadOnce){badReadOnce=false;wrongReply=1;}
        }else assert(!"unrecognised request");
        return true;
    }
};
int main(){
    Mouse m;Wheel w(m);
    Mouse pad;Wheel thumb(pad);
    assert(thumb.open(3));
    pad.panelFlags=1;assert(!thumb.panel(true)&&pad.panelWrites==0);
    pad.panelFlags=0;pad.remap=24;assert(!thumb.panel(true)&&pad.panelWrites==0);
    pad.remap=0;pad.refuse=true;assert(!thumb.panel(true)&&!pad.panelFlags);
    pad.refuse=false;assert(thumb.panel(true)&&pad.panelFlags==1);
    Report press{0x11,3,8,0,0,52,1,0xa0};
    thumb.observe({0x11,2,8,0,1,0xa0});
    thumb.observe({0x11,3,8,0x10,1,0xa0});
    assert(!thumb.takePress());
    thumb.observe(press);assert(thumb.takePress());
    thumb.observe(press);assert(!thumb.takePress());
    thumb.observe({0x11,3,8,0});thumb.observe(press);assert(thumb.takePress());
    assert(thumb.panel(false)&&!pad.panelFlags);
    thumb.observe(press);assert(!thumb.takePress());
    auto saved=pad.state;
    assert(thumb.panel(true)&&thumb.set(6)&&thumb.close()&&pad.state==saved&&!pad.panelFlags);
    puts("MX panel passed: busy mapping, rejected request, slot, duplicate hold, release, restore");
    assert(!w.set(80)&&!w.open(1));
    m.model="MX Master 3";
    assert(!w.open(3)&&!w.set(50)&&!m.writes);
    m.model="MX Master 4 for Business";
    m.capable=false;assert(!w.open(3)&&!m.writes);
    m.capable=true;m.state.strength=0;
    assert(!w.open(3)&&!w.set(14)&&!m.writes);
    m.state.strength=37;auto initial=m.state;
    assert(w.open(3)&&!w.set(101)&&!w.set(0)&&!m.writes);
    assert(w.set(25)&&w.set(25)&&m.writes==1&&m.state.mode==2&&m.state.release==255);
    assert(w.set(97)&&m.writes==2&&m.state.strength==97);
    assert(w.close()&&m.state==initial&&m.writes==3);
    assert(w.open(3));m.refuse=true;
    assert(!w.set(77)&&w.close());m.refuse=false;
    assert(w.open(3));m.wrongReply=1;
    assert(!w.set(58)&&!w.set(26)&&w.close()&&m.state==initial);
    assert(w.open(3)&&w.set(41));m.online=false;
    assert(!w.set(56)&&!w.close());m.online=true;
    int before=m.writes;m.model="MX Master 3";
    assert(!w.close()&&before==m.writes);
    m.model="MX Master 4";assert(w.close()&&m.state==initial);
    Mouse direct;Wheel motor(direct);
    assert(motor.open(3)&&!motor.pulse(1));
    direct.hapticFlags=2;assert(!motor.motorReady()&&!motor.pulse(1));
    direct.hapticFlags=1;direct.hapticState=1;assert(!motor.motorReady());
    direct.hapticState=0;assert(motor.motorReady()&&!motor.pulse(-1)&&!motor.pulse(5));
    assert(motor.pulse(4)&&direct.played==4&&direct.pulses==1&&!direct.writes);
    assert(motor.pulse(27)&&direct.played==1&&motor.pulse(12)&&direct.played==1);
    direct.mask=2;assert(motor.motorReady()&&motor.pulse(4)&&direct.played==1);
    assert(motor.close()&&!motor.pulse(1)&&!direct.writes);
    assert(motor.open(3)&&motor.motorReady());
    direct.state={2,27,62};auto desktop=direct.state;
    assert(motor.set(24)&&motor.pulse(1)&&motor.close()&&direct.state==desktop);
    Mouse ble;Wheel connected(ble);
    ble.state=ble.desktop;
    assert(connected.open(3)&&connected.set(98));
    int seen=ble.writes;
    ble.revertOnce=true;
    assert(connected.set(24)&&ble.state.strength==24&&ble.writes==seen+2);
    ble.dropOnce=true;
    assert(connected.set(50)&&ble.state.strength==50&&ble.writes==seen+4);
    ble.badReadOnce=true;
    assert(connected.set(80)&&ble.state.strength==80&&ble.writes==seen+5);
    ble.refuse=true;
    assert(!connected.set(60)&&ble.writes==seen+7);
    ble.refuse=false;
    assert(connected.close()&&ble.state==ble.desktop);
    Mouse mx;Wheel ramp(mx);mx.state=mx.desktop;
    assert(!ramp.freeSpin()&&ramp.open(3)&&ramp.freeSpin());
    auto free=mx.desktop;free.mode=1;
    assert(mx.state==free&&ramp.freeSpin()&&mx.writes==1&&!ramp.set(0));
    assert(ramp.set(6)&&mx.state.mode==2&&mx.state.strength==6&&mx.state.release==255);
    assert(ramp.set(98)&&ramp.freeSpin()&&mx.state==free);
    assert(ramp.close()&&mx.state==mx.desktop);
    mx.state=free;seen=mx.writes;
    assert(ramp.open(3)&&ramp.freeSpin()&&mx.writes==seen);
    assert(ramp.set(24)&&ramp.close()&&mx.state==free);
    assert(ramp.open(3)&&ramp.set(58));
    mx.dropOnce=true;assert(ramp.freeSpin()&&mx.state==free&&ramp.close());
    puts("Free spin passed: explicit mode, light engagement, catch, idle, lost write and both original modes");
    puts("BLE recovery passed: reverted setting, dropped command, stale reply, bounded retry and verified restore");
    puts("MX motor passed: capabilities, mute, busy, fallback waveform, play, late F7 snapshot and restore");
    auto cmd=request(1,20,2,11,2,255,50);
    Report check{0x11,1,20,0x2b,2,255,50};
    assert(cmd==check&&matches(cmd,check)==1);
    assert(matches(cmd,Report{0x11,1,0xff,20,0x2b,3})==-1);
    assert(matches(cmd,Report{0x11,1,20,0})==0);
    assert(matches(cmd,Report{0x11,3,20,0x2b})==0);
    puts("MagSpeed simulated transport passed: model, slot, capability, force, readback, restore, disconnect and identity checks");
}
