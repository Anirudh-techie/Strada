shader_type spatial;
render_mode cull_disabled;
instance uniform bool rear_view=false;
uniform sampler2D lane_sun:filter_linear_mipmap,repeat_enable;
uniform float lane_length;
uniform sampler2D height_map : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D aggregate : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D stone : hint_normal,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D rough : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D gravel : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D grit : hint_normal,filter_linear_mipmap_anisotropic,repeat_enable;

uniform sampler2D binder : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D chip : hint_normal,filter_linear_mipmap_anisotropic,repeat_enable;
float hash(vec2 x){
 vec3 p=fract(vec3(x.xyx)*.1031);
 p+=dot(p,p.yzx+33.33);
 return fract((p.x+p.y)*p.z);
}
float variation(vec2 x){
 vec2 u=fract(x),p=floor(x);
 u=u*u*(3.-2.*u);
 return mix(mix(hash(p),hash(p+vec2(1,0)),u.x),mix(hash(p+vec2(0,1)),hash(p+1.),u.x),u.y);
}
float stripe(float x,float halfWidth,float aa){
 return clamp((halfWidth+aa*.5-abs(x))/aa,0.,1.);
}
uniform vec3 tail_position;
uniform vec3 tail_right;
uniform vec3 body_up;
uniform float stop_power;
varying vec3 world_point;
void vertex(){world_point=VERTEX;}
uniform float rain_clock=0.;
uniform float precip=0.;
vec2 splash(vec2 q){
 vec2 cell=floor(q);
 vec2 r=fract(q)-.5+(vec2(hash(cell+2.),hash(cell+4.))-.5)*.4;
 float t=fract(rain_clock*2.7+hash(cell)*21.45);
 float d=length(r);
 return r/max(.023,d)*sin((d-.285*t)*92.)*exp(-abs(d-.285*t)*41.)*(1.-t);
}
void fragment(){
 vec2 q=UV;
 float x=q.x, edge=abs(x);
 float coarse=variation(q*vec2(.78,.12)), fine=variation(q*vec2(5.,1.24));
 float aa=max(.003,fwidth(q.x)),av=max(.004,fwidth(q.y));
 // Use the same scan coordinates for the chip, binder and relief.
 // Suppress sub-pixel aggregate on oblique views. Road markings stay in metres.
 mat2 roll=mat2(vec2(.8,-.6),vec2(.6,.8));
 float height=texture(height_map,roll*q*.188).r;
 float resolved=1.-smoothstep(.012,.065,max(av,aa));
 vec2 into=vec2(dot(TANGENT,VIEW),dot(BINORMAL,VIEW))/max(.23,dot(NORMAL,VIEW));
 vec2 slab=q+into*(height-.41)*.0065*resolved;
 vec2 r=slab*.34+vec2(.016,.031)*coarse;
 vec3 a=texture(aggregate,r).rgb;
 vec2 mineral=roll*slab;
 vec3 dust=texture(binder,mineral*.188).rgb;
 vec3 worn=texture(binder,q*.047).rgb;
 vec3 norm=texture(stone,r).rgb;
 norm.xy+=transpose(roll)*(texture(chip,mineral*.188).xy-.5)*.88;
 float pits=(1.-smoothstep(.19,.375,height))*resolved;
 float fleck=smoothstep(.52,.67,height)*resolved;
 float steel=texture(rough,r).r;
 float shoulder=smoothstep(4.49,4.75,edge+(fine-.5)*.18+(coarse-.5)*.18);
 float dirt=smoothstep(3.84,4.6,edge+fine*.23);
 float track=x+.12*sin(q.y*.085)+.45*(coarse-.5);
 float rubber=.35*exp(-pow(abs(abs(track)-.84)*2.15,2.))+.21*exp(-pow(abs(abs(abs(track)-2.17)-.77)*3.12,2.));
 float joint=1.-.28*stripe(x+.048*(fine-.5),.035,aa);
 // Old surface repairs and fine overbanding follow a different scale to the aggregate.
 float crack=abs(variation(q*.175+.31*variation(q*2.5))-.49);
 float seal=(1.-smoothstep(.001,.007+aa*.021,crack))*smoothstep(.51,.76,coarse);
 joint*=1.-seal*.33;
 float sweep=sin(q.y*.022)*.66;
 rubber+=.21*exp(-pow(abs(abs(x+sweep)-.872)*3.8,2.))*smoothstep(.24,.75,coarse);
 rubber+=.22*exp(-pow(abs(abs(x-.3*sin(q.y*.036))-.79)*4.8,2.))*smoothstep(.74,.98,sin(q.y*.041));
 float patch=variation(vec2(x*.25,q.y*.063));
 vec3 base=a*vec3(3.12,3.98,4.36)*(.88+.23*coarse+.09*fine+.18*patch)*joint*(1.-rubber);
 // Fresh resurfacing, sealed transverse cracks and traces of braking on the approach.
 float seamY=mod(q.y+.032*variation(q*vec2(18.,.2))+9.,32.)-16.;
 float transverse=stripe(seamY,.023,av)*smoothstep(.27,.78,patch+fine*.2);
 float strip=abs(x-.12*sin(q.y*.28)-.99*sin(.016*q.y));
 float scuff=(1.-smoothstep(.084,.176,abs(strip-.79)))*smoothstep(.72,.93,sin(.069*q.y+smoothstep(.15,.93,coarse)*.16))*(.35+fine*.65);
 base=mix(base,dust*vec3(.39,.427,.457)*joint*(1.-rubber),.28);
 base*=clamp(.52+1.39*dust.g+.91*worn.g,.61,1.43);
 base*=1.+dirt*.32-.33*scuff-.32*transverse+.142*fleck-.24*pits;
 // Granules on the hard shoulder and serrated edges on old paint.
 vec2 rim=q*vec2(25.,32.);
 vec2 pebbles=fract(rim)-.5;
 float seed=hash(floor(rim));
 float bank=smoothstep(3.73,4.68,edge+.125*fine)*resolved;
 float pea=length(pebbles*vec2(1.,1.3));
 float grain=(1.-smoothstep(.056,.26,pea))*step(.68,seed)*bank;
 base=mix(base,vec3(.16,.139,.117)*(.45+seed),grain);
 norm.xy+=pebbles*grain*1.54;
 float seam=stripe(x-2.65+.04*fine+.06*coarse,.019,aa);
 base*=1.-.35*seam*smoothstep(.58,.76,patch);
 base+=vec3(.024,.022,.018)*dirt*dirt*(.65+1.91*dust.g);
 float vergeAO=smoothstep(4.2,5.87,edge);
 base*=1.-vergeAO*.21;
 float dash=stripe(mod(q.y+4.,8.)-4.,1.68,av);
 float chip_edge=resolved*(height-.395)*.014;
 float mark=max(stripe(edge-4.16,.076+chip_edge,aa),stripe(x,.061+chip_edge,aa)*dash);
 mark*=1.-pits*.59;
 float wear=texture(rough,q*1.032).r-.24*variation(q*17.);
 mark*=clamp(.72+1.6*(wear-.55)+.44*(fine-.5)-.4*seal+1.33*(dust.g-.216),.11,1.);
 vec3 pale=vec3(.47,.46,.418)*(.64+min(1.,a.g*22.));
 base=mix(base,pale,mark);
 vec3 dirtMap=texture(gravel,q*.54).rgb;
 base=mix(base,dirtMap*(.52+fine*.21),shoulder);
 base*=1.-.19*smoothstep(5.4,5.86,edge);
 ALBEDO=base;
 NORMAL_MAP=mix(norm,texture(grit,q*.54).rgb,shoulder);
 NORMAL_MAP_DEPTH=mix(.88-.22*mark,.96,shoulder);
 ROUGHNESS=mix(clamp(.406+steel*.45-.224*rubber-.10*scuff-.26*transverse+.081*pits-.09*fleck-.055*mark,.29,.92),.87,shoulder);
 SPECULAR=.32;
 // Station and rut pattern match Weather.Film and Weather.Water in vehicle sampling.
 float wet=smoothstep(1110.,1360.,q.y)*(1.-smoothstep(2160.,2460.,q.y));
 if(wet>.001){
    float pool=.407+.203*sin(x*3.17+q.y*.162+1.72*sin(.064*q.y))+.168*sin(x*1.83-q.y*.37+2.3*sin(.279*q.y))+.093*cos(x*5.3+q.y*.081)+.128*sin(x*.72+.124*q.y);
    float standing=smoothstep(.48,.81,pool+.31*(fine-.5)+.28*(coarse-.5)+.12*(variation(q*vec2(13.,4.))-.5));
    float film=wet*(1.-.62*shoulder);
    float polish=clamp(.25+standing*.74+.14*rubber+.07*mark,0.,1.);
    vec2 rings=vec2(0.);
    if(av<.17&&precip>.01){
       rings=(splash(q*2.9)+splash(q.yx*4.7).yx)*precip*(1.-smoothstep(.034,.17,av));
    }
    ALBEDO*=mix(vec3(1.),vec3(.29,.32,.34)+.33*mark,film);
    float wave=(variation(q*vec2(2.8,10.1))-.5)*.039;
    vec3 n=vec3(NORMAL_MAP.xy-.5,1.);
    n.xy*=1.-.927*film*polish;
    n.xy+=film*(rings*.089+vec2(wave*.45,wave));
    NORMAL_MAP=vec3(n.xy+.5,1.);
    NORMAL_MAP_DEPTH=mix(NORMAL_MAP_DEPTH,.44,film);
    ROUGHNESS=mix(ROUGHNESS,.347-.285*polish+.026*fine,film);
    SPECULAR=mix(.32,.48,film);
    CLEARCOAT=film*(.52+.42*polish);
    CLEARCOAT_ROUGHNESS=.207-.146*polish;
    // Integrate a rough reflection of the long tail emitters in the road plane.
    // They are often occluded by the body in screen-space reflection rays.
    vec3 L=tail_position-world_point;
    if(stop_power>.001 && dot(L,L)<32.){
       vec3 to_eye=CAMERA_POSITION_WORLD-world_point;
       float rd=dot(to_eye,body_up);
       vec3 bounce=2.*body_up*rd-to_eye;
       vec3 hit=bounce*max(.1,dot(L,body_up))/max(.14,rd)-L;
       float span=abs(dot(hit,tail_right)+.081*(fine-.5)+rings.x*.16);
       float longerr=dot(hit,cross(tail_right,body_up))+wave*15.+rings.y*.31;
       float lens=1.-smoothstep(.765,.937,span);
       float band=.285+.72*smoothstep(.424,.712,span);
       float sigma=.131+.38*(1.-polish);
       float lobe=exp(-abs(longerr)/sigma);
       float gleam=(.17+steel*.41+.45*fine)*lobe*lens*band*film*(.34+polish*.66)*stop_power;
       EMISSION=vec3(.46,.009,.001)*gleam;
    }
 }
 if(rear_view){
    float direct=texture(lane_sun,vec2(.5+q.x/24.,q.y/lane_length)).r;
    ALBEDO*=mix(vec3(.41,.524,.649),vec3(1.),direct);
 }
}
