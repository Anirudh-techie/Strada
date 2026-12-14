shader_type spatial;
render_mode cull_disabled;
void fragment(){
    float r=UV.y;
    float arc=UV.x*TAU;
    float rib=.5+.5*cos(74.*arc);
    float relief=rib*smoothstep(.677,.811,r)*(1.-smoothstep(.004,.019,fwidth(UV.x)));
    float annulus=1.-smoothstep(.008,.023,abs(r-.838));
    vec2 p=r*vec2(cos(arc),sin(arc));
    float septum=(1.-smoothstep(.008,.041,abs(p.y)))*smoothstep(.2,.69,abs(p.x));
    ALBEDO=vec3(.009,.013,.019)+vec3(.074,.085,.103)*(relief+.78*annulus+.37*septum);
    ROUGHNESS=.31-.102*relief;
    METALLIC=.68;
}
