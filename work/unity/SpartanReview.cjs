'use strict'
// Package original Unity output without re-encoding either run.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert')
const unity=path.resolve(__dirname,'../../Unity')
const shots={Equipped:'Armory',Grip:'Spear hand',ProfileGrip:'Wrist profile',ShieldGrip:'Shield hand',AirGrip:'Airborne grip',Portrait:'Eyes and beard',Belt:'Skirt',Front:'Front',Side:'Profile',Back:'Cape',Arm:'Spear arm',Shield:'Shield',Face:'Helmet',Guard:'Guard',Strike:'Thrust',Leap:'Jump',Block:'Recovery'}
function take(folder){
 const read=name=>fs.readFileSync(path.join(unity,'Logs',folder,name))
 const clip=read('Spartan.mp4'),table=clip.indexOf('stsz')
 assert(table>0&&clip.readUInt32BE(table+12)===600,'Need the full 600 frame study')
 const track=clip.indexOf('avc1',clip.indexOf('stsd')),timing=clip.indexOf('mdhd')
 assert(track>0&&clip.readUInt16BE(track+28)===1920&&clip.readUInt16BE(track+30)===1080,'Expected HD H.264')
 assert(timing>0&&Math.abs(clip.readUInt32BE(timing+20)/clip.readUInt32BE(timing+16)-10)<.001,'Expected 10 seconds')
 const images={}
 for(const id of Object.keys(shots))images[id]='data:image/jpeg;base64,'+read(id+'.jpg').toString('base64')
 return {images,video:'data:video/mp4;base64,'+clip.toString('base64')}
}
const handFile=path.join(unity,'Spartan-Hands.mp4')
const handCapture=fs.readFileSync(path.join(unity,'Logs/Spartan/Spartan-Hands.mp4'))
function closeStudy(){
 const table=handCapture.indexOf('stsz'),track=handCapture.indexOf('avc1',handCapture.indexOf('stsd')),timing=handCapture.indexOf('mdhd')
 assert(table>0&&track>0&&timing>0&&handCapture.readUInt16BE(track+28)===1920&&handCapture.readUInt16BE(track+30)===1080,'Missing full-resolution technique reel')
 const names=['Shield','Kick','Spear thrust','Throw','Wrath of Sparta','Sun Break','Iron Wall']
 const id=[4,5,6,7,8,12,13]
 const counts=id.map(()=>0)
 const csv=fs.readFileSync(path.join(unity,'Logs/Spartan/HopliteFit.csv'),'utf8').trim().split(/\r?\n/).slice(1)
 for(const row of csv){
  const [track,tick]=row.split(',',2).map(Number),i=id.indexOf(track)
  if(i>=0)assert.equal(tick,counts[i]++)
 }
 let start=0
 const controls=names.map((label,i)=>{
  const at=start;start+=counts[i]
  assert(counts[i]>0)
  return '<button class="attack" data-frame="'+at+'">'+label+'</button>'
 })
 assert.equal(handCapture.readUInt32BE(table+12),start,'Recording and attack samples disagree')
 assert(Math.abs(handCapture.readUInt32BE(timing+20)/handCapture.readUInt32BE(timing+16)-start/30)<.001,'Expected 30 fps technique reel')
 return '<details open><summary>The spear arm in motion &nbsp; / &nbsp; Half speed</summary><p>Seven separate attacks, shown from the fighting camera at closer range. Choose a move to play just that sequence. The opponent is hidden here and in the throw close-ups.</p><div class="row">'+controls.join('')+'</div><video playsinline muted controls preload="metadata" id="hands" src="data:video/mp4;base64,'+handCapture.toString('base64')+'"></video></details>'
}
function portrait(){
 const tiles=['Armory','SunBreak','FullReach','Cast','Release','Regrip','Eyes','Bronze','Footwork'].map((key,i)=>{
  const src=fs.readFileSync(path.join(unity,'Logs','Spartan',key+'.jpg'))
  assert(src.length>30000,'Missing close-up')
  const name=['Three-quarter guard','Sun Break turn','Full reach','Winding up','Finger extension','Closing the hand','Eye and cheek guards','Chest and cloak clasp','Greaves and sandals'][i]
  return '<figure><button class="enlarge" aria-label="Enlarge '+name+'"><img width="1920" height="1080" alt="'+name+'" src="data:image/jpeg;base64,'+src.toString('base64')+'"></button><figcaption>'+name+'</figcaption></figure>'
 })
 return '<details open><summary>Current build &nbsp; / &nbsp; Close-ups in arena lighting</summary><div class="gallery">'+tiles.join('')+'</div></details>'
}
// Conservative clearance from the shaft centerline to each of the 25
// outer bracer rings. The major radius encloses the elliptical minor axis.
function measureCuff(folder){
 const csv=fs.readFileSync(path.join(unity,'Logs',folder,'HopliteFit.csv'),'utf8').trim().split(/\r?\n/)
 const header=csv.shift().split(',')
 const {Vector3}=require('three')
 const ramp=x=>Math.min(1,Math.max(0,x))
 const smooth=x=>ramp(x)**2*(3-2*ramp(x))
 let closest=Infinity,frame=null,samples=0,offset=0
 for(const line of csv){
  const a=line.split(',').map(Number)
  if(a[1]<0||a.length!==header.length)continue
  const read=n=>{
   const i=header.indexOf(n+'X')
   assert(i>=2,'Missing '+n)
   return new Vector3(...a.slice(i,i+3)).multiplyScalar(.1)
  }
  const wrist=read('wrist0'),elbow=read('elbow0'),shaft=read('handle0').normalize()
  const origin=read('spearOrigin')
  offset=Math.max(offset,origin.distanceTo(read('spearHand')))
  samples++
  for(let ring=0;ring<25;ring++){
   const t=.458+.405*ring/24,end=Math.min(ring,24-ring)
   const radius=62-26*t+4*Math.exp(-(((t-.48)/.21)**2))-4*smooth((t-.64)/.32)+([-18,1.6,2.1,-.4][end]||0)+1.8
   const delta=elbow.clone().lerp(wrist,t).sub(origin)
   const clearance=delta.projectOnPlane(shaft).length()-radius-18.5
   if(clearance<closest){closest=clearance;frame=[a[0],a[1],ring]}
  }
 }
 return {closest,frame,samples,offset}
}
function measureFit(folder){
 const csv=fs.readFileSync(path.join(unity,'Logs',folder,'HopliteFit.csv'),'utf8').trim().split(/\r?\n/)
 const header=csv.shift().split(',')
 const distance=(a,b)=>Math.hypot(...a.map((x,i)=>x-b[i]))
 const samples=csv.map(row=>{
  const values=row.split(',').map(Number)
  assert(values.length===header.length && values.every(Number.isFinite),'Invalid pose sample')
  const pos=n=>{const i=header.indexOf(n+'X');assert(i>=2);return values.slice(i,i+3).map(x=>x*.1)}
  const vector=(a,b)=>a.map((x,i)=>x-b[i])
  const angle=(a,b)=>180/Math.PI*Math.acos(Math.max(-1,Math.min(1,a.reduce((r,x,i)=>r+x*b[i],0)/(Math.hypot(...a)*Math.hypot(...b)))))
  const bend=(i,grip)=>angle(vector(pos('wrist'+i),pos('elbow'+i)),header.includes('metacarpal'+i+'X')?pos('metacarpal'+i):vector(pos(grip),pos('wrist'+i)))
  return {bend:bend(0,'spearHand'),shieldBend:bend(1,'shieldHand'),
   shaft:angle(pos('handAxis0'),pos('handle0')),bar:angle(pos('handAxis1'),pos('handle1')),
   forearm:distance(pos('wrist0'),pos('elbow0')),track:values[0],tick:values[1],width:distance(pos('chestLeft'),pos('chestRight')),
   depth:distance(pos('ribsFront'),pos('ribsBack')),hand:pos('spearHand'),shield:pos('shieldHand'),
   root:pos('arm0'),left:pos('arm1'),elbow:pos('elbow0'),tip:pos('tip')}
 })
 const play=samples.filter(x=>x.track===-2&&x.tick>=0)
 assert(play.length===300 && play.every((e,i)=>e.tick===i),'Missing combat frames')
 const spread=key=>Math.max(...samples.map(e=>e[key]))-Math.min(...samples.map(e=>e[key]))
 const steps=play.slice(1).map((e,i)=>({prev:play[i],e}))
 const maxStep=(key,set=steps)=>Math.max(...set.map(({prev,e})=>distance(prev[key],e[key])))
 const still=steps.filter(({prev,e})=>distance(prev.root,e.root)===0&&distance(prev.left,e.left)===0)
 assert(still.length>=2,'Impact holds were not sampled')
 const guard=samples.filter(x=>x.track===0&&x.tick>=0)
 const frames=samples.filter(x=>x.tick>=0)
 assert(guard.length===300&&frames.every(x=>Number.isFinite(x.bend+x.shieldBend+x.bar+x.shaft)), 'Guard or grip data missing')
 const ready=frames.filter(x=>x.track===0||x.track===-1)
 const room=Math.min(...ready.map(r=>r.hand[0]-r.elbow[0]))
 const rear=Math.min(...ready.map(r=>r.root[0]-r.elbow[0]))
 const worst=(name,group=frames)=>Math.max(...group.map(row=>row[name]))
 const moves=[4,5,6,7,8,12,13].map(id=>{
  const sequence=frames.filter(x=>x.track===id)
  assert(sequence.length>=2&&sequence.every((r,i)=>r.tick===i),'Incomplete attack sequence')
  const pairs=sequence.slice(1).map((e,i)=>({prev:sequence[i],e}))
  const changes=pairs.map(({prev,e})=>e.hand.map((x,i)=>x-prev.hand[i]))
  const mean=Math.sqrt(changes.slice(1).reduce((total,p,i)=>total+distance(p,changes[i])**2,0)/(changes.length-1))
  return {elbow:maxStep('elbow',pairs),grip:maxStep('hand',pairs),mean}
 })
 return {room,rear,moves,guard:worst('bend',guard),guardLeft:worst('shieldBend',guard),right:worst('bend'),leftHand:worst('shieldBend'),
    bore:Math.max(worst('bar'),worst('shaft')),length:spread('forearm'),samples:samples.length,width:spread('width'),depth:spread('depth'),frozen:maxStep('hand',still),
    takeoff:maxStep('tip',steps.filter(({e})=>e.tick>=136&&e.tick<=159)),wrist:maxStep('hand'),elbow:maxStep('elbow'),tip:maxStep('tip'),tracks:samples.map(e=>e.track+'/'+e.tick).join()}
}
function fitResults(){
 const [a,b]=['BeforeRosterHands','Spartan'].map(measureFit)
 const cuff=measureCuff('Spartan')
 assert(cuff.samples>1000&&cuff.offset<.3&&cuff.closest>0,'Check bracer at '+cuff.frame+' clearance '+cuff.closest)
 console.log('Minimum estimated shaft clearance',cuff.closest.toFixed(1),'mm in',cuff.samples,'poses')
 assert(a.tracks===b.tracks,'Before and after pose indices differ')
 assert(b.moves.every(m=>m.elbow<125)&&b.elbow<125,'Abrupt elbow travel in the recorded clips')
 assert(b.room>=220&&b.rear>0,'Low guard folded forward into the chest')
 assert(b.width<.5&&b.depth<.5,'Breastplate support is deforming')
 assert(b.frozen<.5,'Spear hand moving through an impact hold')
 assert(b.takeoff<=a.takeoff+.2&&b.wrist<=a.wrist+.2,'Spear travel changed')
 assert(b.guard<9 && b.guardLeft<9 && b.right<26 && b.leftHand<26 && b.bore<.2 && b.length<Math.min(10,a.length),'Wrist or handle alignment failed')
 const angles=[['guard','Spear hand in guard'],['guardLeft','Shield hand in guard'],['right','Spear hand across all sequences'],['leftHand','Shield hand across all sequences'],['bore','Grip axis against either handle']]
 const hands=angles.map(([k,label])=>'<tr><th scope="row">'+label+'</th><td>'+b[k].toFixed(2)+'&deg;</td></tr>')
 const attacks=['Shield','Kick','Spear thrust','Throw','Wrath of Sparta','Sun Break','Iron Wall']
 const comparison=attacks.map((label,i)=>{
  const prev=a.moves[i],next=b.moves[i]
  const cells=['elbow','grip','mean'].map(k=>{
   const c=next[k]<prev[k]?'less':next[k]>prev[k]?'more':''
   return '<td>'+prev[k].toFixed(1)+'</td><td class="'+c+'">'+next[k].toFixed(1)+'</td>'
  })
  return '<tr><th scope="row">'+label+'</th>'+cells.join('')+'</tr>'
 })
 const byMove='<details><summary>Movement by attack</summary><p>Each pair shows the previous and current build at 60 simulation steps per second. The first two pairs show the greatest distance traveled in one step, in millimeters. The final pair measures the root mean square change in grip travel per step. Faster strikes and abrupt changes can both raise these values.</p><div style="overflow:auto"><table><thead><tr><th>Sequence</th><th colspan="2">Spear elbow</th><th colspan="2">Spear grip</th><th colspan="2">Grip change</th></tr><tr><th></th>'+('<th>Before</th><th>After</th>').repeat(3)+'</tr></thead><tbody>'+comparison.join('')+'</tbody></table></div></details>'
 const alignment='<details><summary>How the hands line up in Unity</summary><p>Both builds measure wrist bend from the forearm to the middle knuckle. The current values are shown below. The last row measures the weapon mounts. Use the close-ups to judge the way the fingers meet the shaft.</p><table><thead><tr><th>Maximum angle</th><th>Current build</th></tr></thead><tbody>'+hands.join('')+'</tbody></table><p>Guard covers 300 frames. The full test also includes the Armory, a fight and seven attack sequences. Warm-up frames are excluded from angle checks. The smallest estimated gap between the shaft and the bracer was '+cuff.closest.toFixed(1)+' mm across '+cuff.samples+' frames. This checks 25 cross sections of the bracer against an 18.5 mm shaft radius.</p></details>'
 const metrics=[['length','Variation in elbow to palm-base distance'],['width','Variation in upper chest width'],['depth','Variation in depth at the ribs'],
  ['frozen','Largest hand step with both shoulders still'],['wrist','Largest spear-hand step in combat'],
  ['elbow','Largest spear-arm elbow step in combat'],['tip','Largest spear-tip step in combat'],['takeoff','Largest spear-tip step during takeoff']]
 const rows=metrics.map(([key,label])=>'<tr><th scope="row">'+label+'</th><td>'+a[key].toFixed(2)+'</td><td class="'+(b[key]<a[key]?'less':b[key]>a[key]?'more':'')+'">'+b[key].toFixed(2)+'</td><td>mm</td></tr>')
 return alignment+byMove+'<details><summary>Armor and impact tests in Unity</summary><p>The first row measures variation in the distance between the elbow and the wrist joint. The next two rows measure the support under the bronze across '+b.samples.toLocaleString('en-US')+' poses. The other rows measure the greatest distance between consecutive frames in the five-second fight, relative to the fighter. The coordinates are rounded to 0.1 mm. The tip also travels as the weapon turns. Takeoff covers combat frames 136 to 159.</p><div style="overflow:auto"><table><thead><tr><th>Spartan</th><th>Before</th><th>After</th><th>Units</th></tr></thead><tbody>'+rows.join('')+'</tbody></table></div></details>'
}
function footResults(log){
 const fighters=new Map(Array.from(log.matchAll(/^Gladiators verified fighter (\d+) ([^\r\n]+)/gm),m=>[m[1],m[2].trim()]))
 const movement=new Map(Array.from(log.matchAll(/^MOTION (\d+) .*?slide=([\d.]+)/gm),m=>[m[1],m[2]]))
 const feet=Array.from(log.matchAll(/^SOLE (\d+) rear=([-\d.]+) front=([-\d.]+)/gm))
 assert(fighters.size===20&&feet.length===20&&movement.size===20,'Incomplete roster test')
 const rows=feet.map(([,id,rear,front])=>{
   assert(fighters.has(id)&&movement.has(id)&&Math.abs(+rear)<50&&Math.abs(+front)<28,'Check feet for fighter '+id)
   const name=fighters.get(id).replaceAll('&','&amp;').replaceAll('<','&lt;')
   return '<tr><th scope="row">'+name+'</th><td>'+rear+'&deg;</td><td>'+front+'&deg;</td><td>'+movement.get(id)+'</td></tr>'
 })
 return '<details><summary>Foot placement across the 20 fighters</summary><p>These angles come from heel and toe vertices in one ready pose per fighter in the Windows build. Zero points along the direction of attack. Positive angles turn toward the rear-foot side. The last column measures average sideways movement during planted frames across seven attack sequences. The measurements help identify outliers. They cannot tell whether a pose looks natural from every angle.</p><div style="overflow:auto"><table><thead><tr><th>Fighter</th><th>Rear foot</th><th>Lead foot</th><th>Planted movement (mm per frame)</th></tr></thead><tbody>'+rows.join('')+'</tbody></table></div></details>'
}
function results(){
 const files=['BeforeRosterHands/Verify.log','GladiatorsVerification.log'].map(file=>path.join(unity,'Logs',file))
 if(!files.every(file=>fs.existsSync(file)))return ''
 if(fs.statSync(files[1]).mtimeMs<fs.statSync(path.join(unity,'Logs/Spartan/Spartan.mp4')).mtimeMs)return ''
 const runs=files.map(file=>fs.readFileSync(file,'utf8').split('GLADIATORS_VERIFY_START').pop())
 if(!runs.every(log=>log.includes('GLADIATORS_VERIFY_COMPLETE errors=0')))return ''
 const guard=runs[1].match(/^SPARTAN_HANDS guard_bend_deg=([\d.]+) center_mm=([\d.]+) axis_deg=([\d.]+) worst_digit_gap_mm=([\d.]+)/m)
 assert(guard&&guard.slice(1).every(n=>Number.isFinite(Number(n))),'Missing player hand verification')
 const grip='<p>Over 300 guard frames in the Windows player, the largest offset between the hand and handle centers was '+guard[2]+' mm. The largest difference in their axes was '+guard[3]+'&deg;. The forearm and palm controls differed by at most '+guard[1]+'&deg;. The largest gap between any digit’s closest vertex and its handle cylinder was '+guard[4]+' mm. The test approximates the leather wrapping as a smooth cylinder.</p>'
 const tests=[
  ['Largest change in elbow motion during guard','mm/frame&sup2;',/^SPARTAN_RIG .*?change_mm=([\d.]+)/m],
  ['Largest grip center step during an attack','mm',/^GRIP 0 .*?peak=([\d.]+)/m],
  ['Change in grip center motion during attacks','mm/frame&sup2;',/^GRIP 0 .*?delta=([\d.]+)/m],
  ['Change in head motion during attacks','mm/frame&sup2;',/^MOTION 0 headDelta=([\d.]+)/m],
  ['Average sideways movement of a planted foot','mm/frame',/^MOTION 0 .*?slide=([\d.]+)/m]
 ]
 const rows=tests.map(([label,unit,pattern])=>{
  const [a,b]=runs.map(log=>{
   const hit=log.match(pattern)
   assert(hit,'Missing Spartan measurement for '+label)
   return hit[1]
  })
  return '<tr><th scope="row">'+label+'</th><td>'+a+'</td><td class="'+(+b<+a?'less':+b>+a?'more':'')+'">'+b+'</td><td>'+unit+'</td></tr>'
 })
 return footResults(runs[1])+'<details><summary>Movement checks in the Windows player</summary>'+grip+
  '<p>The test samples the guard and seven attack sequences at 60 steps per second. Grip and head changes use the root mean square of the change in travel between steps. Faster strikes can also raise these values. Use the playback controls above to judge the movement.</p>'+
  '<div style="overflow:auto"><table><thead><tr><th>Spartan</th><th>Before</th><th>After</th><th>Units</th></tr></thead><tbody>'+rows.join('')+'</tbody></table></div></details>'
}
const runs=['BeforeRosterHands','Spartan'].map(take)
assert(runs[0].video!==runs[1].video,'Two different runs required')
for(const id of Object.keys(shots))assert(runs[0].images[id]!==runs[1].images[id],'Repeated image '+id)
const data=JSON.stringify({shots,runs})
const template=fs.readFileSync(path.join(__dirname,'SpartanReview.html'),'utf8')
const packageFile=path.join(unity,'Spartan-Review.html')
const movie=path.join(unity,'Spartan.mp4'),capture=path.join(unity,'Logs/Spartan/Spartan.mp4')
const guardFile=path.join(unity,'Spartan-Guard.jpg')
const guardImage=fs.readFileSync(path.join(unity,'Logs','Spartan','Equipped.jpg'))
const page=template.replace('<!--RESULTS-->',()=>closeStudy()+portrait()+fitResults()+results()).replace('/*RECORDINGS*/',()=>data)
if(process.argv.includes('--check')){
 assert(fs.readFileSync(guardFile).equals(guardImage),'The armory still is out of date')
 assert(fs.readFileSync(handFile).equals(handCapture),'The technique recording is out of date')
 assert(fs.readFileSync(movie).equals(fs.readFileSync(capture)),'The movie is out of date')
 assert(fs.readFileSync(packageFile,'utf8')===page,'Regenerate the comparison after a recording or verification')
 console.log('Verified three recordings, camera pairs and current review data.')
}else{
 fs.writeFileSync(guardFile,guardImage)
 fs.writeFileSync(packageFile,page)
 fs.copyFileSync(capture,movie)
 fs.writeFileSync(handFile,handCapture)
 console.log('Packaged two 600-frame clips, the technique reel and',Object.keys(shots).length,'pairs of stills.')
}
