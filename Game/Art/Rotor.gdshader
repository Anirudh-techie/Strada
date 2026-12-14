shader_type spatial;
render_mode cull_disabled;
varying vec3 p;
void vertex(){p=VERTEX;}
void fragment(){
 float r=length(p.xz);
 float theta=atan(p.z,p.x);
 float aa=max(fwidth(r),.0003);
 float swept=smoothstep(.107,.122,r);
 float holes=0.;
 for(int k=0;k<4;k++){
    float u=theta*5.09296+float(k)*.162;
    vec2 loc=vec2((fract(u)-.5)*.19635*r,r-.142-float(k)*.022);
    holes=max(holes,clamp((.004-length(loc))/aa+.5,0.,1.));
 }
 float polish=.036*cos(1381.*r)*(1.-smoothstep(.002,.007,aa));
 float spin=cos(12.*theta);
 vec3 hub=mix(vec3(.018,.019,.021),vec3(.148,.133,.092),smoothstep(.018,.023,r)*(.64+.36*spin));
 ALBEDO=mix(hub,vec3(.363,.349,.325)+polish,swept)*(1.-.79*holes)*(.46+.54*COLOR.r);
 ROUGHNESS=.387-.084*swept+polish+.28*holes;
 float sky=(mat3(MODEL_MATRIX)*p).y;
 float well=.77-.51*smoothstep(-.018,.218,sky);
 ALBEDO*=well;AO=well;AO_LIGHT_AFFECT=.42;
 METALLIC=.86;
}
