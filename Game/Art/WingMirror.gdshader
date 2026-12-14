shader_type spatial;
render_mode unshaded,cull_disabled,fog_disabled;
uniform sampler2D road : source_color,filter_linear,repeat_disable;
void fragment(){
    vec2 p=UV-.5;
    p.y+=.038*p.x;
    vec2 d=abs(2.*p);
    float r=pow(pow(d.x,2.52)+pow(d.y,2.52),1./2.52);
    if(r>1.)discard;
    vec2 q=p*vec2(-.91,.91)*(1.+.28*dot(p,p));
    vec3 scene=texture(road,q+.5).rgb*vec3(.56,.635,.706);
    float border=smoothstep(.865,.919,r);
    vec3 edge=vec3(.005,.007,.01)+.095*exp(-abs(r-.917)*95.)*(.79+.65*p.y);
    ALBEDO=mix(scene+vec3(.007,.011,.016)*(1.-UV.y),edge,border);
}
