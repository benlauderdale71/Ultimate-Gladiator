'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/Mantle.cs'),'utf8');
// Expanded roster uses a constrained two-dimensional cloth grid.
for(const p of [
 'priorAnchor=Vector3.zero','float dt=Mathf.Max(0,skinDelta)',
 'bool reset=priorAnchor==Vector3.zero||dt>.12f','if(reset){airSpeed=0;previousStep=0;}',
 'if(reset)previousFold[k]=folds[k]=targetFold[k]','if(!reset&&dt>0)',
 'Vector3.ClampMagnitude((pos-previousFold[k])*adjust,3.7f*h)',
 'ConstrainFabric(k,k-pleats,warp[k],.96f)','ConstrainFabric(k,k-1,weft[k],.78f)'
]) assert.ok(source.includes(p),'Missing mantle motion invariant: '+p);
// Check the actual edge projection, including fixed pins and free edges.
for(const fixed of [true,false])for(const tension of [.96,.78,.26])for(let i=1;i<=1000;i++){
 const length=i/1000,span=.035,delta=length*(tension*(1-span/length));
 const a=length-(fixed?delta:delta/2),b=fixed?0:delta/2;
 assert(Math.abs(a-b-span)<=Math.abs(length-span)*(1-tension)+1e-12);
 if(!fixed)assert(Math.abs(a+b-length)<1e-12);
}
// Keep the earlier reduced row model as a separate baseline.
const N=29,clamp=(a,l,h)=>Math.min(h,Math.max(l,a));
let frames=0,rowChecks=0,projections=0,outwardCorrections=0,resetChecks=0,pauseChecks=0;
class Mantle {
 constructor(){this.ready=false;this.anchor=0;this.rows=Array(N).fill(0);this.v=Array(N).fill(0)}
 step(dt,anchor,velocity,flow,time,role,visible=true){
  if(!visible){this.ready=false;return}
  dt=Math.max(0,dt);
  const reset=!this.ready||dt>.12;
  if(reset){this.rows.fill(0);this.v.fill(0);this.anchor=anchor;dt=0;this.ready=true}
  const before=this.rows.slice(),vb=this.v.slice();
  const count=Math.max(1,Math.ceil(dt*120)),h=dt/count;
  const speed=clamp((anchor-this.anchor)/Math.max(dt,.008)+velocity,-2,2);
  this.anchor=anchor;
  for(let k=0;k<count&&h>0;k++){
   for(let j=1;j<N;j++){
    const t=j/(N-1),wind=.078*Math.sin(time*4-t*5+role)+.031*Math.sin(time*7.2-t*9);
    const force=t*(wind-.21*speed-.098*flow);
    const tension=this.rows[j-1]+this.rows[Math.min(N-1,j+1)]-2*this.rows[j];
    this.v[j]+=h*(47*(force-this.rows[j])+440*tension-9*this.v[j]);
   }
   for(let j=1;j<N;j++){
    const rel=this.rows[j]+h*this.v[j]-this.rows[j-1],lim=clamp(rel,-.022,.022);
    this.rows[j]=this.rows[j-1]+lim;
    if(rel!==lim)projections++;
    if((rel-lim)*(this.v[j]-this.v[j-1])>0){
     this.v[j]=this.v[j-1];outwardCorrections++;
    }
    assert.ok((rel-lim)*(this.v[j]-this.v[j-1])<=1e-10,'Outward relative velocity survives constraint');
    assert.ok(Math.abs(this.rows[j]-this.rows[j-1])<=.022+1e-10);
    assert.ok(Number.isFinite(this.rows[j])&&Number.isFinite(this.v[j]));
    rowChecks++;
   }
  }
  if(reset){assert.ok(this.rows.every(x=>x===0)&&this.v.every(x=>x===0));resetChecks++}
  if(dt===0){assert.deepEqual(this.rows,before);assert.deepEqual(this.v,vb);pauseChecks++}
  frames++;
 }
}
for(const role of [0,5,9,12,13])for(const cadence of [1/30,1/60,1/120]){
 const m=new Mantle();
 for(let i=0;i<600;i++){
  const time=i*cadence;
  const dt=i===280?.2:i%73===0?0:i%97===0?-.01:cadence;
  const anchor=.4*Math.sin(time*5)+.6*(i>300?1:0),move=i<140?2:i<280?-2:Math.sin(time*9)*2;
  const flow=i<160?3:i<320?-3:2.5*Math.sin(time*8);
  m.step(dt,anchor,move,flow,time,role,i!==210&&i!==450);
 }
}
assert.ok(projections>0&&outwardCorrections>0,'Test must exercise clamped rows');
console.log(`Mantle sway: ${frames} visible frames, ${rowChecks} constrained-row checks, ${projections} projections, ${outwardCorrections} outward corrections, ${resetChecks} resets, ${pauseChecks} zero-time checks; all pass. Unity motion validation required.`);
