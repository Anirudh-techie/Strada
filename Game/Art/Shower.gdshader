shader_type spatial;
render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled,fog_disabled;
uniform float age;
uniform float rain;
uniform vec3 motion;
uniform float cabin;
uniform vec3 bonnet;
uniform vec3 heading;
varying float shade;
varying float softness;
varying float beam;
void vertex(){
 // Vary terminal speed and drift by drop, keeping all paths in world space.
 // Integrate the gust analytically so a changing wind cannot teleport rain.
 vec3 span=vec3(38.,18.,38.);
 vec3 box=MODEL_MATRIX[3].xyz;
 float size=fract(dot(VERTEX,vec3(7.63,17.54,3.295)));
 float jitter=fract(dot(VERTEX,vec3(14.769,9.82,76.12)));
 float layer=fract(dot(VERTEX,vec3(17.632,12.43,73.759)));
 float gust=.874*age+layer*1.53;
 vec3 sway=vec3(.607*sin(gust),.096*sin(gust*.93),.347*cos(gust*1.4));
 vec3 wind=vec3(.96+layer*.43,-5.1-4.9*size,-.36-layer*1.18);
 vec3 p=mod(VERTEX+wind*age+sway-box+span*.5,span)-span*.5;
 vec3 v=wind-motion+vec3(.53*cos(gust),.078*cos(gust*.93),-.425*sin(gust*1.4));
 vec3 ray=normalize(p+vec3(.0001));
 vec3 side=cross(v,ray);
 float angular=length(side);
 side/=max(.0001,angular);
 float dist=length(p);
 float width=.0013+.00192*size+min(dist,14.)*.00051;
 softness=1.-smoothstep(.69,3.39,dist);
 width+=.0062*softness;
 // Exposure of a short shutter. Conserve brightness across subpixel streaks
 // as the car moves and as the closest droplets drift out of focus.
 float shutter=mix(.0043,.0116,jitter);
 VERTEX=p+v*shutter*(UV.y-.5)+side*(UV.x-.5)*width*2.;
 float fade=smoothstep(.42+cabin*1.23,1.19+cabin*1.44,dist)*(1.-smoothstep(9.,18.,dist));
 shade=fade*mix(.041,.289,pow(size,1.48))*(.62+.48*jitter);
 shade*=mix(1.,.39,softness)*(1.-.53*smoothstep(9.,53.,angular));
 // The moving lamps briefly pick out rain in front of the car.
 vec3 light=box+p-bonnet;
 float ahead=dot(light,heading);
 float radial=length(light-heading*ahead);
 beam=smoothstep(.0,1.7,ahead)*(1.-smoothstep(4.,13.,ahead))*(1.-smoothstep(.63,1.82+.28*max(ahead,0.),radial));
}
void fragment(){
 vec2 d=UV-.5;
 float penumbra=exp(-mix(17.,9.,softness)*d.x*d.x-5.8*d.y*d.y)*(1.-smoothstep(.32,.5,abs(d.y)));
 float head=exp(-174.*(d.y-.265)*(d.y-.265));
 ALBEDO=mix(vec3(.524,.639,.774),vec3(.99,1.094,1.19),beam);
 ALPHA=shade*penumbra*rain*(1.+.38*head)*(.94+.28*beam);
}
