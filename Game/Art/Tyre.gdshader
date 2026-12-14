shader_type spatial;
render_mode cull_disabled;
uniform sampler2D mould : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D size_band : filter_linear_mipmap_anisotropic,repeat_disable;
uniform float film=0.;
uniform float radius=.355;
varying vec3 p;
varying vec3 n;
void vertex(){p=VERTEX;n=NORMAL;}
float strip(float r,float w,float aa){return clamp((w-abs(r))/aa+.5,0.,1.);}
void fragment(){
 // The local axis of both wheel meshes is Y. All mould features rotate with
 // the wheel instead of sliding over the stationary brake hardware.
 float x=abs(p.y);
 float r=length(p.xz);
 float distance=radius-r;
 float angle=atan(p.z,p.x);
 float roll=angle*radius;
 float wall=smoothstep(.34,.79,abs(n.y));
 float aa=max(.001,length(fwidth(p)));
 float vis=1.-smoothstep(.008,.026,aa);
 float side=1.-smoothstep(.002,.007,aa);
 float rough=texture(mould,vec2(roll,distance+p.y)*2.3).r;
 float rib=strip(distance-.023,.0016,aa)+strip(distance-.073,.0021,aa);
 float band=smoothstep(.026,.032,distance)*(1.-smoothstep(.065,.069,distance));
 float stria=sin(angle*244.+distance*131.);
 float stamp=step(.5,sin(6.*angle+.4))*band;
 float u=atan(-p.z,-p.x)*sign(p.y);
 vec2 st=vec2(.5+u*.854,.5+(distance-.048)*29.);
 float ink=texture(size_band,vec2(st.x,(st.y+step(.364,radius))*.5)).r;
 ink*=step(0.,min(st.y,1.-st.y))*step(0.,min(st.x,1.-st.x))*wall*vis;
 float lip=1.-smoothstep(.004,.017,distance);
 float lane=abs(x-(radius>.364?.085:.064));
 float channel=max(strip(lane,.0059,aa),strip(x-.016,.0043,aa));
 float sipe=abs(fract((roll+.35*x+1.42*x*x)*16.)-.5);
 float cut=strip(sipe,.031,aa*16.)*smoothstep(.062,.104,x);
 float tread=max(channel,cut);
 float rubber=.013+.014*(rough-.498)+.003*lip+.012*ink;
 rubber+=wall*(vis*(rib*.0105+band*.003)+side*(stamp*.0035*stria));
 rubber*=1.-(1.-wall)*tread*vis*.67;
 rubber*=mix(.68,1.,COLOR.r);
 ALBEDO=vec3(.963,.989,1.034)*rubber*(1.-film*.29);
 ROUGHNESS=.63+.14*(rough-.5)-.109*wall-.057*vis*rib;
 // The stored orientation spins. Project the rubber back onto the
 // stationary arch to shade tread and sidewall in the wheel well.
 float top=(mat3(MODEL_MATRIX)*p).y/radius;
 float cavity=smoothstep(.32,.977,top)*(.94-.36*wall);
 float contact=1.-smoothstep(-1.,-.76,top);
 float exposure=(1.-cavity)*(1.-.53*contact);
 ALBEDO*=vec3(.754,.798,.865)*exposure;
 AO=exposure;
 AO_LIGHT_AFFECT=.63;
 SPECULAR=.281*sqrt(exposure);
 ROUGHNESS-=.148*ink;
 CLEARCOAT=.58*film*exposure;
 CLEARCOAT_ROUGHNESS=.226;
}
