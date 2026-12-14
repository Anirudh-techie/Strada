shader_type spatial;
render_mode cull_disabled,diffuse_lambert_wrap,specular_disabled;
varying vec3 leaf;
varying vec3 normal_view;
void vertex(){
    vec3 p=MODEL_MATRIX[3].xyz;
    float phase=dot(p.xz,vec2(.588,.421));
    float wind=sin(phase+TIME*1.69)+.46*sin(phase*2.13+TIME*2.26);
    float r=distance(p,MAIN_CAM_INV_VIEW_MATRIX[3].xyz);
    float fade=1.-smoothstep(39.,58.,r);
    float hue=fract(phase*29.17);
    float tip=smoothstep(.014,.76,VERTEX.y);
    vec3 green=mix(vec3(.018,.052,.026),vec3(.131,.177,.034),.44*tip+.51*hue);
    vec3 petals=mix(vec3(.213,.024,.079),vec3(.529,.112,.242),hue);
    vec3 spike=mix(vec3(.175,.121,.043),vec3(.363,.255,.084),hue);
    vec3 tone=UV.x<.5?green:(UV.x<1.5?petals:spike);
    leaf=tone*UV.y*(.47+.47*tip);
    normal_view=normalize(MODELVIEW_NORMAL_MATRIX*NORMAL);
    VERTEX.xz+=vec2(.056,.028)*wind*tip*tip;
    VERTEX*=fade;
}
void fragment(){
    ALBEDO=leaf;
    NORMAL=normalize(normal_view+.21*VIEW);
    BACKLIGHT=leaf*vec3(.53,.58,.26);
    AO=.769;
    ROUGHNESS=.855;
}
