shader_type spatial;
uniform sampler2D crest:source_color,filter_linear_mipmap_anisotropic,repeat_disable;
varying vec3 p;
void vertex(){p=VERTEX;}
void fragment(){
    vec2 u=p.xz;
    float rad=length(u);
    float edge=max(.00022,.69*fwidth(rad));
    float angle=atan(u.y,u.x);
    float flutes=cos(12.*angle);
    float ring=rad+.0018*flutes;
    float outer=smoothstep(.034-edge,.034+edge,ring);
    float inner=1.-smoothstep(.028-edge,.028+edge,rad);
    float cog=(1.-outer)*(1.-inner);
    float thin=1.-smoothstep(.0003,.0009+edge,abs(rad-.043));
    vec3 graphite=vec3(.018,.019,.023);
    ALBEDO=mix(graphite,vec3(.19,.185,.169)*(.72+.24*flutes),cog)+thin*.094;
    vec2 stamp=u*vec2(29.,-24.)+.5;
    vec4 ink=texture(crest,stamp);
    float mask=step(max(abs(stamp.x-.5),abs(stamp.y-.5)),.5)*ink.a;
    ALBEDO=mix(ALBEDO,ink.rgb,mask);
    ROUGHNESS=.28+.12*inner-.083*cog;
    METALLIC=.81-.42*mask;
    CLEARCOAT=inner;
    CLEARCOAT_ROUGHNESS=.077;
}
