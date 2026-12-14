shader_type spatial;
render_mode cull_disabled,depth_draw_never;
#include "res://Art/Beads.gdshaderinc"
#include "res://Art/LocalLight.gdshaderinc"
varying vec3 local;
varying vec3 axis;
void vertex(){local=VERTEX;axis=NORMAL;}
void fragment(){
 float grazing=1.-clamp(abs(dot(NORMAL,VIEW)),0.,1.);
 float edge=smoothstep(.87,1.,UV.y);
 ALBEDO=vec3(.014,.029,.052);
 ROUGHNESS=.077;
 SPECULAR=.74;
 CLEARCOAT=.89;
 CLEARCOAT_ROUGHNESS=.047;
 float bead=enamelWater(-local*vec3(1.,-1.,1.),axis,mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX),NORMAL,ROUGHNESS,CLEARCOAT_ROUGHNESS);
 EMISSION=vec3(.59,.66,.81)*bead;
 ALPHA=clamp(.268+.48*pow(grazing,3.)+.14*edge+bead,0.,.91);
 vec3 origin=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
 vec3 beam=normalize(mat3(INV_VIEW_MATRIX)*reflect(-VIEW,normalize(NORMAL)));
 RADIANCE=trace_environment(origin,mat3(INV_VIEW_MATRIX)*(-VIEW),beam,ROUGHNESS,CLEARCOAT_ROUGHNESS);
}
