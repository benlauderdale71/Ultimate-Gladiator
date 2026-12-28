'use strict'
// Source: CMU Graphics Lab Motion Capture Database, NSF #0196217.
// Bruce Hahne BVH conversion in https://github.com/una-dinosauria/cmu-mocap
// Supply the corresponding BVH pairs from data/018 through data/023.
// The extra windows are grouped by weight transfer. These are interaction
// references used for reactions only, not captures of combat techniques.
// Use the body response only. Equipment, contact positions, and limb lengths
// come from the game. A pair can contribute multiple windows.
const fs=require('node:fs'), path=require('node:path'), assert=require('node:assert/strict')
const {decode}=require('./BakeCapture.cjs')
const input=process.argv[2]
assert(input,'Expected folder containing the BVH pairs listed in PairedResponses.csv')
const sub=(a,b)=>a.map((n,i)=>n-b[i])
const flat=a=>[a[0],0,a[2]]
const unit=a=>a.map(n=>n/Math.max(.00001,Math.hypot(...a)))
const dot=(a,b)=>a.reduce((s,n,i)=>s+n*b[i],0)
const angle=x=>Math.asin(Math.max(-1,Math.min(1,x)))*180/Math.PI
const csv=['Take,SourceA,SourceB,First120Hz,Last120Hz,Frames,SHA256A,SHA256B'], rows=[]
const sources=new Map()
let maxStep=0,squares=0,steps=0,limited=0,angles=0
const windows=[
 ['recover',22,12,1],['brace',22,17,56],['lever',22,17,461],['separate',22,17,704],
 ['recoil',18,3,276],['braceAgainstPull',18,4,104],['elbowLoad',18,5,192],['elbowRelease',18,6,238],
 ['catch',22,12,82],['linkedStep',20,2,75],['resistTurn',20,10,218],['guideAway',18,7,153],
 ['rise',22,1,420],['set',18,3,124],['elbowCounter',18,6,96],['spinOut',20,10,303]
]
for(const [name,subject,action,start] of windows){
 const label=String(action).padStart(2,'0'),clip=subject+'_'+label
 if(!sources.has(clip))sources.set(clip,[subject,subject+1].map(id=>{
   const filename=id+'_'+label+'.bvh', data=fs.readFileSync(path.join(input,filename))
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
      // Positions are in metres. Rotations from angle() are already
      // degrees. Attenuate them for the additive layer, then ease into
      // the safety limits so the shoulders keep moving under load.
      const x=(smooth-raw[0][j])*[18,14,20,.86,.82,.68,19][j]
      const bound=[4.4,3.8,3.1,8,6,9,6][j]
      assert(Number.isFinite(x))
      return Math.round(bound*Math.tanh(x/bound)*100)
   }))
 })
 for(const half of halves)for(let i=0;i<half.length;i++)for(const j of [3,4,5]){
   const bound=[8,6,9][j-3]
   angles++
   if(Math.abs(half[i][j])>=bound*100)limited++
   if(i===0)continue
   const step=Math.abs(half[i][j]-half[i-1][j])*.01
   squares+=step*step;steps++;maxStep=Math.max(maxStep,step)
 }
 for(let i=0;i<=16;i++)rows.push('            {'+halves[0][i].concat(halves[1][i]).join(',')+'},')
}
console.log('30 Hz rotation samples at bound '+limited+'/'+angles+', peak step '+maxStep.toFixed(2)+' deg, RMS '+Math.sqrt(squares/steps).toFixed(3)+' deg')
assert(maxStep<4&&limited<angles*.05,'Check angular units and clipping before baking')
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
console.log(sources.size+' synchronized recordings, '+windows.length+' calibrated windows, '+rows.length+' samples across fourteen motion channels')
