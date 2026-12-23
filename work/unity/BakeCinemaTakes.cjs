'use strict'
// CMU Graphics Lab, Bruce Hahne's 120 Hz BVH conversion. See Unity/README.md.
// Supply a local copy of data/ from https://github.com/una-dinosauria/cmu-mocap
const fs=require('fs'),path=require('path'),assert=require('node:assert/strict')
const {decode}=require('./BakeCapture.cjs'),{bake}=require('./BakeBodyPerformance.cjs')
const ids='02_05 02_07 02_08 02_09 13_17 13_18 14_01 14_02 14_03 15_13 17_10 74_03 74_04 74_05 74_06 76_01 76_02 76_03 76_04 79_08 80_10 86_01 86_06 86_08 90_05 90_06 90_07 111_19 113_13 135_01 135_02 135_03 135_04 135_05 135_06 135_07 135_09 135_10 135_11 141_14 143_23 143_24 144_03 144_04 144_05 144_06 144_07 144_08 144_09 144_10 144_11 144_12 144_13 144_14 144_15 144_16 144_17 144_18 144_20 144_21 144_26 144_27 144_28 144_29'.split(' ')
const root='Unity/Assets/Resources/',entries=require('../../'+root+'Bloodlines.json').entries
const rigs=require('../../'+root+'Roster.json').fighters
const minus=(a,b)=>a.map((x,i)=>x-b[i]),len=a=>Math.hypot(...a)
const pool=[],takes=new Map()
for(const id of ids){
 const bv=path.join(process.argv[2],id.split('_')[0].padStart(3,'0'),id+'.bvh')
 const frames=decode(fs.readFileSync(bv,'utf8'))
 takes.set(id,frames)
 const scale=.49/len(minus(frames[2].Neck1,frames[2].Hips))
 const arm=/^02_0[789]$/.test(id),lunge=/^144_1[1278]$/.test(id)
 const guard=/^144_(0[78]|2[67])$|^76_0[234]$|^135_(05|10)$/.test(id)
 const box=/^(13|14|15|17|79|80)_|^14[34]_(13|14|20|21|23)$/.test(id)
 const kick=/^(74|90|86|111|113|141)_|^135_(04|07|11)|^143_24|^144_(05|06|09|10)/.test(id)
 const floor=Math.min(...frames.slice(1).map(f=>Math.min(f.LeftFoot[1],f.RightFoot[1])))
 for(const side of ['Left','Right']){
  const off=side==='Left'?'Right':'Left'
  for(const leg of kick?[true,false]:[false]){
   const tip=side+(leg?'Foot':'Hand'),other=off+'Foot'
   const local=(f)=>minus(f[tip],f.Hips)
   const radius=leg?65:id.startsWith('02_0')?57:id.startsWith('144_1')?59:44
   for(let beat=radius+5;beat<frames.length-radius-5;beat+=3){
    const f=frames[beat],p=local(f),prev=local(frames[beat-radius]),next=local(frames[beat+radius])
    const reach=Math.hypot(p[0],p[2])*scale,height=(f[tip][1]-floor)*scale
    const lift=(f[other][1]-floor)*scale
    const span=scale*len(minus(p,prev)),release=scale*len(minus(p,next))
    const speed=scale*len(minus(local(frames[beat+7]),local(frames[beat-7])))
    const push=reach-scale*(Math.hypot(prev[0],prev[2])+Math.hypot(next[0],next[2]))*.5
    const drop=height-scale*((frames[beat-radius][tip][1]+frames[beat+radius][tip][1])*.5-floor)
    const travel=scale*len(minus(frames[beat-radius].Hips,frames[beat+radius].Hips))
    const torque=scale*len(minus(minus(frames[beat-radius][side+'Arm'],frames[beat-radius].Neck1),minus(f[side+'Arm'],f.Neck1)))
    if(leg?(height<.32||drop<.085||lift>.27):(height<.78||reach<.18||travel>1.2))continue
    if(Math.min(span,release)<.047||span+release<.22)continue
    pool.push({id,beat,leg,limb:side==='Left'?leg?'G':'L':leg?'F':'R',reach,height,span,release,speed,push,drop,travel,torque,arm,lunge,guard,box})
   }
  }
 }
}
let next=20,requests=[]
for(const e of entries){
 const slot=e.label?next++:e.rig,rig=rigs[e.rig],moves=e.strikes||rig.moves
 const power=(e.strength||rig.stats.strength)/100,agility=(e.agility||rig.stats.agility)/100
 for(let n=0;n<4;n++){
  let kind=n===3?'defend':n===1&&['Boot','Kick','Knee'].includes(moves[1])?'leg':n===2&&!e.strikes?([0,6,7,9,16,17,2].includes(e.rig)?'thrust':'cut'):'hand'
  requests.push({slot,n,e,kind,move:moves[n]&&n!==3?moves[n]:'guard',power,agility})
 }
}
const order=['leg','cut','thrust','defend','hand']
const used={},selected=[],manifest=[]
function score(r,c){
 const {kind,agility,power}=r
 const {id,reach,height,span,release,speed,push,drop,travel,torque,arm,lunge,guard,box}=c
 const arc=Math.min(span,release),h=r.move==='Knee'?.68:r.move==='Boot'?.88:1.17
 const common=-Math.abs(speed-.22*agility)-Math.abs(arc-.54*power)*.5-.035*(used[id]?.length||0)
 switch(kind){
  case 'leg':return common+.85*push+.59*drop+.44*reach-.96*Math.abs(height-h)-.47*travel
  case 'cut':return common+1.65*arm+.35*id.startsWith('135')+.66*torque+.44*arc+.49*speed-.88*Math.abs(height-1.32)-.4*travel
  case 'thrust':return common+1.1*lunge+.48*arm+1.16*push+.29*travel+.57*reach-.85*Math.abs(height-1.2)
  case 'defend':return common+1.62*guard+.34*box-.82*Math.abs(height-1.49)-.8*Math.abs(reach-.37)-.31*travel
  default:return common+.86*box+.3*id.startsWith('135')+1.04*push+.56*reach-.77*Math.abs(height-(r.n===0?1.29:1.46))-.49*travel
 }
}
requests.sort((a,b)=>order.indexOf(a.kind)-order.indexOf(b.kind)||(a.e.number*71%115)-(b.e.number*71%115))
for(const r of requests){
 let best,merit=-Infinity
 for(const separation of [84,54,33,21]){
  for(const c of pool){
   if(c.leg!==(r.kind==='leg')||used[c.id]?.some(v=>v.slot===r.slot||Math.abs(v.beat-c.beat)<separation))continue
   const s=score(r,c)
   if(s>merit){merit=s;best=c}
  }
  if(best)break
 }
 assert(best,'Insufficient windows for '+r.kind)
 const {id,beat,limb}=best
 ;(used[id]??=[]).push({beat,slot:r.slot})
 selected[4*r.slot+r.n]=[id,beat,limb].join(' ')
 manifest[4*r.slot+r.n]=[r.slot,r.e.number,r.e.name,'ASDG'[r.n],r.move,r.kind,id,beat,limb].join(',')
}
const values=bake(id=>takes.get(id),selected)
assert.equal(values.length,114*4*33*35)
const bytes=Buffer.alloc(values.length*2)
values.forEach((v,i)=>{assert(Number.isSafeInteger(v));bytes.writeInt16LE(v,2*i)})
assert.equal(new Set(selected.map(x=>x.split(' ').slice(0,2).join(' '))).size,456)
const csv=['slot,number,fighter,action,move,family,source,center120Hz,limb',...manifest].join('\n')+'\n'
const bufferPath=root+'Desktop/CinemaTakes.bytes',mapPath='work/unity/CinemaTakes.csv'
if(process.argv.includes('--check')){
 assert(fs.readFileSync(bufferPath).equals(bytes));assert.equal(fs.readFileSync(mapPath,'utf8').replaceAll('\r',''),csv)
}else{fs.writeFileSync(bufferPath,bytes);fs.writeFileSync(mapPath,csv)}
console.log('Sources',Object.keys(used).length,'Distinct motion windows',selected.length, 'Bytes',bytes.length)
for(const k of order)console.log(k,requests.filter(t=>t.kind===k).length)
