'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const s=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/PerformanceRig.cs'),'utf8');
for(const q of ['if(t<=0||t>=1)return','radial.magnitude>.55f*expected','v0*v1<=0||Mathf.Abs(v0)<.45f||Mathf.Abs(v1)<.45f','var q=Quaternion.SlerpUnclamped(start,end,t)','candidate.magnitude>1.01f*expected','radial=candidate;rotation=restored','RecoverSleeveTwist(rows[a.row],rows[a.row+1],a.frac,a.radial,ref radial,ref rotation)'])assert.ok(s.includes(q),q);
const dot=(a,b)=>a.reduce((s,x,i)=>s+x*b[i],0),norm=a=>Math.sqrt(dot(a,a)),lerp=(a,b,t)=>a.map((x,i)=>(1-t)*x+t*b[i]),scale=(a,n)=>a.map(x=>x*n);
const rot=(theta,p)=>[p[0]*Math.cos(theta)-p[2]*Math.sin(theta),p[1],p[0]*Math.sin(theta)+p[2]*Math.cos(theta)];
const near=(a,b)=>assert.ok(norm(a.map((x,i)=>x-b[i]))<1e-10);
let cases=0,repaired=0,unchanged=0;
for(let i=-180;i<=180;i+=3)for(let j=0;j<=20;j++)for(const ra of [.01,.04,.08,.12])for(const rb of [.01,.04,.08,.12])for(const orient of [0,.2,1,2]){
 const theta=i*Math.PI/180,t=j/20,a=rot(orient,[ra,0,0]),b=rot(orient+theta,[rb,0,0]);
 const expected=ra*(1-t)+rb*t,raw=lerp(a,b,t),gain=Math.min(1.18,Math.max(1,expected/Math.max(.00001,norm(raw))));
 const base=scale(raw,gain);let result=base,n=lerp(rot(orient,[1,0,0]),rot(orient+theta,[1,0,0]),t);
 if(t>0&&t<1&&expected>=.00001&&norm(base)<=.55*expected){
  result=rot(orient+theta*t,[expected,0,0]);n=rot(orient+theta*t,[1,0,0]);
  assert.ok(Math.abs(norm(result)-expected)<1e-10);assert.ok(Math.abs(dot(n,result)-expected)<1e-10);repaired++;
 }else{near(base,result);unchanged++}
 assert.ok(norm(result)<=expected*1.01+1e-10&&result.every(Number.isFinite));cases++;
}
assert.ok(repaired&&unchanged);
console.log('Sleeve twist model:',cases,'cases,',repaired,'severe cases restored,',unchanged,'ordinary cases unchanged. Unity review needed.');
