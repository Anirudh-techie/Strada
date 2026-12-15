// Replay the exact 100 Hz test inputs through the packaged game's 400 Hz
// WebAssembly input buffer. The browser still drives simulation scheduling,
// drawing, audio, save handling and the HUD. No test API ships in the build.
import {chromium} from "playwright-core"
import fs from "node:fs"
import path from "node:path"
import {pathToFileURL} from "node:url"
import assert from "node:assert/strict"
const test=JSON.parse(fs.readFileSync(".cache/web-input.json"))
const reference=JSON.parse(fs.readFileSync(".cache/web-pb.json"))
const browser=await chromium.launch({channel:"chrome",headless:true,
  args:["--enable-gpu","--use-angle=d3d11","--ignore-gpu-blocklist","--autoplay-policy=no-user-gesture-required"]})
try{
  const page=await browser.newPage({viewport:{width:1920,height:1080}})
  const errors=[]
  page.on("pageerror",e=>{console.log(e);errors.push(e)})
  page.on("console",m=>{if(m.type()==="error"){console.log(m.text().slice(0,400));errors.push(m.text())}})
  await page.addInitScript(commands=>{
    window.testTicks=0
    const original=WebAssembly.instantiate.bind(WebAssembly)
    WebAssembly.instantiate=async(...args)=>{
      const result=await original(...args)
      const w=result.instance?.exports
      if(!w?.vehicle)return result
      const input=new Float32Array(w.memory.buffer,w.input(),4)
      function step(){
        if(input[1]===1){
          const [steer,pedal]=commands[Math.floor(window.testTicks++/4)]||[0,0]
          input[0]=steer;input[1]=Math.max(0,pedal);input[2]=Math.max(0,-pedal)
        }
        w.step()
      }
      return {...result,instance:{exports:{...w,step}}}
    }
  },test)
  await page.goto(pathToFileURL(path.resolve(process.argv[2]||"Strada.html")).href)
  await page.getByText("Accelerate to start").waitFor({timeout:90000})
  console.log("Loaded")
  await page.waitForTimeout(1200)
  await page.evaluate(()=>{
    window.frames=[]
    let prev
    function record(){
      if(window.testTicks){
        const now=performance.now()
        if(prev)frames.push([testTicks/400,now-prev])
        prev=now
      }
      if(!document.getElementById("sector").textContent.match(/FINISH|INVALID/))requestAnimationFrame(record)
    }
    requestAnimationFrame(record)
  })
  await page.keyboard.down("w")
  await page.waitForFunction(()=>/FINISH|INVALID/.test(document.getElementById("sector").textContent),null,{timeout:175000})
  await page.keyboard.up("w")
  const data=await page.evaluate(()=>{
    const gl=document.getElementById("view").getContext("webgl2")
    const renderer=gl.getParameter(gl.getExtension("WEBGL_debug_renderer_info").UNMASKED_RENDERER_WEBGL)
    return {renderer,size:[gl.drawingBufferWidth,gl.drawingBufferHeight],frames:window.frames,
      ticks:window.testTicks,sector:document.getElementById("sector").textContent,pb:JSON.parse(localStorage.getItem("strada.sp41.standing.1.rs"))}
  })
  const {frames,pb,...info}=data
  console.log(info)
  fs.writeFileSync(".cache/web-lap.json",JSON.stringify({...info,frames}))
  function report(name,items){
    if(!items.length)return
    const times=items.map(f=>f[1]).sort((a,b)=>a-b)
    const mean=times.reduce((a,b)=>a+b)/times.length
    console.log(name,JSON.stringify({count:items.length,avgFps:1000/mean,meanMs:mean,
      p95:times[Math.floor(times.length*.95)],p99:times[Math.floor(times.length*.99)],max:times.at(-1),
      over25:times.filter(t=>t>25).length,over50:times.filter(t=>t>50).length}))
  }
  report("Full course",frames)
  report("Wet section",frames.filter(([time])=>{
    const d=reference[Math.min(reference.length-1,Math.round(time*25))][1]
    return d>=1110&&d<=2460
  }))
  console.log("Largest intervals [lap seconds, ms]",frames.sort((a,b)=>b[1]-a[1]).slice(0,6))
  assert.equal(data.sector,"FINISH")
  assert.equal(pb.length,reference.length)
  assert.equal(pb.at(-1)[0],reference.at(-1)[0])
  await page.screenshot({path:".cache/web-finish.png"})
  await page.reload()
  await page.getByText("G · PB ghost").waitFor({timeout:60000})
  assert.equal(errors.length,0)
  console.log("Finished and reloaded the recorded lap in the standalone build.")
}finally{await browser.close()}
