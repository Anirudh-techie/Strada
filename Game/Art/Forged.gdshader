shader_type spatial;
render_mode cull_disabled;
#include "res://Art/LocalLight.gdshaderinc"
varying vec3 hub;
void vertex(){hub=VERTEX;}
void fragment(){
    float r=length(hub.xz);
    float footprint=max(.00012,fwidth(r));
    float machine=(1.-smoothstep(.0003,.00126,footprint))*cos(3213.*r);
    float lip=smoothstep(.239,.248,r);
    float occlusion=mix(.31,1.,COLOR.r)*(1.-.411*smoothstep(.12,.268,(mat3(MODEL_MATRIX)*hub).y));
    float face=abs(dot(VIEW,NORMAL));
    ALBEDO=mix(vec3(.078,.091,.111),vec3(.193,.206,.227),.45*lip+.31*face);
    ALBEDO*=occlusion*(1.+.061*machine);
    ROUGHNESS=.272-.061*lip+.011*machine;
    AO=occlusion;
    METALLIC=.87;
    CLEARCOAT=.26;
    CLEARCOAT_ROUGHNESS=.18;
    vec3 beam=normalize(mat3(INV_VIEW_MATRIX)*reflect(-VIEW,NORMAL));
    vec3 p=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
    vec4 light=trace_environment(p,mat3(INV_VIEW_MATRIX)*(-VIEW),beam,ROUGHNESS,.27);
    RADIANCE=vec4(light.rgb*occlusion,.71*light.a);
}
