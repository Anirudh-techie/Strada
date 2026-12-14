shader_type spatial;
render_mode cull_disabled;
varying vec3 object;
void vertex(){object=VERTEX;}
void fragment(){
 vec2 v=vec2(abs(object.x)>.83&&object.z>0.?object.z:object.x,object.z>1.1?object.z:object.y)*vec2(71.,82.);
 vec2 q=fract(vec2(v.x+floor(v.y)*.5,v.y))-.5;
 float d=max(abs(q.x),.548*abs(q.x)+.91*abs(q.y));
 float pixel=max(fwidth(v.x),fwidth(v.y));
 float blur=clamp(pixel*.46,.023,.38);
 float rib=smoothstep(.371-blur,.411+blur,d);
 float lit=.62+.31*sign(q.y)+.07*sign(q.x);
 rib=mix(rib,.22,smoothstep(.29,.86,pixel));lit=mix(lit,.68,smoothstep(.29,.86,pixel));
 AO=.44;SPECULAR=.23;
 ALBEDO=mix(vec3(.0022,.0023,.0027),vec3(.068,.079,.088)*lit,rib);
 METALLIC=.75*rib;
 ROUGHNESS=.58-.23*rib;
}
