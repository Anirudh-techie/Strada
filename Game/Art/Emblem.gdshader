shader_type spatial;
render_mode cull_disabled;
uniform sampler2D art:source_color,filter_linear_mipmap_anisotropic,repeat_disable;
void fragment(){
    vec2 q=vec2(.5+(UV.x-.5)*.765,.473+(UV.y-.5)*.164);
    // The side graphic includes twin stripes that do not belong on the badge.
    if(abs(q.y-.48)<.016 && (q.x<.144 || q.x>.863))discard;
    float letter=texture(art,q).r;
    vec2 d=vec2(.004,.005);
    float bevel=texture(art,q-d).r;
    if(max(letter,bevel)<.294)discard;
    float edge=texture(art,q+d).r;
    vec3 enamel=vec3(.572,.599,.628)+(edge-bevel)*.29;
    ALBEDO=mix(vec3(.006,.007,.008),enamel,letter);
    ROUGHNESS=.285;
    METALLIC=.67;
    EMISSION=enamel*.082*letter;
}
