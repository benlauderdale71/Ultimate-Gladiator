'use strict'
// Source: CMU Graphics Lab Motion Capture Database, NSF #0196217.
// Bruce Hahne BVH conversion in https://github.com/una-dinosauria/cmu-mocap
// data/022 and data/023. Supply the four files in one source directory.
// Use the body response only. Equipment, contact positions, and limb lengths
// come from the game. These are two recordings, not four separate fights.
const fs=require('node:fs'), path=require('node:path'), assert=require('node:assert/strict')
const {decode}=require('./BakeCapture.cjs')
const input=process.argv[2]
assert(input,'Expected folder containing 22_12, 23_12, 22_17 and 23_17 BVHs')
const sub=(a,b)=>a.map((n,i)=>n-b[i])
const flat=a=>[a[0],0,a[2]]
const unit=a=>a.map(n=>n/Math.max(.00001,Math.hypot(...a)))
const dot=(a,b)=>a.reduce((s,n,i)=>s+n*b[i],0)
const angle=x=>Math.asin(Math.max(-1,Math.min(1,x)))*180/Math.PI
const csv=['Take,SourceA,SourceB,First120Hz,Last120Hz,Frames,SHA256A,SHA256B'], rows=[]
const sources=new Map()
for(const [name,clip,start] of [['recover',12,1],['brace',17,56],['lever',17,461],['separate',17,704]]){
 if(!sources.has(clip))sources.set(clip,[22,23].map(id=>{
   const filename=id+'_'+clip+'.bvh', data=fs.readFileSync(path.join(input,filename))
   assert.match(data.toString(),/Frame Time:\s+\.0083333/)
   return {filename,frames:decode(data.toString()),hash:require('node:crypto').createHash('sha256').update(data).digest('hex')}
 }))
 const pair=sources.get(clip), [a,b]=pair
 assert(a.frames.length===b.frames.length&&start+64<a.frames.length)
 csv.push([name,a.filename,b.filename,start,start+64,a.frames.length,a.hash,b.hash].join(','))
 const halves=pair.map(({frames},role)=>{
   const f=frames[start],forward=unit(flat(sub(pair[1-role].frames[start].Hips,f.Hips)))
   const side=[-forward[2],0,forward[0]]
   const height=Math.max(...frames.map(q=>q.Head[1]-Math.min(q.LeftFoot[1],q.RightFoot[1])))
   const scale=1.65/height
   function key(i){
     const q=frames[i],hip=sub(q.Hips,f.Hips)
     const spine=unit(sub(q.Neck1,q.Hips)),arms=unit(flat(sub(q.LeftArm,q.RightArm)))
     return [dot(hip,forward)*scale,hip[1]*scale,dot(hip,side)*scale,angle(dot(spine,forward)),
       angle(dot(spine,side)),angle(dot(arms,forward)),(q.RightForeArm[1]-q.RightArm[1])*scale]
   }
   const raw=Array.from({length:17},(_,i)=>key(start+4*i))
   return raw.map((v,i)=>v.map((n,j)=>{
      const smooth=(raw[Math.max(0,i-1)][j]+2*n+raw[Math.min(16,i+1)][j])*.25
      const x=(smooth-raw[0][j])*[18,14,20,36,34,27,19][j]
      const bound=[4.4,3.8,3.1,8,6,9,6][j]
      assert(Number.isFinite(x))
      return Math.round(Math.max(-bound,Math.min(bound,x))*100)
   }))
 })
 for(let i=0;i<=16;i++)rows.push('            {'+halves[0][i].concat(halves[1][i]).join(',')+'},')
}
const file='Unity/Assets/Scripts/CinemaPerformance.cs', original=fs.readFileSync(file,'utf8')
const normalized=original.replace(/\r/g,'')
const marker=/(\/\/ Paired response keys\n)[\s\S]*?(\n\s*\/\/ End paired response)/
assert.match(normalized,marker)
const updated=normalized.replace(marker,'$1'+rows.join('\n')+'$2')
const manifest='work/unity/PairedResponses.csv'
if(process.argv.includes('--check')){
 assert.equal(normalized,updated)
 assert.equal(fs.readFileSync(manifest,'utf8').replace(/\r/g,''),csv.join('\n')+'\n')
}else{
 fs.writeFileSync(file,original.includes('\r\n')?updated.replace(/\n/g,'\r\n'):updated)
 fs.writeFileSync(manifest,csv.join('\n')+'\n')
}
console.log('Two synchronized pairs, four calibrated windows, '+rows.length+' samples across fourteen motion channels')
