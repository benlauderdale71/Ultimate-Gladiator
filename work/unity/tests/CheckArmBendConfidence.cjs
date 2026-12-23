'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const src=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/FightMotion.cs'),'utf8');
const arm=src.slice(src.indexOf('Vector3 SolveArm'),src.indexOf('readonly struct',src.indexOf('Vector3 SolveArm'))>0?src.indexOf('readonly struct',src.indexOf('Vector3 SolveArm')):src.indexOf('readonly Support[]',src.indexOf('Vector3 SolveArm')));
assert.ok(arm.indexOf('pole=Vector3.ProjectOnPlane(pole,axis);')<arm.indexOf('float weight=Ramp(.008f,.042f,pole.magnitude);'));
assert.ok(arm.indexOf('float weight=Ramp(.008f,.042f,pole.magnitude);')<arm.indexOf('pole=pole.normalized;'));
assert.ok(arm.includes('Vector3.ClampMagnitude(Vector3.Lerp((target-p)*.47f,solved-e,weight),.072f)'));
const smooth=x=>{let t=Math.max(0,Math.min(1,(x-.008)/(.042-.008)));return t*t*(3-2*t)};
let cases=0,weak=0,ordinary=0,unchanged=0;
for(let mm=0;mm<=150;mm++)for(let deg=0;deg<=180;deg+=.25){
 const r=mm/1000,a=deg*Math.PI/180,p=Math.abs(r*Math.sin(a));
 const prior=smooth(r),current=smooth(p);
 assert.ok(current>=0&&current<=prior+1e-12);
 if(p<=.008){assert.equal(current,0);weak++}
 if(p>=.042){assert.equal(current,1);ordinary++}
 if(deg===90){assert.ok(Math.abs(prior-current)<1e-12);unchanged++}
 cases++;
}
console.log('Arm bend confidence:',cases,'cases,',weak,'weak projections suppressed,',ordinary,'strong projections unchanged,',unchanged,'perpendicular cases preserved. No Unity runtime claim.');
