shader_type spatial;
render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled,fog_disabled;
uniform sampler2D scene : hint_screen_texture, filter_linear,repeat_disable;
#include "res://Art/WiperSweep.gdshaderinc"
uniform vec2 fracture=vec2(0.);
uniform float fracture_size=0.;
uniform float age=0.;
uniform float rain=0.;
uniform float soaked=0.;
uniform vec2 advection=vec2(0.);
uniform vec2 air_shear=vec2(0.);
uniform vec2 mist_offset=vec2(0.);
uniform float speed=0.;
vec3 seed(vec2 xy){
 vec3 p=fract(xy.xyx*vec3(.1837,.1234,.1121));
 p+=dot(p,p.zyx+37.201);
 return fract((p.xxy+p.yzz)*p.zyx);
}
float cracks(vec2 q){
 float r=length(q);
 if(r>fracture_size||fracture_size<.001)return 0.;
 float theta=atan(q.y,q.x)/TAU+.5;
 float a=theta*17.;
 float ray=floor(a);
 vec3 h=seed(vec2(ray,13.6));
 float side=fract(a)-(.22+.43*h.z);
 float wav=sin(r*228.+h.x*16.)*.017+sin(r*97.+h.y*8.)*.061;
 float line=r*abs(side+wav)*.37;
 float main=(1.-smoothstep(.00018,.00131,line))*(1.-smoothstep(.64,1.,r/(fracture_size*(.29+.71*h.y))));
 float ring=fract((r+side*.013+.0014*sin(a*24.))*37.);
 float web=(1.-smoothstep(.006,.034,abs(ring-.5)))*(1.-smoothstep(.027,.164,r))*step(.27,h.x);
 return min(1.,main+web+(1.-smoothstep(.003,.019,r))*.92);
}
// Angular separation is intentionally exaggerated at the meniscus to
// preserve a faint prismatic glint after the temporal resolve at 1080p.
vec3 prism(vec2 uv,vec2 split){
 return vec3(textureLod(scene,uv-split,0.).r,
             textureLod(scene,uv,0.).g,
             textureLod(scene,uv+split,0.).b);
}
// A cap in a staggered lattice. Leave a margin for the whole moving cap
// even under full wind pressure so no droplet is cut at a cell boundary.
vec4 bead(vec2 point,float spacing,float trail,float since){
 // Long cells are static in glass space. Only the drop inside the cell changes
 // shape. Changing the lattice with speed would cause jumps under braking.
 float height=trail>.9?2.48:(trail>.5?1.54:1.);
 vec2 g=point*spacing;
 vec2 fw=fwidth(g);
 g.y/=height;
 g.y+=fract(floor(g.x)*.6180339)*4.8;
 vec2 cell=floor(g);
 vec3 id=seed(cell);
 float life=fract(age*(.143+.237*id.z)+id.x);
 float big=smoothstep(.43,.97,id.x);
 float pull=trail*big;
 float grow=smoothstep(.0,.136,life)*(1.-smoothstep(.836,1.,life));
 grow*=smoothstep(.91*id.y,.91*id.y+.086,soaked);
 grow*=mix(1.,smoothstep(.019+id.z*.751,.103+id.z*.751,since*(.214+rain*.94+speed*.23)),wiping);
 float radius=(.065+.153*big)*grow;
 vec2 r=fract(g)-.5;
 float drive=abs(air_shear.y);
 float tear=smoothstep(.016+.071*(1.-big),1.14-.45*big+.28*(1.-trail),drive);
 float drag=pull*tear*(.69+.31*id.z);
 r.x-=(id.y-.5)*(.63-.29*big);
 r.y-=(id.z-.5)*(.58-.47*big);
 r.y*=height;
 // Release threshold varies with the contact patch. The moving head rounds
 // off while a narrowing tail clings upstream. A little liquid stays pinned.
 float forward=air_shear.y<0.?-1.:1.;
 r.y*=forward;
 float lateral=clamp(air_shear.x/(.203+drive),-.216,.216)*tear*trail;
 r.x-=r.y*lateral;
 r.x+=.021*sin(life*6.+id.z*12.+r.y*6.)*pull;
 float rear=1.-smoothstep(-.36,.057,r.y);
 float elong=1.+drag*(.26+rear*2.64);
 r.y=(r.y-.064*drag)/elong;
 r.x*=1.+drag*(.17+rear*.82);
 r.x*=1.+r.y*(-.16+.71*(id.z-.5));
 r.x+=r.y*(id.y-.5)*.26;
 // Uneven pinning around the contact line and a trailing neck under flow.
 float kink=sin(id.x*25.+r.x*18.+r.y*11.)*sin(r.y*21.-id.y*41.);
 r*=vec2(.956+.143*id.z,1.039-.119*id.z)+.063*kink;
 r.y-=.021*big*sin(14.*r.x+6.*id.y);
 float d=length(r);
 float aa=clamp(length(fw)*.413,.005,.16);
 float vis=(1.-smoothstep(radius-aa,radius+aa,d))*smoothstep(.004,max(.021,aa),radius);
 vec2 q=r/max(.015,radius);
 float rr=min(dot(q,q),1.);
 float rim=smoothstep(.54,1.,rr);
 // The surface normal also stretches along the long axis. Preserve
 // dispersion at the irregular edges and avoid round glints on tails.
 q.y=forward*(q.y*inversesqrt(elong)-q.x*lateral);
 return vec4(q*vis,vis,rim*vis);
}
void fragment(){
 float handedness=sign(dFdx(UV.x));
 vec2 p=vec2((UV.x-.5)*2.32+.34,(1.-UV.y)*.98);
 vec4 wA=wipe(p,track_a,sweep_a);
 vec4 wB=wipe(p,track_b,sweep_b);
 float since=min(wA.x,wB.x);
 float crest=max(wA.y,wB.y)*wiping*soaked;
 float wake=(wA.x<=wB.x?wA.z:wB.z)*wiping*soaked;
 float pool=max(wA.w,wB.w)*wiping*soaked;
 // A curved path deflects up and out from the bonnet towards the A-pillars.
 vec2 streamline=p;
 streamline.x=.34+(p.x-.34)/(1.+.34*p.y)+.0024*sin(p.y*28.+p.x*7.);
 vec4 head=bead(streamline-advection,32.,1.,since);
 vec4 second=bead(streamline-advection*.782+vec2(.93,.41),36.,1.,since);
 vec4 large=head+(1.-head.z)*second;
 vec4 medium=bead(streamline-mist_offset+1.8,75.,.63,since);
 vec4 fine=bead(p-.36,139.,.12,since);
 vec4 drop=large+(1.-large.z)*(.927*medium+.61*fine*(1.-medium.z));
 float wet=clamp(drop.z,0.,1.);
 float remnant=clamp(.86*crest+.45*pool+.26*wake,0.,1.);
 if(wet+remnant<.002&&fracture_size<=0.)discard;
 vec2 q=drop.xy/max(.33,wet);
 float r2=min(1.,dot(q,q));
 vec3 normal=normalize(vec3(.814*q*vec2(handedness,1.),sqrt(max(.042,1.-.864*r2))));
 float rim=clamp(drop.w,0.,1.);
 float fresnel=.024+.64*pow(1.-normal.z,3.);
 // Refraction samples distinct wavelengths along the local surface slope.
 // Each element sees an inverted, compressed image of the road and sky.
 vec2 slope=normal.xy*vec2(-.063,.109);
 vec2 offset=slope*(.54+.46*r2)*(.43+.57*large.z);
 float lateral=.022+.114*smoothstep(.18,.92,r2)+.011*large.z;
 vec2 spread=offset*lateral;
 vec2 centre=SCREEN_UV+offset;
 vec3 refracted=prism(centre,spread);
 vec2 reflected=SCREEN_UV+normal.xy*vec2(.182,-.327);
 vec3 sky=textureLod(scene,reflected,0.).rgb;
 vec3 horizon=mix(vec3(.037,.045,.061),vec3(.398,.514,.659),smoothstep(-.116,.31,normal.y));
 vec3 body=refracted*(.931-.412*rim-.236*normal.y);
 vec3 colour=mix(body,.55*sky+horizon,fresnel+.107*rim);
 // Highlights and the lower focused arc disperse in opposite directions.
 // Broad, cool reflections dominate away from the narrow caustic.
 vec2 key=normal.xy-vec2(-.273,.491);
 vec3 keyY=key.y+vec3(-.059,0.,.059);
 vec3 glint=exp(-44.*(key.x*key.x+keyY*keyY));
 vec3 arc=sqrt(r2)+vec3(-.094,0.,.094)-.682;
 vec3 caustic=exp(-66.*arc*arc)*smoothstep(.18,.68,-normal.y);
 colour+=vec3(.88,.949,1.)*(.526*glint+.244*caustic);
 colour+=vec3(.1,.133,.161)*rim*smoothstep(.13,.64,normal.y);
 // A passing lip leaves a short-lived directional film and an uneven
 // ribbon of gathered water. Keep the clear part of the glass achromatic.
 if(remnant>.002){
    vec2 dir=normalize((wA.x<wB.x?p-track_a.xy:p-track_b.xy)+vec2(.00001));
    vec2 bend=dir*vec2(.008,-.013)*(pool+crest)+dir*wake*vec2(.0014,-.0023);
    vec3 water=textureLod(scene,SCREEN_UV+bend,0.).rgb;
    // Preserve the dark blade silhouette through the gathered ribbon.
    // Only the curved edges of the ribbon pick up a bright sky catch.
    water=water*(.98-.29*crest-.21*pool)+vec3(.076,.098,.126)*(1.-.9*crest)*wiping;
    water+=vec3(.158,.197,.224)*crest*(1.-smoothstep(.17,.73,crest));
    colour=mix(water,colour,wet/(wet+remnant));
 }
 ALBEDO=colour;
 float chip=cracks(p-fracture);
 ALBEDO=mix(ALBEDO,vec3(.53,.643,.695),chip);
 ALPHA=clamp(.977*wet+remnant+chip*.89,0.,1.);
}
