shader_type spatial;
render_mode cull_disabled;
varying vec2 position;
void vertex(){position=VERTEX.xz*vec2(437.,506.);}
void fragment(){
    vec2 p=position;
    p.x+=.5*mod(floor(p.y),2.);
    float aa=min(.5,length(fwidth(position))*.27);
    float radius=length(fract(p)-.5);
    float hole=1.-smoothstep(.335-aa,.335+aa,radius);
    float edge=1.-smoothstep(.01,.049+aa,abs(radius-.36));
    vec3 steel=vec3(.028,.031,.035)*(.9+.54*edge);
    ALBEDO=mix(steel,vec3(.002),hole)*COLOR.r;
    METALLIC=.484*(1.-hole);
    ROUGHNESS=.515+.31*hole;
}
