// Idle weight, guard width, chest angle, grip and blade bearing per fighter.
// The animation target is computed from the actual combat beat, including hit stop.
const stances=[
 [.34,.86,.76,.065, .016,1.16, 1.07], [.32,.835,1.06,.103,.31,1.025, .84],
 [.32,.84,.91,.135,.265,1.17,.91], [.36,.827,.79,.157,.03,1.085,.57],
 [.368,.839,.844,.137,.082,1.098,.61], [.344,.858,1.01,.081,.33,1.07,.63],
 [.276,.872,.75,.108,.04,1.08,.37], [.382,.809,.71,.21,-.08,1.27,1.22],
 [.348,.843,.87,.14,.075,1.055,.54], [.322,.881,.78,.052,.117,1.19,1.12],
 [.371,.803,1.17,.201,.13,1.12,-.18], [.383,.815,.94,.133,.064,1.08,1.13],
 [.311,.861,1.08,.12,.22,1.178,.56], [.38,.806,1.16,.118,.29,1.185,.13],
 [.295,.873,.97,.113,.16,1.07,.51], [.318,.848,1.125,.185,.177,1.09,.95],
 [.366,.842,1.34,.049,.454,1.16,1.37], [.352,.852,.756,.129,.026,1.214,1.17],
 [.354,.848,.894,.105,.048,1.03,1.016], [.35,.811,1.19,.182,.208,1.159,.61]
]
const mix5=(a,b,t)=>a+(b-a)*t
function smooth5(a,b,x){let z=clamp((x-a)/(b-a),0,1);return z*z*(3-2*z)}
// Distance per full advance, toe clearance, rear turnout, lateral base,
// resting pressure towards the lead foot, lunge, guard angle, contact height.
// Distances are in actor metres. The last two columns control point work.
const footwork10=[
 [.516,.053,.65,.137, .022,.087,.864,1.226], // spear above the aspis
 [.474,.033,.24,.123, .004,.127,.645,1.298], // sliding sword step
 [.521,.046,.28,.154, .034,.042,.94,1.23], // compact knife guard
 [.561,.081,.71,.159, .031,.116,.313,1.246],
 [.596,.068,.69,.145,.018,.138,.393,1.287],
 [.487,.055,.68,.155, .008,.112,.461,1.268],
 [.432,.042,.49,.131, .025,.078,.717,1.084], // short thrust behind scutum
 [.659,.099,.42,.145, .036,.154,.942,1.102],
 [.551,.073,.81,.147,-.008,.117,.393,1.304],
 [.496,.051,.61,.132, .008,.101,.911,1.257],
 [.622,.091,.68,.174, .038,.132,.197,1.303],
 [.597,.087,.74,.166, .016,.132,.799,1.136],
 [.581,.064,.62,.135,-.015,.139,.582,1.262],
 [.535,.069,.89,.17,  .009,.125,.366,1.208],
 [.508,.049,.39,.125, .007,.094,.541,1.215],
 [.569,.069,.55,.132, .019,.116,.679,1.103],
 [.616,.054,1.16,.101,-.039,.213,1.241,1.314], // fencing advance and lunge
 [.544,.066,.61,.14,.021,.127,.907,1.208],
 [.546,.048,.58,.141, .009,.129,.711,1.177],
 [.643,.083,.47,.161, .034,.146,.487,1.182]
]
function poseRawRig(H,r,p,foe){
 const V=H.T.Vector3,Q=H.T.Quaternion,xyz=(x,y,z)=>new V(x,y,z)
 const {id,waist,chest,head,cape,limbs,weapon,shield,hasShield,material}=r
 const [stance,H0,yaw,tilt,hx,hy,bearing]=stances[id]
 const [baseCycle,clearance,turnout,width,pressure,lunge,bind,contact]=footwork10[id]
 const profile=r.visibleRig?gaitStyles10[id]:null,cycle=baseCycle*(profile?.cycle||1)
 const kit=styles[id],a=p.atk,front=xyz(1,0,0),down=xyz(0,-1,0),up=xyz(0,1,0)
 // The same hand/socket rig receives the secondary weapon, and its own
 // contact hull replaces the primary blade's until it has left the hand.
 const rifle=id===2&&a?.kind==='e',aimWeapon=kit.ranged||rifle
 const cast=!rifle&&a?.kind==='e'&&r.auxGear?throwStyle8[id]:null
 const sidearm=cast&&r.auxGear.kind==='bullet',under=cast&&id===11
 const flying=cast&&!sidearm&&a.age>=a.hit
 const gear=cast||rifle?r.auxGear:r.gear
 r.throwing=!!cast||rifle
 if(r.throwMesh){
   r.throwMesh.visible=r.throwing&&!flying
   for(const part of r.primary)part.visible=!r.throwing
   r.throwHull=r.throwMesh.visible?gear.hull:r.emptyHull??(r.emptyHull=[])
 }
 const identity=p.actorRef||p,next=r.lastActor!==identity
 if(next){r.lastActor=identity;r.m={};r.lastX=p.shown??p.x;r.phase=.275;r.lastTick=-1}
 const m=r.m
 const renderTime=t+(p.phaseOffset||0)
 const dt=r.lastTick===renderTime?0:next?1:clamp(renderTime-r.lastTick,0,6)
 r.lastTick=renderTime
 function damp(k,goal,rate=.3){
  if(m[k]===undefined)m[k]=goal
  // Keep the source pose tracks for the offline baker. The interactive
  // rig integrates trunk and guard velocity between display frames.
  if(r.visibleRig&&/^(offset|lean|twist|hipTurn|height|side|roll|nod|focus|plateLift|plateTurn|plateRoll)$/.test(k)){
   const omega=-2.08*Math.log(1-rate),decay=Math.exp(-dt*omega)
   const key='velocity_'+k,v=m[key]||0,delta=m[k]-goal,c=v+omega*delta
   m[key]=(v-omega*c*dt)*decay
   return m[k]=goal+(delta+c*dt)*decay
  }
  return m[k]=mix5(m[k],goal,1-Math.pow(1-rate,dt))
 }
 const run=damp('step',p.move&&!a&&!p.stun&&p.y===0?1:0,.26)
 const dash=damp('dash',p.dash?1:0,.4),jump=damp('air',clamp((-p.y+Math.max(0,-p.v)*3)/65,0,1),.42)
 const guard=damp('guard',p.block?1:0,.42)
 const hurt=damp('hurt',p.stun&&!p.guarded?clamp(p.stun/8,.15,1):0,.46)
 const rest=p.hp<=0&&!practice
 const dead=damp('dead',rest?1:0,rest?.13:.25)
 const land=damp('land',p.landing?1:0,.44)
 // Drive locomotion by displacement, including interpolated subframes.
 // Jump velocity, hit recoil and a change of actor never wind up a stride.
 const dx=clamp(((p.shown??p.x)-r.lastX)*p.dir/(197*kit.stature),-.116*dt,.116*dt)
 const pitchLength=mix5(cycle,.762,dash)
 const moving=(p.move||p.dash)&&!a&&!p.stun&&p.y===0
 if(dt){
  if(moving)r.phase+=dx/pitchLength
  r.lastX=p.shown??p.x
  if(!moving&&run<.015&&dash<.015)r.phase=.275
 }
 const phase=r.phase*2*Math.PI,travel=Math.max(run,dash)
 const clock=(p.stepClock||0)*.005+renderTime*(.045+(id%5)*.002)+id
 const breathing=sin(clock)*(.009+.0011*(id%5))
 let wind=0,strike=0,finish=0,beat=0,delta=100,active=0,windRatio=0
 if(a){
  while(beat+1<a.beats.length&&a.age>a.beats[beat]+Math.min(5,(a.beats[beat+1]-a.beats[beat])*.45))beat++
  const h=a.beats[beat],span=beat?h-a.beats[beat-1]:h
  delta=a.age-h
  const start=beat?-.57*span:-span
  active=smooth5(start-1,Math.min(start+4,-2),delta)*(1-smooth5(3,Math.min(15,a.total-h),delta))
  const cutoff=clamp(span*.55,3.9,8)
  windRatio=smooth5(-cutoff,0,delta)
  wind=active*(1-windRatio)
  strike=windRatio*(1-smooth5(1,Math.min(13,a.total-h),delta))
  finish=smooth5(0,4,delta)*(1-smooth5(4,Math.max(7,Math.min(16,a.total-h)),delta))
 }
 const special=a?.kind==='f',kind=a?.kind||'-',pow=special||!!a?.finish
 const fencing=id===16&&!a?.rangeCast
 const kicking=kind==='s'&&['Kick','Knee','Boot'].includes(kit.moves[1])&&!pow
 const bash=hasShield&&((kind==='a'&&kit.moves[0]!=='Feint'||kind==='s'&&kit.moves[1]==='Bash')&&!a.finish||special&&a.poses[beat]===4)
 const punch=kind==='s'&&kit.moves[1]==='Punch'&&!a.finish
 const check=kind==='a'&&!a.finish&&!bash
 const ranged=a?.rangeCast,thrust=kit.fx==='line'||(id===11&&beat%2===0)||(id===18&&beat===1)
 const rise=(kit.fx==='rise'&&beat%2===0)||(beat%2&&kit.fx!=='fall'&&kit.fx!=='rise')
 const sweep=kit.fx==='sweep'||(beat%2===1&&kit.fx==='fall')||(id===18&&beat===0)||(id===8&&special&&beat===0)
 const doingWeapon=!!a&&!kicking&&!bash&&!check&&!ranged&&!punch
 const attackLean=strike*(kicking?-.19:cast&&!sidearm?.25:ranged?.045:.225)-wind*.11+finish*.09
 const twoSword=gear.grip&&gear.grip[1]<0,pole=gear.grip&&gear.grip[1]>.3
 const twist=strike*(kicking?-.18:check||bash?-.25:cast?sidearm?.34:.642:ranged?-.22:pole?.3:twoSword?.48:.67)-wind*(twoSword?.085:.21)
 const reach=strike*(kicking?.087:cast?cast[3]:ranged?.02:check||bash?.215:.156)-wind*.066
 // Initiate movement at the pelvis. The belt reverses before the weapon,
 // passes under the rib cage, then settles during the contact follow-through.
 const effort=doingWeapon||bash||check||punch||cast&&!sidearm
 const load=effort?smooth5(-8,-3,delta)*(1-smooth5(-3,1,delta)):0
 const driveHip=effort?smooth5(-5,-.5,delta)*(1-smooth5(1,10,delta)):0
 const advance=(doingWeapon||bash?1:cast&&!sidearm?.55:check||punch?.44:0)*(pow?1.08:1)
 const planted=advance*smooth5(-6,-1,delta)*(1-smooth5(3,12,delta))
 const transfer=1-jump
 // Sample the performance in arena space. Shoulder, hip and head angles are
 // deltas from the performer at wind-up, in the fighter's own stance frame.
 const cap=capturePose(r,p,beat,kind,kicking,bash,punch,check,ranged,thrust,rise,sweep,travel,guard,jump,hurt,dead,clock)
 const cv=cap?.v,act=cap?.action,wt=cap?.weight||0
 const stepAct=act==='step',blade=act==='blade',drive=act==='drive',fist=act==='fist',kickAct=act==='kick'
 const air=act==='air',light=act==='aim'||act==='rest'||act==='block'
 // Deep folds from a bare-armed cut need less travel behind a scutum or
 // inside a high lamellar guard. Keep full stride trajectories.
 const reachScale=stepAct?1:id===6||id===15?.59:blade||drive||fist?(id===14?.55:id===18?.59:1):1
 const blend=wt*reachScale*(act==='aim'?.81:light?.57:1)
 let shiftTarget=reach,tiltTarget=attackLean,yawTarget=twist+.117*run*sin(phase)
 let hipTurn=run*.12*cos(phase),slide=.019*sin(phase)*travel,roll=0,nod=0,tiltSide=0
 let hipY=H0+breathing-.087*guard-.071*dash-.081*land-.046*hurt-.038*strike+.023*wind
 hipY+=travel*(-.033+.011*cos(phase*2))-.021*jump
 if(cap){
  const direction=fist&&!gear.grip&&!aimWeapon?-1:1
  const pulse=(x,n)=>clamp(x,-n,n)
  const yawCurve=pulse(cv[3]*direction*(stepAct?.92:.46),kickAct?.34:fist?.43:.79)
  const bodyCurve=pulse(cv[5]*(air?.21:blade?.67:.82),air?.17:.33)
  const add=stepAct?1:kickAct?.64:blade?.53:drive?.58:.51
  tiltTarget=mix5(tiltTarget,bodyCurve,blend*add)
  yawTarget=mix5(yawTarget,yawCurve,blend*(stepAct?.91:blade?.49:.56))
  hipTurn=mix5(hipTurn,pulse(cv[4]*direction*(stepAct?-.84:.34),.31),blend*.8)
  slide=mix5(slide,pulse(cv[2]*direction*.69,.049),blend)
  shiftTarget+=blend*pulse(cv[0]*(air?.21:kickAct?.51:.49),.048)
  hipY+=blend*pulse(cv[1]*(air?.05:kickAct?.19:.65),.044)
  if(stepAct)hipY-=blend*.019*sin(phase*2)
  roll=blend*pulse(cv[7]*direction*.49+cv[6]*direction*.14,.17)
  nod=blend*pulse(cv[8]*.61,.15)
  tiltSide=blend*pulse(cv[9]*direction*.52,.16)
 }
 // Alternating lateral pressure keeps the pelvis over the planted leg.
 const pressureWave=cos(phase-.55*Math.PI)*travel*transfer
 slide=slide*.59+pressureWave*.028+(.017*load-.024*driveHip)*transfer
 hipTurn+=((bash||check||punch?-.081:.115)*driveHip-.067*load)*transfer
 hipY+=transfer*(-.024*load-.011*driveHip-.013*abs(pressureWave))
 shiftTarget+=pressure*(1-hurt)+transfer*(.031*driveHip-.019*load)
 if(fencing&&doingWeapon){
   shiftTarget+=(kind==='s'?.055:.092)*planted
   hipY-=.051*planted
 }
 if(profile){
  const free=damp('poise',a||hurt>.2||rest?0:1,.43)
  const style=patterns10[id],f=free*(1-.52*travel)*(1-jump)
  const t=(renderTime/(60*style.period)+id*.173)%1
  const lift=smooth5(.035,.17,t)*(1-smooth5(.27,.415,t)),dip=smooth5(.505,.68,t)*(1-smooth5(.73,.93,t))
  yawTarget+=.014*f*(style.turn+style.salute*lift)
  tiltTarget+=.014*f*style.lean
  hipY-=.0006*profile.land*f*dip
  shiftTarget+=.001*f*(style.lean*2+style.salute*lift)
  if(a){
   const slot=kind==='e'?3:kind==='d'||pow?2:kind==='s'?1:0
   const [reach,rise,torque]=style.actions[slot]
   const carry=strike-.58*wind+.45*finish
   shiftTarget+=.001*reach*carry
   hipY+=.001*(rise*carry-9*wind)
   yawTarget+=.012*torque*(.78*wind-.74*strike-finish)
   slide+=.0006*torque*carry
  }
  const stepWave=sin(phase)*travel*free
  const airTurn=profile.twist*jump
  tiltTarget+=.01745*profile.lean*free+.0024*profile.land*land
  yawTarget+=.01745*(profile.yaw*free+airTurn+.39*profile.swing*stepWave)
  hipY+=.0008*profile.bob*travel*cos(phase*2)-.001*(profile.sink*free+profile.land*land)
  slide+=.001*profile.sway*stepWave+.0008*airTurn
  shiftTarget+=.0028*profile.lean*free-.00026*profile.knee*jump
 }
 // Decelerate at cancels. Every child joint inherits these root angles,
 // so an instantaneous reversal here compounds at the hands and blade.
 function easeRoot(key,value,rate,limit){
  const start=m[key]??value,target=damp(key,value,rate)
  return m[key]=start+clamp(target-start,-limit*dt,limit*dt)
 }
 const shift=easeRoot('offset',shiftTarget,.56,.064)
 const lead=easeRoot('lean',tilt+tiltTarget+guard*.115+.218*dash-.42*hurt+.055*run,.57,.112)
 const twistNow=easeRoot('twist',clamp(yaw+yawTarget-.116*guard,.346,1.822),.53,.183)
 const offset=shift+.051*dash+.025*run-.079*hurt-.025*guard+.008*sin(clock*.59)
 hipY=damp('height',mix5(hipY,.408,dead),.61)
 const hip=xyz(offset-.19*dead,hipY,cap?damp('side',slide,.59):slide)
 // Local +Z is forward on character parts. Chest, head and pelvis twist separately.
 waist.position.copy(hip)
 waist.rotation.set(0,.83+.18*(twistNow-.9)+(cap?damp('hipTurn',hipTurn,.53):hipTurn),-.23*lead+.48*dead,'ZXY')
 chest.position.copy(hip)
 chest.rotation.set(.046*sin(clock)*.2+damp('roll',roll,.56),twistNow,-lead-.65*dead,'ZXY')
 const fromTorso=(x,y,z)=>xyz(x,y,z).applyQuaternion(chest.quaternion).add(hip)
 head.position.copy(fromTorso(0,.725,.027))
 const eyeLine=foe?clamp(Math.atan2((foe.y||0)-p.y,Math.max(185,abs(foe.x-p.x))),-.29,.31):0
 const look=damp('look',eyeLine*(1-dead)*(1-hurt),.205)
 head.rotation.set(.045+guard*.126-hurt*.26+.62*dead+sin(clock)*.019+damp('nod',nod*.62,.48)+look,1.352+damp('focus',twist*.083+sin(clock*.57)*.022+tiltSide*.66,.43),-.046+hurt*.12-.28*roll,'ZXY')
 cape.position.copy(fromTorso(0,.49,-.119))
 cape.quaternion.copy(chest.quaternion)
 cape.rotateX(.245+run*.24+dash*.61+jump*.44+sin(clock*2)*(.064+run*.1)+.17*strike)
 // Analytic two-bone IK. Bend planes point knees forward, elbows down and out.
 function solve(base,goal,pole,u,v){
  const ray=goal.clone().sub(base)
  const dist=clamp(ray.length(),abs(u-v)+.0001,u+v-.00002)
  ray.normalize()
  const d=(u*u-v*v+dist*dist)/(2*dist)
  const normal=pole.clone().addScaledVector(ray,-pole.dot(ray)).normalize()
  const joint=base.clone().addScaledVector(ray,d).addScaledVector(normal,Math.sqrt(Math.max(0,u*u-d*d)))
  return [joint,base.clone().addScaledVector(ray,dist)]
 }
 function segment(node,base,end,len){
  const dir=end.clone().sub(base)
  node.position.copy(base)
  node.scale.y=dir.length()/len
  node.quaternion.setFromUnitVectors(down,dir.normalize())
 }
 for(const [j,L] of limbs.entries()){
  const q=L.sign,f=((((r.phase+.5*j)%1)+1)%1)
  // Both soles are grounded for the brief transfer between steps. The
  // swing foot uses a cubic that meets the floor at zero world velocity:
  // its local derivative at either end is the negative root velocity.
  const swing=smooth5(.55,1,f),u=clamp((f-.55)/.45,0,1)
  const step=(.275-f+swing)*pitchLength
  const lift=sin(Math.PI*u)**2
  const kick=kicking&&j?windRatio*(1-smooth5(.55,5.9,delta)):0
  const knee=kicking&&j?Math.max(wind,smooth5(1.5,4,delta)*(1-smooth5(4,9,delta))):0
  const pivot=xyz(.092*q,0,0).applyQuaternion(waist.quaternion).add(hip)
  const progress=smooth5(-6,-1,delta),recover=smooth5(3,12,delta)
  const home=stance*q+(j?lunge*planted:0)*transfer
  const stepping=j?advance*transfer*(sin(progress*Math.PI)**2+.65*sin(recover*Math.PI)**2):0
  let x=home+travel*(step-.063*q)+jump*(j?-.019:.116)
  let y=.081+travel*lift*(clearance+.048*dash)+jump*(j?.278:.171)+stepping*.044
  if(profile){
   const raised=damp('fold'+j,jump*clamp(1+(j?-1:1)*(p.v||0)*.029,.35,1.2),.42)
   const height=j?profile.knee:profile.trail
   x+=q*(.0005*profile.width+.001*raised*(height-12)*(j?.98:1.24))
   y+=.001*(raised*(height+.49*(height-28))+travel*lift*profile.lift)
  }
  if(kicking&&j){x=mix5(x,.277,knee);x=mix5(x,kit.moves[1]==='Knee'?.493:.933,kick)
    y=mix5(y,.472,knee);y=mix5(y,kit.moves[1]==='Knee'?.509:1.019,kick)}
  let ankleZ=-q*width,kneeZ=j?-.19:.23+.48*turnout
  let sole=travel*lift*(u-.62)*.57-.519*jump+.283*kick
  let swivel=j?.084:-turnout
  if(stepAct){
   // Retain toe clearance and asymmetry from the recording only during
   // swing. Mixing recorded ankle drift into a load-bearing foot causes slip.
   const ax=cv[22+2*j],ay=cv[23+2*j]
   const liftWeight=blend*lift
   x+=liftWeight*clamp(ax*.051,-.022,.022)
   y+=liftWeight*clamp((ay-.045)*.26,-.012,.021)
   sole+=liftWeight*clamp((ay-.024)*ax*2.8,-.14,.112)
   ankleZ-=q*.017*liftWeight
   swivel+=q*.097*liftWeight
  }else if(kickAct&&j){
   const kneeStrike=kit.moves[1]==='Knee',wide=cap.line==='round'
   const toe=clamp((cv[25]+.76)/(wide?1.075:1.036),0,1)
   x=mix5(x,.251+clamp(cv[24],-.145,.84)*(kneeStrike?.31:.818),blend*.45)
   y=mix5(y,.081+toe*(kneeStrike?.453:wide?1.169:1.011),blend*.48)
   ankleZ+=blend*clamp((cv[26]+.10)*.46,-.106,.124)
   kneeZ+=blend*clamp((cv[27]+.08)*1.29,-.34,.34)
   sole=blend*(toe-.5)*.53+(wide?-.46:.17)*kick
   swivel+=wide?-.27*kick:.064*kick
  }else if(air){
   x+=blend*cv[22+2*j]*.46
   y+=blend*clamp(cv[23+2*j]+.86,-.078,.119)*.63
  }else if(!j&&(blade||drive||fist||(cast&&cap))){
   sole-=clamp(cv[23]+.89,0,.13)*blend*1.24
  }
  if(!j){
   sole-=(.168*planted+.154*dash)*transfer
   swivel+=.19*planted*transfer-.261*strike*(kicking?1:0)
  }
  x=mix5(x,j?.338:-.584,dead)
  // Dampen transitions, never the constant-speed support interval. A
  // cancelled kick carries its ankle velocity into a short folding phase.
  const track=m['foot'+j]??(m['foot'+j]=xyz(x,y,ankleZ))
  const transient=j&&kicking?delta>=-1&&delta<=1?.81:.517:track.y>.18?.32:.57
  const rate=moving&&travel>.84?1:1-Math.pow(1-transient,dt)
  const desired=xyz(x,y,ankleZ)
  const amount=Math.min(rate,dt*(kicking?.229:.158)/Math.max(.0001,desired.distanceTo(track)))
  track.lerp(desired,amount)
  x=track.x;y=Math.max(.081,track.y);ankleZ=track.z
  swivel=damp('heelTurn'+j,swivel,.48)
  // Reserve 10-15 degrees of flex under load. Roll up on the ball when
  // the rear leg runs out of reach, keeping the sole clear of the floor.
  const dz=ankleZ-pivot.z
  if(y<.127&&!j){
   const gap=pivot.y-y-Math.sqrt(Math.max(0,.859**2-(x-pivot.x)**2-dz*dz))
   sole=Math.min(sole,-clamp(gap*5.6,0,.51))
  }
  sole=damp('sole'+j,sole,.54)
  const floor=.081*cos(sole)+(sole<0?-.164:.069)*sin(sole)
  if(y<floor){
   x+=.067*(1-cos(sole))-.065*sin(sole)
   y=floor
  }
  const maxX=Math.sqrt(Math.max(.001,.862**2-(y-pivot.y)**2-dz*dz))
  x=pivot.x+clamp(x-pivot.x,-maxX,maxX)
  const ankle=xyz(x,y,ankleZ)
  // As the shin rises above the hip, rotate its preferred bend towards
  // the ceiling. This prevents the pole flipping behind the thigh.
  const flex=j?smooth5(.214,.719,y):0
  const [kneePos,ankleFit]=solve(pivot,ankle,xyz(1-.87*flex,.082+flex,kneeZ*(1-.6*flex)),.428,.438)
  segment(L.thigh,pivot,kneePos,.43);segment(L.shin,kneePos,ankleFit,.436)
  L.foot.position.copy(ankleFit)
  L.foot.rotation.set(0,swivel,sole,'YXZ')
 }
 let hand=xyz(hx,hy+breathing,.312),off=xyz(hasShield?.436:.332,(hasShield?1.054:1.28)+breathing,-.167)
 let angle=bearing,depth=-.10,edge=1.57
 // Close measure. Raise long points well before a rival would touch an idle
 // blade. These are visual targets exclusively, never contact checks.
 const measure=foe?abs((p.shown??p.x)-(foe.shown??foe.x)):Infinity
 const close=damp('measure',smooth5(303,118,measure),.24)
 // Below a weapon length, tuck the butt near the ribs and depress the
 // barrel. A connected burst keeps the stock in the shoulder pocket.
 const tightCarry=rifle?damp('lowReady',smooth5(241,151,measure)*
   (ranged?1-smooth5(0,5,a.age)*(1-smooth5(4,15,a.age-a.beats.at(-1))):1),.54):0
 const tucked=({0:.639,1:.424,7:.779,9:.561,11:.633,12:.44,16:.672,18:.64})[id]
 if(tucked)angle=mix5(bearing,tucked,close)
 const layer=(point,x,y,z,weight)=>point.lerp(xyz(x,y,z),weight)
 const at=(next,weight)=>angle=mix5(angle,next,weight)
 const chestShift=hipY-H0
 hand.y+=chestShift;off.y+=chestShift
 hand.x+=shift-.057*sin(phase)*run;off.x+=.041*sin(phase)*run
 if(profile)angle+=.01745*(profile.carry*jump-.48*profile.swing*run*sin(phase))
 angle+=.027*sin(clock*.83)+run*.128*sin(phase)
 // Keep a line of threat in guard. A long point stays ahead of the
 // sternum, a cutting sword covers the head and the free fist covers ribs.
 const extend=twoSword?.414:pole?.214:hasShield?.076:fencing?.457:.238
 layer(hand,extend,1.155+(twoSword?.115:0)+(fencing?.094:0),.25,guard)
 layer(off,.335,1.294,-.126,guard)
 at(bind,guard*.883)
 if(!aimWeapon&&!gear.grip&&!hasShield){
  const returnArm=doingWeapon?strike:0
  off.x+=.028*sin(phase)*run+.028*wind-.091*returnArm
  off.y+=.018*sin(clock+.45)-.041*returnArm
  off.z-=.079*returnArm
  if(fencing)layer(off,.081-.222*returnArm,1.223+.167*returnArm,-.351,.79)
 }
 layer(hand,-.136,1.12,.277,dash);at(-.24,dash*.71)
 layer(hand,-.056,1.434,.248,jump);at(-.32,jump*.64)
 layer(hand,-.18,1.063,.276,hurt);layer(off,.067,1.143,-.218,hurt)
 at(-.67,hurt*.85)
 if(doingWeapon){
  const pointLine=clamp(contact-.137,1.027,1.236)
  const targetThrust=thrust||gear.bow
  if(targetThrust){
    layer(hand,-.081,1.164,.277,wind);at(.982,wind)
    layer(hand,gear.grip&&gear.grip[1]>0?.244:.591,1.116,.118,strike);at(1.533,strike)
    at(1.764,finish*.48)
  }else if(sweep){
    layer(hand,-.203,1.417,.299,wind);at(-.777,wind)
    depth+=wind*.274
    layer(hand,.562,1.194,.186,strike);at(1.432,strike);depth-=strike*.34
    layer(hand,.372,1.109,-.027,finish);at(2.186,finish)
  }else if(rise){
    layer(hand,-.013,.961,.307,wind);at(2.381,wind)
    layer(hand,.548,1.322,.163,strike);at(1.356,strike)
    layer(hand,.321,1.609,.209,finish);at(.152,finish)
  }else{
    layer(hand,-.092,1.617,.268,wind);at(-.845,wind)
    layer(hand,.481,1.271,.148,strike);at(1.547,strike)
    layer(hand,.349,.963,.217,finish);at(2.227,finish)
  }
  if(!aimWeapon){
   // Lead with the point on a thrust. For cuts, leave the edge trailing
   // until the elbow unfolds. Recover on the opposite diagonal.
   const trail=sin(windRatio*Math.PI)*active,high=a.poses[beat]===10
   const strikeY=contact+(high?.069:0)
   if(thrust){
    const pointReach=fencing?.815:id===6?.668:id===7?.581:.631
    layer(hand,pole?.319:pointReach,pointLine,.223,strike*.86)
    at(1.492+clamp(look,-.118,.118),strike)
    at(1.445,trail*.76)
    if(fencing){
     layer(hand,.418,1.133,.288,wind)
     at(kind==='s'?1.127:1.353,wind)
    }
   }else if(sweep){
    hand.x+=trail*(id===18||id===11?.119:.066)
    hand.y=mix5(hand.y,strikeY,.73*strike)
    angle-=trail*(id===12||id===19?.219:.102)
   }else if(rise){
    hand.y=mix5(hand.y,strikeY,.76*strike)
    hand.x+=.094*trail
    angle+=.225*trail
   }else{
    // High guards start at the crown. The longer weapons require a
    // deeper chamber and retain momentum past the line of contact.
    const heavy=id===3||id===5||id===10||id===13
    hand.y+=wind*(heavy?.116:.056)
    hand.y=mix5(hand.y,strikeY,.65*strike)
    hand.x+=trail*(heavy?.139:.075)
    angle-=trail*(heavy?.247:.138)
    if(id===3)at(2.327,finish*.66)
   }
  }
 }
 if(kicking){layer(hand,-.167,1.208,.282,active);at(-.44,active)}
 if(bash||check||punch){
  layer(off,.208,1.347,.016,wind)
  layer(off,bash?.678:.86,punch?1.403:1.28,.012,strike)
  layer(hand,id===19?.177:.018,1.16,.292,strike);at(.163,strike)
  if((punch||check)&&gear.grip){
   layer(hand,punch?.554:.468,punch?1.373:1.237,.098,strike)
   at(punch?1.369:.67,strike)
  }
  if(check&&id===8){layer(hand,.496,1.248,.21,strike);at(.91,strike)}
  if(check&&fencing){
    layer(hand,.645,1.219,.19,strike);at(1.599,strike)
    layer(off,.127,1.289,-.303,active)
  }
 }
 let draw=0
 if(aimWeapon){
  if(gear.bow){
   const aim=ranged?active:0
   // Draw progressively to the anchor. The slack string must not jump
   // to full tension as soon as an archer raises the bow.
   const drawSpan=beat?a.beats[beat]-a.beats[beat-1]-4:(a?.hit??1)
   draw=ranged?smooth5(-drawSpan*.91,-1.71,delta)*(1-smooth5(-.42,1.45,delta)):0
   off=xyz(.388,1.124+chestShift,-.104)
   layer(off,.657,contact,-.011,aim)
   if(guard||dead)layer(off,.328,1.045,-.115,guard+dead*(1-guard))
   hand.lerp(xyz(off.x-.293-.323*draw,off.y+.018,.049),aim)
   if(check||punch||a?.finish&&!ranged&&!kicking)layer(hand,.711,punch?1.372:1.232,.09,strike)
  }else{
   hand.set(.108,1.271+chestShift,.156)
   layer(hand,.148,1.375,.113,ranged?active:0)
   layer(hand,.306,1.264,.171,strike*!ranged)
   if(ranged)hand.x-=.072*smooth5(-.21,1.15,delta)*(1-smooth5(1.15,5,delta))
  }
 }
 layer(hand,.255,.522,.292,dead);layer(off,.342,.486,-.094,dead)
 at(1.875,dead)
 const spine=fromTorso(0,.392,0)
 const bodyX=spine.x
 const reachForward=(x)=>Math.max(0,x)
 const cut=doingWeapon?strike:0
 const risingLeg=Math.max(jump,smooth5(.28,.84,limbs[1].foot.position.y))
 if(!aimWeapon){
  // A long shaft travels outside the sword arm and its butt stays behind
  // the ribs. A second hand at the pommel requires the opposite cant.
  if(pole){
   hand.x=Math.max(hand.x,bodyX+.144+.121*cut)
   hand.z=.338+.025*cut+.021*guard
   depth=-.573-.013*guard+.214*cut
   angle=clamp(angle,.325,1.852)
  }else if(twoSword){
   const height=hand.y-spine.y
   hand.x=Math.max(hand.x,bodyX+.295+.169*reachForward(sin(angle))-.084*reachForward(height))
   hand.z=.121+.056*wind+.049*guard
   depth=mix5(.301,.107,cut)
   angle=clamp(angle,-.134,2.19)
  }else{
   const stem=id===0||id===7||id===9
   hand.z=stem?.371+.047*guard:.304+.056*wind+.051*guard
   hand.x+=stem?.037*run:.021
   if(stem){
    depth=-.154+.046*cut
    angle=clamp(angle,.151,1.94)
   }else{
    depth=.056+.056*wind-.095*cut
    hand.z-=.047*cut
   }
   if(id===3){hand.x+=.054*(1-active);angle+=.071*(1-active)}
  }
 }else if(gear.bow){
  const aim=ranged?active:0
  const stow=Math.max(risingLeg,dead)
  off.z=mix5(-.384-.104*stow,-.024,aim)
  off.x=mix5(.421+bodyX,.784+bodyX*.6,aim)
  off.y+=.052*stow
  hand.z=.237
 }else{
  hand.x+=.166+.062*cut
  hand.z=.305+.022*guard
  hand.x-=.126*tightCarry
  hand.y-=.078*tightCarry
  hand.z+=.029*tightCarry
 }
 if(hasShield){
  // Sheathe the rim on the far side of a raised knee. Carry the shield
  // forward with the chest as the weight shifts onto the lead foot.
  const pull=risingLeg*(1-dead)
  const b=bash?strike:0
  const scutum=id===6,buckler=id===8,long=id===7
  const cover=guard*(1-pull)
  off.x=bodyX+.401+.087*cover+.164*b-.131*pull-.051*cut-.063*(bash?wind:0)
  off.y=1.073+chestShift+.191*cover+.143*b+.085*pull+.018*run+.041*cut+(buckler?.072:long?-.047:0)
  off.z=-.244-.152*cut+.082*cover+.044*b-.314*pull-.101*dead
  if(buckler)off.z+=.046
  if(long)off.z-=.027
  const facing=(scutum?1.257:long?1.184:buckler?1.033:1.102)+.251*cover+.236*b+.209*cut
  const sway=.045*sin(phase)*run+.022*sin(clock+.81)
  shield.rotation.set(damp('plateLift',sway-.068*cover+.065*cut+.041*b,.46),
    damp('plateTurn',mix5(facing,2.218,pull),.54),
    damp('plateRoll',sway-.021+.12*hurt+(long?.127:.073)*cut,.46),'YXZ')
 }
 // Guide the active grasp with the performer's wrist in hip space. Grip
 // separation, blade clearance and bow-string contact are resolved below.
 if(cap&&blend>0){
  const arc=cap.line==='lift'||cap.line==='arc'
  const forearm=clamp(cv[28],-.92,.92)
  if(blade||drive){
   const both=gear.grip&&blade
   const rx=both?(cv[10]+cv[13])*.5:cv[10]
   const ry=both?(cv[11]+cv[14])*.5:cv[11]
   const rz=both?(cv[12]+cv[15])*.5:cv[12]
   const pivot=clamp(rx*(pole?.66:.926),-.32,.66)
   const gx=hip.x+pivot+(both?.07:0)
   const gy=hip.y+clamp(ry+(arc?.24:drive?.11:.056),.073,.824)
   hand.x=mix5(hand.x,gx,blend*(pole?.32:drive?.42:.61))
   hand.y=mix5(hand.y,gy,blend*(drive?.39:.61))
   hand.z+=clamp(rz,-.39,.44)*blend*(pole?.029:gear.grip?.061:.14)
   if(!aimWeapon){
    angle-=forearm*blend*(1-.85*strike)*(pole?.16:.39)
    depth+=clamp(rz,-.4,.4)*blend*(pole?.049:.26)
   }
   if(!hasShield&&!gear.grip&&!aimWeapon){
    off.x=mix5(off.x,hip.x+cv[13],blend*.34)
    off.y=mix5(off.y,hip.y+cv[14]+.115,blend*.36)
   }
  }else if(fist){
   const arm=gear.grip||aimWeapon||id===8&&!bash?hand:off
   const gx=hip.x+clamp(cv[10]*(bash?1.2:1),.079,.819)
   const gy=hip.y+clamp(cv[11]+.062,.165,.711)
   arm.x=mix5(arm.x,gx,blend*(bash?.39:.56))
   arm.y=mix5(arm.y,gy,blend*(bash?.32:.49))
   if(!hasShield&&!gear.grip&&!aimWeapon)arm.z+=blend*clamp(-cv[12]*.26,-.058,.082)
  }else if(act==='aim'){
   if(gear.bow){
    // The forward hand establishes the hold. Retain the recorded lift
    // and release follow-through while IK controls the nocked phase.
    off.x+=clamp(cv[13]-.662,-.118,.081)*blend*.59
    off.y+=clamp(cv[14]-.358,-.14,.176)*blend*.67
    hand.x+=clamp(cv[10]+.229,-.142,.073)*blend*.64
    hand.y+=clamp(cv[11]-.413,-.146,.16)*blend*.74
   }else{
    // The forward wrist traces the muzzle's recoil and settling curve.
    hand.x+=clamp(cv[13]-.635,-.117,.065)*blend*.79
    hand.y+=clamp(cv[11]-.361,-.081,.121)*blend*.82
   }
  }else if(!cast){
   const forward=stepAct?.217:air?.14:kickAct?.26:.11
   const up=stepAct?.33:air?.27:kickAct?.32:.52
   hand.x+=blend*(cv[10]-(stepAct?.08:.33))*forward
   hand.y+=blend*(cv[11]-(stepAct||air?0:kickAct?.137:.303))*up
   if(!hasShield&&!gear.grip&&!aimWeapon){
    off.x+=blend*(cv[13]-(stepAct?.08:.33))*forward
    off.y+=blend*(cv[14]-(stepAct||air?0:kickAct?.154:.313))*up
   }
   if(!aimWeapon)angle-=blend*forearm*.22
  }
 }
 if(doingWeapon&&!aimWeapon){
   // Re-establish contact after retargeting the recorded grip. Cutting
   // edge roll follows the path across the torso without twisting the hilt.
   const striking=strike*(1-.76*finish)
   if(thrust){
    const length=fencing?.807:id===6?.711:gear.grip?.356:.668
    hand.x=mix5(hand.x,length+hip.x*.48,striking*.621)
    hand.y=mix5(hand.y,contact-.092,striking*.78)
    angle=mix5(angle,1.514+.52*look,striking*.89)
   }else{
    hand.x+=.063*striking
    angle=mix5(angle,rise?1.433:sweep?1.554:1.634,striking*.71)
   }
   if(!gear.grip){
    depth+=sweep?wind*.173-.139*striking:rise?.08*wind-.103*striking:-.045*striking
    edge+=sweep?-.314*wind+.264*striking:rise?.23*wind-.103*finish:.133*wind-.116*striking
   }
 }
 if(cast){
   const [,lift,pull,step,release,lower]=cast
   const span=a.hit,back=smooth5(-span,-span*.55,delta)
   const thrustTime=smooth5(-Math.min(span*.46,8.4),.75,delta)
   const follow=smooth5(.1,5,delta),rest=smooth5(4,a.total-span-.25,delta)
   const use=mix5(0,1,back)*(1-rest)
   const high=gear.kind==='axe',point=gear.kind==='spear'||id===10
   // The wrist travels in the lane outside the face. Reach, height, side
   // displacement and hip turn come from the take, constrained to the
   // fighter's arm span. A jab, heavy throw and low toss have different arcs.
   const drive=mix5(pull,.659,thrustTime)-.152*follow
   const apex=mix5(lift,release,thrustTime)+sin(thrustTime*Math.PI)*(high?.124:under?-.096:.061)
   const arc=apex+(under?.276:sidearm?.011:-lower)*follow
   const tx=cap?clamp(cv[10],-.432,.759):drive
   const ty=cap?clamp(cv[11]+(under?.14:.088),-.036,.868):arc
   const tz=cap?clamp(cv[12],-.22,.58):.3
   const flight=blend*(high?.365:under?.48:.425)
   let x=mix5(drive,tx,flight)+hip.x
   let y=mix5(arc,ty,flight)+hip.y
   let z=(point?.457:high?.421:.389)-thrustTime*.076+.102*blend*(tz-.24)
   if(sidearm){
     const draw=smooth5(-span+3,-6,delta)
     const recoil=smooth5(.05,1.8,delta)*(1-smooth5(1.8,8,delta))
     x=hip.x+mix5(.015,release+.145,draw)-.091*recoil
     y=hip.y+mix5(.038,release,draw)+.062*recoil
     z=.341-.12*draw+.017*recoil
     if(cap){y+=blend*clamp((cv[11]-.4)*.149,-.043,.064);x+=blend*clamp((cv[13]-.625)*.24,-.051,.045)}
     angle=-.73*(1-draw)+.199*recoil
     depth=1.562-.126*(1-draw)
   }else{
     angle=point?1.25+.248*thrustTime:high?-.53+1.002*thrustTime:.63+.68*thrustTime
     angle=mix5(point?1.213:high?.227:.813,angle,use)
     if(cap)angle+=clamp(cv[28],-.47,.47)*blend*.097
     depth=point?-.257:high?-.119:-.095
   }
   hand.set(mix5((id===5?.262:.062)+hip.x,x,use),mix5(hip.y+(id===5?.312:.184),y,use),mix5(.385,z,use))
   if(!hasShield){
     off.x=hip.x+.36-.103*thrustTime+.081*back
     off.y=hip.y+.354+.029*back-.06*thrustTime
     off.z=-.255-.037*thrustTime
     if(cap){off.x+=blend*clamp(cv[13]-.286,-.19,.19)*.481;off.y+=blend*clamp(cv[14]-.244,-.14,.16)*.55}
   }
   // Guide both hands back toward the primary grip before the two-handed
   // weapon comes back up. Let the shoulder set before taking the weight.
   if(r.gear.grip){
     const time=smooth5(7,a.total-span-1,delta)
     const hilt=r.gear.grip[1]<0
     if(id===1||id===5){
       // Forearm reaches forward under the lames to counterbalance the draw.
       off.set(hip.x+.664-.063*thrustTime,hip.y+.397+.085*back,-.212)
     }
     layer(hand,hilt?.436:.317,hilt?1.164:1.093,hilt?.138:.339,time)
     angle=mix5(angle,bearing,time)
     depth=mix5(depth,hilt?.285:-.545,time)
     const secondary=xyz(...r.gear.grip).applyQuaternion(new Q().setFromEuler(new H.T.Euler(depth,edge,-angle,'ZXY')))
     off.lerp(secondary.add(hand),time)
   }
 }
 // The position of a support hand is derived from the actual prop, not a second timeline.
 const w=weapon
 const lastCarry=id===2&&!next&&!rifle?w.quaternion.clone():null
 if(aimWeapon){
  const aim=ranged?smooth5(.02,.87,active):0
  // A short burst retains a shoulder weld through the next beat. Only
  // the firing impulse and the fall back onto target move the muzzle.
  const weld=ranged&&special?smooth5(0,4,a.age)*(1-smooth5(4,16,a.age-a.beats.at(-1))):0
  const raised=damp('raise',Math.max(aim,weld*.947),.58)
  const recoil=ranged?smooth5(0,1.31,delta)*(1-smooth5(1.31,5.37,delta)):0
  const sight=clamp(-look,-.113,.142)*raised
  const azimuth=gear.bow?.924+1.011*raised:1.934-.087*raised-.07*tightCarry
  const pitch=gear.bow?-.19+.213*raised+sight:-.34+.323*raised+sight+.082*recoil-.3*dead-.991*tightCarry
  w.rotation.set(0,azimuth,pitch,'ZXY')
 }
 else if(sidearm)w.rotation.set(0,depth,angle,'ZXY')
 else {
  // The Crusader has a long two-hand pommel. Stop the downward cut before
  // the supporting hand and crosspiece roll back through the wrist.
  if(cap&&id===5)angle=Math.min(angle,1.95)
  const prior=m.angle??angle
   const candidate=damp('angle',angle,cast?.814:delta>=-1&&delta<=1?.84:.48)
  const turnLimit=(pole?.464:cast?.646:.609)*dt
  m.angle=prior+clamp(candidate-prior,-turnLimit,turnLimit)
  w.rotation.set(damp('pitch',depth,.5),damp('edge',edge,.49),-m.angle,'ZXY')
 }
 // Coming off the carbine, lead the palm back to the knife guard
 // on a short arc. Transport the prop and its hull before solving the hand.
 if(lastCarry){
  const travel=lastCarry.angleTo(w.quaternion)
  if(travel>.58*dt)w.quaternion.copy(lastCarry.slerp(w.quaternion,.58*dt/travel))
 }
 // Cant the bow about the line of fire. The lower limb and string travel
 // outside the raised knee without displacing the nock from the draw hand.
 if(gear.bow)w.rotateOnWorldAxis(front,(gear.bow[1]>.65?.534:.345)*jump)
 if(act==='aim'&&id===2)w.rotation.z+=blend*clamp((cv[14]-.389)*1.53,-.077,.107)
 if(profile&&a&&!gear.grip&&!gear.bow&&!rifle){
  const slot=kind==='e'?3:kind==='d'||pow?2:kind==='s'?1:0
  off.y+=.001*patterns10[id].actions[slot][3]*(strike-.58*wind+.45*finish)
 }
 for(const dim of ['x','y','z']){
  const rate=cast?(delta>=-3&&delta<=2?.815:.494):delta>=-1&&delta<=1?.664:active?.43:.31
  hand[dim]=damp('hand'+dim,hand[dim],rate)
  off[dim]=damp('off'+dim,off[dim],rate)
 }
 if(profile&&!a&&!p.stun&&!p.block){
  const pose=patterns10[id],f=(1-.52*travel)*(1-jump)*(1-dead)
  const timed=renderTime/(60*pose.period)+id*.173
  const ease=sin(6.283*timed)
  const rotate=(point,degrees)=>{
   const theta=.013*f*degrees,dx=point.x-hip.x,dy=point.y-hip.y-.45
   point.x=hip.x+dx*cos(theta)-dy*sin(theta)
   point.y=hip.y+.45+dy*cos(theta)+dx*sin(theta)
  }
  rotate(hand,pose.main+.64*pose.salute*ease)
  rotate(off,(gear.grip?pose.main:pose.off)-.45*pose.salute*ease)
 }
 // Bound the velocity of a newly acquired target. Release and contact
 // still have priority. Transport along with the animated shoulder girdle.
 for(let j=0;j<2;j++){
  if(!m['bend'+j])continue
  const target=j?off:hand,prior=limbs[j].hand.position
  const span=target.distanceTo(prior)
  const speed=(cast&&!sidearm&&delta<2&&delta>=-4?.226:abs(delta)<=1.25?.174:.131)*dt
  if(span>speed)target.lerp(prior,1-speed/span)
 }
 const joints=limbs.map((_,j)=>fromTorso(j?.218:-.218,.434,0))
 // Keep IK and equipment in the same coordinate frame. A small sphere
 // chain follows each curved blade and crossguard rather than checking just
 // the tip. The hull is reused, so no mesh/triangle queries are needed.
 const body=[]
 function sphere(v,r){v.radius=r;body.push(v)}
 sphere(hip.clone(),.187)
 sphere(fromTorso(0,.142,0),.168)
 sphere(fromTorso(0,.264,0),.194)
 sphere(spine.clone(),.212)
 sphere(fromTorso(0,.488,0),.151)
 sphere(fromTorso(0,.552,0),.105)
 sphere(head.position.clone(),.148)
 sphere(head.position.clone().add(xyz(.043,-.073,.012)),.113)
 for(let j=0;j<2;j++){
  const L=limbs[j],q=L.sign
  sphere(joints[j].clone(),.122)
  sphere(fromTorso(.117*q,.405,0),.153)
  sphere(fromTorso(.103*q,.288,0),.101)
  for(let i=1;i<=4;i++){
   sphere(L.thigh.position.clone().lerp(L.shin.position,i*.25),.123-.006*i)
   sphere(L.shin.position.clone().lerp(L.foot.position,i*.25),.085)
  }
 }
 const project=(j,point)=>{
   const dist=point.distanceTo(joints[j])
   if(dist>.641)point.lerp(joints[j],1-.641/dist)
   return point
 }
 const hull=r.throwing?r.auxHull??(r.auxHull=gear.hull.map(()=>new V())):r.contactHull??(r.contactHull=gear.hull.map(()=>new V()))
 hull.length=flying?0:gear.hull.length
 for(let i=0;i<hull.length;i++){
   if(!hull[i])hull[i]=new V()
   const obj=hull[i].fromArray(gear.hull[i]).applyQuaternion(w.quaternion)
   obj.radius=gear.hull[i][3]
 }
 // Use the tangent plane that carries each weapon. A spear or bow must
 // stay beside the torso even if the original animation went through it.
 function clearLane(position,points,axis){
  let gap=0
  for(const s of points){
    const x=position.x+s.x,y=position.y+s.y,z=position.z+s.z
    if(y>2||y<-.1||x>1.27)continue
    for(const b of body){
     const padding=s.radius+b.radius
     const dx=x-b.x,dy=y-b.y,dz=z-b.z
     const dist2=dx*dx+dy*dy+dz*dz
     if(dist2>=padding*padding)continue
     const proj=dx*axis.x+dy*axis.y+dz*axis.z
     const need=Math.sqrt(padding*padding-dist2+proj*proj)-proj
     if(need>gap)gap=need
    }
  }
  if(gap>0)position.addScaledVector(axis,Math.min(.153,gap))
  return gap
 }
 const diff=gear.grip?xyz(...gear.grip).applyQuaternion(w.quaternion):null
 const lane=twoSword?xyz(1,0,.08):pole?xyz(.395,0,.919):gear.bow?xyz(1,0,-.48):xyz(.126,0,1)
 lane.normalize()
 const origin=gear.bow?off:hand
 // A folded arm cannot bring a clenched hand back inside the shoulder
 // armour. Open along the outside of the shoulder before placing the prop.
 function unfold(j,point,axis,span){
  const d=point.clone().sub(joints[j]),rem=span*span-d.lengthSq()
  if(rem>0){
    const slope=d.dot(axis)
    point.addScaledVector(axis,Math.sqrt(slope*slope+rem)-slope)
  }
 }
 if(!gear.bow&&!gear.grip)unfold(0,hand,xyz(.24,-.26,.935).normalize(),cast&&(id===1||id===5)?.426:cap&&(id===14||id===6)?.311:.246)
 if(cast&&(id===1||id===5))unfold(1,off,xyz(.95,-.07,-.2).normalize(),.411)
 for(let k=0;k<5;k++){
   project(gear.bow?1:0,origin)
   if(diff){off.copy(hand).add(diff);project(1,off);hand.copy(off).sub(diff)}
   if(clearLane(origin,hull,lane)<.0001)break
 }
 project(gear.bow?1:0,origin)
 if(diff){off.copy(hand).add(diff);project(1,off);hand.copy(off).sub(diff)}
 if(gear.bow){
  // The archer sets the bow arm before extending the string. Limit the
  // draw while approaching full extension so the nock stays outside the chest.
  if(ranged)draw*=smooth5(.405,.691,off.x)
  const nock=xyz(-.023,.062,-.267-.349*draw).applyQuaternion(w.quaternion)
  // Set the elbow outside the ribs first, then close onto the string.
  const pad=xyz(-.023,.047,-.267-.349*draw).applyQuaternion(w.quaternion)
  const closeString=smooth5(.09,.62,draw)
  if(ranged){
    hand.lerp(pad.add(off),closeString*(1-smooth5(-.38,1.47,delta)))
    hand.z+=.126*(1-closeString)*active
  }
  for(const side of [-1,1]){
   const tip=xyz(0,gear.bow[1]*side,gear.bow[2]).applyQuaternion(w.quaternion)
   for(let n=0;n<=10;n++){
    const s=tip.clone().lerp(nock,n*.1)
    s.radius=.014
    hull.push(s)
   }
  }
 }
 function keepFree(j,point){
  unfold(j,point,xyz(.87,.18,j?-.46:.46).normalize(),.25)
  project(j,point)
  for(let n=0;n<8;n++){
   const b=body[n],min=b.radius+.055,dist=point.distanceTo(b)
   if(dist<min)point.addScaledVector(point.clone().sub(b),min/(dist||1)-1)
  }
  project(j,point)
 }
 if(gear.bow)keepFree(0,hand)
 if(!gear.bow&&!gear.grip&&!hasShield)keepFree(1,off)
 else if(hasShield)project(1,off)
 w.position.copy(origin)
 for(const s of hull)s.add(origin)
 const outward=xyz(0,0,1).applyQuaternion(shield.quaternion)
 const tangent=xyz(1,0,0).applyQuaternion(shield.quaternion)
 const vertical=xyz(0,1,0).applyQuaternion(shield.quaternion)
 const span=gear.shieldRadius,height=id===6?.5:id===7?.56:span
 function plateGap(point,offset,margin){
   const x=point.x-offset.x,y=point.y-offset.y,z=point.z-offset.z
   const d=x*outward.x+y*outward.y+z*outward.z
   const u=x*tangent.x+y*tangent.y+z*tangent.z
   const v=x*vertical.x+y*vertical.y+z*vertical.z
   const radial=id===6?Math.hypot(Math.max(0,abs(u)-span),Math.max(0,abs(v)-height)):
      id===7?Math.hypot(Math.max(0,abs(u)-span*clamp(1-(v/height)**2,0,1)),Math.max(0,abs(v)-height)):Math.max(0,Math.hypot(u,v)-span)
   return margin+point.radius-Math.hypot(radial,d)
 }
 if(hasShield){
   const shift=xyz(...gear.handle).applyQuaternion(shield.quaternion)
   const away=xyz(.76-.64*risingLeg,0,-.65).normalize()
   for(let k=0;k<6;k++){
    shield.position.copy(off).sub(shift)
    let amount=0
    for(const point of body)amount=Math.max(amount,plateGap(point,shield.position,.071))
    if(amount<.001)break
    off.addScaledVector(away,amount)
    project(1,off)
   }
   shield.position.copy(off).sub(shift)
 }
 if(gear.bow){
  const tail=xyz(-.023,.062,-.267-.349*draw).applyQuaternion(w.quaternion).add(w.position)
  r.strings.forEach((s,k)=>{
    const pt=xyz(0,gear.bow[1]*(k?1:-1),gear.bow[2]).applyQuaternion(w.quaternion).add(w.position)
    const diff=pt.clone().sub(tail)
    s.position.copy(pt).lerp(tail,.5);s.scale.y=diff.length();s.quaternion.setFromUnitVectors(up,diff.normalize())
  })
  r.arrow.position.copy(tail)
  r.arrow.visible=draw>.095
  r.arrow.quaternion.setFromUnitVectors(front,xyz(0,0,1).applyQuaternion(w.quaternion))
 }
 for(let j=0;j<2;j++){
  const L=limbs[j],base=joints[j],goal=j?off:hand
  const ray=goal.clone().sub(base).normalize()
  const high=smooth5(.056,.404,goal.y-base.y)
  const wrapped=j&&hasShield
  const release=!j&&cast&&!sidearm?strike:0
  const archer=!j&&gear.bow&&ranged
  const pole=xyz(-.423-.26*high,-1+.59*high+.264*release+(archer?.49:0),
    -L.sign*((wrapped?.49:archer?1.36:.661)+.226*high))
  if(cap){
   const source=fist&&!gear.grip&&!aimWeapon?1-j:j,idx=16+3*source
   pole.x+=blend*clamp(cv[idx]*.61,-.24,.31)
   pole.y+=blend*clamp((cv[idx+1]-.17)*1.37,-.23,.38)
   pole.z+=blend*clamp(cv[idx+2]*(source===j?.68:-.68),-.23,.23)
  }
  const [natural]=solve(base,goal,pole,.316,.33)
  const middle=base.clone().addScaledVector(ray,natural.clone().sub(base).dot(ray))
  const arc=natural.clone().sub(middle),cross=ray.clone().cross(arc)
  const testPoint=xyz(0,0,0),elbow=natural.clone()
  // Among the analytic elbow-circle solutions, choose a low-energy bend
  // that protects the wielding arm from the back of a pole or long hilt.
  let best=Infinity,turn=0
  // Parallel transport the previous bend about the new shoulder–wrist
  // axis. This avoids a pop when a reaching arm passes the pole direction.
  const previous=m['bend'+j]
  const last=previous?previous.clone().sub(middle):null
  const anchor=last?Math.atan2(last.dot(cross),last.dot(arc)):0
  const bendWeight=Math.min(1,pole.cross(ray).length())
  const torsoAxis=xyz(0,0,1).applyQuaternion(chest.quaternion)
  const outwardArm=xyz(L.sign,0,0).applyQuaternion(chest.quaternion)
  // A broad pommel needs a wrist angle of its own. A pistol lock
  // occupies the opposite end of the grip, on the thumb side.
  const hilt=!j&&((!cast&&(id===6||id===8||id===12))||(sidearm&&id===16))
  const capAxis=hilt&&xyz(0,1,0).applyQuaternion(w.quaternion)
  // Long rear shafts and flared guards need more space behind the wrist.
  const wristSpace=id===12||id===15?.065:id===5?.048:id===0||id===9?.057:id===8||id===14||id===19?.055:.038
  // The coarse elbow search used to switch between solutions about 12
  // degrees apart. Refine both sides of the winning angle in three steps.
  const poised=profile&&!a&&!p.stun&&travel<.15&&jump<.05
  let center=0
  for(let k=0;k<=(poised?42:30);k++){
   if(k>30&&(k-31)%4===0)center=turn
   const theta=k>30?center+[-2,2,-1,1][(k-31)%4]*.213/Math.pow(4,1+Math.floor((k-31)/4)):
    k===0?0:anchor+(k===1?0:(k%2?1:-1)*L.sign*Math.floor(k/2)*.213)
   const e=middle.clone().addScaledVector(arc,cos(theta)).addScaledVector(cross,sin(theta))
   const travel=previous?e.distanceTo(previous):0
   const upper=testPoint.copy(e).sub(base)
   const back=Math.max(0,-upper.dot(torsoAxis)-.131-.036*high)
   const inside=Math.max(0,-upper.dot(outwardArm)-.081)
   const raised=Math.max(0,e.y-Math.max(goal.y,base.y)-.035)
   let score=2*(1-cos(theta))*bendWeight+33*travel*travel+883*Math.max(0,travel-.097*Math.max(.2,dt))**2
   // The dao's recurved pommel can pin the forearm to the inside of
   // the recovery arc. Lead the elbow outside before the wrist descends.
   if(!j&&id===14&&!cast){
     score+=1324*Math.max(0,base.z+.105-e.z)**2+4270*Math.max(0,travel-.135*dt)**2
   }
   score+=124*back*back+(archer?2741:332)*inside*inside+102*raised*raised
   if(hilt){
     const angle=testPoint.copy(goal).sub(e).dot(capAxis)/.33
     const inward=sidearm?-angle:angle
     score+=(id===8||id===12?785:385)*Math.max(0,inward-.658)**2+1800*Math.max(0,travel-.171*dt)**2
   }
   if(score>=best)continue
   for(let n=0;n<7;n++){
    if(n<=3)testPoint.copy(base).lerp(e,(n+1)*.25)
    else testPoint.copy(e).lerp(goal,(n-3)*.242)
    const R=n<3?.081:n===6?wristSpace:.064
    testPoint.radius=R
    for(const s of hull){
     const d2=s.distanceToSquared(testPoint),rr=s.radius+R
     if(d2<rr*rr)score+=11500*(rr-Math.sqrt(d2))**2
    }
    if(hasShield)score+=6000*Math.max(0,plateGap(testPoint,shield.position,.058))**2
    if(n>=1)for(let i=0;i<8;i++){
     const b=body[i],d2=b.distanceToSquared(testPoint),rr=b.radius+R-(n<=2?.01:.022)
     if(d2<rr*rr)score+=3100*(rr-Math.sqrt(d2))**2
    }
    if(score>=best)break
   }
   if(score<best){best=score;elbow.copy(e);turn=theta}
  }
  m['elbow'+j]=turn
  // As the upper arm sweeps across the chest, the clavicle slides forward.
  // Keep the wrist planted on its grip and resolve the elbow on the new arc.
  const inside=elbow.clone().sub(base).applyQuaternion(chest.quaternion.clone().invert())
  const sweepIn=smooth5(.067,.157,-inside.x*L.sign)*smooth5(.065,.196,inside.z)
  if(sweepIn>.001){
   const slide=xyz(.003*L.sign,.003,.041).applyQuaternion(chest.quaternion)
   const guide=elbow.clone().sub(base)
   base.addScaledVector(slide,sweepIn)
   elbow.copy(solve(base,goal,guide,.316,.33)[0])
  }
  if(profile&&m['bend'+j]){
   const axis=goal.clone().sub(base).normalize()
   const previous=m['bend'+j].clone().sub(base).projectOnPlane(axis)
   const current=elbow.clone().sub(base).projectOnPlane(axis)
   if(previous.lengthSq()>.0004&&current.lengthSq()>.0004){
    previous.normalize();current.normalize()
    const radians=Math.atan2(axis.dot(previous.clone().cross(current)),previous.dot(current))
    const limit=(poised?.024:.27)*dt
    const step=clamp(radians*(1-Math.exp(-(poised?.18:.91)*dt)),-limit,limit)
    elbow.copy(solve(base,goal,previous.applyAxisAngle(axis,step),.316,.33)[0])
   }
  }
  m['bend'+j]=elbow
  segment(L.arm,base,elbow,.309);segment(L.lower,elbow,goal,.329)
  // Let the talwar disc and hooked sabre pommel pivot clear of the
  // forearm during recovery. The grip stays planted. Carry the hull
  // with this rotation before placing the other arm and the fingers.
  if(hilt&&(id===8||id===12)){
   const arm=goal.clone().sub(elbow).normalize()
   const cosAngle=arm.dot(capAxis)
   if(cosAngle>.628){
    const delta=clamp(Math.acos(.628)-Math.acos(Math.min(cosAngle,1)),0,.39)
    const axis=arm.cross(capAxis).normalize()
    const freedom=new Q().setFromAxisAngle(axis,delta)
    w.quaternion.premultiply(freedom)
    for(const node of hull)node.sub(goal).applyQuaternion(freedom).add(goal)
   }
  }
  L.hand.position.copy(goal)
  // Transfer the *solved* support hand into the next unconstrained pose
  // when swapping weapons. A hidden stale hand would skip half a metre.
  if(j&&gear.grip){m.offx=goal.x;m.offy=goal.y;m.offz=goal.z}
  const shaft=up.clone()
  if(j&&hasShield)shaft.copy(vertical)
  else if(j&&gear.grip&&id===2)shaft.set(0,0,1).applyQuaternion(w.quaternion)
  else if(j?gear.grip||gear.bow:!gear.bow)shaft.applyQuaternion(w.quaternion)
  const lateral=shaft.clone().cross(goal.clone().sub(elbow))
  if(previous){
   // Transport the palm with the shaft first. Limit only wrist roll so
   // the finger channel remains concentric with the moving grip.
   const earlier=up.clone().applyQuaternion(L.hand.quaternion)
   // Once the supporting palm releases the fore-end, it is free to
   // rotate back toward the knife guard. Keep contact rigid while held.
   if((profile||id===2)&&j&&!gear.grip&&!gear.bow&&!hasShield){
    const arc=new Q().setFromUnitVectors(earlier,shaft)
    const span=2*Math.acos(Math.min(1,Math.abs(arc.w)))
    if(span>.54*dt)shaft.copy(earlier).applyQuaternion(new Q().slerp(arc,.54*dt/span))
   }
   const prior=front.clone().applyQuaternion(L.hand.quaternion)
   prior.applyQuaternion(new Q().setFromUnitVectors(earlier,shaft))
   const rate=.877*dt*smooth5(.006,.084,lateral.length())
   const twist=Math.atan2(prior.clone().cross(lateral).dot(shaft),prior.dot(lateral))
   lateral.copy(prior).applyAxisAngle(shaft,clamp(twist,-rate,rate))
  }else if(lateral.lengthSq()<1e-6)lateral.set(0,0,-1).cross(shaft)
  lateral.normalize()
  const knuckles=lateral.clone().cross(shaft).normalize()
  L.hand.quaternion.setFromRotationMatrix(new H.T.Matrix4().makeBasis(lateral,shaft,knuckles))
 }
 gripFollow8(r,cast&&!sidearm?smooth5(-.5,1.9,delta)*(1-smooth5(4,a.total-a.hit-1,delta)):
   gear.bow&&ranged?smooth5(-.5,1.5,delta)*(1-smooth5(2,6,delta))*.83:0)
 material.uniforms.spark.value=clamp((p.flash||0)/8,0,.7)
 material.uniforms.tone.value=p.dir
}

