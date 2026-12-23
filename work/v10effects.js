// The particle simulation has its own random stream. Cosmetic changes never
// advance the AI's random state or write to a combatant's physics or hit data.
const battleFX=(()=>{
 const tau=2*Math.PI
 // blade light, reflected bounce, trail length, spread, energy direction, resonant frequency
 // Angles are measured in facing space. Negative angles throw particles upwards.
 const signatures=[
  ['#ffd18c','#e55e33',5,.32,-.15,815],   // Spartan thrust
  ['#e2e5ff','#a19bf8',8,.5,-.93,1660],  // katana
  ['#e3fff6','#74b9ae',3,.14,-.05,542],
  ['#ffe39a','#c86934',7,.77,.58,635],   // axe
  ['#ffedaf','#d39248',5,.29,-.1,275],
  ['#fff5de','#e8bd83',8,.69,.71,884],
  ['#fff0ca','#d5644a',5,.41,-.29,1040],
  ['#f7e4b5','#c58446',4,.29,-.42,448],
  ['#fff0a5','#ff922f',9,.62,-.75,1261],
  ['#f5e9ff','#c58bff',6,.22,.125,917],
  ['#a1fee9','#438876',7,.85,.72,394],
  ['#ebf3ff','#eea955',9,.55,-.06,292],
  ['#c7f8ff','#5ab0aa',8,.48,-.24,1492],
  ['#f2fdda','#86bd95',10,.88,.83,579],
  ['#f8f1d1','#fa765a',7,.54,-.73,1124],
  ['#ffddcf','#d55b4f',5,.51,.24,1331],
  ['#e4f7ff','#8394e0',5,.15,-.29,1950],
  ['#ffe8a9','#ea8d37',6,.23,.08,223],
  ['#fff4ff','#fc9cba',10,.63,-1.02,1570],
  ['#f6dfef','#d790d5',6,.57,-.42,1233]
 ]
 let bits=[],marks=[],shocks=[],owner=null,rnd=8009
 const films=new WeakMap(),poses=new WeakMap(),launches=new WeakMap(),ribbons=new WeakMap()
 const cache=new Map()
 const rand=()=>((rnd=Math.imul(1664525,rnd)+1013904223>>>0)/4294967296)
 const level=()=>typeof goreLevel==='number'?goreLevel:2
 const norm=x=>clamp(x,0,1)
 const mix=(x,y,k)=>x+(y-x)*k
 const X=x=>centerX+(x-640-(centerX-640)*.72)/spread
 const time=()=>pause||freeze||mode!=='fight'||typeof subframe!=='number'?0:subframe
 function reset(){
  const actor=players[0]
  if(actor!==owner){
   bits.length=shocks.length=marks.length=0;owner=actor
   rnd=0x809af+((actor?.id??0)*43)+(players[1]?.id??0)
  }
 }
 function film(p){
  let q=films.get(p)
  if(!q){q={w:[0,0,0,(.086+.6180339*p.id)%1],cuts:[],wet:0,edge:0,soles:[0,0],hp:p.hp,foot:0};films.set(p,q)}
  return q
 }
 function wounds(p,preview){
  const s=level()
  if(preview||s===0||!p)return [0,0,0,0]
  const v=film(p).w
  return s===2?v:[v[0]*.6,v[1]*.6,v[2]*.42,v[3]]
 }
 // Short mono samples: a filtered pressure transient, a decaying resonance
 // bank and a lower thump. Render once per material, reuse with stereo panning.
 // This local noise source stays independent even when the user toggles sound.
 let noiseSeed=1911
 const noise=()=>((noiseSeed=Math.imul(noiseSeed,1664525)+1013904223>>>0)/2147483648-1)
 function soundAt(type,x,pitch=1,gain=1){
  if(mute||!audio||audio.state==='suspended'||typeof audio.createBuffer!=='function')return
  const sr=audio.sampleRate
  const code=type+sr
  let buf=cache.get(code)
  if(!buf){
   const [d,low,high,body,air,bass,ring,release,pluck]=({
    steel:[.55,.28,.98,0,.44,.24,1732,15,.23],
    bronze:[.46,.21,.96,1,.49,.29,1064,18,.21],
    wood:[.24,.13,.66,0,.54,.38,330,31,.31],
    cloth:[.15,.09,.39,0,.44,.42,150,48,.14],
    swing:[.21,.007,.102,0,.66,0,0,32,0],
    slice:[.15,.17,.95,0,.35,.26,2220,53,.09],
    bow:[.32,.21,.85,1,.27,.06,224,21,.21],
    report:[.49,.08,.86,0,.58,.52,108,22,.1],
    earth:[.26,.014,.16,0,.35,.44,130,39,.065],
    wet:[.24,.18,.79,0,.44,.22,339,48,.02],
    split:[.33,.13,.72,1,.5,.21,680,29,.17]
   })[type]
   buf=audio.createBuffer(1,Math.ceil(sr*d),sr)
   const channel=buf.getChannelData(0)
   let a=0,b=0,e=0,f=0,decay=1
   for(let j=0;j<channel.length;j++){
    const z=j/sr,h=z/d,k=noise()
    const travel=type==='swing'?1.23-.75*h:1
    a+=(k-a)*Math.min(.999,low*42000/sr)
    b+=(k-b)*Math.min(.999,high*42000/sr*travel)
    e+=(k-e)*.125
    f+=(e-f)*.035
    const fast=type==='report'?Math.exp(-z*36)+.35*Math.exp(-z*10):Math.exp(-z*43)
    const amp=type==='swing'?Math.pow(sin(Math.PI*Math.pow(h,.69)),3):fast
    const pulses=type==='wet'||type==='split'?.15+Math.pow(sin(160*z+2*sin(z*114)),4)*2.7:1
    const w=tau*ring*z,r=(sin(w)+.46*sin(w*(body?1.63:1.506))+.21*sin(w*2.241))*.74
    const airNoise=(b-a)*air*amp*pulses
    const thud=(sin(tau*(z*56+.97*(1-Math.exp(-z*88))))*.75+f*3)*bass*Math.exp(-z*32)
    const tail=type==='report'?e*.47*Math.exp(-z*8):0
    const value=airNoise+thud+r*pluck*decay+tail
    channel[j]=Math.tanh(value*1.64)*Math.min(1,z*1540)*norm((d-z)*80)
    decay*=1-release/sr
   }
   cache.set(code,buf)
  }
  const src=audio.createBufferSource(),g=audio.createGain()
  src.buffer=buf
  if(src.playbackRate)src.playbackRate.value=clamp(pitch,.52,1.8)
  g.gain.value=.24*gain
  src.connect(g)
  if(typeof audio.createStereoPanner==='function'){
    const pan=audio.createStereoPanner()
    pan.pan.value=clamp((sx(x)-640)/840,-.68,.68)
    g.connect(pan);pan.connect(audio.destination)
  }else g.connect(audio.destination)
  src.start(audio.currentTime)
 }
 // World positions survive camera changes, with distinct floor lanes
 // preventing sprayed droplets from gathering along a ruler-straight line.
 function particle(what,x,y,v,w,r,len,colour,gravity=.33,drag=.983){
  const p={what,x,y,v,w,r,len,colour,gravity,drag,age:0,floor:floorY-8+rand()*23,spin:rand()*tau,spinV:rand()*.4-.2,behind:rand()<.35}
  if(bits.length>=384){
   // Reserve the heavier material until it settles even during combinations.
   // Retire aerosol, sparks and fine droplets first, without splitting the
   // physics update or dropping an entire previous strike at once.
   let count=0,removed=0
   for(const b of bits){
    if(removed<24&&(b.what==='mist'||b.what==='dust'||b.what==='spark'||b.r<1.9)){
     b.done=true;removed++
    }else bits[count++]=b
   }
   bits.length=count
   if(!removed){
    for(let i=0;i<16;i++)bits[i].done=true
    bits.splice(0,16)
   }
  }
  bits.push(p)
  return p
 }
 const isRed=p=>p.what==='blood'||p.what==='clot'||p.what==='mist'
 function cloud(x,y,n,size,d,colour,smoke=false){
  for(let j=0;j<n;j++){
   const k=rand()
   particle(smoke?'smoke':'dust',x+(k-.5)*21,y+(rand()-.5)*5,d*(k*2+.2),-.41-rand()*(smoke?1.5:1.15),(.45+rand())*size,18+rand()*(smoke?39:23),colour,smoke?-.019:-.005,.945)
  }
 }
 // Coherent sheets, atomised spray and torn material have different drag.
 // Units are scene pixels and fixed simulation ticks (197 px/m, 60 Hz).
 // The full gravity term is therefore just over .53 px/tick².
 const wet=['#a71218','#850512','#650410','#950b10','#51020a','#bc1b18']
 const stamps=new Map()
 const primeOrder=[4,0,5,1,2,3]
 let primed=0
 const lane=()=>typeof arenaIndex==='number'?arenaIndex:0
 const pixel=x=>x/spread
 function poseAt(p,k){
  const ref=show3&&poses.get(p)?.[k]
  return ref&&t-ref.t<5?ref:null
 }
 function site(p,w){
  const a=poseAt(p,w.zone),f=styles[p.id].stature
  let x=p.shown??p.x,y=floorY+p.y
  if(a){
   x+=a.dx+pixel(p.dir*w.ox*a.co+w.oy*a.si)
   y=p.y+a.y-p.dir*w.ox*a.si+w.oy*a.co
  }else{
   const fallen=!p.hp&&mode!=='fight'
   x+=pixel(p.dir*(fallen?-58:w.ox+(w.zone==='legs'?18:7)))
   y+=fallen?-34:w.oy-(w.zone==='head'?302:w.zone==='legs'?130:225)*f
  }
  return {x,y,tilt:a?Math.atan2(-a.si,a.co):0}
 }
 function bead(x,y,v,w,r,thick=false,col=null,layer=null){
  const body=thick||r>2.1
  const q=particle(thick?'clot':'blood',x,y,v/spread,w,r,88+rand()*30,col||wet[Math.floor(rand()*wet.length)],body?.533:.43,body?.987:.917+rand()*.055)
  q.tail=thick?.24:.29+rand()*.81
  q.lane=lane()
  q.floor=floorY+(rand()-.41)*(thick?37:49)
  q.behind=layer??(rand()<.235)
  q.spinV*=thick?1.5:.48
  q.seed=Math.floor(rand()*4)
  return q
 }
 function mist(x,y,dir,angle,speed,r,back){
  const q=particle('mist',x,y,dir*cos(angle)*speed/spread,sin(angle)*speed-.7,r,14+rand()*11,'#69000b',.024,.872)
  q.angle=Math.atan2(sin(angle),dir*cos(angle))
  q.seed=Math.floor(rand()*4);q.behind=back
 }
 function aim(e,base){
  const dir=e.dir||e.p.dir,tip=poseAt(e.p,'blade')
  if(e.z&&Number.isFinite(e.z.angle))return Math.atan2(sin(e.z.angle),Math.max(.1,cos(e.z.angle)*dir))
  if(!tip||!tip.active||Math.hypot(tip.vx,tip.vy)<3)return base
  const angle=Math.atan2(tip.vy,Math.max(4,tip.vx*dir))
  return mix(base,angle,norm(Math.hypot(tip.vx,tip.vy)/38)*.71)
 }
 function wound(e,x,y,D,theta,energy,zone,cut,pierced,ranged,hard){
  const g=level()
  if(!g)return 0
  const {o,p,ko}=e
  const blunt=!cut&&!pierced,ball=e.type==='shot'
  const stop=norm((e.prevented||0)/Math.max(1,e.raw||e.damage))
  const covered=hard&&!e.broken?norm((styles[o.id].stats?.[zone]||0)*.01*o.armorHP*.01):0
  const closure=norm(.84*stop+.24*covered)
  const load=(e.damage+(ko?13:0)+(e.broken?4:0))*(1-.61*closure)
  const impact=norm(load*(cut?1.25:ball?1.13:pierced?1.03:.69)/23)
  if(blunt&&zone!=='head'&&impact<.195)return 0
  const deep=g===2&&(ko||e.end||e.broken||impact>.53)
  const lethal=deep&&ko
  const m=film(o),index=zone==='head'?0:1,weapon=film(p)
  m.w[index]=norm(m.w[index]+impact*.93+.055)
  if(!ranged&&!blunt){
   weapon.w[2]=norm(weapon.w[2]+.11+impact*.99)
   if(g===2){weapon.wet=116+Math.round(impact*84);weapon.edge=0}
  }
  const angle=aim(e,cut?theta:pierced?-.06:-.29)
  const cutSite={zone,dir:D,ox:zone==='legs'?2.5:zone==='head'?5:10,oy:zone==='legs'?-5:zone==='head'?3:rand()*20-8,age:0,
   extent:zone==='head'?7+9*impact:zone==='legs'?9+13*impact:13+19*impact,
   angle,impact,lethal,pierced,blunt,seed:Math.floor(rand()*4),deep,phase:rand()*tau}
  const flow=site(o,cutSite)
  cutSite.restTilt=flow.tilt
  if(g===2){
   if(m.cuts.length===4)m.cuts.shift()
   m.cuts.push(cutSite)
   cutSite.len=lethal?128:deep?74+Math.round(impact*46):31
  }
  // Use a spread of neighbouring velocities. Adjacent drops remain part of
  // one tapered stream until the strand thins or breaks on impact.
  const scale=energy*(g===1?.62:1)*(.79+.37*impact)
  const speed=scale*(ball?1.25:pierced?1.04:blunt?.78:1)
  const broad=blunt?1.9:ball?.62:pierced?.86:1.43
  const bundles=g===1?1:lethal?7:deep?5:2
  for(let i=0;i<bundles;i++){
   const reverse=i===1||lethal&&i===5
   const arc=(reverse?-.45:angle)+(rand()-.5)*broad+(i===2?-.55:0)
   const force=speed*(.64+.48*rand())*(reverse?.51:1)
   const dir=reverse?-D:D,back=i===1||i===4
   const count=g===1?3:(deep?6:4)+Math.floor(rand()*3)
   const radius=(g===1?.89:1.13+impact*1.16)*(.63+rand()*.65)
   // Penetrating projectiles have a smaller entry splash and a narrow
   // forward plume at the opposite surface. Intact armor blocks the exit.
   const through=deep&&pierced&&ranged&&closure<.24&&!reverse
   const traverse=through?(zone==='head'?21:zone==='legs'?18:36):0
   const ox=flow.x+pixel((rand()-.5)*6+D*cos(angle)*traverse)
   const oy=flow.y+(rand()-.5)*8+sin(angle)*traverse
   const cross=rand()*.18-.09,colour=wet[(i+cutSite.seed)%wet.length]
   let prev=null
   for(let j=0;j<count;j++){
    const u=j/(count-1),v=force*(.19+.86*u),rad=radius*(.66+rand()*.31+u*.61)*(ranged&&reverse?.62:1)
    const a=arc+u*cross+rand()*.026
    const q=bead(ox+dir*u*8*cos(a),oy+u*8*sin(a),dir*cos(a)*v,sin(a)*v-1.1-1.55*u,rad,false,colour,back)
    q.drag=.976-.008*u;q.gravity=.451+.047*u;q.thread=prev;q.link=2.2+radius
    q.tail=.37+rand()*.56
    prev=q
   }
  }
  const count=Math.round((g===1?.27:1)*((deep?21:9)+impact*26+(lethal?26:0)))
  for(let j=0;j<count;j++){
   const back=j%5===2,dir=back?-D:D
   const a=(back?-.44:angle)+(rand()-.5)*broad*(j%4?1.52:3.1)
   const v=speed*(.17+rand()*1.22)*(back?.72:1)
   const r=(.53+rand()**2*(deep?2.47:1.74))*(g===1?.83:1)
   const q=bead(flow.x+rand()*10-5,flow.y+rand()*13-6,dir*cos(a)*v,sin(a)*v-1.08-rand()*3.7,r)
   if(j%4===0){q.gravity=.32;q.drag=.895;q.len=23+rand()*17}
  }
  if(deep){
   const torn=lethal?(blunt?5:12):Math.round(1+impact*4)
   for(let j=0;j<torn;j++){
    const dir=j%4?D:-D,a=angle+(rand()-.5)*2.63
    const v=scale*(.26+rand()*.45),r=(1.67+rand()**1.37*(lethal?5.6:3.65))*(blunt?.77:1)
    const q=bead(flow.x,flow.y,dir*cos(a)*v,sin(a)*v-1.41-rand()*3.28,r,true)
    q.fibrous=(j%3===0&&cut)||lethal&&j%2===1
    q.strand=r*(.84+rand()*1.15)
   }
   for(let j=0;j<(lethal?7:4);j++)mist(x,y,j===2?-D:D,angle+(rand()-.5)*1.37,2+rand()*5,18+rand()*21,j%2===0)
   soundAt('wet',x,.86+rand()*.22,lethal?1.17:.79)
  }
  return deep?2:1
 }
 function seep(p,m){
  const list=m.cuts
  for(let j=list.length-1;j>=0;j--){
   const w=list[j],n=++w.age
   if(n>203){list.splice(j,1);continue}
   if(n>w.len)continue
   const {x,y,tilt}=site(p,w)
   if(w.lethal&&n===16&&p.hp===0){
    deposit(x,floorY+5+p.dir*3,w.dir*(.86+rand()),7.7+rand()*2.05,true,true)
    w.contactX=x
   }else if(w.lethal&&!p.hp&&n>16&&n<55&&n%8===0&&y>floorY-55){
    // Leave a wet contact trail as the body comes to rest.
    const travel=x-(w.contactX??x)
    deposit(x,floorY+5+p.dir*3,clamp(travel,-6,6),3.87-(n-16)*.031,true)
    w.contactX=x
   }
   if(y>=floorY-5)continue
   const pulse=n%34
   if(w.deep&&(n<=9||n>30&&pulse<5&&n<76)){
    const f=(1-n/w.len)*(.44+.56*sin(Math.PI*(.1+.8*(n<12?n/10:pulse/5))))
    const arc=w.angle+(tilt-w.restTilt)*w.dir-.22+.14*sin(w.phase+n*.35)
    const v=(w.lethal?11:7)*f,side=w.dir*(pulse<5&&n>30?-1:1)
    const q=bead(x,y,side*cos(arc)*v+(p.vx||0)*.32,sin(arc)*v-1.8*f,1+1.8*f,false,'#8d0712',false)
    q.thread=w.last&&n-w.lastTick===1?w.last:null;q.link=4.2;q.drag=.985;q.tail=.81
    w.last=q;w.lastTick=n
   }else if(n%13===4){
    const q=bead(x,y+6,(p.vx||0)*.55+rand()-.5,.74+rand(),1.45+rand()*1.53)
    q.tail=.49;q.floor=floorY+p.dir*6+rand()*7
   }
  }
  if(m.wet>0){
   const a=poseAt(p,'blade'),n=m.wet--
   if(a&&!a.thrown){
    const speed=Math.hypot(a.vx,a.vy)
    if(n%19===2||speed>18&&m.edge<=0){
     const x=(p.shown??p.x)+a.dx,y=p.y+a.y
     if(y<floorY-3&&Math.abs(x-p.x)<410){
      const sling=speed>18?3:1
      for(let j=0;j<sling;j++){
       const f=(.09+rand()*.24)*Math.min(1,40/Math.max(1,speed))
       const q=bead(x,y+1,a.vx*f+rand()-.5,a.vy*f+.58,1.06+rand()*1.45)
       q.tail=.76
      }
      m.edge=6
     }
    }
   }
   m.edge--
  }
 }


 // Tools reuse small seeded masks. The painted contour and capillary specks
 // never change between frames, even as a spreading pool changes dimensions.
 function stamp(kind,seed){
  const key=kind*8+seed
  if(stamps.has(key))return stamps.get(key)
  const img=document.createElement('canvas')
  img.width=192;img.height=112
  const a=img.getContext('2d')
  let v=34231+key*57469
  const r=()=>((v=Math.imul(v,1664525)+1013904223>>>0)/4294967296)
  const spot=(x,y,w,h,col,tilt=0)=>{
   a.beginPath();a.ellipse(x,y,w,h,tilt,0,tau);a.fillStyle=col;a.fill()
  }
  const field=(x,y,w,h,color)=>{
   a.save();a.translate(x,y);a.scale(w,h)
   const d=a.createRadialGradient(0,0,0,0,0,1)
   d.addColorStop(0,color);d.addColorStop(1,'#48000900');a.fillStyle=d;a.fillRect(-1,-1,2,2);a.restore()
  }
  a.save();a.translate(96,56)
  if(kind===0){
   // A coarse aerosol envelope with a finer cloud of suspended beads.
   for(let i=0;i<28;i++){
    const u=r(),x=(u-.5)*119,y=(r()-.5)*(26+23*u)
    field(x,y,14+r()*19,7+r()*15,i%3?'#85001142':'#be17152c')
   }
   for(let i=0;i<232;i++){
    const x=(r()-.5)*173,y=(r()-.5)*(66+x*.29),w=.3+r()**3*1.74
    spot(x,y,w*1.52,w*.77,i%2?'#be1b20d4':'#4c010cad',r()*.6-.3)
   }
  }else if(kind===1||kind===2){
   // Rough contact perimeter, a darker rim, and irregular wet channels.
   const dry=kind===2
   const shape=(scale,y,fill)=>{
    a.beginPath()
    for(let j=0;j<77;j++){
     const u=tau*j/77,f=1+.066*sin(u*4.1+key)+.085*sin(7*u+.61*key)+.051*cos(15*u-key)
     const x=scale*64*f*cos(u),v=scale*31*f*sin(u)+y
     if(!j)a.moveTo(x,v);else a.lineTo(x,v)
    }
    a.closePath();a.fillStyle=fill;a.fill()
   }
   field(0,4,87,49,'#250006e0')
   shape(1.065,1,dry?'#300914df':'#23020bef')
   const d=a.createLinearGradient(0,-32,0,34)
   d.addColorStop(0,dry?'#4d090e':'#5c040e');d.addColorStop(.36,dry?'#6d0d11':'#830610')
   d.addColorStop(.56,'#3d010b');d.addColorStop(1,dry?'#4a0a0f':'#750512')
   shape(1,0,d)
   for(let j=0;j<85;j++){
    const u=r()*tau,f=.83+r()*.57,s=.53+4.1*r()**3
    spot(cos(u)*f*62,sin(u)*f*32,s*1.2,s*.69,['#670312d2','#35000be9','#5a0611aa'][j%3],u)
   }
   for(let j=0;j<70;j++){
    const x=r()*108-54,y=(r()-.5)*43*(1-(x/65)**2)
    spot(x,y,2+9*r(),.58+r()*1.85,dry?'#32051132':j%3?'#3000094a':'#c2252629',.14*r()-.07)
   }
  }else if(kind===3){
   // Broken, dragged sole impression. Each mark has heel and forefoot gaps.
   for(let i=0;i<96;i++){
    const f=r(),x=f*141-68,y=(r()-.5)*(19+31*(f-.1))
    if(f>.26&&f<.43&&y>0)continue
    spot(x,y,3+r()*14,.9+r()*4,i%3?'#4d0212ac':'#7706159d',(.5-f)*.29)
   }
   for(let i=0;i<32;i++)spot(r()*164-82,37*r()-19,1+12*r(),.43+r()*.72,'#a30e15ab')
  }else if(kind===4){
   // A wound rim is built from tapered slivers, with a few displaced lips.
   for(let j=0;j<32;j++){
    const x=r()*113-56,y=(r()-.5)*13+3*sin(.1*x)
    spot(x,y,6+17*r(),2+10*r()*(1-Math.abs(x)/65),j%3?'#62030ee0':'#290206de',.4*r()-.2)
    if(j%3===0)spot(x,y-6,r()*7+1,1.5,'#d637349b',.24*r()-.12)
   }
   for(let j=0;j<72;j++){
    const x=r()*164-82,y=(r()-.5)*(19+57*r()),s=.4+r()**3*3
    spot(x,y,s*1.26,s,j%3?'#830209be':'#4c030bbc')
   }
   spot(0,1,58,3.2,'#250009de',.015)
  }else{
   // Fibrous fragments use asymmetrical silhouettes rather than discs.
   for(let j=0;j<19;j++){
    const x=r()*82-41,y=(r()-.5)*(60-Math.abs(x)*.66)
    spot(x,y,10+r()*21,6+r()*15,j%4?'#4a010b':'#6f030c',r()*.83-.4)
    spot(x,y-4,8+r()*16,3+r()*8,j%3?'#821018':'#af2524',r()*.83-.37)
    if(j%3===0)spot(x-3,y-9,3+r()*5,2,'#f09678aa',-.23)
   }
   for(let j=0;j<11;j++){
    const y=(r()-.5)*31
    a.beginPath();a.moveTo(-28,y);a.quadraticCurveTo(-46,y+r()*20,-58-r()*31,y+r()*16-9)
    a.strokeStyle=j%3?'#630f19dc':'#c4372ce5';a.lineWidth=.9+r()*3;a.stroke()
   }
  }
  a.restore()
  stamps.set(key,img)
  return img
 }
 function paintStamp(kind,seed,x,y,w,h,angle=0){
  const image=stamp(kind,seed)
  if(!angle)c.drawImage(image,x-w,y-h,w*2,h*2)
  else{
   c.save();c.translate(x,y);c.rotate(angle)
   c.drawImage(image,-w,-h,2*w,2*h)
   c.restore()
  }
 }
 function deposit(x,y,v,r,chunk=false,pool=false,foot=false){
  const venue=lane(),wet=venue===1,stone=wet||venue===2
  const speed=Math.min(13,Math.abs(v)*spread)
  const area=r*r*(pool?6.8:chunk?1.69:1)*(wet?1.13:stone?1:.85)
  const d=v>=0?1:-1
  if(!foot&&r>1.4){
   for(let j=marks.length-1;j>=0;j--){
    const m=marks[j]
    if(m.foot||m.lane!==venue||m.age>500)continue
    const dx=x-m.x,dy=y-m.y
    if(Math.abs(dx)>m.w*.62+2||Math.abs(dy)>m.h*.64+1)continue
    const blend=area/(m.volume+area)
    m.x+=dx*blend*.35;m.y+=dy*blend*.47
    m.volume=Math.min(940,m.volume+area*.8)
    m.pool=m.pool||pool;m.age*=.79;m.gloss=0
    return
   }
  }
  if(marks.length>=138){
   let i=0
   while(i<marks.length-1&&(marks[i].volume>42||marks[i].pool))i++
   marks.splice(i,1)
  }
  const w=foot?19+r:Math.max(1.2,r*1.23+speed*.48)
  const h=foot?5.7:Math.max(.81,r*.65)
  marks.push({x,y,w,h,volume:area,speed,d,age:0,gloss:0,lane:venue,pool,foot,seed:Math.floor(rand()*4),
   slant:(rand()-.5)*(foot?.22:.128),wet:stone,wetness:wet?1.1:stone?.8:.47,extra:rand()})
 }
 function imprint(p){
  if(p.r<.9||p.lane!==lane()||p.landed)return
  p.landed=true
  const chunk=p.what==='clot',r=p.r
  deposit(p.x,p.floor,p.v,r,chunk)
  if(r>2.05&&!p.bounce){
   const n=chunk?5:2
   for(let j=0;j<n;j++){
    const q=bead(p.x,p.floor-1,p.v*spread*.52+rand()*5-2.4,-rand()*(chunk?3.65:2.1)-.82,.37+rand()*(chunk?1.58:1.03),false,p.colour,false)
    q.floor=p.floor+rand()*4;q.tail=.58;q.len=18;q.bounce=true
   }
  }
  if(chunk&&Math.abs(p.v)>1.75)deposit(p.x+p.v*2.1,p.floor+1,p.v*.83,r*.52)
 }
 function touch(p,m,step){
  if(p.y<0||p.hp===0)return
  const id=step&1,a=poseAt(p,'foot'+id),d=p.move||p.dir
  const x=(p.shown??p.x)+(a?.dx??pixel((id?1:-1)*41)),y=floorY+(id?6:-3)
  let saturation=m.soles[id]
  for(let j=marks.length-1;j>=0;j--){
   const q=marks[j]
   if(q.lane===lane()&&!q.foot&&q.age<550&&Math.abs(q.x-x)*spread<q.w*.71+11&&Math.abs(q.y-y)<q.h+10){
    saturation=Math.max(saturation,norm(q.volume/38))
    q.volume*=.93
   }
  }
  if(saturation>.13){
   deposit(x-d*pixel(p.dash?14:3),y,d*(p.dash?7:3),saturation*5,false,false,true)
   const last=marks[marks.length-1]
   last.strength=saturation;last.slant+=id?.094:-.094
   if(p.dash||p.landing)last.w+=13
  }
  m.soles[id]=saturation*.55
 }


 function flare(type,x,y,dir,r,angle,colour,special,parry=false){
  if(shocks.length>14)shocks.shift()
  shocks.push({type,x,y,dir,r,angle,colour,special,parry,age:0,len:type==='flash'?4:parry?14:9})
 }
 function grit(x,y,dir,energy,kind,angle,n,accent){
  const heat=kind==='spark',stone=kind==='grit'
  for(let i=0;i<n;i++){
   const a=angle+(rand()-.5)*(i%3?1.78:4.1)+(i%4===1?Math.PI:0)
   const speed=(.22+rand())*energy
   const col=stone?['#b08657','#e9d1a2','#87512c'][i%3]:heat?['#ffbf60',accent,'#fff5bf','#ff822a'][i%4]:['#986039','#6a3e2a','#c99458'][i%3]
   const q=particle(kind,x,y,dir*cos(a)*speed,sin(a)*speed-rand()*2.3,heat?.39+rand()*1.38:.96+rand()*2.28,9+rand()*(heat?17:24),col,heat?.26:.58,heat?.929:.968)
   q.tail=.42+rand()*.84
  }
 }
 function origin(actor,zone){
  const xy=show3?poses.get(actor)?.[zone]:null
  const current=(actor.shown??actor.x)
  return xy&&t-xy.t<=4?[current+xy.dx,actor.y+xy.y]:[current+actor.dir*(zone==='legs'?19:8),floorY+actor.y-(zone==='head'?302:zone==='legs'?130:225)*styles[actor.id].stature]
 }
 function emit(e){
  if(!e.p)return
  reset()
  const {p,o,a}=e,id=p.id,D=e.dir||p.dir,beat=e.beat??0
  const power=e.special||a?.kind==='f',end=e.end||!!a?.finish
  const palette=signatures[id]
  const [hot,cold,n,spreadArc,elevation,ring]=palette
  const theta=power&&beat%2===1&&!end?elevation*-.64:elevation
  const ranged=a?.rangeCast||a?.kind==='e'
  const heavy=!!(power||end||a?.kind==='d')
  if(e.event==='swing'){
   if(!ranged){
    soundAt('swing',p.x,(heavy?.88:1.36)*(1+ring/6300),heavy?1:.46)
    if(power&&beat===0&&!p.y)cloud(p.x-68*D,floorY-9,6,16,-D,'#d4ac70')
   }else if(e.kind!=='bullet')soundAt('swing',p.x,.95,.6)
   return
  }
  if(e.event==='release'){
   const kind=e.kind??e.z?.kind??(id===2?'bullet':'arrow')
   const useGun=kind==='bullet',arrow=kind==='arrow'
   const rifle=id===2
   const u={x:e.x??p.x+75*D,y:e.y??393+p.y,actor:p,action:a,beat,kind,dir:D,age:e.z?.age??0}
   if(e.z)launches.set(e.z,u)
   if(useGun){
    soundAt('report',p.x,rifle?1.19:.74,rifle?.82:1.1)
    flare('flash',u.x,u.y,D,rifle?41:53,-.025,hot,power)
    shocks[shocks.length-1].mouth=u
    if(rifle)particle('brass',p.x+28*D,u.y-38,-D*(2+rand()*2.42),-3-rand()*2,3,62,'#ebc884',.41)
   }else if(arrow)soundAt('bow',p.x,id===4?1.32:.89,1.01)
   else soundAt('swing',p.x,kind==='spear'?.736:1.23,.78)
   return
  }
  if(e.event!=='impact'||!o)return
  const guard=e.guard||e.parry,deflect=!!guard||e.armored,zone=e.zone||'torso'
  const damage=Math.max(0,e.damage||0),stopped=e.prevented||0
  const hard=/iron|plate|steel|metal|bronze|mail|lamellar|scale|chain|brigandine|cuirass|brass/i.test(e.material||styles[o.id].stats?.material||'')
  const shield=guard&&[0,3,4,6,7,8,17].includes(o.id)
  const metallic=e.parry||shield&&![7].includes(o.id)||hard&&(deflect||stopped>0||e.broken)
  const wood=shield&&o.id===7||!metallic&&guard||e.broken&&!hard
  const spike=e.type==='pierce'||e.type==='shot',cut=e.type==='cut'
  const anchor=origin(o,guard?'torso':zone)
  const x=anchor[0]-D*(guard?show3?68:49:zone==='head'?11:21),y=anchor[1]+(guard?-5:4)
  const powerRatio=norm((damage+stopped)/21)
  const energy=5+4*powerRatio+(end?4:0),tint=e.parry?aqua:power?cold:metallic?'#ffc875':'#ffe3b2'
  const amount=!deflect&&damage>0?wound(e,x,y,D,theta,energy,zone,cut,spike,ranged,hard):0
  if(metallic){
   grit(x,y,D,energy*(e.parry?1.6:1),'spark',theta,Math.round(e.parry?32:8+13*powerRatio+(e.broken?17:0)),e.parry?aqua:hot)
   soundAt(/bronze/i.test(e.material)?'bronze':'steel',x,(e.parry?1.27:.86)+ring/5700,deflect?.98:.64)
  }else if(wood){
   grit(x,y,D,energy*.72,'chip',theta,guard?7:13,hot);soundAt('wood',x,1,.86)
  }else if(!cut&&!spike)cloud(x,y,4,12,D,'#e8cfac')
  if(e.broken){
   grit(x,y,D,energy*.51,metallic?'spark':'chip',-.66,12,white)
   soundAt('split',x,.87,1.03)
  }
  if(!deflect||e.broken)soundAt(cut||spike?'slice':'cloth',x,1.28-powerRatio*.41,heavy?1:.77)
  if(!guard||power)soundAt('earth',x,1.34-.57*powerRatio,end?.86:.41)
  flare(deflect?'brace':cut?'cut':spike?'pierce':'blunt',x,y,D,14+powerRatio*25+(e.parry?11:0),theta,tint,power||end,e.parry)
  if(amount)shocks[shocks.length-1].blood=amount
  if(power||end){
   // Local blast of grit at foot level emphasizes weight without obscuring faces.
   if(!o.y){cloud(o.x,floorY-4,end?7:3,15,D*1.57,'#caa26f');grit(o.x,floorY-7,D,5,'grit',-.53,end?9:4,cold)}
  }
 }
 function advance(){
  reset()
  const g=level(),dt=freeze&&mode==='fight'?.46:1
  // Spread mask creation over intro ticks, away from the first impact.
  if(g===2&&mode==='intro'&&primed<24&&typeof document!=='undefined'){
   stamp(primeOrder[primed>>2],primed&3)
   primed++
  }
  for(const p of players){
   const m=film(p)
   if(!g||m.hp<p.hp)m.w[0]=m.w[1]=m.w[2]=0
   if(g<2||m.hp<p.hp){m.wet=m.cuts.length=0;m.soles[0]=m.soles[1]=0}
   m.hp=p.hp
   if(g===2)seep(p,m)
   const gait=gaitStyles10[p.id],heft=.59+.014*gait.land
   const step=Math.floor(p.stepClock*2/(styles[p.id].stride*gait.cycle))
   const ground=['#bf9060','#9aa6af','#b1c1ca','#b49b7b'][lane()]||'#bf9d74'
   if(p.landing===4&&!p.y){
    if(g===2)touch(p,m,step)
    const count=Math.round(heft*(lane()===1?2:4))
    cloud(p.x+21,floorY-4,count,13*heft,1,ground)
    cloud(p.x-21,floorY-5,count,12*heft,-1,ground)
    soundAt('earth',p.x,1.22/heft,.33*heft)
   }
   if((p.move&&!p.y&&step!==m.foot)||p.dash&&p.dash%3===0){
    if(g===2)touch(p,m,step)
    const d=p.move||p.dir;cloud(p.x-d*52,floorY-4,p.dash?4:Math.round(1+gait.lift*.056),p.dash?18:11*heft,-d,ground)
    if(!p.dash)soundAt('earth',p.x,(1.46+rand()*.29)/heft,.164*heft)
   }
   m.foot=step
  }
  if(g<2)marks.length=0
  let k=0
  for(const m of marks){
   m.age++;m.gloss++
   if(m.age>1520||m.lane!==lane())continue
   if(!m.foot){
    // Slower creep for heavy deposits. Rain disperses the shallow edge.
    const rad=Math.sqrt(m.volume),flow=m.pool?.047:m.volume>18?.112:.17
    const w=rad*(m.wet?3.19:2.51)+m.speed*1.06
    const h=rad*(m.wet?.929:.72)
    m.w+=flow*(w-m.w);m.h+=flow*(h-m.h)
    if(m.age<=11)m.x+=pixel(m.d*m.speed*.23*(1-m.age/12))
    if(m.lane===1&&m.age>190)m.volume*=.9975
   }
   marks[k++]=m
  }
  marks.length=k
  for(const d of shocks){
   if(d.age===1&&d.type==='flash'){
    const mouth=show3&&d.mouth?.point
    cloud(mouth?X(mouth.x):d.x,mouth?mouth.y:d.y,6,10,d.dir,'#b9b7b6',true)
   }
   d.age++
  }
  shocks=shocks.filter(d=>d.age<d.len)
  k=0
  const drops=[]
  for(const p of bits){
   const red=isRed(p)
   if(red&&(!g||g===1&&p.what!=='blood'||p.lane!==lane())){p.done=true;continue}
   const step=red?dt:1
   const oldY=p.y
   p.age+=step;p.x+=p.v*step;p.y+=p.w*step;p.spin+=p.spinV*step
   const drag=1-(1-p.drag)*step
   p.v*=drag;p.w=p.w*drag+p.gravity*step
   if(p.age>=p.len||p.x< -180||p.x>1460){p.done=true;continue}
   if(p.y>=p.floor&&p.w>0){
    if(red){
     p.done=true
     if(g===2&&p.what!=='mist'){
      // Intersect the last segment at floor height to avoid a one-frame
      // slide or pop when a fast-moving droplet turns into a contact stain.
      p.x-=p.v*step*norm((p.y-p.floor)/Math.max(.001,p.y-oldY))
      drops.push(p)
     }
     continue
    }
    if(!p.bounces&&(p.what==='brass'||p.what==='chip'||p.what==='spark'||p.what==='grit')){
      p.y=p.floor-1;p.w*=-.28;p.v*=.78;p.bounces=1
    }else continue
   }
   bits[k++]=p
  }
  bits.length=k
  for(const p of drops)imprint(p)
 }


 function oval(x,y,rx,ry,rot,col){
  c.beginPath();c.ellipse(x,y,rx,ry,rot,0,tau);c.fillStyle=col;c.fill()
 }
 function shape(col,...points){
  c.fillStyle=col;c.beginPath();c.moveTo(points[0],points[1])
  for(let i=2;i<points.length;i+=2)c.lineTo(points[i],points[i+1])
  c.closePath();c.fill()
 }
 function ground(){
  reset()
  if(level()===2){
   c.save()
   for(const m of marks){
    if(m.lane!==lane())continue
    const x=sx(m.x),y=m.y,w=m.w,h=m.h
    if(x+w*2<0||x-w*2>1280)continue
    const a=norm((1520-m.age)/240)
    if(m.foot){
     c.globalAlpha=.87*a*m.strength*norm((520-m.age)/210)
     paintStamp(3,m.seed,x,y,w,h,m.slant)
     continue
    }
    c.globalAlpha=.95*a
    if(w<4||h<1.4)oval(x,y,w,h,m.slant,m.wet?'#610413':'#4c020bbb')
    else{
     paintStamp(m.wet?1:2,m.seed,x,y,w*1.48,h*1.64,m.slant)
     // Speculars turn with the venue's key light and fade as the edge dries.
     const gloss=norm(1-m.gloss/(m.wet?555:244))*m.wetness
     if(w>7&&gloss>.02){
      const side=m.lane===2?-1:1
      c.globalAlpha=a*gloss*.68
      oval(x-side*w*.22,y-h*.42,w*(.116+.13*m.extra),.4+h*.064,m.slant,m.wet?'#ffd3c6':'#d35740')
      if(w>17)oval(x+side*w*.56,y-h*.33,w*.083,.55,m.slant,'#d96e66')
     }
    }
   }
   c.restore()
  }
  drawParticles(true)
 }
 function drawCuts(){
  if(level()!==2)return
  c.save()
  for(const p of players){
   const m=film(p)
   for(const w of m.cuts){
    // Only shade the wet lip here. Long-lived staining is evaluated by
    // the underlying mesh shader, in its undeformed texture coordinates.
    if(w.age>49||!p.hp&&(!show3||w.age>19))continue
    const a=site(p,w),x=sx(a.x),y=a.y
    if(y>floorY)continue
    const life=norm(1-w.age/(w.deep?50:27))
    if(!life)continue
    const r=w.extent*(.79+.21*norm(w.age/5))
    c.globalAlpha=life*(w.deep?.88:.63)
    const cutAngle=a.tilt-w.restTilt+w.angle*w.dir
    paintStamp(4,w.seed,x,y,w.pierced||w.blunt?r*.56:r,3.52+w.impact*(w.deep?11.8:5.1),cutAngle)
    if(!w.deep||w.age<2)continue
    // Gravity aligns the collecting beads with the ground under a tilted cut.
    const len=Math.min(w.zone==='head'?12:17,w.age*.81)
    const col='#5a010c'
    c.globalAlpha=life*.78
    for(let j=0;j<2;j++){
     const v=(j?1:-1)*r*(.1+.07*w.seed)
     const xx=x+v*cos(cutAngle),yy=y+v*sin(cutAngle)
     const dx=(j?1:-1)*sin(w.phase)*len*.15
     line(xx,yy,xx+dx,yy+len*(j?.53:1),col,j?1.05:1.79)
     if(!j)oval(xx+dx,yy+len,1.21,1.87,.06,'#8e0913')
    }
   }
  }
  c.restore()
 }
 function drop(p,x,y,u,a,g,detail){
  const speed=Math.hypot(p.v*spread,p.w)
  const r=p.r,dx=p.v*p.tail*spread,dy=p.w*p.tail
  c.globalAlpha=(g===1?.8:.98)*a
  const previous=p.thread
  if(g===2&&previous&&!previous.done&&p.age<19){
   const nx=sx(previous.x+previous.v*u),ny=previous.y+previous.w*u
   const d=Math.hypot(nx-x,ny-y)
   if(d<34&&d>.33){
    const w=p.link*norm(1-p.age/19)*norm((34-d)*.053)
    const tx=(ny-y)/d*w*.53,ty=(x-nx)/d*w*.53
    if(w>.36){
     shape(p.colour,x+tx,y+ty,nx+.27*tx,ny+.27*ty,nx-.27*tx,ny-.27*ty,x-tx,y-ty)
     if(w>1.95&&detail>.36)line(x+tx*.78,y+ty*.78,nx,ny,'#ec6f5d65',.55)
    }
   }
  }
  if(r<.86&&detail<.5){
   rect(x-r,y-r,2*r,2*r,p.colour)
   return
  }
  if(speed>1.82&&p.tail>.2){
   const h=p.tail*speed
   const tx=dy*r*.84/h,ty=-dx*r*.84/h
   shape(p.colour,x+tx,y+ty,x-dx,y-dy,x-tx,y-ty)
  }
  if(r<1.04){oval(x,y,r,r,0,p.colour);return}
  const angle=Math.atan2(p.w,p.v*spread)
  oval(x,y,r*(1.02+norm(speed/19)*.38),r*.88,angle,p.colour)
  if(r>1.55&&detail>.14){c.globalAlpha*=detail;oval(x-r*.28,y-r*.49,r*.38,r*.159,-.18,'#ff988586')}
 }
 function drawParticles(back){
  const u=time(),g=level(),detail=norm((385-bits.length)/126)
  c.save()
  for(const p of bits){
   const red=isRed(p)
   if(p.behind!==back||red&&(!g||p.lane!==lane()||g===1&&p.what!=='blood'))continue
   const age=p.age+u,l=norm(age/p.len)
   const x=sx(p.x+p.v*u),y=red?Math.min(p.floor,p.y+p.w*u):p.y+p.w*u,r=p.r
   if(x< -95||x>1375||y< -110)continue
   const a=norm((1-l)*4.5)
   c.globalAlpha=a
   if(p.what==='mist'){
    const w=r*(.65+1.91*l)
    c.globalAlpha=norm((1-l)**1.7*.84)
    paintStamp(0,p.seed,x,y,w*1.49,w*.87,p.angle)
   }else if(p.what==='dust'||p.what==='smoke'){
    const w=r*(.68+1.65*l)
    c.globalAlpha=norm((1-l)**1.7*(p.what==='dust'?.37:.61))
    glow(x,y,w,w*(p.what==='dust'?.68:.93),p.colour)
   }else if(p.what==='blood'){
    drop(p,x,y,u,a,g,detail)
   }else if(p.what==='clot'){
    if(p.fibrous){
     const angle=p.spin+u*p.spinV
     const dx=cos(angle)*p.strand,dy=sin(angle)*p.strand
     line(x,y,x-dx,y-dy,'#6e0613',r*.59)
     line(x-.4,y-.5,x-dx*.82,y-dy*.84,'#bf393498',r*.19)
    }
    paintStamp(5,p.seed,x,y,r*(p.fibrous?2.34:1.76),r*1.53,p.spin+u*p.spinV)


   }else if(p.what==='spark'){
    c.globalCompositeOperation='lighter'
    c.globalAlpha=a*(1-.72*l)
    line(x,y,x-p.v*p.tail,y-p.w*p.tail,p.colour,r*(1-.54*l))
    if(r>1.22)glow(x,y,6,6,p.colour+'71')
    c.globalCompositeOperation='source-over'
   }else{
    c.save();c.translate(x,y);c.rotate(p.spin)
    if(p.what==='brass'){
      rect(-4,-1.5,8,3,'#563415');rect(-4,-1,8,1.23,p.colour);rect(-4,-2,1,4,'#ce9047')
    }else{
      shape(p.colour,r*1.91,-r*.54,-r*.84,-r*.85,-r,r*.78,.47*r,r*.89)
    }
    c.restore()
   }
  }
  c.restore()
 }

 // Contact flares last just a few simulation ticks. The hilt and blade
 // trajectories beneath them remain visible during hit stop.
 function foreground(){
  drawCuts()
  drawParticles(false)
  const u=time()
  c.save();c.globalCompositeOperation='lighter'
  for(const p of shocks){
   const life=norm((p.age+u)/p.len),a=(1-life)**1.52
   const mouth=show3&&p.mouth?.point
   const x=mouth?mouth.x:sx(p.x),y=mouth?mouth.y:p.y
   c.save();c.translate(x,y);c.scale(p.dir,1);c.rotate(p.angle)
   const r=p.r*(.61+.58*life),col=p.colour
   c.globalAlpha=a
   if(p.type==='flash'){
    glow(r*.61,0,r*1.84,r*.85,'#ff9128')
    shape('#ffb631',-3,2,9,-2,.25*r,-r*.4,r*.54,-r*.07,r*1.84,0,r*.65,r*.07,.43*r,.3*r,7,4)
    shape('#fffad2',0,0,.46*r,-4,1.17*r,0,.38*r,4)
    glow(0,0,32,23,'#ffffd3')
   }else{
    // A short, narrow glint leaves the cut and ejected material legible.
    if(p.blood)c.globalAlpha*=p.blood===2?.22:.49
    glow(0,0,r*2.3,r*1.7,col+'9f')
    glow(0,0,r*.85,r*.66,'#ffe6bbce')
    if(p.type==='cut'||p.parry){
      const len=r*(p.special||p.parry?3.2:1.7)
      const sh=gradient(-len,0,len,0,col+'00',col+'82','#fff7e7',col+'7c',col+'00')
      shape(sh,-len,0,0,-2,len,0,0,2.4)
    }
    if(p.type==='pierce'||p.type==='brace'){
      for(let i=0;i<4;i++){
        c.rotate(Math.PI*.5)
        shape(col,0,0,r*.4,-1,r*(p.type==='pierce'&&i%2?2.1:1.1),0,r*.4,1.1)
      }
    }
    if(p.parry||p.special&&p.type==='blunt'){
      c.beginPath();c.arc(-r*.52,0,r*(.53+life*2),-1.1,1.22)
      c.strokeStyle=col;c.lineWidth=.41+a*2.27;c.stroke()
    }
   }
   c.restore()
  }
  c.restore()
 }
 function weaponTrace(r,p,H,preview){
  const world=(node,local=[0,0,0])=>{
   const v=node.localToWorld(new H.T.Vector3(...local))
   return {x:640+v.x,y:360-v.y}
  }
  if(!preview){
   let pose=poses.get(p)
   if(!pose){pose={};poses.set(p,pose)}
   function anchor(name,node,height=0,offset=.11){
    const v=world(node,[0,height,0]),up=world(node,[0,height+offset,0])
    const den=Math.max(.001,Math.hypot(v.x-up.x,v.y-up.y))
    pose[name]={dx:X(v.x)-(p.shown??p.x),y:v.y-p.y,t,co:(v.y-up.y)/den,si:(v.x-up.x)/den}
   }
   anchor('head',r.head)
   anchor('torso',r.chest,.327)
   anchor('legs',r.limbs[1].thigh,-.21)
   for(let i=0;i<2;i++){
    const v=world(r.limbs[i].foot)
    pose['foot'+i]={dx:X(v.x)-(p.shown??p.x),y:v.y-p.y,t}
   }
   // Carry the live edge and its velocity in the same camera space as
   // contact. Never sample a jump across a renderer swap or a new round.
   const v=world(r.weapon,r.gear.tip||[0,r.gear.length||.54,0])
   const prior=pose.blade,dx=X(v.x)-(p.shown??p.x),dy=v.y-p.y
   if(!prior||t!==prior.t){
    const dt=prior?Math.max(1,t-prior.t):1
    const valid=prior&&dt<=3&&!r.throwing&&!prior.thrown&&Math.abs(dx-prior.dx)<129&&Math.abs(dy-prior.y)<129
    const vx=valid?(dx-prior.dx)*spread/dt:0,vy=valid?(dy-prior.y)/dt:0
    pose.blade={dx,y:dy,t,active:!!p.atk,thrown:r.throwing,vx,vy}
   }
   const m=film(p)
   if(level()===2&&!r.throwing&&m.wet>0){
    const radius=(.48+.89*m.w[2])*(1+.48*norm((m.wet%19)/19))
    oval(v.x,v.y+radius,radius,radius*1.37,0,'#63040de1')
    oval(v.x-.3,v.y+.48*radius,.28*radius,.22*radius,0,'#ed7d71b0')
   }


  }else if(forge.camera.zoom>1.02)return true
  const a=p.atk
  if(!a){ribbons.delete(r);return true}
  const power=a.kind==='f'||!!a.finish
  const range=a.rangeCast||a.kind==='e'
  const [hot,cold,streak,width]=signatures[p.id]
  const delta=Math.min(...a.beats.map(i=>abs(i-a.age)))
  if(range){
   let tip=typeof releasePoint==='function'?releasePoint(r,p,H):null
   if(!tip&&p.id===2)tip=world(r.weapon,[0,.078,.603])
   if(tip&&Number.isFinite(tip.x)&&Number.isFinite(tip.y)){
    if(!preview){
      for(const bolt of p.bolts)if(bolt.action===a&&bolt.age<=3){
       const record=launches.get(bolt)
       if(record&&!record.point)record.point=tip
      }
      for(const f of shocks)if(f.mouth?.actor===p&&f.mouth.action===a&&!f.mouth.point)f.mouth.point=tip
    }
    if(delta<1.4&&[2,15,16].includes(p.id)){
      c.save();c.globalCompositeOperation='lighter';c.globalAlpha=norm(1-delta*.72)
      glow(tip.x,tip.y,31,20,'#ffba70d1')
      c.restore()
    }
   }
   return true
  }
  if(r.throwing||delta>(power?7:5)){ribbons.delete(r);return true}
  const j=a.beats.findIndex(b=>a.age<=b+4),pose=a.poses[Math.max(0,j)]??6
  const bash=(a.kind==='a'||a.kind==='s'&&styles[p.id].moves[1]==='Bash'||power&&pose===4)&&r.hasShield
  const kick=a.kind==='s'&&['Kick','Knee','Step','Boot'].includes(styles[p.id].moves[1])&&!a.finish
  const check=a.kind==='a'||a.kind==='s'&&styles[p.id].moves[1]==='Punch'
  const arm=kick?r.limbs[1].foot:bash?r.shield:check?r.limbs[1].hand:r.weapon
  const sm=kick||check||bash
  const tip=world(arm,kick?[.16,0,0]:bash?[.08,.16,.054]:check?[0,.055,0]:r.gear.tip||[0,r.gear.length,0])
  const hilt=world(arm,kick?[-.08,0,0]:bash?[-.16,-.077,0]:check?[0,-.065,0]:[0,0,0])
  const k=sm?.78:.28+width*.33
  let trail=ribbons.get(r)
  if(!trail||trail.a!==a||trail.arm!==arm){trail={a,arm,line:[]};ribbons.set(r,trail)}
  const pts=trail.line
  if(!pts.length||!pause&&!freeze&&t!==pts[pts.length-1].t){
    const prior=pts[pts.length-1]
    if(prior&&(t-prior.t>4||Math.hypot(tip.x-prior.x,tip.y-prior.y)>252))pts.length=0
    pts.push({...tip,t,hx:mix(tip.x,hilt.x,k),hy:mix(tip.y,hilt.y,k)})
    if(pts.length>(sm?4:power?streak:5))pts.shift()
  }
  if(pts.length<2)return true
  c.save()
  c.globalCompositeOperation='lighter'
  const fade=norm(1-delta/(power?8:6))
  for(let i=1;i<pts.length;i++){
   const b=pts[i],q=pts[i-1],mult=i/pts.length
   const velocity=Math.hypot(b.x-q.x,b.y-q.y)
   const amp=norm(velocity/33)*fade*mult**1.7
   if(amp<.009)continue
   const span=gradient(b.x,b.y,b.hx,b.hy,hot,cold+'83',cold+'00')
   c.globalAlpha=amp*(power?.37:sm?.097:.18)
   shape(span,q.x,q.y,b.x,b.y,b.hx,b.hy,q.hx,q.hy)
   c.globalAlpha=amp*(power?.98:sm?.33:.66)
   line(q.x,q.y,b.x,b.y,hot,(power?2.4:1.25)*mult)
   if(power){
    c.globalAlpha=amp*.56
    for(const pct of [.115,.27,.291]){
     line(mix(q.x,q.hx,pct),mix(q.y,q.hy,pct),mix(b.x,b.hx,pct),mix(b.y,b.hy,pct),pct<.2?hot:cold,pct<.2?1.05:.66)
    }
   }
  }
  if(power&&delta<2.1){
   c.globalAlpha=norm(1-delta*.42)*.66
   glow(tip.x,tip.y,26,20,hot)
  }
  c.restore()
  return true
 }
 function flight(z){
  const [hot,cold]=signatures[z.id],kind=z.kind??(z.id===2?'bullet':'arrow'),D=z.dir
  const power=z.action.kind==='f',sample=time()
  const record=launches.get(z),age=(z.age??46-z.life)+sample
  const ball=kind==='bullet',spear=kind==='spear',arrow=kind==='arrow',knife=kind==='knife',axe=kind==='axe'
  const tilt=z.angle??(D<0?Math.PI:0)
  // Match the animated release joint in screen space. Visual correction falls
  // away during free flight. The true intercept remains at the fixed tick.
  let x=sx(z.x)+D*sample*z.speed*spread,y=z.y+sin(tilt)*sample*z.speed
  const lead=show3&&record?.point
  if(lead){
    // Bleed off the launch offset slower than horizontal travel. A slow
    // tumbling axe should never appear to stop or backtrack after release.
    const dx=clamp(lead.x-sx(record.x),-146,146)
    const k=(1-norm((age-1)/Math.max(7,Math.abs(dx)*2.17/z.speed)))**1.29
    x+=dx*k
    y+=clamp(lead.y-record.y,-132,132)*k
  }else if(show3&&!z.arc){
    const q=norm(1-age*.074)
    y-=q*(ball?78:63);x+=D*q*43
  }
  const angle=Math.atan2(sin(tilt),cos(tilt)*D)
  const size=spear?z.id===6?210:179:arrow?129:knife?57:kind==='dart'?z.id===10?136:47:axe?55:ball?17:12
  const shift=ball?0:axe?10:size*.53
  const alpha=norm((age+.5)*.62)
  c.save()
  c.translate(x,y);c.scale(D,1);c.rotate(angle);c.globalAlpha=alpha
  c.globalCompositeOperation='lighter'
  const L=power?135:ball?101:68
  const tail=gradient(-L-shift,0,-shift,0,cold+'00',hot+'85',white)
  line(-L-shift,0,-shift,0,tail,power?2.6:ball?1.7:1.22)
  if(power)glow(-shift*.35,0,61,10,cold+'7b')
  if(ball){
   glow(2,0,28,7,'#ffd89d');line(-11,0,3,0,'#fff6c1',2.8)
   c.restore();return
  }
  c.globalCompositeOperation='source-over'
  const steel=gradient(0,-6,0,7,'#6a6662','#f4ece1','#b4becd','#424754')
  if(axe||knife||kind==='stone'){
   c.rotate(age*(axe?.462:knife?.61:.194))
   if(axe){
    rect(-2.88,-31,5.7,63,'#401e16')
    rect(-1.94,-31,2.8,61,'#b96d39')
    for(let k=0;k<5;k++)line(-2.6,15+k*3,2.6,16+k*3,'#311a16',1.58)
    shape('#35333b',-8,-29,6,-26,19,-38,27,-24,20,-5,9,-17,-8,-17)
    shape('#c4c9cd',-7,-27,6,-24,18,-34,24,-24,19,-9,9,-19,-7,-19)
    line(20,-34,25,-24,white,2);line(25,-24,20,-7,white,2)
    rect(-3,-26,7,7,'#78462b');rect(-2,-26,1,7,'#cf984d')
   }else if(knife){
    rect(-24,-2.1,22,4.2,'#432d1b')
    rect(-9,-5,3,10,'#ae843d')
    shape(steel,-6,-3,27,0,-6,4)
    line(-6,-.32,23,0,white,1.21)
   }else{
    shape('#312d29',-7,-1,-3,-6,3,-6,8,-1,4,5,-2,6)
    shape('#a88f77',-6,-1,-3,-5,3,-5,7,-1,2,1)
    line(-3,-5,2,-4,'#e3cfb8',1.28)
   }
  }else{
    const tipL=spear?z.id===6?44:21:arrow?13:11
    const width=spear?4.8:arrow?2.7:3.42
    c.translate(-shift,0)
    const wood=z.id===10?'#b88c42':'#582f1f'
    rect(0,-width*.5,size-tipL+3,width,wood)
    rect(0,-width*.5+.31,size-tipL+2,width*.29,'#e1b578')
    const ferrule=size-tipL
    rect(ferrule-6,-width*.6,8,width*1.2,'#363335')
    for(let i=0;i<3;i++)rect(ferrule-i*2.2,-width*.6,.8,width*1.22,'#dfc28a')
    const headWidth=spear?6.11:arrow?3.3:4.1
    if(z.id===6){
      rect(ferrule,-1,tipL-5,3,steel);shape(steel,size-8,-4,size,0,size-8,4)
    }else{
      shape('#292935',ferrule-1,-headWidth-1,size+2,0,ferrule-1,headWidth+1)
      shape(steel,ferrule,-headWidth,size,0,ferrule,headWidth)
      line(ferrule,0,size-3,0,'#fff6dc',1.1)
    }
    if(!spear)for(let s of [-1,1]){
     shape(s>0?hot:cold,0,0,-3,5*s,10,4*s,19,0)
     line(2,1.1*s,10,3.5*s,white,.72)
    }
  }
  c.restore()
 }
 return {emit,advance,ground,foreground,flight,weaponTrace,wounds}
})()
function battleEvent(e){battleFX.emit(e)}
function advanceBattleFX(){battleFX.advance()}
function groundBattleFX(){battleFX.ground()}
function foregroundBattleFX(){battleFX.foreground()}
function flight(z){battleFX.flight(z)}
function bladeWake(r,p,H,preview){return battleFX.weaponTrace(r,p,H,preview)}
function woundChannels(p,preview){return battleFX.wounds(p,preview)}
