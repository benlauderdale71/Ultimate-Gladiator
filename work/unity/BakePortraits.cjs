'use strict'
// HSRD-100 LOD0. Project OBJ triangles in physical space, sampling the
// original UV per corner to avoid interpolating across texture seams.
const fs=require('fs'),sharp=require('sharp'),path=require('path')
const W=512,N=W*W,dir=process.argv[2]
async function project(id,x0,y0,z0,yaw){
 const name=path.join(dir,'HSR0'+id.replace('-','-Body-')+'_LOD0')
 const src=fs.readFileSync(name+'.obj'),v=[null],uv=[null],s=Math.sin(yaw),c=Math.cos(yaw)
 const depth=new Float32Array(N).fill(-150),us=new Float32Array(N),vs=new Float32Array(N)
 for(let p=0,j=0;p<src.length;p=j+1){
  j=src.indexOf(10,p);if(j<0)j=src.length
  if(src[p]===118){
   const [,a,b,h]=src.toString('ascii',p,j).split(' ')
   if(src[p+1]===116){uv.push([+a,1-b]);continue}
   if(src[p+1]!==32)continue
   const x=1000*a-x0,y=1000*h-y0,z=1000*b-z0
   v.push(Math.abs(y)>140?null:[256+2*(c*x-s*z),256-2*y,s*x+c*z])
  }else if(src[p]===102&&src[p+1]===32){
   const f=src.toString('ascii',p,j).trim().split(/\s+/).slice(1).map(x=>x.split('/').map(Number))
   const [a,b,d]=f.map(q=>v[q[0]])
   if(!a||!b||!d)continue
   const [ta,tb,td]=f.map(q=>uv[q[1]])
   const u=b[0]-a[0],w=b[1]-a[1],l=d[0]-a[0],h=d[1]-a[1],det=u*h-l*w
   if(Math.abs(det)<1e-6)continue
   const minX=Math.max(0,Math.ceil(Math.min(a[0],b[0],d[0]))),maxX=Math.min(W-1,Math.max(a[0],b[0],d[0]))
   for(let y=Math.max(0,Math.ceil(Math.min(a[1],b[1],d[1])));y<=Math.min(W-1,Math.max(a[1],b[1],d[1]));y++)
    for(let x=minX;x<=maxX;x++){
     let r=((x-a[0])*h-(y-a[1])*l)/det,t=((y-a[1])*u-(x-a[0])*w)/det,q=1-r-t
     if(q<0||r<0||t<0)continue
     let i=x+y*W,z=q*a[2]+r*b[2]+t*d[2]
     if(depth[i]>=z)continue
     depth[i]=z;us[i]=q*ta[0]+r*tb[0]+t*td[0];vs[i]=q*ta[1]+r*tb[1]+t*td[1]
    }
  }
 }
 const {data,info}=await sharp(name+'_u0_v0_diffuse.png',{limitInputPixels:300000000}).removeAlpha().raw().toBuffer({resolveWithObject:true})
 const rgb=Buffer.alloc(N*3)
 for(let i=0;i<N;i++){
  const k=3*(Math.floor(us[i]*info.width)+Math.floor(vs[i]*info.height)*info.width)
  for(let j=0;j<3;j++)rgb[3*i+j]=data[k+j]
 }
 return {rgb,depth}
}
const setups=[['040-074',35,1700,185,0],['042-045',44,1662,160,0],['081-074',-47,1615,15,.19],['102-073',-126,1566,176,.18]]
async function bodyMap(){
 // Front of the pectoral girdle. Extract a region of uninterrupted skin
 // between the collar and abdomen. Preserve hue variation independently
 // of studio illumination and the original subject's complexion.
 const {depth,rgb}=await project('042-045',42,1250,145,0)
 const image=sharp(rgb,{raw:{width:W,height:W,channels:3}})
 if(process.argv.includes('--proof'))await image.clone().png().toFile(dir+'/Chest18.png')
 const base=await image.clone().blur(15).raw().toBuffer()
 const detail=await image.clone().blur(1.5).raw().toBuffer()
 const field=Buffer.alloc(N*4)
 const lum=(pic,k)=>.24*pic[k*3]+.63*pic[k*3+1]+.13*pic[k*3+2]
 for(let j=0;j<W;j++)for(let i=0;i<W;i++){
  const k=j*W+i
  const pack=v=>clamp(Math.round(128+v),0,255)
  const relief=step=>.84*(lum(rgb,k-step)-lum(rgb,k+step))
     +.54*(lum(detail,k-step*3)-lum(detail,k+step*3))
  const variation=lum(rgb,k)-lum(base,k)
  const hue=rgb[k*3]-rgb[k*3+1]-(base[k*3]-base[k*3+1])
  if(i<12||j<12||i>=W-12||j>=W-12||depth[k]<-55){field.fill(128,k*4,k*4+4);continue}
  field[4*k]=pack(relief(1));field[4*k+1]=pack(relief(-W))
  field[4*k+2]=pack(3*variation);field[4*k+3]=pack(4*hue)
 }
 return field
}
// Inner registration uses pupil centres, then vertical alignment of the
// lip seam. Remove the head's rigid rotation before transferring depth.
const marks=[[122,152,204,152,251],[115,159,203,159,255],
 [124,148,201,148,237],[122,153,202,161,246]]
const clamp=(v,a,b)=>Math.max(a,Math.min(b,v))
function bake({rgb,depth},slot,atlas,table){
 const [x,y,u,v,mouth]=marks[slot],step=1.6,mid=(y+v)/2,scale=(u-x)/64
 function point(a,b){
  const i=Math.round(step*((x+u)*.5+scale*a+(v-y)/64*b))
  const j=Math.round(step*(mid+(v-y)/64*a-b*(b<0?(mouth-mid)/66:scale)))
  return clamp(i,1,510)+W*clamp(j,1,510)
 }
 function z(a,b){
  let sum=0
  const p=point(a,b)
  for(let i=-2;i<=2;i++)for(let j=-2;j<=2;j++)sum+=depth[p+i+W*j]
  return sum/25
 }
 const l=z(-32,0),r=z(32,0),offset=(a,b)=>clamp((z(a,b)-lerp(l,r,(a+32)/64))*1.25/scale,-48,42)
 const lerp=(a,b,t)=>a+(b-a)*t
 for(let j=0;j<=192;j++)for(let i=0;i<=160;i++){
  const value=offset(i-80,j-120)
  table.writeInt16LE(Math.round(100*value),2*(slot*161*193+j*161+i))
 }
 const lum=k=>.23*rgb[3*k]+.64*rgb[3*k+1]+.13*rgb[3*k+2]
 for(let j=0;j<384;j++)for(let i=0;i<384;i++){
  let a=(i+.5)/2-96,b=(j+.5)/2-120,k=point(a,b)
  const o=4*((j+384*(slot>>1))*768+i+384*(slot%2))
  const local=(lum(k-7)+lum(k+7)+lum(k-W*7)+lum(k+W*7))*.25
  // Split surface slope from larger features already built into the mesh.
  const slope=(dx,dy)=>(offset(a-dx,b-dy)-offset(a+dx,b+dy))*.5
      -(offset(a-6*dx,b-6*dy)-offset(a+6*dx,b+6*dy))/12
  const pack=x=>clamp(Math.round(128+x),0,255)
  atlas[o]=pack(306*slope(1,0)+.67*(lum(k-1)-lum(k+1)))
  atlas[o+1]=pack(306*slope(0,1)+.67*(lum(k+W)-lum(k-W)))
  atlas[o+2]=pack(2.6*(lum(k)-local))
  atlas[o+3]=pack(rgb[3*k]-rgb[3*k+1]-28)
 }
}
async function main(){
 const atlas=Buffer.alloc(768*768*4),table=Buffer.alloc(4*161*193*2)
 for(let i=0;i<4;i++)bake(await project(...setups[i]),i,atlas,table)
 for(let [key,bytes] of [['PortraitDetail',atlas],['PortraitDepth',table],['BodyDetail',await bodyMap()]]){
  const file='Unity/Assets/Resources/Desktop/'+key+'.bytes'
  if(process.argv.includes('--check'))require('assert/strict').deepEqual(fs.readFileSync(file),bytes)
  else fs.writeFileSync(file,bytes)
 }
}
main().catch(e=>{console.error(e);process.exitCode=1})
