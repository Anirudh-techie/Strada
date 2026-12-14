// Typed buffers shared with the browser. The same 400 Hz solver runs on desktop.
#include "../Native/vehicle.cpp"
static rs::State car;
static rs::Road surface;
static rs::Input controls;
static rs::Hit hit;
static float dimensions[11];
static_assert(sizeof(car)==264 && sizeof(controls)==40 && sizeof(surface)==40);
#define API(name) extern "C" __attribute__((export_name(#name)))
API(vehicle) rs::State* vehicle(){return &car;}
API(road) rs::Road* road(){return &surface;}
API(input) rs::Input* input(){return &controls;}
API(reset) float* reset(int model){
    car={}; controls={}; hit={};
    rs::selectCar(model); rs::geometry(dimensions);
    car.gear=1; car.rpm=dimensions[7]; car.tcScale=1;
    controls.automatic=controls.tc=controls.abs=controls.stability=1;
    controls.smoothing=.074f;
    return dimensions;
}
API(step) void step(){advance(&car,&controls,&surface);}
API(contact) float contact(float offset,float dx,float dz){
    railContact(&car,offset,dx,dz,&hit);
    return hit.impulse;
}
