// Only one vehicle is simulated at a time. Select between runs/while parked.
// SI. Values with no published source are tuning estimates, see Reports/Corsa.md.
struct Spec {
    float kg, fraction, base, height, trackF, trackR, tyreF, tyreR;
    float width, nose, tail, yawI, pitchI, rollI;
    float finalDrive, limit, idle, clutch, shiftTime;
    int gears;
    float ratios[8]; // reverse first
    float rpm[13], nm[13];
    float drag, lift, balance, grip, brake, lock, inertia, longitudinal;
    float springF,springR,damperF,damperR,barF,barR;
};
constexpr Spec fleet[]={
 {1525,.39f,2.457f,.46f,1.630f,1.582f,.342f,.358f, 1.898f,2.52f,2.14f,2320,2210,649,
  4.27f,9000,970,3850,.084f,7, {-3.42f,3.75f,2.38f,1.72f,1.34f,1.11f,.96f,.84f},
  {0,1000,2000,3000,4000,5000,5700,6300,7000,7800,8500,9000,10000},
  {120,222,302,356,387,414,444,465,456,448,433.65f,401,320},
  .632f,1.2995f,.35f,1,1,.16f,1,1, 88500,118000,4420,5650,23500,17200},
 // R35, VR38DETT, GR6 dual clutch
 {1740,.54f,2.780f,.515f,1.590f,1.600f,.356f,.354f, 1.895f,2.1764f,2.4736f,3050,2910,751,
  3.700f,7000,800,3050,.124f,6, {-3.383f,4.056f,2.301f,1.595f,1.248f,1.001f,.796f},
  {0,800,1500,2000,2500,3200,4000,5200,5800,6400,6800,7000,7900},
  {115,205,298,396,501,583,583,583,564,534,491,455,280},
  .369f,.095f,.36f,.831f,.94f,.13f,1.16f,1.113f, 62200,57000,4080,3790,18000,12600},
 // C7 LT1, standard TR-6070 manual
 {1496,.49f,2.710f,.459f,1.600f,1.568f,.327f,.338f, 1.877f,2.2913f,2.2017f,2430,2360,590,
  3.42f,6600,750,2180,.254f,7, {-2.90f,2.66f,1.78f,1.30f,1,.74f,.50f,.42f},
  {0,750,1200,1800,2400,3200,4000,4600,5200,5600,6000,6600,7600},
  {143,325,440,494,544,575,610,624,599,575,540,462,221},
  .367f,.057f,.44f,.804f,.817f,.147f,.965f,1.151f, 47400,49700,3200,3350,14300,11600},
 // NA1 C30A, Japanese 5MT
 {1350,.42f,2.530f,.444f,1.510f,1.530f,.303f,.305f, 1.810f,2.3871f,2.0429f,1790,1680,477,
  4.062f,8000,800,3220,.242f,5, {-3.186f,3.071f,1.952f,1.400f,1.033f,.771f},
  {0,800,1500,2500,3400,4500,5400,5800,6200,6800,7300,8000,8800},
  {65,127,183,220,251,274,294,275,281,279,269.4f,224,132},
  .343f,.021f,.42f,.737f,.664f,.115f,.727f,1.139f, 32300,45700,2320,2850,10400,8500},
 // KPGC110, S20, 5MT
 {1145,.54f,2.610f,.538f,1.395f,1.375f,.317f,.317f, 1.695f,1.9929f,2.4671f,1890,1780,423,
  4.444f,7500,920,3000,.318f,5, {-2.922f,2.906f,1.902f,1.308f,1,.864f},
  {0,920,1800,2400,3000,3600,4200,5000,5600,6200,7000,7500,8400},
  {39,74,99,119,134,142,153,168,177,174,160.7f,141,88},
  .492f,-.047f,.44f,.628f,.493f,.082f,.677f,1.062f, 24300,22400,1820,1580,5800,2400}
};
static int model=0;
static Spec spec=fleet[0];
static float mass=spec.kg, front=spec.fraction, wb=spec.base, a=wb*(1-front), b=wb*front, cg=spec.height;
static float radii[]={.342f,.342f,.358f,.358f};
static float lx[]={-.815f,.815f,-.791f,.791f}, lz[]={a,a,-b,-b};
extern "C" STRADA_API int selectCar(int id){
    if(id<0||id>=int(sizeof(fleet)/sizeof(Spec)))return 0;
    model=id;spec=fleet[id];
    mass=spec.kg;front=spec.fraction;wb=spec.base;a=wb*(1-front);b=wb*front;cg=spec.height;
    for(int i=0;i<4;i++){
        radii[i]=i<2?spec.tyreF:spec.tyreR;
        lx[i]=(i%2?.5f:-.5f)*(i<2?spec.trackF:spec.trackR);
        lz[i]=i<2?a:-b;
    }
    return 1;
}
// Keep road sampling, dashboard and rendering tied to the active dynamics.
extern "C" STRADA_API void geometry(float* dst){
    const float out[]={a,b,lx[1],lx[3],radii[0],radii[2],spec.limit,spec.idle,spec.width,spec.nose,spec.tail};
    copy_n(out,11,dst);
}
