'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const src=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/FightMotion.cs'),'utf8');
const rig=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/PerformanceRig.cs'),'utf8');
for(const q of ['IndependentAxes(up,forward)','IndependentAxes(right,up)','IndependentAxes(forward,right)','Quaternion.Dot(fallback,fallback)>.9f?fallback:Quaternion.identity','Vector3.Cross(right.normalized,up.normalized)','Vector3.Cross(forward.normalized,right.normalized)'])assert.ok(src.includes(q),q);
for(const q of ['Orientation(dst,Quaternion.identity)','Orientation(src,end)','Orientation(dst,start)','Orientation(m,gripRotation[i])','Orientation(gun,level)'])assert.ok(rig.includes(q),q);
const dot=(a,b)=>a.reduce((s,x,i)=>s+x*b[i],0),cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],mul=(a,s)=>a.map(x=>x*s),norm=a=>Math.sqrt(dot(a,a)),unit=a=>mul(a,1/norm(a)),near=(a,b)=>assert.ok(norm(a.map((v,i)=>v-b[i]))<1e-8),ind=(a,b)=>dot(a,a)>1e-8&&dot(b,b)>1e-8&&dot(cross(a,b),cross(a,b))>1e-6*dot(a,a)*dot(b,b);
const look=(f,u)=>{f=unit(f);const r=unit(cross(u,f));return [r,cross(f,r),f]};
function orientation(r,u,f,last){if(ind(u,f))return look(f,u);if(ind(r,u))return look(cross(r,u),u);if(ind(f,r))return look(f,cross(f,r));return last}
let checks=0;
for(let yaw=-180;yaw<=180;yaw+=5)for(let pitch=-90;pitch<=90;pitch+=5){
 const a=yaw*Math.PI/180,b=pitch*Math.PI/180,f=[Math.sin(a)*Math.cos(b),Math.sin(b),Math.cos(a)*Math.cos(b)],r=[Math.cos(a),0,-Math.sin(a)],u=cross(f,r);
 const basis=[r,u,f],zero=[0,0,0],prior=basis;
 for(const scale of [.0002,.1,1,10]){
 const R=mul(r,scale),U=mul(u,scale),F=mul(f,scale);
 for(const v of [[R,U,F],[R,U,zero],[R,zero,F],[zero,U,F],[zero,zero,F],[zero,zero,zero]]){
 const out=orientation(...v,prior);for(let j=0;j<3;j++)near(out[j],basis[j]);near(cross(out[0],out[1]),out[2]);checks++;
 }}
}
console.log('Orientation fallback:',checks,'normal / missing-axis / fully degenerate frame checks pass; Unity rig verification remains required.');
