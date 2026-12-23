'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/FightMotion.cs'),'utf8');
for(const p of [
 'Vector3 h=hip+Pelvis(side),d=ankle+f.ankle-h','if(len<.03f){f.knee=Vector3.zero;return;}',
 'Mathf.Min(thighLength,shinLength)<.001f||pole.sqrMagnitude<.5f',
 'float minReach=Mathf.Abs(thighLength-shinLength)+inset',
 'float maxReach=thighLength+shinLength-inset',
 'float reach=Mathf.Clamp(len,minReach,maxReach)','float along=(reach*reach+u-v)/(2*reach)',
 'f.knee=Vector3.ClampMagnitude(target-knee,.137f)',
 'f.ankle.x=travel;f.ankle.z=f.anchorZ-depth','f.ankle.y=Mathf.Max(f.ankle.y,Mathf.Clamp(-lift,-.024f,.036f))'
])assert.ok(source.includes(p),'Missing visual knee invariant: '+p);
const clamp=(x,a,b)=>Math.min(b,Math.max(a,x)),near=(a,b)=>assert.ok(Math.abs(a-b)<1e-9);
let knees=0,valid=0,invalid=0,bounded=0;
for(const thigh of [.15,.24,.30,.36,.42,.48,.55,.62])for(const shin of [.15,.24,.30,.36,.42,.48,.55,.62]){
 const min=Math.abs(thigh-shin)+.0005,max=thigh+shin-.0005;
 for(let mm=30;mm<=1500;mm+=5){
  const len=mm/1000,reach=clamp(len,min,max),along=(reach*reach+thigh*thigh-shin*shin)/(2*reach);
  const bend=Math.sqrt(Math.max(0,thigh*thigh-along*along));
  assert.ok(Number.isFinite(along)&&Number.isFinite(bend));
  near(Math.hypot(along,bend),thigh);
  near(Math.hypot(reach-along,bend),shin);
  if(len>=min&&len<=max){near(along,(len*len+thigh*thigh-shin*shin)/(2*len));valid++}
  else {assert.ok(reach>=min&&reach<=max&&Math.abs(along)<=thigh+1e-10);invalid++}
  knees++;
  for(const kx of [-.15,0,.25,.5])for(const ky of [0,.12,.3]){
   const dx=along-kx,dy=bend-ky,norm=Math.hypot(dx,dy),w=norm>.137?.137/norm:1;
   assert.ok(Math.hypot(dx*w,dy*w)<=.137+1e-10);bounded++;
  }
 }
}
assert.ok(valid&&invalid);
console.log(`Visual knee reach: ${knees} two-sphere cases, ${valid} feasible spans unchanged, ${invalid} infeasible spans bounded, ${bounded} correction-budget checks; all pass. Unity visual validation required.`);
