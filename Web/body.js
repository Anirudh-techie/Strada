import * as T from "three"
import {paints,film} from "./drive.js"

const finish={
  rubber:[0x17191d,.68,.01],polymer:[0x282a2f,.46,.14],charcoal:[0x202329,.33,.19],
  chrome:[0xd3d4d5,.14,.97],mirror:[0xe0ecf1,.05,1],silver:[0xb9b9b7,.22,.74],
  black:[0x131416,.19,.21],metal:[0x777a7f,.29,.74],optic:[0x484a50,.31,.6],
  disc:[0x7d7e82,.42,.68],pipe:[0x9fa49f,.2,.88],rim:[0xedece9,.22,.78],
  forged:[0x585c63,.25,.78],reflector:[0xacb2bd,.14,.91],glass:[0x0e141a,.054,.21],
  caliper:[0xd22c16,.26,.14],red:[0xb00e15,.2,.27],amber:[0xf87314,.21,.27],
  halo:[0x780714,.16,.13],rear:[0x280407,.17,.14],stop:[0x980907,.2,.12],
  badge:[0xffffff,.22,.37],plate:[0xffffff,.36,.14],drl:[0xe4f0ff,.2,.14],
  projector:[0x75859b,.09,.68],sidelight:[0xeee7d7,.18,.31],weave:[0x1c1c20,.34,.29],
  tail:[0xffffff,.16,.19],vintage:[0xffffff,.17,.29],decal:[0xffffff,.43,.22],
  void:[0x06080a,.96,.01],lens:[0x39495a,.08,.14]
}

function tunedMaterial(id,kind,map,conditions,probe){
  const paint=kind==="paint",glass=kind==="glass"
  const [dye,rough,metal]=finish[kind]||[0x16181b,.58,.1]
  const body=paint||glass||kind==="black"
  const lens=kind==="lens"
  const lamp=["halo","rear","stop","tail","vintage"].includes(kind)
  const env=body||lens||["chrome","mirror","weave"].includes(kind)
  const shade=map?(kind==="rubber"?0x737577:0xfafafa):dye
  const mat=new T.MeshPhysicalMaterial({
    color:paint?paints[id]:shade,roughness:paint?.23:rough,metalness:paint?(id===4?.68:.31):metal,map:map||null,
    clearcoat:body||lamp?.98:0,clearcoatRoughness:glass?.03:.06,
    vertexColors:true,side:T.DoubleSide,
    transparent:lens,opacity:lens?.14:1,depthWrite:!lens,alphaTest:kind==="decal"?.44:0
  })
  if(lens)mat.forceSinglePass=true
  mat.customProgramCacheKey=()=>"strada."+id+"."+kind
  mat.onBeforeCompile=shader=>{
    const u=shader.uniforms
    u.braking=conditions.braking;u.wet=conditions.wet;u.drift=conditions.drift;u.localLight=probe
    shader.vertexShader="varying vec3 panel; varying vec3 axis;\n"+shader.vertexShader.replace("#include <begin_vertex>",`
      #include <begin_vertex>
      panel=position;axis=normal;`)
    let source=`varying vec3 panel;
      varying vec3 axis;
      uniform samplerCube localLight;
      uniform float braking,wet,drift;
      vec2 rand2(vec2 p){return fract(sin(vec2(dot(p,vec2(14.73,32.55)),dot(p,vec2(18.42,62.91))))*10417.77);}
    `+shader.fragmentShader
    if(env)source=source.replace("#include <envmap_physical_pars_fragment>",
      T.ShaderChunk.envmap_physical_pars_fragment.replace(
       "return envMapColor.rgb * envMapIntensity;",`
       vec3 moving=textureLod(localLight,reflectVec,clamp(roughness*8.0-.32,0.,6.)).rgb;
       float localWeight=(1.-smoothstep(.15,.52,roughness))*.94;
       return mix(envMapColor.rgb*envMapIntensity,moving*1.39,localWeight);`))
    if(body)source=source.replace("#include <normal_fragment_maps>",`
      #include <normal_fragment_maps>
      // Small, surface-anchored beads. Larger clinging drops slide aft with airflow.
      if(wet>.01){
        vec2 plane=abs(axis.y)>.55?panel.xz:vec2(panel.x+panel.z*.64,panel.y);
        float coverage=1.-smoothstep(.34,1.1,length(fwidth(plane))*32.);
        vec2 uvB=plane*vec2(59.,35.);
        uvB.y-=drift*.67;
        vec2 key=rand2(floor(uvB));
        vec2 offset=fract(uvB)-.5+(key-.5)*.6;
        offset.y*=1.15;
        float radius=.042+.135*pow(key.x,3.);
        float drop=(1.-smoothstep(radius*.5,radius+.04,length(offset)))*coverage*wet;
        normal=normalize(normal+vec3(offset*3.2,0.)*drop);
        roughnessFactor=mix(roughnessFactor,.075,drop);
      }
    `)
    if(paint){
      const seams=id===0?`
        float x=abs(panel.x), y=panel.y;
        if(panel.z>1.59 && y<.373+.048*x+.094*smoothstep(.5,.62,x)) diffuseColor.rgb=vec3(.009,.011,.013);
        if(panel.z>1.84){
          float groove=min(abs(y-.534-.019*x*x),abs(y-.769-.021*x*x));
          diffuseColor.rgb*=.25+.75*smoothstep(.0005,.0015+fwidth(y)*.62,groove);
        }`:""
      source=source.replace("#include <color_fragment>",`
        #include <color_fragment>
        diffuseColor.rgb*=.68+.32*smoothstep(.13,.87,panel.y);
        ${seams}
      `)
    }
    if(kind==="weave")source=source.replace("#include <color_fragment>",`
      #include <color_fragment>
      vec2 weave=(panel.xy+panel.z*vec2(.53,.78))*1420.;
      diffuseColor.rgb*=1.+.29*cos(weave.x)*cos(weave.y)*(1.-smoothstep(.6,2.6,length(fwidth(weave))));
    `)
    if(lamp){
      const modes={
        halo:`bool outer=abs(panel.x)>.59;
          vec2 p=vec2((abs(panel.x)-(outer?.703:.493))*1.045,panel.y-.891)/(outer?.096:.076);
          float r=length(p),w=max(.005,.52*fwidth(r));
          float core=1.-smoothstep(.08,.15+w,abs(r-.752));
          float facet=.85+.15*cos(atan(p.y,p.x)*24.);
          emit=.02+core*facet+.24*(1.-smoothstep(.01,.04+w,abs(r-.957)));
          diffuseColor.rgb=vec3(.12,.001,.001)*(.12+.76*emit);`,
        rear:`float x=abs(panel.x),y=panel.y;
          float w=max(.0009,fwidth(y)*.68);
          float led=1.-smoothstep(.005,.009+w,abs(y-.709-.027*x*x));
          float pod=smoothstep(.474,.52,x)*(1.-smoothstep(.077,.092,abs(y-.706)));
          float cells=pod*(.33+.04*cos(panel.x*368.));
          diffuseColor.rgb=mix(vec3(.008,.004,.005),vec3(.18,.001,.004),led+cells);
          emit=led+cells*.49;`,
        stop:"emit=.82;",
        textured:`emit=smoothstep(.042,.26,diffuseColor.r-max(diffuseColor.b,diffuseColor.g))*step(1.,panel.z);
          diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.129,.001,.002),emit);`
      }
      source=source.replace("#include <emissivemap_fragment>",`
        #include <emissivemap_fragment>
        float emit=0.;
        ${modes[kind]||modes.textured}
        totalEmissiveRadiance=vec3(1.,.012,.003)*(.65+braking*5.12)*emit;`)
    }
    shader.fragmentShader=source
  }
  return mat
}

export async function detailedCar(id,packed,parent,wheels,probe){
  const data=await new Response(new Blob([packed]).stream().pipeThrough(new DecompressionStream("gzip"))).arrayBuffer()
  const view=new DataView(data)
  let k=0
  const integer=()=>{const n=view.getInt32(k,true);k+=4;return n}
  const take=n=>{const a=new Uint8Array(data,k,n);k+=n;return a}
  const pictures=await Promise.all(Array.from({length:integer()},async()=>{
    const bitmap=await createImageBitmap(new Blob([take(integer())]))
    const tex=new T.Texture(bitmap)
    tex.flipY=false;tex.colorSpace=T.SRGBColorSpace;tex.wrapS=tex.wrapT=T.RepeatWrapping
    tex.anisotropy=8;tex.needsUpdate=true
    return tex
  }))
  const conditions={braking:{value:0},wet:{value:0},drift:{value:0}}
  const materials=new Map()
  function unpack(n,scale){
    const input=new Int16Array(take(2*n).slice().buffer),a=new Float32Array(n)
    for(let j=0;j<n;j++)a[j]=input[j]/scale
    return a
  }
  const groups=integer()
  for(let j=0;j<groups;j++){
    const hub=integer(),pic=integer(),nv=integer(),ni=integer(),kind=new TextDecoder().decode(take(integer()))
    const geo=new T.BufferGeometry()
    geo.setAttribute("position",new T.BufferAttribute(unpack(nv*3,10000),3))
    geo.setAttribute("normal",new T.BufferAttribute(unpack(nv*3,32767),3))
    geo.setAttribute("uv",new T.BufferAttribute(unpack(nv*2,4096),2))
    const ao=take(nv),colors=new Uint8Array(nv*3)
    for(let i=0;i<nv;i++)colors.fill(40+ao[i]*.843,3*i,3*i+3)
    geo.setAttribute("color",new T.BufferAttribute(colors,3,true))
    const Idx=nv<=65535?Uint16Array:Uint32Array
    geo.setIndex(new T.BufferAttribute(new Idx(take(ni*Idx.BYTES_PER_ELEMENT).slice().buffer),1))
    const key=kind+pic
    if(!materials.has(key))materials.set(key,tunedMaterial(id,kind,pictures[pic],conditions,probe))
    const obj=new T.Mesh(geo,materials.get(key));obj.castShadow=kind!=="lens";obj.receiveShadow=true
    parent.add(obj)
    if(hub)wheels.push({obj,i:(hub-1)%4,upright:hub>4})
  }
  if(k!==data.byteLength)throw Error("Incomplete vehicle data")
  if(id<2){
    const plate=document.createElement("canvas");plate.width=768;plate.height=176
    const ctx=plate.getContext("2d")
    ctx.fillStyle="#161718";ctx.fillRect(0,0,768,176)
    ctx.fillStyle="#f5f5ee";ctx.fillRect(8,8,752,160)
    ctx.fillStyle="#143e97";ctx.fillRect(8,8,74,160)
    ctx.textAlign="center";ctx.fillStyle="white";ctx.font="bold 49px Arial";ctx.fillText("D",45,128)
    ctx.font="bold 114px Arial";ctx.fillStyle="#171717";ctx.fillText(id?"R • 35 GT":"S • RS 992",409,132)
    const map=new T.CanvasTexture(plate);map.colorSpace=T.SRGBColorSpace
    const tag=new T.Mesh(new T.PlaneGeometry(id?.467:.49,id?.129:.106),new T.MeshStandardMaterial({map,roughness:.36,emissiveMap:map,emissive:0x555555}))
    tag.position.set(0,id?.653:.413,id?2.493:2.168);tag.rotation.x=id?.113:0;parent.add(tag)
    if(!id){
      const label=document.createElement("canvas");label.width=1024;label.height=128
      const ctx=label.getContext("2d");ctx.fillStyle="#111214";ctx.font="italic bold 102px Arial";ctx.textAlign="center";ctx.fillText("GT3 RS",512,104)
      const decal=new T.Mesh(new T.PlaneGeometry(.49,.061),new T.MeshBasicMaterial({map:new T.CanvasTexture(label),transparent:true,depthWrite:false}))
      decal.position.set(0,.59,2.122);parent.add(decal)
      for(const side of [-1,1]){
        const bore=new T.Mesh(new T.CircleGeometry(.055,40),new T.MeshBasicMaterial({color:0x08090b}))
        bore.position.set(.098*side,.271,2.159);parent.add(bore)
      }
    }
  }
  return (r,dt)=>{
    conditions.braking.value=Math.min(1,r.s[15]*8)
    conditions.wet.value=film(r.distance)
    conditions.drift.value+=dt*r.speed*.062
  }
}
