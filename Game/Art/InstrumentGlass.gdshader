shader_type spatial;
render_mode cull_disabled,depth_draw_never;
#include "res://Art/CabinBounce.gdshaderinc"
void fragment(){
    // Coated cluster glass. The small Fresnel return brightens the edges
    // while leaving the centre of the dial readable against sunlight.
    vec2 p=(UV-.5)*vec2(.425,.143);
    vec2 q=abs(p)-vec2(.192,.054);
    if(length(max(q,vec2(0.)))>.016)discard;
    float edge=smoothstep(.092,.207,abs(p.x));
    ALBEDO=vec3(.008,.019,.028);
    SPECULAR=.31;
    METALLIC=.11;
    ROUGHNESS=.29;
    mat4 local=cabin_frame()*INV_VIEW_MATRIX;
    vec3 at=(local*vec4(VERTEX,1.)).xyz;
    vec3 curve=normalize(NORMAL+vec3(p.x*.213,-p.y*.31,0.));
    vec3 reflected=mat3(local)*reflect(-VIEW,curve);
    vec3 sky=window_return(at,reflected,.036);
    float hood=smoothstep(.024,.42,UV.y);
    float coat=pow(1.-abs(dot(curve,VIEW)),3.);
    EMISSION=sky*(.06+.068*edge+.11*coat)*hood;
    ALPHA=.091+.123*edge+.058*(1.-UV.y);
}
