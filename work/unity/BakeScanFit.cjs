'use strict'
// Register HSRD-100 scans in millimetres. Preserve the game's UV islands,
// rig, hand sockets and clothing layers when replacing the bind surface.
const fs=require('fs'),path=require('path'),assert=require('assert/strict')
const root=process.argv[2],out='Unity/Assets/Resources/Desktop/'
if(!root)throw Error('Pass the directory of extracted HSRD LOD0 OBJ files')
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
function fit(id){
 const {data,joints,n}=require('../heroes9/'+id+'.json')
 const raw=Buffer.from(data,'base64')
 const coords=new Float32Array(raw.buffer,raw.byteOffset,6*n)
 const vertex=i=>[coords[i*3],coords[i*3+1],coords[i*3+2]]
 const pts=Array.from({length:n},(_,i)=>mul(vertex(i),1000))
 const joint=name=>mul(joints.find(j=>j[0]===name).slice(1),1000)
 const fields=id>=18?female:male
 const shift=pts.map(()=>[0,0,0])
 const joins=pts.map(()=>new Set()),tri=new Uint16Array(raw.buffer,raw.byteOffset+40*n,(raw.length-40*n)/2)
 const weld=new Map(),index=pts.map((p,i)=>{
  const k=p.map(x=>Math.round(x*50)).join(',')
  if(!weld.has(k))weld.set(k,i)
  return weld.get(k)
 })
 for(let j=0;j<tri.length;j++){
  const i=index[tri[j]],k=index[tri[j%3===2?j-2:j+1]]
  if(i!==k){joins[i].add(k);joins[k].add(i)}
 }
 function register(slot,start,end,side,max,min){
  const project=section(start,end,F,side),gridFit=grid(),samples=[]
  const arm=slot<2,leg=slot===2||slot===3,chest=slot===4
  const exposed=arm?bareArm.has(id):leg?[0,6,7,10,11,13,17,19].includes(id):bareChest.has(id)
  for(let i=0;i<n;i++){
   let p=pts[i]
   if(index[i]!==i)continue
   if(arm&&Math.abs(p[1]-start[1])>185||leg&&p[0]*side>0||chest&&Math.abs(p[0])>229)continue
   const {t,u,r,dir}=project(p)
   if(t<0||t>1||r>max||r<min)continue
   const align=dot(dir,vertex(i+n))
   if(align>.28)gridFit.add(t,u,r,align)
   samples.push({i,t,u,r,dir})
  }
  const target=gridFit.finish(9),scan=fields[slot]
  for(let {i,t,u,r,dir} of samples){
   const base=target(t,u),radius=scan(t,u)
   if(!base||!radius)continue
   const fadeEnds=fade(0,chest?.18:.13,t)*fade(1,chest?.80:.86,t)
   const near=fade(min,min+18,r)*fade(max,max-24,r)
   const size=build[id][arm?0:leg?1:2],desired=radius*size
   // Leave the distances between neighbouring shell layers intact.
   // On a visible muscle belly, also refit the surface itself.
   let mask=exposed?fade(chest?42:32,6,Math.abs(r-desired)):0
   if(chest)mask*=fade(.07,.5,dir[2])*fade(155,106,Math.abs(pts[i][0]))
   const shell=lerp(base,r,mask*.58)
   let adjustment=clamp(desired-shell,-14,18)*(.37+.49*mask)
   if(arm&&slot===0)adjustment+=2.8*fade(.05,.42,t)*fade(.94,.52,t)
   if(chest)adjustment+=fade(.16,.8,t)*(id===11||id===3?5:3)
   if(leg&&slot===3)adjustment+=2.1*fade(.13,.65,t)
   shift[i]=add(shift[i],mul(dir,adjustment*near*fadeEnds))
  }
 }
 for(const [sign,side] of [[1,'Left'],[-1,'Right']]){
  const [a,b,c,d,e,f]=['Arm','ForeArm','Hand','UpLeg','Leg','Foot'].map(name=>joint(side+name))
  register(0,a,b,sign,121,16)
  register(1,b,c,sign,100,12)
  register(2,e,d,-sign,148,23)
  register(3,f,e,-sign,116,17)
 }
 register(4,joint('Hips'),joint('Neck'),1,224,63)
 // Relax displacements across the welded graph. Boundary tangents
 // stay tied across UV splits while hard-edge shading remains separate.
 for(let pass=0;pass<3;pass++){
  const old=shift.slice()
  for(const i of weld.values()){
   let sum=old[i],total=1
   for(let j of joins[i]){
    let w=clamp(8/(len(sub(pts[i],pts[j]))+.5),.03,1)
    sum=add(sum,mul(old[j],w));total+=w
   }
   shift[i]=mul(sum,1/total)
  }
 }
 // Bound displacement gradient, including short edges in garment folds.
 for(let pass=0;pass<6;pass++)for(const i of weld.values())for(const j of joins[i]){
  if(j<i)continue
  let gap=sub(shift[i],shift[j]),l=len(gap),h=.39*len(sub(pts[i],pts[j]))
  if(l>h){
   const change=mul(gap,.5*(1-h/l))
   shift[i]=sub(shift[i],change);shift[j]=add(shift[j],change)
  }
 }
 const result=Buffer.alloc(6*n)
 let count=0,peak=0,sq=0
 for(let i=0;i<n;i++){
  const d=shift[index[i]],limit=14/Math.max(14,len(d))
  // Heavy fur and the asymmetric sash move separately from skin.
  // Preserve clearance for the game's simulated cloth at the shoulder.
  const ease=id===3?.54:id===19?.57:1
  const delta=d.map(x=>Math.round(x*limit*ease*8)/8)
  if(!len(delta))continue
  count++;sq+=dot(delta,delta);peak=Math.max(peak,len(delta))
  // Inverse transpose of the local displacement field on the tangent plane.
  const axis=vertex(n+i),q=index[i]
  let dx=[0,0,0],total=0
  for(let j of joins[q]){
   const d=sub(pts[j],pts[q]),l=dot(d,d)
   if(l<.25||Math.abs(dot(axis,d))>.65*Math.sqrt(l))continue
   const w=1/(l+1)
   dx=add(dx,mul(d,-w*dot(axis,sub(mul(shift[j],ease),delta))));total+=w*l
  }
  let adjusted=unit(add(axis,mul(dx,1.82/Math.max(1,total))))
  for(let k=0;k<3;k++){
   result.writeInt8(8*delta[k],6*i+k)
   result.writeInt8(clamp(Math.round((adjusted[k]-axis[k])*192),-127,127),6*i+3+k)
  }
 }
 assert(count>1000&&peak<=14.12,'Check fitted envelope '+id+' '+count+' '+peak)
 console.log(id,n,count,Math.sqrt(sq/count).toFixed(2),peak.toFixed(2))
 return result
}
let head=Buffer.alloc(88);head.write('FIT1')
const data=Array.from({length:20},(_,i)=>fit(i))
let end=head.length
data.forEach((b,i)=>{head.writeUInt32LE(end,4+i*4);end+=b.length})
head.writeUInt32LE(end,84)
const output=Buffer.concat([head,...data]),dest=out+'ScanFit.bytes'
if(process.argv.includes('--check'))assert.deepEqual(fs.readFileSync(dest),output)
else fs.writeFileSync(dest,output)
