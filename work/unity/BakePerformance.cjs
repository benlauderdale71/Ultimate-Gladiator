'use strict'
// Sample the live Windows animation solver at simulation rate. Preserve its
// nonlinear limb sections, garment weights and helmet/weapon attachments.
const {runtime}=require('./BakeMotion.cjs'),fs=require('node:fs'),path=require('node:path')
const {gzipSync}=require('node:zlib'),assert=require('node:assert/strict')
const out=path.resolve(__dirname,'../../Unity/Assets/Resources/Desktop')
function instrument(src){
 function hook(key,code){assert(src.includes(key),key);src=src.replace(key,code+'\n'+key)}
 hook('const M=rotations,p=data',`(r.arcs??=[])[j]={data,rotations,elbow,u,v,D,E,flex,muscle}`)
 hook('for(let j=0;j<list.length;j+=8)',`r.lower={list,M0,M1,lift,flex,rise,full,pivot};return;`)
 hook('const A=pos.array,B=norm.array,m=mats',`arms[0](...sleeves[0]);arms[1](...sleeves[1]);fixLegs10();return mats;`)
 hook('const M=rotations,p=data','return;')
 hook('const root=Float32Array.from(roots)',`r.fiberData={roots,tex,attr}`)
 return src
}
function driver(){
 mute=true;show3=true
 return {makeForge,forgeWarrior,makeHero9,source:i=>heritage9[i],run(H,r,capture,name,take){
  const id=r.id,s=styles[id];captureEnabled=capture
  t=0;practice=true;pick=id;rival=(id+1)%20;keys={};start();mode='fight';delay=0
  const [p,o]=players, stride=197*s.stature*footwork10[id][0]
  const walk=name==='walk',guard=name==='guard',cycle=Math.round(stride/s.speed)
  const loop=walk||guard||name==='idle'||name==='far'
  const gap=name==='far'?365:188
  p.x=200;o.x=p.x+gap
  function pose(){
   if(walk){p.move=1;p.vx=stride/cycle;p.x+=p.vx;p.stepClock+=p.vx/s.speed}
   if(guard){p.block=true;p.guardAge++}
   o.x=p.x+gap;p.shown=p.x;o.shown=o.x
   t++;motionTick();poseRig(H,r,p,o)
  }
  for(let i=0;i<(walk?cycle*2:20);i++)pose()
  if(name.length===1)attack(p,name)
  if(name==='hit')halt(p,17)
  if(name==='defeat'){practice=false;p.hp=0}
  if(name.startsWith('combo')){
   const route=s.combos[Number(name.at(-1))]
   p.path=route.keys.slice(0,-1);attack(p,route.keys.at(-1),route)
  }
  const span=loop?(walk?cycle:Math.round(2*Math.PI/(.045+(id%5)*.002))):
    p.atk?p.atk.total:name==='jump'?Math.ceil(2*s.jump/.87)+1:name==='dash'?s.dash+1:name==='defeat'?40:20
  const beats=p.atk?[...p.atk.beats]:[]
  for(let j=0;j<=span;j++){
   p.initialX=p.x;o.initialX=o.x
   if(j&&!loop&&name!=='defeat')step(p,o,{},j===1?(name==='jump'?{' ':true}:name==='dash'?{arrowup:true}:{}):{})
   pose()
   if(beats.includes(j)&&p.atk?.age!==j)throw Error('Strike drift '+id+'/'+name)
   take(r.hero9.fit(p))
  }
  return {stride,span,loop,beats}
 }}
}
const reference=process.argv.includes('--reference')
const {T,api,H}=runtime(reference?s=>s:instrument,driver)
const labels=['idle','walk','guard','jump','a','s','d','e','f','hit','dash','defeat','combo0','combo1','far']
// Independent geometry baseline: run the original solver through the last
// cloth and face operation, without exposing intermediate transforms.
function referenceMesh(id){
 const src=api.source(id),r=api.forgeWarrior(H,id)
 r.hero9=api.makeHero9(T,r,src,[])
 const output=[],every=13
 function int(x){const b=Buffer.alloc(4);b.writeInt32LE(x);output.push(b)}
 int(src.n);int(every)
 for(const clip of [0,1,2,3,4,5,6,8,10,12,13]){
  const poses=[]
  const {span,beats}=api.run(H,r,true,labels[clip],()=>{
   const vertices=r.hero9.mesh.geometry.attributes.position.array
   const points=[]
   for(let i=0;i<vertices.length;i+=3*every)points.push(vertices[i],vertices[i+1],-vertices[i+2])
   poses.push(Buffer.from(Float32Array.from(points).buffer))
  })
  let tick=beats[0]??Math.floor(span*.5)
  int(clip);int(tick);int(span);output.push(poses[tick])
 }
 const dir=path.resolve(__dirname,'../../Unity/Logs/WindowsReference')
 fs.mkdirSync(dir,{recursive:true});fs.writeFileSync(path.join(dir,id+'.bin'),Buffer.concat(output))
 console.log('Reference fighter',id)
}
function bake(id){
 const parts=[],int=n=>{const buf=Buffer.alloc(4);buf.writeInt32LE(n);parts.push(buf)}
 function floats(a){int(a.length);parts.push(Buffer.from(Float32Array.from(a).buffer))}
 const src=api.source(id),n=src.joints.length,r=api.forgeWarrior(H,id)
 r.hero9=api.makeHero9(T,r,src,[])
 const sockets=[r.limbs.find(l=>l.sign===1).hand,r.limbs.find(l=>l.sign===-1).hand,r.weapon,r.hasShield?r.shield:null]
 const classic=r.hero9.movable.filter(b=>b.children.some(m=>m.geometry?.attributes.pigment))
 const unit=new T.Vector3(1,1,1),tmp=new T.Matrix4()
 int(0x32525747);int(n);int(classic.length)
 const map=src.joints.map(([name,x],i)=>/Hand/.test(name)?src.joints.findIndex(j=>j[0]===(name.startsWith('Left')?'LeftForeArm':'RightForeArm')):/headfront|HeadTop/.test(name)?src.joints.findIndex(j=>j[0]==='Head'):/^Bone_0(?:06|12)$/.test(name)?src.joints.findIndex(j=>j[0]===(x>0?'Left':'Right')+'ToeBase'):i)
 const unique=[...new Set(map)]
 floats(map.map(i=>unique.indexOf(i)))
 const width=12*(unique.length+4+66+18)+12*2+5+classic.length*10
 int(width)
 let total=0,first=true
 for(const cap of [true,false])for(const label of labels){
  const frames=[]
  const {span,loop,stride}=api.run(H,r,cap,label,mats=>{
   const {M0,M1,flex,rise,lift,pivot,list,full}=r.lower
   if(first){
    first=false;floats(list);int(+full);floats(pivot.toArray())
    for(const arm of r.arcs)floats(arm.data)
    const f=r.fiberData;floats(f?.roots||[]);floats(f?.tex||[]);floats(f?.attr||[])
   }
   let at=0;const frame=new Int16Array(width)
   const put=v=>{const q=Math.round(v*8192);if(!Number.isFinite(q)||Math.abs(q)>32767)throw Error(label+' '+at+' value '+v);frame[at++]=q}
   const vec=v=>{put(v.x);put(v.y);put(v.z)}
   const matrix=(a,k)=>{for(let c=0;c<16;c+=4){put(a[k+c]);put(a[k+c+1]);put(a[k+c+2])}}
   for(const j of unique)matrix(mats,j*16)
   for(const t of sockets)matrix((t?tmp.compose(t.position,t.quaternion,unit):tmp.identity()).elements,0)
   for(const m of [M0,M1])for(let j=0;j<=128;j+=4)matrix(m,j*16)
   put(flex);put(rise);vec(lift)
   for(const a of r.arcs){
    for(let j=0;j<=32;j+=4)matrix(a.rotations,j*16)
    vec(a.elbow);vec(a.u);vec(a.v);put(a.D);put(a.E);put(a.flex)
   }
   for(const b of classic){vec(b.position);vec(b.quaternion);put(b.quaternion.w);vec(b.scale)}
   assert.equal(at,width);frames.push(frame)
  })
  int(span);int(Math.round(stride*1e4))
  // Bring periodic secondary motion back to the initial state gradually.
  // Keep a separate end sample: delta coding mutates each destination in place.
  if(loop){
   const window=Math.min(14,Math.floor(span*.35))
   for(let j=span-window+1;j<span;j++){
    const t=(j-span+window)/window,weight=t*t*(3-2*t)
    for(let k=0;k<width;k++){
     const diff=frames[0][k]-frames[span][k]
     if(Math.abs(diff)<8192)frames[j][k]+=Math.round(weight*diff)
    }
   }
   frames[span]=frames[0].slice()
  }
  const initial=frames[0].slice()
  // Delta coding is lossless in 16-bit modular arithmetic.
  for(let j=span;j>0;j--)for(let k=0;k<width;k++)frames[j][k]-=frames[j-1][k]
  assert.deepEqual(frames[0],initial)
  if(loop){
   const last=initial.slice()
   for(let j=1;j<=span;j++)for(let k=0;k<width;k++)last[k]+=frames[j][k]
   assert.deepEqual(last,initial,'Loop seam '+label)
  }
  for(const frame of frames)parts.push(Buffer.from(frame.buffer))
  total+=frames.length
 }
 const file=path.join(out,'Performance'+id+'.bytes')
 const zipped=gzipSync(Buffer.concat(parts),{level:6})
 if(process.argv.includes('--check'))assert(fs.readFileSync(file).equals(zipped),file)
 else fs.writeFileSync(file,zipped)
 console.log('fighter',id,'frames',total,'sections',classic.length,'bytes',zipped.length)
}
const ids=process.argv.slice(2).filter(x=>!x.startsWith('--')).map(Number)
for(const id of ids.length?ids:Array.from({length:20},(_,i)=>i))(reference?referenceMesh:bake)(id)
