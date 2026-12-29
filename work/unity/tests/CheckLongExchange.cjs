'use strict'
// Review the uncut Sumo / Monk tape from the Windows player. This checks
// recorded rig lengths and events, not vertex-level contact or display FPS.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict')
const sharp=require('sharp')
const [dir,length]=process.argv.slice(2)
const frames=Number(length)
assert(Number.isInteger(frames)&&frames>300&&frames<=1800)
const read=name=>fs.readFileSync(path.join(dir,name+'.log'),'utf8').split(/\r?\n/)
const log=read('LongSumo'),base=read('Sumo')
assert(log.some(line=>line.startsWith('FRAME_BEGIN ')&&line.includes('SUMO WRESTLER/SHAOLIN MONK screen=')))
assert(log.includes('FRAME_END full_quality=True')&&!log.some(line=>/Exception:|^Shader error|^FRAME_RESULT /.test(line)))
const contacts=lines=>lines.filter(line=>line.startsWith('EXCHANGE_CONTACT '))
const events=contacts(log),prior=contacts(base)
assert(prior.length>0&&events.length>prior.length,'No new combat after the short exchange')
assert.deepEqual(events.slice(0,prior.length),prior)
assert(log.includes('EXCHANGE_CAPTURE frames='+frames+' contacts='+events.length))
const fit=log.filter(line=>line.startsWith('EXCHANGE_FIT '))
assert.equal(fit.length,frames)
const reference=base.filter(line=>line.startsWith('EXCHANGE_FIT '))
assert.equal(reference.length,300)
assert.deepEqual(fit.slice(0,300),reference,'Short and extended Sumo rig samples diverged')
let current=-1,lastContact=-1
const participants=new Set()
for(const line of log){
  if(line.startsWith('EXCHANGE_FIT '))current++
  if(!line.startsWith('EXCHANGE_CONTACT '))continue
  const entry=/^EXCHANGE_CONTACT (49|51) move=(.+) blocked=(True|False) damage=(\d+) response=(-?\d+)$/.exec(line)
  assert(entry&&+entry[5]>=-1&&+entry[5]<16,'Invalid contact '+line)
  participants.add(entry[1])
  lastContact=current+1
}
assert.equal(participants.size,2)
assert(lastContact>=300&&lastContact<frames,'No contact recorded in the extension')
// A live background can keep changing even when a fighter stops updating.
// Track rounded joint telemetry independently, allowing brief held poses.
let arm=0,leg=0,previousPose,held=0,longestHeld=0,lastRigChange=0
for(const [i,line] of fit.entries()){
  assert(line.startsWith('EXCHANGE_FIT frame='+i+' 51 '))
  const pose=line.slice(line.indexOf(' 51 '))
  if(previousPose===pose)held++
  else{held=0;lastRigChange=i}
  longestHeld=Math.max(longestHeld,held)
  previousPose=pose
  for(const key of ['arm','leg']){
    const samples=[...line.matchAll(new RegExp(key+'=([^ ]+)','g'))]
    assert.equal(samples.length,2)
    for(const [,sample] of samples){
      const value=Number(sample)
      assert(value>0&&value<=1.01,'Invalid '+key+' extension '+line)
      if(key==='arm')arm=Math.max(arm,value)
      else leg=Math.max(leg,value)
    }
  }
}
assert(longestHeld<60,'At least 60 unchanged Sumo rig samples')
const folder=path.join(dir,'LongSumo.frames')
assert.equal(fs.readdirSync(folder).filter(f=>f.endsWith('.jpg')).length,frames)
;(async()=>{
  let previous,changes=0,still=0,longestStill=0
  for(let i=0;i<frames;i++){
    const photo=sharp(path.join(folder,String(i).padStart(4,'0')+'.jpg'),{failOn:'warning'})
    const {width,height}=await photo.metadata()
    assert(width===1280&&height===720,'Unexpected dimensions at '+i)
    const pixels=await photo.resize(80,45).greyscale().raw().toBuffer()
    if(previous&&pixels.equals(previous))still++
    else{
      still=0
      if(i>=300)changes++
    }
    longestStill=Math.max(longestStill,still)
    previous=pixels
  }
  assert(changes>0,'Frozen sequence after frame 300')
  assert(longestStill<60,'At least 60 consecutive unchanged samples')
  console.log({frames,contacts:events.length,newContacts:events.length-prior.length,lastContact,changes,longestStill,longestHeld,lastRigChange,arm,leg})
})().catch(error=>{console.error(error);process.exitCode=1})
