'use strict'
const fs=require('node:fs'),assert=require('node:assert/strict')
const read=k=>fs.readFileSync('Unity/Assets/Resources/'+k+'.bytes')
const body=read('Desktop/ScanFit'),face=read('Desktop/PortraitDepth')
assert.equal(body.toString('ascii',0,4),'FIT1')
let total=0
for(let id=0;id<20;id++){
 const source=read('Models/'+id),n=source.readInt32LE(4)
 const start=body.readUInt32LE(4+id*4),end=body.readUInt32LE(8+id*4)
 assert.equal(end-start,n*6)
 const point=i=>source.readFloatLE(16+i*4)
 const seams=new Map(),parts=[0,0,0,0,0]
 for(let i=0;i<n;i++){
  const offset=start+i*6,v=[0,1,2].map(k=>point(i*3+k))
  const key=v.map(x=>Math.round(x*50000)).join(',')
  const diff=body.readUIntLE(offset,3)
  if(seams.has(key))assert.equal(diff,seams.get(key),'Torn UV seam '+id+' '+i)
  seams.set(key,diff)
  if(!diff)continue
  const d=[0,1,2].map(k=>body.readInt8(offset+k)/8)
  assert(Math.hypot(...d)<=14.12)
  const normal=[0,1,2].map(k=>point(3*n+3*i+k)+body.readInt8(offset+3+k)/192)
  assert(Math.hypot(...normal)>.55&&Math.hypot(...normal)<1.45)
  const [x,y]=v
  assert(y>.06&&y<1.62,'Collar and toes must stay clear')
  parts[y<.81?(x<0?0:1):Math.abs(x)>.245?(x<0?2:3):4]++
  total++
 }
 assert(parts.every(v=>v>40),'Missing body region '+id+' '+parts)
}
assert.equal(body.readUInt32LE(84),body.length)
assert.equal(face.length,4*161*193*2)
for(let slot=0;slot<4;slot++){
 const z=(x,y)=>face.readInt16LE(2*(slot*161*193+(y+120)*161+x+80))*.01
 assert.equal(z(-32,0),0)
 assert.equal(z(32,0),0)
 assert(z(0,-33)>z(0,10)+9)
}
assert.equal(read('Desktop/PortraitDetail').length,768*768*4)
assert.equal(read('Desktop/BodyDetail').length,512*512*4)
console.log('20 body fits, '+total+' repositioned vertices, matched UV seams and four registered facial profiles.')
