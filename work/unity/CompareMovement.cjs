'use strict'
// Run against two completed VerifyPlayer logs from the same 60 Hz attack
// sequence. Equal-weight fighters, regardless of the length of each sequence.
const fs=require('node:fs')
const assert=require('node:assert/strict')
const roster=require('../../Unity/Assets/Resources/Roster.json').fighters
function read(file){
 const log=fs.readFileSync(file,'utf8').split('GLADIATORS_VERIFY_START').pop()
 assert.ok(log.includes('GLADIATORS_VERIFY_COMPLETE errors=0'),'Incomplete run in '+file)
 const rows=new Map()
 for(const [,id,head,slide,path,planted] of log.matchAll(/^MOTION (\d+) headDelta=([.\d]+) slide=([.\d]+) travel=([.\d]+) planted=(\d+)/gm)){
  assert(!rows.has(+id),'Repeated fighter '+id)
  rows.set(+id,{head:+head,slide:+slide,path:+path,planted:+planted})
 }
 // Older baselines measure only head and foot motion.
 for(const [,id,source,delta,peak] of log.matchAll(/^GRIP (\d+) source=([.\d]+) delta=([.\d]+) peak=([.\d]+)/gm)){
  const row=rows.get(+id)
  assert(row&&!row.grip&&+source>0&&+delta>0&&+peak>0,'Invalid wrist sample '+id)
  row.grip={source:+source,delta:+delta,peak:+peak}
 }
 assert.equal(rows.size,20)
 return rows
}
const [a,b='Unity/Logs/GladiatorsVerification.log']=process.argv.slice(2).filter(x=>!x.startsWith('--'))
const retimed=process.argv.includes('--retimed')
assert.ok(a,'Pass a previous verification log and optionally a second log')
const baseline=read(a),current=read(b)
const rows=roster.map(({id,title})=>{
 const x=baseline.get(id),y=current.get(id)
 assert.ok(x.head>0&&y.head>0&&x.path>0&&y.path>0&&x.planted&&y.planted)
 return {id,title,before:x.head,after:y.head,slide:y.slide,previousSlide:x.slide,
  changePercent:+(100*(y.head/x.head-1)).toFixed(2),planted:y.planted}
})
const mean=key=>rows.reduce((n,r)=>n+r[key],0)/rows.length
// RMS second difference in mm at 60 Hz, averaged equally across fighters.
// Source poses can differ if the same seven actions were retimed.
const checkRefit=process.argv.includes('--check-refit')
const hasGrips=rows.every(({id})=>baseline.get(id).grip&&current.get(id).grip)
if(checkRefit)assert(hasGrips,'Refit comparison requires wrist measurements for every fighter in both logs')
if(hasGrips){
 for(const row of rows){
  const x=baseline.get(row.id).grip,y=current.get(row.id).grip
  if(!retimed)assert(Math.abs(x.source-y.source)<.05,'Different wrist input track '+row.title+' (pass --retimed for timing edits)')
  Object.assign(row,{wristBefore:x.delta,wristAfter:y.delta,peakBefore:x.peak,peakAfter:y.peak})
 }
 if(checkRefit){
  const report=fs.readFileSync(b,'utf8').split('GLADIATORS_VERIFY_START').pop()
  const before=fs.readFileSync(a,'utf8').split('GLADIATORS_VERIFY_START').pop()
  function lines(s,pattern){
   const data=s.match(pattern)||[]
   assert.equal(data.length,20,'Expected the complete roster')
   return data
  }
  function coverage(log){
   const counts=new Map()
   for(const line of lines(log,/^SURFACE .+$/gm)){
    const [,id,count]=line.match(/^SURFACE (\d+) .*\bculled=(\d+)\b/)
    assert(!counts.has(+id),'Duplicate surface sample '+id)
    counts.set(+id,+count)
   }
   return counts
  }
  const priorCoverage=coverage(before),newCoverage=coverage(report)
  let additional=0
  // The attack rebuild must not change idle samples or lose prior coverage.
  assert.deepEqual(lines(report,/^READY .+$/gm),lines(before,/^READY .+$/gm))

  for(const r of rows){
   const gain=newCoverage.get(r.id)-priorCoverage.get(r.id)
   assert(gain>0,r.title+' covered triangles')
   additional+=gain
   assert(r.wristAfter<r.wristBefore,r.title+' wrist')
   assert(r.after<r.before,r.title+' head')
   assert(r.peakAfter<r.peakBefore,r.title+' peak motion')
  }
  console.log('Passed all 20 wrist, head, peak and guard comparisons. Additional covered faces '+additional)
 }
 console.log(JSON.stringify({retimed,wristBefore:mean('wristBefore'),wristAfter:mean('wristAfter'),
  wristChangePercent:100*(mean('wristAfter')/mean('wristBefore')-1),
  lowerWristDelta:rows.filter(r=>r.wristAfter<r.wristBefore).length,
  maxPeakBefore:Math.max(...rows.map(r=>r.peakBefore)),maxPeakAfter:Math.max(...rows.map(r=>r.peakAfter))}))
}
console.table(rows)
console.log(JSON.stringify({before:mean('before'),after:mean('after'),
 lowerHeadDelta:rows.filter(r=>r.after<r.before).length,
 changePercent:100*(mean('after')/mean('before')-1),maxSlide:Math.max(...rows.map(r=>r.slide)),
 seal:rows[2]}))
