shader_type spatial;
render_mode cull_disabled;
#include "res://Art/CabinBounce.gdshaderinc"
uniform sampler2D grain : hint_normal, filter_linear_mipmap_anisotropic,repeat_enable;
varying vec3 p;
void vertex(){
 p=VERTEX*vec3(length(MODEL_MATRIX[0].xyz),length(MODEL_MATRIX[1].xyz),length(MODEL_MATRIX[2].xyz));
}
void fragment(){
 vec2 st=vec2(p.x+p.z*.48,p.y-p.z*.86);
 vec2 felt=texture(grain,st*.691+vec2(.682,.918)).rg-.5;
 vec2 pore=texture(grain,st*1.87).rg-.5;
 vec2 nap=texture(grain,st*.34+vec2(.35,.62)).rg-.5;
 vec2 fine=texture(grain,st*4.75).rg-.5;
 float rim=pow(1.-clamp(abs(dot(NORMAL,VIEW)),0.,1.),3.);
 float cavity=clamp(COLOR.r,.11,1.);
 float charcoal=clamp(.014+.029*nap.y+.044*pore.x+.03*fine.x+.047*felt.y,.006,.032);
 // Some of the sculpted trim has no UV tangent stream. Perturb the shading
 // frame directly with the brushed nap in a stable local basis.
 vec3 axis=normalize(mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX)*vec3(.73,.57,.423));
 vec3 t=cross(NORMAL,axis);
 vec3 b=cross(NORMAL,t);
 vec2 relief=pore*.94+nap*.34+fine*.51+felt*.37;
 NORMAL=normalize(NORMAL+t*relief.x+b*relief.y);
 float fibre=pow(clamp(1.-abs(dot(NORMAL,VIEW)),0.,1.),3.5);
 ALBEDO=(charcoal*vec3(.927,.976,1.035)+vec3(.014,.016,.019)*rim)*mix(.22,1.,cavity);
 AO=cavity;
 AO_LIGHT_AFFECT=.41;
 EMISSION=vec3(.0017,.002,.0022)*(.65+nap.y+fibre)*cavity;
 ROUGHNESS=clamp(.736+nap.x*.59+felt.x*.49,.599,.91);SPECULAR=.213;
 RIM=.132;RIM_TINT=.73;
 EMISSION+=interior_light(cabin_frame()*INV_VIEW_MATRIX,VERTEX,VIEW,NORMAL,.93,0.,cavity);
}
