#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <setupapi.h>
extern "C" {
#include <hidsdi.h>
}
#include <memory>
#include <vector>
#include "magspeed.h"
#pragma comment(lib,"hid.lib")
#pragma comment(lib,"setupapi.lib")

namespace {
using namespace magspeed;
struct Handle {
    HANDLE h{};
    ~Handle(){if(h&&h!=INVALID_HANDLE_VALUE)CloseHandle(h);}
};
struct Listings {
    HDEVINFO list;
    ~Listings(){if(list!=INVALID_HANDLE_VALUE)SetupDiDestroyDeviceInfoList(list);}
};
struct Channel final: Transport {
    Handle device,event{CreateEventW(nullptr,TRUE,FALSE,nullptr)};
    unsigned input=0,output=0;
    bool bluetooth=false;
    Wheel wheel{*this};
    // Only the HID worker ever enters here. Pair requests and replies within
    // one deadline. Wait for cancellation before releasing overlapped storage.
    bool packet(void* p,DWORD len,bool out,ULONGLONG end){
        OVERLAPPED op{};op.hEvent=event.h;ResetEvent(event.h);
        DWORD n=0;
        BOOL complete=out?WriteFile(device.h,p,len,&n,&op):ReadFile(device.h,p,len,&n,&op);
        if(!complete){
            if(GetLastError()!=ERROR_IO_PENDING)return false;
            auto now=GetTickCount64();
            if(now>=end||WaitForSingleObject(event.h,DWORD(end-now))!=WAIT_OBJECT_0){
                CancelIoEx(device.h,&op);GetOverlappedResult(device.h,&op,&n,TRUE);return false;
            }
            if(!GetOverlappedResult(device.h,&op,&n,FALSE))return false;
        }
        return out?n==len:n>=20;
    }
    // Wait on the HID notification and the game's AutoResetEvent together.
    // An idle mouse generates no reads on a timer and no Bluetooth keepalives.
    int waitPanel(HANDLE change,DWORD timeout){
        if(wheel.takePress())return 1;
        OVERLAPPED op{};op.hEvent=event.h;ResetEvent(event.h);
        Byte buf[128]{};DWORD n=0;
        if(!ReadFile(device.h,buf,input,&n,&op)){
            if(GetLastError()!=ERROR_IO_PENDING)return -1;
            HANDLE events[]={change,event.h};
            DWORD result=WaitForMultipleObjects(2,events,FALSE,timeout);
            if(result!=WAIT_OBJECT_0+1)CancelIoEx(device.h,&op);
            // A report can complete just as a motor request wakes this wait.
            if(!GetOverlappedResult(device.h,&op,&n,TRUE))
                return GetLastError()==ERROR_OPERATION_ABORTED&&result!=WAIT_FAILED?0:-1;
        }
        if(n>=20){Report r{};std::copy_n(buf,20,r.begin());wheel.observe(r);}
        return wheel.takePress()?1:0;
    }
    bool exchange(const Report& cmd,Report& reply) override {
        Byte buf[128]{};
        std::copy(cmd.begin(),cmd.end(),buf);
        // On the B042 the first transaction after idle takes 220–310 ms.
        // Keep the short deadline on wired receivers and never poll to keep BLE awake.
        auto end=GetTickCount64()+(bluetooth?620:160);
        if(!packet(buf,output,true,end))return false;
        while(GetTickCount64()<end){
            if(!packet(buf,input,false,end))return false;
            std::copy_n(buf,20,reply.begin());
            wheel.observe(reply);
            int r=matches(cmd,reply);
            if(r)return r>0;
        }
        return false;
    }
    bool connect(const wchar_t* path){
        if(!event.h)return false;
        device.h=CreateFileW(path,GENERIC_READ|GENERIC_WRITE,FILE_SHARE_READ|FILE_SHARE_WRITE,
                          nullptr,OPEN_EXISTING,FILE_FLAG_OVERLAPPED,nullptr);
        if(device.h==INVALID_HANDLE_VALUE)return false;
        HIDD_ATTRIBUTES attr{};attr.Size=sizeof(attr);
        if(!HidD_GetAttributes(device.h,&attr)||attr.VendorID!=0x046d)return false;
        PHIDP_PREPARSED_DATA desc=nullptr;
        if(!HidD_GetPreparsedData(device.h,&desc))return false;
        HIDP_CAPS caps{};
        auto status=HidP_GetCaps(desc,&caps);
        HidD_FreePreparsedData(desc);
        if(status!=HIDP_STATUS_SUCCESS)return false;
        input=caps.InputReportByteLength;output=caps.OutputReportByteLength;
        if(input<20||output<20||input>128||output>128)return false;
        bool direct=caps.UsagePage==0xff43&&caps.Usage==0x0202;
        bool bolt=caps.UsagePage==0xff00&&caps.Usage==2;
        if(!direct&&!bolt)return false;
        if(direct){bluetooth=true;return wheel.open(0xff)||wheel.open(0);}
        // A LIGHTSPEED receiver uses the same usage but cannot pair to the MX.
        if(bolt&&attr.ProductID!=0xc53f)for(int i=1;i<=6;i++)if(wheel.open(Byte(i)))return true;
        return false;
    }
};
}
extern "C" __declspec(dllexport) void* __cdecl wheelOpen() noexcept {
    try{
        GUID guid{};HidD_GetHidGuid(&guid);
        Listings set{SetupDiGetClassDevsW(&guid,nullptr,nullptr,DIGCF_PRESENT|DIGCF_DEVICEINTERFACE)};
        if(set.list==INVALID_HANDLE_VALUE)return nullptr;
        SP_DEVICE_INTERFACE_DATA entry{};entry.cbSize=sizeof(entry);
        // Direct MX Master 4 first. Skip probing unrelated receivers while this mouse is online.
        for(int priority=1;priority>=0;--priority)for(DWORD i=0;SetupDiEnumDeviceInterfaces(set.list,nullptr,&guid,i,&entry);++i){
            DWORD size=0;
            SetupDiGetDeviceInterfaceDetailW(set.list,&entry,nullptr,0,&size,nullptr);
            if(!size||size>32768)continue;
            std::vector<Byte> bytes(size);
            auto info=reinterpret_cast<SP_DEVICE_INTERFACE_DETAIL_DATA_W*>(bytes.data());
            info->cbSize=sizeof(*info);
            if(!SetupDiGetDeviceInterfaceDetailW(set.list,&entry,info,size,nullptr,nullptr))continue;
            auto path=info->DevicePath;
            // Bluetooth identifiers can include the USB vendor-id source (0002).
            if(!wcsstr(path,L"046d")&&!wcsstr(path,L"046D"))continue;
            bool mxPath=wcsstr(path,L"pid&b042")||wcsstr(path,L"PID&B042");
            if(mxPath!=bool(priority))continue;
            auto link=std::make_unique<Channel>();
            if(link->connect(path))return link.release();
        }
    }catch(...){}
    return nullptr;
}
extern "C" __declspec(dllexport) int __cdecl wheelPanel(void* ctx,int enable) noexcept {
    try{return ctx&&static_cast<Channel*>(ctx)->wheel.panel(enable!=0)?1:0;}catch(...){return 0;}
}
extern "C" __declspec(dllexport) int __cdecl wheelWait(void* ctx,HANDLE change,int ms) noexcept {
    return ctx&&change?static_cast<Channel*>(ctx)->waitPanel(change,ms<0?INFINITE:DWORD(ms)):-1;
}
extern "C" __declspec(dllexport) int __cdecl wheelMotor(void* ctx) noexcept {
    try{return ctx&&static_cast<Channel*>(ctx)->wheel.motorReady()?1:0;}catch(...){return 0;}
}
extern "C" __declspec(dllexport) int __cdecl wheelPulse(void* ctx,int waveform) noexcept {
    try{return ctx&&static_cast<Channel*>(ctx)->wheel.pulse(waveform)?1:0;}catch(...){return 0;}
}
extern "C" __declspec(dllexport) int __cdecl wheelFreeSpin(void* ctx) noexcept {
    try{return ctx&&static_cast<Channel*>(ctx)->wheel.freeSpin()?1:0;}catch(...){return 0;}
}
extern "C" __declspec(dllexport) int __cdecl wheelTorque(void* ctx,int percent) noexcept {
    try{return ctx&&static_cast<Channel*>(ctx)->wheel.set(percent)?1:0;}catch(...){return 0;}
}
extern "C" __declspec(dllexport) int __cdecl wheelClose(void* ctx) noexcept {
    try{
        std::unique_ptr<Channel> link(static_cast<Channel*>(ctx));
        return !link||link->wheel.close()?1:0;
    }catch(...){return 0;}
}
