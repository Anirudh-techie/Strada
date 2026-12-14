shader_type spatial;
render_mode cull_disabled;
uniform float rocker;
uniform vec3 pane_axis=vec3(.602795,.797896,0.);
uniform vec2 hinge;
uniform sampler2D contour : repeat_disable,filter_linear;
float surface_at(vec2 p){
 return textureLod(contour,(100.*p+vec2(68.5,28.5))/vec2(137.,81.),0.).r;
}
void vertex(){
 float c=cos(rocker),s=sin(rocker);
 mat2 spin=mat2(vec2(c,s),vec2(-s,c));
 vec2 q=hinge+spin*VERTEX.xy;
 float d=surface_at(q)+.0008-VERTEX.z;
 vec2 slope=50.*vec2(surface_at(q+vec2(.01,0.))-surface_at(q-vec2(.01,0.)),
                      surface_at(q+vec2(0.,.01))-surface_at(q-vec2(0.,.01)));
 vec2 along=pane_axis.xy;
 vec2 outwards=vec2(along.y,-along.x);
 VERTEX=vec3(q.x,(q.y+pane_axis.z)*along+d*outwards);
 vec2 xy=spin*NORMAL.xy+NORMAL.z*slope;
 NORMAL=normalize(vec3(xy.x,xy.y*along-NORMAL.z*outwards));
}
void fragment(){
 ALBEDO=pow(COLOR.rgb,vec3(2.1));
 ROUGHNESS=UV.x;
 METALLIC=UV.y;
 SPECULAR=.42;
}
