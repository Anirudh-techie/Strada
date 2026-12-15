import {chromium} from "playwright-core"
import {createServer} from "node:http"
import fs from "node:fs"
import path from "node:path"
import {fileURLToPath,pathToFileURL} from "node:url"
import assert from "node:assert/strict"
import sharp from "sharp"
const folder=fileURLToPath(new URL("./dist/",import.meta.url))
const server=createServer((req,res)=>{
  const name=req.url==="/"?"index.html":path.basename(req.url)
  const file=path.join(folder,name)
  if(!fs.existsSync(file)||!fs.statSync(file).isFile()){res.writeHead(404);res.end();return}
  res.setHeader("Content-Type",({".js":"text/javascript",".html":"text/html",".wasm":"application/wasm"})[path.extname(file)]||"application/octet-stream")
  fs.createReadStream(file).pipe(res)
})
server.listen(0,"127.0.0.1")
let browser
try{
  browser=await chromium.launch({channel:"chrome",headless:true,args:["--enable-gpu","--use-angle=d3d11","--ignore-gpu-blocklist","--autoplay-policy=no-user-gesture-required"]})
  const page=await browser.newPage({viewport:{width:1920,height:1080}})
  const errors=[]
  page.on("pageerror",e=>{console.log("JS ERROR",e);errors.push(e)})
  page.on("console",m=>{if(m.type()==="error")errors.push(m.text());if(["error","warning"].includes(m.type()))console.log(m.text().slice(0,400))})
  const offline=process.argv.includes("--offline")
  const local=process.argv[process.argv.indexOf("--offline")+1]
  const html=local?pathToFileURL(path.resolve(local)):new URL("../Strada.html",import.meta.url)
  await page.goto(offline?html.href:"http://127.0.0.1:"+server.address().port)
  await page.getByText("Accelerate to start").waitFor({timeout:90000})
  console.log("Loaded")
  await page.screenshot({path:".cache/web-grid.png"})
  await page.keyboard.down("w")
  await page.waitForFunction(()=>Number(document.querySelector("#speed").textContent)>22,null,{timeout:90000})
  const drivingStats=duration=>page.evaluate(async duration=>{
    const gl=document.querySelector("canvas").getContext("webgl2")
    const ext=gl.getExtension("WEBGL_debug_renderer_info"),start=performance.now()
    let last=start,frames=[]
    do{
      await new Promise(r=>requestAnimationFrame(r))
      const now=performance.now()
      if(last>start+250)frames.push(now-last)
      last=now
    }while(last-start<duration)
    frames.sort((a,b)=>a-b)
    const ms=frames.reduce((a,b)=>a+b)/frames.length
    return {gpu:ext?gl.getParameter(ext.UNMASKED_RENDERER_WEBGL):null,
      size:[gl.drawingBufferWidth,gl.drawingBufferHeight],frames:frames.length,
      meanMs:ms,p95Ms:frames[Math.floor(.95*frames.length)],maxMs:frames.at(-1),avgFps:1000/ms}
  },duration)
  console.log("Driving",await drivingStats(4250))
  await page.keyboard.up("w")
  await page.screenshot({path:".cache/web-drive.png"})
  console.log("Speed",await page.locator("#speed").textContent())
  await page.keyboard.press("3")
  await page.getByText("Stingray C7").waitFor()
  await page.keyboard.press("g")
  await page.getByText("G · Ghost off").waitFor()
  await page.mouse.wheel(0,-200)
  await page.getByText("THROTTLE 10%").waitFor()
  await page.keyboard.press("p")
  await page.getByText("Paused",{exact:false}).waitFor()
  await page.reload()
  await page.getByText("Accelerate to start").waitFor({timeout:90000})
  await page.getByText("Stingray C7").waitFor()
  await page.getByText("G · Ghost off").waitFor()
  await page.screenshot({path:".cache/web-c7.png"})
  await page.evaluate(best=>{
    localStorage.setItem("strada.sp41.standing.1.rs",best)
  },fs.readFileSync(".cache/web-pb.json","utf8"))
  await page.keyboard.press("1")
  await page.keyboard.press("g")
  await page.getByText("G · PB ghost").waitFor()
  await page.mouse.wheel(0,-300)
  await page.waitForFunction(()=>parseFloat(document.querySelector("#delta").textContent)>.8)
  await page.screenshot({path:".cache/web-ghost.png"})
  // Keep the test replay behind the player to exercise the rear-facing view.
  await page.evaluate(()=>{
    const key="strada.sp41.standing.1.rs",poses=JSON.parse(localStorage.getItem(key))
    for(const pose of poses)pose[0]*=1.21
    localStorage.setItem(key,JSON.stringify(poses))
  })
  await page.keyboard.press("r")
  await page.keyboard.down("w")
  console.log("Racing ghost with mirror",await drivingStats(3100))
  await page.waitForFunction(()=>parseFloat(document.querySelector("#delta").textContent)<-.55)
  await page.keyboard.up("w")
  await page.screenshot({path:".cache/web-mirror.png"})
  await page.keyboard.press("g")
  await page.getByText("G · Ghost off").waitFor()
  await page.screenshot({path:".cache/web-mirror-off.png"})
  // Compare the glass, away from the HUD, against the same area with G off.
  async function ghostPixels(file){
    const rgb=await sharp(file).extract({left:840,top:58,width:240,height:132})
      .removeAlpha().raw().toBuffer()
    let count=0
    for(let i=0;i<rgb.length;i+=3){
      if(rgb[i+2]>rgb[i]+42&&rgb[i+1]>rgb[i]+34&&rgb[i+2]>124)count++
    }
    return count
  }
  const on=await ghostPixels(".cache/web-mirror.png"),off=await ghostPixels(".cache/web-mirror-off.png")
  assert(on>off+250,`Expected the trailing ghost in the mirror (on ${on}, off ${off})`)
  assert.equal(errors.length,0)
  console.log("Browser smoke passed")
}finally{await browser?.close();server.close()}
