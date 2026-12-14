using Godot;

// Reuse GPU parameter names across frames.
internal static class Uniform
{
    internal static readonly StringName Brake=new("brake");
    internal static readonly StringName Sunlit=new("sunlit");
    internal static readonly StringName Seconds=new("seconds");
    internal static readonly StringName SunUV=new("sun_uv");
    internal static readonly StringName Tail=new("tail_position");
    internal static readonly StringName Lateral=new("tail_right");
    internal static readonly StringName BodyUp=new("body_up");
    internal static readonly StringName StopPower=new("stop_power");
    internal static readonly StringName Advection=new("advection");
    internal static readonly StringName Age=new("age");
    internal static readonly StringName Cabin=new("cabin");
    internal static readonly StringName Corners=new("corners");
    internal static readonly StringName Count=new("count");
    internal static readonly StringName Cover=new("cover");
    internal static readonly StringName Crush=new("crush");
    internal static readonly StringName Film=new("film");
    internal static readonly StringName Flow=new("flow");
    internal static readonly StringName Fracture=new("fracture");
    internal static readonly StringName FractureSize=new("fracture_size");
    internal static readonly StringName Impacts=new("impacts");
    internal static readonly StringName Motion=new("motion");
    internal static readonly StringName Phase=new("phase");
    internal static readonly StringName Precip=new("precip");
    internal static readonly StringName Quantity=new("quantity");
    internal static readonly StringName Rain=new("rain");
    internal static readonly StringName RainClock=new("rain_clock");
    internal static readonly StringName Soaked=new("soaked");
    internal static readonly StringName Speed=new("speed");
    internal static readonly StringName Velocity=new("velocity");
    internal static readonly StringName Wiping=new("wiping");
}
