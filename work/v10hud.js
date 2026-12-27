function lifeBars(f,i){
 const right=!!i,id=f.id,col=right?aqua:gold,edge=right?1160:120,dir=right?-1:1,align=right?'right':'left',rx=right?1164:24
 const x=n=>edge+dir*n,span=447
 layer('head'+i,id,rx-5,9,102,115,()=>{
  const metal=bronze9(12,104,right)
  metal9(rx-1,12,94,102,'#080c13',metal,13,1.8)
  c.save();facet9(rx+3,16,86,94,10);c.clip()
  face(id,rx+3,16,86,94,72,right)
  rect(rx+3,79,86,31,gradient(0,79,0,110,'#080e1600','#080b1085'))
  c.restore()
  metal9(rx+3,16,86,94,null,col+'bf',10,1)
  for(let j=0;j<2;j++)for(let k=0;k<2;k++)diamond(rx+4+84*j,17+92*k,3.25,col)
  const a=rx+46
  diamond(a,113,12,ink);diamond(a,113,11,metal,false);diamond(a,113,6,col)
 })
 word(roster[id][0],x(7),28,25.5,white,align,710,1.03,true,319)
 const hp=clamp(f.hp/100,0,1),energy=clamp(f.energy/100,0,1)
 word(right?practice?'TRAINING':'CPU':'YOU',x(443),28,13.6,col,right?'left':'right',740,1.93)
 c.save();c.translate(edge,47);c.scale(dir,1)
 // A pointed tip leads toward the timer. The etched surround remains at low health.
 c.beginPath()
 c.moveTo(-3,-4);c.lineTo(span+13,-4);c.lineTo(span-1,21);c.lineTo(-3,21)
 c.closePath();c.fillStyle='#090707';c.fill();c.strokeStyle=bronze9(-4,25,right);c.lineWidth=1.6;c.stroke()
 c.beginPath()
 c.moveTo(0,0);c.lineTo(span+6,0);c.lineTo(span-4,17);c.lineTo(0,17)
 c.closePath();c.save();c.clip()
 rect(0,0,span+7,17,gradient(0,0,0,17,'#140f11','#432024','#27191d'))
 rect(0,0,span*(f.lost??100)/100,17,'#b1543d')
 const color=hp<=.25?gradient(0,0,0,17,'#ffb099','#d9523c','#a92724'):gradient(0,0,0,17,white,col,right?'#54c9d2':'#e2ae5e',right?'#3c8797':'#af7734')
 rect(0,0,hp*(span+6),17,color)
 rect(0,1,span+6,5,'#fffae728')
 for(let j=1;j<10;j++){
  const mx=span*j*.1
  line(mx+1,0,mx-2,17,'#080c2150',1)
  line(mx+2,0,mx-1,17,'#ffedd63b',.75)
 }
 if(hp>0){
  glow(hp*span,8,27,18,'#fff5c199')
  rect(hp*span-1,0,2,17,white)
 }
 c.restore()
 rect(0,25,span-6,5,'#434650')
 rect(0,25,energy*(span-6),5,energy===1?colors[id]:'#c9d1dd')
 if(energy===1)glow((span-6)*(.5+.5*sin(t*.032)),27,55,5,'#fff9')
 c.restore()
 if(!practice)for(let j=0;j<2;j++){
  const u=x(432-23*j)
  diamond(u,93,11,'#03070a');diamond(u,93,10,col,false)
  if(j<wins[i]){glow(u,93,16,15,col+'88');diamond(u,93,7,col)}
 }
 const skill=i===0?'F / Q   '+names[id]:names[id]
 word(skill+(energy===1?'    •    READY':'    •    '+Math.floor(f.energy)+'%'),x(5),93,14.1,energy===1?colors[id]:muted,align,710,.78,false,376)
 const guardTint=f.guardLock?'#ff8460':canParry(f)&&f.block?white:f.guard<28?'#ffaf65':aqua
 word(f.guardLock?'BROKEN':'GUARD',x(5),115,11.9,guardTint,align,720,1.04)
 c.save();c.translate(x(71),115);c.scale(dir,1)
 rect(0,-2,129,4,'#b5bee44f');rect(0,-2,129*clamp(f.guard/100,0,1),4,guardTint)
 for(let k=1;k<4;k++)rect(129*k/4,-2,1.5,4,ink)
 c.restore()
 showProtection(f,i,x,align)
 c.save();c.shadowColor='#020303';c.shadowBlur=6;c.shadowOffsetY=2
 if(practice&&!i&&f.lastResult&&!f.announce&&!f.showHits){
  word('LAST   /   '+f.lastResult.label,27,143,16,colors[id],'left',720,.8,false,394)
  word(f.lastResult.hits+(f.lastResult.hits===1?' HIT':' HITS')+'   /   '+f.lastResult.damage+' DMG',27,165,16,white,'left',650,.8)
 }else if(f.announce||f.showHits){
  const x0=right?1253:27
  if(f.announce)word(f.message,x0,143,22,colors[id],align,800,.8,true,390)
  if(f.showHits)word(f.hits+(f.hits===1?' HIT':' HITS')+'   /   '+f.comboDamage+' DMG',x0,f.announce?169:143,17,white,align,710,1.4,false,390)
 }
 c.restore()
}
function dial9(){
 const ringColor=bronze9(0,111)
 glow(640,59,113,89,'#000b')
 c.save();c.translate(640,59)
 for(const [r,col,w,fill] of [[57,'#664d2d',1,'#0c1017'],[54,ringColor,2.1],[48,'#c79356ad',.8]]){
  c.beginPath();c.arc(0,0,r,0,2*Math.PI)
  if(fill){c.fillStyle=fill;c.fill()}
  c.strokeStyle=col;c.lineWidth=w;c.stroke()
 }
 for(let k=0;k<60;k++){
  const a=k*Math.PI/30,lo=k%5===0?48.5:50
  line(lo*sin(a),lo*cos(a),52*sin(a),52*cos(a),k%5===0?'#f0d8ab':'#c8985d85',k%5===0?1.6:.75)
 }
 c.restore()
 glow(640,60,48,46,'#f6c57516')
 for(let s of [-1,1]){
  const x=640+56*s
  diamond(x,58,9,ink);diamond(x,58,8,gold,false);diamond(x,58,4,gold)
 }
 word(practice?'PRACTICE':'ROUND '+round,640,34,11.8,gold,'center',700,1.2,false,79)
 word(practice?'∞':Math.ceil(timer/60),640,71,practice?56:47,!practice&&timer<=600?'#ffa187':white,'center',700,0,true,84)
 diamond(640,111,7,ink);diamond(640,111,5,gold)
}
function hud(){
 layer('crown9',0,0,0,1280,213,()=>{
  rect(0,0,1280,213,gradient(0,0,0,213,'#030609fc','#040811da','#080b10ce','#06080eb5','#080b1100'))
  line(127,127,567,127,gradient(127,0,567,0,'#e2ce9970','#e2ce9900'))
  line(1153,127,713,127,gradient(1153,0,713,0,'#e2ce9970','#e2ce9900'))
 })
 lifeBars(players[0],0);lifeBars(players[1],1)
 dial9()
 if(practice){
  const a=show3?423:495
  for(const [x,w,k,label,hot] of [[a,132,'b',trainBlock?'GUARD ON':'GUARD OFF',trainBlock],[a+140,132,'l',trainSlow?'0.5× SPEED':'1× SPEED',trainSlow],...(show3?[[a+280,154,'c',captureEnabled?'MOCAP ON':'MOCAP OFF',captureEnabled]]:[])]){
   const over=area(x,132,w,29,k)
   metal9(x,132,w,29,over?'#283541':'#070d17da',hot?'#c99859':'#625d54',5)
   cap(k.toUpperCase(),x+16,146,21,over||hot,gold,20)
   word(label,x+35,146,12.6,hot?gold:white,'left',690,.46,false,w-39)
  }
 }
 const you=players[0]
 const state=[goreLevel,arenaIndex,practice,you.id,you.move,you.dash>0,you.block,you.y<0,you.atk?.kind,you.energy===100,you.path,you.atk?.path,mute,show3,available3].join('/')
 layer('guide',state,0,604,1280,116,footer)
 combatMeters(you)
 if(mode==='intro'&&!practice){
  c.save();c.shadowColor=ink;c.shadowBlur=12
  word(delay>25?'ROUND '+round:'FIGHT',640,219,48,gold,'center',800,3,true)
  c.restore()
 }
 if(pause&&practice&&mode==='fight'){
  // Leave the two fighters and all their points of contact in view.
  const label=players[0].atk
  rect(304,173,672,38,'#070d17ee')
  word(label?'ATTACK  '+label.age+' / '+label.total:'TICK  '+elapsed,396,191,15,white,'center',680,.2,false,158)
  for(const [x,k,title] of [[484,'.','STEP   .'],[642,'p','RESUME   P'],[800,'escape','ROSTER   ESC']]){
   const over=area(x,176,151,32,k)
   metal9(x,176,151,32,over?'#3b4751':'#151e29',over?gold:'#665143',3)
   word(title,x+75,192,14,gold,'center',700)
  }
  return
 }
 if(mode==='result'||mode==='end'||pause){
  const stopped=pause||mode==='end'
  rect(0,0,1280,606,stopped?'#0207119c':'#07080d49')
  rect(0,208,1280,185,gradient(0,0,1280,0,'#080b1100','#080b11d8','#090a10fc','#080b11d8','#080b1100'))
  rule(340,224,600)
  word(pause?'PAUSED':notice,640,284,51,gold,'center',700,3,true)
  const score=wins.join('   –   ')
  word(pause?'P   Resume      /      Esc   Choose fighter':mode==='end'?score+'      •      Enter   Rematch      /      Esc   Choose fighter':'ROUND '+round+'      •      '+score,640,342,19,white,'center',600,.8)
  if(pause)word('BROWSER   F or Q   Special        /        WINDOWS   F   Lower attack     Q   Special',640,367,14,gold,'center',600,.35,false,664)
  rule(340,382,600)
  if(stopped)area(390,242,500,114,pause?'p':'enter')
 }
}
let grade10=0,showGrade10=0,recovery10=0
const gradeNames10=['AUTO','ULTRA','PERFORMANCE']
// A compact screen does not need a 1080p back buffer on first launch.
// Honor explicit quality choices, including on a touch-enabled desktop.
const compactDisplay10=typeof window.matchMedia==='function'&&window.matchMedia('(max-width:740px), (pointer:coarse) and (max-width:1024px)')
function autoWidth10(){return compactDisplay10?.matches?1280:1920}
function saveOptions10(){
 try{window.localStorage?.setItem('gladiators.web.options.1',JSON.stringify({grade10,mute,goreLevel}))}catch{}
}
function loadOptions10(){
 try{
  const pref=JSON.parse(window.localStorage?.getItem('gladiators.web.options.1')||'null')
  if([0,1,2].includes(pref?.grade10))grade10=pref.grade10
  if([0,1,2].includes(pref?.goreLevel))goreLevel=pref.goreLevel
  if(typeof pref?.mute==='boolean')mute=pref.mute
 }catch{}
 res=quality3=[autoWidth10(),2560,1280][grade10]
}
function switchGrade10(){
 grade10=(grade10+1)%3
 res=quality3=[autoWidth10(),2560,1280][grade10];slow=recovery10=0
 saveOptions10()
 showGrade10=t+122;lastMenu=''
}
addEventListener('keydown',e=>{if(!e.repeat&&e.key.toLowerCase()==='o'&&!e.altKey&&!e.ctrlKey&&!e.metaKey){e.preventDefault();switchGrade10()}})
let lastMenu='',lastMenuT=-8,stats=false,frameCount=0,clock=0,fps=0,slow=0,res=1920,drawCost=0
loadOptions10()
compactDisplay10?.addEventListener?.('change',()=>{
 if(!grade10)res=quality3=autoWidth10()
 lastMenu='';resetClock10()
})
addEventListener('keydown',e=>{if(!e.repeat&&e.key.toLowerCase()==='i'&&!e.ctrlKey&&!e.metaKey&&!e.altKey)stats=!stats})
let opened8=false
const readyForRoster8=[...art.slice(20,26),imageOf('view1'),imageOf('view2'),imageOf('view3')]
function render(){
 if(!opened8){
  const ready=readyForRoster8.filter(i=>i&&i.complete!==false&&i.naturalWidth!==0).length
  window.gameBoot8?.show(ready)
  if(ready!==readyForRoster8.length){
   if(readyForRoster8.some(i=>!i||(i.complete&&i.naturalWidth===0)))window.gameBoot8?.issue('A required fighter or arena image failed to load.')
   return
  }
 }
 // Complete the first roster draw before scheduling optional multi-MB packs.
 if(opened8&&typeof warmPair9==='function')warmPair9()
 const key=[arenaIndex,goreLevel,showStats,pick,rival,mute,pointer.x,pointer.y,stats,show3,modelView,available3].join('/')
 if(mode==='select'&&!modelView&&key===lastMenu&&t-lastMenuT<5)return
 targets=[]
 const size=mode==='select'?[autoWidth10(),2560,1280][grade10]:res
 if(stage.width!==size){
  stage.width=size;stage.height=size*9/16;c.scale(size/1280,size/1280);c.imageSmoothingQuality='low'
 }
 if(mode==='select'){
  c.imageSmoothingQuality='high';if(modelView)collection();else selectScreen();c.imageSmoothingQuality='low'
  lastMenu=key;lastMenuT=t
 }else{lastMenu='';fightScene();hud()}
 if(!opened8){
  const loading=document.getElementById('loading')
  if(loading&&loading!==stage)loading.remove()
  opened8=true
 }
 if(t<showGrade10){rect(480,6,320,29,'#07101af2');word('O    GRAPHICS   /   '+gradeNames10[grade10],640,20,13,gold,'center',730,1.25)}
 if(stats){rect(0,0,254,21,'#000d');word(fps+' FPS   '+stage.width+' px   '+Math.round(drawCost)+' ms draw',8,10,14,white,'left')}
}
let last=0,acc=0,lastRAF=0,resync10=false,late10=0,active10=0,still10=''
function resetClock10(){
 resync10=true
 slow=recovery10=frameCount=late10=active10=0
 still10=''
}
function updateQuality10(){
 const monitoring=!grade10&&active10>0&&mode==='fight'&&!pause
 const pressure=monitoring&&(fps<54||late10>active10*.18)&&(drawCost>10||show3)
 slow=pressure?slow+1:0
 recovery10=monitoring&&fps>=58&&late10<=active10*.04&&drawCost<11?recovery10+1:0
 if(recovery10>=7){
  if(quality3<1280)quality3=1280
  else res=quality3=autoWidth10()
  recovery10=0
 }
 if(slow>=2){
  // Change the actual 3D raster size at the same time as the composite.
  // Otherwise the first recovery skipped directly from 960 to 1920.
  if(res>1280)res=quality3=1280
  else if(show3)quality3=960
  slow=0
 }
 late10=active10=0
}
function frame(now,sync=true){
 if(sync){lastRAF=performance.now();requestAnimationFrame(frame)}
 if(now<=last||document.hidden)return
 if(resync10){last=clock=now;acc=0;resync10=false}
 if(!pause&&mode==='fight'){
  active10++
  if(now-last>20)late10++
 }
 frameCount++
 if(now-clock>=1000){
  fps=Math.round(frameCount*1000/(now-clock));frameCount=0;clock=now
  updateQuality10()
 }
 if(!pause)acc+=Math.min(135,now-last)*(practice&&trainSlow&&mode==='fight'?.5:1)
 last=now
 if(pause){
  // Keep the rendered pose, not just the fight clock, still. Continue
  // refreshing the overlay on option changes, context loss or mouse input.
  const stamp=[t,arenaIndex,goreLevel,show3,available3,mute,grade10,stats,trainBlock,trainSlow,pointer.x,pointer.y].join('/')
  if(stamp===still10)return
  still10=stamp
 }else still10=''
 while(acc>=1000/60){
  t++;const take=mode==='fight'&&!freeze
  update();effects();motionTick()
  if(take)tap={}
  acc-=1000/60
 }
 subframe=clamp(acc/(1000/60),0,.9999)
 const before=performance.now()
 render()
 if(typeof window.syncDeck10==='function')window.syncDeck10()
 drawCost=.85*drawCost+.15*(performance.now()-before)
}
requestAnimationFrame(frame)
// Keep visible play responsive if a browser throttles the animation callback.
if(typeof setInterval==='function')setInterval(()=>{
 if(document.hidden||pause||mode==='end')return
 const now=performance.now()
 if(now-lastRAF>=35&&now-last>=(mode==='select'&&!modelView?80:12))frame(now,false)
},16)
