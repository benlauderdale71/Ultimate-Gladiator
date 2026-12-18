'use strict'
// Extract one defensive weight transfer for each fighter from a separate
// CMU clip. Select balanced intervals with grounded feet, then measure
// displacement in the performer's shoulder frame rather than world axes.
const fs=require('fs'),path=require('path'),assert=require('assert/strict')
const {decode}=require('./BakeCapture.cjs')
const directory=process.argv[2]
const takes=[
 ['76_02',.71,.82],['144_15',.61,.92],['56_04',.56,.9],['135_03',.76,.87],
 ['86_01',.46,.73],['76_03',.62,.82],['76_04',.8,.86],['135_07',.72,.74],
 ['90_05',.54,.82],['144_16',.63,.91],['86_05',.71,.85],['135_11',.78,.72],
 ['86_02',.53,.92],['144_23',.67,.75],['75_16',.74,.8],['56_05',.55,.9],
 ['90_06',.48,.83],['86_08',.52,.91],['90_07',.69,.81],['56_03',.76,.85]]
assert.equal(new Set(takes.map(t=>t[0])).size,20)
const melee=fs.readFileSync(path.join(__dirname,'BakeBodyPerformance.cjs'),'utf8')
const sub=(a,b)=>a.map((v,k)=>v-b[k]),length=a=>Math.hypot(...a)
const result=Buffer.alloc(20*33*35*2)
const summary=[]
for(let id=0;id<20;id++){
 const [key,stance,guard]=takes[id]
 assert(!melee.includes("'"+key+" "))
 const file=path.join(directory,key.split('_')[0].padStart(3,'0'),key+'.bvh')
 const frames=decode(fs.readFileSync(file,'utf8'))
 const scale=.49/length(sub(frames[2].Neck1,frames[2].Hips))
 const h=f=>Math.min(f.LeftFoot[1],f.RightFoot[1])
 const floor=frames.slice(1).reduce((a,f)=>Math.min(a,h(f)),Infinity)
 const radius=Math.min(79,Math.floor((frames.length-15)/2))
 assert(radius>=28,key)
 let best=-Infinity,beat=0
 for(let i=radius+6;i<frames.length-radius-5;i+=3){
  const a=frames[i-radius],b=frames[i],c=frames[i+radius]
  const reach=length(sub(b.LeftFoot,b.RightFoot))*scale
  const height=(b.Hips[1]-h(b))*scale
  const hand=(Math.max(b.LeftHand[1],b.RightHand[1])-b.Hips[1])*scale
  const turn=length(sub(sub(a.LeftArm,a.RightArm),sub(c.LeftArm,c.RightArm)))*scale
  const action=length(sub(sub(b.LeftHand,b.Hips),sub(a.LeftHand,a.Hips)))*scale
  const movement=length(sub(sub(c.Neck1,c.Hips),sub(a.Neck1,a.Hips)))*scale
  const travel=scale*Math.min(length(sub(c.LeftFoot,a.LeftFoot)),length(sub(c.RightFoot,a.RightFoot)))
  const air=scale*Math.max(...[a,b,c].map(f=>h(f)-floor))
  const value=-Math.abs(reach-stance*.72)-1.2*Math.abs(height-guard)-.52*Math.abs(hand-.36)
     -.56*Math.abs(turn-.18)-.44*Math.abs(action-.32)-1.2*Math.abs(movement-.124)-.7*travel-1.8*air
  if(value>best){best=value;beat=i}
 }
 const ref=frames[beat]
 let [x,,z]=sub(ref.RightArm,ref.LeftArm),n=Math.hypot(x,z)
 assert(n>.01)
 x/=n;z/=n
 function channels(f){
  const axes=([a,b,c])=>[scale*(x*c-z*a),scale*b,scale*(x*a+z*c)]
  const rel=(a,b)=>axes(sub(f[a],f[b]))
  const arm=s=>[...rel(s+'Hand','Neck1'),...rel(s+'ForeArm',s+'Arm')]
  const leg=s=>[...rel(s+'Foot','Hips'),...rel(s+'Leg',s+'UpLeg')]
  return [...axes(f.Hips),...rel('Neck1','Hips'),...rel('Head','Neck1'),...arm('Right'),...arm('Left'),
   ...leg('Right'),...leg('Left'),rel('RightArm','LeftArm')[0],rel('RightUpLeg','LeftUpLeg')[0]]
 }
 const poses=Array.from({length:33},(_,k)=>{
  const index=beat+Math.round((k-16)*radius/16)
  let v=Array(35).fill(0)
  for(let j=-4;j<=4;j++)channels(frames[index+j]).forEach((x,i)=>v[i]+=x*(5-Math.abs(j))/25)
  return v
 })
 const row=poses.flatMap((p,k)=>p.map((v,j)=>Math.round(1000*(v-poses[0][j]*(1-k/32)-poses[32][j]*k/32))))
 assert(row.every(Number.isFinite)&&row.some(x=>Math.abs(x)>6))
 row.forEach((v,i)=>result.writeInt16LE(v,2*(id*33*35+i)))
 summary.push([id,key,beat-radius,beat,beat+radius])
 console.log(id,key,beat,Math.max(...row.map(Math.abs)))
}
const out='Unity/Assets/Resources/Desktop/GuardTakes.bytes'
const manifest='work/unity/GuardTakes.csv'
const csv=['fighter,source,first,center,last',...summary.map(row=>row.join(','))].join('\n')+'\n'
if(process.argv.includes('--check')){
 assert(fs.readFileSync(out).equals(result));assert.equal(fs.readFileSync(manifest,'utf8').replace(/\r/g,''),csv)
}else{fs.writeFileSync(out,result);fs.writeFileSync(manifest,csv)}
