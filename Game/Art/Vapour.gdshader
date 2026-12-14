shader_type fog;
uniform float density=.003;
void fog(){
    // Layered valley mist, anchored to the terrain. Local froxel extinction
    // lets real tree and rock shadows interrupt the sunlight.
    vec3 r=2.*UVW-1.;
    float falloff=max(0.,1.-dot(r,r));
    vec3 p=WORLD_POSITION*vec3(.12,.54,.094);
    float drift=.16*TIME;
    float roll=sin(p.x+p.y+.63*sin(p.z)-drift);
    float ribbon=sin(.82*p.z-.75*p.x+.44*roll+.65*drift);
    float layer=smoothstep(-.96,1.28,roll+.79*ribbon+.29*sin(2.1*p.x+1.67*p.z));
    ALBEDO=vec3(.824,.902,.981);
    DENSITY=density*falloff*falloff*(.224+1.038*layer);
}
