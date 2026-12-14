// Windows HID++ and Windows.Gaming.Input are unavailable on macOS.
// Return the same disconnected status as Windows with no compatible hardware.
extern "C" {
int mouseHaptic(int,float){return 0;}
void* wheelOpen(){return nullptr;}
int wheelPanel(void*,int){return 0;}
int wheelWait(void*,void*,int){return 0;}
int wheelMotor(void*){return 0;}
int wheelPulse(void*,int){return 0;}
int wheelFreeSpin(void*){return 0;}
int wheelTorque(void*,int){return 0;}
int wheelClose(void*){return 0;}
}
