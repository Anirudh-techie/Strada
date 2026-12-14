using Godot;
using System;
using System.IO;
using static System.MathF;

// Pitch is a continuous crank angle, shared by every real sample bank and stereo channel.
// Here a table entry is one 256th of the interval between two adjacent firing events.
public sealed class FlatSix
{
    AudioStreamGeneratorPlayback stream;
    readonly AudioStreamPlayer source;
    readonly int[] orders;
    readonly float[][] layers;
    readonly float rate;
    int capacity,target,startupFrames;
    readonly bool bulk,live;
    readonly object guard=new();
    System.Threading.Thread worker;
    volatile bool stopping;
    CarState current;
    bool inside;
    public int Skips=>stream?.GetSkips()??0;
    // Only one producer ever writes the generator ring. The renderer passes
    // telemetry by value and never waits on sample synthesis or the audio device.
    public void Join(){
        stopping=true;worker?.Join();worker=null;
    }
    void Feed(){
        while(!stopping){
            CarState car;bool cab;
            lock(guard){car=current;cab=inside;}
            Fill(car,cab);
            System.Threading.Thread.Sleep(4);
        }
    }
    float fade;
    readonly Vector2[] block=new Vector2[96];
    readonly float[] room=new float[2048];
    int head,initialSkips,finishSkips=-1;
    bool marked;
    public void MarkWarm(){initialSkips=stream?.GetSkips()??0;marked=true;}
    // Release the generator before a synchronous model upload. Otherwise it
    // advances through an empty queue, or plays the previous car after loading.
    public void Park(){
        Join();source.Stop();stream=null;fade=0;startupFrames=8;
        phase=0;head=0;initialSkips=0;finishSkips=-1;
        throttle=manifold=body=low=air=seat=hum=0;Array.Clear(room);
    }
    float rpm=970,throttle,manifold,body,low,air,seat,hum;
    double phase;
    public FlatSix(Node owner)
    {
        var raw=Godot.FileAccess.GetFileAsBytes("res://Sound/FlatSix.bin");
        using var reader=new BinaryReader(new MemoryStream(raw));
        int count=reader.ReadInt32();
        orders=new int[count];layers=new float[count][];
        for(int i=0;i<count;i++){
            orders[i]=reader.ReadInt32();
            int len=reader.ReadInt32();
            var a=new float[len];
            Buffer.BlockCopy(reader.ReadBytes(4*len),0,a,0,4*len);
            layers[i]=a;
        }
        rate=AudioServer.GetMixRate();
        // The silent benchmark driver takes a full 4096-frame block at once. The
        // device and fixed-rate movie drivers take much smaller blocks.
        bulk=AudioServer.GetDriverName().Contains("Dummy")&&!OS.GetCmdlineUserArgs().AsSpan().Contains("--film");
        live=!AudioServer.GetDriverName().Contains("Dummy")&&!OS.GetCmdlineUserArgs().AsSpan().Contains("--film");
        var maker=new AudioStreamGenerator{MixRate=rate,BufferLength=bulk?.215f:.094f};
        source=new AudioStreamPlayer{Stream=maker,Bus="Flat six"};
        owner.AddChild(source);
        source.TreeExiting+=Join;
    }
    void Start(){
        rpm=Fleet.Idle;
        source.Play();
        stream=(AudioStreamGeneratorPlayback)source.GetStreamPlayback();
        capacity=stream.GetFramesAvailable();
        target=Math.Min(capacity-block.Length,bulk?4864:(int)(rate*(live?.024f:.032f)));
        GD.Print("Audio ",AudioServer.GetDriverName()," capacity ",capacity," target ",target);

    }
    public void MarkEnd(){finishSkips=stream?.GetSkips()??0;}
    public void Stop(){
        Join();
        if(marked&&stream!=null)GD.Print("Crank stream skipped blocks ",(finishSkips<0?stream.GetSkips():finishSkips)-initialSkips," in drive, ",initialSkips," at startup / queue ",target);
        source.Stop();
    }
    static float Sample(float[] a,int i,float f){
        i%=a.Length;
        return a[i]+(a[i+1==a.Length?0:i+1]-a[i])*f;
    }
    public void Mix(in CarState s,bool cockpit)
    {
        // The first renderer submission can stall for pipeline setup. Start the
        // stream only once the scene is presenting, then fade up over 15 ms.
        if(stream==null){
            if(++startupFrames<12)return;
            Start();
        }
        if(live){
            lock(guard){current=s;inside=cockpit;}
            if(worker==null){
                Fill(s,cockpit);
                stopping=false;
                worker=new System.Threading.Thread(Feed){Name="Strada crank",IsBackground=true,Priority=System.Threading.ThreadPriority.AboveNormal};
                worker.Start();
            }
        }else Fill(s,cockpit);
    }
    void Fill(in CarState s,bool cockpit){
        int queued=capacity-stream.GetFramesAvailable();
        float desired=s.Throttle*s.TcScale*(s.Shift>0?.13f:1);
        int blocks=Math.Max(0,(target-queued+block.Length-1)/block.Length);
        float delta=(Math.Clamp(s.Rpm,Fleet.Idle-20,9120)-rpm)/Math.Max(1,blocks*block.Length);
        float speed=1/rate;
        int model=Fleet.Id;
        float firing=model==2?8f/120f:.05f;
        float limit=Fleet.Limit;
        for(int j=0;j<blocks;j++){
            for(int i=0;i<block.Length;i++){
                rpm+=delta;
                throttle+=(desired-throttle)*speed*92;
                float pitch=rpm*firing;
                phase+=pitch*256.0*speed;
                long tick=(long)phase;
                float sub=(float)(phase-tick);
                int k=0;
                while(k<orders.Length-2&&orders[k+1]<pitch) k++;
                float t=Math.Clamp((pitch-orders[k])/(orders[k+1]-orders[k]),0f,1f);
                t=t*t*(3-2*t);
                float a=Sample(layers[k],(int)(tick%layers[k].Length),sub);
                float b=Sample(layers[k+1],(int)(tick%layers[k+1].Length),sub);
                float v=(a+(b-a)*t)*(1+.45f*t*(1-t));
                float rev=rpm/limit;
                // Exhaust body, resonant upper intake band and close reflections. The
                // intake is filtered from the same recorded material as the exhaust.
                low+=.057f*(v-low);
                manifold+=.39f*(v-manifold);
                air+=.75f*(v-air);
                seat+=.018f*(v-seat);
                hum+=.012f*(seat-hum);
                body+=.062f*(low-body);
                float bark=(v*.60f+low*.45f+body*.41f+hum*.25f)*(.21f+.15f*rev+.36f*throttle);
                float breath=(manifold-low*.77f)*(.045f+throttle*(.084f+.17f*rev))+(air-manifold)*throttle*.17f;
                // Equal overall firing intervals. A cross-plane V8 groups the
                // pulses unevenly in each bank (LT1 order 1 8 7 2 6 5 4 3).
                float pan=0;
                switch(model){
                    case 1:
                        bark=.75f*bark+.27f*low+.067f*body;
                        breath*=.58f+.26f*rev;
                        break;
                    case 2:
                        var pulse=(int)(tick>>8)&7;
                        pan=(pulse is 0 or 2 or 5 or 7)?.174f:-.174f;
                        float pair=Sample(layers[k],(int)((tick+layers[k].Length-256)%layers[k].Length),sub);
                        bark=(.76f*bark+.41f*body+.13f*pair*throttle)*(1+pan*.45f);
                        breath*=.66f;break;
                    case 3:
                        float vtec=Math.Clamp((rpm-5550)/520,0,1);
                        bark*=.87f;breath*=.82f+vtec*.93f;
                        break;
                    case 4:
                        bark=.69f*bark+.23f*manifold+.098f*seat;
                        breath*=1.19f;break;
                }
                float cab=cockpit?.71f:.89f;
                float left=room[(head-317)&2047],right=room[(head-509)&2047];
                room[head]=bark+breath;head=(head+1)&2047;
                float dry=bark*cab+(cockpit?seat*.123f:0);
                fade=Min(1,fade+speed/.015f);
                block[i]=fade*new Vector2(dry*(1+pan)+breath*.89f+.083f*left+.045f*right,dry*(1-pan)+breath*.84f+.091f*right+.038f*left);
            }
            stream.PushBuffer(block);
        }
    }
}
