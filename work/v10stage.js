// Real-time 3D fighters are composited over the hand-painted valley. Gameplay
// is simulated in its own fixed time step and is independent of the renderer.
let forge=null,modelView=false,modelAngle=-.53,modelPause=0,modelDrag=null,modelActor=null,quality3=1920,subframe=0
let modelZoom=0,modelPose=0,viewBlend=null
let studioMode=0,previewLoop=false,previewMove='d',nextDemo=0,lastTake=null
let available3=typeof THREE!=='undefined'&&(typeof WebGL2RenderingContext!=='undefined'||typeof WebGLRenderingContext!=='undefined')
let show3=available3
const displayHeights=[233,211,244,219,244,200,244,244,205,212,229,205,226,186,203,244,240,229,187,244]
// Individual review angles avoid looking down a weapon or into a shield.
function viewAngle(i,z){
 return [
  [-.53,-.51,-.97,-.76,-.53,-.53,-.95,.32,.11,-.53,-.53,-.53,-.23,-.29,-.18,-.53,-.53,-.53,-.53,-.07],
  [-.76,-.76,-1.14,-1.04,-.76,-.76,-.95,.31,-1.06,-.76,-.76,-.76,-.23,-.29,-.18,-.67,-.76,-.76,-.76,-1.11],
  [-.84,-1,-1.28,-1.19,-1.1,-.89,-1.11,-1.47,-1.1,-.95,-1.11,-1.11,-1.17,-1.51,-1.17,-1.33,-1.11,-1.11,-1.11,-1.17]
 ][z][i]
}
function turnOff3(err){
 available3=show3=modelView=false
 if(err)console.warn('Using illustrated fighters.',err)
}
function getStage3(){
 if(forge)return forge
 if(!available3)return null
 try{
  const T=THREE,canvas=document.createElement('canvas')
  const renderer=new T.WebGLRenderer({canvas,alpha:true,antialias:true,powerPreference:'high-performance',preserveDrawingBuffer:false})
  renderer.setClearColor(0,0)
  let restoreModels=false
  canvas.addEventListener('webglcontextlost',e=>{
   e.preventDefault()
   restoreModels=show3
   onblur()
   turnOff3()
   if(typeof warmIllustrations10==='function')warmIllustrations10()
  })
  canvas.addEventListener('webglcontextrestored',()=>{
   // Reuse the renderer rebuilt by Three. Do not leak the old context,
   // dispose the active players or silently unpause a match on restore.
   if(forge?.canvas!==canvas)return
   forge.displayed=null
   available3=true
   show3=restoreModels
   resetClock10()
  })
  const camera=new T.OrthographicCamera(-640,640,360,-360,20,3000)
  camera.position.z=1500
  const scene=new T.Scene(),models=new Map(),H=makeForge(T)
  function model(id){
   if(!models.has(id)){
    const r=forgeWarrior(H,id)
    models.set(id,r)
    if(models.size>3){
     const first=models.keys().next().value
     let old=models.get(first)
     old.root.removeFromParent()
     old.root.traverse(o=>{if(o.isMesh)o.geometry.dispose()})
     old.hero9?.dispose();old.material.dispose();models.delete(first)
    }
   }
   const r=models.get(id);models.delete(id);models.set(id,r)
   return r
  }
  let sun=null
  if(renderer.capabilities?.isWebGL2){
    const eye=new T.OrthographicCamera(-790,790,411,-411,815,2300)
    eye.position.set(0,1260,910);eye.lookAt(0,0,0);eye.updateMatrixWorld()
    const target=new T.WebGLRenderTarget(1536,800,{depthBuffer:true,stencilBuffer:false})
    target.depthTexture=new T.DepthTexture(1536,800,T.UnsignedIntType)
    const basis=new T.Matrix4().multiplyMatrices(eye.projectionMatrix,eye.matrixWorldInverse)
    const onlyDepth=new T.MeshDepthMaterial({side:T.DoubleSide,colorWrite:false})
    const contact=new T.WebGLRenderTarget(1280,720,{depthBuffer:true,stencilBuffer:false})
    contact.depthTexture=new T.DepthTexture(1280,720,T.UnsignedIntType)
    sun={eye,target,basis,onlyDepth,contact}
  }
  forge={renderer,canvas,camera,scene,H,model,sun}
  return forge
 }catch(e){turnOff3(e);return null}
}
function setFraming(f,rig,preview){
 const {camera,sun,H}=f
 let x=0,y=0,z=1
 if(preview){
  const h=rig.root.scale.y
  if(modelZoom){
    const head=rig.head.getWorldPosition(new H.T.Vector3())
    const chest=rig.chest.localToWorld(new H.T.Vector3(0,.27,.04))
    if(rig.hero9?.mesh.visible){
      const [a,b,c,d,e]=eyes10[rig.id],q=rig.head.quaternion
      const src=rig.hero9.frameJoints,top=src.find(v=>v[0]==='Head')[2]
      const mid=clamp((src.find(v=>v[0]==='LeftArm')[2]+src.find(v=>v[0]==='RightArm')[2])*.5-.461,.865,.968)
      const pt=new H.T.Vector3((a+b)*.0005,c*.001-clamp(top,mid+.563,mid+.624)-.117,(d+e)*.0005-src.find(v=>v[0]==='Head')[3]-.024)
      head.copy(rig.head.localToWorld(pt))
    }
    const focus=modelZoom===2?head:chest.lerp(head,.36)
    z=(modelZoom===2?1210:493)/h
    x=focus.x+8/z;y=focus.y-(modelZoom===2?34:12)/z
  }
  if(!viewBlend||viewBlend.id!==rig.id)viewBlend={id:rig.id,x,y,z,t}
  const w=1-Math.pow(modelZoom===2?.65:.74,clamp(t-viewBlend.t,0,6))
  x=viewBlend.x=mix5(viewBlend.x,x,w);y=viewBlend.y=mix5(viewBlend.y,y,w);z=viewBlend.z=mix5(viewBlend.z,z,w)
  viewBlend.t=t
 }
 camera.position.set(x,y,1500)
 camera.zoom=z
 camera.updateProjectionMatrix()
 camera.updateMatrixWorld()
 if(sun){
  const {eye,basis}=sun
  // Pivot the actual shadow map around the subject when changing portrait
  // lights. The fixed gameplay camera keeps its original overhead sun.
  if(preview||arenaIndex){
   const [a,b,c]=preview?[[.61,.63,.68],[-.31,.57,.83],[-.83,.26,.35]][studioMode]:venueLights[arenaIndex]
   const d=1550/Math.hypot(a,b,c)
   eye.position.set(x+d*a,y+d*b,d*c)
  }else eye.position.set(0,1260,910)
  eye.lookAt(x,y,0)
  eye.zoom=preview?Math.max(1,Math.min(4.5,.9*z)):1
  eye.updateProjectionMatrix();eye.updateMatrixWorld()
  basis.multiplyMatrices(eye.projectionMatrix,eye.matrixWorldInverse)
 }
}
// Rigs occupy an orthographic strip. Solve against the opponent after both
// skeletons have been posed. A translation along the optical axis keeps both
// planted feet, projected reach, hit timing and the fighting plane unchanged.
function matchDepth(a,b,time){
 if(abs(a.root.position.x-b.root.position.x)>550){a.depthState=null;return}
 const old=a.depthState
 const dt=old&&old.target===b.secondaryActor&&old.actor===a.secondaryActor?clamp(time-old.time,0,6):50
 const preferred=dt===50?0:old.delta*Math.pow(.84,dt)
 const excluded=[]
 function test(attacker,other,sign){
  const h=other.root.scale.y,s=attacker.root.scale.y
  const points=[]
  function volume(g,x,y,z,radius){
   const m=g.matrixWorld.elements
   points.push([m[0]*x+m[4]*y+m[8]*z+m[12],m[1]*x+m[5]*y+m[9]*z+m[13],m[2]*x+m[6]*y+m[10]*z+m[14],h*radius])
  }
  volume(other.head,0,-.015,0,.156)
  volume(other.chest,0,.547,0,.102)
  volume(other.chest,0,.38,0,.17)
  volume(other.chest,0,.203,0,.152)
  volume(other.waist,0,.005,0,.169)
  for(const L of other.limbs){
   volume(L.arm,0,-.015,0,.109)
   volume(L.arm,0,-.17,0,.087)
   volume(L.lower,0,0,0,.081)
   volume(L.lower,0,-.167,0,.073)
   volume(L.hand,0,0,0,.071)
   for(let k=0;k<3;k++){
    volume(L.thigh,0,-.093-.141*k,0,.107-.009*k)
    volume(L.shin,0,-.051-.144*k,0,.084-.009*k)
   }
   volume(L.foot,0,0,0,.086)
  }
  function probe(g,x,y,z,radius){
   const m=g.matrixWorld.elements
   const X=m[0]*x+m[4]*y+m[8]*z+m[12],Y=m[1]*x+m[5]*y+m[9]*z+m[13],Z=m[2]*x+m[6]*y+m[10]*z+m[14]
   for(const p of points){
    const R=radius*s+p[3],d=p[0]-X
    if(Math.abs(d)>=R)continue
    const q=R*R-d*d-(p[1]-Y)**2
    if(q<=0)continue
    const mid=(p[2]-Z)*sign,half=Math.sqrt(q)+.3
    excluded.push([mid-half,mid+half])
   }
  }
  for(const v of (attacker.throwing&&attacker.throwHull||attacker.gear.hull))probe(attacker.weapon,v[0],v[1],v[2],v[3])
  if(attacker.arrow?.visible)for(let j=0;j<15;j++)probe(attacker.arrow,.056*j,0,0,.022)
  for(const k of attacker.strings)for(let j=-5;j<=5;j++)probe(k,0,j*.1,0,.015)
  const span=attacker.gear.shieldRadius
  if(span){
   const ht=attacker.id===6?.5:attacker.id===7?.56:span
   for(let j=-3;j<=3;j++){
    const width=span*(attacker.id===6?1:attacker.id===7?1-(j/3)**2:Math.sqrt(1-(j/3)**2))
    const count=Math.ceil(width/.143)
    for(let k=-count;k<=count;k++)probe(attacker.shield,k*width/(count||1),j*ht/3,.022,.102)
   }
  }
 }
 test(a,b,1);test(b,a,-1)
 // Project the damped depth back out of the union of forbidden intervals.
 // Retain the preceding side near ties so weapon edges cannot flicker.
 let delta=preferred
 if(excluded.length){
  excluded.sort((p,q)=>p[0]-q[0])
  let l=excluded[0][0],r=excluded[0][1]
  for(let i=1;i<=excluded.length;i++){
   if(i<excluded.length&&excluded[i][0]<=r){r=Math.max(r,excluded[i][1]);continue}
   if(l<preferred&&preferred<r){
    delta=preferred-l+(preferred>1?10:0)<r-preferred+(preferred< -1?10:0)?l:r
    break
   }
   if(i<excluded.length){l=excluded[i][0];r=excluded[i][1]}
  }
 }
 a.depthState={actor:a.secondaryActor,target:b.secondaryActor,delta,time}
 a.root.position.z+=delta*.5;b.root.position.z-=delta*.5
 if(abs(delta)>.00001){a.root.updateMatrixWorld(true);b.root.updateMatrixWorld(true)}
}
function render3(list,preview=false){
 const f=getStage3()
 if(!f)return false
 try{
  const {scene,renderer,canvas,camera,H,model}=f
  const width=preview?stage.width:Math.min(stage.width,quality3)
  if(canvas.width!==width)renderer.setSize(width,width*9/16,false)
  scene.clear()
  const rigs=[]
  // Reuse the last displayed subframe during pause, including cloth inertia,
  // the grip and the pair's resolved depth. A fresh match has new actors.
  const hold=!preview&&pause&&f.displayed?.every((actor,j)=>actor===list[j])
  for(const [i,p] of list.entries()){
   const r=model(p.id),other=list[1-i]
   const fraction=preview?subframe:mode==='fight'&&!pause&&!freeze?subframe:0
   const stepX=fraction*clamp((p.shown??p.x)-(p.previousX??p.x),-8,8)
   const x=preview?629:sx((p.shown??p.x)+stepX),ground=preview?576:floorY+p.dir*4
   const y=ground+(preview?0:Math.min(0,p.y+fraction*p.v))
   const height=(preview?Math.min(238,Math.max(219,displayHeights[p.id]))*.982:197)*styles[p.id].stature
   if(!hold){
    r.root.position.set(x-640,360-y,p.dir*9)
    r.root.scale.set(p.dir*height,height,height)
    r.root.rotation.set(preview?(modelZoom===2?-.089:.038):.023,preview?modelAngle:-.033*p.dir,0,'XYZ')
   }
   scene.add(r.root)
   const u=r.material.uniforms
   u.useShade.value=f.sun&&width>=1280?1:0
   u.armory.value=preview?1:0
   u.studio.value=preview?studioMode:0
   u.useContact.value=f.sun&&width>1280?1:0
   if(u.useContact.value)u.contactMap.value=f.sun.contact.depthTexture
   if(u.useShade.value){u.sunMap.value=f.sun.target.depthTexture;u.sun.value=f.sun.basis}
   // Presentation can progress between physics ticks on high-refresh displays.
   // Never mutate the combat state or move past the next contact during hit stop.
   const drawInfo=fraction?{...p,actorRef:p,phaseOffset:fraction,shown:(p.shown??p.x)+stepX,y:y-ground,atk:p.atk?{...p.atk,age:p.atk.age+fraction*(preview?.58:1)}:null}:p
   if(!hold)poseRig(H,r,drawInfo,other)
   if(!hold||!r.hero9)updateHero9(H,r,drawInfo)
   if(preview)lastTake=r.capture
   u.environment.value=preview?0:arenaIndex
   u.courtyard.value=f.land?.atlas[arenaIndex]||null
   u.reflectivity.value=f.land&&!preview?1:0
   u.stains.value.set(...woundChannels(p,preview))
   u.integrity.value=preview?1:(p.armorHP??100)*.01
   u.flush.value=Math.max(r.effort,r.expression?.pain||0)
   r.root.updateMatrixWorld(true)
   rigs.push(r)
   const flare=p.atk?.kind==='f'||p.atk?.finish||p.armor
   if(flare)glow(x,y-162,180,229,colors[p.id]+'40')
   if(!preview){
    for(const L of r.limbs){
     const foot=L.foot.getWorldPosition(new H.T.Vector3())
     const diff=abs(360-foot.y-ground+15)
     c.save();c.globalAlpha=clamp(1-diff/61,0,1)
     glow(640+foot.x+p.dir*7,ground,52,9,'#010203ed');c.restore()
    }
   }
  }
  if(!preview&&!hold&&rigs.length===2)matchDepth(rigs[0],rigs[1],t+(mode==='fight'&&!pause&&!freeze?subframe:0))
  f.displayed=preview?null:list.slice()
  setFraming(f,rigs[0],preview)
  for(const r of rigs)r.material.uniforms.zoom.value=camera.zoom
  if(f.sun&&width>=1280){
   scene.overrideMaterial=f.sun.onlyDepth
   renderer.setRenderTarget(f.sun.target)
   renderer.render(scene,f.sun.eye)
   if(width>1280){
    renderer.setRenderTarget(f.sun.contact)
    renderer.render(scene,camera)
   }
   renderer.setRenderTarget(null)
   scene.overrideMaterial=null
  }
  renderer.render(scene,camera)
  c.save()
  if(preview){
   c.beginPath();c.rect(344,90,620,505);c.clip()
  }
  if(!preview)groundMirror(canvas)
  c.imageSmoothingQuality='high'
  c.drawImage(canvas,0,0,1280,720)
  for(const [i,r] of rigs.entries())trail3(r,list[i],H,preview)
  c.restore()
  return true
 }catch(e){turnOff3(e);return false}
}
function trail3(r,p,H,preview){
 if(bladeWake(r,p,H,preview)||r.throwing)return
 if(preview&&forge.camera.zoom>1.02){r.trail=[];r.source=null;return}
 const a=p.atk
 if(!a){r.trail=[];r.source=null;return}
 let delta=Math.min(...a.beats.map(b=>Math.abs(b-a.age)))
 if(a.rangeCast){
   if(delta<=1&&p.id===2){
    let end=r.weapon.localToWorld(new H.T.Vector3(0,.078,.603))
    glow(640+end.x,360-end.y,42,24,'#ffc272')
   }
   return
 }
 if(r.source!==a){r.source=a;r.trail=[]}
 if(delta>6||!['d','f'].includes(a.kind)&&!a.finish){r.trail=[];return}
 if(r.prior!==t&&!freeze&&!pause){
  r.prior=t
  let end=r.weapon.localToWorld(new H.T.Vector3(...(r.gear.tip||[0,r.gear.length,0])))
  r.trail.push([640+end.x,360-end.y])
  if(r.trail.length>5)r.trail.shift()
 }
 c.save();c.globalCompositeOperation='lighter'
 for(let j=1;j<r.trail.length;j++){
  const [x,y]=r.trail[j-1],[X,Y]=r.trail[j]
  if(abs(X-x)+abs(Y-y)>212)continue
  c.globalAlpha=.12*j
  line(x,y,X,Y,colors[p.id],2.3*j);line(x,y,X,Y,white,j*.42)
 }
 c.restore()
}
function graphicButton(x,y,w,key,label,hot=false){
 if(typeof armoryButton9==='function')return armoryButton9(x,y,w,key,label,hot)
 const hover=area(x,y,w,34,key)
 rect(x,y,w,34,hover?'#35404b':'#0b121de8')
 border(x,y,w,34,hover?white:hot?'#b08a55':'#6c7076',1)
 cap(key==='arrowleft'?'←':key==='arrowright'?'→':key.toUpperCase(),x+18,y+17,22,hover||hot,gold,21)
 word(label,x+38,y+16.7,14,hot?gold:white,'left',660,.55,false,w-47)
}
function handleView(k){
 if(['h','j','x'].includes(k)){roomKey(k);return}
 if(k==='c'&&available3&&!pause){captureEnabled=!captureEnabled;return}
 if(modelView&&mode==='select'){
  if(k==='u'&&heritage9[pick]){if(originals9.has(pick))originals9.delete(pick);else originals9.add(pick);return}
  if(k==='n'){studioMode=(studioMode+1)%3;return}
  if(k==='r'){previewLoop=!previewLoop;if(previewLoop&&!modelActor?.atk)demoAttack(previewMove);return}
  if(k==='z'||k.startsWith('zoom')){
    modelZoom=k==='z'?(modelZoom+1)%3:+k.slice(-1)
    modelAngle=viewAngle(pick,modelZoom)
    modelPause=t+170;modelDrag=null
    return
  }
  if(k==='k'){previewLoop=false;modelPose=(modelPose+1)%3;return}
 }
 if(practice&&(mode==='intro'||mode==='fight')){
  if(k==='b')trainBlock=!trainBlock
  if(k==='l'||k==='-')trainSlow=!trainSlow
 }
 if(k==='g'){
  if(!available3)return
  show3=!show3;modelView=false
  if(forge&&!pause)forge.displayed=null
  if(show3)getStage3()
 }else if(k==='v'&&mode==='select'&&available3){
  modelView=!modelView
  modelActor=null;modelAngle=-.53;modelPause=t+95;modelPose=modelZoom=0;viewBlend=null;previewLoop=false;lastTake=null
  if(modelView)getStage3()
 }
}
addEventListener('keydown',e=>{
 if(e.ctrlKey||e.metaKey||e.altKey||e.repeat)return
 let k=e.key.toLowerCase()
 if(['h','j','x'].includes(k)||k==='g'||k==='v'||k==='c'||practice&&(k==='b'||k==='l'||k==='-')||modelView&&['z','k','n','r','u'].includes(k)){e.preventDefault();handleView(k);return}
 if(!modelView)return
 if(['escape','enter','t'].includes(k))modelView=false
 if(['a','s','d','f','e'].includes(k))demoAttack(k)
})
function demoAttack(k){
 if(!modelActor)return
 const p=modelActor,style=styles[p.id],spec=k==='e'?style.distance:k==='f'?style.special:style.normals[k]
 const beats=k==='f'?spec.beats:[spec.hit]
 p.atk={kind:k,hit:beats[0],age:0,def:spec,beats,rangeCast:k==='e'||style.ranged&&(k==='d'||k==='f'),poses:k==='f'?spec.poses:[spec.pose],total:beats.at(-1)+spec.recovery}
 p.startT=t
 previewMove=k;nextDemo=t+Math.ceil(p.atk.total/.58)+36
}
stage.addEventListener('pointerdown',e=>{
 if(!modelView||cursor(e)||e.button!==0)return
 modelDrag={x:e.clientX,angle:modelAngle}
 stage.setPointerCapture?.(e.pointerId)
})
stage.addEventListener('pointermove',e=>{
 if(modelView&&modelDrag){
  modelAngle=modelDrag.angle+(e.clientX-modelDrag.x)/111
  modelPause=t+530
 }
})
for(let type of ['pointerup','pointercancel','lostpointercapture'])stage.addEventListener(type,()=>{modelDrag=null})
function collection(){
 const s=styles[pick]
 let p=modelActor
 if(!p||p.id!==pick){
   modelActor=p=make(pick,0,1);modelAngle=viewAngle(pick,modelZoom)
   modelPause=t+153;modelDrag=null
   nextDemo=t+18
 }
 if(previewLoop&&!p.atk&&t>=nextDemo)demoAttack(previewMove)
 if(p.atk){p.atk.age=(t-p.startT)*.58;if(p.atk.age>=p.atk.total)p.atk=null}
 if(!modelDrag&&!modelZoom&&t>modelPause)modelAngle+=.0053*clamp(t-(p.lastT??t),0,5)
 const elapsedDemo=clamp(t-(p.lastT??t),0,5)
 p.lastT=t
 p.block=!p.atk&&modelPose===2
 p.move=!p.atk&&modelPose===1?1:0
 p.vx=p.move*s.speed*.89
 if(p.move){p.shown=(p.shown||0)+p.vx*elapsedDemo;p.stepClock+=elapsedDemo*.89}
 layer('displayRoom',arenaIndex,0,0,1280,720,()=>{
  c.drawImage(venuePhoto(),0,0,1280,720)
  rect(0,0,1280,720,gradient(0,0,0,720,'#040a12f7','#090e19b6','#0a162092','#0c1521cc','#050811'))
  rect(0,0,1280,720,gradient(0,0,1280,0,'#05080fef','#03091477','#060b1400','#0309145f','#05080fe2'))
  glow(634,371,371,342,'#ffdeaa2f')
  rect(0,87,1280,572,gradient(0,0,1280,0,'#04081198','#050a1377','#060b1400','#0408154f','#040811b3'))
  rule(39,86,1202)
 })
 embers(true)
 if(studioMode===1){
  rect(0,88,1280,565,gradient(0,88,0,653,'#0a121fea','#293a4afa','#0b111afc'))
  glow(642,304,416,408,'#aec5cc45')
 }else if(studioMode===2){
  rect(0,88,1280,565,'#0c0909e8')
  glow(546,299,347,396,'#bb5e3248')
 }
 word('ARMORY',640,46,32,white,'center',700,4,true)
 graphicButton(41,28,166,'v','BACK TO ROSTER')
 graphicButton(1059,28,184,'g',show3?'3D FIGHTERS':'2D FIGHTERS',show3)
 drawLoadout(s,p)
 if(modelZoom===0)glow(620,579,210,27,'#02040ce6')
 render3([p],true)
 if(modelZoom){
  rect(344,90,620,505,gradient(0,90,0,595,'#080c1660','#0a0c1200','#080c1200','#05091000','#070c1699'))
  rect(344,90,620,505,gradient(344,0,964,0,'#090c1790','#090c1700','#090c1700','#090c1700','#090c1790'))
 }
 for(const x of [344,964])for(const y0 of [90,595]){
   line(x,y0,x+(x===344?22:-22),y0,'#b99765bf',1.5)
   line(x,y0,x,y0+(y0===90?20:-20),'#b99765bf',1.5)
 }
 graphicButton(1007,513,208,'k',['POSE   /   IDLE','POSE   /   WALK','POSE   /   GUARD'][modelPose],modelPose!==0)
 graphicButton(1007,554,208,'n',['LIGHT   /   DAY','LIGHT   /   STUDIO','LIGHT   /   FIRE'][studioMode],studioMode!==0)
 graphicButton(1007,595,208,'r',previewLoop?'LOOP   /   '+previewMove.toUpperCase():'REPEAT MOVE',previewLoop)
 if(heritage9[pick])graphicButton(803,28,226,'u',originals9.has(pick)?'CLASSIC MODEL':'DETAILED MODEL',!originals9.has(pick))
 graphicButton(46,559,273,'c',captureEnabled?'MOTION CAPTURE   ON':'MOTION CAPTURE   OFF',captureEnabled)
 const recording=lastTake&&captureEnabled
 word(recording?'CMU  '+lastTake.id+'    /    '+lastTake.label:'Fighter animation only',48,615,15,recording?aqua:muted,'left',610,.5,false,281)
 if(p.atk){
   rect(48,634,265,2,'#cfa97244')
   rect(48,634,265*clamp(p.atk.age/p.atk.total,0,1),2,gold)
   for(const b of p.atk.beats)diamond(48+265*b/p.atk.total,635,3,gold)
 }
 cap('Z',464,620,25,false,gold,24)
 for(let j=0;j<3;j++){
  const x=489+117*j,hot=area(x,605,113,31,'zoom'+j),sel=j===modelZoom
  rect(x,605,113,31,sel?'#dcbd86':hot?'#26323f':'#0b121ded')
  border(x,605,113,31,sel?'#ffe0a7':'#665e53')
  word(['FULL BODY','ARMOR','FACE'][j],x+56,620,13,sel?ink:white,'center',740,1)
 }
 word('DRAG TO ROTATE',1139,673,13,gold,'center',680,1.9)
 graphicButton(47,656,132,'arrowleft','PREVIOUS')
 graphicButton(194,656,115,'arrowright','NEXT')
 word('Enter   Start match       /       T   Practice       /       Esc   Roster',640,675,16,white,'center',590,.4)
}
