shader_type spatial;
render_mode cull_disabled;
#include "res://Art/LocalLight.gdshaderinc"
uniform float brake=0.;
float stripe(float d, float r,float w){
    return 1.-smoothstep(max(0.,r-w),r+w,abs(d));
}
void fragment(){
    float x=abs(UV.x*2.-1.);
    // Offset the reflector tray behind the clear shell by 6 mm.
    vec3 in_car=transpose(mat3(VIEW_MATRIX*MODEL_MATRIX))*VIEW;
    float y=1.-UV.y-.059*in_car.y;
    x=abs(UV.x*2.-1.-.007*in_car.x);
    float fy=max(.006,fwidth(y)*.52);
    float edge=max(x/.986,abs(y-.5)*2.18);
    float border=smoothstep(.921,1.,edge);
    float pod=smoothstep(.552,.576,x)*(1.-smoothstep(.917,.986,x));
    float tip=smoothstep(.554,.709,x);
    float arc=.622+.118*x*x+.018*tip;
    float beam=stripe(y-arc,.034,fy);
    float channel=stripe(y-arc,.158,fy);
    float slope=.479-.201*tip+.072*smoothstep(.76,.96,x);
    float redGlass=pod*smoothstep(slope-.097-fy,slope-.065+fy,y)*(1.-smoothstep(.76,.805,y));
    float teeth=(x+.048*(y-.45))*56.;
    float louvre=stripe(fract(teeth)-.5,.247,min(.245,fwidth(teeth)*.54));
    louvre=mix(louvre,.49,smoothstep(.39,1.14,fwidth(teeth)));
    float cells=redGlass*louvre*smoothstep(.618,.759,x)*smoothstep(slope,slope+.084,y)*(1.-smoothstep(.52,.56,y));
    float lower=pod*stripe(y-slope,.029,fy);
    float optic=max(channel,redGlass);
    vec3 graphite=vec3(.004,.005,.007)*(.72+.23*sin(31.*y));
    float crest=stripe(y-arc-.096,.016,fy);
    float rim=stripe(y-arc+.104,.013,fy);
    float rib=.5+.5*cos(88.*y+17.*x*x);
    float facet=1.-smoothstep(.015,.051,fy);
    float gap=stripe(x-.605,.004,max(.00025,fwidth(x)));
    vec3 ruby=vec3(.073,.00091,.0017)*(.36+.51*redGlass+.35*channel+1.26*cells+rib*.28*facet)*(1.-.62*gap);
    ALBEDO=mix(mix(graphite,ruby,optic),vec3(.008,.009,.01),border);
    vec3 leds=vec3(1.,.012,.002)*((1.05+brake*5.1)*beam+(.23+brake*2.69)*lower+cells*(.105+brake*2.85)+(.21+.61*brake)*crest+.094*rim);
    EMISSION=(leds+vec3(.049,.0005,0.)*optic*(1.+brake*1.83))*(1.-border);
    // Roll the outer lens, retaining a narrow return along both mould seams.
    float roll=.168*(UV.y-.5)+.15*(crest-rim);
    NORMAL=normalize(NORMAL+mat3(VIEW_MATRIX*MODEL_MATRIX)*vec3(.021*(UV.x-.5),-roll,0.));
    ROUGHNESS=.131-.044*optic+.148*border;
    vec3 origin=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
    vec3 ray=normalize(mat3(INV_VIEW_MATRIX)*reflect(-VIEW,NORMAL));
    vec4 scene=trace_environment(origin,mat3(INV_VIEW_MATRIX)*(-VIEW),ray,ROUGHNESS,.067);
    RADIANCE=scene;
    EMISSION+=scene.rgb*(.019+.148*pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),4.))*(1.-border);
    METALLIC=.22;
    CLEARCOAT=.94-.57*border;
    CLEARCOAT_ROUGHNESS=.082+.13*border;
    SPECULAR=.48;
}
