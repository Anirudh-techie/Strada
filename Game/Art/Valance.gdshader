shader_type spatial;
render_mode cull_disabled;
void fragment(){
    vec2 q=abs(UV-.5);
    float w=fwidth(UV.y)*.52;
    float d=pow(2.33*q.x,6.)+pow(2.88*abs(UV.y-.45),5.);
    float grille=1.-smoothstep(.76,1.16,d);
    vec2 a=vec2(32.,15.)*UV;
    a.x+=.5*mod(floor(a.y),2.);
    vec2 h=abs(fract(a)*2.-1.);
    float side=max(h.x,.51*h.x+.86*h.y);
    float coverage=smoothstep(.71,.96,side);
    coverage=mix(coverage,.254,smoothstep(.38,1.,length(fwidth(UV*vec2(32.,15.)))));
    vec3 carbon=vec3(.009,.011,.013)*(.91+.11*cos((UV.x+UV.y)*302.)*(1.-smoothstep(.003,.016,w)));
    vec3 insert=mix(vec3(.0008),vec3(.031,.034,.038),coverage);
    float line=abs(UV.y-.872+.079*q.x*q.x);
    float lens=(1.-smoothstep(.034-w,.034+w,line))*(1.-smoothstep(.312,.423,q.x));
    ALBEDO=mix(mix(carbon,insert,grille),vec3(.281,.002,.001),lens);
    EMISSION=vec3(.414,.006,.002)*lens;
    METALLIC=.29+.32*grille;
    ROUGHNESS=.305+.29*grille-.12*lens;
    SPECULAR=.28;
    AO=1.-.65*grille;
}
