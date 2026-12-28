'use strict'
// Analytic probes of the Q18 motion shader. This checks the sample domains
// and measures the approximation. It cannot certify rendered frame quality.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict')
const source=name=>fs.readFileSync(path.join(__dirname,'../../../Unity/Assets/Resources',name),'utf8')
const pass=source('WarriorPass.cginc'),relief=source('Relief.cginc')
for(const expr of ['_MotionSurface>.5 && interior','1.40+2.04*i','i<6;i++','max(.436,1-occ*.256)'])assert(pass.includes(expr),expr)
for(const expr of ['_MotionSurface>.5 && all(min(start,1-start)>.061*abs(slopeWide)+2.5/screenSize)','n<5;n++','n*2+.5','smoothstep(.1,6.1,2*occ)'])assert(relief.includes(expr),expr)
const smooth=(a,b,x)=>{const u=Math.max(0,Math.min(1,(x-a)/(b-a)));return u*u*(3-2*u)}
function ambient(fast,angle,edge,height){
 let x=.801,y=.598,occ=0
 const nx=Math.cos(angle),ny=Math.sin(angle)
 for(let j=0;j<(fast?6:12);j++){
  const dist=fast?1.4+2.04*j:.89+1.02*j
  const u=dist*x,v=dist*y
  assert(Math.hypot(u,v)/197<.062)
  const z=u*nx+v*ny>edge?height:0
  const radius=Math.max(.01,Math.hypot(u,v,z))
  occ+=Math.max(0,(z-.115)/radius-.119)*(1-smooth(7,42,radius))
  ;[x,y]=[-.73737*x-.67549*y,.67549*x-.73737*y]
 }
 return Math.max(.436,1-occ*(fast?.256:.128))
}
function proximity(fast,edge,height,pixel,film=false){
 let occ=0
 for(let n=0;n<(fast?(film?6:5):12);n++){
  const k=fast?2*n+.5:n,range=.003+.0039*k+.00012*k*k
  assert(range>0&&range<.061)
  const gap=range>edge?height:0
  const bias=.002+.95*pixel+.035*range
  occ+=smooth(bias,bias+.005+.13*range,gap)*(1-smooth(.038,.119,gap))*(1-smooth(.025,.061,range))
 }
 return 1-.64*smooth(.1,6.1,occ*(fast?2:1))
}
function check(name,pairs,min){
 let worst=0,mean=0
 for(const [a,b] of pairs){
  assert(a>=min&&a<=1&&b>=min&&b<=1)
  const err=Math.abs(a-b);mean+=err;worst=Math.max(worst,err)
 }
 console.log(name,pairs.length,'mean absolute difference',(mean/pairs.length).toFixed(5),'max',worst.toFixed(5))
}
for(const expr of ['safe && _MotionSurface>.5','b<6;b++','float k=b*2+.5','start+slope*(r/max(.001,expected))'])assert(relief.includes(expr),expr)
const ao=[],shadow=[],perspective=[]
for(let i=0;i<72;i++)for(let e=0;e<48;e++)for(const h of [0,.004,.012,.03,.055,.105,.2]){
 const sample=fast=>ambient(fast,i*Math.PI/36,e*.5-12,h*197)
 const tap=fast=>proximity(fast,e*.0013,h,.00025+.00004*i)
 if(h===0){assert.equal(sample(true),1);assert.equal(tap(true),1)}
 const lens=fast=>proximity(fast,e*.0013,h,.00025+.00004*i,true)
 perspective.push([lens(false),lens(true)])
 ao.push([sample(false),sample(true)]);shadow.push([tap(false),tap(true)])
}
check('Half-plane occluder AO',ao,.436)
check('Orthographic proximity',shadow,.36)
check('Perspective proximity',perspective,.36)
