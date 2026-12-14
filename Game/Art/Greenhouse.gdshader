shader_type spatial;
render_mode cull_disabled,depth_draw_never;
#define WIPER_PANE
#define ROAD_CAR
instance uniform bool front_pane=false;
uniform vec3 pane_axis;
#include "res://Art/WiperSweep.gdshaderinc"
#include "res://Art/Beads.gdshaderinc"
#include "res://Art/LocalLight.gdshaderinc"
uniform vec2 crush;
uniform vec4 corners;
varying vec3 p;
varying vec3 n;
void vertex(){p=VERTEX;n=NORMAL;}
void fragment(){
    // Ignore the inner face on the double-walled models. An exit pane seen
    // through the passenger compartment attenuates light a second time.
    if(dot(n,p-vec3(0.,.70,.15))<-.016)discard;
    vec3 axis=normalize(mat3(VIEW_MATRIX*MODEL_MATRIX)*n);
    float c=dot(axis,VIEW);
    float f=.042+.958*pow(1.-clamp(abs(c),0.,1.),5.);
    float strip=abs(p.x);
    float screen=1.-smoothstep(.45,.69,strip);
    float tint=screen*smoothstep(.52,1.08,p.z);
    float y=p.y*34.;
    float w=max(.005,.51*fwidth(y));
    float wire=(1.-smoothstep(.0,.018+w,abs(fract(y)-.5)))*.018/(.018+w)*tint;
    ALBEDO=vec3(.0021,.0048,.0062)+vec3(.083,.042,.026)*wire;
    SPECULAR=.358;
    CLEARCOAT=.39;
    CLEARCOAT_ROUGHNESS=.039;
    ROUGHNESS=.055;
    float bead=enamelWater(p,n,mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX),NORMAL,ROUGHNESS,CLEARCOAT_ROUGHNESS);
    vec3 origin=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
    vec3 beam=normalize(mat3(INV_VIEW_MATRIX)*reflect(-VIEW,normalize(NORMAL)));
    vec4 bounce=trace_environment(origin,mat3(INV_VIEW_MATRIX)*(-VIEW),beam,ROUGHNESS,CLEARCOAT_ROUGHNESS);
    float opacity=mix(.593,.467,screen)+.196*tint;
    ALPHA=clamp(opacity+.398*f+.077*wire+bead,.42,.98);
    RADIANCE=vec4(bounce.rgb*.443,bounce.a);
    EMISSION=vec3(.54,.63,.73)*bead+bounce.rgb*vec3(.849,.961,1.)*(.038+.215*f)/ALPHA;
    if(c<0.){
        SPECULAR=.0;CLEARCOAT=.0;RADIANCE=vec4(0.);
        EMISSION=vec3(.004,.009,.011);
        ALPHA=.735;
    }
}
