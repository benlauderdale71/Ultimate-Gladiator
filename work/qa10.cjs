// Node v10 regression & smoke tests. Runs gameplay in the delivered script with a canvas stub.
// node work/qa10.cjs [--modules | path/to/assembled.html] [--quick] [--verbose] [--no3d | --scene-only | --rig-only | --heroes-only | --lenses-only]
// Animation checks run directly on the assembled browser script and Three bundle.
// Only the outbound draw command and browser/audio APIs are simulated.
// --modules loads the current spec and combat modules with a minimal fixed-step shell.
// --legacy omits the new capture and hair tests for a v0.6 baseline.
// By default all ordered pairs are played to a result and rematch; --quick plays 20.
// --require-full checks for all 20 upgraded rigs. --no-decode skips the optional
// sharp pixel checks while retaining header, dimension and content checks.
// --models=1,3 selects live model probes without filtering embedded asset checks.
const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict'),crypto=require('node:crypto')
const args=process.argv.slice(2),quick=args.includes('--quick'),verbose=args.includes('--verbose')
const target='outputs/Gladiators-Bloodlines-of-War-v0.10.html',read=f=>fs.readFileSync(f,'utf8'),legacy=args.includes('--legacy')
const modules=args.includes('--modules')
const rigOnly=args.includes('--rig-only')
const heroesOnly=args.includes('--heroes-only')
const lensesOnly=args.includes('--lenses-only')
const sceneOnly=args.includes('--scene-only')||heroesOnly||lensesOnly
assert(!(heroesOnly&&lensesOnly),'incompatible scene filters')
assert(!((rigOnly&&sceneOnly)||((rigOnly||sceneOnly)&&(modules||args.includes('--no3d')))),'incompatible test filters')
const file=modules?'--modules':args.find(a=>!a.startsWith('--'))||target
const html=modules?'':read(file), sha256=modules?null:crypto.createHash('sha256').update(html).digest('hex'), images={},n=20, ranged=new Set(),ids=Array.from({length:n},(_,k)=>k)
const motionStart=26, motionCount=7, assetCount=motionStart+motionCount
const motionId=i=>motionStart+Math.floor(i/3)
const cropKey=(id,xywh)=>[id,...xywh.slice(0,4)].join(',')
const starttime=Date.now()
function dataSize(bytes){
 const kind=bytes.toString('ascii',12,16)
 if(bytes.toString('ascii',1,4)==='PNG')return [bytes.readUInt32BE(16),bytes.readUInt32BE(20)]
 if(bytes.readUInt16BE(0)===0xffd8){
  for(let i=2;i+8<bytes.length;){
   if(bytes[i++]!==0xff)throw Error('invalid JPEG marker')
   const type=bytes[i++],length=bytes.readUInt16BE(i)
   if([0xc0,0xc1,0xc2].includes(type))return [bytes.readUInt16BE(i+5),bytes.readUInt16BE(i+3)]
   if(length<2)break
   i+=length
  }
  throw Error('unsupported JPEG')
 }
 assert.equal(bytes.toString('ascii',8,12),'WEBP','image must be WebP or PNG')
 assert.equal(bytes.readUInt32LE(4)+8,bytes.length,'truncated WebP')
 if(kind==='VP8X')return [bytes.readUIntLE(24,3)+1,bytes.readUIntLE(27,3)+1]
 if(kind==='VP8 ')return [bytes.readUInt16LE(26)&16383,bytes.readUInt16LE(28)&16383]
 if(kind==='VP8L'){const u=bytes.readUInt32LE(21);return [(u&16383)+1,(u>>14&16383)+1]}
 throw Error('Unsupported WebP '+kind)
}
for(const [tag] of html.matchAll(/<img\b[^>]*>/ig)){
 const id=/\bid=['"]?([a-z0-9_-]+)/i.exec(tag)?.[1],src=/base64,([a-z0-9+/=\s]+)/i.exec(tag)?.[1];if(!id||!src)continue
 const bytes=Buffer.from(src,'base64'),[width,height]=dataSize(bytes)
 assert(!images[id],'duplicate '+id)
 images[id]={width,height,hash:crypto.createHash('sha256').update(bytes).digest('hex'),bytes:bytes.length,data:bytes}
}
function moduleSources(){
 const src=k=>read(require('node:path').join(__dirname,'v10'+k+'.js'))
 return [src('base'),src('spec'),src('combat'), 'function render(){} function battleEvent(){}',"function frame(now){t++;if(!pause){const take=mode==='fight'&&!freeze;update();effects();if(take)tap={}}requestAnimationFrame(frame)}requestAnimationFrame(frame)"].join('\n')
}
const scripts=Array.from(html.matchAll(/<script\b([^>]*)>([\s\S]*?)<\/script>/ig),m=>({attr:m[1],body:m[2]}))
const embeddedMaps=new Map()
for(const {attr,body} of scripts){
 const entry=/\bid=['"]asset9-(\d+[anr])['"]/i.exec(attr)
 if(!entry)continue
 const id='hero'+entry[1],data=Buffer.from(body,'base64'),[width,height]=dataSize(data)
 assert(!images[id],'duplicate '+id)
 assert(/type=['"]application\/octet-stream['"]/.test(attr),'map marked executable '+id)
 const hash=crypto.createHash('sha256').update(data).digest('hex')
 images[id]={width,height,hash,bytes:data.length,data,packed:'asset9-'+entry[1],source:body}
 embeddedMaps.set(hash,id)
}
const isThree=s=>/\bid=['"]?three\b/i.test(s.attr)
const threeScript=scripts.find(isThree)?.body
const source=modules?moduleSources():scripts.filter(s=>!isThree(s)&&!/type=['"]?(?:application|text\/plain)/i.test(s.attr)).map(s=>s.body).join('\n')
const game=new vm.Script(source+'\n;this.getState=()=>({mode,round,players,wins,pick,rival,styles,names,roster,timer,pause,keys,mute,practice,freeze,poseFor,guideFor:typeof guideFor==="function"?guideFor:null,targets:typeof targets==="undefined"?[]:targets,atlas:typeof anchor==="undefined"?null:anchor,motion:typeof motion==="undefined"?null:motion})',{filename:file})
const noop=()=>{}
let pass=0,fail=0,pairs=0,rematches=0,totalFrames=0,comboRuns=0,labels=0,audioCount=0,draws=0,activeClass=''
const visualKeys=new Set(),motionKeys=new Set(),kindsSeen=new Set(),categories={}
let poseCells=0,extraCells=0
const rigStats={completed:0,scenes:0,depthPasses:0,sampled:0,triangleMin:null,triangleMax:0,meshMin:null,meshMax:0,movingMin:null,peakFootCm:0,peakHandCm:0,peakBladeDegrees:0}
const motionStats={face:0,blink:0,arm:0,thigh:0,waist:0,cape:0,shoulders:0,views:0,frames:0,peakMM:{}}
const pairStats={frames:0,adjusted:0,comparisons:0,separated:0,peakShift:0}
const captureStats={fighters:0,frames:0,weighted:0,changed:0,takes:{},actionCounts:{},maxDeltaMM:0,angularDelta:0}
const surfaceStats={face:0,eyes:0,hair:0,dynamicHair:0,detailVertices:0,minFiberVertices:null,peakFiberMM:0,peakLipMM:0,peakIrisMM:0}
const contactStats={shield:0,supportHand:0,wrist:0,elbows:0,maxElbowMM:0,maxWristDeg:0,axisError:0,shieldErrorMM:0}
const combatStats={range:0,dodges:0,guards:0,wear:0,blocked:0,misses:0,throws:0,impacts:0,projectiles:0,armors:[],eAttacks:[],cpuShots:[],counterplay:{},costs:[]}
// A scene can keep the entire simulated browser alive through its closures.
// Only membership is needed to prove a render, never strong references.
const samples=[],propUsers=new Set(),shownScenes=new WeakSet()
const poseMs=(group=samples)=>{
 const sorted=group.slice().sort((a,b)=>a-b)
 const p=v=>Math.round((sorted[Math.floor(v*sorted.length)]||0)*1000)/1000
 return {count:sorted.length,median:p(.5),p90:p(.9),p99:p(.99)}
}
function group(name){activeClass=name;categories[name]={passed:0,failed:0}}
function test(name,fn){
 if(rigOnly&&!activeClass.startsWith('3D geometry')&&!activeClass.startsWith('local face'))return
 if(sceneOnly&&name!=='bundled Three loads offline and fighter functions are present'&&!activeClass.startsWith('armory, scene'))return
 if(heroesOnly&&!/bundled Three|delayed hero maps|armory model toggle|landscape follows|lazy map/.test(name))return
 if(lensesOnly&&!/bundled Three|Armory full body|camera buttons|context loss during face/.test(name))return
 try{const data=fn();pass++;categories[activeClass].passed++;if(verbose)console.log('OK',name,data===undefined?'':JSON.stringify(data))}
 catch(e){fail++;categories[activeClass].failed++;if(fail<=36||verbose)console.log('FAIL',name,e.stack.split('\n').slice(0,6).join(' | '))}
}
function valid(...a){for(let x of a)if(typeof x==='number'&&!Number.isFinite(x))throw Error('invalid argument '+a.join(','))}
// Avoid a global proxy lookup for every Math function call during per-vertex
// updates. Older Node releases still use the ordinary isolated VM context.
function sandbox(globals,options){
 if(vm.constants?.DONT_CONTEXTIFY)
  return Object.assign(vm.createContext(vm.constants.DONT_CONTEXTIFY,options),globals)
 return vm.createContext(globals,options)
}
function setup(seed=42,paint=false,gl=null,beforeStart=null,oldImageAPI=false){
 let tick=0,next=null,events={},now=0,depth=0,observedCrop=null,manual=false
 const listen=(name,fn)=>(events[name]??=[]).push(fn)
 const rng=Object.create(Math);rng.random=()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296)
 const gradient=()=>({addColorStop:valid}),faceDraws=new Set(),sheetDraws=new Set(),textLog=new Set()
 const ctx=new Proxy({
  save(){++depth},restore(){if(--depth<0)throw Error('unpaired restore')},createLinearGradient:gradient,createRadialGradient:gradient,createConicGradient:gradient,
  createPattern:()=>({setTransform:noop}),getImageData:(x,y,w,h)=>({data:new Uint8ClampedArray(w*h*4),width:w,height:h}),createImageData:(w,h)=>({data:new Uint8ClampedArray(w*h*4),width:w,height:h}),
  fillText(s,...a){labels++;valid(...a);if(s==null||/undefined|NaN|SEKHMET|\uFFFD/i.test(String(s)))throw Error('bad text '+s);textLog.add(String(s))},
  measureText:s=>({width:String(s).length*8}),translate:valid,scale:valid,rotate:valid,lineTo:valid,moveTo:valid,ellipse:valid,fillRect:valid,arc:valid,bezierCurveTo:valid,quadraticCurveTo:valid,
  drawImage(img,...a){
   assert(img,'missing image');valid(...a);draws++
   if(!img.verified)return
   visualKeys.add(img.id)
   const id=Number(img.id.slice(3))
   if(id<n)sheetDraws.add(id);if(id>20&&id<motionStart)faceDraws.add(id)
   if(a.length===8){
    observedCrop=cropKey(id,a)
    if(id>=motionStart&&id<assetCount&&!manual)motionKeys.add(observedCrop)
    const [x,y,w,h]=a
    if(!(x>=-.001&&y>=-.001&&w>0&&h>0&&x+w<=img.width+.001&&y+h<=img.height+.001))throw Error('source crop outside asset '+JSON.stringify({id,width:img.width,height:img.height,x,y,w,h}))
   }
  }
 },{get:(obj,k)=>k in obj?obj[k]:noop})
 const stage={width:1920,height:1080,getContext:name=>name==='2d'?ctx:gl?.context||null,style:{},addEventListener:listen,focus:noop,remove:noop,setAttribute:noop,getBoundingClientRect:()=>({left:0,top:0,x:0,y:0,width:1280,height:720})}
 ctx.canvas=stage
 const nodes={stage,status8:{},progress8:{style:{}},again8:{hidden:true},help8:{},loading:{style:{},remove(){delete nodes.loading}}}
 const tagIds=Object.keys(images).length?Object.keys(images):Array.from({length:assetCount},(_,k)=>'art'+k)
 for(const id of tagIds){
  const {width,height}=images[id]||{width:1536,height:1024}
  nodes[id]={id,width,height,naturalWidth:width,naturalHeight:height,verified:!!images[id],complete:true,addEventListener:noop,decode:()=>Promise.resolve()}
  if(images[id]?.packed)nodes[images[id].packed]={textContent:images[id].source}
 }
 const liveUrls=new Map(),mapLoads=[]
 let serial=0
 function locate(bytes){
  const hash=crypto.createHash('sha256').update(bytes).digest('hex')
  const key=embeddedMaps.get(hash)
  assert(key,'image URL does not match an embedded map')
  return key
 }
 const imgURL={
  createObjectURL(blob){const key='blob:offline/'+(++serial);liveUrls.set(key,blob.key);return key},
  revokeObjectURL(key){assert(liveUrls.delete(key),'wrong object URL revoked')}
 }
 class InlineBlob{
  constructor(parts,options){
   assert.equal(options.type,'image/webp')
   assert.equal(parts.length,1)
   this.key=locate(parts[0])
  }
 }
 class InlineImage{
  set src(value){
   const key=liveUrls.get(value)||locate(Buffer.from(value.replace(/^data:image\/webp;base64,/,''),'base64'))
   this.ref=nodes[key];this.id=key;mapLoads.push(key)
   if(this.complete)this.onload?.()
   else this.ref.fireLoad=()=>this.onload?.()
  }
  get width(){return this.ref?.width||0}
  get height(){return this.ref?.height||0}
  get naturalWidth(){return this.ref?.naturalWidth||0}
  get naturalHeight(){return this.ref?.naturalHeight||0}
  get complete(){return !!this.ref?.complete}
  addEventListener(){}
  decode(){return {catch:noop}}
 }
 const soundProp=()=>({setValueAtTime:valid,linearRampToValueAtTime:valid,exponentialRampToValueAtTime:valid,value:0})
 const soundNode=()=>({frequency:soundProp(),gain:soundProp(),pan:soundProp(),detune:soundProp(),Q:soundProp(),playbackRate:soundProp(),connect:node=>node,start:(...a)=>{valid(...a);audioCount++},stop:valid,disconnect:noop})
 const audioClass=class{constructor(){this.sampleRate=24000;this.state='running';this.currentTime=1;this.destination=soundNode()}
  createOscillator(){return soundNode()}createGain(){return soundNode()} createBiquadFilter(){return soundNode()} createBufferSource(){return soundNode()} createStereoPanner(){return soundNode()}
  createBuffer(ch,sz,rate){valid(ch,sz,rate);return {getChannelData:()=>new Float32Array(sz)}}resume(){return Promise.resolve()}}
 const env=sandbox({console,stage,setTimeout:noop,Math:rng,atob,btoa,TextDecoder,TextEncoder,devicePixelRatio:1,innerWidth:1280,innerHeight:720,performance:{now:()=>now},requestAnimationFrame:f=>next=f,addEventListener:listen,
  document:{hidden:false,readyState:'complete',addEventListener:listen,body:{style:{}},hasFocus:()=>true,getElementById:id=>images[id]?.packed?null:nodes[id]||null,querySelector:id=>nodes[id.slice(1)]||stage,querySelectorAll:()=>tagIds.filter(id=>!images[id]?.packed).map(id=>nodes[id]),createElement:()=>({...stage})},
  navigator:{getGamepads:()=>[]},localStorage:{getItem:()=>null,setItem:noop},focus:noop,AudioContext:paint?audioClass:undefined,
  Image:class{constructor(){this.width=this.naturalWidth=1536;this.height=this.naturalHeight=1024;this.complete=true}addEventListener(){}decode(){return Promise.resolve()}},Path2D:class{constructor(){return ctx}}},{microtaskMode:'afterEvaluate'})
 env.window=env.self=env
 if(embeddedMaps.size){
  Object.assign(env,{Image:InlineImage,URL:imgURL,Blob:InlineBlob})
  if(oldImageAPI)vm.runInContext('delete Uint8Array.fromBase64',env)
 }
 if(gl)Object.assign(env,{THREE:gl.lib,WebGLRenderingContext:class{},WebGL2RenderingContext:class{}})
 if(beforeStart)beforeStart(nodes)
 game.runInContext(env)
 if(!paint)vm.runInContext('if(typeof render==="function")render=()=>{}',env)
 const state=env.getState
 function emit(type,key='',repeat=false){
  const code=key===' '?'Space':/^[a-z]$/.test(key)?'Key'+key.toUpperCase():/^\d$/.test(key)?'Digit'+key:key
  const evt={type,key,code,repeat,timeStamp:now,target:stage,preventDefault(){this.defaultPrevented=true},stopPropagation:noop}
  if(env['on'+type])env['on'+type](evt)
  for(const fn of events[type]||[])fn(evt)
  return !!evt.defaultPrevented
 }
 const down=k=>emit('keydown',k),up=k=>emit('keyup',k)
 function frame(count=1,hz=60){
  while(count--){
   if(!next)throw Error('animation frame loop ended')
   const f=next;next=null;totalFrames++;tick+=60/hz;now=tick*1000/60+.001;f(now)
   if(depth!==0)throw Error('unpaired canvas save '+depth)
  }
  return state()
 }
 function tap(k,ticks=1){down(k);if(ticks)frame(ticks);up(k)}
 function pointer(type,x,y,options={}){
  const evt={clientX:x,clientY:y,target:stage,preventDefault(){},button:0,pointerId:1,...options}
  for(const cb of events[type]||[])cb(evt)
 }
 function click(k,options={}){
  const target=state().targets.find(o=>String(o.k)===String(k))
  assert(target,'missing pointer target '+k)
  for(const type of ['pointermove','pointerdown','pointerup'])pointer(type,target.x+target.w/2,target.y+target.h/2,options)
  frame(6)
 }
 function until(fn,max=180){
  for(let r=0;r<max;r++){if(fn(state()))return r;frame()}
  throw Error('timeout in '+state().mode+' after '+max+' ticks. At '+tick+': '+state().players.map(p=>JSON.stringify({id:p.id,x:p.x,hp:p.hp,message:p.message,hits:p.hits,last:p.lastResult})))
 }
 function select(i=0,j=(i+1)%n,practice=false){
  assert.equal(state().mode,'select')
  for(let tr=0;tr<n&&state().pick!==i;tr++)tap('ArrowRight')
  for(let tr=0;tr<n&&state().rival!==j;tr++)tap('q')
  assert.equal(state().pick,i);assert.equal(state().rival,j)
  tap(practice?'t':'Enter');until(s=>s.mode==='fight')
  assert.equal(state().practice,practice);assert.deepEqual(Array.from(state().players,p=>p.id),[i,j])
  return state().players
 }
 function renderPose(p,pose){
  manual=true;observedCrop=null
  try{
   const drawCel=vm.runInContext('paintCel',env)
   drawCel(p,pose,640,583)
   assert.equal(depth,0)
   return observedCrop
  }finally{manual=false}
 }
 frame(2);assert.equal(state().mode,'select')
 return {down,up,emit,tap,click,pointer,frame,until,select,state,sheetDraws,faceDraws,textLog,renderPose,mapLoads,liveUrls,get n(){return tick},inspect:query=>vm.runInContext(query,env)}
}
function verify(s){
 for(const p of s.players){
  if(!(p.x>=0&&p.x<=1280&&p.hp>=0&&p.hp<=100&&p.energy>=0&&p.energy<=100&&Number.isFinite(p.y)&&Number.isFinite(p.v)))throw Error('invalid fighter state '+JSON.stringify([p.id,p.hp,p.x,p.y,p.v,p.energy]))
  if(!(p.guard>=0&&p.guard<=100&&p.guardLock>=0))throw Error('invalid guard state '+JSON.stringify([p.id,p.guard,p.guardLock]))
  if(!legacy&&!(p.armorHP>=0&&p.armorHP<=100&&Number.isFinite(p.rangeCD)&&p.rangeCD>=0))throw Error('invalid armor/cooldown '+JSON.stringify([p.id,p.armorHP,p.rangeCD]))
  for(const b of p.bolts)valid(b.x,b.y,b.dir,b.speed,b.angle,b.life,b.age)
  const pose=s.poseFor(p)
  if(!Number.isInteger(pose)||pose<0||pose>=16)throw Error('invalid pose '+pose)
 }
}

const meta=setup().state(),spec=meta.styles
spec.forEach((kit,i)=>{if(kit.ranged)ranged.add(i)})
assert(!spec[4].ranged&&!spec[17].ranged,'Melee loadout regression')
const heroIDs=ids.filter(i=>['a','n','r'].some(s=>images['hero'+i+s]))
const filterIDs=args.find(a=>a.startsWith('--models='))?.slice(9).split(',').map(Number)
const probeIDs=filterIDs||heroIDs
if(filterIDs)assert(filterIDs.length&&filterIDs.every(i=>heroIDs.includes(i)),'requested model missing from build')
const heroStats={}
if(args.includes('--require-full'))assert.deepEqual(heroIDs,ids,'incomplete detailed roster')
const byName=meta.roster.map(v=>v[0]),signature=[],normalProfile=[],travel=[],totalCpuWins=ids.map(()=>0)
group('roster & menu')
test('20 fighters, Viking, no mythological fighter',()=>{
 assert.equal(spec.length,n);assert.equal(new Set(byName).size,n)
 assert.match(byName[3],/viking/i);assert.doesNotMatch(byName.join(' '),/sekhmet/i)
 return byName
})
test('distinct styles, specials and gear represented',()=>{
 assert.equal(new Set(spec.map(kit=>kit.style)).size,n);assert.equal(new Set(meta.names).size,n)
 for(const kit of spec){
  assert(kit.prop||kit.weapon,'missing gear on '+kit.style)
  assert.equal(kit.moves.length,3);assert(kit.special.beats.length>0)
  assert.equal(kit.special.beats.length,kit.special.poses.length)
  assert.equal(kit.special.beats.length,kit.special.damage.length)
  assert(kit.special.beats.every((v,j,a)=>Number.isInteger(v)&&v>0&&(!j||v>a[j-1])))
  assert(kit.special.poses.every(v=>v>=0&&v<=11));assert(kit.special.damage.every(v=>Number.isFinite(v)&&v>0))
 }
})
test('40 unique combo keys and titles',()=>{
 const all=spec.flatMap(s=>s.combos)
 assert(spec.every(s=>s.combos.length===2))
 assert.equal(new Set(all.map(q=>q.keys)).size,40);assert.equal(new Set(all.map(q=>q.name)).size,40)
 for(const q of all)assert.match(q.keys,/^[asd]{3,4}$/)
 for(const s of spec){const [a,b]=s.combos;assert(!a.keys.startsWith(b.keys)&&!b.keys.startsWith(a.keys),'unreachable prefix '+a.keys+' '+b.keys)}
 assert.equal(all.filter(q=>q.keys.length===3).length,24)
 assert.equal(all.filter(q=>q.keys.length===4).length,16)
})
test('select all 20 using arrow keys and Q cycles 19 opponents',()=>{
 const g=setup()
 g.tap('m');assert(g.state().mute);g.tap('m');assert.equal(g.state().mute,false)
 for(const [key,step] of [['ArrowLeft',-1],['ArrowRight',1],['ArrowUp',-5],['ArrowDown',5],['PageDown',10]]){
  for(let i=0;i<n;i++){
   const old=g.state().pick;g.tap(key);const {pick,rival}=g.state()
   assert.equal(pick,(old+step+n)%n,key+' from '+old);assert.notEqual(rival,pick)
  }
 }
 for(let j=0;j<n;j++){
  let current=g.state().pick,choices=new Set()
  for(let i=0;i<n-1;i++){g.tap('q');const s=g.state();assert.equal(s.pick,current);assert.notEqual(s.rival,current);choices.add(s.rival)}
  assert.equal(choices.size,n-1);g.tap('ArrowRight')
 }
})
test('1 to 9 and 0 select the first ten',()=>{
 const g=setup()
 for(let i=9;i>=0;i--){g.tap(String((i+1)%10));assert.equal(g.state().pick,i);assert.notEqual(g.state().rival,i)}
})
test('Q works as a roster key and aliases F during play without duplicate specials',()=>{
 const g=setup(),before=g.state().rival
 g.tap('q');assert.notEqual(g.state().rival,before)
 const [p]=g.select(3,1,true)
 p.energy=100
 g.down('q');g.down('f');g.up('q')
 assert.equal(p.queue.length,1)
 assert.equal(p.queue[0].key,'f')
 assert(g.state().keys.f&&!g.state().keys.q)
 g.up('f');g.frame(4)
 assert.equal(p.atk.kind,'f')
})
test('interrupted input cannot attack on resume',()=>{
 const g=setup(),[p]=g.select(3,1,true)
 g.down('d');assert.equal(p.queue.length,1)
 g.emit('blur');assert.equal(p.queue.length,0)
 g.tap('p');g.frame(15);assert(!p.atk)
})
test('blur releases input, pause preserves queued attacks',()=>{
 const g=setup(),[p,o]=g.select(0,1,true)
 g.down('ArrowRight');g.frame(2);g.emit('blur');assert(g.state().pause);assert(!Object.values(g.state().keys).some(Boolean))
 const x=p.x;g.frame(55);assert.equal(p.x,x);g.tap('p');g.frame(4)
 assert.equal(p.x,x);assert.equal(p.vx,0)
 const stopped=p.x;g.frame(4);assert.equal(p.x,stopped)
 const route=spec[0].combos[0]
 for(const k of route.keys)g.tap(k,0)
 g.frame(2);g.tap('p');g.frame(60);assert.equal(o.hp,100);g.tap('p')
 g.until(()=>p.lastResult?.label===route.name)
})
test('R cannot reset a live CPU match',()=>{
 const g=setup(),[p,o]=g.select();p.hp=73;g.tap('r');assert.equal(g.state().players[0],p);assert.equal(p.hp,73)
})
test('equal health timeout, drawn round, next round',()=>{
 const g=setup(),[p,o]=g.select(1,3),max=g.state().timer
 p.stun=o.stun=max+30
 g.until(s=>s.mode==='result',max+8);assert.equal(g.state().timer,0);assert.deepEqual(Array.from(g.state().wins),[0,0])
 g.until(s=>s.mode==='fight',300);assert.equal(g.state().round,2);assert(g.state().players.every(p=>!p.stun&&p.hp===100))
})
group('timing & input reliability')
if(!modules)test('30, 60, 120 and 144 Hz presentation give the same movement, combat and hitstop',()=>{
 const run=hz=>{
  const g=setup(),[p,o]=g.select(3,1,true),trace=[]
  const take=()=>{
   const s=g.frame(hz/6,hz)
   verify(s)
   trace.push([p.x,p.y,p.v,p.vx,p.atk?.age,p.stepClock,p.cd,p.hits,o.hp,o.x,o.stun,s.freeze])
  }
  for(const k of 'dsd')g.tap(k,0)
  for(let i=0;i<8;i++)take()
  g.down('ArrowLeft');take();take()
  g.tap(' ',0);take();take();g.up('ArrowLeft');g.down('ArrowRight');take();take();take()
  g.up('ArrowRight');g.tap('ArrowUp',0);take();take()
  assert.equal(p.lastResult?.label,spec[3].combos[0].name)
  return trace
 }
 const baseline=run(60)
 for(const hz of [30,120,144])assert.deepEqual(run(hz),baseline,hz+' Hz desynchronized')
})
test('holding a key or browser repeat produces one action per press',()=>{
 const g=setup(),[p,o]=g.select(3,1,true)
 g.down('a')
 let previous=100,hits=0
 for(let i=0;i<130;i++){
  if(i%2===0)g.emit('keydown','a',true)
  g.frame();if(o.hp<previous)hits++
  previous=o.hp
 }
 assert.equal(hits,1);assert(!p.atk)
 g.up('a');g.tap('a');g.until(()=>o.hp<100)
})
test('attacks entered on hitstop register on the next link',()=>{
 const g=setup(),[p,o]=g.select(3,7,true)
 g.tap('d')
 g.until(s=>s.freeze>0&&p.hits===1)
 const remaining=g.state().freeze,age=p.atk.age
 g.tap('s',0);g.frame(remaining)
 assert.equal(p.atk.age,age);assert.equal(p.hits,1)
 g.until(s=>s.freeze>0&&p.hits===2);g.tap('d')
 g.until(()=>p.lastResult?.label===spec[3].combos[0].name)
 assert.equal(p.hits,3);assert.equal(100-o.hp,p.lastResult.damage)
})
test('opposing movement keys cancel and interrupted commands never carry into a new match',()=>{
 const g=setup(),[p,o]=g.select(3,1,true),x=p.x
 g.down('ArrowLeft');g.down('ArrowRight');g.frame(30);assert.equal(p.x,x)
 for(const k of 'dsd')g.tap(k,0)
 g.tap('Escape')
 const [r,b]=g.select(4,3,true),x0=r.x;g.frame(80)
 assert(!r.atk&&!r.queue.length);assert.equal(x0,r.x);assert.equal(b.hp,100)
})
test('corner and collision bounds hold through prolonged advances and retreats',()=>{
 const g=setup(),[p,o]=g.select(7,17,true)
 g.down('ArrowRight')
 for(let k=0;k<360;k++){
  if(k===170){g.up('ArrowRight');g.down('ArrowLeft')}
  if(k%37===5)g.tap('ArrowUp',0)
  verify(g.frame());assert(o.x-p.x>=105.9999);assert(p.x>=89&&o.x<=1191)
 }
})
group('movement & attacks')
for(const i of ids){
 const name=byName[i],j=(i+1)%n,kit=spec[i]
 test(name+' directional input, guard, jump, dash',()=>{
  const g=setup(),[p,o]=g.select(i,j);o.stun=300
  const x=p.x;assert(g.down('ArrowLeft'));g.frame(12);g.up('ArrowLeft');const back=x-p.x
  assert(back>0);let x0=p.x;g.tap('ArrowRight',12);assert(p.x>x0);const walk=p.x-x0
  assert(g.down('ArrowDown'));g.frame(4);assert(p.block);assert.equal(g.state().poseFor(p),2);g.up('ArrowDown');g.frame(3);assert(!p.block)
  assert(g.down(' '));g.frame(8);assert(p.y<0);g.up(' ');let high=-p.y
  for(let r=0;r<70;r++){verify(g.frame());high=Math.max(high,-p.y)}
  assert.equal(p.y,0);x0=p.x;assert(g.down('ArrowUp'));g.frame(2);g.up('ArrowUp');g.frame(23);assert(p.x-x0>24)
  const info=[back,walk,high,p.x-x0].map(v=>+v.toFixed(2));travel.push(JSON.stringify(info));return info
 })
 test(name+' walks through new stride frames, prepares and recovers a signature move',()=>{
  const g=setup(),[p]=g.select(i,j,true)
  for(const key of ['ArrowLeft','ArrowRight']){
   g.down(key);const steps=new Set()
   for(let m=0;m<kit.stride+8;m++)steps.add(g.frame().poseFor(p))
   g.up(key);g.frame(10)
   for(const pose of [1,12,13,0])assert(steps.has(pose),key+' stride missing pose '+pose)
  }
  g.tap('r');const [actor]=g.state().players
  g.tap('d',0);const seq=[]
  for(let m=0;m<80;m++){
   const s=g.frame(),pose=s.poseFor(actor)
   if(seq.at(-1)!==pose)seq.push(pose)
  }
  const contact=seq.lastIndexOf(kit.normals.d.pose)
  assert(seq.includes(14)&&contact>seq.indexOf(14)&&seq.indexOf(15)>contact,'motion sequence '+seq)
  return seq
 })
 test(name+' A S D contact and meter gain',()=>{
  const log=[],g=setup()
  for(const key of 'asd'){
   const [p,o]=g.select(i,j);o.stun=300;p.energy=0;p.x=500;o.x=p.x+128
   g.tap(key,0);let tick,poses=new Set(),ever=false,finish=null
   for(let f=0;f<88;f++){
    const s=g.frame();verify(s);poses.add(s.poseFor(p));ever||=!!p.bolts?.length
    if(o.hp<100&&tick===undefined)tick=f
    if(finish===null&&!p.atk)finish=f
   }
   assert(o.hp<100&&p.energy>0,JSON.stringify({key,hp:o.hp,energy:p.energy}))
   log.push([key,tick,100-o.hp,p.energy,[...poses],ever,finish,+(o.x-628).toFixed(3)])
   g.tap('Escape')
  }
  normalProfile.push(JSON.stringify(log));return log
 })
 test(name+' F connects every beat, consumes and refills charge',()=>{
  const g=setup(),[p,o]=g.select(i,j,true),expected=kit.special
  g.tap('f');assert.equal(p.energy,0)
  let impacts=[],hp=100,poses=new Set()
  for(let f=0;f<160;f++){
   const s=g.frame();verify(s);poses.add(s.poseFor(p))
   if(o.hp<hp)impacts.push([f,hp-o.hp])
   hp=o.hp
  }
  const report={impacts,poses:[...poses],damage:p.comboDamage,expected:expected.damage}
  assert.equal(impacts.length,expected.beats.length,JSON.stringify(report))
  assert.equal(p.hits,expected.beats.length,JSON.stringify(report));assert.equal(p.lastResult?.label,meta.names[i])
  const base=expected.damage.reduce((v,w)=>v+w,0)
  assert.equal(p.lastResult?.damage,impacts.reduce((v,[_,w])=>v+w,0),JSON.stringify(report))
  assert(p.lastResult.damage>=.5*base&&p.lastResult.damage<=1.5*base,JSON.stringify(report))
  g.frame(85);assert.equal(o.hp,100);assert.equal(p.energy,100);assert.equal(g.state().mode,'fight')
  signature.push(JSON.stringify([impacts,[...poses],expected.knock,expected.lift,expected.close]))
  g.tap('Escape');const [user,bot]=g.select(i,j);bot.stun=200
  user.energy=99;g.tap('f');assert.equal(user.energy,99);assert(!user.atk)
  user.energy=100;g.emit('keydown','f',true);g.frame();assert.equal(user.energy,100);assert(!user.atk)
  return report
 })
 if(ranged.has(i)){
  for(const key of 'df')test(name+' '+key.toUpperCase()+' reaches a distant rival',()=>{
   const g=setup(),[p,o]=g.select(i,j);p.x=340;o.x=840;o.stun=190;p.energy=100;let seen=false
   g.tap(key)
   for(let f=0;f<130;f++){verify(g.frame());seen||=p.bolts?.length>0}
   assert(seen,'projectile missing');assert(o.hp<100,'attack did not connect at range');return {damage:100-o.hp}
  })
 }else test(name+' D misses at long distance',()=>{
  const g=setup(),[p,o]=g.select(i,j);p.x=200;o.x=1100;p.energy=0;o.stun=180
  g.tap('d');g.frame(110);assert.equal(o.hp,100);assert.equal(p.energy,0);assert.equal(p.hits,0)
 })
}
test('observed movement and attack profiles differ',()=>{
 assert.equal(new Set(travel).size,n,'travel')
 assert.equal(new Set(normalProfile).size,n,'normals')
 assert.equal(new Set(signature).size,n,'specials')
})
if(!legacy){
 group('armor, attributes and distance attacks')
 test('SEAL keeps the knife for D and F and fires exactly one round on E',()=>{
  for(const key of 'dfe'){
   const g=setup(),[p,o]=g.select(2,1)
   p.x=200;o.x=980;o.stun=180;p.energy=100
   const rounds=new Set()
   g.tap(key)
   assert.equal(p.atk.rangeCast,key==='e')
   if(key==='d')assert.equal(p.atk.def.type,'cut')
   if(key==='f')assert.equal(p.atk.beats.length,5)
   for(let i=0;i<110;i++){
    verify(g.frame())
    for(const bolt of p.bolts){assert.equal(bolt.kind,'bullet');rounds.add(bolt)}
   }
   assert.equal(rounds.size,key==='e'?1:0)
   assert.equal(o.hp<100,key==='e')
  }
 })
 const observed=new Set(),launch=new Set(),types=new Set()
 const logEvents=g=>g.inspect(`(()=>{
  const seen=[],original=battleEvent
  battleEvent=e=>{
    seen.push({name:e.event,zone:e.zone,kind:e.kind,dir:e.dir,x:e.x,y:e.y,age:e.a.age,guard:e.guard,parry:e.parry,amount:e.damage,ko:e.ko})
    return original(e)
  };return seen
 })()`)
 test('every fighter has a unique sidearm, a complete loadout and a distinct attribute sheet',()=>{
  const profiles=new Set(),arms=new Set()
  for(const s of spec){
   const f=s.stats,d=s.distance
   assert(f&&d&&d.name&&f.material)
   for(const key of ['strength','agility','skill','armor','head','torso','legs'])assert(Number.isFinite(f[key])&&f[key]>=0&&f[key]<=100,key+' '+s.title)
   for(const key of ['hit','range','speed','damage','recovery','cooldown','arc'])assert(Number.isFinite(d[key])&&d[key]>0,key+' '+s.title)
   assert(d.range>=500&&d.speed<=80&&d.cooldown>d.recovery&&d.pose>=0&&d.pose<=15)
   profiles.add(JSON.stringify(f));arms.add(d.name)
  }
  assert.equal(profiles.size,n);assert.equal(arms.size,n-1);assert(arms.has('Light javelin'))
  assert(spec.every(s=>typeof s.styleTip==='string'&&s.styleTip.length>10));assert.equal(new Set(spec.map(s=>s.styleTip)).size,n)
 })
 for(const i of ids){
  const item=spec[i],d=item.distance,j=(i+1)%n
  test(byName[i]+' launches E at 500, on the advertised hit frame, and rearms once',()=>{
   const g=setup(i+110),[p,o]=g.select(i,j,true),ev=logEvents(g)
   p.x=305;o.x=805;o.regen=420
   g.tap('e');assert.equal(p.atk?.kind,'e');assert.equal(p.atk.hit,d.hit)
   for(let f=0;f<d.hit;f++){
    assert(p.atk&&p.atk.age===f);assert.equal(p.rangeCD,0);assert.equal(p.bolts.length,0)
    if(f%3===0)g.tap('e',0)
    g.frame()
   }
   assert.equal(p.bolts.length,1);assert.equal(p.rangeCD,d.cooldown)
   const shot=p.bolts[0]
   assert.equal(shot.kind,d.kind);assert.equal(shot.dir,1);assert.equal(shot.speed,d.speed)
   assert.equal(shot.age,1);assert.equal(shot.x,p.x+72+d.speed)
   launch.add(shot.kind)
   const fromX=shot.x,y0=shot.y
   g.tap('p');g.frame(8)
   assert(g.state().pause&&p.rangeCD===d.cooldown&&shot.x===fromX&&shot.y===y0)
   g.tap('p')
   while(p.bolts.length&&shot.age<50){
    assert.equal(p.bolts.length,1);const x=shot.x,y=shot.y;valid(x,y,shot.angle)
    g.frame();assert(shot.x>x&&shot.x-x<=d.speed+.001)
   }
   const hit=o.lastImpact
   assert(hit&&o.hp<100&&p.hits===1&&p.bolts.length===0)
   assert.equal(hit.type,d.type);assert.equal(hit.damage,100-o.hp)
   assert.equal(hit.raw-hit.prevented,hit.damage)
   assert.equal(p.lastResult.damage,hit.damage)
   assert.equal(hit.wear,100-o.armorHP)
   assert(g.state().freeze>0);const frozen=p.rangeCD
   g.tap('e',0);g.frame(g.state().freeze);assert.equal(p.rangeCD,frozen)
   for(const e of ev){valid(e.x,e.y);assert.equal(e.dir,1)}
   assert.deepEqual(Array.from(ev,e=>e.name),['swing','release','impact'])
   assert.equal(ev[1].age,d.hit);assert.equal(ev[2].amount,hit.damage);assert.equal(ev[2].kind,d.kind)
   for(let k=0;k<d.cooldown+4&&p.rangeCD;k++){
    if(k%4===0)g.tap('e',0)
    verify(g.frame())
   }
   assert.equal(p.rangeCD,0);assert(!p.atk&&!p.queue.length);assert.equal(ev.length,3)
   assert.equal(o.hp,100);assert.equal(o.armorHP,100)
   g.tap('e');assert.equal(p.atk?.kind,'e')
   combatStats.projectiles++;combatStats.range++
   combatStats.eAttacks.push([d.name,d.kind,hit.damage,hit.wear,shot.age])
  })
  test(byName[i]+' E has counterplay in both directions and at its range boundary',()=>{
   const g=setup(i+770),foe=i===19?18:19
   g.select(foe,i,true)
   for(const defense of ['stand','jump','guard','heavy']){
    if(defense==='heavy'){g.tap('Escape');g.select(i===5?6:5,i,true)}else g.tap('r')
    const [p,o]=g.state().players;p.x=313;o.x=813;o.regen=200
    const jumpAt=Math.max(0,d.hit+Math.ceil((500-72-42)/d.speed)-(defense==='heavy'?16:19))
    if(defense==='guard')g.down('ArrowDown')
    o.queue=[{key:'e',left:12}]
    for(let f=0;f<60;f++){
     if((defense==='jump'||defense==='heavy')&&f===jumpAt)g.tap(' ',0)
     verify(g.frame());if(o.bolts.length)assert(o.bolts.every(b=>b.dir===-1))
    }
    assert(o.rangeCD>0,'rival did not launch')
    if(defense==='stand'){assert(p.hp<100);assert.equal(100-p.hp,p.lastImpact.damage)}
    if(defense==='guard'){
     assert(p.hp>=96&&p.guard<100&&p.armorHP===100,'guard did not limit projectile damage')
     assert(p.lastImpact&&p.lastImpact.wear===0)
     g.up('ArrowDown');combatStats.guards++
    }
    if(defense==='jump'||defense==='heavy'){assert.equal(p.hp,100,d.name+' was not jumpable at 500 by '+byName[p.id]);assert(!p.lastImpact);combatStats.dodges++}
   }
   if(d.range<1040){
    g.tap('r');const [p,o]=g.state().players
    p.x=95;o.x=p.x+d.range+56;o.regen=140;o.queue=[{key:'e',left:25}]
    g.frame(90);assert(!p.lastImpact&&p.hp===100&&o.rangeCD>0&&!o.bolts.length)
    combatStats.misses++
   }
  })
  test(byName[i]+' E windup is interruptible without consuming a projectile or rearm',()=>{
   const g=setup(),[p,o]=g.select(i,j,true)
   o.queue=[{key:'a',left:14}];g.tap('e');g.frame(88)
   assert(p.hp<100&&o.hp===100&&!p.atk&&!p.bolts.length&&!p.rangeCD)
   g.tap('e');g.until(()=>p.rangeCD>0);g.tap('r')
   assert(g.state().players.every(f=>!f.rangeCD&&f.armorHP===100))
  })
  test(byName[i]+' damage report, armor wear and break across close strikes',()=>{
   const g=setup(i+661),foe=i===1?3:1
   g.select(foe,i,true)
   let pristine,spent
   for(const key of 'asd')for(const armor of [100,50,1,0]){
    g.tap('r')
    const [p,o]=g.state().players
    o.armorHP=armor;g.tap(key)
    g.until(()=>!!o.lastImpact,62)
    const hit=o.lastImpact
    for(const k of ['damage','wear','prevented','raw'])assert(Number.isInteger(hit[k])&&hit[k]>=0)
    assert.equal(hit.damage,100-o.hp);assert.equal(hit.raw,hit.damage+hit.prevented)
    assert.equal(hit.material,item.stats.material);assert.equal(armor-o.armorHP,hit.wear)
    assert.equal(hit.broken,!!armor&&!o.armorHP);assert.equal(hit.damage,p.lastResult.damage)
    assert(['legs','head','torso'].includes(hit.zone));assert(['shot','pierce','blunt','cut'].includes(hit.type))
    types.add(hit.type);observed.add(hit.zone);combatStats.impacts++
    if(armor===100){pristine=hit;assert(hit.damage>0)}
    else assert(hit.damage>=pristine.damage&&hit.raw===pristine.raw)
    if(armor===0){
      spent=hit;assert.equal(hit.prevented,0);assert.equal(hit.wear,0)
      if(key==='d')combatStats.armors.push([item.title,pristine.raw,pristine.damage,spent.damage])
    }
    if(hit.wear>0)combatStats.wear++
    if(hit.prevented>0)combatStats.blocked++
   }
  })
  test(byName[i]+' CPU can launch E in neutral and has to rearm',()=>{
    const g=setup(301+i),[p,o]=g.select(j,i,false)
    p.x=300;o.x=800;g.inspect('Math.random=()=>.1')
    g.frame();assert.equal(o.atk?.kind,'e')
    g.until(()=>p.hp<100);assert(o.rangeCD>0)
    combatStats.cpuShots.push(i)
    g.until(()=>!o.atk)
    g.inspect('elapsed=0');g.frame();assert.notEqual(o.atk?.kind,'e')
  })
 }
 test('heavy armor protects more than light armor under identical attack conditions',()=>{
   const report=combatStats.armors
   assert.equal(report.length,n);assert.equal(launch.size,6)
   const average=ids=>ids.reduce((a,i)=>a+report[i][3]-report[i][2],0)/ids.length
   const heavy=average([0,5,6,14]),light=average([7,11,17,19])
   assert(heavy-light>=1.5,JSON.stringify({heavy,light}))
   assert(combatStats.blocked>35&&combatStats.wear>70)
   return {heavy,light}
 })
 test('strike zone, force, skill, mobility and material each affect the outcome',()=>{
   const g=setup()
   const strike=g.inspect(`(id,victim,type='cut',zone='torso',attrib={})=>{
     const p=make(id,300,1),o=make(victim,460,-1),old=styles[id].stats
     styles[id].stats={...old,...attrib}
     const a={kind:'s',damage:25,chain:1,advance:0,origin:300}
     try{return strikeValue(p,o,a,0,{type,zone},false,false,false,false)}finally{styles[id].stats=old}
   }`)
   assert(strike(3,5,'cut','torso',{strength:98}).damage>strike(3,5,'cut','torso',{strength:47}).damage)
   assert(strike(3,5,'pierce','torso',{skill:97}).damage>strike(3,5,'pierce','torso',{skill:45}).damage)
   assert(strike(3,5,'blunt','torso',{agility:96}).damage>strike(3,5,'blunt','torso',{agility:45}).damage)
   assert(strike(3,5,'cut').prevented>strike(3,5,'blunt').prevented)
   assert(strike(3,18,'cut','head').damage>strike(3,18,'cut','torso').damage)
   assert(strike(15,2,'shot').prevented>strike(15,3,'shot').prevented)
   for(const [i,zone] of [[3,'head'],[1,'torso'],[18,'legs']]){
    const [p,o]=g.select(i,5,true);g.tap(zone==='legs'?'s':'d');g.until(()=>o.lastImpact)
    assert.equal(o.lastImpact.zone,zone);g.tap('Escape')
   }
 })
 test('CPU reads an approaching projectile, then may defend, evade or fail to react',()=>{
   const g=setup()
   for(const [roll,label] of [[.2,'evade'],[.51,'guard'],[.88,'late']]){
    const [p,o]=g.select(3,5,false);p.x=260;o.x=878
    o.stun=100;g.tap('e');g.until(()=>p.bolts[0]?.age===4)
    o.stun=0
    g.inspect('elapsed=1;ai={};Math.random=()=>'+roll)
    g.frame()
    if(label==='evade')assert(o.v<0&&!o.block)
    if(label==='guard')assert(o.block&&o.read>0)
    if(label==='late')assert(!o.v&&!o.block&&!o.read)
    o.rangeCD=300;g.frame(22)
    combatStats.counterplay[label]=100-o.hp
    g.tap('Escape')
   }
   const {late,guard,evade}=combatStats.counterplay
   assert(late>guard&&late>evade&&evade===0,JSON.stringify(combatStats.counterplay))
 })
}
group('defense and traits')
for(const i of ids){
 const kit=spec[i],opp=i===2?7:2
 test(byName[i]+' guard response and parry window',()=>{
  for(const early of [true,false]){
   const g=setup(),[p,o]=g.select(i,opp,true)
   if(early){g.down('ArrowDown');g.frame(15)}
   o.queue=[{key:'a',left:45}];g.frame(2)
   if(!early)g.down('ArrowDown')
   g.until(()=>p.announce>0)
   const parry=kit.trait==='parry'&&!early
   assert.equal(p.message,parry?'PARRY':'GUARD')
   assert.equal(p.hp===100,parry||kit.trait==='wall')
   if(parry)assert(o.stun>0&&p.parryCD>0)
  }
 })
 if(['brace','wall'].includes(kit.trait))test(byName[i]+' can absorb a hit during special startup',()=>{
  const g=setup(),[p,o]=g.select(i,opp,true)
  o.queue=[{key:'a',left:45}];g.tap('f')
  g.until(()=>p.hp<100);assert.equal(p.message,'ARMORED');assert.equal(p.atk.kind,'f')
  assert.equal(p.armor,0);assert(100-p.hp<spec[opp].normals.a.damage)
  g.until(()=>p.hits===kit.special.beats.length)
 })
 if(kit.trait==='leap'||kit.trait==='exit')test(byName[i]+' special movement trait',()=>{
  const g=setup(),[p,o]=g.select(i,opp,true),x=p.x
  g.tap('f');let high=0
  for(let j=0;j<120;j++){g.frame();high=Math.max(high,-p.y)}
  if(kit.trait==='leap')assert(high>10);else assert(p.x<x-20)
 })
 if(ranged.has(i))test(byName[i]+' ranged attack can be avoided in the air',()=>{
  for(const jump of [true,false]){
   const g=setup(),[p,o]=g.select(7,i,true)
   o.queue=[{key:'d',left:45}];if(jump)g.tap(' ')
   g.frame(91);assert.equal(p.hp===100,jump);assert(!o.bolts.length)
  }
 })
}
group('guard, counterplay & action buffer')
for(const i of ids){
 const j=(i+1)%n
 test(byName[i]+' live meter starts even and practice restores all resources',()=>{
  const g=setup(),pair=g.select(i,j)
  for(const f of pair){assert.equal(f.energy,30);assert.equal(f.guard,100);assert.equal(f.guardLock,0)}
  g.tap('f');assert(!pair[0].atk);assert.equal(pair[0].energy,30)
  g.tap('Escape');const [p,o]=g.select(i,j,true)
  p.guard=22;p.guardLock=9;p.energy=40;o.hp=7
  g.tap('r');const [fresh,dummy]=g.state().players
  assert.equal(fresh.guard,100);assert.equal(fresh.guardLock,0);assert.equal(fresh.energy,100);assert.equal(dummy.hp,100)
 })
 test(byName[i]+' guard withstands a hit at 1 HP, drains and recovers',()=>{
  const g=setup(),[p,o]=g.select(i,j,true)
  p.hp=1;g.down('ArrowDown');g.frame(20)
  o.queue=[{key:'d',left:45}]
  g.until(()=>p.guard<100)
  assert.equal(p.hp,1);assert(p.guard>0);assert(p.block);assert(!p.guardLock)
  g.up('ArrowDown');g.frame(240)
  assert.equal(p.guard,100)
 })
 test(byName[i]+' guard exhaustion creates a punish window and recovers',()=>{
  const g=setup(),[p,o]=g.select(i,j,true)
  g.down('ArrowDown');g.frame(20);p.guard=1
  o.queue=[{key:'a',left:45}]
  g.until(()=>p.guardLock>0)
  assert.equal(p.guard,0);assert.equal(p.guardLock,26)
  g.frame(g.state().freeze+6)
  assert(!p.block);assert(p.guardLock>0)
  g.until(()=>p.guardLock===0);assert.equal(p.guard,45)
  g.frame(8);assert(p.block)
 })
 for(const key of [' ','ArrowUp'])test(byName[i]+' buffered '+(key===' '?'jump':'dash')+' survives short recovery',()=>{
  const g=setup(),[p,o]=g.select(i,j,true)
  g.tap('a')
  g.until(s=>p.atk&&p.atk.total-p.atk.age===3&&!s.freeze)
  g.tap(key);g.frame(4)
  assert(key===' '?p.y<0||p.v<0:p.dash>0)
 })
}
for(const key of [' ','ArrowUp'])test((key===' '?'jump':'dash')+' buffer expires before long recovery and triggers after short stun',()=>{
 const g=setup(),[p,o]=g.select(3,1,true)
 p.stun=15;g.tap(key);g.frame(17)
 assert.equal(p.y,0);assert.equal(p.v,0);assert.equal(p.dash,0);assert.equal(p.cd,0)
 p.stun=3;g.tap(key);g.frame(5)
 assert(key===' '?p.y<0:p.dash>0)
})
test('dash input shortly before cooldown ends executes once',()=>{
 const g=setup(),[p]=g.select(7,3,true)
 p.cd=3;g.tap('ArrowUp');g.frame(4)
 assert(p.dash>0&&p.cd>3);g.frame(45)
 assert.equal(p.dash,0);assert.equal(p.cd,0)
})
test('simultaneous light attacks trade damage and interrupt both players, regardless of side',()=>{
 for(const [i,j] of [[13,7],[7,13],[1,3],[3,1]]){
  const g=setup(),[p,o]=g.select(i,j,true)
  const f=spec[i].normals.a,b=spec[j].normals.a,finish=Math.max(f.hit,b.hit)
  for(let k=0;k<=finish;k++){
   if(k===finish-f.hit)g.tap('a',0)
   if(k===finish-b.hit)o.queue=[{key:'a',left:45}]
   g.frame()
  }
  assert(p.hp<100&&o.hp<100)
  assert.equal(p.hp,100-(legacy?b.damage:p.lastImpact.damage));assert.equal(o.hp,100-(legacy?f.damage:o.lastImpact.damage))
  assert(!p.atk&&!o.atk&&p.stun&&o.stun)
 }
})
group('active windows & follow-through')
for(const i of ids){
 const kit=spec[i],j=(i+1)%n
 test(byName[i]+' dash permits guard in the last three ticks only',()=>{
  const g=setup(),[p]=g.select(i,j,true)
  g.tap('ArrowUp');assert.equal(p.dash,kit.dash);g.down('ArrowDown')
  g.frame(kit.dash-3);assert.equal(p.dash,3);assert(!p.block)
  g.frame();assert.equal(p.dash,0);assert(p.block)
 })
 test(byName[i]+' short melee contact windows end on time and cannot duplicate a hit',()=>{
  const g=setup()
  g.select(i,j,true)
  for(const key of (kit.ranged?'as':'asd')){
   const last=key==='a'?1:2
   for(const late of [0,last,last+1]){
    g.tap('r')
    const [p,o]=g.state().players
    p.x=220;o.x=920;o.regen=180
    g.tap(key,0);g.frame(kit.normals[key].hit+late)
    assert.equal(o.hp,100);assert.equal(p.atk.age,kit.normals[key].hit+late-1)
    o.x=p.x+130
    g.frame(26)
    assert.equal(p.hits,late<=last?1:0,key+' at +'+late)
    assert.equal(100-o.hp,late<=last?(legacy?kit.normals[key].damage:o.lastImpact.damage):0,key+' at +'+late)
   }
  }
 })
 test(byName[i]+' queued route releases control after a missed or distant opening',()=>{
  const g=setup()
  g.select(i,j,true)
  for(const q of kit.combos){
   g.tap('r')
   const [p,o]=g.state().players;p.x=190;o.x=1080;o.regen=180
   const moves=new Set()
   for(const key of q.keys)g.tap(key,0)
   for(let k=0;k<110;k++){
    g.frame();if(p.atk)moves.add(p.atk)
    assert(!p.window&&!p.showRoute)
   }
   assert.equal(moves.size,1,q.name+' played a stray command')
   assert(!p.atk&&!p.queue.length)
  }
 })
 if(kit.ranged)test(byName[i]+' distance limits projectile pressure',()=>{
  const g=setup()
  g.select(i,j,true)
  function rangedAttack(dist){
   g.tap('r')
   const [p,o]=g.state().players;p.x=170;o.x=p.x+dist;o.regen=180
   g.tap('d');g.until(()=>o.hp<100)
   return {damage:100-o.hp,push:o.x-(p.x+dist),stun:o.stun}
  }
  const near=rangedAttack(150),far=rangedAttack(655)
  assert(far.damage<near.damage&&far.stun<near.stun&&far.push<near.push)
  return {near,far}
 })
}
group('combo inputs')
function pressCombo(g,p,o,q,cadence){
 const timeline=[];let hp=o.hp,guide=false,announced=false
 for(let f=0;f<145;f++){
  for(let j=0;j<q.keys.length;j++)if(f===j*cadence)g.tap(q.keys[j],0)
  const s=g.frame();verify(s)
  if(o.hp<hp)timeline.push([f,hp-o.hp]);hp=o.hp
  if(s.guideFor){const info=s.guideFor(p);if(info?.count===q.keys.length&&info.name===q.name)guide=true}
  announced||=p.message===q.name&&p.announce>0
 }
 const report={name:q.name,keys:q.keys,cadence,timeline,last:p.lastResult,guide,announced}
 assert.equal(timeline.length,q.keys.length,JSON.stringify(report))
 assert.equal(p.lastResult?.label,q.name,JSON.stringify(report))
 assert.equal(p.lastResult?.hits,q.keys.length,JSON.stringify(report))
 assert.equal(p.lastResult?.damage,timeline.reduce((total,[f,x])=>total+x,0))
 assert(announced,JSON.stringify(report));if(g.state().guideFor)assert(guide,JSON.stringify(report))
 comboRuns++
 return report
}
for(const i of ids)for(const q of spec[i].combos)for(const cadence of (quick?[0,6]:[0,6,12,16,20])){
 test([byName[i],q.name,q.keys,'cadence',cadence].join(' '),()=>{
  const g=setup(),[p,o]=g.select(i,(i+1)%n,true),x=p.x,y=o.x
  const report=pressCombo(g,p,o,q,cadence)
  g.tap('r');const [user,dummy]=g.state().players
  assert.equal(user.x,x);assert.equal(dummy.x,y);assert.equal(user.energy,100);assert.equal(dummy.hp,100)
  assert.equal(user.lastResult?.label,q.name);assert.equal(user.lastResult?.damage,p.lastResult.damage)
  assert.equal(g.state().mode,'fight')
  return report
 })
}
for(const i of ids)test(byName[i]+' clean close-range routes keep initiative after first contact',()=>{
 const g=setup()
 g.select((i+1)%n,i,true)
 for(const q of spec[i].combos){
  g.tap('r')
  const [p,o]=g.state().players
  o.queue=[...q.keys].map((key,n)=>({key,left:27+23*n}))
  g.until(()=>p.hp<100)
  g.down('ArrowDown')
  g.frame(106)
  assert.equal(o.hits,q.keys.length,q.name+' interrupted by guard')
  assert.equal(o.message,q.name)
  g.up('ArrowDown')
 }
})
for(const i of ids)test(byName[i]+' expired input cannot finish a stale combo',()=>{
 const q=spec[i].combos[0],g=setup(),[p,o]=g.select(i,(i+1)%n,true)
 g.tap(q.keys[0]);g.until(()=>p.hits===1);g.frame(130)
 assert(!p.window&&!p.showRoute);assert.equal(o.hp,100)
 for(const key of q.keys.slice(1))g.tap(key,0)
 g.frame(120);assert.notEqual(p.lastResult?.label,q.name)
})

group('corners & sustained practice')
for(const i of ids)test(byName[i]+' both combos against a cornered practice rival',()=>{
 const g=setup();g.select(i,(i+1)%n,true)
 for(const route of spec[i].combos){
  g.tap('r');const [p,o]=g.state().players
  const gap=o.x-p.x;o.x=1191;p.x=o.x-gap
  for(const key of route.keys)g.tap(key,0)
  g.until(()=>p.lastResult?.label===route.name,180)
  assert.equal(p.lastResult.hits,route.keys.length);verify(g.state())
 }
})
if(!quick)for(const i of ids)test(byName[i]+' mixed movement and attacking settle in practice',()=>{
 const g=setup(37+i),[p,o]=g.select(i,(i+1)%n,true)
 for(let step=0;step<1050;step++){
  if(step%240===0){g.up('ArrowLeft');g.down('ArrowRight')}
  if(step%240===188){g.up('ArrowRight');g.down('ArrowLeft')}
  if(step%111===0)g.tap('f',0)
  else if(step%7===0){const seq=spec[i].combos[Math.floor(step/56)%2].keys;g.tap(seq[(step/7)%seq.length],0)}
  if(step%217===171)g.tap(' ',0)
  if(step%231===10)g.tap('ArrowUp',0)
  if(step%255===107)g.down('ArrowDown')
  if(step%255===129)g.up('ArrowDown')
  const s=g.frame();verify(s);assert.equal(s.mode,'fight');assert.equal(p.hp,100)
 }
 for(const k of ['ArrowRight','ArrowLeft','ArrowDown'])g.up(k)
 g.frame(260);assert.equal(p.energy,100);assert.equal(o.hp,100);assert.equal(p.y,0);assert.equal(o.y,0);assert(!p.atk)
})
group('AI, matches & rematches')
for(const i of ids)test('CPU '+byName[i]+' can defeat an idle player',()=>{
 const g=setup(187+i);g.select((i+1)%n,i)
 let inputs=new Set(),combos=new Set(),hit=false
 g.until(s=>{
  verify(s);if(s.mode==='end')return true
  const [p,o]=s.players;if(o.atk)inputs.add(o.atk.kind)
  if(spec[i].combos.some(q=>q.name===o.message))combos.add(o.message)
  hit||=p.hp<100;return false
 },13000)
 assert(hit);assert.equal(g.state().wins[1],2)
 return {ticks:g.n,inputs:[...inputs],combos:[...combos]}
})
function match(i,j){
 const g=setup(i*100+j+820),rounds=new Set(),actions=new Set(),kit=spec[i]
 const initial=g.select(i,j)
 for(const f of initial){assert.equal(f.energy,30);assert.equal(f.hp,100)}
 g.tap('p');const timer=g.state().timer;g.frame(20);assert(g.state().pause);assert.equal(g.state().timer,timer)
 g.tap('p');g.frame(3);assert(!g.state().pause);assert(g.state().timer<timer)
 let frame=0,advancing=false
 g.until(s=>{
  verify(s);rounds.add(s.round)
  if(s.mode==='end')return true
  if(s.mode!=='fight')return false
  const [p,o]=s.players,dist=o.x-p.x
  if(dist>130&&!advancing){g.down('ArrowRight');advancing=true}
  if(dist<=130&&advancing){g.up('ArrowRight');advancing=false}
  const seq=kit.combos[Math.floor(frame/85)%2].keys,tick=frame%85
  if(tick%8===0&&tick/8<seq.length)g.tap(seq[tick/8],0)
  if(tick===64&&p.energy===100)g.tap('f',0)
  if(o.atk){actions.add(o.atk.kind);kindsSeen.add(o.atk.kind)}
  frame++
 },15500)
 g.up('ArrowRight')
 const wins=Array.from(g.state().wins)
 assert.equal(Math.max(...wins),2);assert(rounds.size>=2);assert(wins[0]!==wins[1])
 pairs++;if(wins[1]===2)totalCpuWins[j]++
 g.tap('Enter');g.until(s=>s.mode==='fight')
 assert.equal(g.state().round,1);assert.deepEqual(Array.from(g.state().wins),[0,0]);assert(g.state().players.every(p=>p.hp===100))
 assert.deepEqual(Array.from(g.state().players,p=>p.id),[i,j]);rematches++
 g.tap('Escape');assert.equal(g.state().mode,'select')
 return {rounds:rounds.size,wins,ticks:g.n,actions:[...actions]}
}
for(const i of ids)for(const j of (quick?[(i+1)%n]:ids))if(i!==j)test(byName[i]+' vs '+byName[j],()=>match(i,j))
if(!modules&&!rigOnly&&!sceneOnly){
 if(!legacy){
  group('arena, controls and impact effects')
  test('all embedded hero rigs have complete map sets and normalized skinning buffers',()=>{
   const bank=setup().inspect('heritage9')
   assert.equal(bank.length,n)
   assert.deepEqual(ids.filter(i=>bank[i]),heroIDs)
   for(const i of [1,3])assert(heroIDs.includes(i),'missing upgraded '+byName[i])
   for(const i of heroIDs){
    const {n:v,joints,data}=bank[i],raw=Buffer.from(data,'base64')
    assert(v>5000&&v<65536&&joints.length>12&&joints.length<=256)
    for(const [name,...xyz] of joints)assert(name&&xyz.length===3&&xyz.every(Number.isFinite))
    const triangles=(raw.length-40*v)/6
    assert(Number.isInteger(triangles)&&triangles>5000)
    const floats=new Float32Array(raw.buffer,raw.byteOffset,v*8)
    assert(floats.every(Number.isFinite),'non-finite mesh data')
    for(let ix=0;ix<v*4;ix+=4){
     let weight=0
     for(let j=0;j<4;j++){
      const w=raw[36*v+ix+j]
      if(w)assert(raw[32*v+ix+j]<joints.length,'missing joint')
      weight+=w
     }
     assert.equal(weight,255,'unnormalized skin weights')
    }
    for(let k=v*40;k<raw.length;k+=2)assert(raw.readUInt16LE(k)<v,'hero triangle outside buffer')
    for(const suffix of ['a','n','r'])assert(images['hero'+i+suffix])
    heroStats[i]={vertices:v,triangles,joints:joints.length}
   }
   return heroStats
  })
  test('v0.10 offline roster opens before late assets and preserves the Viking vs Samurai pair',()=>{
   const g=setup(44,true,null,nodes=>{
    for(const [id,img] of Object.entries(nodes))if(/^hero|^material|^art[0-9]+$/.test(id)&&!/^art2[0-5]$/.test(id)){
      img.complete=false;img.naturalWidth=0
    }
   })
   assert(g.inspect('opened8&&!document.getElementById("loading")&&!available3'))
   assert.equal(g.state().pick,3);assert.equal(g.state().rival,1)
   for(const label of ['GLADIATORS','BLOODLINES OF WAR','CHOOSE YOUR FIGHTER','START MATCH','PRACTICE','v0.10'])
    assert(g.textLog.has(label),'missing menu label '+label)
   g.click('x');assert(g.inspect('showStats'));assert(g.textLog.has('COMPARE FIGHTERS'))
   for(let j=0;j<4;j++){g.click('place'+j);assert.equal(g.inspect('arenaIndex'),j)}
   g.click('x');assert(!g.inspect('showStats'))
   assert.equal(g.state().pick,3);assert.equal(g.state().rival,1)
  })
  test('slow portraits wait for decode, failed portraits display a recovery action',()=>{
   let nodes
   const g=setup(64,true,null,n=>{nodes=n;n.art21.complete=false;n.art21.naturalWidth=0})
   assert(!g.inspect('opened8'));assert.equal(nodes.progress8.value,8);assert(nodes.loading)
   nodes.art21.complete=true;g.frame()
   assert(!g.inspect('opened8'));assert.match(nodes.status8.textContent,/failed to load/i)
   assert.equal(nodes.again8.hidden,false);assert.equal(typeof nodes.again8.onclick,'function')
   nodes.art21.naturalWidth=nodes.art21.width;g.frame()
   assert(g.inspect('opened8'));assert(!nodes.loading)
  })
  test('arena rotation visits four locations and preserves fighter pairs in practice',()=>{
    const g=setup(333,true),locations=new Set()
    const start=g.inspect('arenaIndex')
    const {pick,rival}=g.state()
    for(let k=0;k<4;k++){
      locations.add(g.inspect('arenaIndex'));g.tap('j');g.frame(2)
      assert.equal(g.state().pick,pick);assert.equal(g.state().rival,rival)
    }
    assert.deepEqual([...locations].sort(),[0,1,2,3]);assert.equal(g.inspect('arenaIndex'),start)
    const [p,o]=g.select(3,18,true)
    const seen=new Set()
    for(let k=0;k<4;k++){
     seen.add(g.inspect('arenaIndex'));g.tap('j');g.frame(8)
     assert.deepEqual(Array.from(g.state().players,p=>p.id),[3,18])
     assert.equal(g.state().players[0],p);assert.equal(g.state().players[1],o)
    }
    assert.equal(seen.size,4)
    for(const label of ['art20','view1','view2','view3'])assert(visualKeys.has(label),'unseen arena '+label)
  })
  test('three gore levels independently scale wounds, clear at reset and preserve damage',()=>{
    const g=setup(334,true)
    const start=g.inspect('goreLevel'),levels={}
    assert.equal(start,2)
    const wounds=i=>Array.from(g.inspect('woundChannels(players['+i+'],false)')).slice(0,3)
    for(let k=0;k<3;k++){
     const level=g.inspect('goreLevel')
     const [p,o]=g.select(3,7,true)
     assert.deepEqual(wounds(0),[0,0,0]);assert.deepEqual(wounds(1),[0,0,0])
     g.tap('d');g.until(()=>o.hp<100);g.frame(2)
     const [head,torso]=wounds(1),blade=wounds(0)[2]
     levels[level]={head,torso,blade,hp:o.hp,wear:o.armorHP,energy:p.energy}
     g.tap('r');assert.deepEqual(wounds(0),[0,0,0]);assert.deepEqual(wounds(1),[0,0,0])
     g.tap('Escape');g.tap('h')
    }
    assert.equal(g.inspect('goreLevel'),start);assert.equal(Object.keys(levels).length,3)
    for(const key of ['hp','wear','energy'])assert.equal(new Set(Object.values(levels).map(a=>a[key])).size,1)
    for(const key of ['head','blade'])assert(levels[2][key]>levels[1][key]&&levels[1][key]>levels[0][key]&&levels[0][key]===0,JSON.stringify(levels))
    const [p,o]=g.select(3,7,true)
    g.tap('b');g.frame(14);g.tap('d');g.until(()=>o.guard<100)
    assert.deepEqual(wounds(1),[0,0,0]);assert.deepEqual(wounds(0),[0,0,0])
    return levels
  })
  test('live finisher emits exactly one KO effect and clears on the next round',()=>{
    const g=setup(309,true)
    const first=g.inspect(`(()=>{const hits=[];const orig=battleEvent;battleEvent=e=>{if(e.ko)hits.push(e);return orig(e)};return hits})()`)
    const [p,o]=g.select(3,17,false)
    p.x=300;o.x=428;o.stun=240;o.hp=1;p.energy=100
    g.tap('f');g.until(s=>s.mode==='result');g.frame(36)
    assert.equal(first.length,1);assert.equal(first[0].event,'impact');assert(first[0].special)
    g.until(s=>s.round===2&&s.mode==='fight',230)
    for(const f of g.state().players)assert(f.hp===100&&f.armorHP===100&&!f.rangeCD&&!f.lastImpact)
    assert(g.inspect('woundChannels(players[1],false).slice(0,3).every(x=>!x)'))
  })
  test('E shots are synchronized at 30, 60, 120 and 144 Hz, including rearm and armor',()=>{
    function run(hz){
      const g=setup(519),[p,o]=g.select(3,1,true),trace=[]
      p.x=312;o.x=812;o.regen=190
      g.tap('e',0)
      for(let n=0;n<16;n++){
       g.frame(hz/6,hz)
       const b=p.bolts[0]
       trace.push([p.x,p.rangeCD,p.atk?.kind,p.atk?.age,p.hits,o.hp,o.armorHP,g.state().freeze,b?.x,b?.y])
      }
      assert(trace.some(q=>q[5]<100));assert(trace.some(q=>q[8]!==undefined))
      return trace
    }
    const normal=run(60)
    for(const h of [30,120,144])assert.deepEqual(run(h),normal)
  })
 }
 group('practice guard & slow motion')
 test('B and L only apply in training and never alter the live round clock',()=>{
  const g=setup(),training=()=>g.inspect('trainBlock||trainSlow')
  assert(!training())
  g.tap('b');g.tap('l');assert(!training())
  // Keep this a pure clock check. The CPU can now throw a projectile
  // immediately from the opening position and cause a valid hitstop.
  g.select(3,1,false)[1].stun=60
  g.tap('b');g.tap('l');assert(!training())
  const timer=g.state().timer;g.frame(30);assert.equal(g.state().timer,timer-30)
  g.tap('Escape');g.select(3,1,true);assert(!training())
  g.tap('b');g.tap('l');assert(g.inspect('trainBlock&&trainSlow'))
  g.tap('Escape');assert(!training())
  g.select(3,1,false)[1].stun=60;assert(!training())
  const start=g.state().timer;g.frame(25);assert.equal(g.state().timer,start-25)
 })
 test('training dummy guards repeatedly, breaks and can be punished before recovering',()=>{
  const g=setup(),[p,o]=g.select(3,7,true)
  g.tap('b');g.frame(4)
  assert(o.block&&g.inspect('trainBlock'));assert.equal(o.guard,100)
  let count=0
  while(!o.guardLock&&count++<6){
   const prior=o.guard
   g.tap('d');g.until(()=>o.guard<prior)
   assert(!p.hits);assert(o.guardLock||o.block)
   if(!o.guardLock)g.until(s=>!p.atk&&!s.freeze)
  }
  assert(o.guardLock>0&&o.guard===0&&!o.block)
  const hp=o.hp
  // A second close strike punishes a broken guard without fabricating another opening.
  g.until(s=>p.atk&&p.atk.total-p.atk.age<=4&&!s.freeze)
  g.tap('a')
  g.until(()=>o.hp<hp,44)
  assert(p.hits===1&&hp-o.hp===(legacy?spec[3].normals.a.damage:o.lastImpact.damage))
  g.until(()=>!o.guardLock&&o.block)
  assert(o.guard>0&&o.guard<100)
  g.tap('b');g.frame(3);assert(!o.block&&!g.inspect('trainBlock'))
 })
 test('parry dummy only parries during a newly timed guard',()=>{
  const g=setup(),[p,o]=g.select(3,1,true)
  g.tap('d');g.until(()=>p.atk.age===p.atk.hit-3)
  g.tap('b');g.until(()=>o.message==='PARRY')
  assert(p.stun>0);assert.equal(o.hp,100);assert(o.parryCD>0)
  g.frame(88);assert(o.block&&!o.parryCD)
  g.tap('d');g.until(()=>o.message==='GUARD');assert(o.hp<100)
  assert(!p.stun&&o.guard<100)
 })
 test('R restores training resources and keeps both switches, Esc clears them',()=>{
  const g=setup(),[p,o]=g.select(3,7,true)
  g.tap('b');g.tap('l');g.frame(4)
  p.energy=45;o.hp=17;o.guard=12
  g.tap('r');g.frame(4)
  const [a,b]=g.state().players
  assert.equal(a.energy,100);assert.equal(b.hp,100);assert.equal(b.guard,100)
  assert(g.inspect('trainBlock&&trainSlow'));assert(b.block)
  g.tap('Escape');g.select(3,7,true);g.frame(3)
  assert(g.inspect('!trainBlock&&!trainSlow'));assert(!g.state().players[1].block)
 })
 test('training HUD exposes both shortcuts and updates when toggled',()=>{
  const g=setup(18,true)
  g.select(3,7,true);g.frame(4)
  const labels=()=>[...g.textLog].join(' ')
  assert.match(labels(),/\bB\b/i);assert.match(labels(),/\bL\b/i)
  assert.match(labels(),/GUARD OFF/);assert.match(labels(),/1[×x] SPEED/)
  const initial=new Set(g.textLog)
  g.click('b');g.click('l');g.frame(12)
  assert(g.inspect('trainSlow&&trainBlock'));assert(g.state().players[1].block)
  const changes=[...g.textLog].filter(x=>!initial.has(x))
  assert.match(changes.join(' '),/GUARD ON/);assert.match(changes.join(' '),/0\.5[×x] SPEED/)
  g.click('l');g.click('b');assert(g.inspect('!trainSlow&&!trainBlock'))
  return changes
 })
 for(const hz of [30,60,120,144])test(hz+' Hz slow practice halves time, pause freezes, full speed resumes',()=>{
  const g=setup(),[p,o]=g.select(3,7,true)
  const count=()=>g.inspect('t')
  g.tap('l');assert(g.inspect('trainSlow'))
  const start=count();g.frame(hz*2,hz);assert(Math.abs(count()-start-60)<=1)
  g.tap('p');const at=count();g.frame(hz,hz);assert.equal(count(),at);g.tap('p')
  g.tap('l');assert(!g.inspect('trainSlow'))
  const fast=count();g.frame(hz*2,hz);assert(Math.abs(count()-fast-120)<=1)
  assert.equal(p.hp,100);assert.equal(o.hp,100)
 })
 test('half-speed combo timing preserves damage, hits and meter',()=>{
  function trial(slow){
   const g=setup(),[p,o]=g.select(3,1,true)
   if(slow)g.tap('l')
   for(const k of 'dsd')g.tap(k,0)
   const duration=g.until(()=>p.lastResult?.label===spec[3].combos[0].name,180)
   return {duration,meter:p.energy,hits:p.hits,hp:o.hp,damage:p.lastResult.damage}
  }
  const a=trial(false),b=trial(true)
  assert(Math.abs(a.duration*2-b.duration)<=1)
  for(const k of ['meter','hits','hp','damage'])assert.equal(a[k],b[k])
  return {normal:a.duration,slow:b.duration}
 })
 group('assembled assets, pointer & drawing')
 test('all 20 base sheets, arena, five portrait sets and seven motion sheets embedded and unique',()=>{
  const expected=Array.from({length:assetCount},(_,i)=>'art'+i)
  for(const k of expected){
   assert(images[k],'missing '+k);assert(images[k].width>100&&images[k].height>100)
  }
  assert.equal(new Set(expected.map(k=>images[k].hash)).size,assetCount)
  assert(!/<(?:script|img)\b[^>]*\bsrc=["'](?:https?:|\/\/)/i.test(html),'external asset')
  assert.doesNotMatch(source,/sekhmet/i)
  return expected.map(k=>[images[k].width,images[k].height])
 })
 test('every portrait accepts a click, Q, practice and match buttons',()=>{
  const g=setup(805,true)
  for(const i of ids){
   g.click(String(i+1));assert.equal(g.state().pick,i)
   const old=g.state().rival;g.click('q');assert.notEqual(g.state().rival,old);assert.notEqual(g.state().rival,i)
  }
  g.click('t');g.until(s=>s.mode==='fight');assert(g.state().practice)
  g.tap('Escape');g.frame(7);g.click('enter');g.until(s=>s.mode==='fight');assert(!g.state().practice)
  assert.equal(g.faceDraws.size,5,'five portrait sets drawn')
 })
 test('G without WebGL keeps the fallback, controls, pause and restart available',()=>{
  const g=setup(91,true)
  g.tap('g');g.frame(8)
  const [p,o]=g.select(3,1,true)
  g.tap('g');g.frame(12)
  assert(g.sheetDraws.has(3)&&g.sheetDraws.has(1))
  assert.equal(p.hp,100);assert.equal(o.hp,100)
  g.tap('f');g.frame(8);g.tap('g');g.frame(70)
  assert.equal(p.lastResult?.label,spec[3].specialName)
  g.tap('p');g.tap('g');assert(g.state().pause)
  g.tap('p');g.tap('r');assert(!g.state().pause);assert.equal(g.state().players[1].hp,100)
 })
 test('right-click and shift-click assign rivals without changing the player',()=>{
  const g=setup(810,true)
  for(const i of ids){
   g.click(String(i+1));const original=g.state().rival
   g.click(String(i+1),{button:2});assert.equal(g.state().rival,original)
   for(const [offset,opts] of [[3,{button:2}],[5,{shiftKey:true}]]){
    const j=(i+offset)%n
    g.click(String(j+1),opts);assert.equal(g.state().pick,i);assert.equal(g.state().rival,j)
   }
  }
 })
 for(const i of ids)test(byName[i]+' drawing, audio and text calls',()=>{
  const g=setup(i+890,true),j=(i+1)%n
  const [player,rival]=g.select(i,j,true)
  assert(g.sheetDraws.has(i)&&g.sheetDraws.has(j),'fighter sheets drawn')
  g.tap('ArrowLeft',28);g.tap('ArrowRight',28);g.tap(' ');g.frame(60);g.tap('ArrowDown',8);g.tap('ArrowUp');g.frame(18)
  for(const key of legacy?'asd':'asde'){g.tap('r');g.tap(key);g.frame(57)}
  for(const q of spec[i].combos){
   g.tap('r');for(const key of q.keys)g.tap(key,0)
   g.frame(86)
   assert.equal(g.state().players[0].lastResult?.label,q.name)
  }
  g.tap('r');g.tap('f');g.frame(100);g.tap('p');g.frame(4);g.tap('Escape')
  assert.equal(g.state().mode,'select');assert.equal(player.id,i);assert.equal(rival.id,j)
 })
 test('arena, portraits and every sprite sheet rendered in smoke passes',()=>{
  for(let i=0;i<assetCount;i++)assert(visualKeys.has('art'+i),'asset not drawn '+i)
  assert(draws>0&&labels>0);return {draws,labels,audioCount}
 })
 test('usable motion frames are assigned once and each actor draws from their own row',()=>{
  const cells=new Set()
  assert.equal(meta.motion.length,n)
  for(const i of ids){
   const keys=meta.motion[i].map(cell=>cropKey(motionId(i),cell))
   keys.forEach(k=>cells.add(k))
   assert(keys.some(k=>motionKeys.has(k)),'no added motion rendered for '+byName[i])
  }
  assert.equal(cells.size,n*4)
  for(const k of motionKeys)assert(cells.has(k),'unregistered motion draw '+k)
 })
 test('all 320 registered poses can be drawn facing both directions',()=>{
  const g=setup(603,true)
  for(const i of ids)for(const dir of [1,-1])for(let pose=0;pose<16;pose++){
   const extra=pose>=12
   const cell=(extra?meta.motion:meta.atlas)[i][extra?pose-12:pose]
   assert.equal(g.renderPose({id:i,dir},pose),cropKey(extra?motionId(i):i,cell),byName[i]+' pose '+pose)
  }
 })
}
// Exercise the actual bundled Three math, materials and meshes without confusing
// a simulated GPU with the separate visual test on a physical browser.
function cpuGeometry(){
 if(modules||args.includes('--no3d'))return
 group('3D geometry & skeletal pose sampling')
 let T
 test('bundled Three loads offline and fighter functions are present',()=>{
  assert(threeScript,'missing three library')
  const env=sandbox({console:{...console,warn:noop},performance})
  new vm.Script(threeScript,{filename:'bundled-three.js'}).runInContext(env)
  T=env.THREE
  assert.equal(typeof T?.Box3,'function')
  const g=setup()
  for(const name of ['makeForge','forgeWarrior','poseRig'])assert.equal(g.inspect('typeof '+name),'function',name)
  return T.REVISION
 })
 if(!T)return
 const scene=setup(15),kit=scene.inspect('({makeForge,forgeWarrior,poseRig})')
 const H=kit.makeForge(T),examined=new WeakSet(),heads=new Set(),kits=new Set()
 const withCapes=new Set([0,3,5,6,8,9,11,12,13,16]),samplesById=[]
 const details=[],trials=[],profiles=new Set(),mapTextures=new Map()
 // Compare complete rig outputs on identical player states and identical ticks.
 // Differences in the pose must be attributable to the capture switch itself,
 // not a second game clock, randomness, physics changes or jaw movement.
 const captureRig=legacy?null:scene.inspect(`(H,r,p,o)=>{
   const old=captureEnabled
   try{captureEnabled=false;poseRig(H,r,p,o)}finally{captureEnabled=old}
 }`)
 const takeData=legacy?null:scene.inspect('motionTakes')
 function captureAudit(i){
  const off=kit.forgeWarrior(H,i)
  const stats={frames:0,contacts:0,angles:0,delta:0,changed:0,moves:{},weighted:0}
  trials[i]=stats
  return function(r,p,o){
   captureRig(H,off,p,o)
   const c=r.capture
   if(!c&&p.hp<=0)return
   assert(c,'missing capture object')
   assert(!off.capture||off.capture.weight===0,'disabled motion still carries weight')
   assert(typeof c.id==='string'&&takeData[c.key]?.id===c.id,'motion key and source differ')
   if(p.atk&&takeData.strike0_0)assert(c.key.startsWith('strike'+i+'_'),'Wrong fighter attack source '+c.key)
   assert(c.phase>=0&&c.phase<=1&&c.weight>=0&&c.weight<=1,'sample out of bounds')
   assert(c.v?.length===29&&c.v.every(Number.isFinite),'invalid sample channels')
   const take=takeData[c.key],span=take.span
   assert(c.frame>=span[0]-1e-5&&c.frame<=span[2]+1e-5,'motion frame outside source segment')
   const h=p.atk?.beats.includes(p.atk.age)
   if(h&&p.hp>0){
    assert(Math.abs(c.phase-.5)<.001&&Math.abs(c.frame-span[1])<.01,'capture apex missed hit '+[p.id,p.atk.kind,p.atk.age,c.key,c.phase,c.frame])
    assert(c.weight>.02,'inactive motion at hit')
    stats.contacts++
   }
   const body=['head','waist','chest','weapon']
   let delta=0,angle=0
   function compare(a,b){
    delta=Math.max(delta,a.position.distanceTo(b.position))
    angle=Math.max(angle,a.quaternion.angleTo(b.quaternion))
   }
   for(const bone of body)compare(r[bone],off[bone])
   for(let j=0;j<2;j++)for(const part of ['arm','lower','hand','thigh','shin','foot'])
      compare(r.limbs[j][part],off.limbs[j][part])
   assert(Number.isFinite(delta)&&Number.isFinite(angle),'non-finite capture pose')
   const changed=delta>.00025||angle>.001
   stats.delta=Math.max(stats.delta,delta)
   stats.angles=Math.max(stats.angles,angle)
   stats.frames++;captureStats.frames++
   if(c.weight>.01){
    captureStats.weighted++;stats.weighted++
    captureStats.takes[c.id]=(captureStats.takes[c.id]||0)+1
    captureStats.actionCounts[c.key]=(captureStats.actionCounts[c.key]||0)+1
    if(changed){
     stats.changed++;captureStats.changed++
     if(p.atk)stats.moves[p.atk.kind]=(stats.moves[p.atk.kind]||0)+1
    }
   }
   captureStats.maxDeltaMM=Math.max(captureStats.maxDeltaMM,Math.round(delta*1000))
   captureStats.angularDelta=Math.max(captureStats.angularDelta,Math.round(angle*180/Math.PI))
  }
 }
 // Compare vertex positions in each node's own coordinate frame. A limb's
 // translation, rotation or scale therefore cannot make this test pass.
 function localChanges(node,kind,filter=()=>true){
  const mesh=node?.children?.find(q=>q.isMesh)
  if(!mesh)return null
  const attrs=mesh.geometry.attributes, pos=attrs.position
  const ref=pos.array.slice(),v0=pos.version,indices=[]
  for(let k=0;k<pos.count;k++)if(filter(attrs,k))indices.push(k*3)
  let peak2=0,events=0,rangeTrips=0,lastVersion=v0
  function check(){
   if(!indices.length)return
   const buf=attrs.position.array
   let local2=0
   for(const k of indices){
    const dx=buf[k]-ref[k],dy=buf[k+1]-ref[k+1],dz=buf[k+2]-ref[k+2]
    const d=dx*dx+dy*dy+dz*dz
    if(!Number.isFinite(d))throw Error('nonfinite '+kind+' deformation, vertex '+k/3)
    if(d>local2)local2=d
   }
   peak2=Math.max(peak2,local2)
   if(local2>.00001**2)events++
   // A change must be present in the actual render buffer and reach the GPU.
   if(attrs.position.version>lastVersion)rangeTrips++
   lastVersion=attrs.position.version
  }
  function result(){return {kind,n:indices.length,mm:+(Math.sqrt(peak2)*1000).toFixed(4),events,uploads:rangeTrips}}
  return {check,result}
 }
 function observeSurface(r){
  const armBand=(a,i)=>Math.abs(a.position.getY(i)+.16)<.05
  const quadBand=(a,i)=>Math.abs(a.position.getY(i)+.26)<.075
  const clothBand=(a,i)=>a.cloth&&a.cloth.getX(i)!==0
  const list=[
   localChanges(r.head,'face',(a,i)=>a.face?.getX(i)>=1&&a.face.getX(i)<=4),
   localChanges(r.head,'blink',(a,i)=>a.face?.getX(i)>=64),
   ...r.limbs.map(l=>localChanges(l.arm,'arm',armBand)),
   ...r.limbs.map(l=>localChanges(l.thigh,'thigh',quadBand)),
   localChanges(r.waist,'waist',clothBand)
  ]
  if(withCapes.has(r.id))list.push(localChanges(r.cape,'cape',clothBand))
  if(!legacy){
   const att=r.head.children.find(q=>q.isMesh)?.geometry.attributes
   const z=att?.fiber,kind=att?.surfaceKind
   const classes={},colors=new Set(),sides=new Set()
   let strandPoints=0,dirs=0
   // Three and the executable are in separate vm contexts here. Three's
   // normalized getX compares constructors by identity across those realms.
   // Read the actual GPU storage so signed byte normalization stays exact.
   const divisor=z?.normalized?2**(8*z.array.BYTES_PER_ELEMENT-1)-1:1
   const fiberAt=(a,i)=>a.surfaceKind?.getX(i)===2&&!!a.fiber&&
     a.fiber.array[i*3]**2+a.fiber.array[i*3+1]**2+a.fiber.array[i*3+2]**2>.01*divisor**2
   if(kind)for(let i=0;i<kind.count;i++){
    const k=kind.getX(i)
    classes[k]=(classes[k]??0)+1
    if(k===9&&att.pigment)colors.add(att.pigment.array.slice(i*3,i*3+3).join(','))
    if(k===11)sides.add(Math.sign(att.position.getX(i)))
    if(fiberAt(att,i)){
     strandPoints++
     if(Math.abs(z.array[i*3])+.1*Math.abs(z.array[i*3+2])>.01*divisor)dirs++
    }
   }
   const rest=att.restPoint,checkRest=()=>rest?crypto.createHash('sha256').update(Buffer.from(rest.array.buffer,rest.array.byteOffset,rest.array.byteLength)).digest('hex'):null
   details[r.id]={classes,colors:colors.size,eyes:sides.size,strandPoints,dirs,groom:!!r.groom,itemSize:z?.itemSize,
    rest:checkRest(),checkRest,uniforms:r.material.uniforms}
   list.push(
    localChanges(r.head,'iris',(a,i)=>a.surfaceKind?.getX(i)===11),
    localChanges(r.head,'lip',(a,i)=>a.surfaceKind?.getX(i)===10),
    localChanges(r.head,'fiber',fiberAt),
    localChanges(r.head,'brow',(a,i)=>a.face?.getX(i)===2)
   )
   if(r.groom)list.push(localChanges(r.head,'flow',(a,i)=>fiberAt(a,i)&&a.face?.getX(i)!==2))
  }
  const peaks={blink:0,blinkOpen:1,n:0,shoulders:0}
  function inspect(){
   const b=r.expression?.blink
   if(b!==undefined){
    assert(Number.isFinite(b)&&b>=-.001&&b<=1.001,'blink fraction outside eyelid range '+b)
    peaks.blink=Math.max(peaks.blink,b);peaks.blinkOpen=Math.min(peaks.blinkOpen,b)
   }
   if(r.shoulders?.length===2){
    peaks.shoulders++
    for(let j=0;j<2;j++){
     const q=r.shoulders[j],base=r.limbs[j].arm.position
     assert(q.parent===r.root,'shoulder not on its independent mount')
     const gap=q.position.distanceTo(base)
     assert(gap<.215,'shoulder anchor separated by '+gap+'m')
    }
   }
   // Include all attack types, jump, guard and exit poses. Reduced frequency
   // snapshots for large meshes keep the complete roster run inexpensive.
   for(const q of list)if(q)q.check()
   peaks.n++;motionStats.frames++
  }
  function result(){return {...peaks,probe:list.filter(Boolean).map(q=>q.result())}}
  return {inspect,result,peaks}
 }
 function measure(rig){
  let meshes=0,tris=0
  const materials=new Set()
  assert(rig.root?.isObject3D);assert.equal(rig.limbs.length,2)
  for(const part of ['chest','head','waist','weapon']){
   const branch=rig[part]
   assert(branch?.children?.some(mesh=>mesh.isMesh),part+' missing')
   if(part==='head'||part==='weapon'){
    const first=branch.children.find(mesh=>mesh.isMesh)
    const points=first.geometry.attributes.position.array
    const id=crypto.createHash('sha256').update(Buffer.from(points.buffer,points.byteOffset,points.byteLength)).digest('hex')
    ;(part==='head'?heads:kits).add(id)
   }
  }
  if(spec[rig.id].prop==='Bow'){
   assert.equal(rig.strings.length,2);assert(rig.arrow)
  }else if([4,17].includes(rig.id)){
   assert.equal(spec[rig.id].prop,rig.id===4?'Saber':'Spear');assert(!rig.arrow);assert.equal(rig.strings.length,0);assert(rig.weapon&&rig.shield)
  }
  for(const pair of rig.limbs)for(const part of ['thigh','shin','foot','arm','lower','hand'])assert(pair[part]?.isObject3D,'missing limb '+part)
  rig.root.traverse(obj=>{
   if(!obj.isMesh)return
   meshes++
   const geo=obj.geometry,pos=geo?.attributes.position,index=geo?.index
   assert(pos?.count>=3,'missing or empty mesh')
   tris+=Math.floor((index?.count??pos.count)/3)
   for(const mat of [obj.material].flat()){
    assert(mat?.isMaterial,'unbound material');materials.add(mat)
    if(mat.color)valid(mat.color.r,mat.color.g,mat.color.b)
   }
   if(examined.has(geo))return
   for(const [attr,buffer] of Object.entries(geo.attributes)){
    assert(buffer.count>0,'empty attribute '+attr)
    assert.equal(buffer.count,pos.count,'mismatched vertex count '+attr)
    for(const val of buffer.array)if(!Number.isFinite(val))throw Error('bad geometry attribute '+attr)
   }
   if(index)for(const i of index.array)if(i>=pos.count||i<0)throw Error('index past end of vertex buffer')
   geo.computeBoundingBox();geo.computeBoundingSphere()
   assert(geo.boundingSphere.radius>0&&Number.isFinite(geo.boundingSphere.radius),'degenerate bounding sphere')
   examined.add(geo)
  })
  assert(meshes>=5&&tris>1000,'unexpectedly sparse fighter: '+meshes+' meshes, '+tris+' triangles')
  rigStats.meshMin=Math.min(rigStats.meshMin??meshes,meshes);rigStats.meshMax=Math.max(rigStats.meshMax,meshes)
  rigStats.triangleMin=Math.min(rigStats.triangleMin??tris,tris);rigStats.triangleMax=Math.max(rigStats.triangleMax,tris)
  return {meshes,tris,materials:materials.size}
 }
 for(const i of ids)test(byName[i]+' finite geometry and independently moving joints',()=>{
  const g=scene
  if(g.state().mode!=='select')g.tap('Escape')
  const [p,o]=g.select(i,(i+1)%n,true)
  const begin=performance.now(),rig=kit.forgeWarrior(H,i),geometry=measure(rig)
  const built=performance.now()-begin,beginPose=samples.length
  const checkCapture=legacy?null:captureAudit(i)
  const initial=new Map(),moving=new Set(),bounds=new T.Box3(),size=new T.Vector3()
  // Use each garment's actual longest seam. Long surcoats have different
  // reach than mail and short plates. Record the hinge and the final resolved
  // cloth separately, to detect a seam flipping across a leg in one step.
  const wrap=rig.fabric.wrap,cloth=rig.fabric.s
  let reach=0,peakClothStep=0,peakBend=0,clothSteps=0
  for(const b of wrap.links)reach=Math.max(reach,Math.hypot(b.fall,b.dr))
  const previousCloth=cloth.pos.slice(),previousAngles=wrap.angle.slice()
  let baseline,observed=0,lastActor,lastTick,lastPos,audit
  function sample(p,o){
   const begin=performance.now()
   kit.poseRig(H,rig,p,o)
   samples.push(performance.now()-begin)
   if(checkCapture)checkCapture(rig,p,o)
   rig.root.updateMatrixWorld(true)
   const stepRig=rig.limbs.flatMap(l=>[l.foot,l.hand])
   for(let k=0;k<wrap.angle.length;k++){
    const a=wrap.angle[k]
    assert(a>=-.1001&&a<=1.4001,'cloth hinge out of bounds '+a)
    peakBend=Math.max(peakBend,a)
   }
   if(lastActor===p&&g.n===lastTick+1){
    for(let k=0;k<wrap.angle.length;k++)assert(Math.abs(wrap.angle[k]-previousAngles[k])<=.311,'cloth impulse exceeded angular limit')
    let maxStep2=0
    for(const {j} of wrap.links){
     const dx=cloth.pos[j]-previousCloth[j],dy=cloth.pos[j+1]-previousCloth[j+1],dz=cloth.pos[j+2]-previousCloth[j+2]
     maxStep2=Math.max(maxStep2,dx*dx+dy*dy+dz*dz)
    }
    peakClothStep=Math.max(peakClothStep,Math.sqrt(maxStep2));clothSteps++
    for(const [idx,part] of stepRig.entries()){
     const which=idx%2?'peakHandCm':'peakFootCm'
     rigStats[which]=Math.max(rigStats[which],Math.round(100*part.position.distanceTo(lastPos[idx])))
    }
    rigStats.peakBladeDegrees=Math.max(rigStats.peakBladeDegrees,Math.round(180/Math.PI*lastPos[4].angleTo(rig.weapon.quaternion)))
    for(const [index,arm] of rig.limbs.entries()){
     const movement=arm.lower.position.distanceTo(lastPos[5+index])
     const twist=arm.hand.quaternion.angleTo(lastPos[7+index])*180/Math.PI
     contactStats.maxElbowMM=Math.max(contactStats.maxElbowMM,Math.round(movement*1000))
     contactStats.maxWristDeg=Math.max(contactStats.maxWristDeg,Math.round(twist))
     contactStats.elbows++
     assert(movement<.401,'elbow discontinuity '+movement+' in '+p.atk?.kind+' at '+p.atk?.age)
     assert(twist<108.01,'wrist rotation discontinuity '+twist+' hand '+index+' in '+p.atk?.kind+' at '+p.atk?.age)
    }
   }
   previousCloth.set(cloth.pos);previousAngles.set(wrap.angle)
   lastActor=p;lastTick=g.n
   lastPos=[...stepRig.map(node=>node.position.clone()),rig.weapon.quaternion.clone(),...rig.limbs.map(l=>l.lower.position.clone()),...rig.limbs.map(l=>l.hand.quaternion.clone())]
   for(const L of rig.limbs){
    const thigh=L.thigh.position.distanceTo(L.shin.position),shin=L.shin.position.distanceTo(L.foot.position)
    const upper=L.arm.position.distanceTo(L.lower.position),forearm=L.lower.position.distanceTo(L.hand.position)
    assert(thigh>.35&&thigh<.52&&shin>.35&&shin<.54,'out of range leg segment '+[thigh,shin])
    assert(upper>.255&&upper<.42&&forearm>.25&&forearm<.42,'out of range arm segment '+[upper,forearm])
   }
   const main=rig.gear.bow?1:0
   assert(rig.weapon.position.distanceTo(rig.limbs[main].hand.position)<.005,'hand lost weapon')
   if(!legacy&&rig.throwing){
    assert(rig.throwMesh&&rig.throwMesh.parent===rig.weapon,'missing thrown prop')
    assert.equal(p.atk.kind,'e');assert(!ranged.has(i))
    assert(rig.primary.every(q=>!q.visible),'primary intersects auxiliary gear')
    assert.equal(rig.throwMesh.visible,spec[i].distance.kind==='bullet'||p.atk.age<p.atk.hit,'mis-timed throw prop')
    if(rig.throwMesh.visible){combatStats.throws++;propUsers.add(i)}
   }else if(!legacy&&rig.throwMesh){
    assert(!rig.throwMesh.visible&&rig.primary.some(q=>q.visible),'primary weapon did not return')
   }
   if(rig.gear.grip&&!rig.throwing){
    const grip=new T.Vector3(...rig.gear.grip).applyQuaternion(rig.weapon.quaternion).add(rig.weapon.position)
    assert(grip.distanceTo(rig.limbs[1].hand.position)<.008,'support hand separated from grip')
    contactStats.supportHand++
   }
   function seated(index,object,internalAxis=[0,1,0]){
    const gripAxis=new T.Vector3(...internalAxis).applyQuaternion(object.quaternion)
    const handAxis=new T.Vector3(0,1,0).applyQuaternion(rig.limbs[index].hand.quaternion)
    const discrepancy=gripAxis.distanceTo(handAxis)
    contactStats.axisError=Math.max(contactStats.axisError,discrepancy)
    contactStats.wrist++
    assert(discrepancy<1e-5,'wrist missed grip axis '+discrepancy)
   }
   seated(main,rig.weapon)
   if(rig.gear.grip&&!rig.throwing)seated(1,rig.weapon,rig.id===2?[0,0,1]:[0,1,0])
   if(rig.hasShield){
    seated(1,rig.shield)
    const handle=new T.Vector3(...rig.gear.handle).applyQuaternion(rig.shield.quaternion).add(rig.shield.position)
    const gap=handle.distanceTo(rig.limbs[1].hand.position)
    contactStats.shieldErrorMM=Math.max(contactStats.shieldErrorMM,gap*1000)
    contactStats.shield++
    assert(gap<.003,'wrist separated from shield '+gap)
   }
   rig.root.traverse(obj=>{
    for(const val of obj.matrixWorld.elements)if(!Number.isFinite(val))throw Error('invalid transform '+obj.name)
    if(obj===rig.root)return
    if(!initial.has(obj))initial.set(obj,obj.matrix.clone())
    else if(!obj.matrix.equals(initial.get(obj)))moving.add(obj)
   })
   bounds.setFromObject(rig.root).getSize(size)
   assert([size.x,size.y,size.z].every(v=>Number.isFinite(v)&&v>0),'empty rig')
   const diag=size.length()
   if(baseline===undefined)baseline=diag
   assert(diag<=baseline*4&&diag>=baseline*.08,'unstable rig size '+diag+' vs '+baseline)
   if(!audit)audit=observeSurface(rig)
   if(observed%3===0||g.state().freeze||rig.expression?.blink>.4)audit.inspect()
   rigStats.sampled++;observed++
  }
  sample(p,o)
  const idle=size.toArray().map(v=>+v.toFixed(3))
  function frames(count){
   for(let j=0;j<count;j++){
    const s=g.frame()
    if(!quick||s.players[0].atk?.kind==='s'||j%4===0||j===count-1)sample(...s.players)
   }
  }
  g.down('ArrowLeft');frames(spec[i].stride);g.up('ArrowLeft')
  g.down('ArrowRight');frames(spec[i].stride);g.up('ArrowRight')
  g.down('ArrowDown');frames(10);g.up('ArrowDown')
  g.tap(' ',0);frames(45);g.tap('ArrowUp',0);frames(15)
  for(const q of ['a','s','d','f',...(legacy?[]:['e']),...spec[i].combos.map(q=>q.keys)]){
   g.tap('r')
   if(q==='e'){const [a,b]=g.state().players;a.x=300;b.x=800;b.regen=160}
   for(const k of q)g.tap(k,0)
   frames(q.length>1?78:q==='f'?84:q==='e'?59:45)
  }
  // Observe at least one unprompted blink while settled. A hurt expression
  // alone should never count as the idle blink cycle.
  g.tap('r')
  let closed=false,reopened=false
  for(let k=0;k<420&&!reopened;k+=3){
   const s=g.frame(3)
   sample(...s.players)
   if(rig.expression?.blink>.6)closed=true
   if(closed&&rig.expression?.blink<.15)reopened=true
  }
  g.tap('Escape')
  const [a,b]=g.select((i+1)%n,i,true)
  sample(b,a);g.tap('d')
  for(let j=0;j<47;j++){g.frame();if(j%3===0)sample(b,a)}
  g.tap('Escape')
  const [winner,loser]=g.select((i+1)%n,i,false)
  loser.hp=0;loser.stun=8;g.frame()
  assert.equal(g.state().mode,'result')
  for(let n=0;n<35;n++){g.frame();if(!quick||n%6===0)sample(loser,winner)}
  assert(rig.waist.position.y<.57,'loser is still standing')
  assert(moving.size>=12,'too few animated components: '+moving.size)
  for(const pair of rig.limbs)for(const part of ['thigh','shin','foot','arm','lower','hand'])assert(moving.has(pair[part]),'non-moving limb '+part)
  assert(moving.has(rig.weapon)&&moving.has(rig.head),'static gear or head')
  samplesById[i]={...audit.result(),closed,reopened,reach,peakClothStep,peakBend,clothSteps}
  combatStats.costs.push([byName[i],Math.round(built),geometry.tris,poseMs(samples.slice(beginPose)).median])
  rigStats.completed++;rigStats.movingMin=Math.min(rigStats.movingMin??moving.size,moving.size)
  return {...geometry,moving:moving.size,idle,observed}
 })
 test('all fighters have distinct head meshes and varied weapon geometry',()=>{
  assert.equal(heads.size,n);assert(kits.size>=15);return {heads:heads.size,kits:kits.size}
 })
 if(!legacy)test('all secondary throw rigs activate and move independently',()=>{
  assert.deepEqual([...propUsers],ids.filter(i=>!ranged.has(i)))
  assert(combatStats.throws>=17&&samples.length>1600)
  return {props:propUsers.size,visible:combatStats.throws,pose:poseMs()}
 })
 group('local face, muscle, shoulder & garment motion')
 for(const i of ids){
  const result=samplesById[i],name=byName[i]
  function verifyMotion(kind,min,max,count=1){
   assert(result,'pose run did not complete')
   const all=result.probe.filter(x=>x.kind===kind)
   assert.equal(all.length,count,'missing '+kind+' surface')
   for(const p of all){
    assert(p.n>0&&p.mm>=min&&p.mm<max&&p.events>=2&&p.uploads>=2,'motion check failed '+JSON.stringify(p))
    motionStats.peakMM[kind]=Math.max(motionStats.peakMM[kind]||0,p.mm)
   }
   motionStats[kind]++
   return all
  }
  test(name+' eyelids close and reopen while idle, facial vertices update',()=>{
   assert(result?.closed&&result.reopened,'no autonomous closing and reopening cycle')
   return [verifyMotion('face',.15,130),verifyMotion('blink',.3,20)]
  })
  test(name+' local upper-arm and thigh contraction on both sides',()=>{
   return [verifyMotion('arm',.08,40,2),verifyMotion('thigh',.08,50,2)]
  })
  test(name+' flexible waist surface and attached shoulder mounts',()=>{
   assert(result?.n&&result.shoulders===result.n,'shoulder did not follow each pose')
   motionStats.shoulders++
   const {reach,peakClothStep,peakBend,clothSteps}=result
   assert(reach>.1&&reach<.7&&clothSteps>6,'insufficient garment samples')
   assert(peakClothStep<.2,'cloth movement of '+peakClothStep+' metres within a single tick')
   motionStats.peakMM.clothStep=Math.max(motionStats.peakMM.clothStep||0,Math.round(1000*peakClothStep))
   // Chord spanning the full 1.50 radian range, with room for 6 cm of
   // local contact displacement at the outside of the garment.
   const limit=1000*(2*reach*Math.sin(.75)+.06)
   return {waist:verifyMotion('waist',.12,limit),limit,peakClothStep,peakBend,clothSteps}
  })
  if(withCapes.has(i))test(name+' cape vertices respond independently of rigid mount',()=>verifyMotion('cape',.4,1750))
  if(!legacy){
   const detail=details[i]
   function moved(kind,min,max){
    const p=result?.probe.find(v=>v.kind===kind)
    assert(p&&p.n>0&&p.events>=2&&p.uploads>=2&&p.mm>min&&p.mm<max,kind+' '+JSON.stringify(p))
    return p.mm
   }
   test(name+' skin shell, tinted lips, jaw and paired moving irises',()=>{
    assert(detail,'missing head probes')
    assert(detail.classes[9]>300&&detail.classes[10]>16&&detail.classes[11]>18&&detail.classes[3]>10,'missing skin, lips or eye detail '+JSON.stringify(detail.classes))
    assert(detail.eyes===2&&detail.colors>8,'missing bilateral irises or natural skin gradients')
    surfaceStats.peakLipMM=Math.max(surfaceStats.peakLipMM,moved('lip',.06,24))
    surfaceStats.peakIrisMM=Math.max(surfaceStats.peakIrisMM,moved('iris',.02,10))
    moved('brow',.06,16)
    surfaceStats.face++;surfaceStats.eyes++
    return {...detail,uniforms:undefined}
   })
   test(name+' authored hair direction and moving strand geometry',()=>{
    assert(detail?.strandPoints>32&&detail.dirs>16&&detail.itemSize===3,'insufficient tangent data '+JSON.stringify(detail))
    surfaceStats.detailVertices+=detail.strandPoints
    surfaceStats.minFiberVertices=Math.min(surfaceStats.minFiberVertices??Infinity,detail.strandPoints)
    surfaceStats.peakFiberMM=Math.max(surfaceStats.peakFiberMM,moved('fiber',.04,180))
    if(detail.groom){moved('flow',.02,180);surfaceStats.dynamicHair++}
    surfaceStats.hair++
    return {...detail,uniforms:undefined}
   })
   test(name+' shared loaded texture maps and stable bind coordinates',()=>{
    assert(detail?.rest&&detail.checkRest()===detail.rest,'texture coordinates drifted with facial deformation')
    const u=detail.uniforms
    assert.equal(u.materialMaps?.value,1,'maps not assigned')
    if(!legacy)assert.equal(u.haveWork?.value,1,'missing v9 hybrid material detail')
    for(const [uniform,id] of [['epidermis','skinAtlas'],['relief','reliefAtlas'],...legacy?[]:[['workmanship','material9']]]){
     const tex=u[uniform]?.value
     assert(tex?.isTexture&&tex.image?.id===id&&tex.version>0,'invalid map '+id)
     assert.equal(tex.image.naturalWidth,images[id].width)
     if(mapTextures.has(id))assert(tex===mapTextures.get(id),'duplicate texture allocation '+id)
     else mapTextures.set(id,tex)
    }
    const color=u.complexion.value.toArray()
    assert(color.every(Number.isFinite)&&color[0]>=0&&color[1]>=0&&color[2]>0)
    profiles.add(color.join(','))
    return color
   })
   test(name+' motion curves change poses on A, S, D, F and E and align with hit frames',()=>{
    const sample=trials[i]
    assert(sample?.frames>40&&sample.changed>15,'insufficient capture changes '+JSON.stringify(sample))
    for(const k of 'asdfe')assert(sample.moves[k]>0,'no movement variation on '+k+' '+JSON.stringify(sample))
    if(!quick)assert(sample.contacts>=5,'insufficient verified active frames '+sample.contacts)
    captureStats.fighters++
    return sample
   })
  }
 }
 if(!legacy){
  test('capture library has varied, finite, source-indexed and nonconstant trajectories',()=>{
   const signatures=new Set()
   for(const [k,q] of Object.entries(takeData)){
    const [a,b,c]=q.span
    const study=q.id.startsWith('study/')&&q.id==='study/'+k.slice(6).replace('_','/')&&q.rows.length===33
    assert(k.length&&q.label?.length&&(/^\d+_\d+$/.test(q.id)||study)&&a<b&&b<c,'source missing on '+k)
    assert(q.rows.length>=5&&q.rows.every(r=>r.length===29&&r.every(Number.isFinite)),'malformed motion '+k)
    const bytes=q.rows.map(r=>r.join(','))
    assert(new Set(bytes).size>=5,'constant curve '+k)
    signatures.add(crypto.createHash('sha256').update(bytes.join('/')).digest('hex'))
   }
   assert.equal(signatures.size,Object.keys(takeData).length)
   assert(signatures.size>=5&&Object.keys(captureStats.takes).length>=3,'insufficient motion variety')
   assert.equal(captureStats.fighters,20)
   return {count:signatures.size,...captureStats}
  })
  test('face and fiber data reach all twenty models, with secondary movement on long hair',()=>{
   assert.equal(surfaceStats.face,20);assert.equal(surfaceStats.hair,20)
   assert(surfaceStats.dynamicHair>=2)
   assert.equal(profiles.size,20)
   return surfaceStats
  })
 }
 if(rigOnly)return
 // The WebGLRenderer boundary is the only fake in the 3D path. Upstream geometry
 // and camera transforms use the real Three bundle. GPU shader compilation and
 // pixel-level output must still be checked separately in a browser.
 group('armory, scene composition & hot switching')
 const gl={context:{},lib:{...T},useDepth:true}
 const calls=[]
 gl.lib.WebGLRenderer=class{
  constructor({canvas}){this.domElement=canvas;this.capabilities={isWebGL2:gl.useDepth}}
  setClearColor(){}
  setRenderTarget(target){this.target=target}
  setSize(w,h){this.domElement.width=w;this.domElement.height=h}
  render(s,camera){
   assert(s.isScene&&camera.isCamera)
   s.updateMatrixWorld(true);camera.updateMatrixWorld(true)
   if(s.name==='landscape8'){assert(s.children.length);shownScenes.add(s);return}
   assert(s.children.length===1||s.children.length===2)
   if(this.target){
    assert(s.overrideMaterial?.isMeshDepthMaterial&&this.target.depthTexture?.isDepthTexture)
    assert(!s.overrideMaterial.colorWrite)
    this.depth??=new Map()
    this.depth.set(this.target.depthTexture,camera)
    rigStats.depthPasses++
    return
   }
   assert(!s.overrideMaterial)
   for(const r of s.children){
    for(const m of r.matrixWorld.elements)assert(Number.isFinite(m))
    assert(r.children.length>=12,'missing bones')
    const uniforms=r.children[0].children[0].material.uniforms
    if(this.capabilities.isWebGL2&&this.domElement.width>=1280){
     assert(uniforms.useShade.value&&this.depth?.has(uniforms.sunMap.value))
     assert(uniforms.sun.value?.elements.every(Number.isFinite))
     if(this.domElement.width>1280){
      assert(uniforms.useContact.value&&this.depth?.has(uniforms.contactMap.value))
      assert.notEqual(uniforms.sunMap.value,uniforms.contactMap.value)
      assert.equal(this.depth.size,2)
      assert.equal(this.depth.get(uniforms.contactMap.value),camera)
     }else{
      assert(!uniforms.useContact.value,'contact map not released at 720p')
      assert.equal(this.depth.size,1)
     }
    }else{
     assert.equal(uniforms.useShade.value,0)
     assert.equal(uniforms.useContact.value,0)
    }
    const ndc=r.children[0].getWorldPosition(new T.Vector3()).project(camera)
    valid(ndc.x,ndc.y,ndc.z)
    // Closeup and portrait framing deliberately crop the pelvis; the head and
    // chest positions in those frames are checked below once the lens settles.
    if(s.children.length===2||camera.zoom===1)
     assert(Math.abs(ndc.x)<1.12&&Math.abs(ndc.y)<1.12&&Math.abs(ndc.z)<=1,'projected trunk outside camera '+JSON.stringify(ndc))
   }
   if(s.children.length===2)assert(s.children[0].scale.x*s.children[1].scale.x<0,'fighters face same direction')
   this.depth?.clear()
   calls.push(s.children.length);rigStats.scenes++
  }
 }
 if(!legacy){
  test('armory model toggle operates by keyboard and pointer, remembers each fighter independently',()=>{
   const g=setup(352,true,gl)
   assert(heroIDs.includes(3)&&heroIDs.includes(1))
   g.click('v')
   const rig=g.inspect('forge.model(pick)')
   assert(rig.hero9.mesh.visible&&!rig.chest.visible)
   g.tap('u');g.frame()
   assert(!rig.hero9.mesh.visible&&rig.chest.visible,'U failed to restore the classic model')
   g.tap('2');g.frame()
   const rival=g.inspect('forge.model(pick)')
   assert(rival.hero9.mesh.visible&&!rival.chest.visible,'another fighter lost their detailed model')
   g.tap('4');g.frame();assert(!rig.hero9.mesh.visible&&rig.chest.visible)
   g.click('u');assert(rig.hero9.mesh.visible&&!rig.chest.visible,'pointer failed to restore detailed model')
   g.tap('t');g.until(s=>s.mode==='fight')
   assert(rig.hero9.mesh.visible&&g.inspect('show3&&available3'))
  })
  if(embeddedMaps.size)for(const legacyAPI of [false,true])test('lazy map loading and eviction using '+(legacyAPI?'data URI':'native byte decoder'),()=>{
   const flat=setup(512,true)
   flat.frame(18);assert.equal(flat.mapLoads.length,0,'2D fallback warmed 3D textures')
   const g=setup(511,true,gl,null,legacyAPI)
   assert.equal(g.mapLoads.length,0,'preload blocked roster')
   g.frame(18)
   assert.deepEqual(g.mapLoads.slice().sort(),['hero1a','hero1n','hero1r','hero3a','hero3n','hero3r'])
   g.frame(8);assert.equal(g.mapLoads.length,6,'preloaded textures fetched twice')
   assert.equal(g.liveUrls.size,0,'temporary URLs leaked')
   for(const i of heroIDs.slice(0,5)){
    g.inspect('heroMaps9('+i+')')
    assert(g.inspect('imageShelf9.size')<=3,'decoded image cache grew past its limit')
   }
   assert.equal(g.liveUrls.size,0)
   return g.mapLoads.length
  })
  for(const i of probeIDs)test(byName[i]+' delayed hero maps activate in play and deform through an attack',()=>{
   let image
   const g=setup(333+i,true,gl,nodes=>{
    image=nodes['hero'+i+'n'];image.complete=false;image.naturalWidth=0
   })
   const [p,o]=g.select(i,i===1?3:1,true)
   const rig=g.inspect('forge.model(pick)')
   assert(!rig.hero9?.mesh.visible&&rig.chest.visible&&g.inspect('show3&&available3'))
   image.complete=true;image.naturalWidth=image.width;image.fireLoad?.();g.frame(3)
   const hero=rig.hero9
   assert(hero?.mesh.visible&&!rig.skipHero9,'fitted model did not activate')
   assert(!rig.chest.visible&&!rig.head.visible&&rig.weapon.visible,'incorrect layer visibility')
   const {mesh}=hero,{attributes,index}=mesh.geometry
   const {position,normal,restPoint,uv}=attributes,uniforms=mesh.material.uniforms
   // Check the fitted surface itself. Valid joint transforms alone would
   // miss an offset sleeve, empty helmet, or foot sliding high above ground.
   let maxWristGap=0
   const boots=mesh.children.find(child=>child.geometry?.attributes?.dye)
   assert.equal(!!boots,i!==7,'missing fitted shoe or incorrect barefoot style')
   const suit=mesh.children.find(child=>child.geometry?.attributes?.panel)
   assert(suit?.visible,'missing tailored clothing')
   assert.equal(suit.material.uniforms.loom.value.image.depth,6)
   function checkFit(ground){
    const bracer=suit.children[0]
    assert(bracer&&bracer.geometry.attributes.position.count===1200,'missing forearm sleeves')
    assert(bracer.geometry.attributes.position.array.every(Number.isFinite),'invalid cuff coordinates')
    if(ground){
     assert(bracer.visible,'hidden forearm sleeves')
     bracer.geometry.computeBoundingBox()
     assert(bracer.geometry.boundingBox.min.y>.14&&bracer.geometry.boundingBox.max.y<2.35,'misplaced sleeve')
    }
    const panels=suit.geometry
    assert(panels.attributes.position.count>500&&panels.index.count>1000,'garment detail')
    assert(panels.attributes.position.array.every(Number.isFinite)&&panels.attributes.normal.array.every(Number.isFinite),'bad garment deformation')
    panels.computeBoundingBox()
    assert(panels.boundingBox.min.y>.1&&panels.boundingBox.max.y<2.4,'garment extent '+JSON.stringify(panels.boundingBox))
    if(boots){
     const g=boots.geometry
     assert(g.attributes.position.count>=800&&g.index.count>1200)
     assert(g.attributes.position.array.every(Number.isFinite)&&g.attributes.normal.array.every(Number.isFinite))
     g.computeBoundingBox()
     if(ground)assert(Math.abs(g.boundingBox.min.y)<.045,'shoe contact '+g.boundingBox.min.y)
    }
    if(i===2&&!rig.throwing){
     const hand=rig.limbs.find(l=>l.sign<0).hand
     assert(Math.abs(hand.quaternion.dot(rig.weapon.quaternion))>.999,'knife roll diverged from glove')
    }
    const a=position.array
    for(const part of [rig.head,...rig.limbs.map(l=>l.hand)]){
     const p=part.position
     let min=Infinity
     for(let k=0;k<a.length;k+=3){
      const d=(a[k]-p.x)**2+(a[k+1]-p.y)**2+(a[k+2]-p.z)**2
      if(d<min)min=d
     }
     assert(min<.125**2,'mesh too far from '+(part===rig.head?'head':'grip')+' '+Math.sqrt(min))
     if(part!==rig.head)maxWristGap=Math.max(maxWristGap,Math.sqrt(min))
    }
    if(ground){
     const floor=Math.min(...rig.limbs.map(l=>l.foot.position.y-.093))
     mesh.geometry.computeBoundingBox()
     const box=mesh.geometry.boundingBox
     assert(Math.abs(box.min.y-floor)<.065,'unexpected distance from ground '+[box.min.y,floor])
     assert(box.max.y>1.3&&box.max.y<2.4,'unexpected total model height')
    }
   }
   checkFit(true)
   assert.equal(position.count,g.inspect('heritage9[pick].n'))
   assert.equal(uv.count,position.count);assert(index.count>15000)
   assert.equal(uniforms.workmanship.value.image.id,'material9')
   assert.equal(uniforms.environment,rig.material.uniforms.environment)
   assert.equal(uniforms.stains,rig.material.uniforms.stains)
   for(const [name,s] of [['dye9','a'],['bump9','n'],['metal9','r']]){
    const map=uniforms[name].value
    assert(map.isTexture&&map.version>0&&!map.flipY)
    assert.equal(map.image.id,'hero'+i+s)
   }
   const old=position.array.slice(),rest=restPoint.array.slice()
   g.tap('d');g.frame(12)
   assert.equal(p.atk?.kind,'d');assert.equal(mesh,rig.hero9.mesh)
   checkFit(false)
   assert(position.array.every(Number.isFinite)&&normal.array.every(Number.isFinite))
   assert(restPoint.array.every((n,k)=>n===rest[k]),'bind pose was overwritten')
   let moved=0,peak=0
   for(let k=0;k<old.length;k+=3){
    const d=Math.hypot(...[k,k+1,k+2].map(j=>position.array[j]-old[j]))
    if(d>.003)moved++
    peak=Math.max(d,peak)
   }
   assert(moved>position.count*.1&&peak>.04&&peak<3,'unexpected deformation '+[moved,peak])
   if(!quick)for(const key of ['a','s','f','e']){
    g.tap('r');g.tap(key);g.frame(10)
    assert(mesh.visible&&g.inspect('show3&&available3'))
    checkFit(false)
   }
   g.tap('r');g.tap('g');g.frame(2);assert(!g.inspect('show3'));assert(g.sheetDraws.has(i))
   g.tap('g');g.frame(2);assert(g.inspect('show3&&available3'));assert(mesh.visible)
   heroStats[i]={...heroStats[i],moved,peak,maxWristGap}
   return {moved,peak,maxWristGap}
  })
  test('landscape follows arena state with perspective floor, shared lion mesh and all three surface maps',()=>{
   const g=setup(198,true,gl)
   g.select(3,1,true)
   const land=g.inspect('forge.land')
   assert(land&&shownScenes.has(land.scene),'landscape did not reach renderer')
   const {group,camera,u,atlas,scene}=land
   assert(camera.isPerspectiveCamera)
   assert.equal(atlas.length,4)
   assert.equal(new Set(atlas.map(tex=>tex.image.id)).size,4)
   const ground=scene.children.find(b=>b.isMesh)
   const track=ground.geometry.attributes.position
   assert(new Set(Array.from({length:track.count},(_,j)=>track.getZ(j))).size>=2)
   assert.equal(group.children.length,2)
   const [a,b]=group.children
   assert.equal(a.geometry,b.geometry);assert(a.position.x*b.position.x<0)
   const {attributes,index}=a.geometry,n=attributes.position.count
   assert(n>5000&&index.count>15000&&index.count%3===0)
   for(const key of ['position','normal','uv']){
    assert.equal(attributes[key].count,n);assert(attributes[key].array.every(Number.isFinite))
   }
   assert(index.array.every(j=>j>=0&&j<n))
   for(const [key,name] of [['bronze8','bronze'],['rm8','rough'],['bump8','bump']]){
    assert.equal(a.material.uniforms[key].value.image.id,name)
   }
   const places=new Set()
   const props=['Brazier','Plinth','Moorings','Standards']
   const grain=u.grain9.value.image
   assert.equal(grain.width,256);assert.equal(grain.height,256)
   assert.equal(grain.data.length,4*256*256)
   for(let k=0;k<4;k++){
    const place=g.inspect('arenaIndex')
    places.add(place);assert.equal(group.visible,place===1)
    assert.equal(u.place.value,place);assert.equal(u.plate.value,atlas[place])
    assert.equal(scene.getObjectByName('Firelight').visible,place===0)
    for(let j=0;j<4;j++)assert.equal(!!scene.getObjectByName(props[j])?.visible,place===j)
    const geo=scene.getObjectByName(props[place]).geometry,verts=geo.attributes.position.count
    assert(verts>1000&&geo.index.count%3===0&&geo.index.count>2000)
    assert(geo.index.array.every(i=>i>=0&&i<verts))
    for(const k of ['position','normal','finish9']){
     assert.equal(geo.attributes[k].count,verts);assert(geo.attributes[k].array.every(Number.isFinite))
    }
    g.tap('j');g.frame(3);assert.equal(g.inspect('forge.land.scene'),scene)
   }
   assert.equal(places.size,4)
   return {vertices:n,triangles:index.count/3}
  })
  test('wound channels and armor integrity reach the live mesh and reset on all fighters',()=>{
   const g=setup(837,true,gl)
   const [p,o]=g.select(3,7,true)
   g.tap('d');g.until(s=>s.freeze>0);g.frame()
   const uniforms=i=>g.inspect('forge.model(players['+i+'].id).material.uniforms')
   const a=uniforms(0),b=uniforms(1)
   assert(b.stains.value.x>0&&a.stains.value.z>0)
   assert(Math.abs(b.integrity.value-o.armorHP/100)<1e-5)
   g.tap('r');g.frame(3)
   for(const u of [a,b])assert(u.integrity.value===1&&!u.stains.value.x&&!u.stains.value.y&&!u.stains.value.z)
   g.tap('h');g.tap('h');assert.equal(g.inspect('goreLevel'),0)
   g.tap('d');g.until(s=>s.freeze>0);g.frame()
   assert(!b.stains.value.x&&!a.stains.value.z)
  })
  test('every E attack animates with capture disabled and no release point becomes non-finite',()=>{
   const g=setup(532,true,gl)
   g.tap('c');assert.equal(g.inspect('captureEnabled'),false)
   const launcher=g.inspect('(x)=>releasePoint(forge.model(x.id),x,forge.H)')
   let tries=0
   for(const i of ids){
    const [p,o]=g.select(i,(i+1)%n,true)
    p.x=255;o.x=755;o.regen=230
    g.tap('e')
    g.until(()=>p.atk.age===p.atk.hit-1)
    assert(g.inspect('show3&&available3'))
    const point=launcher(p)
    assert(Number.isFinite(point?.x)&&Number.isFinite(point?.y),'failed release point '+byName[i])
    g.until(()=>p.hits===1)
    assert(g.inspect('show3&&available3'))
    assert(!g.inspect('forge.model(pick).capture?.weight'))
    g.tap('Escape');tries++
   }
   return tries
  })
 }
 test('armory cycles every fighter, supports drag, pointer buttons and motion previews',()=>{
  const g=setup(67,true,gl)
  assert(g.inspect('available3'))
  g.click('v')
  assert(g.inspect('modelView'));assert.equal(calls.at(-1),1)
  const before=g.inspect('modelAngle')
  g.pointer('pointerdown',640,180);g.pointer('pointermove',920,180);g.pointer('pointerup',920,180)
  g.frame()
  assert.notEqual(before,g.inspect('modelAngle'));assert.equal(g.inspect('modelDrag'),null)
  const first=g.state().pick
  g.click('arrowleft');assert.equal(g.state().pick,(first+n-1)%n)
  for(const slot of ids){
   const i=(first+slot)%n
   g.click('arrowright');assert.equal(g.state().pick,i)
   assert.equal(g.inspect('modelActor.id'),i)
   const count=calls.length
   for(const key of legacy?'asdf':'asdfe'){
    g.tap(key);g.frame(3)
    assert.equal(g.inspect('modelActor.atk.kind'),key)
    assert(g.inspect('modelActor.atk.age')>0)
   }
   assert(calls.length>count&&calls.at(-1)===1)
  }
  g.click('v');assert(!g.inspect('modelView'));assert.equal(g.state().mode,'select')
  g.click('g');assert(!g.inspect('show3'));g.click('g');assert(g.inspect('show3'))
  g.tap('v');g.tap('Escape');assert(!g.inspect('modelView'))
  g.tap('v');g.tap('t');g.until(s=>s.mode==='fight');assert(!g.inspect('modelView'));assert(g.state().practice)
  assert.equal(calls.at(-1),2)
 })
 function capture(g){
  const {rig,camera,modelZoom,modelPose}=g.inspect('({rig:forge.model(pick),camera:forge.camera,modelZoom,modelPose})')
  assert(g.inspect('available3&&modelView'));assert.equal(calls.at(-1),1)
  assert.equal(rig.id,g.state().pick)
  function screen(node,x=0,y=0,z=0){
   const vec=node.localToWorld(new T.Vector3(x,y,z)).project(camera)
   assert(Math.abs(vec.z)<=1,'camera near/far plane clipped the model')
   valid(vec.x,vec.y)
   return [640*(vec.x+1),360*(1-vec.y)].map(Math.round)
  }
  const head=screen(rig.head),chin=screen(rig.head,0,-.137,.036)
  const brow=screen(rig.head,0,.033,.03),chest=screen(rig.chest,0,.33,.047)
  const feet=rig.limbs.map(l=>screen(l.foot,0,-.079,0))
  return {id:rig.id,modelZoom,modelPose,head,brow,chin,chest,feet,span:Math.abs(brow[1]-chin[1]),zoom:camera.zoom}
 }
 function framing(g,z){
  const a=capture(g),context=JSON.stringify(a)
  assert.equal(a.modelZoom,z,context)
  // Match the displayed canvas clip rectangle used by render3, not the
  // larger bounds of the offscreen render target.
  const inWindow=([x,y])=>x>=344&&x<964&&y>=90&&y<595
  assert([a.brow,a.chin,a.head].every(inWindow),'facial features outside armory frame '+context)
  if(z<2)assert(inWindow(a.chest),'chest outside view '+context)
  if(!z)assert(a.feet.every(inWindow),'full view missing foot '+context)
  return a
 }
 const lens=setup(924,true,gl)
 for(const i of ids)test(byName[i]+' Armory full body, torso and face lens framing',()=>{
  const g=lens
  if(g.inspect('modelView'))g.tap('Escape')
  g.frame(6);g.click(String(i+1));g.tap('v');g.frame(26)
  assert.equal(g.state().pick,i)
  const body=framing(g,0)
  g.tap('z');g.frame(26)
  const detail=framing(g,1)
  g.tap('z');g.frame(26)
  const close=framing(g,2)
  assert(detail.span>body.span*1.13,'torso zoom has no measurable effect')
  assert(close.span>detail.span*1.13,'face zoom has no measurable effect')
  g.tap('z');g.frame(26)
  assert(Math.abs(framing(g,0).span-body.span)<6,'full body lens failed to restore')
  motionStats.views++
  return [body,detail,close]
 })
 test('camera buttons, 3D rotation, K stride and guard previews work independently',()=>{
  const g=setup(802,true,gl)
  g.tap('4');g.tap('v');g.frame(6)
  assert.equal(g.inspect('modelPose'),0)
  g.click('zoom2');g.frame(26)
  const close=framing(g,2)
  const rot=g.inspect('modelAngle')
  g.pointer('pointerdown',640,245);g.pointer('pointermove',801,245);g.pointer('pointerup',801,245);g.frame(26)
  assert.notEqual(g.inspect('modelAngle'),rot)
  framing(g,2)
  g.click('zoom1');g.frame(26);framing(g,1)
  g.click('zoom0');g.frame(26)
  const full=framing(g,0);assert(close.span>full.span*1.4)
  g.tap('k');g.frame(9)
  assert.equal(g.inspect('modelPose'),1)
  const feet=[]
  for(let k=0;k<24;k++){g.frame();feet.push(capture(g).feet.flat().join('/'))}
  assert(new Set(feet).size>=6,'stride preview does not move feet')
  g.tap('k');g.frame(14)
  assert.equal(g.inspect('modelPose'),2);assert(g.inspect('modelActor.block'))
  g.click('demod');assert.equal(g.inspect('modelActor.atk?.kind'),'d')
  g.frame(100);assert(g.inspect('modelActor.block&&!modelActor.atk'))
  g.tap('k');g.frame(12);assert.equal(g.inspect('modelPose'),0)
  assert(!g.inspect('modelActor.block'))
  g.tap('z');g.frame(28);g.tap('v');g.tap('v');g.frame(28)
  framing(g,0)
 })
 test('zoomed Armory exits to a full-width fight even when a preview is playing',()=>{
  const g=setup(600,true,gl)
  g.tap('v');g.tap('z');g.tap('z');g.frame(26);framing(g,2)
  g.tap('f');g.frame(3);assert.equal(g.inspect('modelActor.atk?.kind'),'f')
  g.tap('t');g.until(s=>s.mode==='fight');g.frame(6)
  assert(!g.inspect('modelView'));assert.equal(calls.at(-1),2)
  assert(Math.abs(g.inspect('forge.camera.zoom')-1)<.015,'preview magnification leaked into gameplay')
  assert(g.state().players.every(p=>!p.atk&&p.hp===100))
  g.tap('k');g.tap('z');assert.equal(g.state().mode,'fight')
  assert(!g.inspect('modelView'));assert.equal(calls.at(-1),2)
 })
 test('WebGL context loss during face closeup returns to playable roster',()=>{
  const g=setup(618,true,gl)
  g.tap('v');g.click('zoom2');g.frame(26);framing(g,2)
  g.emit('webglcontextlost');g.frame(5)
  assert(!g.inspect('available3||modelView||show3'))
  g.tap('z');g.tap('k');g.tap('v')
  const [p]=g.select(3,1,true);g.tap('f');g.frame(72)
  assert.equal(p.lastResult?.label,spec[3].specialName)
  assert(g.sheetDraws.has(3)&&g.sheetDraws.has(1))
  g.emit('webglcontextrestored');g.frame(7);assert(g.inspect('available3&&show3'))
  assert.equal(calls.at(-1),2)
 })
 test('switching renderers mid combo preserves hits, timing, meter and damage',()=>{
  const run=enabled=>{
   const g=setup(90,true,enabled?gl:null),[p,o]=g.select(3,1,true),trace=[]
   if(enabled)assert(g.inspect('show3'))
   for(const k of 'dsd')g.tap(k,0)
   for(let i=0;i<80;i++){
    if(enabled&&(i===4||i===19||i===30||i===51))g.tap('g',0)
    const s=g.frame();trace.push([p.hits,p.energy,p.guard,p.x,p.atk?.age,o.hp,o.x,o.stun,s.freeze])
   }
   assert(g.sheetDraws.has(3)&&g.sheetDraws.has(1))
   assert.equal(p.lastResult?.label,spec[3].combos[0].name)
   if(enabled)assert(g.inspect('show3'))
   return trace
  }
  assert.deepEqual(run(false),run(true))
 })
 if(!legacy){
  test('capture switch in Armory swaps the visible rig and leaves the selected fighter intact',()=>{
   const g=setup(83,true,gl)
   g.tap('4');g.tap('v');g.frame(5)
   assert.equal(g.inspect('captureEnabled'),true)
   assert(g.inspect('forge.model(pick).capture?.weight>0'))
   g.tap('c');g.frame(4)
   assert.equal(g.inspect('captureEnabled'),false)
   assert(!g.inspect('forge.model(pick).capture?.weight'))
   assert.equal(g.state().pick,3)
   g.tap('c');g.frame(4)
   assert.equal(g.inspect('captureEnabled'),true)
   assert(g.inspect('forge.model(pick).capture?.weight>0'))
   g.tap('Escape');g.select(3,1,true)
   g.tap('c');assert(!g.inspect('captureEnabled'))
   g.tap('c');assert(g.inspect('captureEnabled'))
  })
  test('capture changes live motion without changing attack logic, damage or movement',()=>{
   function run(toggle){
    const g=setup(912,true,gl),[p,o]=g.select(3,7,true)
    const trace=[]
    for(const k of 'dsd')g.tap(k,0)
    for(let f=0;f<83;f++){
     if(toggle&&[2,15,32,40].includes(f))g.tap('c',0)
     const s=g.frame()
     trace.push([s.freeze,s.timer,p.x,p.y,p.hp,p.guard,p.energy,p.hits,p.atk?.age,o.x,o.y,o.hp,o.guard,o.energy,o.stun])
     assert(g.inspect('show3&&available3'))
    }
    assert.equal(p.lastResult?.label,spec[3].combos[0].name)
    return trace
   }
   assert.deepEqual(run(true),run(false))
  })
  test('capture switch works in a match, leaves meshes frozen while paused',()=>{
   const g=setup(617,true,gl)
   g.select(4,17,false);g.tap('c');assert(!g.inspect('captureEnabled'))
   g.tap('c');assert(g.inspect('captureEnabled'))
   g.tap('f');g.frame(8);g.tap('p')
   const state=()=>g.inspect('JSON.stringify([t,forge.model(pick).capture?.frame,forge.model(rival).capture?.frame,players[0].atk?.age])')
   const stopped=state()
   g.frame(12);assert.equal(state(),stopped)
   g.tap('p');g.frame(5);assert.notEqual(state(),stopped)
  })
 }
 // Check the final world transforms against smaller, internal anatomical
 // volumes. Compare with the same posed samples before the translation along
 // the view axis. This checks that the correction does real work in combat.
 function measurePair(a,b,camera){
  const shift=r=>r.root.position.z-Math.sign(r.root.scale.x)*9
  const delta=shift(a)-shift(b)
  assert(Number.isFinite(delta)&&Math.abs(delta)<550,'depth out of bounds '+delta)
  assert(Math.abs(shift(a)+shift(b))<1e-6,'asymmetric depth adjustment')
  pairStats.frames++
  if(Math.abs(delta)>1e-4)pairStats.adjusted++
  pairStats.peakShift=Math.max(pairStats.peakShift,Math.round(Math.abs(delta)*.5))
  for(const [s,t] of [[a,b],[b,a]]){
   const before=s.weapon.getWorldPosition(new T.Vector3()),after=before.clone()
   before.z-=shift(s)
   before.project(camera);after.project(camera)
   assert(Math.abs(before.x-after.x)+Math.abs(before.y-after.y)<1e-8,'depth distorted projected reach')
   assert(Math.abs(after.z)<1,'clipped gear')
   const core=[]
   function sphere(node,y,r){
    const center=new T.Vector3(0,y,0).applyMatrix4(node.matrixWorld)
    core.push({center,r:r*t.root.scale.y})
   }
   sphere(t.head,0,.117);sphere(t.chest,.35,.13);sphere(t.chest,.211,.13);sphere(t.waist,.004,.13)
   for(const l of t.limbs){
    sphere(l.arm,-.02,.083);sphere(l.arm,-.172,.067);sphere(l.lower,-.165,.059)
    sphere(l.thigh,-.1,.08);sphere(l.thigh,-.24,.073);sphere(l.shin,-.2,.058)
   }
   const pos=new T.Vector3(),d=shift(s)-shift(t)
   function clearance(node,x,y,z,r){
    pos.set(x,y,z).applyMatrix4(node.matrixWorld)
    for(const v of core){
     const radius=v.r+r*s.root.scale.y*.8
     const dx=v.center.x-pos.x,dy=v.center.y-pos.y,dz=v.center.z-pos.z
     const xy=dx*dx+dy*dy
     pairStats.comparisons++
     if(!(xy+dz*dz>=radius*radius))throw Error('equipment intersects body '+s.id+' into '+t.id)
     if(xy+(dz+d)**2<radius*radius)pairStats.separated++
    }
   }
   assert(s.gear.hull?.length)
   for(const pt of s.gear.hull)clearance(s.weapon,...pt)
   if(s.gear.shieldRadius)for(const j of [-1,0,1])
    clearance(s.shield,0,j*s.gear.shieldRadius*.34,.022,.066)
   if(s.arrow?.visible)for(let j=0;j<15;j++)clearance(s.arrow,j*.056,0,0,.019)
  }
 }
 test('3D scene models retire cleanly across the roster and both combat sides',()=>{
  const g=setup(37,true,gl)
  for(const i of ids){
   const count=calls.length
   const [p,o]=g.select(i,(i+1)%n,true)
   const probes=g.inspect('[forge.model(pick),forge.model(rival),forge.camera]')
   g.tap('f')
   for(let k=0;k<(quick?8:78);k++){g.frame();measurePair(...probes)}
   if(!quick)assert.equal(p.lastResult?.label,spec[i].specialName)
   assert(g.inspect('show3&&available3'));assert.equal(calls.at(-1),2);assert(calls.length>count)
   assert.equal(g.inspect('forge.scene.children.length'),2)
   g.tap('Escape')
  }
 })
 test('pair depth correction prevents sampled opponent intersections without changing reach',()=>{
  assert.equal(pairStats.frames,n*(quick?8:78))
  assert(pairStats.adjusted>0&&pairStats.separated>0,JSON.stringify(pairStats))
  return pairStats
 })
 test('simulated WebGL context loss falls back to illustrated combat mid-action',()=>{
  const g=setup(18,true,gl),[p,o]=g.select(3,1,true)
  g.tap('f');g.frame(7)
  assert(g.inspect('show3'))
  const age=p.atk.age
  g.emit('webglcontextlost');g.frame(74)
  assert(!g.inspect('show3'));assert(g.sheetDraws.has(3));assert(g.state().pause);assert.equal(p.atk.age,age)
  g.tap('p');g.frame(74)
  assert.equal(p.lastResult?.label,spec[3].specialName)
  g.emit('webglcontextrestored');g.frame(4)
  assert(g.inspect('show3&&available3'));assert.equal(calls.at(-1),2)
 })
 test('WebGL2 shadow and contact maps bind before compositing and WebGL1 remains playable',()=>{
  assert(rigStats.depthPasses>0&&rigStats.scenes*2===rigStats.depthPasses)
  gl.useDepth=false
  try{
   const pre=rigStats.depthPasses,sceneCount=rigStats.scenes
   const g=setup(80,true,gl),[p,o]=g.select(3,7,true)
   g.tap('d');g.frame(45)
   assert.equal(rigStats.depthPasses,pre);assert(rigStats.scenes>sceneCount)
   assert.equal(p.hits,1);assert(o.hp<100)
  }finally{gl.useDepth=true}
 })
 test('pausing holds the exact vertex buffers and matrices during a special',()=>{
  const g=setup(61,true,gl),[p,o]=g.select(3,1,true)
  const rig=g.inspect('forge.model(pick)')
  const snapshot=()=>{
   const hash=crypto.createHash('sha256')
   rig.root.traverse(q=>{
    hash.update(Buffer.from(new Float64Array(q.matrixWorld.elements).buffer))
    if(q.isMesh){
     const a=q.geometry.attributes.position.array
     hash.update(Buffer.from(a.buffer,a.byteOffset,a.byteLength))
    }
   })
   return hash.digest('hex')
  }
  g.tap('f');g.frame(8);g.tap('p')
  assert(g.state().pause);const frozen=snapshot()
  g.frame(14);assert.equal(snapshot(),frozen,'paused mesh changed')
  g.tap('p');g.frame(4);assert.notEqual(snapshot(),frozen)
  g.frame(65);assert.equal(p.lastResult?.label,spec[3].specialName)
 })
 test('3D at 30, 60, 120, 144 Hz produces identical combat and valid geometry',()=>{
  function run(hz){
   const g=setup(321,true,gl),[p,o]=g.select(3,7,true)
   const rig=g.inspect('forge.model(pick)'),trace=[]
   for(const k of 'dsd')g.tap(k,0)
   for(let k=0;k<8;k++){
    const s=g.frame(hz/6,hz)
    verify(s);assert(g.inspect('show3&&available3'))
    trace.push([p.hp,p.x,p.y,p.energy,p.hits,p.comboDamage,o.hp,o.guard,p.atk?.kind,s.freeze])
    rig.root.traverse(o=>{
     if(!o.isMesh)return
     const a=o.geometry.attributes.position.array
     for(const x of a)if(!Number.isFinite(x)||Math.abs(x)>3.25)throw Error('invalid geometry under '+hz+' Hz')
    })
   }
   assert.equal(p.lastResult?.label,spec[3].combos[0].name)
   return trace
  }
  const baseline=run(60)
  for(const hz of [30,120,144])assert.deepEqual(run(hz),baseline)
 })
 test('adaptive quality sheds contact and then shadow passes without losing 3D motion',()=>{
  const g=setup(63,true,gl)
  g.select(3,7,true);g.frame(167,30)
  assert(g.inspect('show3&&available3&&stage.width===1280&&quality3<1280'))
  const before=rigStats.depthPasses,count=rigStats.scenes
  g.frame(6);assert.equal(rigStats.depthPasses,before)
  assert.equal(rigStats.scenes,count+6)
  assert.equal(calls.at(-1),2)
 })
}
async function validateAssets(){
 if(modules||rigOnly||sceneOnly||args.includes('--no-decode'))return
 group('decoded pose sheets')
 const sharp=require('sharp')
 if(!legacy){
  const hashes=new Set()
  for(const key of ['view1','view2','view3','bronze','rough','bump','material9',...heroIDs.flatMap(i=>['a','n','r'].map(s=>'hero'+i+s))]){
   const img=images[key]
   let stats
   try{stats=await sharp(img?.data).stats()}catch(e){test('decode '+key,()=>{throw e});continue}
   test('new texture decodes with usable color and definition '+key,()=>{
     assert(img&&img.width>=512&&img.height>=480,'tiny or absent '+key)
     if(key==='material9')assert.equal(img.width,1536)
     if(key.startsWith('hero'))assert(Math.min(img.width,img.height)>=1024,'tiny hero surface '+key)
     assert(stats.channels.some(c=>c.stdev>.2),'uniform '+key)
     assert(!hashes.has(img.hash),'duplicate asset');hashes.add(img.hash)
     return [img.width,img.height]
   })
  }
 }
 if(!legacy)for(const [name,w,h] of [['skinAtlas',2048,1024],['reliefAtlas',1024,512]]){
  let stats
  const img=images[name]
  try{stats=await sharp(img?.data).stats()}catch(e){test('decode '+name,()=>{throw e});continue}
  test(name+' embedded texture has expected dimensions and a variable signal',()=>{
   assert.equal(img.width,w);assert.equal(img.height,h)
   assert(stats.channels.some(c=>c.min<c.max&&c.stdev>.1),'empty or uniform map')
   assert(source.includes(name),'not bound by game '+name)
   return [w,h,img.hash]
  })
 }
 for(let id=0;id<assetCount;id++){
  if(id>=n&&id<motionStart)continue
  const img=images['art'+id],extra=id>=motionStart
  const actors=extra?ids.filter(k=>motionId(k)===id):[id]
  let alpha
  try{alpha=await sharp(img.data).extractChannel('alpha').raw().toBuffer()}catch(e){test('decode '+id,()=>{throw e});continue}
  for(const i of actors)test(byName[i]+(extra?' 4 additional motion poses':' 12 base poses')+' and alpha channel',()=>{
   const sheet=(extra?meta.motion:meta.atlas)?.[i],count=extra?4:12
   assert.equal(sheet.length,count);assert.equal(new Set(sheet.map(cell=>cell.slice(0,4).join(','))).size,count)
   const fills=[]
   for(const [index,cell] of sheet.entries()){
    const [x,y,w,h,pivot,ground,scale]=cell
    const label=' at '+index+' '+cell.join(',')
    assert(cell.every(Number.isFinite),'invalid pose'+label)
    assert(x>=0&&y>=0&&x+w<=img.width&&y+h<=img.height&&w>0&&h>0,'outside sheet'+label)
    assert(pivot>=x&&pivot<x+w&&ground>=y&&ground<=y+h&&scale>0,'bad registration'+label)
    if(extra){
     assert.equal(Math.floor(3*(y+h/2)/img.height),i%3,'wrong actor row'+label)
     assert.equal(Math.floor(4*(x+w/2)/img.width),index,'wrong pose column'+label)
    }
    let visible=0,clear=0
    for(let row=y;row<y+h;row++){
     let p=row*img.width+x,end=p+w
     for(;p<end;p++){if(alpha[p]>=80)visible++;else if(alpha[p]<12)clear++}
    }
    const area=w*h
    assert(visible>.05*area&&clear>.04*area,'opaque or blank pose'+label)
    fills.push(Math.round(visible*100/area))
    poseCells++;if(extra)extraCells++
   }
   return fills
  })
 }
 for(let i=n;i<motionStart;i++){
  let decoded
  try{decoded=await sharp(images['art'+i].data).raw().toBuffer({resolveWithObject:true})}
  catch(e){test('decode '+i,()=>{throw e});continue}
  test('art'+i+' raster decoded',()=>{
   assert.equal(decoded.info.width,images['art'+i].width)
   assert.equal(decoded.info.height,images['art'+i].height)
   assert(decoded.data.length>50000)
  })
 }
 test('320 registered poses verified, including 80 additional moves',()=>{
  assert.equal(poseCells,n*16);assert.equal(extraCells,n*4)
 })
}
validateAssets().then(cpuGeometry).then(()=>{
 console.log(JSON.stringify({target:file,sha256,passed:pass,failed:fail,categories,heroIDs,heroStats,comboRuns,pairs,rematches,profiles:{travel:new Set(travel).size,normal:new Set(normalProfile).size,special:new Set(signature).size},totalCpuWins,actions:[...kindsSeen],draws,labels,audioCount,poseCells,extraCells,motionDrawn:motionKeys.size,rigStats,motionStats,pairStats,contactStats,captureStats,surfaceStats,combatStats,poseMs:poseMs(),totalFrames,seconds:(Date.now()-starttime)/1000}))
 process.exitCode=fail?1:0
}).catch(e=>{console.error(e);process.exitCode=1})

