shader_type spatial;
varying vec3 handle;
void vertex(){handle=VERTEX;}
void fragment(){
    float a=atan(handle.x,handle.z);
    float f=handle.y*1417.+length(handle.xz)*825.;
    f+=.82*sin(9.*a+.51*f)+1.21*sin(23.*a);
    float v=sin(f)+.38*sin(1.7*f+8.*a);
    ALBEDO=mix(vec3(.063,.011,.003),vec3(.31,.115,.033),.44+.32*v);
    ROUGHNESS=.237+.043*v;
    CLEARCOAT=.84;
    CLEARCOAT_ROUGHNESS=.098;
}
