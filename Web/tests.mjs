import fs from "node:fs"
import assert from "node:assert/strict"
import {Track,Race,codes,clamp,film,smooth} from "./drive.js"
const load=f=>new Uint8Array(fs.readFileSync(new URL("./dist/"+f,import.meta.url))).buffer
const {instance}=await WebAssembly.instantiate(load("vehicle.wasm"))
const memory=new Map()
const track=new Track(load("Pass.bin")),r=new Race(instance.exports,track,{getItem:k=>memory.get(k),setItem:(k,v)=>memory.set(k,v)})
function driver(){
    const {s,index,id}=r
    const speed=Math.max(1,s[4]),look=Math.max(12,speed*.61),p=track.get(index+Math.floor(look/track.ds))
    const a=Math.atan2(p.x-s[0],p.z-s[1])-s[3]
    const steer=Math.atan(2*(r.shape[0]+r.shape[1])*Math.sin(a)/look)+.006*s[6]
    let target=63
    for(let d=0;d<=230;d+=5){
      const road=track.get(index+Math.floor(d/track.ds))
      const limit=(1-.34*film(road.d))*[1,.91,.87,.82,.67][id]
      target=Math.min(target,Math.sqrt(limit*(8.25/Math.max(.001,Math.abs(road.k))+Math.max(0,d-16)*15)))
    }
    const cap=id?1-.75*smooth(.03,.103,Math.abs((s[45]+s[54])*.5)):1
    const pwr=target<speed?-clamp((speed-target)*.55):clamp((target-speed)*.36+.18,0,cap)
    return [clamp(steer/(.047+.514/(1+s[4]*s[4]*.0062)),-1,1),pwr]
}
for(const [id,code] of codes.entries()){
  r.reset(id)
  assert(!r.pb)
  const commands=[]
  for(let i=0;i<90000&&!r.finish&&!r.invalid;i++){
    if(i%4===0){
      var cmd=driver()
      if(!id)commands.push(cmd)
    }
    r.tick(...cmd)
  }
  console.log(code,r.distance.toFixed(1),r.t.toFixed(3),r.trace.length)
  assert(r.finish&&r.newPB&&!r.invalid)
  const best=memory.get(r.key)
  if(!id){
    fs.writeFileSync(new URL("../.cache/web-pb.json",import.meta.url),best)
    fs.writeFileSync(new URL("../.cache/web-input.json",import.meta.url),JSON.stringify(commands))
  }
  r.reset(id)
  assert(r.pb)
  for(let i=0;i<800;i++)r.tick(0,.36)
  assert(r.ghost()&&r.gap>0)
  for(let i=0;i<2400;i++)r.tick(1,1)
  assert(r.invalid&&!r.ghost()&&memory.get(r.key)===best)
}
assert.equal(memory.size,5)
console.log("Five WebAssembly laps, PB reload, same-distance deltas and invalidation passed")
