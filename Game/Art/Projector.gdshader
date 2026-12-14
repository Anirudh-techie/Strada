shader_type spatial;
render_mode cull_disabled;
void fragment(){
    float r=UV.y,theta=TAU*UV.x;
    vec2 p=r*vec2(cos(theta),sin(theta));
    float aa=clamp(max(fwidth(p.x),fwidth(p.y))*.58,.008,.31);
    float chrome=1.-smoothstep(.053,.053+aa,abs(r-.749));
    float optic=1.-smoothstep(.582-aa,.582+aa,r);
    float glint=.55+.45*cos(17.*theta)*cos(5.*theta);
    vec3 barrel=vec3(.009,.011,.014)+vec3(.22,.239,.25)*chrome*glint;
    float caustic=pow(max(0.,.58+p.y*.83),4.)*.21;
    float rim=1.-smoothstep(.012,.012+aa,abs(r-.528));
    vec3 lens=vec3(.007,.014,.021)+vec3(.32,.55,.735)*caustic+vec3(.041,.068,.092)*rim;
    vec2 box=abs(p+vec2(0.,.118))-vec2(.339,.042);
    float band=length(max(box,vec2(0.)))+min(0.,max(box.x,box.y))-.072;
    float strip=1.-smoothstep(-aa,aa,band);
    ALBEDO=mix(barrel,lens,optic)+vec3(.47,.55,.60)*strip;
    float ribs=1.-smoothstep(.002,.01,fwidth(UV.x));
    EMISSION=vec3(.75,.884,1.)*((1.87+.16*ribs*cos(p.x*55.))*strip+.28*caustic*optic);
    ROUGHNESS=mix(.29-.146*chrome,.092,optic);
    METALLIC=mix(.574+.346*chrome,.36,optic);
    CLEARCOAT=optic;
    CLEARCOAT_ROUGHNESS=.05;
}
