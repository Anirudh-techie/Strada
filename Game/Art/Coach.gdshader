shader_type spatial;
render_mode cull_disabled;
#include "res://Art/CabinBounce.gdshaderinc"
uniform sampler2D grain:hint_normal,filter_linear_mipmap_anisotropic,repeat_enable;
uniform vec3 dye:source_color=vec3(.13,.13,.14);
uniform float metal=0.;
varying vec3 local;
void vertex(){local=VERTEX;}
void fragment(){
 vec2 st=vec2(local.x+local.z*.495,local.y-local.z*.78);
 vec2 broad=texture(grain,st*.52).rg-.5;
 vec2 fine=texture(grain,st*2.98).rg-.5;
 vec2 nap=texture(grain,st*1.08).rg-.5;
 vec3 axis=normalize(mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX)*vec3(.68,.48,.597));
 vec3 x=cross(NORMAL,axis);
 vec3 y=cross(NORMAL,x);
 float cavity=clamp(COLOR.r,.09,1.);
 vec2 emboss=broad*.49+nap*.67+fine*.78;
 vec2 cut=texture(grain,vec2(st.x*.058,st.y*4.5)).rg-.5;
 float hairline=clamp(cut.x*1.83,-.28,.29);
 vec2 bump=mix(emboss,vec2(0.,hairline*.18),metal);
 NORMAL=normalize(NORMAL+bump.x*x+bump.y*y);
 ALBEDO=dye*(1.+mix(.76*nap.x+.88*fine.x+.45*broad.y,hairline,metal))*mix(.43,1.,cavity);
 METALLIC=metal;
 ROUGHNESS=clamp(.54+.71*nap.x+.56*fine.x+.36*broad.x-metal*.167,.28,.78);
 AO=cavity;AO_LIGHT_AFFECT=.44;
 SPECULAR=.34;RIM=.084*(1.-metal);RIM_TINT=.8;
 EMISSION=interior_light(cabin_frame()*INV_VIEW_MATRIX,VERTEX,VIEW,NORMAL,ROUGHNESS,metal,cavity);
}
