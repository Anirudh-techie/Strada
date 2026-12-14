using System;
using static System.MathF;

// Instrument estimates only. A warm start on each reset, no fuel cut or
// engine wear. Time constants, efficiency and accessory loads are estimated.
public sealed class SenderPack
{
    double litres,capacity,coolant,oil;
    public float OilBar {get;private set;}
    public float Amps {get;private set;}
    public float Volts {get;private set;}
    public float Fuel=0.73f;
    public float Water=0.5f;
    float pump;
    public void Reset(){
        capacity=Fleet.Id switch{1=>74,2=>70,3=>70,4=>55,_=>64};
        litres=capacity*.73;Fuel=.73f;
        coolant=85;oil=82;Water=.5f;
        Volts=13.78f;Amps=1.5f;pump=OilBar=2.24f;
    }
    public unsafe void Tick(in CarState s,float rain){
        const float dt=.0025f;
        float speed=s.Speed;
        float shaftKW=Max(0,Dynamics.engineNm(s.Rpm)*s.Throttle*s.TcScale*s.Rpm*.00010472f);
        float ventilation=Min(1,speed/35);
        float baseFlow=Fleet.Id switch{1=>1.48f,2=>1.62f,3=>1.05f,4=>1.22f,_=>1.4f};
        float flow=s.Throttle<.003f&&s.Rpm>1980?0:baseFlow+shaftKW*(Fleet.Id==4?.474f:.361f);
        litres=Math.Max(0,litres-dt*flow/3600.0);
        Fuel=(float)(litres/capacity);
        // Heat balance in kW and kJ/K. Thermostat opening rises from 82 C.
        double thermostat=Math.Clamp((coolant-82)/14,0,1);
        double fan=Math.Clamp((coolant-96)/4,0,1);
        double cooler=(coolant-18)*(.026+thermostat*(.166+.94*ventilation+.34*fan));
        coolant+=dt*(4.5+shaftKW*.515-cooler)/325;
        oil+=dt*(.018*(coolant-oil)+shaftKW*.0031-.0042*(oil-46));
        Water=Math.Clamp((float)(coolant-50)/70,0,1);
        pump=Math.Clamp((.61f+s.Rpm*.00124f)*(float)Math.Clamp(1-(oil-90)*.007,.75,1.25),.22f,5.35f);
        OilBar+=(pump-OilBar)*dt*6;
        float load=9+16*rain+(s.Brake>.04f?3.1f:0)+(float)fan*17;
        float alternator=Min(load+2,Max(0,(s.Rpm-540)*.045f));
        Amps+=(alternator-load-Amps)*dt*3;
        Volts+=(Math.Clamp(13.75f+.15f*Amps-.006f*load,11.8f,14.4f)-Volts)*dt*4;
    }
}
