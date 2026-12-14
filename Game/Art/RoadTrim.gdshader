shader_type spatial;
render_mode cull_disabled;
uniform sampler2D colour_map:source_color,filter_linear_mipmap_anisotropic,hint_default_white;
uniform vec3 tint:source_color;
uniform float rough;
uniform float metal;
uniform float film;
uniform float brake;
uniform int function_id;
uniform int model;
varying vec3 p;
void vertex(){p=VERTEX;}
void fragment(){
    vec4 decal=texture(colour_map,UV);
    if(function_id==6 && decal.a<.46)discard;
    float ao=.17+.83*COLOR.r;
    ALBEDO=decal.rgb*tint*ao;
    METALLIC=metal;
    ROUGHNESS=rough;
    AO=ao;
    AO_LIGHT_AFFECT=.46;
    if(function_id==1){
        float grooves=clamp(length(fwidth(UV))*490.,0.,1.);
        ROUGHNESS=mix(.62,.245,film)-.034*grooves;
        float level=(mat3(MODEL_MATRIX)*p).y;
        float shade=1.-.727*smoothstep(.146,.34,level);
        shade*=.46+.54*smoothstep(-.356,-.27,level);
        ALBEDO=mix(vec3(.008),ALBEDO,.71)*(.86-.21*film)*shade;
        AO*=shade;AO_LIGHT_AFFECT=.49;SPECULAR=.32*sqrt(shade);
    }
    if(function_id==2||function_id==3||function_id==4){
        float lamp=function_id==2?1.:smoothstep(.057,.26,decal.r-max(decal.b,decal.g))*step(1.,p.z);
        float d=length(fwidth(p));
        float facet=mix(.86+.14*sin(p.x*1101.)*sin(p.y*1170.),.86,smoothstep(.001,.004,d));
        ALBEDO=mix(ALBEDO,vec3(.111,.001,.002)*facet*ao,lamp);
        EMISSION=vec3(1.,.016,.004)*(.148+brake*3.9)*lamp*facet;
        float ridges=sin(p.y*630.)*(1.-smoothstep(.001,.005,d))*.5+.5;
        float shell=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),3.);
        ALBEDO*=1.-lamp*(.36*ridges+.22*shell);
        CLEARCOAT=.864;CLEARCOAT_ROUGHNESS=.069;
        if(function_id==4&&p.z< -1.2){
            float lamp_center=1.-smoothstep(.035,.109,abs(p.y-.674));
            float fresnel=.74+.22*sin(p.x*681.)*sin(p.y*125.);
            EMISSION+=(.17*lamp_center+decal.rgb)*fresnel*vec3(1.38,1.13,.8);
        }
    }
    if(function_id==8){
        bool outer=abs(p.x)>.59;
        vec2 ring=vec2(abs(p.x)-(outer?.703:.493),p.y-.891);
        ring.x*=1.045;
        ring/=outer?.096:.076;
        float r=length(ring);
        float a=atan(ring.y,ring.x);
        float width=max(.009,.52*fwidth(r));
        float dotLight=.77+.23*cos(24.*a)*(1.-smoothstep(.04,.23,width));
        float core=1.-smoothstep(.08,.146+width,abs(r-.752));
        float glint=1.-smoothstep(.012,.031+width,abs(r-.957));
        float relief=1.-smoothstep(.01,.041+width,abs(r-.55));
        ALBEDO=vec3(.081,.00088,.0023)*(.12+.56*core+.32*glint+.37*relief);
        ROUGHNESS=.121;METALLIC=.07;CLEARCOAT=.97;CLEARCOAT_ROUGHNESS=.076;
        EMISSION=vec3(1.,.011,.004)*(.523+4.1*brake)*(.031+core*dotLight+.339*glint+.22*relief);
    }
    if(model==1&&function_id==9&&p.z>1.82){
        // Smoked reverse-light cups, polished rings and fluted collimator.
        bool outer=abs(p.x)>.59;
        vec2 q=(vec2(abs(p.x)-(outer?.703:.493),p.y-.891))*vec2(1.05,1.)/(outer?.048:.038);
        float r=length(q);
        float w=max(.012,fwidth(r));
        float chrome=1.-smoothstep(.027,.065+w,abs(r-.845));
        float iris=1.-smoothstep(.049,.164+w,abs(r-.38));
        float flute=.51+.47*cos(atan(q.y,q.x)*32.)*(1.-smoothstep(.06,.225,w));
        ALBEDO=vec3(.013,.016,.021)*(.43+flute)+vec3(.212,.237,.259)*chrome+vec3(.094,.1,.11)*iris*flute;
        METALLIC=.67;ROUGHNESS=.175;CLEARCOAT=.92;CLEARCOAT_ROUGHNESS=.063;
    }
    if(function_id==5)EMISSION=vec3(1.9,2.05,2.31);
    if(function_id==7){
        float ribs=.75+.22*sin(p.x*1021.)*(1.-smoothstep(.001,.004,length(fwidth(p))));
        float bulb=.63+.31*sin(p.x*50.);
        EMISSION=vec3(.52,.46,.34)*ribs*bulb;
        ALBEDO*=ribs*.64;
    }
}
