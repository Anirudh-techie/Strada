shader_type spatial;
render_mode cull_disabled;
uniform sampler2D grain : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D pores : hint_normal,filter_linear_mipmap_anisotropic,repeat_enable;
void fragment(){
 vec2 st=UV*vec2(1.2,1.2);
 vec3 cement=texture(grain,st).rgb;
 float stain=texture(grain,st*vec2(5.,.36)).r;
 float a=max(.001,fwidth(UV.x));
 float s=fract(UV.x+.5)-.5;
 float joint=clamp((.004-abs(s))/a+.5,0.,1.);
 float soot=(1.-smoothstep(.02,.086,UV.y))*.33;
 ALBEDO=mix(vec3(.176,.16,.141),vec3(.39,.37,.327),smoothstep(.08,.39,cement.g+stain*.29))*(1.-soot-.59*joint);
 ROUGHNESS=.76+.16*stain;
 NORMAL_MAP=texture(pores,st).rgb;
 NORMAL_MAP_DEPTH=.63;
}
