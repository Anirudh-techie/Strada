shader_type spatial;
render_mode cull_disabled;
uniform sampler2D height_map : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D blocks : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D leaching : source_color,filter_linear_mipmap,repeat_enable;
uniform sampler2D relief : hint_normal,filter_linear_mipmap_anisotropic,repeat_enable;
void fragment(){
 vec2 t=vec2(UV.x,1.-UV.y);
 // Two samples of the scanned heightfield resolve recessed mortar on the
 // receding face. Fall back to filtered normals further down the road.
 vec2 dx=dFdx(t),dy=dFdy(t);
 float close=1.-smoothstep(9.,34.,length(VERTEX));
 vec2 ray=vec2(dot(TANGENT,VIEW),-dot(BINORMAL,VIEW))/max(.26,abs(dot(NORMAL,VIEW)));
 ray*=close*(.056/3.4);
 float first=textureGrad(height_map,t,dx,dy).r;
 float second=textureGrad(height_map,t+ray*(first-.83),dx,dy).r;
 t+=ray*(mix(first,second,.56)-.83);
 float h=textureGrad(height_map,t,dx,dy).r;
 vec3 stone=textureGrad(blocks,t,dx,dy).rgb;
 vec3 flow=texture(leaching,t*vec2(.83,.16)).rgb;
 float water=texture(leaching,t*vec2(3.7,.32)).g;
 float streak=smoothstep(.07,.42,flow.g+water*.61-.15*t.y);
 float salt=max(smoothstep(.7,.88,t.y+flow.g*.22),1.-smoothstep(.045,.105,t.y));
 float joint=1.-smoothstep(.001,.006,abs(fract(t.x*.25)-.5));
 float moss=smoothstep(.58,.90,t.y+flow.g*.36+water*.21);
 ALBEDO=stone*vec3(.38,.41,.43)*(.48+.73*streak)*(1.-.55*salt)*(1.-.72*joint);
 ALBEDO=mix(ALBEDO,ALBEDO*vec3(.55,.77,.35),moss);
 float recess=1.-smoothstep(.28,.72,h);
 ALBEDO*=1.-.31*recess;
 AO=1.-.48*recess;
 AO_LIGHT_AFFECT=.45;
 NORMAL_MAP=textureGrad(relief,t,dx,dy).rgb;
 NORMAL_MAP_DEPTH=1.18;
 ROUGHNESS=.847-.21*moss;
}
