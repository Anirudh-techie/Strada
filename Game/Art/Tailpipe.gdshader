shader_type spatial;
render_mode cull_disabled;
#include "res://Art/LocalLight.gdshaderinc"
void fragment(){
 float angle=clamp(dot(NORMAL,VIEW),0.,1.);
 float buff=sin(175.*UV.x+UV.y*16.);
 vec3 oxide=mix(vec3(.165,.193,.246),vec3(.407,.282,.186),smoothstep(.23,.74,angle));
 ALBEDO=mix(oxide,vec3(.58,.568,.522),smoothstep(.74,.98,angle));
 ROUGHNESS=.23+.018*buff+.122*(1.-angle);
 METALLIC=.94;
 vec3 beam=normalize(mat3(INV_VIEW_MATRIX)*reflect(-VIEW,NORMAL));
 vec3 eye=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
 RADIANCE=trace_environment(eye,mat3(INV_VIEW_MATRIX)*(-VIEW),beam,ROUGHNESS,.198);
 ALBEDO*=.37+.39*angle;
 AO=.42+.31*angle;
}
