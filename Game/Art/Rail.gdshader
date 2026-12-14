shader_type spatial;
render_mode cull_disabled;
uniform sampler2D grains : filter_linear_mipmap_anisotropic,repeat_enable;
uniform vec4 impacts[8];
uniform int count=0;
void vertex(){
 for(int k=0;k<count;k++){
    // Impact centres and lateral displacements are stored in world space.
    vec2 offset=VERTEX.xz-impacts[k].xy;
    float falloff=1.-smoothstep(.04,3.8,length(offset));
    VERTEX.xz+=impacts[k].zw*falloff;
    VERTEX.y-=falloff*length(impacts[k].zw)*(.18+.091*sin(UV.x*21.));
 }
}
uniform float spacing=2.85;
void fragment(){
 // Attach fixings to the rolled sheet UV so they follow its collision deformation.
 float seam=mod(UV.x+spacing*.5,spacing)-spacing*.5;
 float y=UV.y-.309;
 vec2 uv=UV*vec2(.37,1.6);
 float n=texture(grains,uv).r;
 float zinc=texture(grains,UV*vec2(1.17,2.71)).r;
 float leach=texture(grains,UV*vec2(2.01,.29)).r;
 float rust=smoothstep(.663,.91,leach+.18*abs(y)+.09*seam);
 float aa=max(.0017,fwidth(UV.x));
 float folded=clamp(.5+(.007-abs(seam+.093))/aa,0.,1.);
 vec2 p=vec2(abs(seam)-.052,abs(y)-.088);
 vec2 a=abs(p);
 float dist=length(p);
 float hex=max(a.x,dot(a,vec2(.5,.866)));
 float washer=clamp(.5+(.024-dist)/aa,0.,1.);
 float nut=clamp(.5+(.0145-hex)/aa,0.,1.);
 float resolved=1.-smoothstep(.054,.181,aa);
 float ox=exp(-abs(dist-.024)*57.)*resolved;
 float ledge=smoothstep(.209,.309,abs(y));
 vec3 steel=mix(vec3(.119,.133,.147),vec3(.424,.427,.419),n*n)*(.79+.31*zinc);
 steel=mix(steel,vec3(.124,.074,.047),rust*.34+.31*ox);
 float rib=1.-smoothstep(.007,.077,abs(y));
 float runoff=smoothstep(.64,.99,leach+.203*zinc)*(.5+.5*sin(UV.y*11.));
 steel*=1.-.58*folded-.27*washer*resolved-.149*ledge-.212*rib;
 steel*=mix(vec3(1.),vec3(.69,.611,.535),runoff*.52);
 AO=1.-.28*rib-.32*folded-.18*ledge;
 ALBEDO=mix(steel,vec3(.402,.394,.366),nut*resolved);
 METALLIC=.76-.13*rust;ROUGHNESS=.30+n*.23+.13*rust-.11*nut;
 vec2 bevel=p*vec2(sign(seam),sign(y))*15.*(washer-nut*.76);
 NORMAL_MAP=vec3(.5+resolved*bevel+vec2(.17*folded,.026*(leach-.5)),1.);
 float wet=smoothstep(1110.,1360.,UV.x)*(1.-smoothstep(2160.,2460.,UV.x));
 CLEARCOAT=wet*.65;
 CLEARCOAT_ROUGHNESS=.126+.12*n;
}
