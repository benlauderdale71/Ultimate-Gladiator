'use strict'
// Geometry is authored in millimetres. +Z is the nose, Y starts at eye level.
// The reader reflects Z and reverses triangle winding on import.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict')
const root=path.resolve(__dirname,'../../Unity')
const src=path.resolve(process.argv.slice(2).find(s=>!s.startsWith('--'))||path.join(root,'Logs/Scan17'))
const readFile=f=>fs.readFileSync(path.join(src,f))
const target=path.join(root,'Assets/Resources/Desktop/Hoplite.bytes')
const {sin,cos,abs,exp,pow,sqrt,PI,max,min,hypot}=Math,T=PI*2
const add=(a,b)=>a.map((x,i)=>x+b[i]),sub=(a,b)=>a.map((x,i)=>x-b[i]),mul=(p,k)=>p.map(x=>x*k),unit=p=>mul(p,1/(hypot(...p)||1))
const mix=(a,b,t)=>a+(b-a)*t,blend=(a,b,t)=>add(a,mul(sub(b,a),t)),cross=([a,b,c],[x,y,z])=>[b*z-c*y,c*x-a*z,a*y-b*x]
const sat=x=>min(1,max(0,x)),S=(a,b,x)=>{let t=sat((x-a)/(b-a));return t*t*(3-2*t)},G=x=>exp(-x*x)
let seed=117153
const rnd=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296)
const groups=Array.from({length:5},()=>({p:[],f:[]}))
let g=groups[0]
function vertex(p,u,v,type=0,accent=1,tip=0,ao=1){
 return g.p.push([...p,u,v,type,accent,tip,ao])-1
}
function grid(n,m,fn,flip=false){
 let s=g.p.length
 for(let j=0;j<=m;j++)for(let i=0;i<=n;i++){
  fn(i/n,j/m,i,j)
  if(i*j===0)continue
  let d=s+j*(n+1)+i,c=d-1,b=d-n-1,a=b-1
  if(flip)g.f.push(a,d,b,a,c,d)
  else g.f.push(a,b,d,a,d,c)
 }
}
function sweep(path,r,type,steps,sides=9,hue=1,bend=0){
 let axis
 grid(sides,steps,(u,v,i)=>{
  let d=unit(sub(path(min(1,v+.002)),path(max(0,v-.002))))
  if(i===0){
   if(!axis)axis=abs(d[0])>.88?[0,1,0]:[1,0,0]
   axis=unit(cross(cross(d,axis),d))
  }
  let a=T*u,w=typeof r==='function'?r(v):r
  vertex(add(path(v),add(mul(axis,w*cos(a)),mul(cross(d,axis),w*sin(a)))),u,v,type,hue,bend*v,.71+.29*sat(v*5))
 })
}
function orb(p,r,type,scale=1,n=16,m=12){
 grid(n,m,(u,v)=>{
  let a=u*T,t=PI*(v-.5)
  vertex(add(p,[r[0]*cos(t)*sin(a),r[1]*sin(t),r[2]*cos(t)*cos(a)]),u,v,type,scale)
 })
}
// Adapted from Lee Perry-Smith, Infinite Scan, CC BY 3.0. See Performance-Sources.md.
const raw=readFile('LeePerrySmith.glb'),json=JSON.parse(raw.toString('utf8',20,20+raw.readUInt32LE(12)))
function read(i){
 const a=json.accessors[i],b=json.bufferViews[a.bufferView]
 return new (i?Float32Array:Uint16Array)(raw.buffer,raw.byteOffset+28+raw.readUInt32LE(12)+(b.byteOffset||0)+(a.byteOffset||0),a.count*({VEC2:2,VEC3:3,SCALAR:1})[a.type])
}
let indices=read(0),p=read(1),normal=read(2),uv=read(3)
const points=[]
for(let i=0;i<p.length/3;i++){
 let [x,y,z]=p.slice(3*i,3*i+3)
 // Centre the brow, lower the brow ridge and square up the chin.
 let f=S(.8,1.75,z)
 x=(x+.083*S(0,1.1,z))*(46+4.5*G((y-.11)/.69)*f)
 z=z*46+f*(1.6*G((y-1.86)/.19)-1.6*G((y-.35)/.4))
 y=(y-1.586)*46.6-f*4.3*G((y-1.91)/.20)*G((abs(x)-19)/22)
 points.push([x,y,z,uv[2*i],uv[2*i+1],...normal.slice(3*i,3*i+3)])
}
let faces=[]
for(let i=0;i<indices.length;i+=3){
 const t=[...indices.slice(i,i+3)]
 if(t.every(k=>points[k][1]<-125)||t.every(k=>points[k][1]>63))continue
 faces.push(t)
}
// Project edge midpoints onto both endpoint tangent planes to round the
// jaw and the orbits. Keep UV islands separate.
for(let pass=0;pass<2;pass++){
 const mid=new Map(),out=[]
 function split(i,j){
  const id=min(i,j)*1000000+max(i,j)
  if(mid.has(id))return mid.get(id)
  let a=points[i],b=points[j],c=blend(a,b,.5),N=unit(c.slice(5))
  for(const v of [a,b]){
   let h=0
   for(let k=0;k<3;k++)h+=(v[k]-c[k])*v[5+k]
   for(let k=0;k<3;k++)c[k]+=.27*h*v[5+k]
  }
  const k=points.push([...c.slice(0,5),...N])-1;mid.set(id,k);return k
 }
 for(const [a,b,c] of faces){
  const d=split(a,b),e=split(b,c),f=split(c,a)
  out.push([a,d,f],[d,b,e],[f,e,c],[d,e,f])
 }
 faces=out
}
const remap=new Map()
function headIndex(k){
 if(remap.has(k))return remap.get(k)
 let [x,y,z,u,v]=points[k]
 // Fit the eyelids over the cornea and taper the cut edge of the neck.
 const dx=abs(x)-30,dy=y-.025*dx
 if(z>48&&abs(dx)<22&&abs(dy)<22){
  const dome=75.3+sqrt(max(.01,16.65**2-dx*dx-y*y))
  const rim=S(21,16.5,hypot(dx,y))*S(49,59,z)
  z=mix(z,max(dome+.88,z),rim)
 }
 const taper=1-.39*S(-85,-121,y)
 const id=vertex([x*taper,y,z*taper],u,v);remap.set(k,id);return id
}
for(const tri of faces)g.f.push(...tri.map(headIndex))
g=groups[1]
for(const sign of [-1,1])orb([sign*30,0,75.3],[15.6,15.6,15.6],0,1,68,42)
// A narrow return from the tear film up to the skin. The lid rim,
// lash roots and outer fold follow the same blink in the vertex shader.
for(const sign of [-1,1]){
 function lid(t,v,top){
  const q=2*t-1,x=13.2*q,a=pow(sat(1-q*q),.72)
  const y=.115*x+a*(top?2.71+.79*q:-2.93)
  const h=y+(top?1:-1)*(.12+.94*a+.18*G((q+.61)/.22))*(v-.31)
  const z=75.3+sqrt(max(.01,16.65**2-x*x-h*h))+.88
  return [sign*(30+x),h,z-.73+1.52*sin(v*PI)*(.41+.59*a)]
 }
 for(const top of [false,true]){
  grid(84,9,(u,v)=>vertex(lid(u,v,top),u,v,top?1:2),top?sign===-1:sign===1)
 }
 for(let j=1;j<62;j++){
  const t=.06+.914*(j+.31*sin(31*j))/62
  const a=lid(t,.51,true),len=(1.83+.57*sin(87.71*j))*(.3+.8*sin(PI*t))
  sweep(v=>add(a,[sign*len*.43*v,len*(.56*v*v-.19*v),len*v]),v=>.089*(1-.94*v),3,4,4)
 }
}
g=groups[2]
// Forged crown, cheek flanges and nasal guard. The raised border follows
// the opening in three dimensions, including the turn at the temples.
function helmet(a,h,offset=0){
 const x=sin(a),z=cos(a),f=max(z,0),s=abs(x)
 let ridge=3.6*G((h-.116)/.026)+1.6*G((h-.058)/.016)+2.4*G(s/.042)
 let lip=8+10*G((s-.51)/.31)-4.1*G(s/.22)
 let r=cos(h*1.566),lift=sin(h*1.566)
 let y=mix(mix(9,lip,S(0,.35,z)),125,lift)+2.6*s*s
 return [(88*r+offset+ridge)*x,y,(108*r+offset+ridge+4*f)*z+1]
}
grid(144,52,(u,v)=>vertex(helmet(T*u,v),u,v,0,.85+.12*v,0,.89+.11*v))
for(const t of [0,.056,.115])sweep(u=>helmet(T*u,t,1),t===0?2:1.15,1,152)
function cheek(a,t,offset=0){
 let s=abs(sin(a)),f=cos(a)
 let upper=mix(-13-9*G((s-.45)/.31),30,S(.56,.81,s)+(1-S(.56,.81,s))*S(.3,-.05,f))
 let lower=-101+36*S(.18,1,s)-6*S(.3,-.8,f)-6*G((s-.25)/.16)
 let y=mix(lower,upper,t)
 let width=84+5*t+4*S(.25,-.7,f)+5*S(-47,-96,y)
 let radius=113-4*t+4*S(.24,-.7,f)
 let repousse=4.2*G((s-.48)/.18)*sin(t*PI)+1.7*G((t-.065)/.03)+1.4*G((t-.925)/.025)
 // Cold-formed flutes run parallel to the cheek and taper at the eye.
 let arch=s+.16*t
 repousse+=sin(t*PI)*(2.4*G((arch-.633)/.048)-1.77*G((arch-.712)/.08)+1.6*G((arch-.791)/.046))
 repousse-=2.15*G((t-.51)/.134)*G((a-1.08)/.131)
 return [sin(a)*(width+repousse+offset),y,f*(radius+repousse+offset)-2+7*S(.7,.94,t)]
}
let start=t=>.342-.218*t+.029*sin(PI*t)
grid(260,57,(u,v)=>vertex(cheek(mix(start(v),T-start(v),u),v),u,v,2,.91,0,.87+.13*v))
for(const side of [-1,1]){
 for(let k of [0,1])sweep(u=>cheek(side*mix(start(k),PI,u),k,.6),1.95,1,100)
 sweep(t=>cheek(side*start(t),t,0),2.3,1,42)
 sweep(t=>cheek(side*(start(t)+.064),t,1.1),.93,1,42)
 for(let i=0;i<4;i++)orb(cheek(side*(1.13+.55*i),.77,1.5),[2.8,2.8,2.8],1)
}
function nose(u,v){
 let x=(2*u-1)*(7.3+5*pow(v,4)+1.8*pow(1-v,7))
 return [x,-51+76*v+3*(2*u-1)**2,128-16*v+.2*cos(4*v)-.42*abs(x)+1.1*G(x/1.8)]
}
grid(18,36,(u,v)=>vertex(nose(u,v),u,v,3))
for(const i of [0,1])sweep(v=>nose(i,v),1.6,1,36)
sweep(u=>nose(u,0),1.6,1,20)
function rail(t,high,x=0){
 const a=mix(-.97,1.27,t)
 return [x,(112+high)*cos(a)+14,(-110-high)*sin(a)]
}
for(const side of [-1,1]){
 grid(74,10,(u,v)=>vertex(rail(u,-7+23*v,side*(12+1.8*sin(v*PI))),u,v,3),side<0)
 for(let i=0;i<12;i++)orb(rail((i+.5)/12,6,side*13.1),[2,2,2],1)
 sweep(t=>rail(t,16,side*12),2.2,1,72)
}
grid(72,10,(u,v)=>vertex(rail(u,15,mix(-12,12,v)),u,v,4,.63),true)

// Plant tapered facial fibres on triangle samples from the fitted face.
// A shared curl per patch breaks up the silhouette into locks.
g=groups[3]
const roots=groups[0].p
let whiskers=0
for(const [i,j,k] of faces){
 const [a,b,c]=[i,j,k].map(key=>roots[remap.get(key)])
 let [x,y,z]=a
 const w=abs(x)
 if(z<35||w>66||y>16||y< -109||z<67&&w<45)continue

 let moustache=y<-35-.095*w&&y>-49&&w<18&&z>82
 let brow=y>4.7+.128*(w-26)&&y<11+.113*(w-26)&&w>13&&w<47&&z>68
 let beard=y<-62+1.9*sin(1.7*x)+45*(w/64)**1.7&&z>26+24*S(39,16,w)&&!(w<29&&y>-62+5*G((w-12)/6)&&y<-49)&&!(z>68&&w>18&&y>-100)
 if(!moustache&&!beard&&!brow)continue
 let area=hypot(...cross(sub(b.slice(0,3),a),sub(c.slice(0,3),a)))*.5
 let chance=area*(brow?1.09:moustache?2.39:.91)
 for(let r=rnd();r<chance;r++){
  let root=blend(blend(a,b,rnd()),c,rnd()*.5).slice(0,3)
  const sign=x<0?-1:1
  let len=brow?2+rnd()*4:moustache?5+7*rnd():7+S(-20,-95,y)*(15+20*rnd())
  let curl=rnd()*T,lock=sin(.29*x+.19*y),tone=.48+rnd()*.67+(rnd()>.94?.65:0)
  function curve(t){
   let sweep=sign*(brow?.82:moustache?.47:-.12)*len*t
   let frizz=(sin(t*6+curl)-sin(curl))+lock*1.7*sin(t*4)
   return add(root,[sweep+frizz,(brow?.17:-.92)*len*t+1.4*sin(t*PI),-1+(brow?3:5)*sin(t*2.2)+(moustache?2:6)*t+1.3*sin(curl+6*t)*t])
  }
  sweep(curve,t=>(brow?.119:moustache?.193:.252)*(1-.95*t),brow?1:0,6,3,tone,brow?0:.21)
  whiskers++
 }
}
g=groups[4]
for(let i=0;i<2670;i++){
 let k=rnd(),x=mix(-11,11,rnd()),noise=T*rnd()
 let length=64+17*sin(k*3.1)+11*rnd()+3*sin(130*k)+28*pow(k,8)

 function bristle(t){
  let p=rail(k+.046*t*t,11+length*t,x*(1+.56*t)+t*(sin(k*43)*2.4+sin(6*t+noise)*1.3))
  p[1]-=t*t*k**4*17
  p[2]-=t*t*(15+55*k**5)
  return p
 }
 const tone=.53+.53*rnd()+.21*sin(k*125)+.085*sin(k*391)
 sweep(bristle,t=>1.17*(1-.94*t*t*t),2,5,3,tone,1)
}
// Interleaved vertex data with one draw per surface.
const buffers=[Buffer.from('HOP1')]
for(const group of groups){
 const {p,f}=group
 console.log(p.length,'vertices',f.length/3,'triangles')
 assert(p.length>0&&f.every(i=>i>=0&&i<p.length))
 const b=Buffer.alloc(8+p.length*24+f.length*4)
 b.writeUInt32LE(p.length);b.writeUInt32LE(f.length,4)
 let offset=8
 for(const v of p){
  assert(v.every(Number.isFinite))
  for(let j=0;j<5;j++)b.writeFloatLE(v[j]*(j<3?.001:1),offset+4*j)
  for(let j=5;j<9;j++)b[offset+15+j]=Math.round(min(255,max(0,v[j]*(j===5?1:j===6?120:255))))
  offset+=24
 }
 for(const index of f){b.writeUInt32LE(index,offset);offset+=4}
 buffers.push(b)
}
for(const file of ['lambertian.jpg','Infinite-Level_02_Tangent_SmoothUV.jpg']){
 const b=readFile(file),size=Buffer.alloc(4)
 size.writeUInt32LE(b.length);buffers.push(size,b)
}
const data=Buffer.concat(buffers)
if(process.argv.includes('--check'))assert(fs.readFileSync(target).equals(data))
else fs.writeFileSync(target,data)
console.log('Facial fibres',whiskers,'bytes',data.length)
