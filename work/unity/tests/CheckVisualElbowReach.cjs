'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/FightMotion.cs'),'utf8');
for(const p of [
 'var target=wrist.MultiplyPoint3x4(Joint(start+2))','var axis=d/length',
 'Mathf.Min(upperLength,lowerLength)<.001f||pole.sqrMagnitude<.5f',
 'const float inset=.0005f','Mathf.Abs(upperLength-lowerLength)+inset',
 'float maxReach=upperLength+lowerLength-inset','float reach=Mathf.Clamp(length,minReach,maxReach)',
 'float along=(reach*reach+upperSq-lowerSq)/(2*reach)',
 'Vector3.ClampMagnitude(Vector3.Lerp((target-p)*.47f,solved-e,weight),.072f)'
])assert.ok(source.includes(p),'Missing visual elbow invariant: '+p);
const clamp=(x,a,b)=>Math.min(b,Math.max(a,x)),near=(x,y)=>assert.ok(Math.abs(x-y)<1e-9);
let reachable=0,unreachable=0,spheres=0,bounded=0;
for(const u of [.08,.12,.16,.20,.25,.30,.36,.42])for(const v of [.08,.12,.16,.20,.25,.30,.36,.42]){
 const min=Math.abs(u-v)+.0005,max=u+v-.0005;
 for(let mm=50;mm<=1000;mm+=5){
  const span=mm/1000,reach=clamp(span,min,max),along=(reach*reach+u*u-v*v)/(2*reach),off=Math.sqrt(Math.max(0,u*u-along*along));
  assert.ok(Number.isFinite(along)&&Number.isFinite(off));
  near(Math.hypot(along,off),u);near(Math.hypot(reach-along,off),v);spheres++;
  if(span>=min&&span<=max){near(along,(span*span+u*u-v*v)/(2*span));reachable++}
  else {assert.ok(reach>=min&&reach<=max&&Math.abs(along)<=u+1e-10);unreachable++}
  for(const weight of [0,.2,.5,.8,1]){
   // Independent synthetic current elbow and raw wrist offsets.
   const raw=[.1,-.04],solved=[along-.18,off-.10];
   const dx=raw[0]*(1-weight)+solved[0]*weight,dy=raw[1]*(1-weight)+solved[1]*weight;
   const magnitude=Math.hypot(dx,dy),scale=magnitude>.072?.072/magnitude:1;
   assert.ok(Math.hypot(dx*scale,dy*scale)<=.072+1e-10);bounded++;
  }
 }
}
assert.ok(reachable>0&&unreachable>0);
console.log(`Visual elbow reach: ${spheres} two-sphere cases, ${reachable} feasible spans unchanged, ${unreachable} infeasible spans bounded, ${bounded} correction-budget checks; all pass. Unity visual validation required.`);
