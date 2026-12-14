shader_type canvas_item;
render_mode unshaded,blend_disabled;
uniform sampler2D frame : hint_screen_texture,filter_linear_mipmap,repeat_disable;
uniform float cover=0.;
uniform float cabin=0.;
uniform float clarity=.625;
uniform vec2 sun_uv=vec2(-1.);
float luminance(vec3 c){return dot(c,vec3(.2126,.7152,.0722));}
vec3 read_frame(vec2 uv){return textureLod(frame,uv,0.).rgb;}
// Resolve incoming glare against the actual luminance at the projected sun.
// A ridge, a high canopy or the windscreen header should extinguish it.
vec3 lensScatter(vec2 uv,vec2 px){
    vec2 border=min(sun_uv,1.-sun_uv);
    float field=smoothstep(0.,.024,min(border.x,border.y));
    if(field==0.||cover>.91)return vec3(0.);
    float disc=luminance(textureLod(frame,sun_uv,2.4).rgb);
    float aura=luminance(textureLod(frame,sun_uv,4.2).rgb);
    float visible=field*smoothstep(.69,.95,.65*disc+.35*aura)*(1.-cover);
    vec2 aspect=vec2(px.y/px.x,1.);
    vec2 v=(uv-sun_uv)*aspect;
    float fall=dot(v,v);
    vec2 axis=(.5-sun_uv)*aspect;
    vec2 echo=v-1.52*axis;
    vec2 amber=v-1.82*axis;
    float image=1.-smoothstep(.06,.095,length(echo));
    float stop=1.-smoothstep(.012,.026,length(amber));
    vec3 scatter=vec3(1.,.754,.45)*(.054*exp(-5.2*fall)+.118*exp(-38.*fall));
    scatter+=vec3(.004,.014,.018)*image+vec3(.026,.012,.003)*stop;
    // Eight blade diffraction falls off quickly beyond the sun disc.
    vec2 dir=v*inversesqrt(max(fall,.0000001));
    float sector=2.*dir.x*dir.y;
    float lobes=4.*sector*sector*(1.-sector*sector);
    float star=exp(-max(0.,lobes)*(.46+fall*6700.))*exp(-10.2*sqrt(fall));
    scatter+=vec3(.191,.137,.084)*star;
    return scatter*visible*(1.+.28*cabin);
}
void fragment(){
    vec2 uv=SCREEN_UV;
    vec2 px=SCREEN_PIXEL_SIZE;
    vec3 c=read_frame(uv);
    vec3 t=read_frame(uv-vec2(0.,px.y)), b=read_frame(uv+vec2(0.,px.y));
    vec3 l=read_frame(uv-vec2(px.x,0.)), r=read_frame(uv+vec2(px.x,0.));
    vec3 low=min(min(t,b),min(l,r)), high=max(max(t,b),max(l,r));
    float range=luminance(high-low);
    vec3 residual=c-(t+b+l+r)*.25;
    // Suppress sub-pixel variation in near-flat areas without widening
    // silhouettes. Recover contrast on resolved textures only.
    float amplitude=abs(luminance(residual));
    float detail=smoothstep(.024,.115,range+.21*amplitude);
    float amount=mix(-.53,clarity,detail)*(1.-.84*smoothstep(.106,.49,range));
    float limit=.0065+min(.032,.21*range);
    c+=clamp(residual*amount,vec3(-limit),vec3(limit));
    // Separate fine edge recovery from broader contrast. The same downsampled
    // pyramid scatters only bright sources across the emulsion.
    float lod=log2(max(.78,1./(1080.*px.y)));
    vec3 near_film=textureLod(frame,uv,1.78+lod).rgb;
    vec3 middle=textureLod(frame,uv,3.75+lod).rgb;
    vec3 far_film=textureLod(frame,uv,5.82+lod).rgb;
    float y=clamp(luminance(c),0.,1.);
    float mid=smoothstep(.045,.32,y)*(1.-smoothstep(.72,.99,y));
    float local=y-luminance(near_film);
    float broad=luminance(middle-far_film);
    c+=clamp(.156*local+.115*broad,-.023,.023)*(.24+.76*mid);
    // A print curve after the scene's AgX transform, with colour separation
    // concentrated in the shadows and a softer highlight shoulder.
    vec3 x=clamp(c,vec3(0.),vec3(1.));
    vec3 curve=x*x*(3.-2.*x);
    float sun=1.-cover;
    vec3 grade=mix(x,curve,.205-.04*cover);
    grade+=vec3(.009,.014,.021)*(1.-y)*(1.-y);
    float shadow=(1.-smoothstep(.16,.56,y))*smoothstep(.016,.2,y);
    grade+=vec3(-.008,.005,.013)*shadow*(1.-.52*cover);
    grade*=mix(vec3(1.),mix(vec3(.958,1.008,1.038),vec3(1.054,1.011,.949),
                       smoothstep(.235,.768,y)),.91*sun+.29*cover);
    grade+=vec3(.013,.013,.013)*mid;
    // Preserve readable carbon and leather under the roof.
    grade+=cabin*(.018*shadow+.008*mid)*vec3(.91,.963,1.);
    float lit=luminance(near_film);
    float fringe=smoothstep(.527,.89,lit)*max(0.,lit-y);
    float veil=smoothstep(.57,.92,luminance(middle))*max(0.,luminance(middle)-y);
    grade+=mix(vec3(.122,.046,.016),vec3(.061,.065,.076),cover)*(fringe+.45*veil);
    // Broad warm halation fades with the overcast. Reference the local
    // luminance pyramid so small specular highlights still have a clean core.
    float diffuse=max(0.,luminance(far_film)-y);
    grade+=sun*vec3(.063,.037,.014)*diffuse*smoothstep(.42,.88,luminance(far_film));
    // Short lens streaks depend on the neighbourhood of clipped highlights.
    // Distant sky, paint and road of uniform brightness stay unchanged.
    vec3 streak=vec3(0.);
    for(int k=1;k<=3;k++){
        float tap=float(k);
        vec2 d=vec2(4.*tap*tap,.21*tap)*px;
        vec3 a=textureLod(frame,uv+d,tap*.68).rgb;
        vec3 b2=textureLod(frame,uv-d,tap*.68).rgb;
        streak+=(max(vec3(0.),a-.832)+max(vec3(0.),b2-.832))/tap;
    }
    grade+=vec3(.189,.126,.084)*streak*(1.-y)*(.94-.47*cover);
    grade+=lensScatter(uv,px)*(1.-y*.72);
    grade=mix(vec3(luminance(grade)),grade,1.025-.113*smoothstep(.61,.99,y));
    vec3 over=max(vec3(0.),grade-.865);
    grade-=over-over/(1.+over*3.4);
    vec2 p=(uv-.5)*vec2(1.09,.93);
    float v=dot(p,p);
    grade*=1.026-.127*v-.34*v*v;
    // Stationary sub-code-value dither. The interface is drawn afterwards.
    grade+=(fract(52.982*fract(dot(FRAGCOORD.xy,vec2(.06711056,.00583715))))-.5)*.0039;
    COLOR=vec4(clamp(grade,vec3(0.),vec3(1.)),1.);
}
