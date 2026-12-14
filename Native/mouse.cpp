// Windows routes these short one-shot waveforms to the focused input device.
// No HID reports or driver settings are changed. Call on the window thread.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <roapi.h>
#include <winrt/Windows.Foundation.h>
#include <winrt/Windows.Devices.Haptics.h>
#include <algorithm>
#pragma comment(lib,"windowsapp")
using namespace winrt::Windows::Devices::Haptics;

namespace {
struct Apartment {
    HRESULT result=RoInitialize(RO_INIT_SINGLETHREADED);
    ~Apartment(){if(SUCCEEDED(result))RoUninitialize();}
};
}
// 0 checks availability, 1..4 play a single cue. Negative codes describe
// support, focus or routing failures. A success is acceptance by Windows.
extern "C" __declspec(dllexport) int __cdecl mouseHaptic(int cue, float amount) noexcept {
    Apartment api;
    if(FAILED(api.result)&&api.result!=RPC_E_CHANGED_MODE)return -1;
    try {
        if(!InputHapticsManager::IsSupported())return -1;
        if(!InputHapticsManager::IsHapticDevicePresent())return 0;
        auto mgr=InputHapticsManager::GetForCurrentThread();
        if(!mgr)return -2;
        if(cue==0)return 1;
        auto type=mgr.CurrentHapticsControllerDeviceType();
        if(type==HapticDeviceType::Pen||type==HapticDeviceType::Touchpad)return -3;
        using Wave=KnownSimpleHapticsControllerWaveforms;
        uint16_t click=Wave::Click(),shape=click;
        try {
            switch(cue){
                case 1:shape=Wave::Align();break;
                case 2:shape=Wave::Step();break;
                case 3:shape=Wave::Collide();break;
                case 4:shape=Wave::Grow();break;
                case 5: case 6: case 10: case 11:shape=Wave::Step();break;
                case 7: case 9: case 12:shape=Wave::Collide();break;
                case 8:shape=Wave::Align();break;
                default:return -2;
            }
        }catch(winrt::hresult_error const&){shape=click;}
        double intensity=std::clamp(static_cast<double>(amount),.05,1.);
        return mgr.TrySendHapticWaveform(shape,click,intensity)?2:-2;
    }catch(...){return -1;}
}
