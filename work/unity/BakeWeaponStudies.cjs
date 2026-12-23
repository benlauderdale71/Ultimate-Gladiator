'use strict'
// Extract kinematics only. The mesh and all texture payloads are discarded.
// Frame 16 of each spline marks the estimated action beat. The game drives
// the clock, absolute travel, foot contacts, grip and hand targets.
const fs=require('fs'),path=require('path'),assert=require('node:assert/strict')
const {Vector3,AnimationMixer,LoopOnce}=require('three')
global.self=global
global.createImageBitmap=async()=>({width:1,height:1,close(){}})
global.ProgressEvent=class{}
async function parse(file){
 const {GLTFLoader}=await import('three/examples/jsm/loaders/GLTFLoader.js')
 const bytes=fs.readFileSync(file)
 const gltf=await new GLTFLoader().parseAsync(bytes.buffer.slice(bytes.byteOffset,bytes.byteOffset+bytes.length),'')
 const bones={}
 gltf.scene.traverse(node=>{if(node.isBone)bones[node.name.replace('mixamorig','')]=node})
 const mixer=new AnimationMixer(gltf.scene),clip=gltf.animations[0]
 const action=mixer.clipAction(clip)
 action.clampWhenFinished=true;action.setLoop(LoopOnce,1).play()
 const frames=Array.from({length:106},(_,i)=>{
  mixer.setTime(i*clip.duration/105)
  gltf.scene.updateMatrixWorld(true)
  return Object.fromEntries(Object.entries(bones).map(([k,b])=>[k,b.getWorldPosition(new Vector3()).toArray()]))
 })
 return {frames,duration:clip.duration}
}
const sub=(a,b)=>a.map((v,i)=>v-b[i]),norm=a=>Math.hypot(...a)
if(require.main===module){
const source=process.argv[2]
function retarget(id,frames){
 const bow=id===4||id===17,gun=id===2
 const scale=.49/norm(sub(frames[0].Neck,frames[0].Hips))
 // Several generated studies turn through more than 120 degrees while
 // loading the weapon. Remove the travelling heading, keeping modest hip
 // rotation. Integrate the hip velocity in that same local frame to
 // prevent the turn from becoming a false lateral lunge.
 let center=[0,0,0]
 frames=frames.map((f,k)=>{
  const [x,,z]=sub(f.LeftUpLeg,f.RightUpLeg)
  const yaw=Math.atan2(z,x)
  const local=yaw-.28*Math.sin(yaw)
  const c=Math.cos(local),s=Math.sin(local)
  const rotate=([a,b,d])=>[c*a+s*d,b,c*d-s*a]
  const delta=rotate(sub(f.Hips,frames[Math.max(0,k-1)].Hips))
  center=center.map((v,j)=>v+delta[j])
  return Object.fromEntries(Object.entries(f).map(([name,p])=>
   [name,rotate(sub(p,f.Hips)).map((v,j)=>v+center[j])]))
 })
 // Evaluate a smoothed wrist and trunk lean in the corrected frame. The archer's draw hand travels away from the bow.
 const reach=f=>sub(f.RightHand,f.Hips)
 const score=frames.map((f,k)=>{
  const hand=reach(f),chest=sub(f.Neck,f.Hips)
  const speed=norm(sub(reach(frames[Math.min(k+2,105)]),reach(frames[Math.max(0,k-2)])))
  const span=norm(sub(f.RightHand,f.LeftHand))
  const extension=gun?f.LeftHand[2]-f.Hips[2]:bow?span:hand[2]+.45*speed
  return scale*(extension+.35*chest[2]-.22*Math.abs(hand[1]-.35/scale))-.23*Math.pow((k-56)/31,2)
 })
 const best=score.map((_,k)=>k<25||k>81?-Infinity:score.slice(k-3,k+4).reduce((s,x)=>s+x,0))
 const beat=best.indexOf(Math.max(...best))
 const axes=([x,y,z])=>[z*scale,y*scale,x*scale]
 function channels(f){
  const rel=(a,b)=>axes(sub(f[a],f[b]))
  const arm=s=>[...rel(s+'Hand','Neck'),...rel(s+'ForeArm',s+'Arm')]
  const leg=s=>[...rel(s+'Foot','Hips'),...rel(s+'Leg',s+'UpLeg')]
  return [...axes(f.Hips),...rel('Neck','Hips'),...rel('Head','Neck'),...arm('Right'),...arm('Left'),
   ...leg('Right'),...leg('Left'),rel('RightArm','LeftArm')[0],rel('RightUpLeg','LeftUpLeg')[0]]
 }
 const raw=frames.map(channels)
 const smooth=Array.from({length:33},(_,k)=>{
  const center=k<=16?k*beat/16:beat+(k-16)*(105-beat)/16
  let sum=0,acc=Array(35).fill(0)
  for(let i=0;i<106;i++){
   const w=Math.exp(-Math.pow((i-center)/4.6,2))
   sum+=w
   raw[i].forEach((v,j)=>acc[j]+=w*v)
  }
  return acc.map(v=>v/sum)
 })
 const row=smooth.flatMap((p,k)=>p.map((x,j)=>{
  const mm=1000*(x-smooth[0][j]*(1-k/32)-smooth[32][j]*k/32)
  const limit=j<3?175:j<9?100:j>=33?310:300
  return Math.round(limit*Math.tanh(mm/limit))
 }))
 assert(row.every(Number.isFinite)&&row.length===1155)
 const range=(start,end)=>Math.max(...row.map((n,i)=>i%35>=start&&i%35<end?Math.abs(n):0))
 const trunk=range(0,9),rotation=range(33,35),elbow=range(12,15)
 assert(trunk+rotation+elbow>10,'No useful movement '+id)
 console.log(id,beat,trunk,rotation,elbow)
 return {row,beat,trunk,rotation,elbow}
}
async function main(){
 const data=Buffer.alloc(20*33*35*2),seen=new Set()
 const lines=['fighter,beat_of_105,max_trunk_mm,max_turn_mm,max_right_elbow_mm,source_sha256']
 for(let i=0;i<20;i++){
  const file=path.join(source,'Prime'+i+'.glb')
  if(process.argv.includes('--preview')&&!fs.existsSync(file))continue
  const {frames,duration}=await parse(file)
  assert(duration>3&&duration<4)
  const {row,beat,trunk,rotation,elbow}=retarget(i,frames)
  const hash=require('node:crypto').createHash('sha256').update(fs.readFileSync(file)).digest('hex')
  lines.push([i,beat,trunk,rotation,elbow,hash].join(','))
  seen.add(row.join())
  row.forEach((v,k)=>data.writeInt16LE(v,2*(i*row.length+k)))
 }
 if(process.argv.includes('--preview'))return
 assert.equal(seen.size,20)
 const file='Unity/Assets/Resources/Desktop/WeaponStudies.bytes'
 const report='work/unity/WeaponStudies.csv',csv=lines.join('\n')+'\n'
 if(process.argv.includes('--check')){
  assert.deepEqual(fs.readFileSync(file),data)
  assert.equal(fs.readFileSync(report,'utf8').replace(/\r/g,''),csv)
 }else{fs.writeFileSync(file,data);fs.writeFileSync(report,csv)}
}
main().catch(e=>{console.error(e);process.exitCode=1})

} else module.exports={parse,sub,norm}
