// All secondary animation lives outside combat simulation. Its only outputs
// are bone transforms, surface positions and expressions on this instance.
function forgeWarrior(H,id){
 H.setPalette(warriorTheme(id))
 const r=buildRawRig(H,id)
 if(typeof setupMuscle==='function')setupMuscle(H,r)
 if(typeof setupFace==='function')setupFace(H,r)
 if(typeof setupHair==='function')setupHair(H,r)
 if(typeof setupCloth==='function')setupCloth(H,r)
 setupThrow(H,r)
 return r
}
function poseRig(H,r,p,foe){
 const actor=p.actorRef||p,time=t+(p.phaseOffset||0)
 const reset=r.secondaryActor!==actor
 const dt=reset?1:clamp(time-r.secondaryTick,0,6)
 r.secondaryTick=time;r.secondaryActor=actor
 poseRawRig(H,r,p,foe)
 tickGrip10(H,r)
 const a=p.atk
 let effort=p.block?.36:p.dash?.61:p.move?.19:0
 if(a)for(const beat of a.beats){
   const lead=beat-a.age
   effort=Math.max(effort,smooth5(lead>0?10:13,0,Math.abs(lead))*(a.kind==='a'?.74:1))
 }
 const prev=r.effort??0
 r.effort=reset?effort:mix5(prev,effort,1-Math.pow(prev<effort?.47:.81,dt))
 const clock=(p.stepClock||0)*.005+time*(.045+(r.id%5)*.002)+r.id
 const hurt=r.m?.hurt??0
 if(r.hero9?.mesh.visible&&!originals9.has(r.id)){
  // The hidden variant need not simulate thousands of separate skin,
  // hair and skirt vertices. Detailed muscles are evaluated in the fit.
  return
 }
 if(typeof tickMuscle==='function')tickMuscle(H,r,p,dt,clock,r.effort,hurt)
 if(typeof tickFace==='function')tickFace(H,r,p,dt,clock,r.effort,hurt)
 if(typeof tickHair==='function')tickHair(H,r,p,dt,clock,r.effort,hurt)
 if(typeof tickCloth==='function')tickCloth(H,r,p,dt,clock,r.effort,hurt)
}
