shader_type spatial;
render_mode cull_back,depth_draw_never;
#include "res://Art/Beads.gdshaderinc"
#include "res://Art/LocalLight.gdshaderinc"
uniform int model;
varying vec3 p;
varying vec3 n;
void vertex(){p=VERTEX;n=NORMAL;}
void fragment(){
    float F=pow(1.-clamp(abs(dot(NORMAL,VIEW)),0.,1.),5.);
    ALBEDO=vec3(.008,.019,.031);
    METALLIC=.093;
    ROUGHNESS=.056;
    CLEARCOAT=.88;
    CLEARCOAT_ROUGHNESS=.041;
    SPECULAR=.45;
    ALPHA=.117+.295*F;
    if(model==1 && p.z>1.98){
        bool outer=abs(p.x)>.59;
        vec2 q=vec2(abs(p.x)-(outer?.703:.493),p.y-.891)*vec2(1.053,1.)/(outer?.048:.038);
        float r=length(q);
        float phi=atan(q.y,q.x);
        float w=max(.009,.54*fwidth(r));
        float serrations=cos(28.*phi)*(1.-smoothstep(.036,.155,w));
        float rim=1.-smoothstep(.015,.042+w,abs(r-.877));
        float collimator=1.-smoothstep(.02,.063+w,abs(r-.379));
        float diffuser=smoothstep(.16,.38,r)*(1.-smoothstep(.64,.828,r));
        float ribs=sin(61.*r)*(1.-smoothstep(.018,.091,w));
        vec3 nickel=vec3(.213,.244,.27);
        ALBEDO=vec3(.004,.005,.008)+nickel*(rim+.54*collimator+diffuser*(.181+.109*serrations+.052*ribs));
        METALLIC=.663;
        ROUGHNESS=.128;
        vec3 axis=mat3(VIEW_MATRIX*MODEL_MATRIX)*vec3(q.x*sign(p.x),q.y,0.);
        NORMAL=normalize(NORMAL+axis*(.26+.25*ribs+.15*serrations));
        ALPHA=.888;
    }
    float bead=enamelWater(p,n,mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX),NORMAL,ROUGHNESS,CLEARCOAT_ROUGHNESS);
    vec3 origin=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
    vec3 beam=normalize(mat3(INV_VIEW_MATRIX)*reflect(-VIEW,NORMAL));
    vec4 scene=trace_environment(origin,mat3(INV_VIEW_MATRIX)*(-VIEW),beam,ROUGHNESS,CLEARCOAT_ROUGHNESS);
    RADIANCE=scene;
    EMISSION=vec3(.57,.62,.68)*bead+scene.rgb*(.043+.18*F);
    ALPHA=min(1.,ALPHA+bead);
}
