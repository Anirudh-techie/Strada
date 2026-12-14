using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;

// Store value types during the run. Formatting thousands of CSV strings at render
// time can trigger collections that change the very frame intervals being measured.
public readonly record struct FrameLog(
    int Id,double Time,double Gap,double Gpu,double Cpu,double Memory,double Response,double Submitted,
    float CommandDelta,double Speed,float Travel,float Offset,int Gear,float Rpm,float Steer,float Target,
    float Throttle,float Brake,int Ticks,float Film,float Rain,float Beads,float Wiper,float Grip,float Crush,
    int Impacts,int Gen0,int Gen1,int Gen2,float Ax,float Ay,int Camera,float Back,double IdleMs,double UpdateMs,double DrawMs,ulong Batches,ulong Primitives,ulong Pipelines,int Skips,double PauseMs,long Allocated)
{
    public static void Save(string file,List<FrameLog> rows)
    {
        using var s=new StreamWriter(file,false);
        s.WriteLine("frame,elapsed,frame_ms,viewport_gpu_ms,render_cpu_ms,render_mib,sample_to_physics_ms,sample_to_submit_ms,steer_change,kph,distance,offset,gear,rpm,steer_rad,steer_command,throttle,brake,tick_count,road_wet,rain,beads,wiper,grip,crush_m,impacts,gc0,gc1,gc2,ax_mps2,ay_mps2,camera,cam_back_m,between_frames_ms,update_ms,to_postdraw_ms,draw_calls,primitives,pipelines,stream_skips,gc_pause_total_ms,allocated_bytes");
        foreach(var x in rows)s.WriteLine(string.Create(CultureInfo.InvariantCulture,$"{x.Id},{x.Time:F4},{x.Gap:F4},{x.Gpu:F4},{x.Cpu:F4},{x.Memory:F2},{x.Response:F4},{x.Submitted:F4},{x.CommandDelta:F6},{x.Speed:F1},{x.Travel:F2},{x.Offset:F2},{x.Gear},{x.Rpm:F0},{x.Steer:F6},{x.Target:F6},{x.Throttle:F3},{x.Brake:F3},{x.Ticks},{x.Film:F4},{x.Rain:F4},{x.Beads:F4},{x.Wiper:F4},{x.Grip:F4},{x.Crush:F4},{x.Impacts},{x.Gen0},{x.Gen1},{x.Gen2},{x.Ax:F4},{x.Ay:F4},{x.Camera},{x.Back:F5},{x.IdleMs:F4},{x.UpdateMs:F4},{x.DrawMs:F4},{x.Batches},{x.Primitives},{x.Pipelines},{x.Skips},{x.PauseMs:F4},{x.Allocated}"));
    }
}
