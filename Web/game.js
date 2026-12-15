import {codes,titles,clamp,dt,film,Track,Race} from "./drive.js"
import {createView} from "./scene.js"
import {engine} from "./audio.js"
const $=id=>document.getElementById(id)
const time=t=>Math.floor(Math.round(t*1000)/60000)+":"+new Date(Math.round(t*1000)).toISOString().slice(17,23)
function split(id,value){
  const el=$(id)
  el.textContent=value==null?"—":(value>0?"+":"")+value.toFixed(3)
  el.style.color=value==null?"white":value<0?"#8df5bf":"#ff956f"
}
async function main(){
  const resources={}
  await Promise.all(["vehicle.wasm","Pass.bin","Conifers.bin","ground.bin",...codes.flatMap(c=>[c+".bin",c+"-body.bin"]),"engine.bin","Air.wav","Slip.wav","Crush.wav","Shift.wav","RainRoof.wav"].map(async path=>{
    const r=await fetch(window.stradaFiles?.[path]??path)
    if(!r.ok)throw Error(path+" unavailable")
    resources[path.split(".")[0]]=await r.arrayBuffer()
  }))
  const track=new Track(resources.Pass)
  const {instance}=await WebAssembly.instantiate(resources.vehicle)
  let storage
  try{storage=window.localStorage}catch{}
  const r=new Race(instance.exports,track,storage),sound=engine(resources)
  const draw=await createView($("view"),track,resources)
  const prefs={ghost:true,mute:false,high:false,id:0}
  try{Object.assign(prefs,JSON.parse(storage.getItem("strada.web.options")))}catch{}
  if(!Number.isInteger(prefs.id)||!codes[prefs.id])prefs.id=0
  function save(){try{storage.setItem("strada.web.options",JSON.stringify(prefs))}catch{}}
  let paused=false,mouse=0,trim=0,acc=0,last=0,held=new Set(),notice=0
  function clear(){held.clear();mouse=trim=acc=0}
  function reset(id){
    clear();r.reset(id);prefs.id=id;save()
    $("model").textContent=titles[id];paused=false
  }
  reset(prefs.id)
  function pause(value){paused=value;clear();sound.update(r,true,0)}
  addEventListener("keydown",e=>{
    if(e.ctrlKey||e.altKey||e.metaKey)return
    sound.setup()
    const k=e.code
    if(k.startsWith("Arrow")||k==="Space")e.preventDefault()
    if(e.repeat)return
    if(k==="KeyP"||k==="Escape"){pause(!paused);return}
    if(k==="KeyR")reset(r.id)
    if(/^Digit[1-5]$/.test(k))reset(Number(k.at(-1))-1)
    if(k==="KeyC")prefs.high=!prefs.high
    if(k==="KeyM")prefs.mute=!prefs.mute
    if(k==="KeyG"){prefs.ghost=!prefs.ghost;asleep=false}
    if(["KeyC","KeyG","KeyM"].includes(k))save()
    if(k==="KeyM")notice=performance.now()+1100
    if(!paused)held.add(k)
  })
  addEventListener("keyup",e=>held.delete(e.code))
  addEventListener("blur",()=>pause(true))
  document.addEventListener("visibilitychange",()=>{if(document.hidden)pause(true)})
  $("view").addEventListener("mousedown",e=>{
    sound.setup()
    if(e.button===1){e.preventDefault();trim=0;return}
    if(e.button===0){
      if(paused)pause(false)
      if(!document.pointerLockElement)$("view").requestPointerLock()?.catch(()=>{})
    }
  })
  document.addEventListener("pointerlockchange",()=>{if(!document.pointerLockElement){mouse=0;if(r.t)pause(true)}})
  addEventListener("mousemove",e=>{if(!paused&&document.pointerLockElement)mouse=clamp(mouse+e.movementX/360,-1,1)})
  addEventListener("wheel",e=>{
    if(paused||e.ctrlKey||!e.deltaY)return
    e.preventDefault()
    const step=e.shiftKey?.01:.05
    trim=clamp(trim-Math.sign(e.deltaY)*step*(e.deltaMode?1:clamp(Math.abs(e.deltaY)/100,.1,3)),-1,1)
    if(Math.abs(trim)<.001)trim=0
  },{passive:false})
  function inputs(){
    const keyboard=+(held.has("KeyD")||held.has("ArrowRight"))-+(held.has("KeyA")||held.has("ArrowLeft"))
    const brake=held.has("KeyS")||held.has("ArrowDown")||held.has("Space"),gas=held.has("KeyW")||held.has("ArrowUp")
    if(brake||gas)trim=0
    return [keyboard||mouse*(.49+.51*Math.abs(mouse)),brake?-1:gas?1:trim,!keyboard&&!!document.pointerLockElement]
  }
  function ui(now){
    $("speed").textContent=Math.round(r.speed*3.6)
    $("rpm").textContent=Math.round(r.s[12])+" RPM"
    $("gear").textContent="D "+r.gear[0]
    $("bar").style.width=100*clamp(r.s[12]/r.shape[6])+"%"
    $("clock").textContent=time(r.t)
    $("pb").textContent=r.pb?time(r.pb.at(-1)[0]):"—"
    $("sector").textContent=r.invalid?"INVALID":r.finish?"FINISH":"S"+(1+r.gate)+" / 3"
    $("road").style.width=100*clamp(r.distance/track.length)+"%"
    $("ghost").textContent=prefs.ghost?(r.pb?"G · PB ghost":"Set a ghost"):"G · Ghost off"
    split("delta",prefs.ghost?r.gap:null);split("split",prefs.ghost?r.recent:null)
    $("recent").hidden=!prefs.ghost||!r.pb
    $("help").hidden=r.t>0&&!paused&&!r.finish
    $("meter").textContent=trim?(trim>0?"THROTTLE  ":"BRAKE  ")+Math.abs(Math.round(100*trim))+"%":(Math.max(0,r.distance)/1000).toFixed(2)+" / 3.804 KM"
    const cue=paused?"Paused   ·   P to resume":r.invalid?"Invalid lap   ·   R to retry":r.finish?
      (r.newPB?"New PB":"Lap complete")+"   ·   "+time(r.t)+(r.unsaved?"   ·   Storage unavailable":"")+"   ·   R to race again":
      now<notice?(prefs.mute?"Sound off":"Sound on"):!r.t?"Accelerate to start":""
    $("cue").textContent=cue;$("cue").hidden=!cue
  }
  let asleep=false
  function frame(now){
    const delta=Math.min(.12,(now-last)*.001);last=now
    if(!paused&&!r.finish){
      const cmd=inputs()
      acc+=delta
      while(acc>=dt){r.tick(...cmd);acc-=dt}
    }
    const sleep=paused||r.finish
    if(!asleep||!sleep||!r.t){
      draw(r,delta,prefs.ghost,prefs.high)
      sound.update(r,prefs.mute||sleep,film(r.distance))
    }
    ui(now);asleep=sleep
    requestAnimationFrame(frame)
  }
  requestAnimationFrame(frame)
}
main().catch(e=>{$("cue").textContent="Could not load Strada · "+e.message;console.error(e)})
