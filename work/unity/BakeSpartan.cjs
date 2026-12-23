'use strict'
// Project the clothed HSR0042 scan to three charts with shared winding.
// Only sample the upper arm, forearm and lower thigh. Reject sleeves,
// silhouette outliers and gaps before removing the source light.
const fs=require('fs'),sharp=require('sharp'),assert=require('node:assert/strict')
const root=process.argv[2]||'Unity/Logs/Body18'
const base=root+'/HSR0042-Body-045_LOD0'
const {section,F,male,clamp,fade}=require('./ScanFields.cjs')(root)
const sections=[[[237,1425,-23],[368,1178,-62],1,.79],
 [[368,1178,-62],[445,931,36],1,.83],[[164,492,-91],[151,796,-20],-1,.83]]
const width=2048,height=2048,rows=64,cols=48
const dir=__dirname+'/legacy/'
async function bake(){
 const file=fs.readFileSync(base+'.obj','ascii')
 const {data,info}=await sharp(base+'_u0_v0_diffuse.png',{limitInputPixels:false}).removeAlpha().raw().toBuffer({resolveWithObject:true})
 const pos=[null],uv=[null],faces=[]
 for(const line of file.split('\n')){
  if(line.startsWith('v ')){const [,x,y,z]=line.split(' ');pos.push([x*1000,z*1000,y*1000])}
  if(line.startsWith('vt ')){const [,u,v]=line.split(' ');uv.push([u*(info.width-1),(1-v)*(info.height-1)])}
  if(line.startsWith('f '))faces.push(line)
 }
 const field=Buffer.alloc(3*rows*cols*2),out=Buffer.alloc(width*height*3,128)
 for(let part=0;part<3;part++){
  const [a,b,side,scale]=sections[part],sample=section(a,b,F,side)
  const top=part===2?1024:0,left=part===1?1024:0,size=part===2?2048:1024
  const chart=pos.map(p=>{
   if(!p||p[0]<18||p[1]<443)return
   const {t,r,u}=sample(p)
   if(t<-.025||t>1.025||Math.abs(male[part](t,u)-r*scale)>13)return
   return [u*size,t*1023]
  })
  const raster=Buffer.alloc(size*1024*3)
  let hits=0
  for(const line of faces){
   let n=parseInt(line.slice(2))
   if(!chart[n])continue
   const f=line.trim().split(' ').slice(1).map(k=>k.split('/').map(Number))
   if(f.some(([i])=>!chart[i]))continue
   let [[x,y],[x1,y1],[x2,y2]]=f.map(([i])=>chart[i])
   if(Math.max(x,x1,x2)-Math.min(x,x1,x2)>size/2){
    if(x<size/2)x+=size;if(x1<size/2)x1+=size;if(x2<size/2)x2+=size
   }
   const [[u,v],[u1,v1],[u2,v2]]=f.map(([,j])=>uv[j])
   const det=(x1-x)*(y2-y)-(x2-x)*(y1-y)
   if(Math.abs(det)<.0001)continue
   for(let j=Math.max(0,Math.ceil(Math.min(y,y1,y2)));j<=Math.min(1023,Math.max(y,y1,y2));j++)
    for(let i=Math.ceil(Math.min(x,x1,x2));i<=Math.max(x,x1,x2);i++){
     const s=((i-x)*(y2-y)-(j-y)*(x2-x))/det,t=((j-y)*(x1-x)-(i-x)*(y1-y))/det
     if(s<0||t<0||s+t>1)continue
     let dx=Math.round(u+s*(u1-u)+t*(u2-u)),dy=Math.round(v+s*(v1-v)+t*(v2-v))
     const k=(dy*info.width+dx)*3,o=(j*size+i%size)*3
     if(data[k]<60||data[k]<data[k+1]*1.06||data[k+2]>data[k+1]*1.1)continue
     hits++
     for(let c=0;c<3;c++)raster[o+c]=data[k+c]
    }
  }
  const raw={width:size,height:1024,channels:3}
  const low=await sharp(raster,{raw}).blur(27).raw().toBuffer()
  for(let j=0;j<1024;j++)for(let i=0;i<size;i++){
   const k=(j*size+i)*3,index=((j+top)*width+i+left)*3
   if(!raster[k]||low[k]<93)continue
   const weight=fade(93,137,low[k])*fade(0,14,Math.min(j,1023-j,i,size-1-i))
   for(let c=0;c<3;c++)out[index+c]=clamp(128+weight*(raster[k+c]-low[k+c])*2,70,186)
  }
  console.log(part,'samples',hits,'usable',raster.filter((v,k)=>k%3===0&&v>0).length)
  assert(hits>70000)
  for(let j=0;j<rows;j++){
   let t=j/(rows-1),ring=Array.from({length:cols},(_,i)=>male[part](t,i/cols))
   let mean=ring.reduce((n,v)=>n+v)/cols
   for(let i=0;i<cols;i++){
    let r=clamp(ring[i]-mean,-10,10)
    field.writeInt16LE(Math.round(100*r),2*(part*rows*cols+j*cols+i))
   }
  }
 }
 const tex=await sharp(out,{raw:{width,height,channels:3}}).png().toBuffer()
 for(let [name,bytes] of [['LaconicScan',field],['LaconicSkin',tex]]){
  let f=dir+name+'.bytes'
  if(process.argv.includes('--check'))assert(fs.readFileSync(f).equals(bytes),f)
  else fs.writeFileSync(f,bytes)
 }
}
bake().catch(e=>{console.error(e);process.exitCode=1})
