'use strict'
// Run after Gladiators > Verify arena and fighters in the Unity editor.
const fs=require('node:fs'),assert=require('node:assert/strict')
const hd=process.argv.includes('--hd')
const dir=hd?'Unity/Logs/HD/':'Unity/Logs/'
const roster=require('../../Unity/Assets/Resources/Roster.json').fighters
const old=process.argv.slice(2).find(s=>!s.startsWith('--'))
function jpg(name,base=dir){
 const image=fs.readFileSync(require('node:path').join(base,name+'.jpg'))
 assert.equal(image.readUInt16BE(0),0xffd8)
 assert.equal(image.readUInt16BE(image.length-2),0xffd9)
 return 'data:image/jpeg;base64,'+image.toString('base64')
}
const run=fs.readFileSync('Unity/Logs/Editor.log','utf8').split('GLADIATORS_VERIFY_START').pop()
assert.match(run,hd?/GLADIATORS_HD_COMPLETE errors=0/:/GLADIATORS_VERIFY_COMPLETE errors=0/)
const portrait=id=>hd?'Profile-'+id+'-1':'Portrait-'+id
const outfits=require('../../Unity/Assets/Resources/Patterns.json').kits
const styles=require('../../Unity/Assets/Resources/MovementStyles.json').styles
function sampleLog(file){
 const log=fs.readFileSync(file,'utf8').split('GLADIATORS_VERIFY_START').pop()
 assert.ok(log.includes('GLADIATORS_VERIFY_COMPLETE errors=0'),file)
 const entries=Array.from(log.matchAll(/^GRIP (\d+) source=[.\d]+ delta=([.\d]+) peak=([.\d]+)/gm),m=>[+m[1],[+m[2],+m[3]]])
 const map=new Map(entries)
 assert.equal(map.size,20)
 return map
}
const measure=process.argv.includes('--measure')
const earlier=measure&&sampleLog(require('node:path').join(old,'Verify.log'))
const latest=measure&&sampleLog('Unity/Logs/GladiatorsVerification.log')
const kit=roster.map(({id,title,style,prop,specialName})=>{
 const fabric=run.match(new RegExp('FABRIC '+id+' bound=([0-9]+) travel=([0-9.]+) mm stable=True'))
 assert.ok(fabric&&+fabric[1]>0&&+fabric[2]>0,title)
 if(hd)assert.match(run,new RegExp('HD_ROSTER '+id+' ground=0[.]0mm'),title)
 if(hd)assert.match(run,new RegExp('FLIGHT '+id+' height='))
 const arm=run.match(new RegExp('READY '+id+' source=([0-9.]+) loop=([0-9.]+) elbow=([0-9.]+) change=([0-9.]+) hand=([0-9.]+)'))
 const ready=arm?arm.slice(1).map(Number):null
 const wrist=measure?[...earlier.get(id),...latest.get(id)]:null
 return {title,style,prop,specialName,ready,wrist,note:outfits[id].name+"   /   "+styles[id].note,shots:[jpg('Kit-'+id+'-1'),jpg('Kit-'+id+'--1'),jpg(portrait(id))]}
})
assert.equal(kit.length,20)
const close=[0,1,2].map(id=>jpg('Carbine-'+id))
const before=old?{
 kit:roster.map(({id})=>['Kit-'+id+'-1','Kit-'+id+'--1',portrait(id)].map(n=>jpg(n,old))),
 rifle:hd&&!fs.existsSync(require('node:path').join(old,'Carbine-0.jpg'))?null:[0,1,2].map(id=>jpg('Carbine-'+id,old))
}:null
const template=fs.readFileSync('work/unity/ReviewKit.html','utf8')
let reel=null
if(process.argv.includes('--arena')){
 const session=run.split('STAGE 0 fighters=')
 const study='STAGE 0 fighters='+session.at(-1)
 assert.ok(session.length>1&&study.includes('STAGE_STUDY_COMPLETE'))
 const starts=Array(20).fill(-1),pairs=[]
 for(const [,slot,a,b] of study.matchAll(/STAGE (\d+) fighters=(\d+),(\d+) venue=\d/g)){
  pairs[+slot]=[+a,+b]
  starts[a]=starts[b]=Number(slot)*108/60
 }
 assert.ok(starts.every(t=>t>=0))
 const filename=study.match(/STAGE_STUDY_COMPLETE (StageStudy-\d{8}-\d{6}\.mp4)/)?.[1]||'StageStudy.mp4'
 const video=fs.readFileSync('Unity/Logs/'+filename)
 assert.ok(video.includes(Buffer.from('moov'))&&video.includes(Buffer.from('mdat')))
 const prior=old&&require('node:path').join(old,'StageStudy.mp4')
 const previous=prior&&fs.existsSync(prior)?'data:video/mp4;base64,'+fs.readFileSync(prior).toString('base64'):null
 const guardPath=old&&require('node:path').join(old,'Guards.mp4')
 const oldGuards=guardPath&&fs.existsSync(guardPath)?'data:video/mp4;base64,'+fs.readFileSync(guardPath).toString('base64'):null
 const stepsFile=run.split('FOOTWORK_COMPLETE ').at(-1).match(/^(Footwork-StageStudy-\d{8}-\d{6}\.mp4)/)?.[1]
 const steps=stepsFile?fs.readFileSync('Unity/Logs/'+stepsFile):null
 const guardsFile=run.split('GUARDS_COMPLETE ').at(-1).match(/^(Guards-StageStudy-\d{8}-\d{6}\.mp4)/)?.[1]
 const guards=guardsFile?fs.readFileSync('Unity/Logs/'+guardsFile):null
 for(const [data,count] of [[video,1080],[steps,960],[guards,1500]])if(data){
  const pos=data.indexOf('stsz')
  assert.ok(pos>0)
  assert.equal(data.readUInt32BE(pos+12),count)
 }
 if(process.argv.includes('--publish-movies')){
  assert.ok(steps&&guards,'All three recordings are required')
  for(const [name,bytes] of [['Movement',video],['Footwork',steps],['Guards',guards]])
   fs.writeFileSync('Unity/Warrior-'+name+'.mp4',bytes)
 }
 reel={starts,pairs,previous,oldGuards,guards:guards?'data:video/mp4;base64,'+guards.toString('base64'):null,steps:steps?'data:video/mp4;base64,'+steps.toString('base64'):null,src:'data:video/mp4;base64,'+video.toString('base64')}
}
const html=template.replace('CAPTURES19',()=>JSON.stringify({kit,close,before,hd,reel}))
assert.equal(html.split('data:image/jpeg;base64,').length,before?(before.rifle?127:124):64)
new Function(html.split('<script>')[1].split('</script>')[0])
fs.writeFileSync(hd?'Unity/Warrior-HD-Review.html':dir+'Warrior-Equipment-Review.html',html)
console.log('Verified 60 roster views and 3 knife and rifle views, all 20 garment tests passed.')
