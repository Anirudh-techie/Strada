shader_type sky;
uniform sampler2D panorama : source_color,filter_linear_mipmap,repeat_enable;
uniform sampler2D clouds : source_color,filter_linear_mipmap,repeat_enable;
uniform sampler2D stormcloud : source_color,filter_linear_mipmap,repeat_enable;
uniform float cover=0.;
void sky(){
 vec3 d=normalize(EYEDIR);
 float a=atan(d.x,-d.z)/TAU;
 float e=asin(clamp(d.y,-1.,1.));
 float ridge=e+.155*(1.-smoothstep(.5,1.2,abs(e)));
 float lod=AT_CUBEMAP_PASS?1.6:0.;
 vec3 alps=textureLod(panorama,vec2(a+.9491,.5-ridge/PI),lod).rgb;
 vec3 high=textureLod(clouds,vec2(a+.9491,.5-max(.006,e+.102)/PI),lod).rgb;
 vec3 env=mix(alps*1.12,high*vec3(1.097,1.371,1.64),smoothstep(.029,.147,e));
 env=mix(vec3(.138,.172,.191),env,smoothstep(-.07,.021,d.y));
 vec3 cloud=textureLod(stormcloud,vec2(a+.9491,.5-max(.001,e+.065)/PI),lod).rgb;
 vec3 grey=mix(alps*.49,cloud*vec3(.155,.168,.181),smoothstep(.006,.146,e));
 env=mix(env,grey,cover*smoothstep(-.1,.03,d.y));
 float cos_angle=max(0.,dot(d,normalize(vec3(-.7711,.31836,.55141))));
 // Sky radiance includes the atmospheric aureole. Direct specular is supplied by the sun.
 float corona=pow(cos_angle,21.)*.184+pow(cos_angle,345.)*.89+pow(cos_angle,3700.)*3.35;
 env+=vec3(1.,.831,.615)*(1.-cover)*(corona+(AT_CUBEMAP_PASS?0.:smoothstep(.99998,.999991,cos_angle)*16.));
 COLOR=min(vec3(AT_CUBEMAP_PASS?4.8:25.),env);
}
