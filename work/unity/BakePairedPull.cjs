'use strict'
// CMU Graphics Lab Motion Capture Database. Support provided by NSF #0196217.
// https://mocap.cs.cmu.edu/search.php?maincat=1&subcat=1
// Bruce Hahne conversion https://github.com/una-dinosauria/cmu-mocap/tree/master/data
// Collect both roles for each entry below in one folder. The turn and
// rise excerpts provide only the change in body weight, not a full throw.
// Recordings 22_02 and 22_12 are ordered by the supporting performer.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict')
const {decode}=require('./BakeCapture.cjs')
const sha=b=>require('node:crypto').createHash('sha256').update(b).digest('hex')
const diff=(a,b)=>a.map((x,i)=>x-b[i]),unit=a=>a.map(x=>x/Math.hypot(...a)),dot=(a,b)=>a.reduce((x,v,i)=>x+v*b[i],0)
const flat=a=>[a[0],0,a[2]],deg=q=>q*180/Math.PI,clamp=(x,max)=>Math.max(-max,Math.min(max,x))
const manifest=['SubjectA,SubjectB,Action,Start120HzInclusive,End120HzInclusive,Frames,HashA,HashB']
const output=[]
assert(process.argv[2],'Usage: node work/unity/BakePairedPull.cjs <paired-BVH-directory> [--check]')
const pairs=[
 ['18_03','19_03',185,'resisted pull'],['18_04','19_04',136,'resisted pull'],
 ['18_05','19_05',126,'resisted elbow pull'],['18_06','19_06',150,'resisted elbow pull'],
 ['20_10','21_10',136,'linked turn'],['22_01','23_01',439,'assisted rise'],
 ['23_02','22_02',185,'assisted rise reverse'],['23_12','22_12',76,'stumble support'],
 ['18_03','19_03',322,'pull recovery'],['18_04','19_04',215,'resisted redirection'],
 ['18_05','19_05',210,'elbow recovery'],['18_06','19_06',225,'elbow redirection']
]
for(const [first,second,t,action] of pairs){
 const names=[first,second]
 const input=names.map(id=>fs.readFileSync(path.join(process.argv[2],id+'.bvh')))
 const [a,b]=input.map(text=>decode(text.toString()))
 assert.equal(a.length,b.length)
 assert(t+65<a.length&&t>2)
 manifest.push([...names,action,t,t+64,a.length,...input.map(sha)].join(','))
 // Fixed pair axis at the onset. Each actor faces the other in local X.
 // Preserve timing differences and remove absolute stage translation.
 const tracks=[a,b].map((frames,index)=>{
   const f=frames[t],forward=unit(flat(diff((index?a:b)[t].Hips,f.Hips))),side=[-forward[2],0,forward[0]]
   const scale=1.67/(f.Head[1]-Math.min(f.LeftFoot[1],f.RightFoot[1]))
   const take=[]
   for(let j=t;j<=t+64;j+=4){
    const p=frames[j],hip=diff(p.Hips,f.Hips),spine=unit(diff(p.Neck1,p.Hips)),shoulders=unit(flat(diff(p.LeftArm,p.RightArm)))
    const elbow=diff(p.RightForeArm,p.RightArm)
    const x=[dot(hip,forward)*scale,hip[1]*scale,dot(hip,side)*scale,deg(Math.asin(dot(spine,forward))),deg(Math.asin(dot(spine,side))),deg(Math.asin(dot(shoulders,forward))),elbow[1]*scale]
    take.push(x)
   }
   return take.map((s,j)=>s.map((v,i)=>{
    let delta=(take[Math.max(j-1,0)][i]+2*v+take[Math.min(16,j+1)][i])*.25-take[0][i]
    return Math.round(clamp(delta*[.23,.44,.26,.46,.41,.36,.36][i],[.042,.038,.033,6,5,8,.046][i])*([1000,1000,1000,100,100,100,1000][i]))
   }))
 })
 for(let j=0;j<17;j++)output.push('            {'+tracks[0][j].concat(tracks[1][j]).join(',')+'},')
}
const target='Unity/Assets/Scripts/FighterView.cs',file=fs.readFileSync(target,'utf8'),crlf=file.includes('\r\n')
const pattern=/(\/\/ Begin paired capture\n)[\s\S]*?(\n\s*\/\/ End paired capture)/
assert.match(file.replace(/\r/g,''),pattern)
const compiled=file.replace(/\r/g,'').replace(pattern,'$1'+output.join('\n')+'$2')
const csv='work/unity/PairedPulls.csv',data=manifest.join('\n')+'\n'
if(process.argv.includes('--check')){
 assert.equal(fs.readFileSync(csv,'utf8').replace(/\r/g,''),data)
 assert.equal(file.replace(/\r/g,''),compiled)
}else{
 fs.writeFileSync(target,crlf?compiled.replace(/\n/g,'\r\n'):compiled)
 fs.writeFileSync(csv,data)
}
console.log('12 paired windows, 204 synchronized keys, 2856 sampled values across 14 channels. 120 Hz source, 30 Hz keys.')
