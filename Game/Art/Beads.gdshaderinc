// Fine beads pin to the wax. Larger drops drift along the surface at two
// different rates and stretch into rivulets under high air pressure.
uniform vec2 advection=vec2(0.);
uniform float film = 0.;
uniform float flow = 0.;
uniform float rain_clock = 0.;
vec3 beadHash(vec2 p){
 vec3 v=fract(p.xyx*vec3(.101,.132,.173));
 v+=dot(v,v.zxy+39.75);
 return fract((v.xxy+v.yzz)*v.zyx);
}
vec4 drops(vec2 p,float scale,float seed,float mobile) {
 vec2 grid=p*scale+seed;
 vec2 pixel=fwidth(grid);
 grid.y+=fract(floor(grid.x)*.618034)*5.17;
 vec3 id=beadHash(floor(grid));
 float age=fract(id.z+rain_clock*(.029+id.x*.054));
 float big=smoothstep(.58,.972,id.x);
 float size=(.056+.194*id.x*id.x)*smoothstep(0.,.171,age)*(1.-smoothstep(.815,.999,age));
 size*=smoothstep(id.y*.802,id.y*.802+.185,film);
 vec2 q=fract(grid)-.5-(id.yz-.5)*mix(vec2(.65),vec2(.329,.15),big);
 float slide=(smoothstep(.283,.96,age)-.5)*big;
 q.y+=slide*.113*(1.-flow);
 float stretch=mobile*flow*flow*big;
 q.x+=.026*sin(q.y*11.+id.z*7.)*stretch;
 q/=vec2(1.-.133*stretch,1.+.506*stretch);
 q.x*=1.+q.y*(1.13*stretch-.14+.65*(id.y-.5));
 q.x+=q.y*(id.z-.5)*.274;
 q*=1.+.057*sin(22.*q.x+id.z*15.)*sin(q.y*16.+id.y*16.);
 float aa=clamp(length(pixel)*.416,.008,.183);
 float d=length(q);
 float coverage=(1.-smoothstep(size-aa,size+aa,d))*smoothstep(.002,max(.042,.71*aa),size);
 vec2 r=q/max(.01,size);
 float radius=min(1.,length(r));
 // The slope steepens continuously towards the pinned contact line.
 vec2 slope=.71*r*inversesqrt(max(.182,1.-.84*radius*radius));
 float rim=smoothstep(.674,1.,radius);
 return vec4(slope*coverage,coverage,rim*coverage);
}
float enamelWater(vec3 pos,vec3 n,mat3 m,inout vec3 surface,inout float gloss,inout float coat) {
 if(film>.001){
    // Rear glass faces approximately +Y/-Z in the source mesh.
    bool side=abs(n.x)>.74;
    bool end=abs(n.z)>.74;
    // Imported body has +Z towards the nose and +X to the left.
    vec2 p=side?pos.yz:end?pos.xy:vec2(pos.x,pos.z-.37*pos.y);
    vec2 wind=side?vec2(-rain_clock*.002,-advection.y):end?vec2(-advection.x,-rain_clock*.006):vec2(-advection.x,-advection.y);
    #ifdef ROAD_CAR
    wind=side?vec2(-rain_clock*.002,advection.y):end?vec2(advection.x,-rain_clock*.006):vec2(advection.x,advection.y);
    #ifdef WIPER_PANE
    if(front_pane&&pos.z<0.)p=vec2(pos.x,dot(pos.yz,pane_axis.xy)-pane_axis.z);
    #endif
    #endif
    vec2 q=p-.54*wind;
    q.x+=.0028*sin(22.*p.y+6.*p.x);
    vec4 bead=drops(q,33.,.64,1.);
    bead+=(1.-bead.z)*.92*drops(p-wind*.21,66.,3.7,.72);
    bead+=(1.-bead.z)*.64*drops(p,137.,5.1,0.);
    #ifdef WIPER_PANE
    float wake=0.;
    if(front_pane&&wiping>.5){
       // Pane and flexible arms use a common coordinate system in car space.
       #ifdef ROAD_CAR
       vec2 plane=vec2(pos.x,dot(pos.yz,pane_axis.xy)-pane_axis.z);
       #else
       vec3 car=pos*vec3(-.964,.982,-.993)+vec3(0.,.001,-.205);
       vec2 plane=vec2(car.x,dot(car.yz,vec2(.602795,.797896)));
       #endif
       vec4 a=wipe(plane,track_a,sweep_a);
       vec4 b=wipe(plane,track_b,sweep_b);
       float elapsed=min(a.x,b.x);
       float buildup=.15+.78*beadHash(floor(q*52.)).x;
       bead*=smoothstep(buildup*.29,buildup,elapsed*(.71+flow*.22));
       float ridge=max(a.y,b.y)+.23*max(a.w,b.w);
       vec2 dir=plane-(a.x<=b.x?track_a.xy:track_b.xy);
       float radius=length(dir);
       float trails=sin(radius*481.+1.7*sin(radius*127.)+.23*dir.x);
       wake=film*(a.x<=b.x?a.z:b.z)*(.53+.47*trails);
       bead.xy+=normalize(dir+.0001)*wake*.077;
       bead+=vec4(normalize(vec2(dir.y,-dir.x)+.0001),.66,.54)*(.66*ridge*film);
    }
    #endif
    float coverage=bead.z;
    if(!side&&!end)bead.y=-bead.y;
    vec3 delta=side?vec3(0.,bead.x,bead.y):end?vec3(bead.xy,0.):vec3(bead.x,0.,-bead.y);
    vec3 perturb=m*(delta-n*dot(delta,n));
    vec3 original=surface;
    surface=normalize(original+perturb*.89);
    coat=mix(coat,.034,film*.48+coverage*.49);
    gloss=mix(gloss,.074,.36*film+.61*coverage);
    // Narrow sky catch and a weaker inverted caustic. Outside the glint the
    // cap takes its colour from the same live reflection as the base panel.
    vec3 cap=normalize(vec3(bead.xy/max(.36,coverage),1.));
    float sparkle=pow(max(0.,dot(cap,normalize(vec3(-.24,.55,.82)))),37.);
    float caustic=pow(max(0.,dot(cap,normalize(vec3(.18,-.67,.74)))),14.);
    float glint=coverage*(.284*sparkle+.097*caustic)+.048*bead.w;
    #ifdef WIPER_PANE
    gloss+=wake*.106;
    glint+=wake*.038;
    #endif
    return glint;
 }
 return 0.;
}
