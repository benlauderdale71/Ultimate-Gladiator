'use strict'
// Sample the two registered scans in joint coordinates. Store radii in
// 1/128 mm. Each fighter has independent segment axes and garment masks.
const fs=require('fs'),assert=require('assert/strict')
const {rows,cols,male,female,bareArm,bareChest,build}=require('./ScanFields.cjs')(process.argv[2])
const parts=[Buffer.from('SHL1')],file='Unity/Assets/Resources/Desktop/ScanShell.bytes'
for(const fields of [male,female])for(const sample of fields){
 const data=Buffer.alloc(rows*cols*2)
 for(let y=0;y<rows;y++)for(let x=0;x<cols;x++){
  const radius=sample(y/(rows-1),x/cols)
  assert(Number.isFinite(radius)&&radius>=0&&radius<240)
  data.writeUInt16LE(Math.round(radius*128),2*(y*cols+x))
 }
 parts.push(data)
}
for(let id=0;id<20;id++){
 const {joints}=require('../heroes9/'+id+'.json')
 const joint=s=>joints.find(j=>j[0]===s).slice(1)
 function region(slot,a,b,side,bone){
  const block=Buffer.alloc(36),zone=slot<2?0:slot<4?1:2
  const exposed=zone===2?bareChest.has(id):bareArm.has(id)
  const values=[...joint(a),...joint(b),build[id][zone],exposed?1:.20]
  values.forEach((v,i)=>block.writeFloatLE(v,4*i))
  block.writeUInt8(slot,32);block.writeInt8(side,33)
  block.writeUInt16LE(joints.findIndex(j=>j[0]===bone),34)
  parts.push(block)
 }
 for(const [side,s] of [[1,'Left'],[-1,'Right']]){
  region(0,s+'Arm',s+'ForeArm',side,s+'Arm')
  region(1,s+'ForeArm',s+'Hand',side,s+'ForeArm')
  region(2,s+'Leg',s+'UpLeg',-side,s+'UpLeg')
  region(3,s+'Foot',s+'Leg',-side,s+'Leg')
 }
 region(4,'Hips','Neck',1,'Spine2')
}
const packed=Buffer.concat(parts)
if(process.argv.includes('--check'))assert.deepEqual(packed,fs.readFileSync(file))
else fs.writeFileSync(file,packed)
console.log('10 scan surfaces, 180 joint frames, '+packed.length+' bytes')
