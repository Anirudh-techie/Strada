import * as T from "three"
import {film,smooth} from "./drive.js"

// The projection follows the local bank and gradient. A fading range keeps
// distant crests and reverse cambers out of this single-plane approximation.
export function pavement(scene,track,at,maps,road,normal){
  const mirror=new T.PerspectiveCamera()
  const plane=new T.Plane(),up=new T.Vector3(),look=new T.Vector3(),q=new T.Vector4(),clip=new T.Vector4()
  const reflection=new T.WebGLRenderTarget(1024,576,{type:T.HalfFloatType,generateMipmaps:true,minFilter:T.LinearMipmapLinearFilter})
  const projection={value:new T.Matrix4()},strength={value:0},timer={value:0}
  const position=[],uv=[],tint=[],idx=[]
  const cols=10
  for(let i=0;i<=track.n;i++){
    const r=track.get(i),wet=film(r.d)
    for(let j=0;j<=cols;j++){
      const v=j/cols*9.4-4.7
      position.push(...at(r,v,.002))
      uv.push(v,i*track.ds);tint.push(wet,0,0)
      const k=i*(cols+1)+j
      if(i<track.n&&j<cols)idx.push(k,k+1,k+cols+1,k+1,k+cols+2,k+cols+1)
    }
  }
  const g=new T.BufferGeometry()
  g.setAttribute("position",new T.Float32BufferAttribute(position,3))
  g.setAttribute("uv",new T.Float32BufferAttribute(uv,2))
  g.setAttribute("color",new T.Float32BufferAttribute(tint,3))
  g.setIndex(idx);g.computeVertexNormals()
  const asphalt=new T.MeshStandardMaterial({map:maps.paving,vertexColors:true,normalMap:normal,normalScale:new T.Vector2(.31,.31),roughness:.8})
  asphalt.onBeforeCompile=shader=>{
    Object.assign(shader.uniforms,{surfaceMirror:{value:reflection.texture},matrixMirror:projection,mirrorPower:strength,
      trackMap:{value:road},roughGravel:{value:maps.gravel},seconds:timer})
    shader.vertexShader="varying vec3 worldP;\n"+shader.vertexShader.replace("#include <begin_vertex>","#include <begin_vertex>\nworldP=position;")
    shader.fragmentShader=`
      uniform sampler2D surfaceMirror,trackMap,roughGravel;
      uniform mat4 matrixMirror;
      uniform float mirrorPower,seconds;
      varying vec3 worldP;
      float hashP(vec2 p){vec3 a=fract(p.xyx*.1031);a+=dot(a,a.yzx+33.33);return fract((a.x+a.y)*a.z);}
      float noiseP(vec2 p){
        vec2 i=floor(p),u=fract(p);u=u*u*(3.-2.*u);
        return mix(mix(hashP(i),hashP(i+vec2(1,0)),u.x),mix(hashP(i+vec2(0,1)),hashP(i+1.),u.x),u.y);
      }
      float lineP(float d,float w){float a=min(.23,.65*fwidth(d)+.002);return 1.-smoothstep(w-a,w+a,abs(d));}
    `+shader.fragmentShader
    shader.fragmentShader=shader.fragmentShader.replace("#include <map_fragment>",`
      vec2 metres=vMapUv;
      float x=metres.x,d=metres.y;
      float g=texture2D(map,metres*vec2(.126,.106)).g;
      float aggregate=texture2D(trackMap,metres*.254).g;
      float grain=smoothstep(.009,.057,aggregate);
      float dust=noiseP(metres*vec2(1.25,.37))*.65+noiseP(metres*vec2(.38,.092))*.35;
      float edge=abs(x)+.13*(dust-.5)+.05*(grain-.5);
      float band=(abs(fract((x+.07*sin(d*.095))/4.23)-.5)-.188)*10.;
      float tyre=exp(-band*band);
      float seam=abs(x+.48+noiseP(vec2(.41,d*.09))*.61+noiseP(metres*2.)*.05);
      float repairs=(1.-smoothstep(.009,.021+fwidth(x),seam))*smoothstep(.39,.66,noiseP(vec2(.5,d*.26)));
      float water=vColor.r;
      // Match grip() in drive.js so large patches of water are legible to the driver.
      float lowSpot=.407+.203*sin(x*3.17+d*.162+1.72*sin(.064*d))+.168*sin(x*1.83-d*.37+2.3*sin(.279*d))+.093*cos(x*5.3+d*.081)+.128*sin(x*.72+.124*d);
      float puddle=smoothstep(.394,.796,lowSpot+.16*(dust-.48)+.04*grain-.061*tyre);
      float wet=water*(.46+.54*puddle);
      vec3 tar=vec3(.109,.115,.123)*(.44+1.92*g+.47*grain+.28*dust);
      tar*=1.-.14*tyre-.29*repairs;
      tar=mix(tar,texture2D(roughGravel,metres*.42).rgb*.9,smoothstep(4.37,4.68,edge));
      float line=clamp(lineP(abs(x)-4.295,.061)+lineP(x,.055)*lineP(mod(d,7.6)-3.8,1.5),0.,1.);
      float checks=step(0.,d)*step(d,.96)*step(abs(x),4.3)*step(.5,fract(floor(x/.48)*.5+floor(d/.48)*.5));
      line=max(line,checks)*(1.-.28*smoothstep(.52,.91,grain));
      diffuseColor.rgb=mix(tar,vec3(.74,.73,.676)*(.74+g),line);
      diffuseColor.rgb*=1.-.67*wet;
    `).replace("#include <color_fragment>","").replace("#include <roughnessmap_fragment>",`
      #include <roughnessmap_fragment>
      roughnessFactor=mix(.81-.095*tyre,.23,wet);
    `).replace("#include <normal_fragment_maps>",`
      vec3 perturb=texture2D(normalMap,metres*.232).xyz*2.-1.;
      perturb.xy*=.32-.26*wet;
      normal=normalize(tbn*perturb);
    `).replace("#include <opaque_fragment>",`
      if(water>.002 && mirrorPower>.001){
        vec4 projected=matrixMirror*vec4(worldP,1.);
        vec2 uvR=projected.xy/projected.w*.5+.5;
        float reach=1.-smoothstep(10.,48.,length(vViewPosition));
        float margin=smoothstep(0.,.075,min(min(uvR.x,uvR.y),min(1.-uvR.x,1.-uvR.y)));
        vec2 rain=metres*6.;
        float seed=hashP(floor(rain));
        vec2 ripple=fract(rain)-.5;
        float wave=fract(seconds*2.3+seed*15.);
        float pulse=sin((length(ripple)-wave*.45)*74.)*(1.-wave)*smoothstep(.74,.9,seed);
        pulse*=1.-smoothstep(.01,.19,abs(length(ripple)-wave*.45));
        vec2 shift=perturb.xy*(.133-.07*puddle)+ripple*pulse*.012;
        shift.y+=.009*(dust-.41);
        vec3 reflection=textureLod(surfaceMirror,clamp(uvR+shift,.001,.999),mix(3.85,1.05,puddle)).rgb;
        float fresnel=.058+.79*pow(1.-clamp(dot(normal,normalize(vViewPosition)),0.,1.),3.);
        float blend=reach*margin*mirrorPower*wet;
        outgoingLight=mix(outgoingLight,reflection,blend*(fresnel+.11*puddle));
      }
      #include <opaque_fragment>
    `)
  }
  const sheet=new T.Mesh(g,asphalt)
  sheet.receiveShadow=true;scene.add(sheet)
  const sample=new T.Vector3()
  function reflectPosition(p){
    return p.addScaledVector(plane.normal,-2*plane.distanceToPoint(p))
  }
  return function reflect(r,dt,camera,renderer){
    timer.value+=dt
    strength.value=smooth(1050,1240,r.distance)*(1-smooth(2310,2480,r.distance))
    if(strength.value<.001)return
    const p=track.points[r.index]
    up.set(-p.dx*p.g-p.dz*p.b,1,p.dz*p.g-p.dx*p.b).normalize()
    plane.setFromNormalAndCoplanarPoint(up,sample.set(p.x,p.h-.012,-p.z))
    reflectPosition(mirror.position.copy(camera.position))
    camera.getWorldDirection(look)
    mirror.up.set(0,1,0).applyQuaternion(camera.quaternion).reflect(up).negate()
    mirror.lookAt(look.reflect(up).add(mirror.position))
    mirror.updateMatrixWorld()
    const m=mirror.projectionMatrix.copy(camera.projectionMatrix),a=m.elements
    projection.value.multiplyMatrices(m,mirror.matrixWorldInverse)
    plane.applyMatrix4(mirror.matrixWorldInverse)
    clip.set(plane.normal.x,plane.normal.y,plane.normal.z,plane.constant)
    q.set(Math.sign(clip.x)/a[0],Math.sign(clip.y)/a[5],-1,(1+a[10])/a[14])
    clip.multiplyScalar(2/clip.dot(q))
    a[2]=clip.x;a[6]=clip.y;a[10]=clip.z+1;a[14]=clip.w
    sheet.visible=false
    renderer.setRenderTarget(reflection);renderer.render(scene,mirror)
    renderer.setRenderTarget(null);sheet.visible=true
  }
}
