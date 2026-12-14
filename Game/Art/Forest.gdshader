shader_type spatial;
render_mode cull_disabled,diffuse_lambert_wrap,specular_disabled;
uniform sampler2D needles : source_color,filter_linear_mipmap,repeat_disable;
uniform sampler2D relief : filter_linear_mipmap,repeat_disable;
#include "res://Art/BranchFade.gdshaderinc"
uniform float reach=850.;
varying vec4 tint;
varying vec4 basis_xz;
varying vec2 cover;

void vertex(){
    // Pivot around each trunk, not the view plane. Turning the steering wheel
    // without moving no longer swings all the silhouettes around their centres.
    vec3 delta=MAIN_CAM_INV_VIEW_MATRIX[3].xyz-MODEL_MATRIX[3].xyz;
    float d=length(delta);
    vec2 facing=normalize(delta.xz+vec2(.0001));
    vec2 right=vec2(facing.y,-facing.x)*(MODEL_MATRIX[0].x<0.?-1.:1.);
    basis_xz=vec4(right,facing);
    float width=length(MODEL_MATRIX[0].xyz);
    float height=length(MODEL_MATRIX[1].xyz);
    float phase=dot(MODEL_MATRIX[3].xz,vec2(.058,.093));
    float wind=sin(.97*TIME+phase)+.43*sin(1.81*TIME+phase+VERTEX.y*6.);
    VERTEX.x+=VERTEX.y*VERTEX.y*(.0025*wind*dot(right,vec2(.84,.46))+.032*(fract(phase*31.37)-.5));
    MODELVIEW_MATRIX=VIEW_MATRIX*mat4(vec4(right.x*width,0.,right.y*width,0.),
        vec4(0.,height,0.,0.),vec4(facing.x*height,0.,facing.y*height,0.),MODEL_MATRIX[3]);
    if(d>reach)VERTEX=vec3(0.);
    float exit_fade=1.-smoothstep(.74*reach,reach,d);
    cover=vec2(exit_fade,mix(.245,.177,smoothstep(12.,43.,d/height)));
    float hue=fract(phase*13.291);
    tint=INSTANCE_CUSTOM*vec4(mix(vec3(.91,1.08,1.13),vec3(1.09,1.,.84),hue),1.);
}
void fragment(){
    vec4 tex=texture(needles,UV);
    ALPHA=tex.a*step(branch_order(FRAGCOORD.xy),cover.x);
    ALPHA_SCISSOR_THRESHOLD=cover.y;
    vec4 field=texture(relief,UV);
    vec2 n=field.rg*2.-1.;
    float nz=sqrt(max(.02,1.-dot(n,n)));
    vec2 xz=basis_xz.xy*n.x+basis_xz.zw*nz*.74;
    NORMAL=normalize(mat3(VIEW_MATRIX)*vec3(xz.x,.29+.85*n.y,xz.y));
    float high=1.-smoothstep(.13,.99,UV.y);
    vec3 pigment=tex.rgb*tint.rgb*mix(.91,2.31,high);
    // The relief map stores density in the hollows between branch layers.
    float bud=smoothstep(.36,.91,field.b)*smoothstep(.29,.83,field.a);
    vec3 growth=mix(vec3(.82,.839,.91),vec3(1.26,1.21,.83),bud);
    ALBEDO=pigment*growth*(.795+.391*field.b);
    AO=.14+.86*field.a;
    BACKLIGHT=pigment*vec3(.283,.37,.095)*(.49+.95*bud)*field.a;
    ROUGHNESS=.94;
}
