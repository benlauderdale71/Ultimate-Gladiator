'use strict'
const fs=require('fs'),path=require('path'),assert=require('assert/strict')
module.exports=function fields(root){
const add=(a,b)=>a.map((v,i)=>v+b[i]),sub=(a,b)=>a.map((v,i)=>v-b[i])
const dot=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2]
const mul=(a,s)=>a.map(v=>v*s),len=a=>Math.sqrt(dot(a,a)),unit=a=>mul(a,1/(len(a)||1))
const cross=([x,y,z],[u,v,w])=>[y*w-z*v,z*u-x*w,x*v-y*u]
const lerp=(a,b,t)=>a+(b-a)*t,clamp=(x,a,b)=>Math.min(b,Math.max(a,x))
function fade(a,b,x){const t=clamp((x-a)/(b-a),0,1);return t*t*(3-2*t)}
const tau=Math.PI*2,rows=96,cols=128
// A local cylindrical map for each bone. Anatomical front and outside
// rotate with each source joint, including the bent elbows of HSR0081.
function section(a,b,front,side){
 const axis=unit(sub(b,a)),l=len(sub(b,a)),x=mul(unit(cross(axis,front)),side)
 const z=mul(cross(x,axis),side)
 return p=>{
  const d=sub(p,a),t=dot(d,axis)/l,h=dot(d,x),k=dot(d,z),r=Math.hypot(h,k)
  return {t,r,u:Math.atan2(k,h)/tau+.5,dir:add(mul(x,h/(r||1)),mul(z,k/(r||1)))}
 }
}
function grid(){
 const values=new Float64Array(rows*cols),mass=values.slice()
 const at=(x,y)=>clamp(y,0,rows-1)*cols+((x+cols)%cols)
 return {
  add(t,u,r,w=1){
   const i=at(Math.round(u*cols),Math.round(t*(rows-1)))
   values[i]+=w*r;mass[i]+=w
  },
  finish(n){
   const copy=values.slice()
   for(let i=0;i<values.length;i++)if(mass[i])values[i]/=mass[i]
   for(let k=0;k<n+22;k++){
    copy.set(values)
    for(let y=0,i=0;y<rows;y++)for(let x=0;x<cols;x++,i++){
     if(k<22&&copy[i])continue
     let total=0,w=0
     for(const j of [i,i,at(x-1,y),at(x+1,y),at(x,y-1),at(x,y+1)]){
      if(copy[j]){total+=copy[j];w++}
     }
     if(w)values[i]=total/w
    }
   }
   return (t,u)=>{
    const y=clamp(t,0,1)*(rows-1),x=u*cols,i=Math.floor(x),j=Math.floor(y)
    return lerp(lerp(values[at(i,j)],values[at(i+1,j)],x-i),
     lerp(values[at(i,j+1)],values[at(i+1,j+1)],x-i),y-j)
   }
  }
 }
}
function scan(file,defs){
 const fields=defs.map(([a,b,f,s,r,scale])=>({project:section(a,b,f,s),r,scale,data:grid()}))
 const buf=fs.readFileSync(path.join(root,file+'_LOD0.obj'))
 let count=0
 for(let i=0,j=0;i<buf.length;i=j+1){
  j=buf.indexOf(10,i);if(j<0)j=buf.length
  if(buf[i]!==118||buf[i+1]!==32){if(count)break;continue}
  const [,x,y,z]=buf.toString('ascii',i,j).split(' ')
  const p=[1000*x,1000*z,1000*y]
  count++
  for(const field of fields){
   let {t,u,r}=field.project(p)
   if(t>=0&&t<=1&&r<field.r&&r>field.r*.22)field.data.add(t,u,r*field.scale)
  }
 }
 assert(count>490000&&count<510000,'Use the one million triangle scan')
 return fields.map(f=>f.data.finish(4))
}
const F=[0,0,1]
// Shoulder to elbow, elbow to wrist, knee to thigh, ankle to knee,
// waist to clavicle. Exclude hats, hands, shoes and loose garments.
const male=scan('HSR0042-Body-045',[
 [[237,1425,-23],[368,1178,-62],F,1,103,.79],
 [[368,1178,-62],[445,931,36],F,1,88,.83],
 [[164,492,-91],[151,796,-20],F,-1,120,.83],
 [[217,110,-94],[164,492,-91],F,-1,92,.82],
 [[44,970,-18],[42,1458,-7],F,1,211,.82]
])
const female=scan('HSR0081-Body-074',[
 [[102,1408,-181],[305,1212,-212],[-.19,0,1],1,75,.99],
 [[305,1212,-212],[122,1042,-223],[-.19,0,1],1,60,1.02],
 [[138,468,80],[40,812,-42],[.43,0,1],-1,108,.97],
 [[213,120,35],[138,468,80],[.43,0,1],-1,88,.97],
 [[-59,990,-99],[-66,1392,-136],[.22,0,1],1,175,.96]
])
// Preserve the character silhouettes. Calibrate to the outer garment
// in each zone, transferring the scan profile rather than its world size.
const build=[
 [1.11,1.08,1.08],[.98,1,.97],[1.04,1.06,1.04],[1.15,1.14,1.12],
 [.92,.99,.92],[1.07,1.07,1.06],[1.05,1.06,1.04],[1.04,1.09,.95],
 [.98,1,.97],[1.01,1,.99],[1.09,1.06,1.04],[1.17,1.14,1.1],
 [1.04,1.09,1],[1.12,1.1,1.1],[.96,1.01,.93],[1,1.01,.99],
 [.91,1,.92],[1.04,1.1,.92],[1.01,1.02,1],[1.16,1.14,1.07]]
const bareArm=new Set([0,6,7,10,11,13,17,19]),bareChest=new Set([7,10,11,17])
return {add,sub,mul,dot,len,unit,cross,lerp,clamp,fade,rows,cols,tau,F,section,grid,male,female,build,bareArm,bareChest}
}
