shader_type spatial;
render_mode cull_disabled;
uniform sampler2D field : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D stone : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D detail : hint_normal,filter_linear_mipmap,repeat_enable;
uniform sampler2D loam : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D loam_normal : hint_normal,filter_linear_mipmap,repeat_enable;
uniform sampler2D cliff : hint_normal,filter_linear_mipmap,repeat_enable;
uniform sampler2D meadow : source_color,filter_linear_mipmap,repeat_enable;
uniform sampler2D trail : source_color,filter_linear_mipmap,repeat_enable;
uniform sampler2D shade : filter_linear_mipmap,repeat_disable;
uniform sampler2D root_shade : filter_linear_mipmap,repeat_disable;
varying vec3 wp;
varying vec3 n;
void vertex(){wp=VERTEX;n=NORMAL;}
void fragment(){
 vec2 p=wp.xz;
 vec2 u=mat2(vec2(.86,-.5),vec2(.5,.86))*p;
 vec3 color=texture(field,p*.263).rgb;
 vec3 m=texture(field,u*.034).rgb;
 vec3 veg=texture(loam,p*.24).rgb;
 vec3 far=texture(loam,vec2(p.x+wp.y,p.y)*.014).rgb;
 vec3 tuft=texture(meadow,u*.069).rgb;
 vec3 cut=texture(trail,p*.127).rgb;
 float canopy=texture(shade,p/vec2(textureSize(shade,0))+.5).r;
 float bank=1.-n.y+m.r*.36+far.g*.44+tuft.r*.28;
 float contact=texture(root_shade,p/1536.+.5).r;
 // Pockets of humus gather beneath the trees and interrupt exposed rock.
 float mask=smoothstep(.232,.48,bank+.21*(cut.r-.16)-.13*contact-.07*canopy);
 float eye_range=distance(wp,CAMERA_POSITION_WORLD);
 vec3 face=pow(abs(normalize(n)),vec3(4.));
 face/=max(.001,dot(face,vec3(1.)));
 vec3 b=texture(stone,wp.zy*.126).rgb*face.x
       +texture(stone,wp.xz*.126).rgb*face.y
       +texture(stone,wp.xy*.126).rgb*face.z;
 vec3 scree=texture(stone,vec2(dot(wp.xz,vec2(.037,.063)),wp.y*.082)).rgb;
 b=mix(b,scree,.27)*(.43+2.2*cut.g);
 // At lake scale the 8 m material is in its last mips. Blend in eroded
 // outcrops with world-space relief on the two vertical projection planes.
 float bluff=smoothstep(150.,370.,eye_range)*(1.-smoothstep(.64,.89,n.y));
 if(bluff>.001){
    vec2 bed=vec2(wp.y*.15,wp.y+dot(wp.xz,vec2(.08,-.14)));
    vec2 east=(bed+vec2(wp.z,0.))*.0165;
    vec2 north=(bed+vec2(-wp.x,0.))*.0165;
    vec3 shelf=mix(texture(stone,north).rgb,texture(stone,east).rgb,face.x/(.001+face.x+face.z));
    float veins=texture(stone,vec2(dot(wp.xz,vec2(.009,.007)),bed.y*.019)).r;
    vec3 strata=shelf*(.48+2.43*veins)*(.51+2.13*far.g);
    b=mix(b,strata,.79*bluff);
 }
 float forest=smoothstep(.085,.235,far.g+.048*sin(wp.y*.63)+m.r*.31+.044*sin(u.x*.21));
 vec3 alpine=vec3(.267,.59,.32)*color*(.29+2.7*m.g)*(.62+3.56*tuft.r);
 alpine=mix(alpine,tuft*vec3(.373,.925,1.09)*(.52+cut.r*2.44),.42);
 forest=clamp(forest*.72+canopy,0.,1.);
 vec3 blade=mix(alpine,veg*vec3(.392,.69,.468)*(.43+3.6*tuft.g),forest);
 blade=mix(blade,cut*vec3(.42,.59,.36),smoothstep(.16,.32,bank)*.41);
 vec3 moss=mix(veg*vec3(.396,.469,.231),alpine,.34);
 blade=mix(blade,moss,smoothstep(.06,.51,contact)*.78);
 b*=vec3(.86,.919,.998)*(.64+1.79*scree.r);
 ALBEDO=mix(blade,b*vec3(.56,.64,.69),mask)*(.72+.99*far.g)*(1.-.68*canopy);
 ALBEDO*=1.-.61*contact;
 AO=(1.-.43*canopy)*(1.-.71*contact);
 ROUGHNESS=.91;
 vec3 grass=mix(texture(detail,p*.263).rgb,texture(loam_normal,p*.24).rgb,forest);
 // Match the colour projections exactly. Convert each normal into a
 // surface slope in world space, then remove the component along the face.
 vec2 east=texture(cliff,wp.zy*.126).rg*2.-1.;
 vec2 high=texture(cliff,wp.xz*.126).rg*2.-1.;
 vec2 north=texture(cliff,wp.xy*.126).rg*2.-1.;
 vec3 field_n=vec3(0.,east.y,east.x)*face.x+vec3(high.x,0.,high.y)*face.y+vec3(north,0.)*face.z;
 vec3 axis=normalize(n);
 vec3 relief=mix(vec3(grass.x-.5,0.,grass.y-.5)*1.49,field_n*1.07,mask);
 NORMAL=normalize(mat3(VIEW_MATRIX)*(axis+relief-axis*dot(axis,relief)));
 float distant=smoothstep(79.,151.,eye_range);
 float shadow=UV.y*distant;
 float valley=UV.x;
 ALBEDO*=mix(vec3(1.),vec3(.462,.562,.671),shadow);
 ALBEDO*=1.-.227*valley;
 AO*=1.-.341*valley;
 AO_LIGHT_AFFECT=.22;
}
