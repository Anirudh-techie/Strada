import * as T from "three"
import {codes,paints,clamp,film,smooth} from "./drive.js"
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
export async function model(id,data){
  const base=new T.Group(),wheels=[],ghost=new T.Group()
  const materials=[
    new T.MeshPhysicalMaterial({color:paints[id],clearcoat:1,clearcoatRoughness:.085,roughness:.23,metalness:.34}),
    surface({color:0x111b23,roughness:.07,metalness:.47}),
    surface({color:0x17171a,roughness:.86}),
    surface({color:0x990a06,emissive:0xff1208,emissiveIntensity:.26}),
    surface({color:0x939698,roughness:.26,metalness:.87}),
    surface({color:0x485058,roughness:.12,metalness:.73}),
    surface({color:0x202127,roughness:.46,metalness:.23})]
  for(const mat of materials)mat.side=T.DoubleSide
  const ice=new T.MeshBasicMaterial({color:0x6ddbf3,depthWrite:false,transparent:true,opacity:.21})
  let ptr=0
  while(ptr<data.byteLength){
    const [hub,kind,n,l]=new Int32Array(data,ptr,4);ptr+=16
    const g=new T.BufferGeometry()
    g.setAttribute("position",new T.BufferAttribute(new Float32Array(data,ptr,n*3),3));ptr+=12*n
    g.setIndex(new T.BufferAttribute(new Uint32Array(data,ptr,l),1));ptr+=4*l
    g.computeVertexNormals()
    const obj=mesh(base,g,materials[kind])
    if(hub)wheels.push({obj,i:hub-1})
    mesh(ghost,g,ice,false)
  }
  if(!id){
    // The full desktop shader draws lamp strips and dark trim within the shell.
    // Restore their contrast on the reduced mesh in object space.
    for(const mat of [materials[0],materials[3]]){
      mat.onBeforeCompile=shader=>{
        shader.vertexShader="varying vec3 panel;\n"+shader.vertexShader.replace("#include <begin_vertex>","#include <begin_vertex>\npanel=position;")
        shader.fragmentShader="varying vec3 panel;\n"+shader.fragmentShader.replace("#include <color_fragment>",`
          #include <color_fragment>
          float x=abs(panel.x), y=panel.y;
          if(panel.z>1.58 && y<.38+.045*x+.085*smoothstep(.48,.6,x)){
            diffuseColor.rgb=vec3(.012,.014,.016);
          }
        `)
        if(mat===materials[3]){
          shader.fragmentShader=shader.fragmentShader.replace("#include <emissivemap_fragment>",`
            #include <emissivemap_fragment>
            float beam=1.-smoothstep(.006,.017,abs(panel.y-.709-.027*panel.x*panel.x));
            diffuseColor.rgb=mix(vec3(.019,.004,.005),vec3(.5,.01,.003),beam);
            totalEmissiveRadiance*=beam*2.;
          `)
        }
      }
      mat.customProgramCacheKey=()=>"rs"+mat.id
    }
    const label=document.createElement("canvas")
    label.width=512;label.height=108
    const ctx=label.getContext("2d")
    ctx.fillStyle="#ecece6";ctx.fillRect(0,0,512,108);ctx.fillStyle="#154382";ctx.fillRect(0,0,49,108)
    ctx.font="bold 79px Arial";ctx.fillStyle="#101116";ctx.textAlign="center";ctx.fillText("S • RS 992",277,82)
    const map=new T.CanvasTexture(label);map.colorSpace=T.SRGBColorSpace
    mesh(base,new T.PlaneGeometry(.49,.103),new T.MeshBasicMaterial({map}),false).position.set(0,.413,2.168)
    for(const side of [-1,1]){
      mesh(base,new T.CircleGeometry(.055,32),new T.MeshBasicMaterial({color:0x070808}),false).position.set(side*.098,.271,2.157)
      mesh(base,new T.TorusGeometry(.059,.004,6,32),materials[4],false).position.set(side*.098,.271,2.159)
    }
  }
  const ao=document.createElement("canvas");ao.width=ao.height=128
  const ctx=ao.getContext("2d"),fade=ctx.createRadialGradient(64,64,12,64,64,64)
  fade.addColorStop(0,"#000");fade.addColorStop(.48,"#000e");fade.addColorStop(1,"#0000")
  ctx.fillStyle=fade;ctx.fillRect(0,0,128,128)
  const shade=new T.MeshBasicMaterial({map:new T.CanvasTexture(ao),transparent:true,opacity:.85,depthWrite:false})
  const blob=mesh(base,new T.PlaneGeometry(2.78,5.78),shade,false)
  blob.rotation.x=-PI/2;blob.position.y=.032
  return {base,ghost,paint(race,show){
    const {s,shape}=race
    base.position.set(s[0],s[2],-s[1]);base.rotation.set(s[8],-s[3],s[9],"YXZ")
    materials[3].emissiveIntensity=s[15]>.08?2:.15
    for(const {obj,i} of wheels){
      const j=24+9*i,center=v((i%2?1:-1)*shape[i<2?2:3],shape[i<2?4:5],i<2?-shape[0]:shape[1])
      obj.rotation.set(-s[j+1],-s[j+7],0,"YXZ")
      obj.position.copy(center).sub(center.clone().applyQuaternion(obj.quaternion))
      obj.position.y+=s[j+5]
    }
    const other=show&&race.ghost()
    ghost.visible=!!other
    if(other){
      ghost.position.set(other[2],other[3],other[4]);ghost.rotation.set(other[6],-other[5],other[7],"YXZ")
      ice.opacity=.24*smooth(1.3,5.5,ghost.position.distanceTo(base.position))
      ghost.visible=ice.opacity>.004
    }
  }}
}
async function texture(path,linear=false){
  const t=await new T.TextureLoader().loadAsync(window.stradaFiles?.[path]??path)
  if(!linear)t.colorSpace=T.SRGBColorSpace
  t.wrapS=t.wrapT=T.RepeatWrapping;t.anisotropy=8
  return t
}
function scenery(scene,track,road,normal,land,rock,trees){
  let seed=31194
  const random=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296)
  const {points,grid,unit,heights,n}=track
  const tmt=surface({map:land,roughness:1,vertexColors:true})
  tmt.onBeforeCompile=shader=>{
    shader.uniforms.cliff={value:rock}
    shader.fragmentShader="uniform sampler2D cliff;\n"+shader.fragmentShader.replace("#include <map_fragment>",`
      #include <map_fragment>
      diffuseColor.rgb=mix(diffuseColor.rgb,texture2D(cliff,vMapUv*1.85).rgb,smoothstep(.25,.54,1.-vColor.g)*.94);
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
  function ribbon(left,right,h1,h2,m,w=1,d=7,col=false){
    const p=[],uv=[],idx=[],colors=[]
    for(let i=0;i<=n;i++){
      const r=points[i%n],wet=film(r.d)
      p.push(...at(r,left,h1),...at(r,right,h2));uv.push(0,i*track.ds/d,w,i*track.ds/d)
      if(col){
        const a=1.35-.6*wet
        colors.push(a,a,a,a,a,a)
      }
      const k=2*i
      if(i<n)idx.push(k,k+1,k+2,k+1,k+3,k+2)
    }
    mesh(scene,geometry(p,uv,idx,col?colors:null),m,false)
  }
  ribbon(-4.7,4.7,-.001,-.001,surface({map:road,normalMap:normal,normalScale:new T.Vector2(.57,.57),roughness:.72,vertexColors:true}),2,5.5,true)
  const paint=surface({color:0xe9e6d4}),rail=surface({color:0x9b9fa0,metalness:.54,roughness:.43,side:T.DoubleSide})
  const gravel=surface({map:rock,color:0x998570,side:T.DoubleSide})
  function copies(geo,material,points,shadow=true){
    const inst=new T.InstancedMesh(geo,material,points.length),o=new T.Object3D()
    points.forEach(([pos,yaw,w=1,h=1,c=1],i)=>{
      o.position.set(...pos);o.rotation.y=yaw;o.scale.set(w,h,1);o.updateMatrix()
      inst.setMatrixAt(i,o.matrix);inst.setColorAt(i,new T.Color(c,c,c))
    })
    inst.castShadow=shadow;inst.receiveShadow=true
    scene.add(inst)
  }
  const posts=[],stripes=[],caps=[]
  for(const s of [-1,1]){
    const edge=4.3*s
    ribbon(edge-.062,edge+.062,.012,.012,paint)
    ribbon(4.68*s,6.7*s,-.012,-.235,gravel,.42,4)
    for(let j=0;j<5;j++)ribbon((5.82+.06*(j%2))*s,(5.82+.06*((j+1)%2))*s,.43+j*.064,.494+j*.064,rail)
    ribbon(5.71*s,5.96*s,.752,.752,rail)
    for(let i=0;i<n;i+=4){
      const r=points[i],yaw=-Math.atan2(r.dx,r.dz)
      posts.push([at(r,5.94*s,.28),yaw])
      if(i%16===0)caps.push([at(r,5.74*s,.71),yaw])
      if(s===1&&i%8===0)stripes.push([at(r,0,.009),yaw])
    }
  }
  copies(new T.BoxGeometry(.13,1.02,.13),rail,posts)
  copies(new T.BoxGeometry(.12,.007,3.42),paint,stripes,false)
  copies(new T.BoxGeometry(.075,.126,.17),surface({color:0xff712d,emissive:0x531a03}),caps,false)
  for(let j=0;j<2;j++)for(let i=-9;i<=8;i++)if((i+j)%2===0){
    const mark=mesh(scene,new T.BoxGeometry(.47,.009,.48),paint,false)
    mark.position.set(...at(points[0],(i+.5)*.47,.018));mark.position.z+=j*.48;mark.rotation.y=-Math.atan2(points[0].dx,points[0].dz)
  }
  // Reject trees within the road verges before placing the forest.
  const masks=new Set()
  for(const r of points)for(let i=-3;i<=3;i++)for(let j=-3;j<=3;j++)masks.add((Math.round(r.x/3)+i)*1024+Math.round(r.z/3)+j)
  const groves=trees.map(()=>[])
  for(let i=0;i<15400;i++){
    const x=(random()-.5)*1320,z=(random()-.5)*1470
    if(masks.has(Math.round(x/3)*1024+Math.round(z/3)))continue
    const idx=Math.round(z/unit+grid/2)*stride+Math.round(x/unit+grid/2),y=heights[idx]
    if(y>184+random()*37||Math.abs(heights[idx+1]-y)>2.1)continue
    const height=9+random()*16,species=Math.floor(random()*3),c=1.76+random()*1.19,angle=random()*PI
    for(const yaw of [angle,angle+PI/2])groves[species].push([[x,y+height*.5-1.7,-z],yaw,height*.61,height,c])
  }
  for(const [i,tex] of trees.entries()){
    tex.anisotropy=2
    copies(new T.PlaneGeometry(1,1),new T.MeshLambertMaterial({map:tex,alphaTest:.34,side:T.DoubleSide}),groves[i])
  }
}
export async function createView(canvas,track,resources){
  const renderer=new T.WebGLRenderer({canvas,antialias:true,powerPreference:"high-performance"})
  renderer.shadowMap.enabled=true;renderer.shadowMap.type=T.PCFShadowMap
  renderer.toneMapping=T.ACESFilmicToneMapping;renderer.toneMappingExposure=1.01
  const scene=new T.Scene(),camera=new T.PerspectiveCamera(51,1,.09,2500)
  function size(){
    renderer.setPixelRatio(Math.min(1.5,devicePixelRatio,1920/innerWidth))
    renderer.setSize(innerWidth,innerHeight,false);camera.aspect=innerWidth/innerHeight;camera.updateProjectionMatrix()
  }
  size();addEventListener("resize",size)
  const [sky,road,norm,land,rock,...trees]=await Promise.all(["alpi.jpg","road.webp","normal.webp","valley.webp","cliff.webp","pine.webp","fir.webp","scots.webp"].map((p,i)=>texture(p,i===2)))
  sky.mapping=T.EquirectangularReflectionMapping
  scene.environment=sky
  const skyShell=mesh(scene,new T.SphereGeometry(1980,40,24),new T.ShaderMaterial({
    side:T.BackSide,depthWrite:false,uniforms:{sky:{value:sky},cloud:{value:0}},
    vertexShader:`varying vec3 ray;
      void main(){ray=position;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}`,
    fragmentShader:`uniform sampler2D sky;uniform float cloud;varying vec3 ray;
      void main(){
        vec3 d=normalize(ray);
        float a=atan(d.x,-d.z)/6.2831853;
        float e=asin(clamp(d.y,-1.,1.));
        vec3 m=texture2D(sky,vec2(a+.753,.5+max(0.,e+.052)/3.14159)).rgb;
        m=mix(vec3(.225,.289,.348),m,smoothstep(-.052,.184,e));
        m=mix(m,vec3(.27,.34,.39),cloud*.83);
        gl_FragColor=vec4(m,1.);
        #include <tonemapping_fragment>
        #include <colorspace_fragment>
      }`
  }),false)
  skyShell.renderOrder=-10
  scene.environmentIntensity=.86;scene.backgroundRotation.y=2.5;scene.environmentRotation.y=2.5
  scene.fog=new T.FogExp2(0x909faa,.00148)
  const light=new T.DirectionalLight(0xffe4c3,3.13)
  const ambient=new T.HemisphereLight(0xe3edff,0x716955,1.17)
  light.castShadow=true;light.shadow.mapSize.set(2048,2048);light.shadow.bias=-.00024;light.shadow.normalBias=.027
  Object.assign(light.shadow.camera,{left:-43,right:43,top:43,bottom:-43,near:1,far:175})
  scene.add(light,light.target,ambient)
  scenery(scene,track,road,norm,land,rock,trees)
  const cars=await Promise.all(codes.map((c,i)=>model(i,resources[c])))
  for(const car of cars)scene.add(car.base,car.ghost)
  let yaw=null,pitch=0
  const drops=new Float32Array(1100*6)
  for(let i=0;i<drops.length;i+=6){
    drops[i]=drops[i+3]=Math.random()*30-15
    drops[i+1]=Math.random()*15-5;drops[i+4]=drops[i+1]-.25
    drops[i+2]=Math.random()*40-30;drops[i+5]=drops[i+2]+.19
  }
  const g=new T.BufferGeometry();g.setAttribute("position",new T.BufferAttribute(drops,3))
  const rain=new T.LineSegments(g,new T.LineBasicMaterial({color:0xdaecff,transparent:true,depthWrite:false}))
  scene.add(rain)
  return (r,delta,ghost,high)=>{
    const {s,id,speed}=r
    for(const [i,c] of cars.entries()){c.base.visible=id===i;if(id!==i)c.ghost.visible=false}
    const car=cars[id];car.paint(r,ghost)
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
    light.position.copy(light.target.position).add(v(-52,58,33))
    const wet=film(r.distance)
    light.intensity=3.13-2.85*wet;skyShell.position.copy(camera.position);skyShell.material.uniforms.cloud.value=wet;scene.fog.density=.00148+.003*wet
    rain.visible=wet>.02;rain.material.opacity=.17*wet
    if(rain.visible){
      rain.position.copy(center);rain.rotation.y=-yaw
      for(let i=0;i<drops.length;i+=6){
        drops[i+1]-=delta*17
        if(drops[i+1]<-5)drops[i+1]+=15
        drops[i+4]=drops[i+1]-.22;drops[i+5]=drops[i+2]+speed*.013
      }
      g.attributes.position.needsUpdate=true
    }
    renderer.render(scene,camera)
  }
}
