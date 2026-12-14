shader_type spatial;
render_mode unshaded,cull_disabled;
uniform sampler2D clocks:source_color,filter_linear;
uniform bool bank=false;
void fragment(){
 vec2 p=(UV-.5)*vec2(bank?.505:.351,bank?.101:.117);
 float dx=bank?mod(p.x+.0505,.101)-.0505:abs(p.x)-.073;
 if(length(vec2(dx,p.y))>(bank?.037:.0567))discard;
 ALBEDO=texture(clocks,UV).rgb;
}
