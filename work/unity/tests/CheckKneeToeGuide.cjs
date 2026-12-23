'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const src=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/FightMotion.cs'),'utf8');
for(const p of ['var guide=KneeToeGuide(forward,axis,lean)','KneeToeGuide(Vector3 toe,Vector3 axis,float lean)','float forwardTrust=Ramp(-.05f,.35f,Vector3.Dot(toe,Vector3.right))','float projectionTrust=Ramp(.006f,.09f,projected.sqrMagnitude)','Vector3.Lerp(facing,projected.normalized,lean*trust)','pole=BendDirection(pole,axis,side==0?take.knee:take.backKnee)'])assert.ok(src.includes(p),p);
const dot=(a,b)=>a.reduce((r,v,i)=>r+v*b[i],0),mul=(a,n)=>a.map(v=>v*n),sub=(a,b)=>a.map((v,i)=>v-b[i]),length=a=>Math.sqrt(dot(a,a)),unit=a=>length(a)>1e-8?mul(a,1/length(a)):[0,0,0],project=(a,b)=>sub(a,mul(b,dot(a,b))),lerp=(a,b,t)=>a.map((v,i)=>v+(b[i]-v)*t),ramp=(a,b,v)=>{let t=Math.min(1,Math.max(0,(v-a)/(b-a)));return t*t*(3-2*t)},near=(a,b)=>assert.ok(length(sub(a,b))<1e-9);
function guide(toe,axis,lean){let facing=project([1,0,0],axis),full=dot(toe,toe);toe=[toe[0],0,toe[2]];let h=dot(toe,toe)/Math.max(1e-8,full);if(h<.015||dot(toe,toe)<1e-8)return facing;toe=unit(toe);let f=ramp(-.05,.35,toe[0]),p=project(toe,axis),trust=ramp(.015,.18,h)*f*ramp(.006,.09,dot(p,p));return trust<=0?facing:lerp(facing,unit(p),lean*trust)}
let cases=0,normal=0,reversed=0,vertical=0,parallel=0;
for(let pitch=-90;pitch<=90;pitch+=10)for(let roll=-180;roll<=180;roll+=15){
 let a=pitch*Math.PI/180,b=roll*Math.PI/180,axis=[Math.cos(a)*Math.cos(b),Math.sin(a),Math.cos(a)*Math.sin(b)];
 let facing=project([1,0,0],axis);
 for(let yaw=-180;yaw<=180;yaw+=5)for(let tilt of [0,.2,.6,1.5,1.57]){
 let t=yaw*Math.PI/180,toe=[Math.cos(t)*Math.cos(tilt),Math.sin(tilt),Math.sin(t)*Math.cos(tilt)],h=toe[0]**2+toe[2]**2,flat=unit([toe[0],0,toe[2]]),p=project(flat,axis);
 for(let lean of [0,.25,.5,1]){
 const v=guide(toe,axis,lean);assert.ok(v.every(Number.isFinite));assert.ok(Math.abs(dot(v,axis))<1e-8);assert.ok(length(v)<=1+1e-8);
 if(lean===0)near(v,facing);
 if(flat[0]<=-.05){near(v,facing);reversed++}
 if(h<.015){near(v,facing);vertical++}
 if(dot(p,p)<=.006){near(v,facing);parallel++}
 if(h>=.18&&flat[0]>=.35&&dot(p,p)>=.09){near(v,lerp(facing,unit(p),lean));normal++}cases++;
 }}
}
console.log('Knee toe guide:',cases,'cases;',normal,'ordinary unchanged,',reversed,'reversed rejected,',vertical,'vertical rejected,',parallel,'near-parallel rejected. Unity pose validation required.');
