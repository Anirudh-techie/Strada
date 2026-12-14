import {chromium} from "playwright-core"
import {createServer} from "node:http"
import fs from "node:fs"
import path from "node:path"
import {fileURLToPath} from "node:url"
import assert from "node:assert/strict"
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
  browser=await chromium.launch({channel:"chrome",headless:true,args:["--enable-unsafe-swiftshader","--autoplay-policy=no-user-gesture-required"]})
  const page=await browser.newPage({viewport:{width:1280,height:720}})
  const errors=[]
  page.on("pageerror",e=>{console.log("JS ERROR",e);errors.push(e)})
  page.on("console",m=>{if(m.type()==="error")errors.push(m.text());if(["error","warning"].includes(m.type()))console.log(m.text().slice(0,400))})
  const offline=process.argv.includes("--offline")
  await page.goto(offline?new URL("../Strada.html",import.meta.url).href:"http://127.0.0.1:"+server.address().port)
  await page.getByText("Accelerate to start").waitFor({timeout:90000})
  console.log("Loaded")
  await page.screenshot({path:".cache/web-grid.png"})
  await page.keyboard.down("w")
  await page.waitForFunction(()=>Number(document.querySelector("#speed").textContent)>22,null,{timeout:90000})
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
  assert.equal(errors.length,0)
  console.log("Browser smoke passed")
}finally{await browser?.close();server.close()}
