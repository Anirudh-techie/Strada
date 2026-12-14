shader_type spatial;
render_mode unshaded,cull_disabled,depth_draw_opaque,fog_disabled;
uniform sampler2D rear : source_color, filter_linear,repeat_disable;
void fragment(){
 vec2 uv=UV-.5;
 vec2 d=abs(uv)*vec2(253.,77.)-vec2(111.5,23.5);
 float edge=15.-length(max(d,vec2(0.)))-min(0.,max(d.x,d.y));
 if(edge<0.)discard;
 vec2 v=uv*vec2(-1.035,1.08)*(1.+.064*dot(uv,uv))+.5;
 vec3 view=texture(rear,v).rgb*vec3(.53,.61,.68);
 vec3 casing=vec3(.006,.007,.009)+vec3(.031)*exp(-abs(edge-1.)*1.7)*(1.-UV.y);
 view+=.075*pow(1.-UV.y,3.)*vec3(.82,.89,1.);
 view*=smoothstep(3.5,6.,edge);
 ALBEDO=mix(casing,view,smoothstep(4.,4.5,edge));
}
