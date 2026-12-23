'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const src=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/PerformanceRig.cs'),'utf8');
const b=src.slice(src.indexOf('void AlignBoot'),src.indexOf('static Vector3 SleeveRadius'));
for(const x of ['float horizontal=toe.sqrMagnitude/Mathf.Max(1e-8f,forward.sqrMagnitude)','supportWeight*=Ramp(.015f,.18f,horizontal)','toe.Normalize();','supportWeight*=Ramp(-.05f,.35f,Vector3.Dot(toe,Vector3.right))','m.SetColumn(0,q*u*(1+.027f*pad))','float angle=Mathf.DeltaAngle(yaw,desired)*supportWeight','Quaternion.AngleAxis(angle,Vector3.up)'])assert.ok(b.includes(x),x);
const ramp=(a,b,v)=>{let t=Math.min(1,Math.max(0,(v-a)/(b-a)));return t*t*(3-2*t)};
let n=0,reverse=0,normal=0,vertical=0;
for(let yaw=-180;yaw<=180;yaw+=1)for(let pitch=-90;pitch<=90;pitch+=1)for(let weight of [0,.2,.5,.8,1]){
 let y=yaw*Math.PI/180,p=pitch*Math.PI/180,h=Math.cos(p)**2,heading=Math.cos(y),prior=weight*ramp(.015,.18,h),after=prior*ramp(-.05,.35,heading);
 assert.ok(Number.isFinite(after)&&after>=0&&after<=prior+1e-12);
 if(heading<=-.05){assert.equal(after,0);reverse++}
 if(heading>=.35){assert.equal(after,prior);normal++}
 if(h<=.015){assert.equal(after,0);vertical++}
 n++;
}
console.log('Boot heading confidence:',n,'cases;',reverse,'reverse headings rejected;',normal,'forward corrections preserved;',vertical,'vertical rejected. Actual boot orientation unchanged; Unity verification required.');
