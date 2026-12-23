'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/FighterFibres.cs'),'utf8');
for(const p of [
 'if(!trackingHair||!engaged||dt>.1f||step.sqrMagnitude>.0225f)',
 'if(dt<=0)return','hairDrift-=step/count','hairSpeed-=(hairDrift*414+hairSpeed*26)*h',
 'const float limit=.048f','hairDrift=outward*limit','float escape=Vector3.Dot(hairSpeed,outward)',
 'if(escape>0)hairSpeed-=outward*escape'
])assert.ok(source.includes(p),'Missing hair motion invariant: '+p);
const add=(a,b)=>a.map((x,i)=>x+b[i]),sub=(a,b)=>a.map((x,i)=>x-b[i]),mul=(a,k)=>a.map(x=>x*k),dot=(a,b)=>a.reduce((n,x,i)=>n+x*b[i],0),norm=a=>Math.sqrt(dot(a,a));
let frames=0,substeps=0,clamped=0,pauseCases=0,resetCases=0,escapeCases=0;
class Hair{
 constructor(){this.tracking=false;this.root=[0,0,0];this.d=[0,0,0];this.v=[0,0,0]}
 step(root,dt,engaged){
  const step=sub(root,this.root);this.root=root;frames++;
  if(!this.tracking||!engaged||dt>.1||dot(step,step)>.0225){
   this.tracking=engaged;this.d=[0,0,0];this.v=[0,0,0];resetCases++;
   assert.equal(norm(this.d)+norm(this.v),0);return;
  }
  if(dt<=0){const d=this.d.slice(),v=this.v.slice();assert.deepEqual(this.d,d);assert.deepEqual(this.v,v);pauseCases++;return}
  const count=Math.ceil(dt*120),h=dt/count;
  for(let k=0;k<count;k++){
   this.d=sub(this.d,mul(step,1/count));
   this.v=sub(this.v,mul(add(mul(this.d,414),mul(this.v,26)),h));
   this.d=add(this.d,mul(this.v,h));substeps++;
  }
  if(norm(this.d)>.048){
   const outward=mul(this.d,1/norm(this.d));this.d=mul(outward,.048);clamped++;
   const escape=dot(this.v,outward);
   if(escape>0){this.v=sub(this.v,mul(outward,escape));escapeCases++}
   assert.ok(dot(this.v,outward)<=1e-10);
  }
  assert.ok(norm(this.d)<=.048+1e-10&&this.d.concat(this.v).every(Number.isFinite));
 }
}
for(const dt of [1/30,1/60,1/90,1/120,1/144])for(const amp of [.015,.075,.22]){
 const h=new Hair();
 for(let i=0;i<500;i++){
  const t=i*dt,root=[amp*Math.sin(t*11),amp*.4*Math.cos(t*7),amp*.7*Math.sin(t*13)];
  if(i===300) root[0]+=1;
  let delta=i%37===0?0:i%89===0?-.001:i===220?.2:dt;
  const beforeD=h.d.slice(),beforeV=h.v.slice(),beforeTracking=h.tracking,step=sub(root,h.root);
  h.step(root,delta,i!==160);
  if(delta<=0&&beforeTracking&&i!==160&&dot(step,step)<=.0225){
    assert.deepEqual(h.d,beforeD);assert.deepEqual(h.v,beforeV);
  }
 }
}
// Directly exercise the outward-velocity projection with a finite, over-limit free-end state.
for(const v of [1.5,2,3]){
 const h=new Hair();h.tracking=true;h.d=[.046,0,0];h.v=[v,.2,0];
 h.step([0,0,0],1/120,true);
 assert.ok(norm(h.d)<=.048+1e-10&&dot(h.v,h.d)<=1e-10);
}
assert.ok(clamped>0&&escapeCases>0&&pauseCases>0);
console.log(`Hair follow: ${frames} frames, ${substeps} spring substeps, ${clamped} drift clamps, ${escapeCases} outward corrections, ${pauseCases} preserved pauses, ${resetCases} resets; all pass. Unity visual validation required.`);
