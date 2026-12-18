'use strict'
const fs=require('node:fs'),assert=require('node:assert/strict')
const desktop='Unity/Assets/Resources/Desktop/'
for(const name of ['GuardTakes','WeaponStudies']){
 const data=fs.readFileSync(desktop+name+'.bytes')
 const report=fs.readFileSync('work/unity/'+name+'.csv','utf8').trim().split(/\r?\n/).slice(1)
 assert.equal(report.length,20)
 assert.equal(data.length,20*33*35*2)
 const seen=new Set(),sources=new Set()
 for(let i=0;i<20;i++){
  const row=report[i].split(',')
  assert.equal(+row[0],i)
  if(name==='GuardTakes'){
   sources.add(row[1])
   assert(+row[2]<+row[3]&&+row[3]<+row[4])
   assert(!fs.readFileSync('work/unity/BakeBodyPerformance.cjs','utf8').includes(row[1]+' '))
  }else {
   assert(+row[1]>=25&&+row[1]<=81)
   assert.match(row[5],/^[a-f0-9]{64}$/)
   sources.add(row[5])
  }
  const section=data.subarray(2310*i,2310*(i+1))
  seen.add(section.toString('base64'))
  const value=(j,k)=>section.readInt16LE((35*j+k)*2)
  for(let k=0;k<35;k++){
   assert.equal(value(0,k),0)
   assert.equal(value(32,k),0)
   for(let j=1;j<32;j++)assert(Math.abs(value(j,k))<=(name==='GuardTakes'?1200:310))
  }
  for(let [a,b] of [[0,9],[9,21],[21,33]]){
   let travel=0
   for(let j=1;j<32;j++)for(let k=a;k<b;k++)travel+=Math.abs(value(j,k)-value(j-1,k))
   assert(travel>10,name+' inactive part '+a+' for '+i)
  }
 }
 assert.equal(sources.size,20)
 assert.equal(seen.size,20)
 console.log(name+' passed for 20 distinct clips, zero endpoints, active trunk, arms and legs')
}
const grid=fs.readFileSync(desktop+'ScanShell.bytes')
assert.equal(grid.length,252244)
assert.equal(grid.subarray(0,4).toString(),'SHL1')
for(let i=0;i<10;i++){
 let valid=0
 for(let j=0;j<12288;j++){
  const r=grid.readUInt16LE(4+2*(12288*i+j))/128
  assert(r<240)
  if(r>12)valid++
 }
 assert(valid>9000,'Incomplete scan patch '+i)
}
for(let i=0;i<180;i++){
 const k=4+245760+i*36
 const q=j=>grid.readFloatLE(k+4*j)
 assert(Math.hypot(q(0)-q(3),q(1)-q(4),q(2)-q(5))>.08)
 assert(q(6)>.8&&q(6)<1.25&&q(7)>0&&q(7)<=1)
 assert.equal(grid[k+32],[0,1,2,3,0,1,2,3,4][i%9])
 assert.equal(Math.abs(grid.readInt8(k+33)),1)
 assert(grid.readUInt16LE(k+34)<66)
}
console.log('10 scan patches and 180 anatomical frames passed')
