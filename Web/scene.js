import * as T from "three"
import {verges} from "./verges.js"
import {forest} from "./forest.js"
import {tyreSpray} from "./spray.js"
import {optics} from "./optics.js"
import {pavement} from "./pavement.js"
import {detailedCar} from "./body.js"
import {codes,clamp,film,smooth} from "./drive.js"
const {sin,cos,PI}=Math
const v=(x=0,y=0,z=0)=>new T.Vector3(x,y,z)
const surface=p=>new T.MeshStandardMaterial(p)
function mesh(parent,g,m,shadow=true){
  const o=new T.Mesh(g,m)
  o.castShadow=shadow;o.receiveShadow=true;parent.add(o)
  return o
}
function geometry(p,uv,idx,colors){
  const g=new T.BufferGeometry()
  g.setAttribute("position",new T.Float32BufferAttribute(p,3))
  if(uv)g.setAttribute("uv",new T.Float32BufferAttribute(uv,2))
  if(colors)g.setAttribute("color",new T.Float32BufferAttribute(colors,3))
  g.setIndex(idx);g.computeVertexNormals()
  return g
}
export async function model(id,data,detail,probe){
  const base=new T.Group(),wheels=[],ghost=new T.Group()
  const bodyTick=await detailedCar(id,detail,base,wheels,probe)
  // Keep the windows and rubber distinct even at mirror resolution.
  const ghostFade={value:0}
  const ice=[1,.31,.66].map(tint=>new T.ShaderMaterial({
    transparent:true,depthWrite:false,uniforms:{fade:ghostFade,tint:{value:tint}},
    vertexShader:`
      varying vec3 n,eye;
      void main(){
        n=normalMatrix*normal;
        vec4 mv=modelViewMatrix*vec4(position,1.);
        eye=-mv.xyz;
        gl_Position=projectionMatrix*mv;
      }`,
    fragmentShader:`
      uniform float fade,tint;
      varying vec3 n,eye;
      void main(){
        vec3 normal=normalize(n);
        float rim=pow(1.-clamp(dot(normal,normalize(eye)),0.,1.),3.);
        float key=max(dot(normal,normalize(vec3(.36,.91,.27))),0.);
        vec3 c=mix(vec3(.035,.34,.48),vec3(.35,.89,1.),rim+.2*key)*tint;
        gl_FragColor=vec4(c,fade*(.17+.35*rim+.11*key));
        #include <tonemapping_fragment>
        #include <colorspace_fragment>
      }`
  }))
  let ptr=0
  while(ptr<data.byteLength){
    const [hub,kind,n,l]=new Int32Array(data,ptr,4);ptr+=16
    const g=new T.BufferGeometry()
    g.setAttribute("position",new T.BufferAttribute(new Float32Array(data,ptr,n*3),3));ptr+=12*n
    g.setIndex(new T.BufferAttribute(new Uint32Array(data,ptr,l),1));ptr+=4*l
    g.computeVertexNormals()
    // The PB is also visible to the rear camera, but never to the paint probe.
    mesh(ghost,g,ice[kind===0?0:kind<=2?1:2],false).layers.enable(3)
  }
  const ao=document.createElement("canvas");ao.width=ao.height=128
  const ctx=ao.getContext("2d"),fade=ctx.createRadialGradient(64,64,12,64,64,64)
  fade.addColorStop(0,"#000");fade.addColorStop(.48,"#000e");fade.addColorStop(1,"#0000")
  ctx.fillStyle=fade;ctx.fillRect(0,0,128,128)
  const shade=new T.MeshBasicMaterial({map:new T.CanvasTexture(ao),transparent:true,opacity:.85,depthWrite:false})
  const blob=mesh(base,new T.PlaneGeometry(2.78,5.78),shade,false)
  blob.rotation.x=-PI/2;blob.position.y=.032
  return {base,ghost,paint(race,show,dt){
    const {s,shape}=race
    base.position.set(s[0],s[2],-s[1]);base.rotation.set(s[8],-s[3],s[9],"YXZ")
    bodyTick(race,dt)
    for(const {obj,i,upright} of wheels){
      const j=24+9*i,center=v((i%2?1:-1)*shape[i<2?2:3],shape[i<2?4:5],i<2?-shape[0]:shape[1])
      obj.rotation.set(upright?0:-s[j+1],-s[j+7],0,"YXZ")
      obj.position.copy(center).sub(center.clone().applyQuaternion(obj.quaternion))
      obj.position.y+=s[j+5]
    }
    const other=show&&race.ghost()
    ghost.visible=!!other
    if(other){
      ghost.position.set(other[2],other[3],other[4]);ghost.rotation.set(other[6],-other[5],other[7],"YXZ")
      const distance=ghost.position.distanceTo(base.position)
      ghostFade.value=smooth(1.3,5.5,distance)*(1-smooth(195,265,distance))
      ghost.visible=ghostFade.value>.01
    }
    return !!other
  }}
}

// A small rear window for chase-camera races. Use the scenery layers from
// the reflection probe, plus the ghost, without drawing the player's shell.
function rearView(renderer,scene){
  const camera=new T.PerspectiveCamera(24,4,.32,2400)
  camera.layers.set(2);camera.layers.enable(3)
  const target=new T.WebGLRenderTarget(768,192,{type:T.HalfFloatType})
  const lens=new T.OrthographicCamera(-1,1,1,-1,0,1)
  const rect=new T.Vector4(),turn=new T.Quaternion().setFromEuler(new T.Euler(-.061,PI,0,"YXZ"))
  const glass=new T.Mesh(new T.PlaneGeometry(2,2),new T.ShaderMaterial({
    depthTest:false,depthWrite:false,uniforms:{rear:{value:target.texture}},
    vertexShader:"varying vec2 coord;void main(){coord=uv;gl_Position=vec4(position.xy,0.,1.);}",
    fragmentShader:`
      varying vec2 coord;
      uniform sampler2D rear;
      void main(){
        vec2 p=coord-.5;
        vec2 q=abs(p)*vec2(4.,1.)-vec2(1.92,.42);
        float edge=.08-length(max(q,0.))-min(max(q.x,q.y),0.);
        if(edge<0.)discard;
        vec2 uv=.5+p*vec2(-.97,.97)*(1.+.054*dot(p,p));
        vec3 reflected=texture2D(rear,uv).rgb*vec3(.78,.87,.94);
        vec3 trim=vec3(.009,.014,.017)+.06*exp(-abs(edge-.012)*220.);
        gl_FragColor=vec4(mix(trim,reflected,smoothstep(.026,.04,edge)),1.);
        #include <tonemapping_fragment>
        #include <colorspace_fragment>
      }`
  }))
  glass.frustumCulled=false
  return car=>{
    camera.position.set(0,1.23,1.24).applyQuaternion(car.quaternion).add(car.position)
    camera.quaternion.copy(car.quaternion).multiply(turn)
    renderer.getViewport(rect)
    renderer.setRenderTarget(target)
    renderer.render(scene,camera)
    renderer.setRenderTarget(null)
    const width=Math.round(Math.min(rect.z*.34,rect.w*1.78)),height=Math.round(width/4)
    const x=rect.z<820?rect.z*.97-width:(rect.z-width)/2
    renderer.setViewport(Math.round(x),Math.round(rect.w*.96-height),width,height)
    const clear=renderer.autoClear
    renderer.autoClear=false
    renderer.render(glass,lens)
    renderer.autoClear=clear
    renderer.setViewport(rect)
  }
}
async function texture(path,linear=false){
  const t=await new T.TextureLoader().loadAsync(window.stradaFiles?.[path]??path)
  if(!linear)t.colorSpace=T.SRGBColorSpace
  t.wrapS=t.wrapT=T.RepeatWrapping;t.anisotropy=8
  return t
}
function scenery(scene,track,road,normal,land,rock,maps,resources){
  let seed=31194
  const random=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296)
  const {points,grid,unit,heights,n}=track
  const tmt=surface({map:land,roughness:1,vertexColors:true})
  tmt.onBeforeCompile=shader=>{
    shader.uniforms.cliff={value:rock};shader.uniforms.loam={value:maps.loam};shader.uniforms.overhead={value:grove.shadeMap}
    shader.vertexShader="varying vec3 ground;\n"+shader.vertexShader.replace("#include <begin_vertex>","#include <begin_vertex>\nground=position;")
    shader.fragmentShader="varying vec3 ground; uniform sampler2D loam,overhead,cliff;\n"+shader.fragmentShader.replace("#include <map_fragment>",`
      #include <map_fragment>
      float occ=texture2D(overhead,vec2(.5)+ground.xz*vec2(1.,-1.)/2048.).r;
      float sun=smoothstep(.0,1.,occ);
      vec3 moss=texture2D(loam,ground.xz*.095).rgb*vec3(.61,.65,.62);
      diffuseColor.rgb=mix(moss,diffuseColor.rgb,clamp(sun*1.21-.06,.0,1.));
      float k=smoothstep(.26,.56,1.-vColor.g);
      vec3 crag=mix(texture2D(cliff,ground.zy*.066).rgb,texture2D(cliff,ground.xy*.077).rgb,abs(normalize(cross(dFdx(ground),dFdy(ground))).z));
      diffuseColor.rgb=mix(diffuseColor.rgb,crag*.81,k)*(.35+.65*occ);
      diffuseColor.rgb*=.75+.31*texture2D(loam,ground.xz*.61).g;
    `)
  }
  const stride=grid+1
  for(let a=0;a<grid;a+=64)for(let b=0;b<grid;b+=64){
    const p=[],uv=[],idx=[],tint=[]
    for(let j=b;j<=b+64;j++)for(let i=a;i<=a+64;i++){
      const k=j*stride+i,h=heights[k],x=(i-grid/2)*unit,z=(j-grid/2)*unit
      const slope=Math.hypot((heights[k+stride]??h)-h,(heights[k+1]??h)-h)/unit
      p.push(x,h,-z);uv.push((x+.39*h)/24,(z+.31*h)/24)
      const f=1-.61*smooth(.22,1.14,slope)
      tint.push(.73*f,.91*f,.98*f)
      const m=(j-b)*65+i-a
      if(j-b<64&&i-a<64)idx.push(m,m+1,m+65,m+1,m+66,m+65)
    }
    mesh(scene,geometry(p,uv,idx,tint),tmt,false)
  }
  const at=(r,x,h=0)=>[r.x+x*r.dz,r.h+h+r.b*x-.00145*x*x,-r.z+x*r.dx]
  function ribbon(left,right,h1,h2,m,w=1,d=7){
    const p=[],uv=[],idx=[]
    for(let i=0;i<=n;i++){
      const r=points[i%n]
      p.push(...at(r,left,h1),...at(r,right,h2));uv.push(0,i*track.ds/d,w,i*track.ds/d)
      const k=2*i
      if(i<n)idx.push(k,k+1,k+2,k+1,k+3,k+2)
    }
    mesh(scene,geometry(p,uv,idx,null),m,false)
  }
  verges(scene,track,at,maps)
  const reflect=pavement(scene,track,at,maps,road,normal)
  const rail=surface({color:0x838788,metalness:.65,roughness:.4,side:T.DoubleSide})
  rail.onBeforeCompile=shader=>{
    shader.uniforms.patina={value:maps.gravel}
    shader.vertexShader="varying vec3 zinc;\n"+shader.vertexShader.replace("#include <project_vertex>","#include <project_vertex>\nzinc=mvPosition.xyz*mat3(viewMatrix)+cameraPosition;")
    shader.fragmentShader="uniform sampler2D patina; varying vec3 zinc;\n"+shader.fragmentShader.replace("#include <color_fragment>",`
      #include <color_fragment>
      diffuseColor.rgb*=.61+.79*texture2D(patina,vec2((zinc.x+.83*zinc.z)*.76,zinc.y)).rgb;
    `)
  }
  const gravel=surface({map:maps.gravel,color:0xbeb9ae,roughness:.86,side:T.DoubleSide})
  function copies(geo,material,points,shadow=true){
    const inst=new T.InstancedMesh(geo,material,points.length),o=new T.Object3D()
    points.forEach(([pos,yaw,w=1,h=1,c=1],i)=>{
      o.position.set(...pos);o.rotation.y=yaw;o.scale.set(w,h,1);o.updateMatrix()
      inst.setMatrixAt(i,o.matrix);inst.setColorAt(i,new T.Color(c,c,c))
    })
    inst.castShadow=shadow;inst.receiveShadow=true
    scene.add(inst)
  }
  const posts=[],caps=[]
  for(const s of [-1,1]){
    ribbon(4.68*s,6.7*s,-.012,-.235,gravel,.42,4)
    for(let j=0;j<5;j++)ribbon((5.82+.06*(j%2))*s,(5.82+.06*((j+1)%2))*s,.43+j*.064,.494+j*.064,rail)
    ribbon(5.71*s,5.96*s,.752,.752,rail)
    for(let i=0;i<n;i+=4){
      const r=points[i],yaw=-Math.atan2(r.dx,r.dz)
      posts.push([at(r,5.94*s,.28),yaw])
      if(i%16===0)caps.push([at(r,5.74*s,.71),yaw])
    }
  }
  copies(new T.BoxGeometry(.13,1.02,.13),rail,posts)
  copies(new T.BoxGeometry(.075,.126,.17),surface({color:0xff712d,emissive:0x531a03}),caps,false)
  scene.traverse(o=>o.layers.enable(2))
  const grove=forest(scene,track,maps,resources,random)
  return {reflect,update:grove.update}
}
export async function createView(canvas,track,resources){
  const renderer=new T.WebGLRenderer({canvas,antialias:false,powerPreference:"high-performance"})
  renderer.shadowMap.enabled=true;renderer.shadowMap.type=T.PCFShadowMap
  renderer.toneMapping=T.ACESFilmicToneMapping;renderer.toneMappingExposure=1.01
  const scene=new T.Scene(),camera=new T.PerspectiveCamera(51,1,.09,2500)
  function size(){
    renderer.setPixelRatio(Math.min(1.5,devicePixelRatio,1920/innerWidth))
    renderer.setSize(innerWidth,innerHeight,false);camera.aspect=innerWidth/innerHeight;camera.updateProjectionMatrix()
  }
  const composite=optics(renderer,camera)
  size();addEventListener("resize",size)
  const names=["pine","fir","scots","sprig","grass","brush","flower","wall","bark","gravel","moss","loam","outcrop","paving","tree0","tree1","tree2","tree3","tree4","tree5"]
  const [sky,road,norm,land,rock,blue,clouds,...mapsList]=await Promise.all(["alpi.jpg","road.webp","normal.webp","valley.webp","cliff.webp","sky.jpg","cloud.jpg",...names.map(x=>x+".webp")].map((p,i)=>texture(p,i===2)))
  const maps=Object.fromEntries(names.map((n,i)=>[n,mapsList[i]]))
  maps.sprig.flipY=false;maps.bark.flipY=false
  maps.sprig.needsUpdate=maps.bark.needsUpdate=true
  sky.mapping=T.EquirectangularReflectionMapping
  scene.environment=sky
  const skyShell=mesh(scene,new T.SphereGeometry(1980,40,24),new T.ShaderMaterial({
    side:T.BackSide,depthWrite:false,uniforms:{sky:{value:sky},blue:{value:blue},clouds:{value:clouds},cloud:{value:0}},
    vertexShader:`varying vec3 ray;
      void main(){ray=position;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}`,
    fragmentShader:`uniform sampler2D sky,blue,clouds;uniform float cloud;varying vec3 ray;
      void main(){
        vec3 d=normalize(ray);
        float a=atan(d.x,-d.z)/6.2831853;
        float e=asin(clamp(d.y,-1.,1.));
        vec3 sun=normalize(vec3(-52.,58.,33.));
        float alignSun=max(0.,dot(d,sun));
        vec2 skyUV=vec2(a+.97,.54+e*.325);
        vec3 fair=texture2D(blue,skyUV).rgb*vec3(1.22,1.38,1.51);
        fair+=vec3(1.,.86,.61)*(.52*pow(alignSun,12.)+3.*pow(alignSun,180.)+18.*pow(alignSun,3200.));
        vec3 grey=texture2D(clouds,skyUV).rgb*vec3(.48,.55,.61);
        vec3 m=texture2D(sky,vec2(a+.75,.523+max(0.,e)*.389)).rgb;
        m=mix(m,mix(fair,grey,cloud),smoothstep(.139,.29,e));
        m=mix(vec3(.33,.39,.465),m,smoothstep(-.029,.097,e)*(.68-.43*cloud));
        gl_FragColor=vec4(m,1.);
        #include <tonemapping_fragment>
        #include <colorspace_fragment>
      }`
  }),false)
  skyShell.renderOrder=-10
  scene.environmentIntensity=.86;scene.backgroundRotation.y=2.5;scene.environmentRotation.y=2.5
  scene.fog=new T.FogExp2(0x9da9b6,.00135)
  const light=new T.DirectionalLight(0xffe4c3,3.13)
  const ambient=new T.HemisphereLight(0xe3edff,0x89857b,1.17)
  light.castShadow=true;light.shadow.mapSize.set(2048,2048);light.shadow.bias=-.00024;light.shadow.normalBias=.027
  Object.assign(light.shadow.camera,{left:-43,right:43,top:43,bottom:-43,near:1,far:175})
  scene.add(light,light.target,ambient)
  const grove=scenery(scene,track,road,norm,land,rock,maps,resources)
  // Capture the road, sun, trees and sky in linear light. No car or ghost in the probe.
  const targetCube=new T.WebGLCubeRenderTarget(384,{type:T.HalfFloatType,generateMipmaps:true,minFilter:T.LinearMipmapLinearFilter})
  const probe={value:targetCube.texture}
  const capture=new T.CubeCamera(.38,2400,targetCube);capture.layers.set(2)
  const cars=await Promise.all(codes.map((c,i)=>model(i,resources[c],resources[c+"-body"],probe)))
  for(const car of cars)scene.add(car.base,car.ghost)
  const sun=v(-52,58,33),across=v().crossVectors(v(0,1,0),sun).normalize(),vertical=v().crossVectors(sun,across).normalize()
  let yaw=null,pitch=0
  const drops=new Float32Array(1900*6)
  for(let i=0;i<drops.length;i+=6){
    drops[i]=drops[i+3]=Math.random()*30-15
    drops[i+1]=Math.random()*15-5;drops[i+4]=drops[i+1]-.25
    drops[i+2]=Math.random()*40-30;drops[i+5]=drops[i+2]+.19
  }
  const g=new T.BufferGeometry();g.setAttribute("position",new T.BufferAttribute(drops,3))
  const rain=new T.LineSegments(g,new T.LineBasicMaterial({color:0xdaecff,transparent:true,depthWrite:false}))
  scene.add(rain)
  const spray=tyreSpray(scene)
  const rear=rearView(renderer,scene)
  return (r,delta,ghost,high)=>{
    const {s,id,speed}=r
    for(const [i,c] of cars.entries()){c.base.visible=id===i;if(id!==i)c.ghost.visible=false}
    const car=cars[id],playing=car.paint(r,ghost,delta)
    const center=car.base.position
    if(yaw===null||r.t<.04){yaw=s[3];pitch=s[8]}
    const target=s[3]+.42*Math.atan2(s[5],Math.max(4,Math.abs(s[4])))
    yaw+=Math.atan2(sin(target-yaw),cos(target-yaw))*(1-Math.exp(-10*delta))
    pitch+=(s[8]*.43+track.points[r.index].g*.57-pitch)*(1-Math.exp(-6*delta))
    const forward=v(sin(yaw),pitch,-cos(yaw))
    const back=(high?7.8:6.42)+clamp(s[19]*.032,-.34,.41)
    camera.position.copy(center).addScaledVector(forward,-back);camera.position.y+=high?3.42:1.72
    const aim=center.clone().addScaledVector(forward,5.25);aim.y+=.33;camera.lookAt(aim)
    light.target.position.copy(center).addScaledVector(forward,20)
    // Keep texels stable under sub-pixel camera motion.
    for(const axis of [across,vertical]){
      const offset=axis.dot(light.target.position),step=86/light.shadow.mapSize.x
      light.target.position.addScaledVector(axis,step*Math.round(offset/step)-offset)
    }
    light.position.copy(light.target.position).add(sun)
    const wet=film(r.distance)
    light.intensity=3.13-2.85*wet;skyShell.position.copy(camera.position);skyShell.material.uniforms.cloud.value=wet;scene.fog.density=.00135+.003*wet
    ambient.intensity=1.31+.23*wet;scene.environmentIntensity=.76+.135*wet
    rain.visible=wet>.02;rain.material.opacity=.092*wet
    if(rain.visible){
      rain.position.copy(center);rain.rotation.y=-yaw
      for(let i=0;i<drops.length;i+=6){
        drops[i+1]-=delta*17
        if(drops[i+1]<-5)drops[i+1]+=15
        drops[i+4]=drops[i+1]-.22;drops[i+5]=drops[i+2]+speed*.013
      }
      g.attributes.position.needsUpdate=true
    }
    spray(car.base,r,wet,delta,canvas.height)
    grove.update(center,delta)
    capture.position.copy(center);capture.position.y+=1.18
    renderer.shadowMap.autoUpdate=false
    capture.update(renderer,scene)
    grove.reflect(r,delta,camera,renderer)
    renderer.shadowMap.needsUpdate=true
    if(composite)composite(scene,delta,wet,speed)
    else renderer.render(scene,camera)
    if(playing)rear(car.base)
  }
}
