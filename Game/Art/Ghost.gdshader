shader_type spatial;
render_mode unshaded, cull_back, depth_draw_never, shadows_disabled, fog_disabled;
uniform float fade = 1.0;
void fragment() {
    float rim = pow(1.0 - clamp(dot(NORMAL, VIEW),0.0,1.0), 3.0);
    float key = max(dot(NORMAL, normalize(vec3(0.36,0.91,0.27))),0.0);
    ALBEDO = mix(vec3(.035,.34,.48),vec3(.35,.89,1.0),rim+.20*key)*COLOR.r;
    ALPHA = fade*(.14+.34*rim+.09*key);
}
