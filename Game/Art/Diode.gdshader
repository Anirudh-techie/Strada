shader_type spatial;
render_mode cull_disabled;
void fragment(){
    vec2 q=abs(UV-.5);
    float bezel=smoothstep(.328,.46,q.y);
    float limit=max(q.y-.093,q.x*4.1-1.83);
    float aa=max(.009,.61*fwidth(limit));
    float core=1.-smoothstep(-aa,aa,limit);
    float optics=1.-smoothstep(.02,.15,limit);
    float facets=(1.-smoothstep(.004,.017,fwidth(UV.x)))*cos(UV.x*TAU*38.);
    ALBEDO=vec3(.005,.007,.009)+vec3(.019,.022,.024)*bezel+vec3(.17,.21,.26)*optics;
    EMISSION=vec3(.74,.857,1.)*(core*(1.8+.17*facets)+.071*optics);
    METALLIC=.57-.48*core;
    ROUGHNESS=.25-.09*optics;
    CLEARCOAT=.81;
    CLEARCOAT_ROUGHNESS=.094;
}
