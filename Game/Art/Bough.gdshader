shader_type spatial;
#include "res://Art/BranchFade.gdshaderinc"
uniform float native_height;
render_mode cull_disabled,diffuse_lambert_wrap,specular_disabled;
uniform sampler2D sprays : source_color,filter_linear_mipmap,repeat_disable;
varying vec3 exposure;
varying vec3 axis;
varying float lod;
void vertex(){
    vec3 obj=MODEL_MATRIX[3].xyz;
    vec3 world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    float phase=dot(obj.xz,vec2(.058,.093));
    float col=fract(phase*13.291);
    float height=smoothstep(1.,17.,VERTEX.y);
    float flexibility=height*length(VERTEX.xz)*.013;
    float gust=sin(.97*TIME+phase)+.43*sin(1.81*TIME+phase+VERTEX.y*.68);
    VERTEX.xz+=flexibility*gust*vec2(.84,.46);
    axis=normalize(MODEL_NORMAL_MATRIX*NORMAL);
    float cavity=COLOR.r;
    exposure=vec3(cavity,height,col);
    lod=switch_distance(MAIN_CAM_INV_VIEW_MATRIX[3].xyz,MODEL_MATRIX[3].xyz,native_height);
    if(lod>=.99999)VERTEX*=0.;
}
void fragment(){
    vec4 c=texture(sprays,UV);
    float outer=exposure.x;
    float sunlit=clamp(.37+exposure.y*.35+outer*.69,.28,1.38);
    vec3 tint=mix(vec3(.474,.628,.606),vec3(.611,.611,.375),exposure.z*.83);
    float young=smoothstep(.18,.81,outer)*(.46+.54*exposure.y);
    ALBEDO=c.rgb*tint*sunlit*mix(vec3(.87,.896,.921),vec3(1.124,1.131,.956),young);
    AO=.44+.53*outer;
    float backlight=smoothstep(.011,.97,dot(-VIEW,mat3(VIEW_MATRIX)*vec3(-.771,.318,.551)));
    BACKLIGHT=c.rgb*vec3(.27,.33,.079)*(.24+.76*outer)*(.58+.42*backlight);
    NORMAL=normalize(mat3(VIEW_MATRIX)*axis+.18*VIEW);
    ALPHA=c.a*step(lod,branch_order(FRAGCOORD.xy));
    ALPHA_SCISSOR_THRESHOLD=.209;
    ROUGHNESS=.935;
}
