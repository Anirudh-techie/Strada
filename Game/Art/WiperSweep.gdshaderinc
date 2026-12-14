uniform float phase=0.;
// track = pivot.xy, inner and outer rubber radius
// sweep = rest angle, arc, fraction at reversal, current angle
uniform vec4 track_a;
uniform vec4 track_b;
uniform vec4 sweep_a;
uniform vec4 sweep_b;
uniform vec2 motor=vec2(.74,2.);
uniform float wiping=0.;
// Invert the exact rocker trajectory on the glazing plane. A value above
// one in phase records a completed stroke; the first upward pass starts
// with an untouched pane. Track both forward and return passes.
vec4 wipe(vec2 point,vec4 track,vec4 sweep){
 vec2 v=point-track.xy;
 float r=length(v);
 if(r<track.z-.008||r>track.w+.019)return vec4(4.,0.,0.,0.);
 float theta=atan(v.y,v.x);
 float a=(theta-sweep.x)/sweep.y;
 if(a<-.025||a>1.035)return vec4(4.,0.,0.,0.);
 float t=acos(clamp(1.-2.*a,-1.,1.))/PI;
 float forward=sweep.z*t;
 float back=1.-(1.-sweep.z)*t;
 float u=fract(phase);
 float last=u<forward?back-1.:(u<back?forward:back);
 float elapsed=(u-last)/max(.4,motor.x)+(last<0.?motor.y:0.);
 float touched=step(0.,a)*step(a,1.)*step(track.z,r)*step(r,track.w);
 if(phase<1.&&last<0.)touched=0.;
 float since=mix(4.,elapsed,touched);
 float sign_arm=u<sweep.z?1.:-1.;
 float along=sign_arm*(theta-sweep.w)*r;
 float pressure=smoothstep(.011,.135,sin(PI*(sweep.w-sweep.x)/sweep.y));
 // Broken rivulets along the advancing edge, with a thin residual wake.
 float wetness=.5+.32*sin(337.*r+2.1*sin(122.*r)+3.*u)+.18*sin(915.*r);
 float head=smoothstep(track.z,track.z+.022,r)*(1.-smoothstep(track.w-.009,track.w+.002,r));
 float strip=along-.0051-.0022*wetness;
 float ridge=(1.-smoothstep(.00029,.0012+.0041*wetness,abs(strip)))*head*pressure;
 float endRidge=1.-smoothstep(.0009,.006,abs(r-track.w-.0017));
 float beadLine=1.-smoothstep(.0004,.0049,abs((a-1.)*r*sweep.y-.0018));
 float deposited=(endRidge+.74*beadLine)*smoothstep(0.,.12,a)*(1.-smoothstep(1.,1.032,a));
 deposited*=step(0.,last+floor(phase))*smoothstep(.2,.89,wetness+.24*sin(theta*92.));
 float grains=.54+.27*sin(2239.*r+2.8*sin(376.*r))+.19*sin(1283.*r);
 float streak=exp(-elapsed*6.3)*grains*grains*touched;
 streak*=.73+.27*sin(r*80.+1.8*sin(319.*r)+theta*3.);
 return vec4(since,ridge,streak,deposited);
}
