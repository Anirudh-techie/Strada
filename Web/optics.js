import * as T from "three"

// Keep the lighting linear until the final composite. HUD elements are HTML
// over the finished frame and stay sharp regardless of exposure and weather.
export function optics(renderer,camera){
  if(!renderer.extensions.has("EXT_color_buffer_float"))return null
  const size=new T.Vector2()
  const frame=new T.WebGLRenderTarget(1,1,{
    type:T.HalfFloatType,depthTexture:new T.DepthTexture(1,1),samples:Math.min(4,renderer.capabilities.maxSamples)
  })
  const bright=new T.WebGLRenderTarget(1,1,{type:T.HalfFloatType,depthBuffer:false})
  const lens=new T.OrthographicCamera(-1,1,1,-1,0,1)
  const quad=new T.Mesh(new T.PlaneGeometry(2,2))
  quad.frustumCulled=false
  const uniforms={
    source:{value:frame.texture},zMap:{value:frame.depthTexture},halo:{value:bright.texture},
    resolution:{value:size},planes:{value:new T.Vector2(camera.near,camera.far)},
    wet:{value:0},age:{value:0},air:{value:0},speed:{value:0}
  }
  function pass(fragmentShader){
    return new T.ShaderMaterial({uniforms,depthTest:false,depthWrite:false,
      vertexShader:"varying vec2 coord;void main(){coord=uv;gl_Position=vec4(position.xy,0.,1.);}",
      fragmentShader:"varying vec2 coord;uniform sampler2D source;uniform vec2 resolution;\n"+fragmentShader})
  }
  const extract=pass(`
    void main(){
      vec3 sum=vec3(0.);
      for(int i=0;i<4;i++){
        vec2 d=(vec2(float(i%2),float(i/2))-.5)*2.;
        vec3 lit=texture2D(source,coord+d/resolution).rgb;
        float peak=max(max(lit.r,lit.g),lit.b);
        sum+=lit*smoothstep(.87,2.19,peak);
      }
      gl_FragColor=vec4(min(sum*.25,vec3(6.)),1.);
    }`)
  const finish=pass(`
    uniform sampler2D zMap,halo;
    uniform vec2 planes;
    uniform float age,air,wet,speed;
    float depth(vec2 uv){
      float z=textureLod(zMap,uv,0.).x;
      return planes.x*planes.y/(planes.y-z*(planes.y-planes.x));
    }
    float noise(vec2 p){
      vec3 x=fract(p.xyx*vec3(.1031,.103,.0973));
      x+=dot(x,x.yzx+33.33);
      return fract((x.x+x.y)*x.z);
    }
    // Estimate contact darkening from pairs of horizon slopes. Reject far
    // samples to avoid outlining silhouettes against the sky.
    float occlusion(vec2 uv){
      float z=depth(uv);
      if(z>61.)return 1.;
      float result=0.;
      vec2 axis=vec2(.951,.309);
      float reach=clamp(.105*resolution.y/z,2.,21.);
      for(int i=0;i<6;i++){
        float r=reach*(.17+.16*float(i));
        vec2 off=axis*r/resolution;
        vec2 dz=z-vec2(depth(uv+off),depth(uv-off));
        float width=r*z/resolution.y;
        vec2 slope=dz*inversesqrt(dz*dz+width*width);
        float weight=1.-smoothstep(.20,.79,max(abs(dz.x),abs(dz.y)));
        result+=max(0.,slope.x+slope.y-.093)*weight;
        axis=mat2(.362,.932,-.932,.362)*axis;
      }
      return 1.-min(.38,result*.071)*(1.-smoothstep(29.,61.,z));
    }
    // Each patch of water has a lifetime and its own breakaway speed.
    vec3 bead(vec2 p,float scale,float salt){
      vec2 cell=p*scale+salt;
      vec2 tile=floor(cell);
      float n=noise(tile),m=noise(tile+18.);
      float phase=fract(age*(.12+.18*m)+n*9.);
      vec2 q=fract(cell)-.5+vec2(.55*(m-.5),.38*(noise(tile-65.)-.5));
      q.y+=phase*.18-.09;
      q.x+=.055*sin(phase*3.+n*87.);
      float w=.026+.087*m*m;
      float stretch=1.+speed*(.34+1.32*m);
      q.y/=stretch;
      q.y+=q.x*q.x*(.74+speed);
      q/=w;
      float on=smoothstep(.64,.8,n)*smoothstep(.02,.19,phase)*(1.-smoothstep(.74,.99,phase));
      float d=length(q);
      float edge=1.-smoothstep(.68,1.06,d);
      return vec3(q*edge*on,edge*on);
    }
    void main(){
      vec2 p=(coord-.5)*vec2(resolution.x/resolution.y,1.);
      vec2 uv=coord;
      float ao=occlusion(uv);
      vec3 drops=vec3(0.);
      if(wet>.001){
        // Two opposing fades let the lens shed drops without a global jump.
        float life=fract(air/4.);
        float other=fract(air/4.+.5);
        vec3 a=bead(p*(1.-life*.115)+vec2(.004,-.038)*life,16.,7.)*sin(3.14159*life);
        vec3 b=bead(p*(1.-other*.067)-vec2(.002,.022)*other,29.,36.)*sin(3.14159*other);
        drops=(a+b)*wet*smoothstep(.147,.52,length(p));
        uv-=drops.xy*.024;
      }
      vec3 c=texture2D(source,uv).rgb*ao;
      if(drops.z>.005){
        c.r=texture2D(source,uv-.005*drops.xy).r;
        c.b=texture2D(source,uv+.005*drops.xy).b;
        c*=1.-drops.z*.13;
        c+=vec3(.164,.20,.228)*max(0.,drops.y);
      }
      vec3 glow=texture2D(halo,uv).rgb*.14;
      for(int i=0;i<8;i++){
        float a=float(i)*.7854;
        vec2 offset=vec2(cos(a),sin(a))/resolution;
        glow+=texture2D(halo,uv+offset*4.2).rgb*.073;
        glow+=texture2D(halo,uv+offset*10.5).rgb*.034;
      }
      c+=glow*.134;
      float l=dot(c,vec3(.2126,.7152,.0722));
      c=mix(vec3(l),c,.963);
      c*=mix(vec3(.963,.995,1.045),vec3(1.032,1.008,.96),smoothstep(.055,.58,l));
      c*=1.-.122*smoothstep(.095,1.12,dot(p,p));
      gl_FragColor=vec4(c,1.);
      #include <tonemapping_fragment>
      #include <colorspace_fragment>
      gl_FragColor.rgb+=(noise(gl_FragCoord.xy)-.5)/255.;
    }`)
  return function render(scene,dt,wet,speed){
    renderer.getDrawingBufferSize(size)
    if(frame.width!==size.x||frame.height!==size.y){
      frame.setSize(size.x,size.y)
      bright.setSize(Math.ceil(size.x/4),Math.ceil(size.y/4))
    }
    uniforms.wet.value=wet;uniforms.age.value+=dt
    uniforms.air.value+=dt*(.37+.034*speed)
    uniforms.speed.value=Math.min(1.5,speed/44)
    renderer.setRenderTarget(frame);renderer.render(scene,camera)
    quad.material=extract;renderer.setRenderTarget(bright);renderer.render(quad,lens)
    quad.material=finish;renderer.setRenderTarget(null);renderer.render(quad,lens)
  }
}
