const floorY=583
let centerX=640,spread=1
function sx(x){return 640+(centerX-640)*.72+(x-centerX)*spread}
function motionTick(){
 if(!players.length)return
 for(const p of players){
  // Distribute recoil over several frames while preserving hit timing.
  p.previousX=p.shown??p.x
  const delta=p.x-(p.shown??p.x)
  p.shown=(p.shown??p.x)+delta*(p.stun||p.flash?.21:1)
  if(abs(p.shown-p.x)<.3)p.shown=p.x
  p.lost=Math.max(p.hp,(p.lost??100)-(p.flash?0:.85))
  if(!p.y&&p.prevY<0)p.landing=4
  else if(p.landing)p.landing--
  p.prevY=p.y
  const a=p.atk,kit=styles[p.id]
  let commitment=0
  if(a&&!a.rangeCast){
    const next=a.beats.findIndex(time=>time+5>=a.age)
    if(next>=0){
      const delta=a.age-a.beats[next],width=anchor[p.id][a.poses[next]]
      const extension=(width[0]+width[2]-width[4])*width[6]*kit.stature
      const gap=abs(players[1].x-players[0].x)
      const amount=clamp(gap+78-extension,5,kit.trait==='rush'?67:52)
      commitment=delta<-6?-5:amount*Math.max(0,1-Math.pow(delta/6,2))
    }
  }
  p.lean=(p.lean||0)*.56+commitment*.44
  if(p.stun)p.lean=0
 }
 const [p,o]=players
 centerX=(p.shown+o.shown)/2
 const dist=Math.max(96,o.shown-p.shown)
 const buffer=show3?clamp(84-dist*.075,0,84):clamp(117-dist*.092,0,112)
 spread=1+buffer/dist
 if(typeof advanceBattleFX==="function")advanceBattleFX()
}
function embers(menu=false){
 c.save();c.globalCompositeOperation='lighter'
 for(let x of [110,1170]){
  const y=415
  glow(x,y,75,92,'rgba(255,104,18,'+(.18+.05*sin(t*.29+x))+')')
  for(let i=1;i<=(menu?38:17);i++){
   const phase=((t*(1+i%3*.3)+i*33+x)%156)/156
   const px=x+(sin(i*231+x)*40+sin(t*.025+i)*18)*(phase+.32)
   const py=y-phase*(menu?470:185)
   c.globalAlpha=.83*(1-phase)
   line(px,py,px+.8*sin(i),py+1+i%4,'#ffa744',1+i%3*.43)
  }
 }
 c.restore()
}
function paintCel(p,pose,x,y,opacity=1,flash=false){
 const idx=p.id,source=pose<12?art[idx]:art[26+Math.floor(idx/3)]
 if(!source||source.complete===false||source.naturalWidth===0){
   if(typeof requestCel10==='function')requestCel10(pose<12?idx:26+Math.floor(idx/3))
   return
 }
 const [left,top,w,h,ax,ay,ratio]=pose<12?anchor[idx][pose]:motion[idx][pose-12],size=styles[idx].stature*ratio
 c.save();c.translate(x,y);c.scale(p.dir*size,size);c.globalAlpha=opacity
 const parts=pieces[idx+':'+pose]
 if(parts){
  c.beginPath()
  for(const [u,v,pw,ph] of parts)c.rect(u-ax,v-ay,pw,ph)
  c.clip()
 }
 const draw=()=>c.drawImage(source,left,top,w,h,left-ax,top-ay,w,h)
 draw()
 if(flash){
  c.globalCompositeOperation='lighter';c.globalAlpha=.36;draw()
 }
 c.restore()
}
function shadow(p){
 const x=sx(p.shown??p.x),opacity=clamp(1+p.y/235,.33,1)
 c.save();c.translate(0,p.dir*5);c.globalAlpha=opacity
 glow(x,floorY-1,179,23,'#000109ed')
 glow(x-58*p.dir,floorY-2,90,11,'#080407ec')
 glow(x+78*p.dir,floorY-2,87,11,'#050409de')
 if(p.dash||p.landing){
  const y=floorY-4
  for(let i=0;i<6;i++)glow(x-p.dir*(85+i*16),y-11*abs(sin(t*.3+i)),38,13,'#ffd9ad33')
 }
 c.restore()
}
function fighter(p){
 let pose=poseFor(p)
 if(p.landing&&!p.atk&&!p.stun&&!p.block&&p.hp>0&&p.landing>1)pose=8
 const a=p.atk,col=colors[p.id],isF=a?.kind==='f',special=isF||a?.finish
 let x=sx(p.shown??p.x),y=floorY+p.y+p.dir*5
 const kit=styles[p.id],step=p.stepClock/kit.stride*Math.PI*2
 if(pose===0&&!p.move&&!p.stun){
   const breath=sin((t+13*p.id)*(.025+kit.speed*.005))
   x+=p.dir*breath*(.45+kit.speed*.24)
 }
 if(p.move&&p.y===0){
   const bob=(1-cos(step*2))*.5
   y-=bob*clamp(kit.speed*.54,1.6,3.2)
   x+=(kit.speed*.67)*p.move*sin(step)
 }
 x+=p.dir*(p.lean||0)
 for(const g of p.ghosts)paintCel(p,g.pose,sx(g.x),floorY+g.y,g.life*.024)
 if(p.armor||special||p.dash)glow(x,y-155,174,214,col+(special?'83':'38'))
 paintCel(p,pose,x,y,1,p.flash>=4)
 if(p.block){
  glow(x+p.dir*59,y-235,52,87,aqua+'42')
  c.save();c.translate(x,y-223);c.scale(p.dir,1);c.beginPath();c.arc(-35,0,126,-.65,.65)
  c.strokeStyle=canParry(p)?white:aqua+'aa';c.lineWidth=2.3;c.stroke();c.restore()
 }
 if(a&&(special||a.kind==='d')){
  const b=a.beats.findIndex(h=>abs(a.age-h)<=4)
  if(b<0)return
  const age=a.age-a.beats[b]
  c.save();c.translate(x,y);c.scale(p.dir,1);c.globalCompositeOperation='lighter'
  c.globalAlpha=(special?.79:.36)*(1-abs(age)*.18)
  const bounds=anchor[p.id][a.poses[b]],end=clamp((bounds[0]+bounds[2]-bounds[4])*bounds[6]*kit.stature,126,278)
  if(a.rangeCast){
   if(p.id===2){
    const flash=clamp(1-abs(age)*.5,0,1)
    if(flash)glow(end-14,-197,39*flash,22*flash,'#ffcc77ff')
   }
  }else{
   const phase=age*3
   for(let j=0;j<(special?2:1);j++){
    c.beginPath()
    const off=j*8+phase
    if(kit.fx==='fall'){
     c.moveTo(-65,-330);c.quadraticCurveTo(end-14,-310+off,end,-134+off)
    }else if(kit.fx==='rise'){
     c.moveTo(-45,-127);c.bezierCurveTo(42,-95+off,end,-136+off,end-11,-306+off)
    }else if(kit.fx==='line'){
     c.moveTo(-8,-176+off*.4);c.lineTo(end,-194+off*.6)
    }else{
     c.moveTo(-60,-225+off);c.bezierCurveTo(-19,-121+off,end,-159+off,end,-201+off)
    }
    c.lineWidth=j?1:2.5;c.strokeStyle=gradient(-70,0,end,0,col+'00',col+'42',white+'b7');c.stroke()
   }
  }
  c.restore()
 }
}
function fightScene(){
 if(!show3&&!pause&&forge)forge.displayed=null
 c.save();c.translate(shake*cos(t*4.75),shake*sin(t*3.4)*.6);
 const center9=640+.72*(centerX-640),enlarge9=1+.128*clamp((826-abs(players[1].x-players[0].x))/615,0,1)
 c.translate(center9,486);c.scale(enlarge9,enlarge9);c.translate(-center9,-486);arena()
 if(flair)rect(0,0,1280,720,'rgba(8,3,16,'+flair*.018+')')
 const [p,o]=players
 groundBattleFX()
 shadow(p);shadow(o)
 const front=!o.atk||p.atk||o.stun
 if(!show3||!render3(players)){
  fighter(front?o:p);fighter(front?p:o)
 }else{
  for(const b of players)if(b.block){
   const x=sx(b.shown??b.x)+b.dir*51
   glow(x,floorY-219,45,76,aqua+'2a')
   c.save();c.translate(x,floorY-217);c.scale(b.dir,1);c.beginPath();c.arc(-37,0,93,-.72,.72)
   c.strokeStyle=canParry(b)?white:aqua+'b0';c.lineWidth=2.1;c.stroke();c.restore()
  }
 }
 for(const f of players)for(const z of f.bolts)flight(z)
 foregroundBattleFX()
 c.save();c.globalCompositeOperation='lighter'
 for(const z of fx){
  c.globalAlpha=Math.min(1,z.n/10)
  line(sx(z.x),z.y,sx(z.x-z.v*1.95),z.y-z.w*1.95,z.col,z.n*.17)
  if(z.n>8)glow(sx(z.x),z.y,11,11,z.col+'7b')
 }
 c.restore();c.restore()
}
