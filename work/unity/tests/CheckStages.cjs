'use strict'
const fs=require('fs'),assert=require('node:assert/strict')
const sharp=require('sharp')
const dir='Unity/Logs/'
async function check(){
 const text=fs.readFileSync(dir+'Editor.log','utf8')
 const start=text.lastIndexOf('STAGE 0 fighters=')
 const end=text.lastIndexOf('STAGE_STUDY_COMPLETE')
 assert.ok(start>=0&&end>start,'No complete stage study')
 const run=text.slice(start,end)
 const matches=[...run.matchAll(/^STAGE (\d+) fighters=(\d+),(\d+) venue=(\d+)/gm)]
 assert.equal(matches.length,10)
 const ids=new Set()
 for(let i=0;i<10;i++){
   const [,pair,a,b,venue]=matches[i].map(Number)
   assert.equal(pair,i)
   assert.equal(venue,i%4)
   ids.add(a);ids.add(b)
   for(let j=0;j<3;j++){
     const image=sharp(dir+'Stage-'+i+'-'+j+'.jpg')
     const {width,height}=await image.metadata()
     assert.equal(width,1600);assert.equal(height,900)
     const bgr=await image.removeAlpha().raw().toBuffer()
     let bad=0
     for(let k=0;k<bgr.length;k+=3)
       if(bgr[k]>225&&bgr[k+1]<30&&bgr[k+2]>225)bad++
     assert.ok(bad<100,'Missing shader pixels in '+pair+' / '+j)
   }
 }
 assert.deepEqual([...ids].sort((a,b)=>a-b),Array.from({length:20},(_,i)=>i))
 const clip=text.slice(end).match(/^STAGE_STUDY_COMPLETE (StageStudy-\d{8}-\d{6}\.mp4)/)?.[1]||'StageStudy.mp4'
 const b=fs.readFileSync(dir+clip)
 const size=b.lastIndexOf(Buffer.from('stsz'))
 const clock=b.lastIndexOf(Buffer.from('mdhd'))
 const avc=b.lastIndexOf(Buffer.from('avc1'))
 assert.ok(size>0&&clock>0&&avc>0)
 assert.equal(b.readUInt32BE(size+12),1080)
 assert.equal(b.readUInt16BE(avc+28),1600)
 assert.equal(b.readUInt16BE(avc+30),900)
 assert.ok(Math.abs(b.readUInt32BE(clock+20)/b.readUInt32BE(clock+16)-18)<.002)
 console.log('All 20 fighters, four arenas, 30 stills and 1080 frames at 1600 x 900 over 18 seconds.')
}
check().catch(e=>{console.error(e);process.exitCode=1})
