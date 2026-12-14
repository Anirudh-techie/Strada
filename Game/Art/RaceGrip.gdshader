shader_type spatial;
#include "res://Art/CabinBounce.gdshaderinc"
uniform sampler2D grain:hint_normal,filter_linear_mipmap_anisotropic,repeat_enable;
uniform vec3 stripe:source_color;
varying vec3 along;
void vertex(){
    along=mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX)*vec3(-VERTEX.y,VERTEX.x,0.);
}
void fragment(){
    // UV lengths in metres. The pile and the rubbed-in thumb pads both
    // stay locked to the hide when the wheel rotates.
    // Keep the coarse nap under the first mip transition at 1080p.
    // Whole wraps prevent a visible seam at the outer edge of the right grip.
    vec2 st=UV*vec2(1.,.124);
    vec2 nap=texture(grain,st+.257).rg-.5;
    vec2 pore=texture(grain,st*2.+.526).rg-.5;
    vec2 velvet=texture(grain,st*5.+.153).rg-.5;
    float fold=abs(UV.y*TAU-2.204);
    float seam=1.-smoothstep(.012,.121,fold);
    float inset=1.-smoothstep(.007,.063,abs(fold-.171));
    float center=abs(UV.x-.25)*1.012;
    float aa=clamp(.6*fwidth(center),.00008,.001);
    float marker=1.-smoothstep(.006-aa,.006+aa,center);
    float bound=1.-smoothstep(.00013,.00062+aa,abs(center-.0063));
    float band=1.-smoothstep(.001,.0044,abs(abs(sin(TAU*UV.x))-.607));
    float palm=1.-smoothstep(.2,.59,abs(sin(TAU*UV.x)-.121));
    vec3 t=normalize(along-dot(along,NORMAL)*NORMAL);
    vec3 b=cross(NORMAL,t);
    vec2 relief=(nap*.22+pore*.63+velvet*.61)*(1.-palm*.37-marker*.46);
    relief.y-=.103*sign(UV.y*TAU-2.204)*seam;
    NORMAL=normalize(NORMAL+t*relief.x+b*relief.y);
    float brush=clamp(.98+nap.x*2.23+pore.y*2.04+velvet.x*1.65,.43,1.65);
    float fuzz=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),2.69);
    vec3 black=vec3(.015,.016,.017)*(1.-.27*palm)+vec3(.021,.023,.024)*fuzz;
    ALBEDO=mix(black*brush,stripe*(.93+pore.y*.43),marker);
    ALBEDO*=max(.096,1.-.59*seam-.24*inset-.58*bound-.64*band);
    ROUGHNESS=clamp(.832-.119*palm+.29*nap.x-.178*marker,.51,.93);
    SPECULAR=.148+.048*palm+.067*marker;
    RIM=.168-.06*marker;
    RIM_TINT=.83;
    AO=1.-.59*seam-.27*inset-.42*bound-.37*band;
    AO_LIGHT_AFFECT=.67;
    EMISSION=interior_light(cabin_frame()*INV_VIEW_MATRIX,VERTEX,VIEW,NORMAL,ROUGHNESS,0.,AO)*.66;
}
