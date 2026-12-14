// Reflection rays are launched from the actual fragment in world space.
// Grid entries are static. No colour history, probe origin, or image-space
// depth lookup is used here. Distances and intersection tests are in metres.
uniform sampler2D ray_stone:source_color,filter_linear_mipmap,repeat_enable;
uniform sampler2D ray_wall:source_color,filter_linear_mipmap,repeat_enable;
uniform sampler2D ray_cliff:source_color,filter_linear_mipmap,repeat_enable;
uniform sampler2D ray_humus:source_color,filter_linear_mipmap,repeat_enable;
uniform sampler2D ray_lane:filter_linear_mipmap,repeat_enable;
uniform float ray_length;
uniform vec4 body_x;
uniform vec4 body_y;
uniform vec4 body_z;
uniform sampler2D ray_index:filter_nearest,repeat_disable;
uniform sampler2D ray_data:filter_nearest,repeat_disable;
uniform sampler2D ray_terrain:filter_linear,repeat_disable;
uniform sampler2DArray ray_forest:source_color,filter_linear_mipmap,repeat_disable;
uniform sampler2D ray_alps:source_color,filter_linear_mipmap,repeat_enable;
uniform sampler2D ray_clouds:source_color,filter_linear_mipmap,repeat_enable;
uniform sampler2D ray_grey:source_color,filter_linear_mipmap,repeat_enable;
uniform bool ray_on;
uniform float ray_step=2.;
uniform float ray_cover=0.;
uniform float road_station;
uniform vec4 road_plane;
uniform vec4 road_axis;
float ground_h(vec2 p){
    return textureLod(ray_terrain,.5+vec2(p.x,-p.y)/(vec2(textureSize(ray_terrain,0))*ray_step),0.).r;
}
// Refine the first sign change in height before projecting the scanned
// outcrop. Keep the footprint in metres all the way to the mip lookup.
vec3 reflected_bank(vec3 ro, vec3 r, float lo, float end, float depth, float spread){
    float h=max(.0,ro.y+lo*r.y-ground_h(ro.xz+r.xz*lo));
    float t=mix(lo,end,h/max(.001,h+depth));
    vec3 p=ro+r*t;
    float err=p.y-ground_h(p.xz);
    t=err>.0?mix(t,end,err/max(.001,err+depth)):mix(lo,t,h/max(.001,h-err));
    p=ro+r*t;
    float d=ray_step*.63;
    vec2 slope=vec2(ground_h(p.xz-vec2(d,0.))-ground_h(p.xz+vec2(d,0.)),
                    ground_h(p.xz-vec2(0.,d))-ground_h(p.xz+vec2(0.,d)));
    vec3 n=normalize(vec3(slope.x,2.*d,slope.y));
    float sun=max(0.,dot(n,vec3(-.771,.318,.551)));
    float w=max(.001,t*spread);
    float lod=clamp(log2(w*.126*float(textureSize(ray_cliff,0).x)),0.,9.);
    vec3 rock=mix(textureLod(ray_cliff,p.xy*.126,lod).rgb,textureLod(ray_cliff,p.zy*.126,lod).rgb,
                  abs(n.x)/(.001+abs(n.x)+abs(n.z)));
    vec3 loam=textureLod(ray_humus,p.xz*.24,lod+.89).rgb;
    vec3 base=mix(rock*vec3(.61,.67,.75),loam*vec3(.498,.775,.479),smoothstep(.62,.926,n.y));
    return base*(vec3(.36,.46,.57)+sun*(1.-ray_cover)*vec3(2.44,2.02,1.58));
}
vec4 item_at(int id){return texelFetch(ray_data,ivec2(id&2047,id>>11),0);}
vec3 hill_light(vec3 r, float spread){
    float a=atan(r.x,-r.z)/TAU+.9491;
    float e=asin(clamp(r.y,-1.,1.));
    float mip=clamp(log2(max(.0008,spread)*670.),.0,5.9);
    float ridge=e+.155*(1.-smoothstep(.5,1.2,abs(e)));
    vec3 hill=textureLod(ray_alps,vec2(a,.5-ridge/PI),mip).rgb;
    vec2 q=vec2(a,.5-max(.006,e+.102)/PI);
    vec3 high=textureLod(ray_clouds,q,mip).rgb*vec3(1.097,1.371,1.64);
    vec3 storm=textureLod(ray_grey,q-vec2(0.,-.0117),mip).rgb*vec3(.155,.168,.181);
    vec3 sky=mix(hill*mix(1.12,.49,ray_cover),mix(high,storm,ray_cover),smoothstep(.028,.154,e));
    float sun=max(0.,dot(normalize(vec3(-.7711,.31836,.55141)),r));
    sky+=vec3(1.,.822,.635)*(1.-ray_cover)*(.184*pow(sun,21.)+.89*pow(sun,345.)+3.35*pow(sun,3700.));
    sky=mix(vec3(.139,.173,.194),sky,smoothstep(-.08,.02,r.y));
    return min(vec3(9.),sky);
}
vec3 reflected_ground(vec3 p, float t, float spread){
    vec2 delta=p.xz-road_axis.xy;
    float x=dot(delta,road_axis.zw);
    float side=abs(x);
    float stripe=min(side,abs(side-4.16));
    float w=clamp(spread*t,.012,.6);
    float line=1.-smoothstep(.06-w,.07+w,stripe);
    float along=dot(delta,vec2(road_axis.w,-road_axis.z))+road_station;
    line*=mix(1.-smoothstep(1.68-w,1.68+w,abs(mod(along+4.,8.)-4.)),1.,step(1.,side));
    float gravel=smoothstep(4.61,6.44,side);
    float sun=textureLod(ray_lane,vec2(.5+clamp(x,-11.,11.)/24.,along/ray_length),0.).r;
    vec3 grain=textureLod(ray_stone,vec2(x,along)*.34,clamp(log2(1330.*w),2.,9.)).rgb;
    float track=abs(x+.12*sin(along*.085));
    float rubber=exp(-5.*abs(track-.84))+.86*exp(-5.*abs(abs(track-2.17)-.77));
    vec3 stone=(vec3(.027,.03,.035)+grain*vec3(2.51,3.12,3.43))*(1.-.22*rubber);
    vec3 surface=mix(stone,vec3(.094,.104,.068),gravel);
    vec3 lighting=vec3(.369,.476,.626)+sun*(1.-ray_cover)*vec3(1.24,.93,.636);
    return lighting*(surface+line*vec3(.405,.398,.359)*(.11/(.11+w)))*(1.-.49*ray_cover);
}
// The aerofoil and the two uprights occlude the same patch of sky on
// the rear screen and the deck, even when they are outside the camera.
vec3 near_trim(vec3 ro,vec3 r,vec3 far_light,float spread){
    mat4 ray_body=transpose(mat4(body_x,body_y,body_z,vec4(0.,0.,0.,1.)));
    vec3 q=(ray_body*vec4(ro,1.)).xyz;
    vec3 v=mat3(ray_body)*r;
    float mask=0.;
    if(q.z>.29&&q.y<1.287&&v.y>.022){
        for(int k=0;k<2;k++){
            float slope=k==0?.084:.282;
            float base=k==0?1.312:1.351;
            float z=k==0?1.345:1.762;
            float t=(base-q.y+(q.z-z)*slope)/max(.0001,v.y-v.z*slope);
            vec3 p=q+t*v;
            float d=max(abs(p.x)-.97,max(z-p.z,p.z-(k==0?1.772:2.)));
            float w=clamp(.004+spread*t,.003,.034);
            mask=max(mask,(1.-smoothstep(-w,w,d))*step(0.,t)*step(t,2.4));
        }
        for(int k=0;k<2;k++){
            float side=float(k)*2.-1.;
            float t=(side*.452-q.x)/(abs(v.x)<.0001?.0001:v.x);
            vec3 p=q+v*t;
            float h=clamp((p.y-.906)/.435,0.,1.);
            float gap=abs(p.z-1.494+.24*h)-.089;
            float w=clamp(.025+spread*t,.025,.08);
            float d=max(gap,max(.902-p.y,p.y-1.35));
            mask=max(mask,(1.-smoothstep(-w,w,d))*step(.015,t)*step(t,1.18));
        }
    }
    if(abs(q.x)>.54&&q.y<.903&&q.z<-.25&&q.z> -1.77&&v.y>.02){
        vec3 d=(vec3(sign(q.x)*.904,.944,-.795)-q)*vec3(9.7,16.,12.);
        vec3 u=normalize(v*vec3(9.7,16.,12.));
        mask=max(mask,(1.-smoothstep(.91,1.12,length(cross(d,u))))*step(0.,dot(d,u)));
    }
    return mix(far_light,vec3(.012,.015,.021)+far_light*.043,mask);
}
vec4 trace_environment(vec3 eye,vec3 incident,vec3 direction,float rough,float varnish){
    vec3 r=normalize(direction);
    float footprint=min(.068,length(fwidth(r))*.48);
    float spread=max(.0009,footprint+.056*rough*rough+.18*varnish*varnish);
    if(!ray_on)return vec4(0.);
    vec3 ro=eye+incident*.002;
    float slope=dot(r,road_plane.xyz);
    float plane_h=dot(ro,road_plane.xyz)+road_plane.w;
    float ground_t=slope<-.0001?max(.02,-plane_h/slope):1000.;
    float distance_xz=length(r.xz);
    vec3 sky=hill_light(r,spread);
    float wet=ray_cover;
    float brightness=mix(1.16,.84,wet);
    vec3 result=sky;
    float closest=1000.;
    if(ground_t*distance_xz<10.2){
        closest=ground_t;
        result=reflected_ground(ro+ground_t*r,ground_t,spread);
    }
    vec2 m=vec2(r.x<0.?-1.:1.,r.z<0.?-1.:1.);
    vec2 inv=m/max(abs(r.xz),vec2(.00001));
    vec2 right=vec2(-r.z,r.x)/max(distance_xz,.00001);
    ivec2 bin=ivec2(floor(ro.xz*.125));
    vec2 dt=8.*abs(inv);
    vec2 entry=(8.*(vec2(bin)+max(m,vec2(0.)))-ro.xz)*inv;
    float start=.001;
    if(closest*distance_xz<min(3.6,5.68-abs(dot(ro.xz-road_axis.xy,road_axis.zw))))return vec4(result*brightness,1.);
    if(r.y>.965)return vec4(result*brightness,1.);
    float canopy=1.;
    vec3 scatter=vec3(0.);
    // A turn can move the camera by a full frame without moving the ray grid.
    // Process the cells in front-to-back order, with no time-slicing.
    for(int i=0;i<11;i++){
        float stop=min(min(entry.x,entry.y),55.);
        if(start>=min(closest,55.) || (r.y>.12&&start*r.y>35.))break;
        float lo=ro.y+r.y*start,hi=ro.y+r.y*stop;
        vec4 head=texelFetch(ray_index,bin+ivec2(128),0);
        float hit=min(stop,closest);
        vec4 surface=vec4(0.);
        if(head.y>.0&&max(lo,hi)>head.z&&min(lo,hi)<head.w){
            int last=int(head.x)+2*int(head.y);
            for(int j=int(head.x);j<last;j+=2){
                vec4 a=item_at(j);
                if(a.w<.0){
                    vec4 b=item_at(j+1);
                    vec2 span=b.xz-a.xz;
                    float denom=span.x*r.z-span.y*r.x;
                    if(abs(denom)<.0001)continue;
                    vec2 q=ro.xz-a.xz;
                    float t=(q.x*span.y-q.y*span.x)/denom;
                    float u=(q.x*r.z-q.y*r.x)/denom;
                    if(t<start||t>hit||u<0.||u>1.)continue;
                    float y=ro.y+t*r.y-mix(a.y,b.y,u);
                    if(a.w< -1.5){
                        if(y>2.75||y<-.17)continue;
                        vec2 wall_uv=vec2((b.w+u*length(span))/3.4,1.-(y+.62)/3.24);
                        float lod=clamp(log2(max(.001,t*spread)*float(textureSize(ray_wall,0).x)/3.4),0.,9.);
                        float light=max(0.,dot(normalize(vec2(span.y,-span.x))*sign(span.x*r.z-span.y*r.x),vec2(-.771,.551)));
                        vec3 stone=textureLod(ray_wall,wall_uv,lod).rgb*vec3(.43,.46,.49);
                        float cap=smoothstep(2.49,2.56,y);
                        surface=vec4(mix(stone,vec3(.313,.3,.268),cap)*
                                (vec3(.39,.485,.59)+vec3(2.39,2.,1.69)*(light+.22*cap)*(1.-wet)),1.);
                    }else{
                        float band=min(y-.33,.656-y);
                        float upright=abs(u-.5)-.478;
                        if(band<0.&&(upright<0.||y<-.09||y>.66))continue;
                        float a3=clamp(u*3.,0.,2.99999);
                        int shade=int(b.w)>>(int(a3)*6);
                        float sun=mix(float(shade&63),float((shade>>6)&63),smoothstep(0.,1.,fract(a3)))/63.;
                        vec2 across=normalize(vec2(span.y,-span.x));
                        across*=sign(-dot(across,r.xz));
                        float facing=max(0.,dot(across,vec2(-.771,.551)));
                        float w=min(.13,t*spread);
                        float width=.033+.42*w;
                        float bump=(abs(y-.496)-.09)/width;
                        float rib=exp(-bump*bump)*.033/width;
                        float edge=smoothstep(.615-w,.642+w,y);
                        vec3 silver=vec3(.078,.095,.127)*(.88+1.26*rib+1.09*edge);
                        silver+=vec3(1.,.85,.67)*sun*(1.-wet)*(.033+.183*facing+.127*edge+.202*rib);
                        silver*=mix(.47,1.,smoothstep(-.005,.025,band));
                        surface=vec4(silver,1.);
                    }
                    hit=t;
                }else{
                    // The reflected tree and the foreground tree share a trunk
                    // position, height, width and species.
                    vec2 q=a.xz-ro.xz;
                    float t=dot(q,r.xz)/max(.000001,dot(r.xz,r.xz));
                    if(t<start||t>hit)continue;
                    float y=(ro.y+t*r.y-a.y)/a.w;
                    if(y<0.||y>1.)continue;
                    vec4 spec=item_at(j+1);
                    float lateral=dot(q,right)/spec.x;
                    if(abs(lateral)>.313)continue;
                    vec2 uv=vec2(.5-sign(spec.y)*lateral*1.6,1.-y);
                    float lod=clamp(log2(max(1.,512.*t*spread/a.w)),0.,6.);
                    vec4 leaf=textureLod(ray_forest,vec3(uv,abs(spec.y)-1.),lod);
                    float opacity=smoothstep(.116,.487,leaf.a);
                    if(opacity<.02)continue;
                    surface=vec4(vec3(.012,.018,.013)+leaf.rgb*vec3(2.02,2.31,2.19)*(.55+1.49*y),opacity);
                    hit=t;
                }
            }
        }
        if(stop>3.4 && (r.y<.36 || start<12.) && hit<115.){
            float g=ground_h(ro.xz+r.xz*hit);
            if(ro.y+hit*r.y<g-.08){
                surface=vec4(reflected_bank(ro,r,start,hit,g-ro.y-hit*r.y,spread),1.);
            }
        }
        if(surface.w>.0){
            float mist=smoothstep(32.,55.,hit);
            scatter+=canopy*surface.w*mix(surface.rgb*mix(1.,.58,wet),sky,mist);
            canopy*=1.-surface.w;
            if(canopy<.01)break;
        }
        start=stop;
        if(entry.x<entry.y){entry.x+=dt.x;bin.x+=int(m.x);}
        else{entry.y+=dt.y;bin.y+=int(m.y);}
    }
    return vec4((scatter+canopy*result)*brightness,1.);
}
