// Two finite sky apertures in driver space. Their returns follow head motion,
// including the small displacement of the eye under acceleration and braking.
uniform vec4 cabin_x;
uniform vec4 cabin_y;
uniform vec4 cabin_z;
mat4 cabin_frame(){
    return transpose(mat4(cabin_x,cabin_y,cabin_z,vec4(0.,0.,0.,1.)));
}
uniform vec4 cabin_light;
vec3 window_return(vec3 p,vec3 r,float width){
    float hand=cabin_light.x;
    float direct=cabin_light.y*(1.-cabin_light.z);
    vec3 sky=mix(vec3(.56,.723,1.),vec3(.379,.451,.506),cabin_light.z);
    vec3 warm=vec3(1.,.752,.483)*direct;
    float f=(.73+p.z-.79*p.y)/max(.001,.79*r.y-r.z);
    vec3 front=p+r*f;
    float top=smoothstep(-.241-width,-.211+width,front.y)*(1.-smoothstep(.132-width,.21+width,front.y));
    float pane=top*(1.-smoothstep(.57-width,.72+width,abs(front.x-.337*hand)))*step(0.,f);
    float s=(.473+hand*p.x)/max(.001,-hand*r.x);
    vec3 side=p+r*s;
    float sill=smoothstep(-.243-width,-.213+width,side.y)*(1.-smoothstep(.104-width,.191+width,side.y));
    float door=sill*(1.-smoothstep(.414-width,.495+width,abs(side.z+.049)))*step(0.,s);
    float woods=.47+.53*cabin_light.y;
    return sky*woods*(pane+.84*door)+warm*(.21*pane+.82*door*smoothstep(-.04,.85,cabin_light.w));
}
vec3 interior_light(mat4 view_to_cabin,vec3 at,vec3 eye,vec3 normal,float fuzz,float metal,float ao){
    vec3 p=(view_to_cabin*vec4(at,1.)).xyz;
    vec3 n=normalize(mat3(view_to_cabin)*normal);
    vec3 ray=mat3(view_to_cabin)*reflect(-eye,normal);
    vec3 sky=window_return(p,ray,.052+.29*fuzz);
    float fresnel=pow(1.-clamp(dot(eye,normal),0.,1.),4.);
    float nap=smoothstep(.03,.95,n.y)*(.33+.67*cabin_light.y);
    return (sky*(.006+.028*metal+.029*fresnel)+vec3(.0036,.0041,.0048)*nap)*ao;
}
