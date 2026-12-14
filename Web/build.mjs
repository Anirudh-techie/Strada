import fs from "node:fs"
import {execFileSync} from "node:child_process"
import {build} from "esbuild"
import sharp from "sharp"
import {fileURLToPath} from "node:url"
process.chdir(fileURLToPath(new URL(".",import.meta.url)))
fs.mkdirSync("dist",{recursive:true})
if(!process.argv.includes("--code")){
  const copy=(src,to)=>fs.copyFileSync(src,"dist/"+to)
  copy("../Game/Art/Pass.bin","Pass.bin")
  for(const code of ["rs","r35","c7","nsx","c110"])copy("../Game/Ghosts/"+code+".bin",code+".bin")
  copy("../Game/Sound/FlatSix.bin","engine.bin")
  for(const wav of ["Air","Slip","Shift","Crush","RainRoof"])copy("../Game/Sound/"+wav+".wav",wav+".wav")
  fs.cpSync("../Licenses","dist/Licenses",{recursive:true})
  copy("node_modules/three/LICENSE","Licenses/Three.txt")
  for(const [file,target,w] of [
    ["asphalt_track_Diffuse.jpg","road",2048],["asphalt_track_nor_gl.jpg","normal",2048],
    ["aerial_grass_rock_Diffuse.jpg","valley",2048],["rock_face_03_Diffuse.jpg","cliff",1024],
    ["Pinus0.png","pine",512],["Spruce0.png","fir",512],["Scots0.png","scots",512]]){
    await sharp("../Game/Art/"+file).resize(w).webp({quality:90}).toFile("dist/"+target+".webp")
  }
  execFileSync("ffmpeg",["-loglevel","error","-y","-i","../Game/Art/Alpi.hdr","-vf","scale=4096:2048,format=gbrpf32le,tonemap=mobius:desat=1.0:peak=5,zscale=t=iec61966-2-1:tin=linear:p=bt709:pin=bt709:m=bt709,format=yuvj420p","-q:v","2","dist/alpi.jpg"])
}
if(!process.argv.includes("--media")){
  fs.copyFileSync("index.html","dist/index.html")
  const config={absWorkingDir:process.cwd(),entryPoints:["game.js"],bundle:true,target:"es2022",minify:true}
  await build({...config,format:"esm",outfile:"dist/strada.js"})
  // Also ship a self-contained HTML edition. No private token, CDN or local
  // HTTP server required to race from the extracted release.
  const files={}
  for(const f of fs.readdirSync("dist")){
    if(!/\.(jpg|webp|bin|wasm|wav)$/.test(f))continue
    const type=f.endsWith(".webp")?"image/webp":f.endsWith(".jpg")?"image/jpeg":"application/octet-stream"
    files[f]="data:"+type+";base64,"+fs.readFileSync("dist/"+f).toString("base64")
  }
  const {outputFiles}=await build({...config,format:"iife",write:false})
  const script="window.stradaFiles="+JSON.stringify(files)+";"+outputFiles[0].text
  const page=fs.readFileSync("index.html","utf8").replace(/<script type="module".*?<\/script>/,()=>"<script>"+script.replace(/<\/script/gi,"<\\/script")+"</script>")
  fs.writeFileSync("../Strada.html",page)
}
