shader_type spatial;
render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled;
uniform float age=0.;
uniform float quantity=0.;
uniform float velocity=0.;
uniform vec2 motion=vec2(0.);
uniform float brake=0.;
varying float opacity;
varying float thread;
varying float shade;
varying float scatter;
varying float seed;
void vertex(){
 vec3 id=VERTEX;
 float side=sign(id.y-.5);
 float spread=fract(id.y*2.);
 float depth=fract(dot(id,vec3(121.4,73.91,54.2)));
 float spin=fract(dot(id,vec3(17.44,317.24,82.67)));
 float pass=fract(dot(id,vec3(214.26,4.52,277.21)));
 float front=step(.795,depth);
 // The coarse mist travels behind the rear tyres. A thinner fan is kicked
 // outward by each front tyre. Preserve the direction of travel at release.
 thread=step(.66,pass);
 float life=mix(.31+.112*id.z,.11+.09*spin,thread)*mix(1.,.713,front);
 float t=fract(age/life+id.x*17.);
 float seconds=t*life;
 float spraySpeed=velocity*(.66+id.z*.29);
 float z=seconds*spraySpeed;
 float steer=motion.y*seconds;
 float trail=mix(1.21,-1.24,front);
 float drift=seconds*(1.33*(spread-.3)+.65*(spin-.5)+front*.78);
 float lateral=clamp(steer*(trail+z*.48)-motion.x*seconds,-1.85,1.85);
 float lift=(.69+fract(depth*4.79)*2.71+velocity*.013)*mix(1.,.47,thread)*(1.-front*.27);
 float h=.051+id.x*.063+seconds*(lift-4.902*seconds);
 float swirl=spin*6.28+t*5.17+id.z*.64;
 h+=t*.13*sin(swirl)*(1.-thread);
 drift+=t*.21*cos(swirl)*(1.-thread);
 vec3 centre=vec3(side*(.796+(id.x-.5)*.274+drift)+lateral,h,trail+z);
 float width=mix((.125+.84*t)*(.74+spin*.49),.01+.018*t,thread)*(1.-.33*front);
 vec3 eyeRight=INV_VIEW_MATRIX[0].xyz,eyeUp=INV_VIEW_MATRIX[1].xyz;
 vec3 dir=mat3(MODEL_MATRIX)*vec3(side*((spread-.3)*1.33+.78*front)+motion.y*(trail+.96*z)-motion.x,lift-9.804*seconds,spraySpeed);
 vec2 delta=vec2(dot(dir,eyeRight),dot(dir,eyeUp));
 vec2 axis=delta/max(.002,length(delta));
 vec2 along=axis*(UV.y-.5)*(width+min(.34,length(delta)*.011));
 vec2 across=vec2(axis.y,-axis.x)*(UV.x-.5)*width;
 vec2 plane=along+across;
 VERTEX=centre+transpose(mat3(MODEL_MATRIX))*(eyeRight*plane.x+eyeUp*plane.y);
 float viewer=length(CAMERA_POSITION_WORLD-(MODEL_MATRIX*vec4(centre,1.)).xyz);
 opacity=quantity*pow(1.-t,1.39)*smoothstep(.0,.071,t)*smoothstep(-.04,.18,h)*smoothstep(.6,1.65,viewer);
 shade=.44+.44*smoothstep(1.41,4.35,centre.z)+.09*depth;
 scatter=smoothstep(1.77,2.47,centre.z)*(1.-smoothstep(2.57,4.89,centre.z))*smoothstep(.0,.41,h);
 scatter*=1.-smoothstep(.17,.72,abs(abs(centre.x)-.67));
 seed=spin*6.283+id.z*27.;
}
void fragment(){
 vec2 p=UV*2.-1.;
 float f=max(0.,1.-dot(p,p));
 float eddy=sin(7.8*p.x+seed+.89*sin(7.46*p.y))*sin(6.24*p.y+seed);
 ALBEDO=vec3(.376,.445,.524)*shade+vec3(.61,.033,.004)*scatter*(.126+brake);
 ALPHA=mix(.0154,.165,thread)*f*f*f*opacity*(1.+.58*eddy*(1.-thread));
}
