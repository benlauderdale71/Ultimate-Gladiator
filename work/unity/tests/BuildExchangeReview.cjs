'use strict'
// Offline frame-by-frame review. Only Sumo's capture contains frame markers,
// so never infer timestamps for the other recordings from contact order.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict')
function readFight(folder){
  const log=fs.readFileSync(path.join(folder,'LongSumo.log'),'utf8').split(/\r?\n/)
  const frames=[],hits=[]
  for(const line of log){
    if(line.startsWith('EXCHANGE_CONTACT ')){
      const m=/^EXCHANGE_CONTACT (49|51) move=(.+) blocked=(True|False) damage=(\d+) response=(-?\d+)$/.exec(line)
      assert(m,'Malformed contact')
      hits.push({frame:frames.length,who:m[1]==='51'?'Sumo':'Monk',move:m[2],result:m[3]==='True'?'Blocked':m[4]+' damage'})
    }
    if(line.startsWith('EXCHANGE_FIT ')){
      assert(line.startsWith('EXCHANGE_FIT frame='+frames.length+' 51 '))
      const sides=[...line.matchAll(/leg=([\d.]+) yaw=-?\d+ knee=(\d+) arm=([\d.]+)/g)]
      assert.equal(sides.length,2)
      frames.push(sides.map(m=>[Math.round(100*m[3]),Math.round(100*m[1]),Number(m[2])]))
    }
  }
  assert(log.includes('FRAME_END full_quality=True')&&frames.length>300&&hits.length)
  assert(log.includes('EXCHANGE_CAPTURE frames='+frames.length+' contacts='+hits.length))
  assert(hits.at(-1).frame<frames.length)
  for(let i=0;i<frames.length;i++)assert(fs.statSync(path.join(folder,'LongSumo.frames',String(i).padStart(4,'0')+'.jpg')).size>0)
  return {frames,hits}
}
function buildReview(folder){
  const data=readFight(folder)
  const template=fs.readFileSync(path.join(__dirname,'ExchangeReview.html'),'utf8')
  const html=template.replace('/*DATA*/null',()=>JSON.stringify(data).replaceAll('<','\\u003c'))
  const output=path.join(folder,'Sumo-Exchange.html')
  fs.writeFileSync(output,html)
  console.log(output)
}
module.exports={readFight,buildReview}
if(require.main===module)buildReview(process.argv[2])
