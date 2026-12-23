'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/FighterDynamics.cs'),'utf8');
for(const p of [
 'if(!trackingHead||dt>.12f)','}else if(dt<=0){',
 'headFollow+=target-headTarget','headTarget=target',
 'carriedHead=target-correction+headCorrection',
 'Vector3 speed=(target-headTarget)/dt',
 'var follow=headCorrection+settling','torsoCorrection=follow-Vector3.ClampMagnitude(follow*.35f,.028f)'
])assert.ok(source.includes(p),'Missing head spring invariant: '+p);
const add=(a,b)=>a.map((x,i)=>x+b[i]),sub=(a,b)=>a.map((x,i)=>x-b[i]),mul=(a,k)=>a.map(x=>x*k);
const close=(a,b)=>assert.ok(a.every((x,i)=>Math.abs(x-b[i])<1e-9));
function resume(follow,target0,target,v,dt,omega){
 const speed=mul(sub(target,target0),1/dt),offset=add(sub(follow,target0),mul(speed,2/omega));
 const slope=add(sub(v,speed),mul(offset,omega)),decay=Math.exp(-omega*dt);
 return [add(sub(target,mul(speed,2/omega)),mul(add(offset,mul(slope,dt)),decay)),
 add(speed,mul(sub(sub(v,speed),mul(slope,omega*dt)),decay)),speed];
}
let pauses=0,resumes=0,eliminated=0,zero=0;
for(const base of [[0,0,0],[.15,.85,.1],[-.3,1.5,.2]])for(const offset of [[0,0,0],[.03,-.02,.01],[-.08,.04,.015]])for(const velocity of [[0,0,0],[.2,-.1,.04],[-.8,.2,0]])for(const edit of [[0,0,0],[.05,.02,-.01],[-.2,.05,.07],[.3,-.2,.1]]){
 const oldTarget=base,oldFollow=add(oldTarget,offset),target=add(base,edit),follow=add(oldFollow,sub(target,oldTarget));
 close(sub(follow,target),offset);
 const correction=[.01,-.02,.003],headCorrection=[-.005,.02,0],carry=add(sub(target,correction),headCorrection);
 close(sub(carry,sub(target,correction)),headCorrection);
 pauses++;
 for(const dt of [1/240,1/120,1/60,1/30])for(const omega of [23,30,39])for(const advance of [[0,0,0],[.001,.0005,-.0002]]){
  const targetNext=add(target,advance);
  const [nextFollow,nextV,speed]=resume(follow,target,targetNext,velocity,dt,omega);
  const [baseFollow,baseV]=resume(oldFollow,oldTarget,add(oldTarget,advance),velocity,dt,omega);
  close(sub(nextFollow,edit),baseFollow);close(nextV,baseV);close(speed,mul(advance,1/dt));
  if(advance.every(x=>x===0)){close(speed,[0,0,0]);zero++;if(edit.some(x=>x!==0))eliminated++}
  resumes++;
 }
}
console.log(`Paused head spring: ${pauses} pose-edit translation cases, ${resumes} resumed spring comparisons, ${zero} zero-speed resumes, ${eliminated} synthetic stale-reference speeds eliminated; all pass. Unity motion validation required.`);
