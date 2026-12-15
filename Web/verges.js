import * as T from "three"
import {walls} from "./forest.js"

// SP41 distance boards and pass names are placed in metres along the course.
export function verges(scene,track,at,maps){
  const steel=new T.MeshStandardMaterial({color:0x707376,metalness:.55,roughness:.48})
  const wall=new T.MeshStandardMaterial({map:maps.wall,roughness:.93,vertexColors:true,side:T.DoubleSide})
  const concrete=new T.MeshStandardMaterial({color:0x777672,side:T.DoubleSide,roughness:.96})
  const posts=[],backing=[],slabs=[]
  function box(list,p,yaw,x,y,z){
    const o=new T.Object3D()
    o.position.set(...p);o.rotation.y=yaw;o.scale.set(x,y,z);o.updateMatrix()
    list.push(o.matrix)
  }
  const turn=r=>-Math.atan2(r.dx,r.dz)
  for(const [a,b] of walls){
    const position=[],uv=[],tint=[],idx=[],top=[],cap=[]
    const end=Math.round((b-a)/track.ds)
    for(let j=0;j<=end;j++){
      const m=j*track.ds,r=track.get(Math.round(a/track.ds)+j)
      const h=Math.min(3.16+.26*Math.sin(.12*m),.7+.24*Math.min(m,(end-j)*track.ds))
      const foot=6.29
      for(const [i,y] of [-1.8,0,.47,h-.12,h].entries()){
        position.push(...at(r,foot+.13*y,y))
        uv.push(m*.235,y*.235)
        const s=[.24,.35,.81,.87,.56][i]*(.88+.12*Math.sin(m*.33))
        tint.push(s*.94,s*.98,s)
        const k=j*5+i
        if(j<end&&i<4)idx.push(k,k+5,k+1,k+1,k+5,k+6)
      }
      for(const [k,[x,y]] of [[-.24,-.03],[-.24,.1],[.26,.1],[.26,-.03]].entries()){
        top.push(...at(r,foot+h*.13+x,h+y))
        const a=4*j+k
        if(j<end&&k<3)cap.push(a,a+1,a+4,a+4,a+1,a+5)
      }
      if(j%13===0)box(slabs,at(r,foot+.04,h*.47),turn(r),.24,h+.41,.19)
    }
    const g=new T.BufferGeometry()
    g.setAttribute("position",new T.Float32BufferAttribute(position,3))
    g.setAttribute("uv",new T.Float32BufferAttribute(uv,2))
    g.setAttribute("color",new T.Float32BufferAttribute(tint,3))
    g.setIndex(idx);g.computeVertexNormals()
    const trim=new T.BufferGeometry()
    trim.setAttribute("position",new T.Float32BufferAttribute(top,3))
    trim.setIndex(cap);trim.computeVertexNormals()
    const coping=new T.Mesh(trim,concrete)
    coping.receiveShadow=true;scene.add(coping)
    const face=new T.Mesh(g,wall)
    face.castShadow=face.receiveShadow=true;scene.add(face)
  }
  const plates=new Map()
  function sign(d,side,width,height,y,name,detail=""){
    const r=track.get(Math.round(d/track.ds)),yaw=turn(r)-side*.24
    const x=side*(6.12+width*.14)
    const p=new T.Vector3(...at(r,x,y))
    const dir=new T.Vector3(Math.sin(yaw),0,Math.cos(yaw))
    function step(dx,dy=0,dz=0){
      return p.clone().addScaledVector(dir,dz).add(new T.Vector3(Math.cos(yaw)*dx,dy,-Math.sin(yaw)*dx)).toArray()
    }
    for(const u of width>1.75?[-.32,.32]:[0])box(posts,step(width*u,-y*.5-.42,-.1),yaw,.07,y+.83,.07)
    box(backing,p.toArray(),yaw,width+.022,height+.022,.065)
    if(!plates.has(name)){
      const canvas=document.createElement("canvas")
      canvas.width=detail?1024:256;canvas.height=Math.round(canvas.width*height/width)
      const ctx=canvas.getContext("2d"),w=canvas.width,h=canvas.height
      ctx.fillStyle=detail?"#08499a":"#eeeeec";ctx.fillRect(0,0,w,h)
      ctx.fillStyle=ctx.strokeStyle=detail?"#f9faf6":"#171719"
      if(name===">"||name==="<"){
        if(name==="<"){ctx.translate(w,0);ctx.scale(-1,1)}
        ctx.beginPath()
        for(const [x,y] of [[.01,0],[.52,0],[.99,.5],[.52,1],[.01,1],[.48,.5]])ctx.lineTo(x*w,y*h)
        ctx.fill()
      }else{
        ctx.lineWidth=detail?9:7;ctx.beginPath();ctx.roundRect(10,10,w-20,h-20,detail?24:10);ctx.stroke()
        ctx.textAlign="center";ctx.textBaseline="middle"
        ctx.font="bold "+Math.floor(h*.47)+"px Arial";ctx.fillText(name,w*.5,h*(detail?.37:.55),w*.87)
        if(detail){ctx.font="bold "+Math.floor(h*.21)+"px Arial";ctx.fillText(detail,w*.5,h*.77)}
      }
      const map=new T.CanvasTexture(canvas)
      map.colorSpace=T.SRGBColorSpace;map.anisotropy=8
      plates.set(name,{map,objects:[]})
    }
    box(plates.get(name).objects,step(0,0,.035),yaw,width,height,1)
  }
  for(const [d,title,m] of [[52,"Lago Alto",1135],[1185,"Passo del Vento",1188],[2528,"Pian della Croce",1134]])
    sign(d,1,3.58,1.17,2.21,title,"SP 41     •     "+m+" m")
  for(const [d,side] of [[510,-1],[621,1],[858,-1],[1232,1],[1547,-1],[2071,1],[2335,-1],[3650,-1]]){
    for(const delta of [150,100,50]){
      if(delta>50&&d===621)continue
      sign(d-delta,side,.83,.55,1.44,String(delta))
    }
    for(let i=0;i<4;i++)sign(d+22+i*18,side,.61,.72,1.49,side>0?"<":">")
  }
  function batch(list,geo,material){
    const m=new T.InstancedMesh(geo,material,list.length)
    list.forEach((matrix,i)=>m.setMatrixAt(i,matrix))
    m.castShadow=m.receiveShadow=true;scene.add(m)
  }
  for(const list of [posts,backing,slabs])batch(list,new T.BoxGeometry(),list===slabs?concrete:steel)
  for(const {map,objects} of plates.values())batch(objects,new T.PlaneGeometry(),new T.MeshStandardMaterial({map,roughness:.64}))
}
