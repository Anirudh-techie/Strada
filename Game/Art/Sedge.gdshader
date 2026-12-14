shader_type spatial;
render_mode cull_disabled,diffuse_lambert_wrap,specular_disabled;
varying vec3 tint;
varying vec3 lay;
void vertex(){
    vec3 p=MODEL_MATRIX[3].xyz;
    float wind=sin(dot(p.xz,vec2(.79,.42))+1.52*TIME);
    float range=1.-smoothstep(33.,43.,distance(p,MAIN_CAM_INV_VIEW_MATRIX[3].xyz));
    VERTEX.y*=range;
    VERTEX.xz+=vec2(.026,.014)*wind*UV.y*UV.y;
    tint=INSTANCE_CUSTOM.rgb;
    vec2 a=normalize(VERTEX.xz+vec2(.00001));
    vec2 slope=a*.704+vec2(-a.y,a.x)*(.338*(UV.x*2.-1.));
    lay=mat3(VIEW_MATRIX)*normalize(MODEL_NORMAL_MATRIX*vec3(slope.x,.832,slope.y));
}
void fragment(){
    float dry=smoothstep(.79,1.17,tint.r);
    vec3 tip=mix(vec3(.104,.162,.046),vec3(.26,.216,.072),dry);
    vec3 base=mix(vec3(.014,.018,.004),tip,UV.y);
    ALBEDO=base*tint*mix(.671,1.121,UV.x);
    AO=mix(.39,1.,UV.y);AO_LIGHT_AFFECT=.56;
    BACKLIGHT=tip*vec3(.31,.35,.17)*UV.y;
    NORMAL=normalize(lay+.19*VIEW);
    ROUGHNESS=.94;
}
