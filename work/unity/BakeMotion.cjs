'use strict'
// node work/unity/BakeMotion.cjs [--check] [3 1 ...]
// Run after release10.cjs. Uses the shipped Three build and the same simulated
// browser as QA. No WebGL context, native modules or external downloads needed.
const fs=require('node:fs')
const path=require('node:path')
const vm=require('node:vm')
const assert=require('node:assert/strict')
const work=path.resolve(__dirname,'..')
const game=path.resolve(work,'../outputs/Gladiators-Bloodlines-of-War-v0.10.html')
const out=path.resolve(work,'../Unity/Assets/Resources/Motion')
const args=require.main===module?process.argv.slice(2):[],check=args.includes('--check')
const chosen=args.filter(k=>k!=='--check')
if(chosen.some(k=>!/^(?:[0-9]|1[0-9])$/.test(k)))throw Error('Use zero-based fighter IDs from 0 to 19.')
const all=Array.from({length:20},(_,i)=>i)
const ids=chosen.length?[...new Set(chosen.map(Number))]:[3,1,...all.filter(i=>i!==3&&i!==1)]
const clips=['idle','walk','guard','jump','a','s','d','e','f','hit']
const count=20

// Expose only the fit matrices. Stop before the expensive per-vertex shader
// inputs and cloth/face offsets. The HTML on disk is never modified.
function exposePose(source){
 const marker='  const A=pos.array,B=norm.array,m=mats'
 assert.equal(source.indexOf(marker),source.lastIndexOf(marker),'Ambiguous fit hook')
 assert(source.includes(marker)&&source.indexOf('mats.copyWithin(i,j,j+16)')>0,'Missing fit hook')
 return source.replace(marker,'  return mats\n'+marker)
}
function runtime(expose=exposePose,driver=simulate){
 const qa=fs.readFileSync(path.join(work,'qa10.cjs'),'utf8')
 const end=qa.indexOf('\nfunction verify(s)')
 const hook='const game=new vm.Script(source+'
 assert(end>0&&qa.slice(0,end).includes(hook),'QA browser harness has changed')
 const head=qa.slice(0,end).replace(hook,'const game=new vm.Script(exposePose(source)+')
 const harness=new Function('require','process','__dirname','exposePose',head+'\nreturn {setup,sandbox,threeScript}')
 const {setup,sandbox,threeScript}=harness(require,{argv:['node','qa10.cjs',game,'--no-decode']},work,expose)
 const env=sandbox({console:{...console,warn:()=>{}},performance})
 new vm.Script(threeScript,{filename:'bundled-three.js'}).runInContext(env)
 const T=env.THREE,sim=setup(16)
 const api=sim.inspect('('+driver.toString()+')()')
 const H=api.makeForge(T)
 return {T,H,api}
}

// This function runs inside the assembled game's context. A separate actor for
// each clip resets IK history. Only unopposed action is baked, so hit-stop and
// movement in world space remain under the control of the Unity simulation.
function simulate(){
 mute=true;show3=true;captureEnabled=true
 return {
  makeForge,forgeWarrior,makeHero9,stageDressing9,eyes10,
  enable:value=>captureEnabled=value,
  source:id=>heritage9[id],
  run(H,r,name,take){
   const id=r.id,s=styles[id],walk=name==='walk',guard=name==='guard'
   const looping=walk||guard||name==='idle'
   practice=true;pick=id;rival=(id+1)%20
   t=0;keys={};start();mode='fight';delay=0
   const [p,o]=players
   p.x=200;o.x=p.x+188
   const stride=197*s.stature*footwork10[id][0]
   const cycle=Math.round(stride/s.speed)
   const breath=Math.round(2*Math.PI/(.045+(id%5)*.002))
   const last=walk?cycle:breath
   const phase=()=>{
    t++
    motionTick()
    poseRig(H,r,p,o)
   }
   // Warm up targets and keep the stride at the correct distance per loop.
   const locomote=()=>{
    if(walk){
     p.move=1;p.vx=stride/cycle;p.x+=p.vx;p.stepClock+=p.vx/s.speed
     o.x=p.x+188
    }
    p.block=guard
    if(guard)p.guardAge++
    phase()
   }
   for(let i=0;i<(walk?cycle*2:18);i++)locomote()
   const keyed=name.length===1
   if(keyed)attack(p,name)
   if(name==='hit')halt(p,17)
   const beats=keyed?[...p.atk.beats]:[]
   const duration=looping?last:keyed?p.atk.total:name==='jump'?Math.ceil(2*s.jump/.87)+6:24
   for(let frame=0;frame<=duration;frame++){
    if(looping)locomote()
    else{
     p.initialX=p.x;o.initialX=o.x
     if(frame)step(p,o,{},name==='jump'&&frame===1?{' ':true}:{})
     phase()
    }
    if(beats.includes(frame)){
     if(p.atk?.age!==frame)throw Error('Attack timing drift '+name)
     if(r.capture&&Math.abs(r.capture.phase-.5)>.002)throw Error('Capture apex drift '+name)
    }
    take(p)
   }
   return {duration,beats,looping}
  }
 }
}
function capture(T,api,H,id,extra=null){
 const source=api.source(id),canonical=JSON.parse(fs.readFileSync(path.join(work,'heroes9',id+'.json'),'utf8'))
 assert.equal(JSON.stringify(source.joints),JSON.stringify(canonical.joints),'Mismatch with staged joint order')
 assert.equal(source.data===canonical.data,true,'Stale browser build. Re-run release10.cjs.')
 const joints=source.joints.length
 // Fighters 14 and 15 have extra weighted helpers parented to ToeBase in
 // their GLBs. The left/right numbering swaps between those two skeletons.
 // Inherit the parent transform only if fit() did not author one for them.
 const helpers=[]
 for(const [i,[name,x]] of source.joints.entries()){
  if(!/^Bone_0(?:06|12)$/.test(name))continue
  const parent=source.joints.findIndex(([k])=>k===(x>0?'Left':'Right')+'ToeBase')
  assert(parent>=0,'Missing parent for '+name)
  helpers.push([i*16,parent*16])
 }
 const r=api.forgeWarrior(H,id)
 r.hero9=api.makeHero9(T,r,source,[])
 if(extra)extra.init(r,source)
 const hand=sign=>r.limbs.find(L=>L.sign===sign).hand
 const sockets=[hand(1),hand(-1),r.weapon,r.hasShield?r.shield:null]
 const stride=(joints+4)*16,tmp=new T.Matrix4(),unit=new T.Vector3(1,1,1)
 const times=[]
 const output=Buffer.alloc(4+clips.length*(4+count*stride*4))
 let offset=0
 function int(v){output.writeInt32LE(v,offset);offset+=4}
 int(joints)
 for(const key of clips){
  const poses=[]
  const {duration,beats,looping}=api.run(H,r,key,p=>{
   const mats=r.hero9.fit(p)
   assert.equal(mats.length,16*joints)
   const frame=new Float32Array(stride)
   frame.set(mats)
   for(const [i,parent] of helpers)if(frame[i+15]===0)frame.copyWithin(i,parent,parent+16)
   for(let i=0;i<sockets.length;i++){
    const socket=sockets[i]
    if(socket)tmp.compose(socket.position,socket.quaternion,unit)
    else tmp.identity()
    tmp.toArray(frame,16*(joints+i))
   }
   poses.push(frame)
   if(extra) extra.frame(r)
  })
  const ticks=Array.from({length:count},(_,k)=>Math.round(k*duration/(count-1)))
  // Snap the closest sample to each authored hit/release, including every F beat.
  for(const beat of beats)ticks[Math.round(beat*(count-1)/duration)]=beat
  assert(beats.every(b=>ticks.includes(b))&&ticks.every((t,i)=>!i||t>=ticks[i-1]),'Beat sampling failed')
  if(extra)extra.clip(ticks,looping)
  int(count)
  for(let i=0;i<count;i++){
   const data=poses[looping&&i===count-1?0:ticks[i]]
   for(let j=0;j<stride;j++){output.writeFloatLE(data[j],offset);offset+=4}
  }
  times.push(key+' '+(beats.length?beats.join(',')+'/':'')+duration)
 }
 assert.equal(output.length,offset)
 return {output,times,joints}
}
function validate(data,joints){
 let i=0
 function read(){const n=data.readInt32LE(i);i+=4;return n}
 assert.equal(read(),joints)
 const stride=(joints+4)*16*4
 const signatures=new Set()
 for(const name of clips){
  const frames=read(),first=i
  assert.equal(frames,count)
  let motion=0
  for(let f=0;f<frames;f++){
   for(let j=0;j<joints+4;j++){
    for(let v=0;v<16;v++){
     const x=data.readFloatLE(i)
     assert(Number.isFinite(x),'Invalid transform in '+name)
     if(v===15)assert.equal(x,1,'Missing affine matrix '+j+' in '+name)
     if(f&&j<joints)motion=Math.max(motion,Math.abs(x-data.readFloatLE(first+64*j+4*v)))
     i+=4
    }
   }
  }
  assert(motion>.001,'Static clip '+name)
  if(['walk','idle','guard'].includes(name))assert(data.subarray(first,first+stride).equals(data.subarray(i-stride,i)))
  signatures.add(require('node:crypto').createHash('sha256').update(data.subarray(first,i)).digest('hex'))
 }
 assert.equal(signatures.size,clips.length,'Duplicate clips')
 assert.equal(i,data.length)
}
function main(){
 const {T,api,H}=runtime()
 if(!check)fs.mkdirSync(out,{recursive:true})
 for(const id of ids){
  const {output,times,joints}=capture(T,api,H,id)
  validate(output,joints)
  const file=path.join(out,id+'.bytes')
  if(!check)fs.writeFileSync(file,output)
  assert(fs.readFileSync(file).equals(output),'Unity clip differs from assembled browser game '+file)
  console.log('Fighter',id,joints+' joints',output.length+' bytes',times.join(' | '))
 }
}
module.exports={runtime,capture,validate}
if(require.main===module)main()
