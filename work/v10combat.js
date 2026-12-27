let practice=false,shake=0,elapsed=0,flair=0,comboPulse=0,trainBlock=false,trainSlow=false
function start(reset=true){
  if(reset){wins=[0,0];round=1}
  players=[make(pick,practice?500:385,1),make(rival,practice?628:895,-1)]
  timer=60*60;elapsed=0;mode='intro';delay=practice?28:66;ai={};freeze=0;fx=[];pause=false;tap={};shake=flair=comboPulse=0
}
function message(p,text,time=42){p.message=text;p.announce=time}
function clearInput(){keys={};tap={};if(players.length){players[0].vx=0;players[0].buffer=0}}
function selectView(){mode='select';pause=false;practice=trainSlow=trainBlock=false;clearInput();players=[];fx=[];freeze=shake=flair=comboPulse=0}
function choose(index){const prior=pick;pick=(index+20)%20;if(pick===rival)rival=prior}
const accepted=new Set(['.','0',...Array.from({length:20},(_,i)=>String(i+1)),'pagedown','pageup','q','enter','escape','p','m','t','r','arrowleft','arrowright','arrowdown','arrowup',' ','a','s','d','e','f'])
function keyOf(e){return e.code==='Space'||e.key==='Spacebar'?' ':e.key.toLowerCase()}
onkeydown=e=>{
  if(e.altKey||e.ctrlKey||e.metaKey)return
  let k=keyOf(e)
  if(!accepted.has(k))return
  e.preventDefault()
  if(e.repeat||keys[k])return
  if(!audio&&window.AudioContext)try{audio=new AudioContext()}catch{}
  if(audio?.state==='suspended')audio.resume().catch(()=>{})
  keys[k]=true
  if(k==='m'){mute=!mute;if(!mute)sound(410);if(typeof saveOptions10==='function')saveOptions10();return}
  if(k==='escape'){selectView();return}
  if(k==='p'&&(mode==='fight'||mode==='intro')){pause=!pause;clearInput();return}
  if(pause&&practice&&mode==='fight'&&k==='.'){
    // One 60 Hz update. Leave the clock paused, expire the displayed pose
    // so the new grip, cloth and hit stop are presented even while frozen.
    t++;update();effects();motionTick()
    if(typeof forge!=='undefined'&&forge)forge.displayed=null
    acc=0;subframe=0;still10=''
    return
  }
  if(pause)return
  if(k==='r'&&practice&&mode==='fight'){
    const lastResult=players[0].lastResult
    start();mode='fight';delay=0
    players[0].lastResult=lastResult
    return
  }
  if(mode==='select'){
    if(/^\d+$/.test(k))choose((+k||10)-1)
    else if(k==='pageup'||k==='pagedown')choose(pick+10)
    else if(k==='arrowdown'||k==='arrowup')choose(pick+(k==='arrowdown'?5:-5))
    else if(k==='arrowleft'||k==='arrowright')choose(pick+(k==='arrowleft'?-1:1))
    else if(k==='q')do{rival=(rival+1)%20}while(rival===pick)
    else if(k==='enter'||k==='t'){practice=k==='t';start()}
    else return
    sound(318+pick*11);return
  }
  if(mode==='end'&&k==='enter'){start();return}
  if(mode==='fight'||mode==='intro'){
    // Keep the Menu Q action and legacy F. Alias the command, not the
    // pressed key, so releasing either physical key cannot free the other.
    if(k==='q')k='f'
    if('asdef'.includes(k)){
      const p=players[0]
      if(k==='e'&&(p.rangeCD||p.bolts.length||p.atk?.kind==='e'||p.queue.some(q=>q.key==='e'))){
        if(!p.announce)message(p,p.rangeCD?'REARMING':'SHOT ACTIVE',20)
        return
      }
      if(k==='f'&&(p.energy<100||p.atk?.kind==='f'||p.bolts.length||p.queue.some(q=>q.key==='f'))){message(p,p.energy<100?'BUILD METER WITH HITS':'SPECIAL ACTIVE',32);return}
      // Buffer a complete route when entered quickly. A stray press outside a
      // route should not start a new attack long after the player changes their mind.
      const prefix=(p.atk?.path||p.path||'')+p.queue.map(q=>q.key).join('')
      const valid=(!p.atk||!!p.atk.path)&&styles[p.id].combos.some(route=>route.keys.startsWith(prefix+k))
      if(p.queue.length<4)p.queue.push({key:k,left:valid?35+p.queue.length*14:12})
    }else if(k===' '||k.startsWith('arrow'))tap[k]=true
  }
}
onkeyup=e=>{keys[keyOf(e)]=false}
onblur=()=>{
  clearInput()
  if(mode==='fight'||mode==='intro'){
    // A deliberate P pause keeps a queued combo. An interrupted tab
    // discards unexecuted actions so resume never fires a stale strike.
    if(!pause)players[0].queue.length=0
    pause=true
  }
  if(typeof resetClock10==='function')resetClock10()
}

if(typeof document!=='undefined')document.addEventListener?.('visibilitychange',()=>{if(document.hidden)onblur()})
if(typeof window!=='undefined')window.addEventListener?.('pagehide',onblur)
function guideFor(p){
  const options=styles[p.id].combos
  const prefix=p.showRoute?p.path:p.window?p.path:p.atk?.path||''
  const combo=options.find(q=>q.keys.startsWith(prefix))||options[0]
  return {name:combo.name,keys:combo.keys,count:prefix.length}
}
function poseFor(p){
  const kit=styles[p.id]
  if(p.hp<=0&&(!practice||!p.stun))return 11
  if(p.block)return 2
  if(p.stun)return 7
  const a=p.atk
  if(a){
    if(a.kind==='e')return a.age<a.hit-3?14:a.age<=a.hit+3?a.def.pose:a.age<=a.hit+9?15:1
    const i=a.beats.findIndex(b=>a.age<=b+3)
    if(i<0){
      const rest=a.age-a.beats[a.beats.length-1]
      if(rest<9&&(a.finish||a.kind==='f'||a.kind==='d'))return 15
      return rest<(a.kind==='a'?7:12)?1:rest<15&&kit.trait==='brace'?2:0
    }
    const until=a.beats[i]-a.age
    if(until<=2){
      if(a.poses[i]===10&&!kit.ranged&&[0,3,5,7,9,10,13].includes(p.id))return until>0?10:15
      return a.poses[i]
    }
    if(a.kind==='f'&&i===0){
      if(kit.ranged)return until<8?14:p.id===17?10:p.id===2?8:2
      if(kit.trait==='leap')return p.y<0?3:8
      if(until<7)return 14
      if(kit.trait==='brace'&&until>6)return 8
      if(kit.trait==='wall'&&until>5)return 2
      return 9
    }
    if(a.kind==='f'&&kit.ranged)return p.id===2?6:14
    if(p.y<-1)return 3
    if(i&&a.age-a.beats[i-1]<7&&until>5)return 15

    if(a.kind==='d'||a.finish||i)return 14
    if(a.poses[i]===10||a.kind==='d'&&kit.trait==='brace')return 8
    if(a.chain>1&&until>3)return 9
    return kit.trait==='wall'?2:1
  }
  if(p.y<0||p.v<0)return 3
  if(p.dash)return p.dash>kit.dash-2?13:p.dash<=2?1:9
  if(p.move){
    const stage=Math.floor((p.stepClock%kit.stride)*4/kit.stride)
    return (p.move===p.dir?[1,12,13,0]:[0,13,12,1])[stage]
  }
  return 0
}
function resetRoute(p){p.route=p.window=p.showRoute=0;p.path=''}
function nextRoute(p,key){
  if(!key||!p.window||!p.path)return null
  return styles[p.id].combos.find(q=>q.keys.startsWith(p.path+key))||null
}
function attack(p,k,link){
  const kit=styles[p.id],isF=k==='f',isE=k==='e'
  if(isE&&(p.rangeCD||p.bolts.length))return
  if(isF&&(p.energy<100||p.bolts.length))return
  const def=isF?kit.special:isE?kit.distance:kit.normals[k]
  const path=link?p.path+k:kit.combos.some(q=>q.keys[0]===k)?k:''
  const chain=path.length||1,finish=link&&chain===link.keys.length?link:null
  const hit=isF?def.beats[0]:link?Math.min(def.hit,finish?8:6):def.hit
  const beats=isF?def.beats:[hit],poses=isF?def.poses:[finish?finish.pose:def.pose]
  const running=link?!!p.atk?.running||p.driveTime>0:p.driveTime>0||p.vx*p.dir>.58*kit.speed
  p.atk={kind:k,age:0,hit,beats,poses,chain,path,finish,connected:false,def,rangeCast:isE||kit.ranged&&(isF||k==='d'),
    range:isF?def.reach:def.range+(link?23:0),
    total:beats[beats.length-1]+def.recovery,damage:isF?0:finish?finish.damage:def.damage,
    struck:-1,origin:p.x,riposte:p.counterTime>0,advance:clamp(p.vx*p.dir/kit.speed,0,1),
    running,dashed:p.driveTime>0,answer:p.answerTime>0,withdrawing:p.withdrawTime>0||p.vx*p.dir<-.36*kit.speed}
  p.counterTime=p.answerTime=p.driveTime=p.withdrawTime=0
  p.streak=p.entry===k&&!link?p.streak+1:1
  p.entry=k
  if(!link){p.hits=p.comboDamage=p.showHits=0;p.announce=0}
  resetRoute(p);p.move=0;p.vx=0;p.block=false
  if(isF){
    p.energy=0;p.queue=[];flair=18;p.armor=['wall','brace'].includes(kit.trait)?1:0
    message(p,names[p.id],70);sound(145+((p.id*89+80)%266),.32)
  }else sound(99+hit*5+p.id*2,.062)
}
function step(p,o,held,press){
  const kit=styles[p.id]
  p.dir=o.initialX>=p.initialX?1:-1;p.move=0
  for(let name of ['cd','flash','announce','showHits','showRoute','parryCD','guardRest','buffer','rangeCD','counterTime','answerTime','driveTime','withdrawTime'])if(p[name]>0)p[name]--
  if(press[' ']||press.arrowup){p.mobility=press[' ']?'jump':'dash';p.buffer=6}
  if(p.guardLock){
    if(!--p.guardLock){p.guard=45;p.guardRest=18}
  }else if(!p.block&&!p.stun&&!p.guardRest)p.guard=Math.min(100,p.guard+.34+.005*kit.stats.agility)
  if(p.window>0&&!--p.window)resetRoute(p)
  if(!p.showRoute&&!p.window)p.path=''
  if(p.queue.length)p.queue=p.queue.filter(item=>--item.left>0)
  p.y=Math.min(0,p.y+p.v);p.v=p.y===0?0:p.v+.87
  if(p.retreat>0){p.retreat--;p.x-=p.dir*kit.speed*.93}
  if(p.stun){
    p.stun--;p.block=!p.guardLock&&p.guarded&&!!held.arrowdown
    p.guardAge=p.block?p.guardAge+1:0
    return
  }
  p.block=false;p.guarded=false
  const next=p.queue[0]?.key,link=nextRoute(p,next)
  if(p.atk){
    const a=p.atk
    a.age++
    // A buffered string needs an opening hit. On a miss, return control instead
    // of replaying the unconfirmed follow-up buttons in neutral.
    if(!a.connected&&!a.rangeCast&&a.age===a.beats.at(-1)+3)p.queue=[]
    // Only nearby projectiles can start a string. Even the slowest shot has
    // crossed the 300-unit linking limit by this frame.
    if(a.rangeCast&&a.path&&a.age===a.hit+8&&!p.window&&!p.showRoute)p.queue=[]
    if(a.kind==='f'&&!kit.ranged){
      const travel=a.age<=a.hit
      const phase=clamp(a.age/a.hit,0,1)
      const rate=travel?a.def.close*(.48+.7*sin(phase*Math.PI)):6
      if(kit.trait==='leap'&&a.age===4&&!p.y)p.v=-7
      if(a.age<=a.beats[a.beats.length-1]){
        const stop=kit.trait==='reach'?164:133
        const dx=clamp(abs(o.initialX-p.x)-stop,0,rate)
        p.x+=p.dir*dx
        if(dx>9&&a.age%2===0)p.ghosts.push({x:p.x,y:p.y,life:6,pose:9})
      }
      if(a.age>a.hit)p.armor=0
    }
    if(a.chain>1&&a.age<=a.hit){
      const burst=kit.trait==='flow'?17:14
      p.x+=p.dir*clamp(abs(o.initialX-p.x)-128,0,burst)
    }
    if(a.kind==='d'&&a.age<a.hit&&!kit.ranged)
      p.x+=p.dir*clamp(abs(o.initialX-p.x)-136,0,kit.approach)
    if(link&&a.connected&&a.age>=a.hit+3){
      p.queue.shift();attack(p,next,link);return
    }
    // Late recovery can flow into footwork on a clean normal. Whiffs, blocks
    // and specials remain punishable through the full recovery.
    if(a.age<a.total&&!(p.buffer&&a.connected&&!a.finish&&a.kind!=='f'&&a.age>=a.total-3&&!p.y&&!p.v&&(p.mobility==='jump'||!p.cd)))return
    p.atk=null;p.armor=0
  }
  const guard=(held.arrowdown||press.arrowdown)&&!p.y&&!p.v&&!p.guardLock
  if(p.dash&&guard&&p.dash<=3)p.dash=0
  if(p.dash){
    const f=(kit.dash-p.dash+.5)/kit.dash
    p.x+=p.dir*kit.dashSpeed*(.46+.84*sin(Math.PI*f))
    p.dash--;p.driveTime=13;p.vx=0;return
  }
  if(guard){
    p.vx=0;p.buffer=0;p.block=true;p.guardAge++;p.queue=[];resetRoute(p);return
  }
  p.guardAge=0
  if(p.buffer&&!p.y&&!p.v){
    if(p.mobility==='jump'){p.buffer=0;p.v=-kit.jump;sound(275,.09)}
    else if(!p.cd){p.buffer=0;p.dash=kit.dash;p.cd=kit.cooldown;p.vx=0;sound(165,.1);return}
  }
  const command=Number(!!(held.arrowright||press.arrowright))-Number(!!(held.arrowleft||press.arrowleft))
  const wanted=command*kit.speed*(command===-p.dir?kit.back:1)
  const gain=(p.y<0?.35:1)*kit.accel*(command?1:1.3)*(.77+kit.stats.agility*.003)
  p.vx+=clamp(wanted-p.vx,-gain,gain)
  p.move=abs(p.vx)>.1?Math.sign(p.vx):0
  p.x+=p.vx
  if(next){p.queue.shift();attack(p,next,link)}
}
function halt(p,stun){
  p.stun=stun;p.retreat=p.vx=0;p.atk=null;p.dash=0;p.move=0;p.armor=p.buffer=0;p.queue=[]
  p.showHits=p.streak=p.announce=p.counterTime=p.answerTime=p.driveTime=p.withdrawTime=0
  resetRoute(p)
}
// Authored strike planes, separate from the visual sweep. Height relative to
// the opponent determines coverage, so jumping can expose the lower body.
function hitProfile(p,o,a,beat,z){
  const s=styles[p.id],pose=a.poses[beat],spec=a.kind==='f'
  const kind=a.kind==='e'?s.distance.kind:a.rangeCast?p.id===2?'bullet':'arrow':s.prop
  let type=a.def.type||s.normals.d.type
  if(a.finish&&!a.rangeCast)type=s.normals.d.type
  if(spec&&!a.rangeCast&&(pose===4||pose===5))type='blunt'
  const high=pose===10&&(spec||a.finish)||a.kind==='d'&&[3,5,13].includes(p.id)
  const low=!high&&(a.kind==='s'&&[0,1,3,4,7,15,18,19].includes(p.id)||spec&&pose===9)
  const y=z?z.y:(high?299:low?447:a.kind==='a'?359:376)+p.y
  const zone=y-o.y<328?'head':y-o.y>420?'legs':'torso'
  return {kind,type,zone,y:clamp(y,o.y+272,o.y+550)}
}
// Damage is resolved at the contact tick. No random critical hits, shared
// cooldowns or hidden CPU bonuses. A covered hit wears down the current kit,
// while guarding routes pressure through the guard meter instead.
function strikeValue(p,o,a,beat,profile,far,guard,parry,armored){
  const s=styles[p.id],att=s.stats,def=styles[o.id].stats
  const {zone,type}=profile,cut=type==='cut',blunt=type==='blunt',shot=type==='shot'
  const base=a.kind==='f'?a.def.damage[beat]:a.damage
  const gap=abs(o.x-a.origin)
  const falloff=a.kind==='e'?.72+.28*smoothRange(110,290,gap)-.12*smoothRange(.72*a.range,a.range,gap):far&&a.kind!=='f'?(shot?.68:.76):1
  const form=shot?att.skill:blunt?.64*att.strength+.36*att.agility:
    cut?.58*att.strength+.42*att.skill:.27*att.strength+.73*att.skill
  // Accurate follow-up after a parry, tip contact with a pole weapon, and
  // a moving entry with a short weapon all reward different spacing.
  let factor=1.09+(form-80)*.007
  if(zone==='head')factor+=.095
  if(a.riposte&&beat===0){
    factor+=.165
    if(p.id===1&&a.kind==='d'||p.id===8&&a.kind==='s'||p.id===14&&a.kind==='a')factor+=.155
  }
  if(a.answer&&p.id===0&&a.kind==='a')factor+=.29
  if(a.dashed&&(p.id===7&&a.kind==='s'||(p.id===15||p.id===4)&&a.kind==='d'))factor+=.18
  if(a.withdrawing&&(p.id===12&&a.kind==='e'))factor+=.14
  if(p.id===10&&a.kind==='d'&&p.y<0&&p.v>0)factor+=.17
  if(p.id===19&&a.finish&&a.running)factor+=.19
  if(a.kind==='d'&&!a.rangeCast){
    const ratio=abs(o.x-p.x)/a.range
    if(s.trait==='reach'||p.id===0||p.id===16)factor+=.19*smoothRange(.66,.91,ratio)-.055
    if([3,5,10,13].includes(p.id))factor+=.095*smoothRange(.62,.82,ratio)
  }
  if(!a.rangeCast)factor+=a.advance*(s.trait==='rush'||s.trait==='flow'?.13:.045)
  if(a.chain>1&&p.id!==11&&(s.trait==='flow'||s.trait==='rush'))factor+=.05
  // Keep the taiaha's rhythm bonus visible even on a low-base-damage link.
  const rhythm=p.id===11&&a.chain>1?1:0
  const raw=Math.max(1,Math.round(base*factor*falloff)+rhythm)
  const coverage=def[zone]*.01
  let stop=cut?.465:blunt?.255:shot?.159:.358
  if(o.id===2&&zone==='torso'&&shot)stop=.54
  if(o.id===2&&!shot)stop*=.69
  if([3,5,8].includes(o.id))stop+=cut?.064:blunt?-.067:-.036
  if([10,12,15].includes(o.id)&&blunt)stop+=.08
  if(p.id===6&&a.kind==='e')stop*=.55

  // Skilled placement matters more to edged and pointed weapons than to a bash.
  const aim=(att.skill-80)*(blunt?.0007:.0022)
  const integrity=o.armorHP*.01
  const absorbed=clamp(stop-aim,.08,.54)*def.armor*.01*coverage*integrity
  const prevented=guard?0:Math.round(raw*absorbed)
  const chip=styles[o.id].trait==='wall'||parry?0:Math.min(Math.max(0,o.hp-1),Math.ceil(raw*.1))
  const damage=guard?chip:Math.max(1,Math.round((raw-prevented)*(armored?.4:1)))
  const stress=blunt?1.64:shot?1.51:cut?1.17:1.01
  const wear=guard?0:Math.min(o.armorHP,Math.round((base*stress+1)*coverage*(1.19-def.armor*.0036)))
  return {raw,damage,prevented,wear,type,zone,material:def.material,broken:wear>0&&wear===o.armorHP}
}
function smoothRange(min,max,x){
  const k=clamp((x-min)/(max-min),0,1)
  return k*k*(3-2*k)
}
function impact(p,o,a,beat,z){
  const special=a.kind==='f',end=!!a.finish||special&&beat===a.beats.length-1
  const guard=o.block,parry=guard&&canParry(o)
  const armored=!!o.armor&&!guard
  const far=a.rangeCast&&abs(o.x-a.origin)>300
  const profile=hitProfile(p,o,a,beat,z)
  const report=strikeValue(p,o,a,beat,profile,far,guard,parry,armored)
  const {raw,damage:dmg,wear}=report
  o.lastImpact=report
  o.armorHP-=wear
  const colour=guard?aqua:special?colors[p.id]:end?'#fff2a5':gold
  const contact=o.x-p.dir*17
  const contactY=profile.y
  a.connected=!guard&&!armored
  if(a.connected){
    p.hits++;p.comboDamage+=dmg;p.showHits=practice?84:54
    if(a.path&&p.atk===a&&!far){
      p.path=a.path;p.route=a.path.length
      if(a.finish){
        p.showRoute=52;p.window=0
        if(p===players[0]){comboPulse=52;if(!practice)o.learned=a.path[0]}
        message(p,a.finish.name,64)
      }else p.window=24
    }
    if(special)message(p,names[p.id],52)
    if(practice&&p===players[0]){
      const label=special?names[p.id]:a.kind==='e'?a.def.name.toUpperCase():a.finish?.name||styles[p.id].moves['asd'.indexOf(a.kind)].toUpperCase()
      p.lastResult={...report,label,hits:p.hits,damage:p.comboDamage}
    }
    halt(o,end?17:special?Math.max(13,a.beats[beat+1]-a.beats[beat]):far?10:a.def.stun)
    o.guarded=false;o.flash=6
    if(report.broken)message(o,'ARMOR BROKEN',37)
    const push=end?(special?a.def.knock:a.finish.push):special?7:a.def.push
    o.x+=p.dir*(far&&!special?Math.round(push*.48):push)
    if(end)o.v=-(special?a.def.lift:a.finish.lift)
    if(end&&special&&styles[p.id].trait==='exit'){p.retreat=12;p.withdrawTime=a.def.recovery+21}
  }else{
    p.hits=p.showHits=0;resetRoute(p)
    if(p.atk===a)p.queue=[]
    if(armored){o.armor=0;message(o,'ARMORED',23)}
    else{
      o.guarded=true;o.stun=parry?2:a.kind==='a'?5:7;o.x+=p.dir*(far?2:7)
      o.answerTime=23
      message(o,parry?'PARRY':'GUARD',22)
      if(parry){
        // Reflect the timing advantage without freezing a distant shooter.
        o.parryCD=70;o.guard=Math.min(100,o.guard+15);o.counterTime=20
        if(!far){halt(p,20);p.guarded=false}
        o.read=0
        if(o===players[1]&&!practice)o.counter=1
      }else{
        const load=special?raw*1.8:a.kind==='e'?p.id===6?62:raw*2.7:a.kind==='d'?(p.id===3?42:34):a.kind==='s'?23:15
        const force=.56+styles[p.id].stats.strength*.0055
        o.guard=Math.max(0,o.guard-Math.round(load*force*(far?(a.kind==='e'?.74:.44):1)/styles[o.id].endurance))
        o.guardRest=26
        if(!o.guard){
          halt(o,26);o.guardLock=26;o.guarded=o.block=false;o.guardAge=0
          message(o,'GUARD BREAK',35)
        }
      }
    }
  }
  o.hp=Math.max(0,o.hp-dmg)
  if(!special)p.energy=Math.min(100,p.energy+(guard?2:far?8:[0,14,13,12,11][a.chain])+(a.connected&&a.finish?a.finish.bonus:0))
  o.energy=Math.min(100,o.energy+Math.ceil(dmg*.83)+(parry?12:0))
  if(practice&&o===players[1])o.regen=80
  shake=Math.max(shake,guard?1:end?6:special?4:2)
  freeze=Math.max(freeze,guard?1:end?5:special||a.kind==='a'?2:3)
  if(typeof battleEvent==='function'){
    battleEvent({event:'impact',p,o,a,beat,x:contact,y:contactY,dir:p.dir,kind:profile.kind,...report,
      z,guard,parry,armored,special,end,ko:!o.hp&&!practice})
    return
  }
  sound(guard?370:end?80:150+beat*24, end?.3:.13)
  for(let i=0;i<(end?30:guard?10:15);i++){
    const angle=Math.random()*6.28,speed=(end?14:9)*(.35+.65*Math.random())
    fx.push({x:contact,y:contactY,v:cos(angle)*speed,w:sin(angle)*speed-2,n:end?20:14,col:i%3?colour:white})
  }
}
function canParry(f){return styles[f.id].trait==='parry'&&f.guardAge<=(f.id===1?6:4)&&!f.parryCD}
function bounds(p,o){
  p.x=clamp(p.x,89,1085);o.x=clamp(o.x,195,1191)
  if(o.x-p.x<106){p.x=clamp((p.x+o.x)/2-53,89,1085);o.x=p.x+106}
}
function plan(p,sequence){
  p.queue=[...sequence].map((key,i)=>({key,left:27+23*i}))
}
function boltHeight(z,distance){
  if(!z.arc)return z.y0
  const u=clamp((distance-72)/(z.action.range-72),0,1)
  return z.y0+u*((z.kind==='bullet'?11:49)+z.arc*(u-.56))
}
function intersectsBolt(z,y,offset){
  // The same rising knee as in the jumping pose protects the leading leg.
  // Even a heavy fighter can clear a sidearm by timing the apex correctly.
  const tuck=63*smoothRange(10,93,-offset)
  return z.arc?y-offset>=267&&y-offset<=488-tuck:abs(y-393-offset)<104
}
function jumpClears(z,target){
  // Simulate from the visible shot's current position. Include acceleration,
  // the take-off tick and the width of the target, not just its center.
  const s=styles[target.id]
  let v=-s.jump,y=0,x=target.x,vx=target.vx
  for(let n=1;n<=z.life;n++){
    if(n>1){y=Math.min(0,y+v);v+=.87}
    const gain=s.accel*(y<0?.35:1)*(.77+s.stats.agility*.003)
    vx+=clamp(-s.speed-vx,-gain,gain);x+=vx
    const dist=Math.min(z.distance+n*z.speed,z.action.range)
    const dx=x-(z.x+z.dir*(dist-z.distance))
    if(abs(dx)<42&&intersectsBolt(z,boltHeight(z,dist),y))return false
    if(dx< -42||dist>=z.action.range)break
  }
  return true
}
function computer(o,p){
  const kit=styles[o.id],cpu=kit.cpu,gap=o.x-p.x
  let pressed={}
  if(elapsed%cpu.delay===0&&!o.read){
    ai={}
    const roll=Math.random(),idle=!o.atk&&!o.stun&&!o.queue.length&&!o.dash
    const limit=kit.ranged?990:kit.special.reach+kit.special.close*kit.special.beats[0]*.8
    if(idle&&o.energy===100&&!o.bolts.length&&elapsed>=110&&gap<=limit&&roll<cpu.rush*.81)plan(o,'f')
    else if(idle&&!o.rangeCD&&!o.bolts.length&&gap>Math.max(282,kit.normals.s.range+105)&&gap<kit.distance.range&&
        roll<(kit.ranged?.35:kit.trait==='rush'?.27:kit.trait==='reach'?.39:.45))plan(o,'e')
    else if(idle&&kit.ranged&&gap>205&&o.entry==='d'&&o.streak>=2&&roll<.71){
      // Vary the rhythm after a volley. A ranged opponent can be approached
      // between bursts, and will occasionally press in to use a close route.
      if(roll<.18&&o.guard>24)ai.arrowdown=true
      else if(roll<.34&&o.x<1120)ai.arrowright=true
      else {ai.arrowleft=true;if(gap>290)pressed.arrowup=true}
    }
    else if(kit.ranged&&gap>220&&idle&&!o.bolts.length&&roll<.54)plan(o,'d')
    else if(gap>cpu.space){
      ai.arrowleft=true
      if(idle&&gap>278&&roll<cpu.rush*.52)pressed.arrowup=true
    }else if(idle){
      if(roll<cpu.guard&&o.guard>24)ai.arrowdown=true
      else if(roll<cpu.attack){
        const route=kit.combos[Math.random()<.55?0:1]
        const first=gap>kit.normals[route.keys[0]].range?'d':route.keys[0]
        plan(o,first===route.keys[0]&&Math.random()<.38?route.keys:first)
      }else ai.arrowright=true
    }
  }
  if(!o.atk&&!o.stun&&!o.dash&&!o.read&&!o.queue.length&&o.guard>20){
    const a=p.atk
    // Recognize visible windups only, respecting the same defensive rules as the player.
    if(a?.age===8&&gap<230&&a.chain===1&&a.kind!=='f'){
      if(a.kind===o.learned||p.streak>=3){
        if(Math.random()<.51)o.read=13
      }else if(o.learned)o.learned=''
    }
    if(a?.kind==='f'&&a.age===9&&elapsed>105&&gap<346&&Math.random()<cpu.guard+.07)o.read=17
    const incoming=p.bolts.find(z=>z.age===4&&abs(z.x-o.x)<Math.min(z.speed*27,800))
    if(incoming){
      const roll=Math.random()
      const flight=abs(incoming.x-o.x)/incoming.speed
      if(roll<.30&&flight>10&&!o.y&&jumpClears(incoming,o)){pressed[' ']=true;ai={arrowleft:true}}
      else if(roll<.72)o.read=3+Math.ceil(flight)
    }
  }
  if(o.read>0){o.read--;step(o,p,{arrowdown:true},{})}
  else if(o.counter&&!o.stun){
    o.counter=0
    plan(o,gap<=145?kit.combos[0].keys:'d')
    step(o,p,{},{})
  }else step(o,p,ai,pressed)
}
function collectHits(p,o,hits){
  const a=p.atk
  if(a){
    const cue=a.beats.indexOf(a.age+3)
    if(cue>=0&&typeof battleEvent==='function'){
      const profile=hitProfile(p,o,a,cue)
      battleEvent({event:'swing',p,o,a,beat:cue,x:p.x+p.dir*65,dir:p.dir,
        ...profile,special:a.kind==='f',end:!!a.finish||a.kind==='f'&&cue===a.beats.length-1})
    }
    // A short active phase catches a foe walking into the follow-through.
    // Mark each beat at contact, so it cannot hit twice during hit stop.
    let index=a.beats.indexOf(a.age)
    if(index<0&&!a.rangeCast)index=a.beats.findIndex(h=>a.age>h&&a.age<=h+(a.kind==='a'?1:2))
    if(index>=0){
      if(a.rangeCast){
        const secondary=a.kind==='e'
        const speed=secondary?a.def.speed:p.id===2?39:p.id===4?29:33
        if(secondary)p.rangeCD=a.def.cooldown
        const {kind,type,zone}=hitProfile(p,o,a,index)
        // Fixed launch position and velocity, independent of future movement.
        // Projectile travel does not home in on retreats or follow a jumping rival.
        const y0=(secondary?(kind==='bullet'?354:kind==='arrow'?344:323):393)+p.y
        const z={x:p.x+p.dir*72,y:y0,dir:p.dir,speed,life:46,action:a,index,id:p.id,kind,age:0,
          angle:p.dir===1?0:Math.PI,def:a.def,y0,arc:secondary?a.def.arc:0,distance:72}
        p.bolts.push(z)
        if(typeof battleEvent==='function')battleEvent({event:'release',p,o,a,beat:index,x:z.x,y:z.y,dir:p.dir,
          kind,type,zone,z,special:a.kind==='f',end:!!a.finish||a.kind==='f'&&index===a.beats.length-1})
      }else if(index>a.struck&&abs(o.x-p.x)<=a.range&&abs(p.y-o.y)<102){
        a.struck=index;hits.push([p,o,a,index])
      }
    }
  }
  p.bolts=p.bolts.filter(z=>{
    z.age++;z.life--
    const stepX=Math.min(z.speed,z.action.range-z.distance)
    z.x+=z.dir*stepX;z.distance+=stepX
    if(z.arc){
      const prior=z.y
      z.y=boltHeight(z,z.distance)
      z.angle=Math.atan2(z.y-prior,z.dir*stepX)
    }
    if(abs(o.x-z.x)<42&&intersectsBolt(z,z.y,o.y)){
      hits.push([p,o,z.action,z.index,z]);return false
    }
    return z.life&&z.distance<z.action.range&&z.x>=0&&z.x<=1280
  })
}
function update(){
  if(mode==='intro'){if(!--delay){mode='fight';sound(470)}return}
  if(mode==='result'){if(!--delay){if(wins.includes(2))mode='end';else{round++;start(false)}}return}
  if(mode!=='fight')return
  if(freeze){freeze--;return}
  if(flair)flair--
  if(comboPulse)comboPulse--
  const [p,o]=players
  // Both players advance against the same snapshot, including on simultaneous lunges.
  p.initialX=p.x;o.initialX=o.x
  step(p,o,keys,tap)
  if(practice){
    step(o,p,trainBlock?{arrowdown:true}:{},{})
    if(p.atk?.kind!=='f'&&!p.bolts.length)p.energy=100
    if(o.regen&&!--o.regen){o.hp=o.armorHP=100;o.lastImpact=null;o.x=Math.min(1191,p.x+128);o.y=o.v=0}
    if(!o.regen&&!trainBlock&&o.x-p.x>146&&(!styles[p.id].ranged||o.x-p.x<175)){o.x-=Math.min(3.5,o.x-p.x-128);o.move=-1}
  }else computer(o,p)
  bounds(p,o)
  // Use the travel allowed by stage and body collision, not the intended velocity.
  // The stride stops naturally when pushing into a corner, without altering physics.
  for(const f of players)if(f.move&&!f.y&&!f.v){
    const travel=(f.x-f.initialX)*f.move
    if(travel<.05)f.move=0
    else f.stepClock+=travel/styles[f.id].speed
  }
  const hits=[]
  collectHits(p,o,hits);collectHits(o,p,hits)
  for(const hit of hits)impact(...hit)
  bounds(p,o);elapsed++
  if(!practice&&(!(--timer)||!p.hp||!o.hp)){
    mode='result';delay=105;let i=p.hp>o.hp?0:1
    notice=p.hp===o.hp?'DRAW':i?'CPU WINS':'YOU WIN'
    if(p.hp!==o.hp)wins[i]++
    for(const f of players){f.bolts=[];f.block=false;f.atk=null;f.move=f.stun=f.dash=f.y=f.v=0}
    sound(225,.6);shake=0
  }
}
function effects(){
  for(let z of fx){z.x+=z.v;z.y+=z.w;z.v*=.94;z.w=z.w*.94+.55;z.n--}
  fx=fx.filter(z=>z.n>0)
  for(const p of players)p.ghosts=p.ghosts.filter(g=>--g.life>0)
  shake*=.78
}
