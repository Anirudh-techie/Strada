import * as T from "three"
import {smooth} from "./drive.js"

// Emit from each rear contact patch in world space. The mist inherits some
// forward velocity and spreads outwards, leaving a trail through corners.
export function tyreSpray(scene){
  const count=420,p=new Float32Array(count*3),life=new Float32Array(count),vel=new Float32Array(count*3)
  life.fill(1)
  const geo=new T.BufferGeometry(),patch=new T.Vector3()
  geo.setAttribute("position",new T.BufferAttribute(p,3))
  geo.setAttribute("age",new T.BufferAttribute(life,1))
  const gain={value:0},height={value:1080}
  const mat=new T.ShaderMaterial({
    transparent:true,depthWrite:false,uniforms:{gain,height},
    vertexShader:`
      uniform float height;
      attribute float age;
      varying float fade;
      void main(){
        vec4 view=modelViewMatrix*vec4(position,1.);
        gl_Position=projectionMatrix*view;
        gl_PointSize=clamp((.045+age*.99)*height/max(1.,-view.z),1.,240.);
        fade=(1.-age)*(1.-age)*smoothstep(1.,3.,-view.z);
      }`,
    fragmentShader:`
      uniform float gain;
      varying float fade;
      void main(){
        vec2 p=gl_PointCoord-.5;
        float a=1.-smoothstep(.0,.25,dot(p,p));
        gl_FragColor=vec4(.43,.52,.61,gain*fade*a*a*.098);
        #include <tonemapping_fragment>
        #include <colorspace_fragment>
      }`})
  const spray=new T.Points(geo,mat)
  spray.frustumCulled=false;spray.visible=false;scene.add(spray)
  let emit=0,cursor=0
  return (car,r,wet,dt,pixels)=>{
    const {s,shape,speed}=r
    gain.value=wet*smooth(3,30,speed)
    if(gain.value<.003){
      if(spray.visible)life.fill(1)
      spray.visible=false;return
    }
    height.value=pixels;spray.visible=true
    for(let i=0;i<count;i++){
      if(life[i]>=1)continue
      const j=i*3
      life[i]=Math.min(1,life[i]+dt*2.37)
      for(let k=j;k<j+3;k++)p[k]+=vel[k]*dt
      vel[j+1]-=dt*4.5
    }
    emit=Math.min(45,emit+dt*465)
    for(;emit>=1;emit--){
      for(const side of [-1,1]){
        const i=cursor++%count,j=i*3,t=Math.random()*dt
        const outward=side*(.65+Math.random()*2.5),forward=speed*(.17+.44*Math.random())
        const sn=Math.sin(s[3]),cs=Math.cos(s[3])
        vel[j]=sn*forward+cs*outward
        vel[j+1]=1.15+Math.random()*2.55+s[8]*forward
        vel[j+2]=-cs*forward+sn*outward
        patch.set(side*shape[3]+(Math.random()-.5)*.28,.076,shape[1]+.37+speed*t)
        patch.applyQuaternion(car.quaternion).add(car.position)
        life[i]=t*2.37
        p[j]=patch.x+vel[j]*t;p[j+1]=patch.y+vel[j+1]*t;p[j+2]=patch.z+vel[j+2]*t
      }
    }
    geo.attributes.position.needsUpdate=geo.attributes.age.needsUpdate=true
  }
}
