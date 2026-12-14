shader_type spatial;
render_mode cull_disabled;
#include "res://Art/Beads.gdshaderinc"
#include "res://Art/LocalLight.gdshaderinc"
#include "res://Art/Lacquer.gdshaderinc"
#include "res://Art/Bonnet.gdshaderinc"
instance uniform bool driver_view=false;
varying vec3 object_normal;
uniform vec2 crush=vec2(0.);
uniform sampler2D stripe_map : source_color,filter_linear_mipmap_anisotropic,repeat_disable;
uniform vec4 corners=vec4(0.);
uniform vec3 enamel : source_color = vec3(1.,.742,.024);
varying vec3 pos;
// Object-space noise with elongated cells for transferred paint and fractured edges.
float abrasionNoise(vec2 x){
    vec2 k=floor(x);
    vec2 f=fract(x);f=f*f*(3.-2.*f);
    return mix(mix(beadHash(k).x,beadHash(k+vec2(1.,0.)).x,f.x),
               mix(beadHash(k+vec2(0.,1.)).x,beadHash(k+vec2(1.)).x,f.x),f.y);
}
void vertex(){pos=VERTEX;object_normal=NORMAL;}
void fragment(){
 // The donor body closes the entire greenhouse with a painted deck. In the
 // shared cockpit instance, keep only the skin forward of the scuttle.
 if(driver_view && UV.y> -1.286)discard;
 // Stable peel and metallic flecks, anchored to the panel below the moving water.
 vec2 panel=vec2(pos.x+pos.z*.704,pos.y-pos.z*.651);
 float scale=length(fwidth(panel));
 float fine=1.-smoothstep(.001,.005,scale);
 float peel=1.-smoothstep(.004,.014,scale);
 vec2 rnd=beadHash(floor(panel*944.)).rg-.5;
 vec2 ripple=vec2(abrasionNoise(panel*147.),abrasionNoise(panel*147.+.57))-.5;
 vec2 delta=peel*ripple*.00064+fine*rnd*.00037;
 NORMAL=normalize(NORMAL+vec3(delta,0.));
 float flake=.5+rnd.x*fine;
 float a=smoothstep(.02,.96,dot(NORMAL,VIEW));
 float cavity=mix(.196,1.,COLOR.r);
 float dirt=abrasionNoise(panel*vec2(16.,3.4));
 float dust=(1.-smoothstep(.14,.66,pos.y))*(.009+.031*dirt*dirt+.009*flake);
 dust+=.008*(1.-smoothstep(.44,.85,pos.y))*smoothstep(.45,.93,dirt);
 vec3 undercoat=mix(vec3(.347,.288,.194),vec3(.682,.622,.438),a);
 ALBEDO=mix(enamel*undercoat*(.97+.06*flake),vec3(.09,.073,.045),dust)*cavity;
 AO=cavity;AO_LIGHT_AFFECT=.32;
 ROUGHNESS=.116+.024*flake+dust;
 METALLIC=.064+.04*(1.-a);
 CLEARCOAT=1.;
 CLEARCOAT_ROUGHNESS=.018+dust*.36+delta.y*.8;
 SPECULAR=.327;
 float pigment=1.;
 // The inner return is a dark wheel tub. Treat it as flocked fabric,
 // including the rolled lip where the stamped skin curls under.
 if(coachwork && abs(UV2.x)>.4){
    bool rear=UV.y>0.;
    vec2 axle=rear?vec2(.955,.36):vec2(-1.498,.348);
    vec2 radial=vec2(UV.y,UV2.y)-axle;
    float arch=length(radial);
    float seat=rear?.427:.409;
    float recess=(1.-smoothstep(seat-.014,seat+.023,arch))*(1.-smoothstep(.863,.941,abs(UV2.x)));
    recess=max(recess,(1.-smoothstep(-.76,-.12,object_normal.y))*(1.-smoothstep(seat,seat+.049,arch)));
    ALBEDO=mix(ALBEDO,vec3(.0026,.0031,.004),recess);
    ROUGHNESS=mix(ROUGHNESS,.93,recess);
    SPECULAR*=1.-recess;
    METALLIC*=1.-recess;
    CLEARCOAT*=1.-recess;
    pigment*=1.-recess;
 }
 if(coachwork&&UV.y<-.91&&UV.y> -2.33&&abs(UV.x)<.64&&pos.y>.47){
    panelFinish(UV,cavity,ALBEDO,ROUGHNESS,METALLIC,CLEARCOAT,CLEARCOAT_ROUGHNESS);
    pigment=1.-smoothstep(.17,.257,ROUGHNESS);
 }
 if(coachwork&&abs(UV2.x)>.755&&UV.y> -1.04&&UV.y<.48){
    float z=UV.y;
    float y=UV2.y;
    // The paint carries both the vinyl and the door gap. Independent decal
    // geometry used to emerge from the flanks in raking sunlight.
    float u=(z+.89017)/1.18167;
    vec2 coord=vec2(UV2.x<0.?u:1.-u,.62-(y-.28086)*1.721);
    vec3 ink=texture(stripe_map,coord).rgb;
    float border=max(abs(coord.x-.5)*1.18167-.5908,abs(y-.3506)-.06973);
    float mark=aperture(border,max(.0008,.54*fwidth(border)));
    vec3 vinyl=mix(vec3(.003,.004,.0055),enamel*vec3(.81,.91,.42),ink.r);
    ALBEDO=mix(ALBEDO,vinyl*cavity,mark);
    ROUGHNESS=mix(ROUGHNESS,.293,mark);
    METALLIC=mix(METALLIC,.106,mark);
    CLEARCOAT*=1.-.72*mark;
    float front=-.941+.064*smoothstep(.712,.814,y)+.041*(1.-smoothstep(.203,.414,y));
    float back=.301+.064*smoothstep(.414,.698,y)-.052*smoothstep(.694,.824,y);
    float seam=roundedSlot(vec2(max(front-z,z-back),max(.215-y,y-.821)),.093);
    float w=max(.0005,.58*fwidth(seam));
    float gap=aperture(abs(seam)-.0017,w)*min(1.,.0027/w);
    ALBEDO=mix(ALBEDO,vec3(.002),gap);
    CLEARCOAT*=1.-gap;
    AO*=1.-.7*gap;
 }
 // Flush filler flap in the right front haunch. Antialias in millimetres
 // and roll both edges into the gap before evaluating the reflected ray.
 if(coachwork&&UV2.x>.835&&UV.y<-.995&&UV.y> -1.29){
    vec2 rel=vec2(UV.y+1.144,UV2.y-.748);
    float edge=length(rel)-.077;
    float aa=clamp(.58*fwidth(edge),.00022,.013);
    float gap=aperture(abs(edge)-.00128,aa)*min(1.,.00189/aa);
    vec2 outward=rel/max(.001,length(rel));
    vec3 bevel=mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX)*vec3(0.,outward.y,-outward.x);
    float lip=exp(-pow(abs(abs(edge)-.0021)/(.0011+aa),2.));
    NORMAL=normalize(NORMAL+.135*lip*sign(-edge)*bevel*min(1.,.002/aa));
    ALBEDO=mix(ALBEDO,vec3(.002),gap);
    CLEARCOAT*=1.-gap;
    ROUGHNESS+=.34*gap;
 }
 if(coachwork&&UV.y>1.76){
    // Both gaps lie on the original, continuously curved panel. Integrate a
    // narrow gap over a pixel footprint to avoid flicker in the chase view.
    float x=abs(UV2.x);
    float y=UV2.y;
    float low=y-.534-.019*x*x;
    float hi=y-.769-.021*x*x;
    float dist=min(abs(low),abs(hi));
    float w=clamp(fwidth(low)*.53,.0003,.014);
    float gap=(1.-smoothstep(max(0.,.00155-w),.00155+w,dist))*min(1.,.0021/w);
    gap*=smoothstep(1.83,1.956,UV.y)*(1.-smoothstep(.804,.858,x));
    ALBEDO=mix(ALBEDO,vec3(.005,.003,.002),.986*gap);
    CLEARCOAT*=1.-gap;
    ROUGHNESS+=.35*gap;
    AO*=1.-.72*gap;
 }
 float damage=pos.z>0.?crush.x:crush.y;
 damage*=smoothstep(.85,1.86,abs(pos.z));
 float side=pos.z>0.? (pos.x>0.?corners.x:corners.y):(pos.x>0.?corners.z:corners.w);
 damage+=side*smoothstep(.44,.82,abs(pos.x));
 if(damage>.003){
    vec3 bent=normalize(cross(dFdx(VERTEX),dFdy(VERTEX)));
    NORMAL=normalize(mix(NORMAL,faceforward(bent,-VIEW,bent),smoothstep(.012,.21,damage)*.85));
    // Use the two rail folds as contact bands. Break the transfer up into
    // directional scratches and small chips, weighted towards the struck corner.
    vec2 uv=vec2(pos.x+pos.z*.82,pos.y);
    float corner=pos.z>0.?corners.x-corners.y:corners.z-corners.w;
    float bias=clamp(.68+pos.x*corner*3.45,.05,1.);
    float edge=abrasionNoise(uv*vec2(7.,21.));
    uv.y+=.007*edge+.022*sin(3.1*uv.x)+.018*pos.x;
    float trace=abrasionNoise(uv*vec2(3.8,280.));
    float chips=abrasionNoise(uv*vec2(86.,111.));
    float scars=abrasionNoise(uv*vec2(8.9,580.));
    float height=min(abs(uv.y-.45),abs(uv.y-.68));
    float band=1.-smoothstep(.014,.139,height);
    float density=trace*.29+chips*.19+scars*.25+edge*.27+.24*band;
    float abrasion=smoothstep(.58,.79,density)*smoothstep(.026,.151,damage*bias)*smoothstep(.19,.36,pos.y)*(1.-smoothstep(.68,.81,pos.y));
    vec3 primer=mix(vec3(.029,.027,.021),vec3(.39,.36,.31),smoothstep(.72,.93,density));
    ALBEDO=mix(ALBEDO,primer,abrasion);
    ROUGHNESS+=.39*abrasion;
    CLEARCOAT*=1.-abrasion;
 }
 EMISSION=vec3(.54,.63,.73)*enamelWater(pos,object_normal,mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX),NORMAL,ROUGHNESS,CLEARCOAT_ROUGHNESS);
 vec3 origin=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
 vec3 beam=normalize(mat3(INV_VIEW_MATRIX)*reflect(-VIEW,normalize(NORMAL)));
 vec4 bounce=trace_environment(origin,mat3(INV_VIEW_MATRIX)*(-VIEW),beam,ROUGHNESS,CLEARCOAT_ROUGHNESS);
 bounce.rgb=near_trim(origin,beam,bounce.rgb,length(fwidth(beam))*.55);
 // A neutral varnish sits above the pigmented coat. Keep the resolved scenery
 // independent of metalness and attenuate the layer underneath.
 float view_cos=clamp(dot(VIEW,normalize(NORMAL)),0.,1.);
 float f=.054+.946*pow(1.-view_cos,5.);
 float intact=CLEARCOAT*pigment*(1.-smoothstep(.1,.54,damage));
 float layer=bounce.a*intact;
 // Keep a neutral dielectric reflection. Compress just the high-energy
 // cloud lobe where it used to turn broad upper panels milky.
 float up=clamp(beam.y*1.86,0.,1.);
 float peak=dot(bounce.rgb,vec3(.21,.72,.07));
 bounce.rgb*=1.-pigment*up*.285*smoothstep(.28,1.44,peak)*(1.-smoothstep(2.,4.8,peak));
 vec3 wn=mat3(INV_VIEW_MATRIX)*NORMAL;
 ALBEDO*=mix(vec3(1.),base_lobe(enamel,wn,view_cos,cavity,ray_cover),intact)*(1.-layer*f*.89);
 RADIANCE=vec4(bounce.rgb*mix(.39,.912,pigment),bounce.a);
 EMISSION+=lacquer_return(bounce.rgb,enamel,f,up,flake)*layer*mix(.67,1.,cavity);
 CLEARCOAT*=mix(.48,.74,pigment);
}
