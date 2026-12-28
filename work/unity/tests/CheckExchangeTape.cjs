'use strict'
// Validate 300-tick Windows captures separately from GPU timing. A second
// input directory is optional and compares ordered combat events, not pixels.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict')
const sharp=require('sharp')
const [folder,prior]=process.argv.slice(2)
assert(folder,'Expected a folder containing Thai, Sumo, Viking and Seal logs and .frames directories')
const lines=(dir,key)=>fs.readFileSync(path.join(dir,key+'.log'),'utf8').split(/\r?\n/)
const contacts=log=>log.filter(x=>x.startsWith('EXCHANGE_CONTACT '))
async function check(key,match){
 const log=lines(folder,key),events=contacts(log),frames=path.join(folder,key+'.frames')
 assert(log.some(x=>x.startsWith('FRAME_BEGIN ')&&x.includes(match+' screen=')),key+' pairing')
 assert(log.includes('FRAME_END full_quality=True')&&!log.some(x=>/Exception:|^Shader error|^FRAME_RESULT /.test(x)),key+' run')
 assert(events.length>0&&log.includes('EXCHANGE_CAPTURE frames=300 contacts='+events.length),key+' events')
 if(prior)assert.deepEqual(events,contacts(lines(prior,key)),key+' changed combat outcomes')
 const ids=new Set()
 for(const event of events){
  const m=event.match(/ response=(-?\d+)$/)
  assert(m&&+m[1]>=-1&&+m[1]<16,event)
  if(+m[1]>=0)ids.add(+m[1])
 }
 if(key==='Sumo'){
  const fit=log.filter(x=>x.startsWith('EXCHANGE_FIT '))
  assert.equal(fit.length,300)
  for(let i=0;i<300;i++){
   assert(fit[i].startsWith('EXCHANGE_FIT frame='+i+' 51 '),fit[i])
   const knees=Array.from(fit[i].matchAll(/knee=(\d+)/g),m=>+m[1])
   assert.equal(knees.length,2)
   // A deep bend on an airborne foot is legitimate. Only check the
   // known planted belt-lift sample against the standing rig limit.
   if(i===85)assert(knees.every(n=>n<102),fit[i])
  }
 }
 assert.equal(fs.readdirSync(frames).filter(f=>f.endsWith('.jpg')).length,300)
 let priorPixels,changed=0
 for(let i=0;i<300;i++){
  const input=sharp(path.join(frames,String(i).padStart(4,'0')+'.jpg'),{failOn:'warning'})
  const {width,height}=await input.metadata()
  assert(width===1280&&height===720,key+' frame '+i)
  const pixels=await input.resize(80,45).greyscale().raw().toBuffer()
  if(priorPixels&&!pixels.equals(priorPixels))changed++
  priorPixels=pixels
 }
 assert(changed>0,key+' static capture')
 console.log(match+', 300 frames, '+events.length+' contacts, distinct selected responses '+[...ids].sort((a,b)=>a-b).join(','))
}
;(async()=>{
 for(const [key,name] of Object.entries({Thai:'MUAY THAI/JUDO MASTER',Sumo:'SUMO WRESTLER/SHAOLIN MONK',Viking:'VIKING/SAMURAI',Seal:'NAVY SEAL/ARMY RANGER'}))await check(key,name)
})().catch(e=>{console.error(e);process.exitCode=1})
