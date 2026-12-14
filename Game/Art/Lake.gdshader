shader_type spatial;
render_mode cull_disabled;
varying vec3 p;
void vertex(){p=VERTEX;}
void fragment(){
 vec2 q=p.xz;
 float v=sin(dot(q,vec2(.35,.24))+.56*TIME)+.47*sin(dot(q,vec2(.21,-.57))-.93*TIME);
 float a=sin(q.x*3.15+v+q.y*1.48+2.2*TIME)+.42*sin(q.y*5.36+q.x*2.1+1.3*TIME)+.32*sin(q.y*9.37+v-3.7*TIME);
 float b=cos(q.y*2.1+v+q.x*1.65-1.8*TIME)+.41*cos(q.x*4.32+q.y*8.36+3.1*TIME);
 ALBEDO=mix(vec3(.006,.049,.053),vec3(.009,.103,.115),.54+v*.14);
 NORMAL_MAP=vec3(.5+.022*a,.5+.035*b,1.);
 ROUGHNESS=.13+.03*a;SPECULAR=.31;
}
