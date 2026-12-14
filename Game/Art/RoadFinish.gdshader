shader_type spatial;
render_mode cull_disabled;
#define ROAD_CAR
#include "res://Art/Lacquer.gdshaderinc"
#include "res://Art/Beads.gdshaderinc"
#include "res://Art/LocalLight.gdshaderinc"
uniform vec3 enamel:source_color;
uniform int layer_id; // paint, window, piano black, chrome, mirror
uniform vec2 crush;
uniform vec4 corners;
instance uniform float cowl=5.0;
varying vec3 pos;
varying vec3 outward;
void vertex(){pos=VERTEX;outward=NORMAL;}
void fragment(){
    if(pos.z>cowl)discard;
    float cosine=clamp(dot(normalize(NORMAL),VIEW),0.,1.);
    float f=pow(1.-cosine,5.);
    float ao=.144+.856*COLOR.r;
    vec2 q=vec2(pos.x+pos.z*.516,pos.y-pos.z*.742);
    float grain=(beadHash(floor(q*1270.)).y-.5)*(1.-smoothstep(.0006,.0025,length(fwidth(q))));
    float grime=.031*(1.-smoothstep(.09,.56,pos.y));
    float bend=pos.z<0.?crush.x:crush.y;
    float dent=pos.z<0.?(pos.x<0.?corners.x:corners.y):(pos.x<0.?corners.z:corners.w);
    float pressure=max(bend*smoothstep(1.4,2.17,abs(pos.z)),dent*smoothstep(.49,.93,abs(pos.x)));
    float wear=smoothstep(.048,.229,pressure)*(.56+.44*beadHash(floor(q*vec2(12.,247.))).x);
    bool polished=layer_id>=3;
    vec3 base=enamel*mix(.317,.727,smoothstep(0.,.88,cosine))*(1.+.081*grain);

    if(polished)base=enamel;
    if(layer_id==0)base*=base_lobe(enamel,mat3(INV_VIEW_MATRIX)*NORMAL,cosine,ao,ray_cover);
    ALBEDO=mix(base,vec3(.092,.089,.083),wear)*ao;
    AO=ao;AO_LIGHT_AFFECT=.34;
    SPECULAR=.34;
    ROUGHNESS=(polished?.082:.132)+.021*grain+grime+.29*wear;
    METALLIC=(polished?.96:.123)*(1.-wear);
    CLEARCOAT=(polished?.23:.83)*(1.-wear);
    CLEARCOAT_ROUGHNESS=.018+grime+.12*wear;
    EMISSION=vec3(.54,.63,.73)*enamelWater(pos,outward,mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX),NORMAL,ROUGHNESS,CLEARCOAT_ROUGHNESS);
    vec3 origin=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
    vec3 beam=normalize(mat3(INV_VIEW_MATRIX)*reflect(-VIEW,normalize(NORMAL)));
    vec4 bounce=trace_environment(origin,mat3(INV_VIEW_MATRIX)*(-VIEW),beam,ROUGHNESS,CLEARCOAT_ROUGHNESS);
    float up=clamp(beam.y*1.8,0.,1.);
    float strength=bounce.a*(1.-wear)*mix(.43,1.,ao);
    ALBEDO*=1.-strength*(.042+.85*f);
    RADIANCE=vec4(bounce.rgb*(polished?1.:.84),bounce.a);
    EMISSION+=strength*(polished?bounce.rgb*.074:
        lacquer_return(bounce.rgb,enamel,.043+.957*f,up,grain+.5));
}
