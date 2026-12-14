shader_type spatial;
render_mode blend_add,unshaded,cull_disabled,depth_draw_never,shadows_disabled,fog_disabled;
uniform sampler2D dash_map:filter_linear_mipmap,repeat_disable;
uniform float sunlit;
varying flat vec3 eye;
void vertex(){
    eye=(inverse(MODELVIEW_MATRIX)*vec4(0.,0.,0.,1.)).xyz+vec3(.34,.49,0.);
}
void fragment(){
    // Reproject the virtual interior from the current eye through the
    // inclined windscreen. The lookup is a measured depth, in metres.
    vec2 p=vec2((UV.x-.5)*2.32+.34,(1.-UV.y)*.98);
    vec4 h=textureLod(dash_map,UV,1.68);
    float depth=h.b/max(.043,h.a);
    vec2 inside=p+(p-eye.xy)*depth/max(.24,eye.z);
    const vec3 fixed_eye=vec3(0.,.822,.686);
    vec2 hit=(inside*fixed_eye.z+fixed_eye.xy*depth)/(fixed_eye.z+depth);
    vec2 st=vec2(hit.x/2.32+.353448,1.-hit.y/.98);
    vec4 field=textureLod(dash_map,st,1.29);
    float ca=clamp(abs(dot(NORMAL,VIEW)),0.,1.);
    float fresnel=.041+.68*pow(1.-ca,5.);
    float edge=1.-smoothstep(.619,.804,abs(p.x-.34));
    vec3 ambient=vec3(.218,.241,.28)*field.r;
    vec3 beam=vec3(.925,.742,.495)*field.g*sunlit;
    ALBEDO=(ambient+beam)*fresnel*edge;
    ALPHA=.86;
}
