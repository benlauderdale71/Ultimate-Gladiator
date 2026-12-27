const levels8=['Clean','Blood','Gore']
function drawLoadout(s,p){
 const armoryLine=gradient(0,90,0,532,'#dba56000','#dbc08e6c','#dba56000')
 line(334,90,334,548,armoryLine);line(988,90,988,548,armoryLine)
 word('WARRIOR   /   '+String(pick+1).padStart(2,'0')+'   OF   20',47,122,14,gold,'left',750,2.05)
 word(s.title,45,161,30,white,'left',720,.48,true,275)
 word(s.style,47,194,19,s.color,'left',550,.35,false,270)
 line(47,220,311,220,'#edca8977')
 for(const [j,ch] of [...'asdef'].entries()){
  const x=62,y=249+j*57,active=p.atk?.kind===ch
  const hover=area(39,y-14,285,51,'demo'+ch)
  if(hover||active)metal9(39,y-14,285,51,gradient(39,0,324,0,active?'#ffb24544':'#ffdeaa22','#ffdeaa00'),null,5)
  if(j<4)line(50,y+39,312,y+39,gradient(50,0,312,0,'#e0c89966','#c8c5b300'))
  cap(ch.toUpperCase(),x,y+9,31,active||hover,ch==='e'?aqua:gold)
  const range=j===3||s.ranged&&j>=2
  word([s.moves[0],s.moves[1],s.moves[2],s.distance.name,s.specialName][j],x+28,y,j===4?16:18,j===4?gold:j===3?aqua:white,'left',650,.32,false,230)
  const def=j===4?s.special:j===3?s.distance:s.normals[ch]
  const startup=j===4?def.beats[0]:def.hit,amount=j===4?def.damage.reduce((a,b)=>a+b,0):def.damage
  word(startup+' frames to '+(range?'release':'hit')+'   /   '+amount+' base damage',x+28,y+21,13,muted,'left',510,0,false,233)
 }
 word('Click a move or press its key to preview',47,537,14.1,muted,'left',500)
 word('ARMOR    /    '+s.stats.armor,1007,124,14,gold,'left',700,1.66)
 word(s.stats.material,1006,156,24,white,'left',690,.5,true,232)
 for(const [i,k] of ['strength','agility','skill'].entries()){
  const y=192+i*24
  word(k.toUpperCase(),1008,y,12.2,muted,'left',620,1)
  rect(1098,y-2,91,4,'#73645379');rect(1098,y-2,.91*s.stats[k],4,gradient(1098,0,1189,0,'#bd874d',gold,white))
  word(s.stats[k],1227,y,15,white,'right',630)
 }
 word('COMBOS',1008,288,15,gold,'left',700,2.1)
 for(let j=0;j<2;j++){
  const q=s.combos[j]
  showKeys(q,1021,328+j*87,null,27)
  word(q.name,1008,363+j*87,16.7,white,'left',680,.65,true,230)
 }
}
function scouting(i,cpu){
 const col=cpu?aqua:gold,x=cpu?965:33,y=96,w=282,h=403,m=x+w/2,kit=styles[i],a=kit.stats
 c.save();facet9(x,y,w,h,14);c.clip()
 face(i,x,y,w,94,185,cpu)
 rect(x,y,w,94,gradient(x,y,x,y+94,'#01081142','#050c16c7'))
 rect(x,y+94,w,h-94,gradient(x,y+94,x,y+h,'#0f161ffa','#090d13fc','#05090cfa'))
 glow(m,y+229,165,52,col+'10')
 line(x+3,y+94,x+w-3,y+94,gradient(x,0,x+w,0,col+'16',col,col+'16'))
 c.restore()
 metal9(x,y,w,h,null,bronze9(y,h,cpu),14,1.6)
 metal9(x+4,y+4,w-8,h-8,null,col+'59',12,.85)
 word(cpu?'CPU':'YOU',x+14,y+24,13,col,'left',800,1.8)
 word(kit.title,x+14,y+69,23,white,'left',740,.7,true,w-24)
 for(const [idx,k] of ['strength','agility','skill','armor'].entries()){
   const v=a[k],row=y+116+26*idx
   word(k.toUpperCase(),x+14,row,12.5,muted,'left',670,1)
   rect(x+111,row-3,113,6,'#333d46');rect(x+111,row-3,1.13*v,6,gradient(x+111,0,x+224,0,cpu?'#338199':'#a87644',col,white))
   for(let tick=1;tick<5;tick++)line(x+111+22.6*tick,row-3,x+110+22.6*tick,row+3,'#040708a0')
   word(v,x+w-15,row,16,white,'right',690)
 }
 word(a.material,m,y+229,18,col,'center',670,.63)
 word('HEAD '+a.head+'   /   BODY '+a.torso+'   /   LEGS '+a.legs,m,y+254,12.7,muted,'center',660,.62)
 rule(x+13,y+274,w-26,col)
 cap('D',x+26,y+299,24,false,gold,23);word(kit.prop,x+49,y+299,16,white,'left',650,.18,false,188)
 cap('E',x+26,y+332,24,true,col,23);word(kit.distance.name,x+49,y+332,16,col,'left',650)
 const r=kit.distance
 word(r.damage+' base dmg   /   '+(r.cooldown/60).toFixed(1)+'s rearm',x+49,y+359,14,muted,'left',530)
 word('Range   '+r.range+'     ·     '+r.type,x+49,y+381,14,muted,'left',530)
}
function selectScreen(){
 layer('menuArena',arenaIndex,0,0,1280,720,()=>{
  c.drawImage(venuePhoto(),0,0,1280,720)
  rect(0,0,1280,720,gradient(0,0,0,720,'#03060aec','#070c13bf','#06090dd3','#06090d','#05080d'))
  rect(332,0,616,546,gradient(332,0,948,0,'#06090d','#06090d00','#06090d00','#06090d00','#06090d'))
  glow(640,14,390,135,'#ce934828')
  glow(640,516,425,76,'#e9c07810')
 })
 const draw=showStats?scouting:feature
 draw(pick,false);draw(rival,true)
 embers(true)
 layer('tournamentTitle',showStats,343,0,594,94,()=>{
  // A two-line emblem keeps the subtitle legible on a 720p display.
  // Cap both lines inside the inner tips of the bronze ornaments.
  const titleGold=gradient(0,7,0,42,'#ffe2a4','#fffaf0','#f8e7c8','#ddb379','#986039')
  c.save()
  glow(640,53,218,24,'#a01e1c70')
  c.shadowColor='#020507';c.shadowBlur=5;c.shadowOffsetY=2
  word('GLADIATORS',640,24,39,titleGold,'center',700,5.7,true,352)
  word('BLOODLINES OF WAR',640,54,18.5,'#ffdfb5','center',700,3.8,true,314)
  c.restore()
  word(showStats?'COMPARE FIGHTERS':'CHOOSE YOUR FIGHTER',640,80,13.5,gold,'center',690,2.93,false,260)
  for(let s of [-1,1]){
   const a=640+s*143,b=640+s*292
   line(a,80,b,80,gradient(a,0,b,0,gold,'#f8d59400'))
   diamond(a,80,5,gold);diamond(a+s*9,80,3,gold,false)
   const h=640+s*225,tip=640+s*186
   line(tip,35,h-s*15,35,gradient(tip,0,h,0,'#ddb37900',gold))
   line(h+s*15,35,b,35,gradient(h,0,b,0,gold,'#ddb37900'))
   for(const k of [-1,1])line(h,35+k*15,h,35+k*24,gold)
   diamond(h,35,18,bronze9(22,26),false)
   diamond(h,35,11,gradient(0,27,0,43,'#ffac81','#ba3026','#560d12'))
   diamond(h,35,11,gold,false)
   diamond(h,33,3,'#fff0ca')
  }
 })
 if(available3)menuLink9(27,12,185,'v','3D ARMORY')
 menuLink9(27,48,185,'x',showStats?'PORTRAITS':'COMPARE',showStats)
 if(available3)menuLink9(1068,12,185,'g',show3?'3D FIGHTERS':'2D FIGHTERS',show3)
 menuLink9(1068,48,185,'h','FX   /   '+levels8[goreLevel].toUpperCase(),false)
 for(let i=0;i<20;i++)thumb(i)
 const kit=styles[pick]
 if(showStats){
  word('P1    /    '+kit.styleTip,640,516,15,gold,'center',600,.22,false,1200)
  word('CPU    /    '+styles[rival].styleTip,640,537,15,aqua,'center',600,.2,false,1200)
 }else{
  word(kit.styleTip||kit.tip,640,524,17,white,'center',520,.22,false,1160)
 }
 const ai=area(31,553,114,49,'j')
 cap('J',45,577,26,ai,gold,26)
 word('ARENA',70,577,14,gold,'left',720,1.47)
 for(let j=0;j<4;j++){
  const x=156+j*275,y=551,w=263,h=52
  const hot=area(x,y,w,h,'place'+j),active=j===arenaIndex
  const photo=j?imageOf('view'+j):art[20]
  c.save();facet9(x,y,w,h,7);c.clip()
  const sw=photo.naturalWidth,sh=photo.naturalHeight
  c.drawImage(photo,0,.25*sh,sw,.41*sh,x,y,w,h)
  rect(x,y,w,h,gradient(x,0,x+w,0,active?'#070e1644':'#07101aa8','#060c14bd','#080d16d3'))
  word(venues[j].toUpperCase(),x+w*.5,y+27,15.4,active||hot?white:'#e6dcc9','center',740,1.12,true,w-39)
  c.restore()
  metal9(x,y,w,h,null,active?gold:hot?white:'#91887788',7,active?1.8:1)
  if(active){
   diamond(x+16,y+26,7,gold);diamond(x+16,y+26,12,gold,false)
   line(x+10,y+h-3,x+w-10,y+h-3,gradient(x,0,x+w,0,gold+'00',white,gold+'00'))
  }
 }
 button(183,622,268,'Q','CHANGE RIVAL')
 button(473,622,334,'ENTER','START MATCH',true)
 button(829,622,268,'T','PRACTICE')
 word('ARROWS OR CLICK   Choose fighter      /      RIGHT-CLICK   Choose rival      /      M   Sound '+(mute?'off':'on')+'      /      O   '+gradeNames10[grade10],640,699,14,'#c6c8cc','center',540,.58)
 word('v0.10',1240,699,13,'#baae99','right',600,1.4)
}
function showProtection(f,i,x,align){
 const rating=styles[f.id].stats
 const f0=clamp(f.armorHP/100,0,1),col=f0<.25?'#ff9a65':'#fbdda9'
 c.save();c.translate(x(228),115);c.scale(i?-1:1,1)
 rect(68,-2,99,4,'#b5bee44f');rect(68,-2,99*f0,4,col);c.restore()
 word(f0?'ARMOR':'BROKEN',x(228),115,11.9,col,align,720,1)
 word(Math.ceil(f.armorHP)+'%',x(442),115,12.4,col,i?'left':'right',660)
 if(f.counterTime>0&&!f.announce)word('RIPOSTE',x(415),175,14,aqua,i?'left':'right',800,1)
 if(i&&practice&&f.lastImpact&&!f.announce&&!f.showHits){
  const o=f.lastImpact
  c.save();c.shadowColor='#02070a';c.shadowBlur=4
  word(o.type.toUpperCase()+'   /   '+o.zone.toUpperCase()+'    ·    '+o.damage+' DMG',1253,143,16,white,'right',710,.52,false,382)
  word(rating.material+'    /    '+o.prevented+' absorbed    /    '+o.wear+' wear',1253,165,14.3,gold,'right',610,.22,false,382)
  c.restore()
 }
}
function footer(){
 const p=players[0],kit=styles[p.id]
 rect(0,604,1280,116,gradient(0,604,0,720,'#030609ee','#0a1018f9','#060a0ffc'))
 line(0,606,1280,606,gradient(0,0,1280,0,'#bb8a48aa','#ffdd93cc','#755c3cae','#f8deaccc','#bb8a48aa'),1.25)
 for(const x of [17,1263]){
  diamond(x,609,6,ink);diamond(x,609,5.5,gold,false);diamond(x,609,2.2,gold)
 }
 const labels=['Move','Dash','Guard','Jump',...kit.moves,'Special',kit.distance.name]
 const codes=['← →','↑','↓','SPACE','A','S','D','F / Q','E']
 const xs=[47,158,251,368,491,616,735,864,996],ws=[55,31,31,64,30,30,30,49,30]
 const states=[p.move,p.dash,p.block,p.y<0,...'asdfe'.split('').map(k=>p.atk?.kind===k)]
 for(let j=0;j<9;j++){
  const w=ws[j],x=xs[j]
  cap(codes[j],x,637,w,!!states[j]||j===7&&p.energy===100,j===7?gold:aqua)
  word(labels[j],x+w/2+8,637,15.4,j===7&&p.energy===100?gold:j===8?aqua:white,'left',610,0,false,j===8?109:j===3?50:72)
 }
 line(462,621,462,652,'#ffffff3b')
 line(1159,621,1159,698,'#ffffff3b')
 word('P   Pause',1175,637,15,muted,'left',600)
 word('Esc   Roster',1175,684,15,muted,'left',600)
 line(24,661,1138,661,gradient(24,0,1138,0,'#c9cbc90b','#d0c1a35c','#c9cbc92a'))
 word('COMBOS',24,686,13.7,gold,'left',700,1.28)
 for(let i=0;i<2;i++){
  const q=kit.combos[i],x=133+i*305
  showKeys(q,x,686,p,25)
  word(q.name,x+q.keys.length*31+3,686,14.7,p.path===q.keys?gold:white,'left',650,.44,false,167)
 }
 if(practice)word('R  Reset',745,686,14,aqua,'left',600)
 word('H  '+levels8[goreLevel],845,686,14,muted,'left',600)
 if(available3)word('G  '+(show3?'3D':'2D'),961,686,14,gold,'left',610)
 word('M  Sound '+(mute?'off':'on'),1140,686,14,muted,'right',570)
}
function combatMeters(p){
 const cool=p.rangeCD||0,def=styles[p.id].distance
 rect(982,653,155,3,'#596269')
 rect(982,653,155*(1-cool/def.cooldown),3,cool?'#efb463':aqua)
 if(cool)word((cool/60).toFixed(1),1144,619,12.5,gold,'right',640)
 if(practice||pause){
  const y=pause&&practice&&mode==='fight'?225:pause?406:179
  c.save();c.shadowColor='#02070a';c.shadowBlur=5
  word('J   '+venues[arenaIndex].toUpperCase()+(practice?'      /      GAP  '+Math.round(abs(players[0].x-players[1].x)):''),640,y,12.5,white,'center',680,1.29)
  c.restore()
 }
}
