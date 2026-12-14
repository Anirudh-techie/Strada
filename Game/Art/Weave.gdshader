shader_type spatial;
render_mode cull_disabled;
uniform sampler2D fibre : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
#include "res://Art/Beads.gdshaderinc"
#include "res://Art/LocalLight.gdshaderinc"
varying vec3 object_normal;
varying vec3 pos;
uniform float lacquer=0.;
void vertex(){pos=VERTEX*vec3(length(MODEL_MATRIX[0].xyz),length(MODEL_MATRIX[1].xyz),length(MODEL_MATRIX[2].xyz));object_normal=NORMAL;}
void fragment(){
 vec2 uv=vec2(pos.x+pos.y*.69,pos.z-pos.y*.79);
 // Two-over, two-under carbon twill. Use a filtered base when the bundle
 // is narrower than a pixel, preserving the average value at normal chase range.
 vec2 mat=mat2(vec2(.707,.707),vec2(-.707,.707))*uv*358.;
 float detail=1.-smoothstep(.32,1.21,max(fwidth(mat.x),fwidth(mat.y)));
 float pick=step(.5,fract(dot(floor(mat),vec2(.25,.25))));
 vec2 strand=fract(mat)-.5;
 float radial=mix(strand.x,strand.y,pick);
 float thread=1.-smoothstep(.18,.5,abs(radial));
 vec3 halfvec=normalize(VIEW+vec3(-.18,.4,.74));
 float sheen=pow(abs(dot(halfvec,NORMAL)),3.);
 float glint=(pick-.5)*(.81-1.74*sheen)+.66*(thread-.6);
 float cloth=texture(fibre,uv*2.06).r;
 float cavity=mix(.54,1.,COLOR.r);
 ALBEDO=vec3(.015,.017,.02)*(1.+cloth*3.25)*cavity*(1.+detail*glint);
 AO=cavity;
 ROUGHNESS=.365+cloth*.08+detail*(.038-.081*thread);METALLIC=.345;
 ROUGHNESS-=.163*lacquer;CLEARCOAT=.88+.12*lacquer;
 CLEARCOAT_ROUGHNESS=.158-.109*lacquer+.019*detail*(1.-thread);
 EMISSION=vec3(.54,.63,.73)*enamelWater(pos,object_normal,mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX),NORMAL,ROUGHNESS,CLEARCOAT_ROUGHNESS);
 vec3 origin=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
 vec3 beam=normalize(mat3(INV_VIEW_MATRIX)*reflect(-VIEW,normalize(NORMAL)));
 RADIANCE=trace_environment(origin,mat3(INV_VIEW_MATRIX)*(-VIEW),beam,ROUGHNESS,CLEARCOAT_ROUGHNESS);
}
