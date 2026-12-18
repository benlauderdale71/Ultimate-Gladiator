'use strict'
const fs=require('node:fs'),assert=require('node:assert/strict')
const path='Unity/Assets/Resources/Desktop/'
const body=fs.readFileSync(path+'BodyPerformance.bytes')
const seen=new Set()
const channels=35,stride=channels*2,span=stride*33
assert.equal(body.length,60*span)
for(let n=0;n<60;n++){
 const track=body.subarray(n*span,(n+1)*span)
 if(n%3===2&&[2,4,17].includes(Math.floor(n/3))){
  assert.ok(track.every(byte=>byte===0),'Authored aim must be preserved')
  continue
 }
 const hash=require('node:crypto').createHash('sha256').update(track).digest('hex')
 assert.ok(!seen.has(hash),'Reused motion '+n)
 seen.add(hash)
 for(let k=0;k<channels;k++){
  assert.equal(track.readInt16LE(k*2),0)
  assert.equal(track.readInt16LE(span-stride+k*2),0)
 }
 // Each landmark group must have actual movement. Ignore the two
 // endpoint keys that intentionally contribute no residual.
 for(let k=0;k<channels;k+=3){
  let max=0
  for(let j=1;j<32;j++)for(let c=k;c<Math.min(k+3,channels);c++)
   max=Math.max(max,Math.abs(track.readInt16LE(j*stride+2*c)))
  assert.ok(max>0&&max<3000,'Movement bounds '+n+' channel '+k)
 }
}
assert.equal(seen.size,57)
const depth=fs.readFileSync(path+'FacialDepth.bytes')
const relief=fs.readFileSync(path+'FacialRelief.bytes')
assert.equal(depth.length,161*193*2)
assert.equal(relief.length,384*384*4)
const z=(x,y)=>depth.readInt16LE(2*((y+120)*161+80+x))*.01
assert.ok(Math.abs(z(-32,0)-z(32,0))<3)
assert.ok(z(0,-33)>z(0,10)+12)
assert.ok(z(0,-33)>z(0,-60)+10)
for(const file of ['FacialRelief','FacialDepth','BodyPerformance']){
 const bytes=fs.readFileSync(path+file+'.bytes')
 console.log(file,require('node:crypto').createHash('sha256').update(bytes).digest('hex'))
}
console.log('57 distinct performances, 3 preserved aiming slots, zero displacement at both ends and aligned facial depth.')
