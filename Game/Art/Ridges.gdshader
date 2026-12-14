shader_type spatial;
render_mode unshaded,cull_disabled,fog_disabled;
uniform sampler2D forest : source_color,filter_linear_mipmap,repeat_enable;
uniform sampler2D talus : source_color,filter_linear_mipmap,repeat_enable;
uniform sampler2D rock : source_color,filter_linear_mipmap,repeat_enable;
uniform sampler2D shade : filter_linear_mipmap,repeat_disable;
uniform sampler2D crowns : filter_linear_mipmap,repeat_enable;
uniform float cover=0.;
varying vec3 p;
varying vec3 n;
void vertex(){p=VERTEX;n=NORMAL;}
void fragment(){
 vec3 norm=normalize(n);
 float h=p.y;
 float dist=length(CAMERA_POSITION_WORLD-p);
 vec3 m=texture(forest,p.xz*.0015).rgb;
 vec3 trees=texture(forest,p.xz*.0135).rgb;
 // Project limestone by aspect. Vertical erosion and tilted bedding remain
 // legible on both sides of the lake and do not extrude down steep walls.
 vec3 weights=pow(abs(norm),vec3(4.));
 weights/=dot(weights,vec3(1.));
 float y=p.y+dot(p.xz,vec2(.12,-.088));
 vec2 warp=vec2(m.r,m.g)*.17;
 vec2 east=vec2(p.z-.18*y,y);
 vec2 north=vec2(p.x+.11*y,y);
 vec3 limestone=texture(rock,east*.0097+warp).rgb*weights.x
              +texture(rock,p.xz*.0097+warp).rgb*weights.y
              +texture(rock,north*.0097+warp).rgb*weights.z;
 vec2 stratum=vec2(dot(p.xz,vec2(-.003,.0027)),y*.0055);
 vec3 striae=texture(rock,stratum+warp*.86).rgb;
 float cavities=smoothstep(.077,.36,striae.r);
 limestone=mix(limestone,striae,.37);
 vec2 plane=p.xz+vec2(.48,.77)*p.y;
 vec3 detail=texture(talus,plane*.0058).rgb;
 limestone*=.69+1.95*texture(talus,stratum*vec2(.8,3.2)).r;
 float crag=smoothstep(.34,.57,1.-norm.y+m.r*.68+detail.r*.23);
 float treeline=smoothstep(520.,890.,h+465.*(trees.g-m.r));
 float snow=smoothstep(1420.,1680.,h+210.*norm.y+540.*(detail.g-m.g)+340.*(norm.z*.43-norm.x*.28));
 snow*=smoothstep(.38,.74,norm.y+1.21*(detail.g-.19));
 vec3 trees_col=vec3(.026,.048,.037)*(.39+3.4*trees.g+.84*m.g);
 vec3 grass=m*vec3(.54,.7,.51)+detail*.22;
 vec3 scree=vec3(.69,.76,.836)*(.59*limestone+detail*.76)*(.8+m.r)*(.68+.57*cavities);
 vec3 albedo=mix(mix(trees_col,grass,treeline),scree,max(crag,smoothstep(690.,1440.,h+450.*m.g)*.76));
 albedo=mix(albedo,vec3(.84,.91,1.)*(.62+detail.g),snow);
 float sun=max(0.,dot(norm,vec3(-.7711,.31836,.55141)));
 // Add directional relief at the scale of the strata. Keep the large
 // cast shadow field in charge of which faces can receive direct light.
 float fissure=dot(limestone,vec3(.2126,.7152,.0722))-.162;
 float relief=clamp(fissure*1.84+detail.r-.18,-.36,.37);
 sun=clamp(sun+relief*crag*smoothstep(.035,.214,sun)*.67,0.,1.);
 float extent=max(abs(p.x),abs(p.z));
 float area=float(textureSize(shade,0).x);
 float canopy=texture(shade,p.xz/area+.5).r*(1.-smoothstep(.455*area,.5*area,extent));
 albedo*=1.-.64*canopy;
 // Replace disappearing silhouettes with an overhead bake from the same
 // six adult trees. Taper below the snow line and preserve exposed scree.
 float timber=smoothstep(930.,1510.,dist)*(1.-treeline)*(1.-crag);
 vec2 grove=texture(crowns,p.xz/1024.,-.28).rg;
 float aperture=mix(1.,.43+1.08*grove.r,timber);
 float beam=mix(1.,.19+2.64*grove.g,timber);
 vec3 lit=albedo*(vec3(.305,.412,.545)*(.45+UV.y)*aperture
          +vec3(2.08,1.68,1.17)*sun*UV.x*(1.-cover)*beam);
 // Match the weather controller's surface fog in linear light where the
 // high-resolution terrain ends. Thinner alpine air preserves the far peaks.
 float valley=1.-smoothstep(164.,1040.,h);
 vec3 clear=mix(vec3(.19,.303,.409),vec3(.338,.468,.591),valley);
 vec3 air=mix(clear,vec3(.223,.301,.376),cover);
 float optical=dist*(.000131+.000232*valley+.00275*cover+.00136*cover*cover);
 float trans=exp(-optical-.039*valley);
 // Distant ridges are rendered past the extent of the local fog volume.
 // Match the forward scattering over the valley between camera and ridge.
 vec3 sight=normalize(p-CAMERA_POSITION_WORLD);
 float towards=max(0.,dot(sight,vec3(-.7711,.31836,.55141)));
 float haze=pow(towards,17.)*(1.-cover)*smoothstep(200.,980.,dist);
 ALBEDO=mix(mix(air,lit,trans),vec3(1.91,1.518,1.031),.84*haze);
}
