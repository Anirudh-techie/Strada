shader_type spatial;
render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled;
uniform float age;
varying vec4 data;
void vertex(){data=INSTANCE_CUSTOM;}
void fragment(){
 float t=age-data.w;
 float wet=data.z;
 float fade=(1.-smoothstep(12.,26.,t))*(1.-wet*smoothstep(.4,4.,t));
 float edge=smoothstep(.0,.13,min(UV.x,1.-UV.x));
 float band=mix(.51,1.,smoothstep(.16,.26,abs(fract(UV.x*4.)-.5)));
 float rough=fract(sin(dot(floor(UV*vec2(51.,74.)),vec2(3.628,7.739)))*541.39);
 ALBEDO=mix(vec3(.008,.006,.005),vec3(.016,.024,.033),wet);
 ALPHA=data.x*band*fade*edge*(.81+rough*.19);
}
