shader_type spatial;
render_mode cull_disabled;
uniform float seconds=0.;
float line(vec2 p,vec2 axis,float width,float start,float end,float aa){
    float x=abs(dot(p,vec2(-axis.y,axis.x)));
    float y=dot(p,axis);
    return (1.-smoothstep(width-aa,width+aa,x))*smoothstep(start-aa,start+aa,y)*(1.-smoothstep(end-aa,end+aa,y));
}
void fragment(){
    vec2 p=(UV-.5)*vec2(2.,-2.);
    float r=length(p);
    if(r>1.)discard;
    float aa=clamp(fwidth(r)*.56,.006,.047);
    float phase=atan(p.x,p.y);
    float tooth=phase*60./TAU;
    float group=1.-step(.51,abs(mod(floor(tooth+.5)+2.,5.)-2.));
    float tick=(1.-smoothstep(.06+.08*group,.25+.08*group,abs(fract(tooth+.5)-.5)))*smoothstep(.869-group*.105,.909-group*.105,r);
    float ring=(1.-smoothstep(.012,.036,abs(r-.945)));
    float spin=TAU*seconds/60.;
    vec2 hand=vec2(sin(spin),cos(spin));
    float pointer=line(p,hand,.019,-.24,.857,aa);
    float occlusion=line(p-vec2(.023,-.042),hand,.03,-.24,.86,.036);
    float guilloche=.5+.5*sin(r*148.)*(1.-smoothstep(.013,.037,aa));
    float small=TAU*seconds/3600.;
    vec2 m=p+vec2(0.,.278);
    float subring=1.-smoothstep(.003,.037,abs(length(m)-.162));
    float minute=line(m,vec2(sin(small),cos(small)),.017,-.02,.146,aa);
    vec3 base=vec3(.004,.006,.007)*(.85+.29*guilloche);
    vec3 paper=vec3(.71,.73,.72)*max(max(tick,minute),.47*max(subring,ring))*(1.-.63*occlusion);
    vec3 needle=vec3(.966,.083,.018);
    ALBEDO=mix(base+paper,needle,pointer);
    EMISSION=.34*paper+needle*(.34*pointer);
    ROUGHNESS=.461;
    CLEARCOAT=.73;CLEARCOAT_ROUGHNESS=.084;
    if(r<.079){
        ALBEDO=vec3(.184,.192,.198)*smoothstep(.031,.061,r);
        METALLIC=.9;
        ROUGHNESS=.31;
        EMISSION=vec3(0.);
    }
}
