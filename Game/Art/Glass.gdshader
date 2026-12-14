shader_type spatial;
render_mode cull_disabled;
#define WIPER_PANE
instance uniform bool front_pane=false;
#include "res://Art/WiperSweep.gdshaderinc"
#include "res://Art/Beads.gdshaderinc"
#include "res://Art/LocalLight.gdshaderinc"
varying vec3 object_normal;
varying vec3 local;
varying vec3 local_eye;
void vertex(){
 local=VERTEX;object_normal=NORMAL;
 local_eye=(inverse(MODELVIEW_MATRIX)*vec4(0.,0.,0.,1.)).xyz;
}
// The source coupe has a solid greenhouse under the panes. Intersect a second,
// recessed interior in object space to give the seats and cage view parallax.
float tube(vec3 ro,vec3 rd,vec3 a,vec3 b){
 vec3 v=b-a;
 float t=clamp(dot(cross(ro-a,rd),cross(v,rd))/max(.00001,dot(cross(v,rd),cross(v,rd))),0.,1.);
 vec3 u=a+v*t-ro;
 vec3 delta=u-rd*dot(u,rd);
 float shade=clamp(.59-.45*delta.y/.021,.12,1.);
 return step(0.,dot(u,rd))*(1.-smoothstep(.015,.025,length(delta)))*shade;
}
float soft(float d,float span){
 return 1.-smoothstep(-span,span,d);
}
float plane_t(float gap,float speed){
 return clamp(gap/(speed<0.?min(speed,-.0001):max(speed,.0001)),-1.,20.);
}
vec3 interior(vec3 p,vec3 ray){
 float cage=tube(p,ray,vec3(-.54,.829,-1.17),vec3(.54,1.192,-.5));
 cage+=tube(p,ray,vec3(.54,.829,-1.17),vec3(-.54,1.192,-.5));
 cage+=tube(p,ray,vec3(-.608,1.182,-.5),vec3(.608,1.182,-.5));
 vec3 tubing=vec3(.066,.063,.059);
 vec3 colour=vec3(.009,.014,.018)*mix(.33,1.,smoothstep(.52,1.22,p.y));
 bool behind=ray.z>0.;
 if(!behind)colour=mix(colour,tubing,min(1.,cage));

 // Reclined seat backs, curved shoulder bolsters, twin harness slots and
 // red webbing. Occlude the rear cross-brace when seen from the front.
 float reach=plane_t(-.229-.32*(p.y-.94)-p.z,ray.z+.32*ray.y);
 vec3 h=p+ray*reach;
 float x=abs(abs(h.x)-.346);
 float w=.119+.094*(1.-smoothstep(.895,1.069,h.y));
 float edge=x-w;
 float seat=step(.0,reach)*soft(edge,.004)*soft(h.y-1.179+1.7*x*x,.004);
 float bolster=smoothstep(-.083,-.027,edge)*soft(edge+.007,.012);
 float seam=soft(abs(edge+.021)-.001,.002);
 float aperture=length(vec2(max(0.,abs(x-.066)-.009),h.y-.984));
 float surround=soft(aperture-.027,.003);
 float slot=soft(aperture-.019,.003);
 vec3 suede=vec3(.0031,.0056,.0076)+vec3(.009,.012,.014)*bolster;
 suede+=vec3(.017,.015,.011)*seam;
 suede=mix(suede,vec3(.026,.028,.029),surround);
 float web=abs(x-.065-.031*smoothstep(.007,.201,.996-h.y));
 float strap=soft(web-.021,.002)*soft(h.y-.988,.007)*smoothstep(.645,.81,h.y);
 vec3 belt=vec3(.053,.009,.004)*(1.-.31*smoothstep(.008,.018,web));
 belt+=vec3(.019,.014,.003)*soft(abs(web-.016)-.001,.002);
 colour=mix(colour,suede,seat*(1.-slot));
 colour=mix(colour,belt,strap*seat);
 colour*=.61+.61*smoothstep(.639,1.145,h.y);
 if(behind)colour=mix(colour,tubing,min(1.,cage));

 if(front_pane){
    // The binnacle and rim intersect different planes. Their tops remain
    // visible when the view rises above the scuttle and hides the seats.
    float d=plane_t(.836-p.y,ray.y);
    vec3 top=p+d*ray;
    if(d>.0&&top.z>.426&&top.z<1.06&&abs(top.x)<.72){
       float vent=soft(abs(top.z-.786)-.021,.006)*soft(abs(top.x)-.501,.007);
       float slat=smoothstep(-.58,.84,sin(top.x*429.));
       float stitch=soft(abs(top.z-.567)-.002,.003);
       colour=vec3(.018,.022,.027)*(.48+.61*smoothstep(.467,.88,top.z));
       colour*=1.-(.72-.29*slat)*vent;
       colour+=vec3(.016,.010,.004)*stitch;
    }
    float hood=plane_t(.531-p.z,ray.z);
    vec3 q=p+ray*hood;
    float pod=length(vec2(q.x-.346,(q.y-.813)*2.08));
    float clock=length(vec2(q.x,q.y-.846));
    float mask=max(soft(pod-.203,.006),soft(clock-.057,.004))*step(.824,q.y)*step(.0,hood);
    float welt=max(soft(abs(pod-.188)-.003,.004),soft(abs(clock-.05)-.003,.003));
    colour=mix(colour,vec3(.009,.012,.016)+vec3(.019,.020,.023)*welt,mask);
    float rim=plane_t(.343-p.z-.283*(p.y-.831),ray.z+.283*ray.y);
    vec3 r=p+ray*rim;
    float section=length(vec2(r.x-.346,(r.y-.831)*1.039))-.176;
    float wheel=soft(abs(section)-.018,.003)*step(.0,rim)*step(.818,r.y);
    vec3 leather=mix(vec3(.002,.004,.006),vec3(.023,.027,.032),smoothstep(.003,.018,section));
    colour=mix(colour,leather,wheel);
    float stalk=plane_t(.312-p.z,ray.z);
    vec3 m=p+ray*stalk;
    float mirror=length(max(abs(vec2(m.x,m.y-1.148))-vec2(.103,.018),vec2(0.)))-.017;
    float stem=soft(abs(m.x)-.018,.002)*step(1.16,m.y);
    colour=mix(colour,vec3(.003,.005,.007)+vec3(.008)*smoothstep(-.01,.002,mirror),max(stem,soft(mirror,.003))*step(.0,stalk));
 }
 return colour;
}
// Fitted edge curves of the warped outer pane. The ceramic dot matrix is
// coverage-filtered as the spacing falls below one on-screen pixel.
float frit(vec3 p){
 vec3 q=p*vec3(-.964,.982,-.993)+vec3(0.,.001,-.205);
 float x=q.x*q.x;
 float s=dot(q.yz,vec2(.602795,.797896));
 float base=-.22672+x*(-.06544+.0412*x);
 float crown=.49909+x*(-.1821+.06082*x);
 float side=.63018+s*(-.08264+s*(.0409-.2013*s));
 float border=min(min(s-base,crown-s),side-abs(q.x));
 float band=(1.-smoothstep(.007,.013,border));
 vec2 st=vec2(q.x,s)*236.;
 float blur=clamp(length(fwidth(st))*.54,.014,.53);
 st.x+=.5*mod(floor(st.y),2.);
 float density=1.-smoothstep(.01,.029,border);
 float dots=soft(length(fract(st)-.5)-.43*density,blur);
 dots=mix(dots,.56*density*density,smoothstep(.159,.46,blur));
 return mix(band,1.,dots*density);
}
void fragment(){
 float glancing=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),4.);
 vec3 tint=vec3(.005,.012,.014);
 if(local.y>.852&&local.z<1.1){
    tint=interior(local,normalize(local-local_eye));
    if(front_pane)tint=mix(tint,vec3(.001,.0014,.0017),frit(local));
    // Defogger tracks on the rear window, filtered to subpixel widths.
    float t=local.y*38.;
    float edge=clamp(fwidth(t)*.50,.006,.48);
    float line=1.-smoothstep(0.,.016+edge,abs(fract(t)-.5));
    float grid=line*.019/(edge+.019)*step(local.z,-.61)*(1.-smoothstep(.46,.57,abs(local.x)));
    tint=mix(tint,vec3(.086,.055,.041),grid);
 }
 ALBEDO=tint*COLOR.r;
 METALLIC=.057;
 ROUGHNESS=.063;
 SPECULAR=.51;
 CLEARCOAT=.48+.49*glancing;
 CLEARCOAT_ROUGHNESS=.049;
 EMISSION=tint*.29+vec3(.54,.63,.73)*enamelWater(local,object_normal,mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX),NORMAL,ROUGHNESS,CLEARCOAT_ROUGHNESS);
 vec3 origin=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
 vec3 beam=normalize(mat3(INV_VIEW_MATRIX)*reflect(-VIEW,normalize(NORMAL)));
 vec4 bounce=trace_environment(origin,mat3(INV_VIEW_MATRIX)*(-VIEW),beam,ROUGHNESS,CLEARCOAT_ROUGHNESS);
 bounce.rgb=near_trim(origin,beam,bounce.rgb,length(fwidth(beam))*.55);
 RADIANCE=bounce;
 EMISSION+=bounce.rgb*bounce.a*(.031+.081*glancing);
}
