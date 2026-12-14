// Colour travel is in the pigmented coat. The air/varnish interface above
// it stays neutral, even on very saturated paint. All input colours are linear.
vec3 base_lobe(vec3 base,vec3 world_n,float ndv,float cavity,float cover){
    vec3 n=normalize(world_n);
    float sky=smoothstep(-.48,.69,n.y);
    float lit=max(0.,dot(n,vec3(-.7711,.31836,.55141)))*(1.-cover);
    float face=smoothstep(.03,.893,ndv);
    float chroma=max(base.r,max(base.g,base.b))-min(base.r,min(base.g,base.b));
    vec3 pigment=mix(vec3(1.),.79+.21*sqrt(max(vec3(.0001),base)),smoothstep(.14,.82,chroma));
    float daylight=mix(1.,.619,smoothstep(.04,.79,lit));
    float flop=mix(.73,1.,face)*mix(.695,1.045,sky);
    return pigment*flop*daylight*mix(.73,1.,cavity);
}
vec3 lacquer_return(vec3 incident,vec3 pigment,float f,float up,float flake){
    float y=dot(incident,vec3(.2126,.7152,.0722));
    float shoulder=1.-up*.218*smoothstep(.49,1.58,y)*(1.-smoothstep(2.2,4.81,y));
    vec3 pearl=sqrt(max(vec3(.0),pigment))*(.011+.009*flake)*(1.-f);
    return incident*(shoulder*(.058-.015*up+.585*f)+pearl);
}
