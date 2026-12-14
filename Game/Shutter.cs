using Godot;
using System;
using RD=Godot.RenderingDevice;

// Short, centred exposure of the *rendered* motion field, including object motion.
// All textures are owned by this camera's render buffer and recreated on a resize.
public partial class Shutter : CompositorEffect
{
    private static readonly StringName Context=new("strada_exposure"), InputColor=new("input_color");
    RD rd;
    Rid shader,pipeline,linear,point,lastColor,lastDepth,lastMotion,lastSource,descriptors,copySet;
    readonly byte[] push=new byte[16];
    public volatile float Exposure;
    public volatile float Strength;
    volatile bool closed;
    public Shutter(){
        EffectCallbackType=EffectCallbackTypeEnum.PostTransparent;
        AccessResolvedColor=true;AccessResolvedDepth=true;NeedsMotionVectors=true;
        RenderingServer.CallOnRenderThread(Callable.From(Setup));
    }
    void Setup(){
        if(closed)return;
        rd=RenderingServer.GetRenderingDevice();
        if(rd==null)return;
        using var text=new RDShaderSource{SourceCompute=Kernel};
        using var code=rd.ShaderCompileSpirVFromSource(text);
        if(code.CompileErrorCompute.Length!=0){GD.PushError(code.CompileErrorCompute);return;}
        shader=rd.ShaderCreateFromSpirV(code);
        pipeline=rd.ComputePipelineCreate(shader);
        using var bilinear=new RDSamplerState{MagFilter=RD.SamplerFilter.Linear,MinFilter=RD.SamplerFilter.Linear};
        using var nearest=new RDSamplerState();
        linear=rd.SamplerCreate(bilinear);point=rd.SamplerCreate(nearest);
        GD.Print("Short exposure pipeline compiled");
    }
    public void Release(){
        closed=true;
        RenderingServer.CallOnRenderThread(Callable.From(Cleanup));
    }
    void Cleanup(){
        if(rd==null)return;
        if(shader.IsValid)rd.FreeRid(shader);
        if(linear.IsValid)rd.FreeRid(linear);
        if(point.IsValid)rd.FreeRid(point);
        rd=null;
    }
    void Bind(Rid color,Rid depth,Rid motion,Rid source){
        if(color==lastColor&&depth==lastDepth&&motion==lastMotion&&source==lastSource&&rd.UniformSetIsValid(descriptors))return;
        lastColor=color;lastDepth=depth;lastMotion=motion;lastSource=source;
        descriptors=SetFor(color,source,depth,motion);
        copySet=SetFor(source,color,depth,motion);
    }
    Rid SetFor(Rid color,Rid source,Rid depth,Rid motion){
        var uniforms=new Godot.Collections.Array<RDUniform>();
        void Set(int binding,Rid texture,Rid sampler=default){
            var u=new RDUniform{Binding=binding,UniformType=sampler.IsValid?RD.UniformType.SamplerWithTexture:RD.UniformType.Image};
            if(sampler.IsValid)u.AddId(sampler);
            u.AddId(texture);uniforms.Add(u);
        }
        Set(0,color);Set(1,source,linear);Set(2,depth,point);Set(3,motion,point);
        var set=UniformSetCacheRD.GetCache(shader,0,uniforms);
        foreach(var u in uniforms)u.Dispose();
        return set;
    }
    public override void _RenderCallback(int type,RenderData data){
        float strength=Strength;
        if(closed||strength<.001f||rd==null||!pipeline.IsValid)return;
        if(data.GetRenderSceneBuffers() is not RenderSceneBuffersRD buffers)return;
        var size=buffers.GetInternalSize();
        if(size.X<2||size.Y<2)return;
        var color=buffers.GetColorLayer(0);
        var depth=buffers.GetDepthLayer(0);
        var velocity=buffers.GetVelocityLayer(0);
        if(!color.IsValid||!depth.IsValid||!velocity.IsValid)return;
        if(!buffers.HasTexture(Context,InputColor))
            buffers.CreateTexture(Context,InputColor,RD.DataFormat.R16G16B16A16Sfloat,
                (uint)(RD.TextureUsageBits.SamplingBit|RD.TextureUsageBits.StorageBit),RD.TextureSamples.Samples1,size,1,1,false,false);
        var source=buffers.GetTexture(Context,InputColor);
        if(!source.IsValid)return;
        Bind(color,depth,velocity,source);
        BitConverter.TryWriteBytes(push.AsSpan(0),Exposure);
        BitConverter.TryWriteBytes(push.AsSpan(4),-1f);
        BitConverter.TryWriteBytes(push.AsSpan(8),1f/size.X);
        BitConverter.TryWriteBytes(push.AsSpan(12),1f/size.Y);
        long list=rd.ComputeListBegin();
        rd.ComputeListBindComputePipeline(list,pipeline);
        // Forward+ colour attachments can be sampled and stored but do not
        // necessarily allow transfer reads. Keep the copy on the compute queue.
        rd.ComputeListBindUniformSet(list,copySet,0);
        rd.ComputeListSetPushConstant(list,push,16);
        rd.ComputeListDispatch(list,(uint)(size.X+7)/8,(uint)(size.Y+7)/8,1);
        rd.ComputeListAddBarrier(list);
        BitConverter.TryWriteBytes(push.AsSpan(4),strength);
        rd.ComputeListBindUniformSet(list,descriptors,0);
        rd.ComputeListSetPushConstant(list,push,16);
        rd.ComputeListDispatch(list,(uint)(size.X+7)/8,(uint)(size.Y+7)/8,1);
        rd.ComputeListEnd();
    }
    const string Kernel="""
#version 450
layout(local_size_x=8,local_size_y=8,local_size_z=1) in;
layout(rgba16f,set=0,binding=0) writeonly uniform image2D output_color;
layout(set=0,binding=1) uniform sampler2D input_color;
layout(set=0,binding=2) uniform sampler2D depth;
layout(set=0,binding=3) uniform sampler2D velocity;
layout(push_constant,std430) uniform Params { float exposure; float amount; vec2 pixel; } pc;
void main(){
    ivec2 px=ivec2(gl_GlobalInvocationID.xy);
    if(any(greaterThanEqual(px,imageSize(output_color))))return;
    if(pc.amount<0.){imageStore(output_color,px,texelFetch(input_color,px,0));return;}
    vec2 uv=(vec2(px)+0.5)*pc.pixel;
    float z=texelFetch(depth,px,0).r;
    vec2 v=texelFetch(velocity,px,0).xy*pc.exposure/pc.pixel;
    float len=length(v);
    // Reverse Z. Keep the cockpit, windscreen, and the optical centre clear.
    // Favour scenery sweeping past the side windows. Actual velocity and
    // depth still gate every sample. Keep the vanishing point sharp.
    float edge=smoothstep(.19,.49,abs(uv.x-.5));
    float weight=pc.amount*smoothstep(1.15,4.8,len)*(1.-smoothstep(.032,.052,z))
                 *smoothstep(.15,.46,length(uv-.5))*mix(.78,1.17,edge);
    if(weight<.003||len>380.)return;
    vec4 c=texelFetch(input_color,px,0);
    vec2 span=v*min(1.,mix(7.,11.,edge)/len)*pc.pixel;
    vec3 sum=c.rgb*1.55;
    float total=1.55;
    for(int k=-3;k<=3;k++){
        if(k==0)continue;
        vec2 p=uv+span*(float(k)/6.5);
        float sample_z=textureLod(depth,p,0.).r;
        float accept=1.-smoothstep(.038,.16,abs(sample_z-z)/max(.0001,z));
        float t=accept*(1.-.145*abs(float(k)));
        sum+=textureLod(input_color,p,0.).rgb*t;
        total+=t;
    }
    imageStore(output_color,px,vec4(mix(c.rgb,sum/total,weight),c.a));
}
""";
}
