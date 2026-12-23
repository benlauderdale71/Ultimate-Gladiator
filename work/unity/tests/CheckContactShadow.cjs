'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/BattleArena.cs'),'utf8');
for(const part of [
 'shadowTint=new MaterialPropertyBlock()', 'SetPropertyBlock(shadowTint)',
 'Mathf.Clamp01(opacity)', 'Mathf.Max(0,foot.y)/.21f',
 'if(!active)continue', 'ShadowOpacity(shadow,.72f*weight)',
 'Mathf.Clamp01(Mathf.Max(0,height)/1.15f)',
 '(1.76f+fall)*scale*(1+.60f*spread)', '.195f*(1+.80f*spread)',
 'ShadowOpacity(shadow,Mathf.Lerp(.76f,.14f,spread))'
]) assert.ok(source.includes(part),'Missing shadow invariant: '+part);
const clamp=v=>Math.min(1,Math.max(0,v)),smooth=v=>{const t=clamp(v);return t*t*(3-2*t)};
const body=(h,s,f)=>{const spread=smooth(Math.max(0,h)/1.15);return [(1.76+f)*s*(1+.60*spread),.195*(1+.80*spread),.76-.62*spread]};
const sole=(h,s)=>{const w=1-smooth(Math.max(0,h)/.21);return [.49*s*(1+.25*(1-w)),.058*(1+.40*(1-w)),.72*w]};
const near=(a,b,t=1e-10)=>assert.ok(Math.abs(a-b)<t);
let bodyCases=0,soleCases=0,blendCases=0;
for(const stature of [.6,.8,1,1.2,1.5,2])for(const fall of [0,.2,.5,1]){
 let prev=body(-.1,stature,fall);
 for(let i=-9;i<=200;i++){
  const h=i/100,n=body(h,stature,fall);
  assert.ok(n[0]>=prev[0]-1e-10&&n[1]>=prev[1]-1e-10,'Airborne body shadow must not shrink');
  assert.ok(n[2]<=prev[2]+1e-10&&n[2]>=.14-1e-10&&n[2]<=.76+1e-10);
  assert.ok(n.every(Number.isFinite));
  if(h<=0)near(n[2],.76);
  if(h>=1.15)near(n[2],.14);
  prev=n;bodyCases++;
 }
}
for(const stature of [.6,.8,1,1.2,1.5,2]){
 let prev=sole(-.1,stature);
 for(let i=-9;i<=100;i++){
  const h=i/100,n=sole(h,stature);
  assert.ok(n[0]>=prev[0]-1e-10&&n[1]>=prev[1]-1e-10);
  assert.ok(n[2]<=prev[2]+1e-10&&n[2]>=0&&n[2]<=.72);
  if(h>=.21)near(n[2],0);
  prev=n;soleCases++;
 }
 near(sole(.21,stature)[2],0);
 assert.ok(sole(.21-1e-5,stature)[2]<1e-6);
}
for(let i=0;i<=100;i++){
 const mask=i/100;
 // Same peak radial-profile coverage; compositing two overlapping contacts stays lighter than legacy.
 const old=1-(1-.88*mask)**2,now=1-(1-.76*mask)*(1-.72*mask);
 assert.ok(now<=old+1e-10&&now>=0&&now<=1);
 blendCases++;
}
console.log(`Contact shadow: ${bodyCases} body-lift cases, ${soleCases} sole-height cases, ${blendCases} alpha-overlap cases; all pass. Unity visual validation remains required.`);
