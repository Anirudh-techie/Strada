shader_type spatial;
render_mode cull_disabled;
#include "res://Art/LocalLight.gdshaderinc"
void fragment(){
    vec3 incident=mat3(INV_VIEW_MATRIX)*(-VIEW);
    vec3 beam=normalize(mat3(INV_VIEW_MATRIX)*reflect(-VIEW,NORMAL));
    vec3 p=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
    RADIANCE=trace_environment(p,incident,beam,.073,.02);
    ALBEDO=vec3(.735,.812,.859);
    METALLIC=1.;
    ROUGHNESS=.068;
}
