#pragma once
#include <array>
#include <algorithm>
#include <cstdint>
#include <cstring>
#include <string>
#include <cmath>

// Resolve HID++ indices per device. Only the thumb panel can be temporarily
// diverted. Never change persistent mappings or the force-sensing threshold.
namespace magspeed {
using Byte=std::uint8_t;
using Report=std::array<Byte,20>;
struct Settings {
    Byte mode,release,strength;
    bool valid() const {return (mode==1||mode==2)&&release>0&&strength>=1&&strength<=100;}
    bool operator==(const Settings&) const=default;
};
inline Report request(Byte slot,Byte feature,Byte fn,Byte client,Byte a=0,Byte b=0,Byte c=0){
    return {0x11,slot,feature,Byte((fn<<4)|client),a,b,c};
}
// Skip notifications, stale transaction ids and traffic for other slots.
inline int matches(const Report& cmd,const Report& reply){
    if(reply[0]!=0x11||cmd[1]!=reply[1])return 0;
    if(reply[2]==0xff&&reply[3]==cmd[2]&&reply[4]==cmd[3])return -1;
    return (reply[2]==cmd[2]&&reply[3]==cmd[3])?1:0;
}
struct Transport {
    virtual bool exchange(const Report&,Report&)=0;
    virtual ~Transport()=default;
};
class Wheel {
    Transport& link;
    Byte slot=0xff,client=10,shift=0;
    Settings original{},last{};
    Byte motor=0,keys=0;
    bool owned=false,pressed=false,edge=false;
    bool panelState(Byte expected){
        Report r{};
        return call(keys,2,r,1,0xa0)&&r[4]==1&&r[5]==0xa0&&r[6]==expected&&
               !r[7]&&!r[8]&&!r[9];
    }
    std::uint32_t waveforms=0;
    bool touched=false,ready=false;
    bool call(Byte feature,Byte fn,Report& response,Byte a=0,Byte b=0,Byte c=0){
        client=client==14?9:client+1;
        auto outgoing=request(slot,feature,fn,client,a,b,c);
        return link.exchange(outgoing,response)&&matches(outgoing,response)==1;
    }
    Byte index(unsigned id){
        Report reply{};
        if(!call(0,0,reply,Byte(id>>8),Byte(id)))return 0;
        return reply[4]<0xf0?reply[4]:0;
    }
    bool isMx4(){
        Byte name=index(5);Report reply{};
        if(!name||!call(name,0,reply))return false;
        unsigned total=reply[4];
        if(total<11||total>60)return false;
        std::string s;
        while(s.size()<total){
            if(!call(name,1,reply,Byte(s.size())))return false;
            s.append(reinterpret_cast<const char*>(&reply[4]),std::min<size_t>(16,total-s.size()));
        }
        return s=="MX Master 4"||s=="MX Master 4 for Mac"||s=="MX Master 4 for Business"||
               s=="Logitech MX Master 4";
    }
    bool read(Settings& s){
        Report r{};
        if(!shift||!call(shift,1,r))return false;
        s={r[4],r[5],r[6]};
        return s.valid();
    }
    bool put(Settings s){
        // Always supply the explicit mode on this mouse. Confirm
        // with a separate read even if the write acknowledgement timed out.
        Report r{};
        call(shift,2,r,s.mode,s.release,s.strength);
        Settings v{};
        if(!read(v)||v!=s)return false;
        last=v;
        return true;
    }
public:
    explicit Wheel(Transport& io):link(io){}
    bool open(Byte address){
        if(touched||owned||ready)return false;
        slot=address;motor=0;waveforms=0;
        if(!isMx4())return false;
        shift=index(0x2111);
        Report r{};
        if(!shift||!call(shift,0,r)||!(r[4]&1)||!read(original))return false;
        last=original;
        return ready=true;
    }
    // x1b04 only. Bit 1 marks the temporary diversion bit valid.
    // Leave an existing mapping, diversion or extra stream alone.
    bool panel(bool enable){
        if(owned==enable)return true;
        Report r{};
        pressed=edge=false;
        if(enable){
            keys=index(0x1b04);
            if(!ready||!keys||!panelState(0))return false;
            owned=true;
            call(keys,3,r,1,0xa0,3);
            if(panelState(1))return true;
            panel(false);
            return false;
        }
        if(!isMx4()||index(0x1b04)!=keys)return false;
        if(!panelState(0)){
            if(!panelState(1))return false;
            call(keys,3,r,1,0xa0,2);
            if(!panelState(0))return false;
        }
        owned=pressed=edge=false;
        return true;
    }
    void observe(const Report& r){
        if(!owned||r[0]!=0x11||r[1]!=slot||r[2]!=keys||r[3]!=0)return;
        bool down=false;
        for(int i=4;i<12;i+=2)down|=r[i]==1&&r[i+1]==0xa0;
        if(down&&!pressed)edge=true;
        pressed=down;
    }
    bool takePress(){bool value=owned&&edge;edge=false;return value;}
    // Read capabilities, current configuration and motor status only. Never
    // write haptic enablement, power saving, or the user's global intensity.
    bool motorReady(){
        motor=0;waveforms=0;
        if(!ready)return false;
        Byte id=index(0x19b0); Report r{};
        if(!id||!call(id,0,r))return false;
        std::uint32_t mask=0;
        for(int i=8;i<=11;i++)mask=(mask<<8)|r[i];
        if(!(mask&2u)||!call(id,1,r)||!(r[4]&1)||!r[5]||r[5]>100)return false;
        if(!call(id,3,r)||r[4]!=0)return false;
        motor=id;waveforms=mask;
        return true;
    }
    bool pulse(int waveform){
        if(!ready||!motor||waveform<0||(waveform>4&&waveform!=12&&waveform!=27))return false;
        if(!(waveforms&(1u<<waveform)))waveform=1;
        Report r{};
        return call(motor,4,r,Byte(waveform));
    }
    bool set(int percent){
        if(percent<1||percent>100)return false;
        return apply(false,Byte(percent));
    }
    bool freeSpin(){return apply(true,0);}
private:
    bool apply(bool freeSpinMode,Byte strength){
        if(!ready)return false;
        // A haptic-only connection can long predate F7. Take a fresh snapshot
        // before the first actual torque command so restoration stays exact.
        if(!touched){
            if(!read(original)){ready=false;return false;}
            last=original;
        }
        // Mode 1 disengages the ratchet. Its strength byte is a saved
        // preference, never drag. Mode 2 with release 255 prevents SmartShift
        // from disengaging fixed light clicks.
        Settings target=freeSpinMode?Settings{1,original.release,original.strength}
                                    :Settings{2,255,strength};
        if(last==target)return true;
        touched=true;
        if(put(target))return true;
        // BLE can lose a reply or return the desktop state for one command.
        // Accept only verified states. Re-check the model, slot feature and
        // actual force before retrying a single transient failure.
        Settings observed{};
        if(isMx4()&&index(0x2111)==shift&&read(observed)){
            if(observed==target){last=target;return true;}
            if((observed==last||observed==original)&&put(target))return true;
        }
        ready=false;
        return false;
    }
public:
    bool close(){
        bool released=panel(false)||panel(false);
        ready=false;
        if(!touched)return released;
        // A Bluetooth disconnect or Bolt slot replacement must not cause
        // an unrelated device to receive a saved mode.
        if(!isMx4()||index(0x2111)!=shift)return false;
        if(put(original)||put(original)){touched=false;return released;}
        return false;
    }
};
}
