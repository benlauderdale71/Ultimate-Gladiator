'use strict'
// The grip is sculpted in millimetres around a vertical handle. +Y is
// the index end. The two hands share the same topology, mirrored at bind.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert')
const dest=path.resolve(__dirname,'legacy/Grasp.bytes')
const scale=.91,nx=142,ny=152,nz=214,plane=nx*ny,origin=[-67,-69,-132]
let field=new Float32Array(plane*nz).fill(80)
const clamp=(v,a=0,b=1)=>Math.max(a,Math.min(b,v))
const sq=t=>t*t,bell=t=>Math.exp(-t*t)
function union(i,d,k){
 const diff=field[i]-d,soft=Math.max(0,k-Math.abs(diff))
 field[i]=Math.min(field[i],d)-soft*soft/(4*k)
}
function sweep(a,b,r,s,blend,aspect=[1,1,1]){
 const [mx,my,mz]=aspect
 const dx=(b[0]-a[0])/mx,dy=(b[1]-a[1])/my,dz=(b[2]-a[2])/mz
 const l=1/Math.max(.00001,dx*dx+dy*dy+dz*dz)
 const lo=[],hi=[]
 for(let j=0;j<3;j++){
  const m=(Math.max(r,s)+blend+3)*aspect[j]
  lo.push(Math.max(0,Math.floor((Math.min(a[j],b[j])-m-origin[j])/scale)))
  hi.push(Math.min([nx,ny,nz][j]-1,Math.ceil((Math.max(a[j],b[j])+m-origin[j])/scale)))
 }
 for(let k=lo[2];k<=hi[2];k++)for(let j=lo[1];j<=hi[1];j++){
  const y=(origin[1]+j*scale-a[1])/my,z=(origin[2]+k*scale-a[2])/mz
  let p=k*plane+j*nx+lo[0]
  for(let i=lo[0];i<=hi[0];i++,p++){
   const x=(origin[0]+i*scale-a[0])/mx,t=clamp((x*dx+y*dy+z*dz)*l)
   union(p,Math.sqrt(sq(x-t*dx)+sq(y-t*dy)+sq(z-t*dz))-r-(s-r)*t,blend)
  }
 }
}
function oval(x,y,z,rx,ry,rz,k){sweep([x,y,z],[x,y,z],rx,rx,k,[1,ry/rx,rz/rx])}
function chain(pts,k,aspect){for(let i=1;i<pts.length;i++)sweep(pts[i-1],pts[i],pts[i-1][3],pts[i][3],k,aspect)}
// Carpal tunnel, styloid processes, heel of palm and thenar eminence.
sweep([-1,0,-100],[2,0,-60],26,23,5,[1,1.26,.63])
oval(2,-24,-73,17,9,11,6)
oval(1,23,-70,16,12,16,5)
oval(10,-3,-43,23,38,29,8)
oval(11,-24,-37,19,17,24,9)
oval(-7,17,-40,21,25,21,8)
oval(23,1,-17,14,40,28,6)
// Individual metacarpals continue into the proximal and middle phalanges.
// The shorter outer digits turn earlier. Each pad bears on the leather.
const ys=[32.1,10.3,-10.4,-29.5],rs=[10.95,10.83,10.12,9.22]
const tips=[],pads=new Float32Array(field.length).fill(80)
for(let f=0;f<4;f++){
 const y=ys[f],r=rs[f],h=f<2?1:0
 const tip=[-28+.7*f,y-1+.72*f,-8+f*2.6];tips.push(tip)
 const kn=[28.6+.8*h,y,4.1-f*f*.97]
 chain([[17,y*.68,-53,11.7],[26.5,y*.94,-21,12],kn.concat(r+1.3)],4.2)
 oval(kn[0]+4,y,kn[2],9.3,9.85,9.9,2.1)
 const end=27-1.16*f
 const hand=field;field=pads
 chain([kn.concat(r+.37),[23.5,y+.15,17.2-f,r*.96],[12.7,y+.45,end,r*1.04],
        [-2,y-.3,28.3-f*.91,r*.89],[-15,y-.15,23.1-f*.88,r*.94],
        [-24.2,y,14.3-f*.8,r*.88],tip.concat(r*.84)],.88,[1,.921,1])
 field=hand
 // Fan of extensor tendons across the back of the hand.
 chain([[23.5,y*.64,-64,2.1],[32,y*.84,-34,2.75],[37.2,y,-9,2.4],[38.1,y,kn[2],2.4]],3.2)
}
chain([[0,25,-43,15],[-18,32,-34,14],[-32,35,-25,12.7],[-41,32,-11,12.4],
       [-46,24,2,11.8],[-44.5,13,12,11.5],[-40.7,5,17.5,10.5]],3.6)
// Faint raised veins branch across the back of the palm.
chain([[26,-8,-82,1.25],[31,-5,-46,1.48],[35,5,-31,1.35],[37,8,-18,1.06]],2.25)
chain([[35,5,-31,1.14],[36.4,-6,-21,1.18],[37.8,-10,-12,1]],2.1)
function traits(x,y,z,digit){
 let relief=0,fold=0,red=0,nail=0
 if(x>9&&z>-9){
  for(let j=0;j<4;j++){
   const width=rs[j],t=(y-ys[j])/width
   if(Math.abs(t)>1.3)continue
   const m=Math.atan2(z,x),bend=m-1.138+.032*j+.083*t*t+.032*t
   const k=(bell(bend/.034)+.55*bell((bend+.09)/.028)+.47*bell((bend-.105)/.029))*bell(t/.7)
   const u=(z-3+j*j-.8*t*t-.6*t)
   const kn=bell((x-39)/8)*bell(t/.87)
   fold+=k+kn*(.6*bell(u/.86)+.45*bell((u+2.65)/.7))
   red+=bell(bend/.34)*bell(t/.96)+bell(u/8)*kn
  }
 }
 if(z>12&&x<2&&digit){
  const u=(x+14+.6*Math.sin(y*.44))
  fold+=.73*bell(u/.86)+.38*bell((u-2.45)/.66)
 }
 if(x< -24&&digit){
  for(let i=0;i<4;i++){
   const [a,b,c]=tips[i]
   const r=Math.pow((y-b)/5.85,4)+Math.pow((z-c-1.9)/6.48,4)
   if(r<3&&x<a-5){nail=Math.max(nail,clamp((1-r)*5));fold+=.69*bell((r-1)/.34)}
  }
 }
 if(x< -24&&!digit){
  const a=(y-12)*.75-(z-12)*.66,b=(y-12)*.66+(z-12)*.75
  const r=Math.pow(a/8.6,4)+Math.pow(b/7.47,4)
  if(x< -48&&r<4){nail=Math.max(nail,clamp((1-r)*5));fold+=.67*bell((r-1)/.4)}
  if(x<-39)fold+=.67*bell((y-25-.29*z)/1.04)+.35*bell((y-28-.27*z)/.76)
 }
 if(z< -47&&z> -74)fold+=.64*bell((z+65-2.45*Math.sin(.11*y))/.98)*clamp(-x/19)
 relief=.72*fold-.68*nail
 return [relief,clamp(red),clamp(fold),nail]
}
// The finger pads touch the thumb but must not weld onto it. Inside the
// shaft bore we have enough air to join two distance fields seamlessly
// back into one sheet around the knuckles.
const palm=field,split=Math.ceil((7-origin[0])/scale)
for(let k=0;k<nz;k++)for(let j=0;j<ny;j++)for(let i=0;i<nx;i++){
 const index=k*plane+j*nx+i
 if(Math.min(field[index],pads[index])>4)continue
 const x=origin[0]+scale*i,y=origin[1]+scale*j,z=origin[2]+scale*k
 const bore=17.88-Math.sqrt(x*x+z*z)
 if(i>=split)union(index,pads[index],1.9)
 if(field[index]>-3&&field[index]<3)field[index]+=traits(x,y,z,i>=split&&z>0)[0]
 field[index]=Math.max(field[index],bore)
 if(i<split){
  if(pads[index]>-3&&pads[index]<3)pads[index]+=traits(x,y,z,true)[0]
  pads[index]=Math.max(pads[index],bore)
 }else pads[index]=field[index]
}
// Surface nets. A single welded topological vertex in each cut cell
// keeps the web spaces and contact bore continuous under articulation.
const offsets=[0,1,nx,nx+1,plane,plane+1,plane+nx,plane+nx+1]
const step=[1,nx,plane],index=new Int32Array(field.length).fill(-1)
const points=[],indices=[],parts=[]
for(const pass of [0,1,2]){
field=pass===1?pads:palm
for(let z=1;z<nz-1;z++)for(let y=1;y<ny-1;y++)for(let x=1;x<nx-1;x++){
 if(pass<2?x>=split:x<split)continue
 const positive=origin[2]+scale*(z+.5)>0
 if(pass<2&&x===split-1&&positive!==(pass===1))continue
 const at=z*plane+y*nx+x
 let mask=0
 for(let i=0;i<8;i++)if(field[at+offsets[i]]<0)mask|=1<<i
 if(!mask||mask===255)continue
 const v=[0,0,0];let hits=0
 for(let i=0;i<8;i++)for(let j=0;j<3;j++){
  if(i&(1<<j))continue
  const f=field[at+offsets[i]],g=field[at+offsets[i]+step[j]]
  if((f<0)===(g<0))continue
  v[0]+=i&1;v[1]+=(i>>1)&1;v[2]+=(i>>2)&1
  v[j]+=f/(f-g);hits++
 }
 const p=v.map((val,j)=>origin[j]+scale*([x,y,z][j]+val/hits))
 const a=index[at]=points.length;points.push(p);parts.push(pass===1||pass===2&&positive)
 for(let i=0;i<3;i++){
  if((field[at]<0)===(field[at+step[i]]<0))continue
  const u=step[(i+1)%3],w=step[(i+2)%3]
  const b=index[at-u],c=index[at-u-w],d=index[at-w]
  assert(Math.min(b,c,d)>=0)
  if(field[at]<0)indices.push(a,b,c,a,c,d)
  else indices.push(a,d,c,a,c,b)
 }
}
}
const neighbors=points.map(()=>new Set())
for(let j=0;j<indices.length;j+=3)for(let i=0;i<3;i++){
 const a=indices[j+i],b=indices[j+(i+1)%3];neighbors[a].add(b);neighbors[b].add(a)
}
for(const gain of [.51,.4,-.31,.38]){
 const smoothed=points.map((p,i)=>{
  const avg=[0,0,0]
  for(const a of neighbors[i])for(let j=0;j<3;j++)avg[j]+=points[a][j]
  return p.map((v,j)=>v+gain*(avg[j]/neighbors[i].size-v))
 })
 for(let i=0;i<points.length;i++)points[i]=smoothed[i]
}
// Open the hand by extending the three phalanges in sequence around
// their own hinge axes. Ring and little fingers retain more flexion.
function released(p,digit){
 let [x,y,z]=p
 if(!digit){
  const abduction=clamp((-x-10)/30)*clamp((y+15)/23)*clamp((z+48)/33)
  return [x-6*abduction,y+20*abduction,z-2*abduction]
 }
 let phi=Math.atan2(z,x)
 if(x<0&&phi<0)phi+=Math.PI*2
 // Unroll the contact arc about each digit's own radius. Transport
 // the thickness with the arc to avoid pinching the inside of a joint.
 const n=y>21?0:y>0?1:y>-20?2:3
 const flex=[.189,.211,.255,.31][n],radius=[28.1,27.8,27.1,26.1][n]
 const r=Math.hypot(x,z),pad=r-radius
 const start=.32,theta=Math.max(0,phi-start),curve=start+flex*theta
 const arc=radius/flex
 if(theta>0){
  const offset=arc+pad
  x=(radius-arc)*Math.cos(start)+offset*Math.cos(curve)
  z=(radius-arc)*Math.sin(start)+offset*Math.sin(curve)
  y+=[7.1,1.8,-3.6,-11.6][n]*Math.pow(clamp((theta-.53)/2.66),1.4)
 }
 return [x,y,z]
}
const output=Buffer.alloc(12+28*points.length+4*indices.length)
output.write('GRP2');output.writeUInt32LE(points.length,4);output.writeUInt32LE(indices.length,8)
let off=12
for(const [i,p] of points.entries()){
 const [,red,crease,nail]=traits(...p,parts[i])
 for(const x of p){output.writeFloatLE(x*.001,off);off+=4}
 for(const x of released(p,parts[i])){output.writeFloatLE(x*.001,off);off+=4}
 const depth=clamp((25-Math.hypot(p[0],p[2]))/7)
 for(const val of [red,crease,nail,depth])output[off++]=Math.round(val*255)
}
for(const i of indices){output.writeUInt32LE(i,off);off+=4}
if(process.argv.includes('--check')){
 assert(fs.readFileSync(dest).equals(output),'Outdated hand mesh')
 const visited=new Set([0])
 for(const v of visited)for(const k of neighbors[v])visited.add(k)
 assert.equal(visited.size,points.length,'Detached patch on a finger or wrist')
 const extended=points.map((p,i)=>released(p,parts[i]))
 for(const pose of [points,extended]){
  for(const [i,p] of pose.entries()){
   assert(p.every(Number.isFinite),'Nonfinite vertex')
   for(const j of neighbors[i]){
    const q=pose[j]
    assert(sq(p[0]-q[0])+sq(p[1]-q[1])+sq(p[2]-q[2])<9,'Stretch or tear in a knuckle')
   }
  }
 }
 for(const p of points)assert(Math.hypot(p[0],p[2])>17.35,'Shaft intersects grip')
 for(const y of ys){
  const pad=extended.filter(([x,v,z])=>Math.abs(v-y)<5&&z>40)
  assert(pad.length>10,'Finger failed to uncurl')
 }
 console.log('Verified both hand shapes, connectivity, pad travel and grip bore.')
}
else fs.writeFileSync(dest,output)
console.log(points.length,'vertices',indices.length/3,'triangles',output.length,'bytes')
