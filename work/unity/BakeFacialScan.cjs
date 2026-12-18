'use strict'
// Convert the Infinite head surface into a pupil-aligned facial relief field.
// Only the visible front shell contributes. A convex blend keeps each
// fighter's own proportions and all texture coordinates intact.
const fs=require('node:fs')
function raster(b){
 const g=JSON.parse(b.subarray(20,20+b.readUInt32LE(12)))
 const base=28+b.readUInt32LE(12)
 const view=i=>base+g.bufferViews[g.accessors[i].bufferView].byteOffset
 const V=view(1),T=view(0)
 const depth=new Float32Array(512*512).fill(-100)
 const tex=new Float32Array(512*512*2)
 const uv=(i,j)=>b.readFloatLE(view(3)+8*i+4*j)
 const pts=Array.from({length:g.accessors[1].count},(_,i)=>[0,4,8].map(j=>b.readFloatLE(V+12*i+j))).map(([x,y,z])=>[256+x*92,384-y*92,z*92])
 for(let k=0;k<g.accessors[0].count;k+=3){
   const [l,m,n]=[0,1,2].map(i=>b.readUInt16LE(T+2*(i+k)))
   const [[x,y,z],[a,b1,c],[d,e,f]]=[0,1,2].map(i=>pts[b.readUInt16LE(T+2*(i+k))])
   const det=(a-x)*(e-y)-(d-x)*(b1-y)
   if(Math.abs(det)<.0001)continue
   for(let j=Math.max(0,Math.ceil(Math.min(y,b1,e)));j<=Math.min(511,Math.max(y,b1,e));j++)
    for(let i=Math.max(0,Math.ceil(Math.min(x,a,d)));i<=Math.min(511,Math.max(x,a,d));i++){
     const u=((i-x)*(e-y)-(j-y)*(d-x))/det
     const v=((j-y)*(a-x)-(i-x)*(b1-y))/det
     const t=512*j+i,h=z+(c-z)*u+(f-z)*v
     if(u>=0&&v>=0&&u+v<=1&&h>depth[t]){
       depth[t]=h
       for(let q=0;q<2;q++)tex[2*t+q]=(1-u-v)*uv(l,q)+u*uv(m,q)+v*uv(n,q)
     }
    }
 }
 return {depth,tex}
}

// Source units are converted to mm using the 117-pixel interocular span.
const path=require('node:path'),sharp=require('sharp')
async function main(dir){
 const {depth,tex}=raster(fs.readFileSync(path.join(dir,'LeePerrySmith.glb')))
 async function map(name){
  const {data,info}=await sharp(path.join(dir,name)).removeAlpha().raw().toBuffer({resolveWithObject:true})
  return (i,k)=>data[3*(Math.floor(info.width*tex[2*i])+info.width*Math.floor(info.height*(1-tex[2*i+1])))+k]
 }
 const color=await map('Map-COL.jpg')
 const detail=await map('Infinite-Level_02_Tangent_SmoothUV.jpg')
 const size=384,field=Buffer.alloc(size*size*4)
 const table=Buffer.alloc(161*193*2)
 const loc=(x,y)=>Math.round(248+1.828125*x)+512*Math.round(224-y*(y>0?1.83:1.96))
 for(let j=0;j<size;j++)for(let i=0;i<size;i++){
   const k=loc((i+.5)/2-96,(j+.5)/2-120)
   const o=(j*size+i)*4
   const lum=t=>.235*color(t,0)+.65*color(t,1)+.115*color(t,2)
   const local=(lum(k-7)+lum(k+7)+lum(k-3584)+lum(k+3584))*.25
   field[o]=detail(k,0)
   field[o+1]=detail(k,1)
   field[o+2]=Math.max(0,Math.min(255,Math.round(128+(lum(k)-local)*2)))
   field[o+3]=color(k,0)-color(k,1)+96
 }
 for(let j=0;j<=192;j++)for(let i=0;i<=160;i++){
   const p=loc(i-80,j-120)
   let total=0,w=0
   for(let y=-3;y<=3;y++)for(let x=-3;x<=3;x++){
    const f=Math.exp(-.28*(x*x+y*y))
    total+=f*depth[p+x+512*y];w+=f
   }
   table.writeInt16LE(Math.round((total/w-depth[loc(-32,0)])*64/117*100),2*(j*161+i))
 }
 for(const [name,data] of [['FacialDepth',table],['FacialRelief',field]]){
  const file='Unity/Assets/Resources/Desktop/'+name+'.bytes'
  if(process.argv.includes('--check'))require('node:assert/strict').deepEqual(fs.readFileSync(file),data)
  else fs.writeFileSync(file,data)
 }
}
main(process.argv[2]).catch(e=>{console.error(e);process.exitCode=1})
