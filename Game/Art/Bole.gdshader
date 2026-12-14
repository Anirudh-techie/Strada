shader_type spatial;
#include "res://Art/BranchFade.gdshaderinc"
uniform float native_height;
render_mode cull_disabled;
uniform sampler2D bark : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D grain : hint_normal,filter_linear_mipmap,repeat_enable;
varying vec3 p;
varying vec3 w;
varying float fade;
void vertex(){
    p=VERTEX;
    w=abs(NORMAL);
    fade=switch_distance(MAIN_CAM_INV_VIEW_MATRIX[3].xyz,MODEL_MATRIX[3].xyz,native_height);
    if(fade>=.99999)VERTEX*=0.;
}
void fragment(){
    if(branch_order(FRAGCOORD.xy)<fade)discard;
    vec2 a=p.xy*vec2(.79,.58);
    vec2 b=p.zy*vec2(.79,.58);
    float f=smoothstep(.21,.78,w.x);
    vec3 surface=mix(texture(bark,a).rgb,texture(bark,b).rgb,f);
    vec2 texture_n=mix(texture(grain,a).xy,texture(grain,b).xy,f)-.5;
    vec3 t=normalize(mat3(VIEW_MATRIX)*vec3(0.,1.,0.));
    vec3 r=cross(t,NORMAL);
    NORMAL=normalize(NORMAL+.79*(texture_n.x*r+texture_n.y*cross(NORMAL,r)));
    float roots=1.-smoothstep(.1,1.93,p.y+2.1*surface.g);
    vec3 lichen=mix(vec3(.76,.722,.721),vec3(.366,.462,.22),roots*.97);
    ALBEDO=surface*lichen*(.76+.31*smoothstep(.1,3.1,p.y))*(1.-.22*smoothstep(5.,13.,p.y));
    ROUGHNESS=.893;SPECULAR=.18;
}
