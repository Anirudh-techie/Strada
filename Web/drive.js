// Coordinate system, dimensions, sensors and tyre contact patch sampling match Dynamics.cs.
export const codes=["rs","r35","c7","nsx","c110"]
export const titles=["911 GT3 RS","GT-R R35","Stingray C7","NSX NA1","Skyline GT-R C110"]
export const paints=[0xfab109,0xac0713,0x1066b2,0xf2f0ed,0xb1b9be]
export const dt=1/400
export const clamp=(v,a=0,b=1)=>Math.min(b,Math.max(a,v))
export const smooth=(a,b,x)=>{const s=clamp((x-a)/(b-a));return s*s*(3-2*s)}
export const film=d=>smooth(1110,1360,d)*(1-smooth(2160,2460,d))
const {sin,cos,round,abs,hypot,atan2}=Math
function grip(v,d,speed){
  const k=clamp(speed/57), water=smooth(.48,.81,.407+.203*sin(v*3.17+d*.162+1.72*sin(.064*d))+.168*sin(v*1.83-d*.37+2.3*sin(.279*d))+.093*cos(v*5.3+d*.081)+.128*sin(v*.72+.124*d))
  return 1-film(d)*(.178+.102*k+.155*water*k*k)
}
export class Track{
  constructor(bytes){
    const header=new Int32Array(bytes,0,4),params=new Float32Array(bytes,0,4)
    this.n=header[0];this.ds=params[1];this.grid=header[2];this.unit=params[3]
    this.length=this.n*this.ds
    this.points=Array.from({length:this.n},(_,i)=>{
      const [x,z,h,dx,dz,g,b,k]=new Float32Array(bytes,16+i*32,8)
      return {x,z,h,dx,dz,g,b,k,d:this.ds*i,side:(u,v)=>(u-x)*dz-(v-z)*dx,along:(u,v)=>(u-x)*dx+(v-z)*dz}
    })
    this.heights=new Float32Array(bytes,16+this.n*32)
  }
  wrap(i){return (i%this.n+this.n)%this.n}
  get(i){return this.points[this.wrap(i)]}
  nearest(i,x,z){
    for(let j=0;j<3;j++){
      const di=round(this.points[i].along(x,z)/this.ds)
      if(!di)break
      i=this.wrap(i+di)
    }
    return i
  }
}
const blend=(a,b,t)=>a+(b-a)*t
const angle=(a,b,t)=>a+atan2(sin(b-a),cos(b-a))*t
function interpolate(poses,x,key){
  let lo=0,hi=poses.length-1
  while(hi-lo>1){const m=(lo+hi)>>1;if(poses[m][key]<x)lo=m;else hi=m}
  const a=poses[lo],b=poses[hi],t=clamp((x-a[key])/(b[key]-a[key]||1))
  if(key===1)return blend(a[0],b[0],t)
  return a.map((v,i)=>i===5?angle(v,b[i],t):blend(v,b[i],t))
}
export class Race{
  constructor(wasm,track,storage){
    this.track=track;this.storage=storage;this.w=wasm
    wasm._initialize()
    const mem=wasm.memory.buffer
    this.s=new Float32Array(mem,wasm.vehicle(),66)
    this.gear=new Int32Array(mem,wasm.vehicle()+92,1)
    this.input=new Float32Array(mem,wasm.input(),4)
    this.mode=new Int32Array(mem,wasm.input()+16,6)
    this.road=new Float32Array(mem,wasm.road(),10)
    this.reset(0)
  }
  reset(id=this.id){
    this.id=id;this.shape=new Float32Array(this.w.memory.buffer,this.w.reset(id),11)
    const r=this.track.get(0)
    this.s.set([r.x,r.z,r.h,atan2(r.dx,r.dz)]);this.s[8]=r.g;this.s[9]=r.b
    this.index=this.distance=this.t=this.speed=this.gate=this.maxD=0
    this.finish=this.invalid=this.impact=this.newPB=this.unsaved=false
    this.trace=[];this.gap=this.recent=null;this.pb=null
    this.key="strada.sp41.standing.1."+codes[id]
    try{
      const p=JSON.parse(this.storage.getItem(this.key))
      if(p?.length>2&&p.length<=45002&&p[0][0]===0&&p.at(-1)[1]===this.track.length&&
         p.every((f,i)=>f.length===8&&f.every(Number.isFinite)&&(!i||f[0]>p[i-1][0]&&f[1]>=p[i-1][1])))this.pb=p
    }catch{this.unsaved=true}
    for(let i=0;i<84;i++){this.sample();this.w.step()}
    this.record(0,0)
  }
  record(t,d){
    const s=this.s
    this.trace.push([t,d,s[0],s[2],-s[1],s[3],s[8],s[9]])
  }
  sample(){
    const {track,index,s,road,shape}=this,r=track.points[index]
    const [x,z,,yaw]=s, sy=sin(yaw),cy=cos(yaw),gap=r.side(x,z)
    const g=r.g/(1-r.k*gap),b=r.b-.0029*gap,c=cy*r.dz+sy*r.dx,t=sy*r.dz-cy*r.dx
    road[8]=g*c+b*t;road[9]=b*c-g*t
    for(let j=0;j<4;j++){
      const l=j<2?shape[0]:-shape[1],side=(j%2?1:-1)*shape[j<2?2:3]
      const u=x+l*sy+side*cy,w=z+l*cy-side*sy
      const p=track.points[track.nearest(index,u,w)],v=p.side(u,w),a=p.along(u,w)/(1-p.k*v),d=p.d+a
      const gravel=clamp((abs(v)-4.53)*4)
      const ripple=.0017*sin(d*1.46+v*.9)+.0008*sin(3.1*d-v*1.8)+.0024*sin(.62*d)+.00048*sin(d*5.4+2*v)
      road[j]=p.h+p.g*a+p.b*v-.00145*v*v+ripple*(1+gravel*2.2)
      road[4+j]=(1-gravel*.53)*grip(v,d,this.speed)
    }
  }
  tick(steer,pedal,mouse=false){
    if(this.finish||(!this.t&&pedal<=0))return
    const {track,s,input}=this
    input[0]=steer;input[1]=clamp(pedal);input[2]=clamp(-pedal);this.mode[5]=+mouse
    this.sample();this.w.step()
    this.index=track.nearest(this.index,s[0],s[1])
    const r=track.points[this.index],offset=r.side(s[0],s[1])
    const hit=abs(offset)>=2.88?this.w.contact(offset,r.dx,r.dz):0
    if(hit>800)this.impact=true
    this.speed=hypot(s[4],s[5])
    let change=r.d+r.along(s[0],s[1])-this.distance
    change-=round(change/track.length)*track.length
    if(!Number.isFinite(change)||abs(change)>2||abs(offset)>4.65||hit>0)this.invalid=true
    this.distance+=change;this.t+=dt
    if(this.invalid)return
    this.maxD=Math.max(this.distance,this.maxD)
    if(this.distance>=(this.gate+1)*track.length/3&&change>0){
      if(++this.gate===3){
        this.t-=clamp((this.distance-track.length)/change)*dt
        this.finish=true
        this.record(this.t,track.length)
        if(!this.pb||this.t<this.pb.at(-1)[0]){
          this.newPB=true;this.pb=this.trace
          try{this.storage.setItem(this.key,JSON.stringify(this.trace))}catch{this.unsaved=true}
        }
        return
      }
    }
    if(this.t-this.trace.at(-1)[0]>=.0399){
      if(this.trace.length>=45001){this.invalid=true;return}
      this.record(this.t,this.maxD)
      if(this.pb){
        this.gap=this.t-interpolate(this.pb,this.maxD,1)
        if(this.maxD>100)this.recent=this.gap-(interpolate(this.trace,this.maxD-100,1)-interpolate(this.pb,this.maxD-100,1))
      }
    }
  }
  ghost(){
    return this.pb&&this.t>0&&!this.invalid&&this.t<this.pb.at(-1)[0]?interpolate(this.pb,this.t,0):null
  }
}
