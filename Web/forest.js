import * as T from "three"
import {clamp} from "./drive.js"
const sin=Math.sin,cos=Math.cos
function reader(buf,tree=false){
  let pos=0
  const read=(n,Type=Float32Array)=>{const data=new Type(buf,pos,n);pos+=n*4;return data}
  const model=()=>{
    const [n,k]=read(2,Uint32Array),g=new T.BufferGeometry()
    const p=read(n*3),normal=read(n*3),uv=read(n*2),idx=read(k,Uint32Array)
    const tint=new Float32Array(p.length)
    for(let i=0;i<n;i++){
      const j=3*i
      if(tree){
        const open=Math.hypot(normal[j],normal[j+1],normal[j+2])
        const f=(.58+open*.67)*(.81+clamp(p[j+1]/12)*.34)
        tint.set([f*.87,f,f*.83],j)
        for(let m=j;m<j+3;m++)normal[m]/=open||1
      }else tint.fill(.55+.53*clamp(p[j+1]*7),j,j+3)
    }
    if(tree)for(let i=0;i<k;i+=3)[idx[i],idx[i+1]]=[idx[i+1],idx[i]]
    g.setAttribute("position",new T.BufferAttribute(p,3));g.setAttribute("normal",new T.BufferAttribute(normal,3))
    g.setAttribute("uv",new T.BufferAttribute(uv,2));g.setAttribute("color",new T.BufferAttribute(tint,3))
    g.setIndex(new T.BufferAttribute(idx,1))
    return g
  }
  return {model,height:()=>read(1)[0]}
}

export function forest(scene,track,maps,resources,random){
  const {unit,grid,heights,points}=track, S=grid+1
  const plant=reader(resources.ground),fir=reader(resources.Conifers,true)
  const layers=Array.from({length:6},()=>({h:fir.height(),wood:fir.model(),needles:fir.model(),sites:[]}))
  const ground=Array.from({length:7},plant.model)
  const height=(x,z)=>{
    const u=x/unit+grid/2,v=z/unit+grid/2,i=Math.floor(u),j=Math.floor(v),k=i+j*S
    const a=u-i,b=v-j
    return a+b<1?heights[k]*(1-a-b)+heights[k+1]*a+heights[k+S]*b:
      heights[k+1+S]*(a+b-1)+heights[k+1]*(1-b)+heights[k+S]*(1-a)
  }
  const cover=new Uint8Array(2048**2).fill(255)
  function shade(x,z,r,dark){
    const u=1024+x,v=1024+z
    for(let a=Math.floor(u-r);a<=u+r;a++)for(let b=Math.floor(v-r);b<=v+r;b++){
      const w=clamp(1-((a-u)**2+(b-v)**2)/(r*r))
      cover[a+2048*b]=Math.min(cover[a+2048*b],255-200*w*dark)
    }
  }
  const shadeMap=new T.DataTexture(cover,2048,2048,T.RedFormat)
  shadeMap.minFilter=T.LinearMipMapLinearFilter;shadeMap.magFilter=T.LinearFilter
  shadeMap.generateMipmaps=true;shadeMap.needsUpdate=true
  const clock={value:0}, eye={value:new T.Vector3()}
  const groundSites=ground.map(()=>[]),distant=[[],[],[]]
  const blocked=new Set()
  for(const r of points)for(let i=-3;i<=3;i++)for(let j=-3;j<=3;j++)
    blocked.add((Math.round(r.x/3)+i)*1024+Math.round(r.z/3)+j)
  const pos=(x,y,z,yaw,w,h=w,d=w,c=1)=>[x,y,-z,yaw,w,h,d,c]
  for(const r of points){
    const wall=walls.some(([a,b])=>r.d>=a&&r.d<=b)
    for(const side of [-1,1]){
      function scatter(min,max){
        const lateral=side*(min+random()*(max-min)),offset=random()-.5
        const x=r.x+r.dz*lateral+r.dx*offset,z=r.z-r.dx*lateral+r.dz*offset
        return [x,height(x,z),z]
      }
      if(!(side>0&&wall)){
        for(let k=0;k<5;k++){
          const [x,y,z]=scatter(k<2?5.18:6.05,k<2?6.41:11.2)
          const w=.83+1.43*random()
          const at=y+(k<2?.113:0)-.025
          groundSites[k<2?0:1].push(pos(x,at,z,random()*6.28,w*1.37,w*(.54+random()*.37),w*1.37,.7+random()*.66))
        }
        if(random()<.16){
          const [x,y,z]=scatter(6.95,13)
          groundSites[2].push(pos(x,y-.08,z,random()*6.28,1.24+random()*2.2))
          shade(x,z,2.5,.56)
        }
        if(random()<.118){
          const [x,y,z]=scatter(6.18,8.2)
          groundSites[6].push(pos(x,y-.046,z,random()*6.28,.68+random()*.75))
        }
      }
      if(random()<.235){
        const [x,y,z]=scatter(7.79,18)
        const w=.3+random()*1.48
        groundSites[random()<.5?3:4].push(pos(x,y-.17*w,z,random()*6.28,w))
        shade(x,z,2.4*w,.76)
      }
      if(side>0&&(wall||r.d>1100&&r.d<1460||r.d>2920&&r.d<3200)&&random()<.26){
        const [x,y,z]=scatter(11.4,16)
        const s=1.55+random()*1.08
        groundSites[5].push(pos(x,y-1.85,z,-Math.atan2(r.dx,r.dz)-Math.PI*.5+random()*.6-.3,s,s*(1+random()*.44),s))
      }
      if(side<0&&r.d<510&&(r.d<19||r.d>86)&&random()<.93)continue
      if(random()>.205+.096*sin(.07*r.d+side))continue
      const [x,y,z]=scatter(side>0&&wall?14:9.4,24.5)
      const h=10+random()*12
      if(y>r.h+12||Math.abs(height(x+1,z)-y)>1.75)continue
      const kind=random()<.2?4+Math.floor(random()*2):Math.floor(random()*4)
      const size=(kind<4?h:h*.59)/layers[kind].h
      layers[kind].sites.push(pos(x,y-.65,z,random()*6.28,size,size,size,.8+.47*random()))
      shade(x,z,3.6*size,.83);shade(x,z,7*size,.37)
    }
  }
  // A continuous canopy over the hills, with detailed conifers on the verges.
  for(let i=0;i<28900;i++){
    const x=(random()-.5)*1480,z=(random()-.5)*1590,y=height(x,z)
    if(blocked.has(Math.round(x/3)*1024+Math.round(z/3)))continue
    if(y>197+random()*44||Math.abs(height(x+1,z)-y)>1.17)continue
    const h=10+random()*14
    const family=Math.floor(random()*3)
    distant[family].push(pos(x,y-1.5,z,random()*6.28,h*.625,h,1,1.35+random()*.78))
    shade(x,z,h*.29,.64)
  }
  const pole=new T.Object3D(),tint=new T.Color()
  const moving=[]
  function batch(geo,mat,sites,range=0,shadow=true,mirror=false){
    // Check only nearby 32 m cells when rebuilding the view's instance lists.
    const cells=new Map()
    for(const item of sites){
      const key=Math.floor(item[0]/32)*2048+Math.floor(item[2]/32)
      if(!cells.has(key))cells.set(key,[])
      cells.get(key).push(item)
    }
    const o=new T.InstancedMesh(geo,mat,sites.length)
    o.castShadow=shadow;o.receiveShadow=true;o.frustumCulled=false
    if(mirror)o.layers.enable(2)
    scene.add(o)
    function update(){
      let i=0
      const active=[]
      if(range){
        const x=eye.value.x,z=eye.value.z
        for(let a=Math.floor((x-range)/32);a<=Math.floor((x+range)/32);a++){
          for(let b=Math.floor((z-range)/32);b<=Math.floor((z+range)/32);b++){
            const cell=cells.get(a*2048+b)
            if(cell)active.push(cell)
          }
        }
      }else active.push(sites)
      for(const cell of active)for(const [x,y,z,a,w,h,d,c] of cell){
        const sq=(eye.value.x-x)**2+(eye.value.z-z)**2
        if(range&&sq>range*range)continue
        pole.position.set(x,y,z);pole.rotation.y=a;pole.scale.set(w,h,d)
        pole.updateMatrix();o.setMatrixAt(i,pole.matrix);o.setColorAt(i++,tint.setRGB(c,c,c))
      }
      o.count=i;o.visible=!!i
      if(i){
        o.instanceMatrix.clearUpdateRanges();o.instanceMatrix.addUpdateRange(0,i*16)
        o.instanceColor.clearUpdateRanges();o.instanceColor.addUpdateRange(0,i*3)
        o.instanceMatrix.needsUpdate=o.instanceColor.needsUpdate=true
      }
    }
    if(range)moving.push(update)
    else update()
  }
  function foliage(map,kind,range,cross=0){
    const leafy=kind!=="wood"&&kind!=="stone"
    const mat=new T.MeshLambertMaterial({map,vertexColors:kind!=="card",alphaTest:leafy?.225:0,side:T.DoubleSide})
    mat.customProgramCacheKey=()=>kind+"."+range+"."+cross
    mat.onBeforeCompile=shader=>{
      shader.uniforms.seconds=clock;shader.uniforms.playerEye=eye
      shader.vertexShader="uniform float seconds; uniform vec3 playerEye; varying float viewD;\n"+shader.vertexShader.replace("#include <begin_vertex>",`
        #include <begin_vertex>
        vec3 foot=instanceMatrix[3].xyz;
        viewD=distance(foot.xz,playerEye.xz);
        ${kind==="card"?`
          if(distance(cameraPosition.xz,playerEye.xz)<3.)viewD=120.;
          vec2 look=normalize(cameraPosition.xz-foot.xz);
          vec3 aim=normalize(vec3(look.y,0.,-look.x));
          transformed.xz=vec2(dot(aim,normalize(instanceMatrix[0].xyz)),dot(aim,normalize(instanceMatrix[2].xyz)))*position.x;
          transformed.z*=length(instanceMatrix[0].xyz)/length(instanceMatrix[2].xyz);

        `:leafy?`
          float wave=sin(dot(foot.xz,vec2(.12,.07))+seconds*1.43+position.y*.51);
          transformed.xz+=position.y*vec2(.006,.003)*wave;

        `:""}
      `)
      if(leafy&&kind!=="card")shader.vertexShader=shader.vertexShader.replace("#include <beginnormal_vertex>","#include <beginnormal_vertex>\nobjectNormal=normalize(objectNormal+vec3(0.,.49,0.));")
      if(kind==="card")shader.vertexShader=shader.vertexShader.replace("#include <normal_vertex>","#include <normal_vertex>\nvNormal=normalize(mat3(viewMatrix)*vec3(.17,.93,.27));")
      shader.fragmentShader="varying float viewD;\n"+shader.fragmentShader.replace("#include <color_fragment>",`
        #include <color_fragment>
        float order=fract(52.982*fract(dot(gl_FragCoord.xy,vec2(.06711,.005838))));
        ${cross?kind==="card"?"if(order>smoothstep(66.,94.,viewD))discard;":"if(order<smoothstep(66.,94.,viewD))discard;":""}
        ${range&&!cross?"if(order<smoothstep("+(.77*range).toFixed(1)+","+range.toFixed(1)+",viewD))discard;":""}
        ${kind==="grass"?"diffuseColor.rgb*=vec3(1.07,1.26,.88);":""}
      `)
      if(leafy)shader.fragmentShader=shader.fragmentShader.replace("#include <normal_fragment_maps>","#include <normal_fragment_maps>\nif(!gl_FrontFacing)normal=-normal;")
    }
    return mat
  }
  const card=new T.PlaneGeometry(1,1).translate(0,.5,0)
  for(const [j,t] of layers.entries()){
    batch(t.wood,foliage(maps.bark,"wood",98,1),t.sites,98,true,false)
    batch(t.needles,foliage(maps.sprig,"needles",98,1),t.sites,98,true,false)
    const sites=t.sites.map(([x,y,z,a,w,h,d,c])=>[x,y-.025*t.h*h,z,a,.78*t.h*w,1.05*t.h*h,1,c*1.19])
    batch(card,foliage(maps["tree"+j],"card",0,1),sites,0,false,true)
  }
  for(const [j,key] of ["pine","fir","scots"].entries())batch(card,foliage(maps[key],"card",0),distant[j],0,true,true)
  for(const [i,key] of ["grass","grass","brush","moss","moss","outcrop","flower"].entries()){
    const map=maps[key];map.flipY=false;map.needsUpdate=true
    const range=[40,57,39,154,123,230,37][i]
    const stone=i>=3&&i<=5
    batch(ground[i],foliage(map,stone?"stone":"grass",range),groundSites[i],range,i!==1,i>=3&&i<=5)
  }
  const previous=new T.Vector3(0,10000,0)
  return {shadeMap,update(p,dt){
    clock.value+=dt;eye.value.copy(p)
    if(previous.distanceToSquared(p)>.55){
      previous.copy(p)
      for(const update of moving)update()
    }
  }}
}
export const walls=[[168,426],[792,959],[1670,1960],[2630,2770],[3410,3560]]
