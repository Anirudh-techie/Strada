// Reuse the phase-aligned samples from the desktop mix in looping Web Audio voices.
// Every loop has the same crank phase at time zero.
export function engine(resources){
  let context,master,layers=[],sounds={},gear=1
  function loop(buffer){
    const src=context.createBufferSource(),gain=context.createGain()
    src.buffer=buffer;src.loop=true;gain.gain.value=0
    src.connect(gain);gain.connect(master);src.start()
    return {src,gain:gain.gain}
  }
  function setup(){
    if(context){if(context.state==="suspended")context.resume();return}
    context=new AudioContext({latencyHint:"interactive"})
    master=context.createGain();master.gain.value=.5;master.connect(context.destination)
    const raw=resources.engine,header=new Int32Array(raw)
    let ptr=1
    for(let i=0;i<header[0];i++){
      const frequency=header[ptr++],count=header[ptr++],buffer=context.createBuffer(1,count,48000)
      buffer.getChannelData(0).set(new Float32Array(raw,ptr*4,count));ptr+=count
      layers.push({...loop(buffer),frequency})
    }
    for(const name of ["Air","Slip","Shift","Crush","RainRoof"]){
      context.decodeAudioData(resources[name].slice(0)).then(b=>sounds[name]=["Shift","Crush"].includes(name)?b:loop(b))
    }
  }
  function one(name){
    if(!sounds[name])return
    const s=context.createBufferSource()
    s.buffer=sounds[name];s.connect(master);s.start()
  }
  return {setup,update(r,mute,wet){
    if(!context)return
    const now=context.currentTime,s=r.s,pitch=s[12]*(r.id===2?8:6)/120
    master.gain.setTargetAtTime(mute?0:.58,now,.02)
    let a=0
    while(a<layers.length-2&&pitch>layers[a+1].frequency)a++
    const t=Math.min(1,Math.max(0,(pitch-layers[a].frequency)/(layers[a+1].frequency-layers[a].frequency)))
    layers.forEach(({src,gain},i)=>{
      const mix=i===a?1-t:i===a+1?t:0
      gain.setTargetAtTime(mix*(.31+.49*s[14]+.09*pitch/400),now,.021)
      src.playbackRate.setTargetAtTime(pitch*256/48000,now,.012)
    })
    const slip=Math.max(...[0,1,2,3].map(j=>Math.abs(s[27+j*9])))
    sounds.Slip?.gain.setTargetAtTime(Math.min(.31,Math.max(0,slip-.086)*2)*Math.min(1,r.speed/9),now,.04)
    sounds.Air?.gain.setTargetAtTime(Math.min(.39,r.speed**2*.000096),now,.06)
    sounds.RainRoof?.gain.setTargetAtTime(.18*wet,now,.07)
    if(gear!==r.gear[0])one("Shift")
    gear=r.gear[0]
    if(r.impact){one("Crush");r.impact=false}
  }}
}
