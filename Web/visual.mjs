// Reproducible renderer check using the test driver's saved poses, with no save writes.
import {chromium} from "playwright-core"
import {createServer} from "node:http"
import fs from "node:fs"
import path from "node:path"
import {fileURLToPath} from "node:url"
import {build} from "esbuild"
const root=fileURLToPath(new URL(".",import.meta.url)), out=path.join(root,"..",".cache",process.argv[2]||"visual")
fs.mkdirSync(out,{recursive:true})
const scene=fs.readFileSync(path.join(root,"game.js"),"utf8").replace("  let asleep=false",`
  window.inspectCar=(d,id,p,elapsed=1/60,cut=false)=>{
    if(id!==r.id)reset(id)
    r.t=cut?0:p[0]
    r.index=track.wrap(Math.round(d/track.ds));r.distance=d
    r.s[0]=p[2];r.s[1]=-p[4];r.s[2]=p[3];r.s[3]=p[5];r.s[8]=p[6];r.s[9]=p[7]
    r.speed=r.s[4]=p[8]||0;r.s[12]=r.speed>0?5670:r.shape[7];r.gear[0]=r.speed>0?3:1
    draw(r,elapsed,false,false)
    ui(performance.now())
  }
  return
  let asleep=false`)
const result=await build({stdin:{contents:scene,resolveDir:root},write:false,bundle:true,format:"esm",target:"es2022"})
const server=createServer((req,res)=>{
  const name=req.url==="/"?"index.html":path.basename(req.url),file=path.join(root,"dist",name)
  if(!fs.existsSync(file)||!fs.statSync(file).isFile()){res.writeHead(404);res.end();return}
  res.setHeader("Content-Type",({".js":"text/javascript",".html":"text/html",".wasm":"application/wasm"})[path.extname(file)]||"application/octet-stream")
  if(name==="strada.js")return res.end(result.outputFiles[0].contents)
  fs.createReadStream(file).pipe(res)
})
server.listen(0,"127.0.0.1")
let browser
try{
  browser=await chromium.launch({channel:"chrome",headless:true,args:["--enable-gpu","--use-angle=d3d11","--ignore-gpu-blocklist","--disable-frame-rate-limit","--disable-gpu-vsync","--disable-background-timer-throttling"]})
  const page=await browser.newPage({viewport:{width:1920,height:1080}})
  let fail=false
  page.on("pageerror",e=>{console.log(e);fail=true})
  page.on("console",m=>{if(m.type()==="error")fail=true;if(["error","warning"].includes(m.type()))console.log(m.text().slice(0,1100))})
  await page.goto("http://127.0.0.1:"+server.address().port)
  await page.waitForFunction(()=>window.inspectCar!==undefined,null,{timeout:60000})
  const info=await page.evaluate(poses=>{
    const gl=document.querySelector("canvas").getContext("webgl2"),debug=gl.getExtension("WEBGL_debug_renderer_info")
    const ext=gl.getExtension("EXT_disjoint_timer_query_webgl2")
    let samples=[],gpu=[]
    function poll(){
      while(samples.length&&gl.getQueryParameter(samples[0],gl.QUERY_RESULT_AVAILABLE)){
        const q=samples.shift()
        if(!gl.getParameter(ext.GPU_DISJOINT_EXT))gpu.push(gl.getQueryParameter(q,gl.QUERY_RESULT)*1e-6)
        gl.deleteQuery(q)
      }
    }
    window.measure=async([d,id,n])=>{
      let j=poses.findIndex(p=>p[1]>=d)
      const next=()=>new Promise(resolve=>requestAnimationFrame(resolve))
      function run(s,cut=false){
        const k=Math.min(poses.length-2,j+Math.floor(s)),p=poses[k],b=poses[k+1],f=s%1
        const a=p.map((v,i)=>i===5?v+f*Math.atan2(Math.sin(b[i]-v),Math.cos(b[i]-v)):v+f*(b[i]-v))
        a.push(d?(b[1]-p[1])/.04:0)
        window.inspectCar(a[1],id,a,1/60,cut)
      }
      run(0,true)
      for(let i=0;i<14;i++){await next();run(0)}
      if(!n)return
      gpu=[];const frames=[],cpu=[]
      let last=performance.now()
      for(let i=0;i<n;i++){
        await next()
        const t=performance.now();frames.push(t-last);last=t
        const q=ext&&i%5===0?gl.createQuery():null
        if(q)gl.beginQuery(ext.TIME_ELAPSED_EXT,q)
        run(i/2.4)
        if(q){gl.endQuery(ext.TIME_ELAPSED_EXT);samples.push(q)}
        poll();cpu.push(performance.now()-t)
      }
      for(let i=0;i<6;i++){await next();poll()}
      const stats=a=>{
        if(!a.length)return null
        a.sort((u,v)=>u-v);const avg=a.reduce((s,x)=>s+x,0)/a.length
        return [avg,a[Math.floor(.5*a.length)],a[Math.floor(.95*a.length)],a.at(-1)].map(x=>+x.toFixed(2))
      }
      return {d,id,n,frame:stats(frames),submit:stats(cpu),gpu:stats(gpu)}
    }
    return {renderer:gl.getParameter(debug.UNMASKED_RENDERER_WEBGL),timer:!!ext,size:[gl.drawingBufferWidth,gl.drawingBufferHeight]}
  },JSON.parse(fs.readFileSync(path.join(root,"../.cache/web-pb.json"),"utf8")))
  console.log(info)
  const results=[]
  const tests=process.argv.slice(3)
  for(const entry of tests.length?tests:["0","660:1","1630:2","2170:3","2910:4","100:0:140","1480:0:140","2550:2:140"]){
    const [d,id=0,n=0]=entry.split(":").map(Number)
    const trial=await page.evaluate(input=>window.measure(input),[d,id,n])
    if(n){results.push(trial);console.log(JSON.stringify(trial))}
    else await page.screenshot({path:path.join(out,d+"-"+id+".png")})
    if(fail)throw Error("Render error")
  }
  fs.writeFileSync(path.join(out,"stats.json"),JSON.stringify({info,results},null,2))
}finally{await browser?.close();server.close()}
