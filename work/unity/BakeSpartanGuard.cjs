'use strict'
// Retarget the preparation and recovery of the Spartan's existing Prime
// study. Exclude the overhead strike, winding and long step in between.
const {parse,sub,norm}=require('./BakeWeaponStudies.cjs')
const fs=require('fs'),assert=require('node:assert/strict')
const file=process.argv[2]||'Unity/Logs/Prime0.glb'
const target='Unity/Assets/Resources/Desktop/ShieldGuard.bytes'
async function run(){
 const digest=require('crypto').createHash('sha256').update(fs.readFileSync(file)).digest('hex')
 assert(fs.readFileSync('work/unity/WeaponStudies.csv','utf8').split('\n')[1].includes(digest),'Unexpected movement source')
 const {frames}=await parse(file)
 const scale=.475/norm(sub(frames[0].Neck,frames[0].Hips))
 const rel=(f,a,b)=>sub(f[a],f[b])
 const axes=([x,y,z])=>[z,y,x].map(v=>v*scale)
 const data=frames.map(f=>[...axes(sub(f.Hips,frames[0].Hips)),...axes(rel(f,'RightHand','Neck')),
   ...axes(rel(f,'LeftHand','Neck')),...axes(rel(f,'LeftForeArm','LeftArm')), ...axes(rel(f,'Neck','Hips'))])
 const weights=[.27,.44,.11,.41,.49,.38,.57,.64,.44,.48,.44,.49,.35,.22,.28]
 const limits=[.045,.025,.019,.071,.068,.038,.058,.087,.035,.058,.041,.057,.036,.018,.031]
 let framesOut=[]
 for(let k=0;k<144;k++){
  const t=k/144
  const rise=Math.min(1,t/.65),end=Math.max(0,(t-.49)/.51)
  const ease=x=>x*x*(3-2*x)
  const a=34*ease(rise),b=91+14*ease(end),fade=ease(Math.max(0,Math.min(1,(t-.49)/.16)))
  const read=(i,j)=>data[Math.floor(i)][j]+(data[Math.ceil(i)][j]-data[Math.floor(i)][j])*(i%1)
  framesOut.push(weights.map((w,j)=>{
   const v=read(a,j)*(1-fade)+read(b,j)*fade-data[0][j]*(1-ease(t))-data[105][j]*ease(t)
   return limits[j]*Math.tanh(v*w/limits[j])
  }))
 }
 const bytes=Buffer.alloc(144*15*2)
 let max=0
 for(let k=0;k<144;k++)for(let j=0;j<15;j++){
  let v=0,total=0
  for(let d=-12;d<=12;d++){
   const w=Math.exp(-d*d/38)
   v+=framesOut[(k+144+d)%144][j]*w;total+=w
  }
  bytes.writeInt16LE(Math.round(10000*v/total),(k*15+j)*2)
 }
 for(let k=0;k<144;k++)for(let j=0;j<15;j++){
  const read=i=>bytes.readInt16LE((i*15+j)*2)
  max=Math.max(max,Math.abs(read(k)-read((k+143)%144)))
 }
 assert(max>10&&max<65)
 if(process.argv.includes('--check'))assert(fs.readFileSync(target).equals(bytes))
 else fs.writeFileSync(target,bytes)
 console.log('Spartan guard, 144 frames, 15 channels. Peak change per channel',max/10,'mm at 30 Hz')
}
run().catch(e=>{console.error(e);process.exitCode=1})
