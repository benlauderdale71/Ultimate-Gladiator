'use strict'
// Frame numbers in the 120 Hz CMU BVH conversion, including its reference pose.
// Each row follows roster order. Check, secondary and weapon entry.
// L indicates a left-side source mirrored onto the active side of the rig.
// Archers and rifle users keep their authored aiming and release tracks.
const fs=require('node:fs'),path=require('node:path')
const windows=[
 ['144_07 2069 L','74_03 199 F','144_17 1426 R'],
 ['144_26 329 R','144_05 802 F','02_08 184 R'],
 ['13_17 624 R','135_04 813 F',null],
 ['144_08 1109 L','74_04 171 F','02_09 296 R'],
 ['79_08 161 R','74_05 161 F',null],
 ['14_01 3782 R','74_06 181 F','135_01 1131 R'],
 ['144_27 194 R','143_24 621 F','76_01 769 L'],
 ['14_02 2792 L','141_14 259 F','144_18 1446 R'],
 ['13_18 937 L','135_05 347 L','144_28 1676 R'],
 ['17_10 237 R','144_06 920 F','144_24 372 R'],
 ['14_03 1734 L','144_25 415 R','86_04 5176 R'],
 ['80_10 181 R','135_09 1317 R','144_03 1755 R'],
 ['15_13 3548 R','56_06 427 L','144_29 378 R'],
 ['02_05 344 R','124_07 480 R','02_07 1474 R'],
 ['111_19 186 R','144_22 1645 L','135_06 2341 R'],
 ['113_13 222 R','86_06 3506 F','135_02 1152 R'],
 ['144_20 386 R','144_12 2411 L','144_11 3116 L'],
 ['144_13 234 L','143_23 316 R',null],
 ['144_14 300 L','144_09 1960 G','144_04 2833 R'],
 ['144_21 265 R','144_10 955 G','135_10 1348 R']
]
const assignments=windows.flat().filter(Boolean).map(v=>v.split(' ')[0])
if(new Set(assignments).size!==57)throw Error('Every melee slot requires a separate source recording')
function bake(read,layout=windows.flat()){
 const out=Array(layout.length).fill(null),sources=new Map()
 layout.forEach((key,index)=>{
  if(!key)return
  const [id,beat,limb]=key.split(' ')
  if(!sources.has(id))sources.set(id,[])
  sources.get(id).push({beat:+beat,index,limb})
 })
 for(const [id,takes] of sources){
  const frames=read(id)
  for(const {beat,index,limb} of takes){
   const left=limb==='L'||limb==='G',kick=limb==='F'||limb==='G'
   const main=left?'Left':'Right',other=left?'Right':'Left'
   const sub=(a,b)=>a.map((x,j)=>x-b[j])
   const at=frames[beat],scale=.49/Math.hypot(...sub(at.Neck1,at.Hips))
   const [x,,z]=sub(at[main+(kick?'Foot':'Hand')],at.Hips)
   const angle=Math.atan2(x,z),s=Math.sin(angle),c=Math.cos(angle)
   const orient=([x,y,z])=>[s*x+c*z,y,(left?-1:1)*(c*x-s*z)].map(v=>v*scale)
   function body(f){
    const relative=(a,b)=>orient(sub(f[a],f[b]))
    const arm=side=>[...relative(side+'Hand','Neck1'),...relative(side+'ForeArm',side+'Arm')]
    const leg=side=>[...relative(side+'Foot','Hips'),...relative(side+'Leg',side+'UpLeg')]
    const center=relative('Hips','Hips')
    center[1]=f.Hips[1]*scale
    const root=orient(f.Hips);center[0]=root[0];center[2]=root[2]
    return [...center,...relative('Neck1','Hips'),...relative('Head','Neck1'),
      ...arm(main),...arm(other),...leg(main),...leg(other),
      relative(main+'Arm',other+'Arm')[0],relative(main+'UpLeg',other+'UpLeg')[0]]
   }
   const radius=kick?65:id.startsWith('02_0')?57:id.startsWith('144_1')?59:44
   if(beat<=radius+4||beat+radius+4>=frames.length)throw Error('Short take '+id)
   const keys=Array.from({length:33},(_,i)=>{
    const frame=Math.round(beat+(i-16)*radius/16)
    let w=0,a=Array(35).fill(0)
    for(let j=-4;j<=4;j++){
     const f=Math.exp(-j*j/9);w+=f
     body(frames[frame+j]).forEach((v,k)=>a[k]+=f*v)
    }
    return a.map(v=>v/w)
   })
   // Subtract root drift and the pose-to-pose chord. The game's moving
   // skeleton supplies absolute position, authored reach and contacts.
   out[index]=keys.flatMap((a,i)=>a.map((v,k)=>Math.round(1000*(v-keys[0][k]*(1-i/32)-keys[32][k]*i/32))))
  }
 }
 return out.flatMap(a=>a||Array(33*35).fill(0))
}

module.exports={windows,bake}
if(require.main!==module)return
const {decode}=require('./BakeCapture.cjs')
const source=process.argv[2]
const values=bake(id=>decode(fs.readFileSync(path.join(source,id.split('_')[0].padStart(3,'0'),id+'.bvh'),'utf8')))
const file='Unity/Assets/Resources/Desktop/BodyPerformance.bytes'
if(values.length!==69300||values.some(n=>!Number.isSafeInteger(n)))throw Error('Invalid capture channels')
const bytes=Buffer.alloc(2*values.length)
values.forEach((n,i)=>bytes.writeInt16LE(n,i*2))
if(process.argv.includes('--check'))require('node:assert/strict').deepEqual(fs.readFileSync(file),bytes)
else fs.writeFileSync(file,bytes)
