shader_type spatial;
render_mode cull_disabled,diffuse_lambert_wrap,specular_disabled;
#include "res://Art/BranchFade.gdshaderinc"
uniform sampler2DArray albedo_views:filter_linear_mipmap,repeat_disable;
uniform sampler2DArray normal_views:filter_linear_mipmap,repeat_disable;
uniform int base_slice;
uniform float native_height;
varying flat vec4 rotation_pair;
varying flat vec4 layers;
varying flat vec4 handover;
varying flat vec3 trunk_tint;
varying flat float wind;
void vertex(){
    vec3 base=MODEL_MATRIX[3].xyz;
    vec3 eye=MAIN_CAM_INV_VIEW_MATRIX[3].xyz;
    vec3 local=transpose(MODEL_NORMAL_MATRIX)*(eye-base)/native_height;
    float a=atan(local.x,local.z)/TAU*16.;
    float slice=floor(a);
    float m=fract(a);
    layers=vec4(float(base_slice)+mod(slice,16.),float(base_slice)+mod(slice+1.,16.),smoothstep(.04,.96,m),0.);
    float t=TAU/16.;
    float b=m*t;
    rotation_pair=vec4(cos(b),sin(b),cos(b-t),sin(b-t));
    vec2 facing=normalize(local.xz+vec2(.00001));
    float d=distance(eye,base);
    float reach=native_height<10.?203.:451.;
    float fade=switch_distance(eye,base,native_height);
    handover=vec4(fade,1.-smoothstep(.71*reach,reach,d),length(local.xz),local.y);
    float phase=dot(base.xz,vec2(.058,.093));
    float variation=fract(phase*13.291);
    trunk_tint=mix(vec3(.895,1.,1.19),vec3(1.123,.98,.738),variation*.83);
    wind=sin(.97*TIME+phase);
    VERTEX.xz=vec2(facing.y,-facing.x)*VERTEX.x;
    if(fade<.00001||d>=reach)VERTEX*=0.;
}
void fragment(){
    float order=branch_order(FRAGCOORD.xy);
    // Reproject the same trunk-aligned slice for both camera directions.
    vec2 pos=vec2((UV.x-.5)*.78,1.025-UV.y*1.05);
    pos.x-=wind*.0019*pos.y*pos.y;
    vec2 sx=rotation_pair.xz;
    vec2 ds=rotation_pair.yw;
    // The optical centre of a crown recedes towards its tip. Reproject
    // its mean depth with the eye elevation, then resolve the two views.
    float back=1./max(1.5,handover.z);
    float depth=.063*smoothstep(.09,.29,pos.y)*(1.-smoothstep(.53,1.,pos.y));
    float yshift=clamp((handover.w-pos.y)*back*depth/1.05,-.038,.038);
    vec2 uvx=.5+(pos.x*sx*(1.-depth*back)+ds*depth)/.78;
    vec3 a=vec3(uvx.x,UV.y-yshift,layers.x);
    vec3 b=vec3(uvx.y,UV.y-yshift,layers.y);
    vec4 leaf=mix(texture(albedo_views,a),texture(albedo_views,b),layers.z);
    vec4 surf=mix(texture(normal_views,a),texture(normal_views,b),layers.z);
    float opacity=leaf.a*step(order,handover.x*handover.y);
    float factor=1./max(.044,opacity);
    vec3 n=surf.xyz*factor*2.-1.;
    NORMAL=normalize(mat3(VIEW_MATRIX)*normalize(MODEL_NORMAL_MATRIX*n+vec3(0.,.0001,0.))+.18*VIEW);
    vec3 pigment=leaf.rgb*factor;
    pigment=clamp(pigment*pigment,vec3(.001),vec3(.32))*trunk_tint;
    float exposed=smoothstep(.29,.78,pos.y)*.48+.52*smoothstep(.012,.073,pigment.g);
    ALBEDO=pigment*mix(vec3(.87,.896,.921),vec3(1.124,1.131,.956),exposed);
    AO=.837+.13*exposed;
    float rim=smoothstep(.011,.97,dot(-VIEW,mat3(VIEW_MATRIX)*vec3(-.771,.318,.551)));
    BACKLIGHT=pigment*vec3(.39,.45,.119)*(.48+.41*rim);
    ALPHA=opacity;
    ALPHA_SCISSOR_THRESHOLD=mix(.16,.34,order);
    ROUGHNESS=.939;
}
