'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/FighterDynamics.cs'),'utf8');
for(const part of [
 'static Vector3 PoseNormal(Vector3 candidate,Vector3 fallback)',
 'if(lengthSq>1e-10f)return candidate/Mathf.Sqrt(lengthSq)',
 'fallbackSq>1e-10f?fallback/Mathf.Sqrt(fallbackSq):Vector3.up',
 'PoseNormal(Vector3.LerpUnclamped(soleNormal,foot.sweep.MultiplyVector(soleNormal),weight),soleNormal)',
 'normals[i]=PoseNormal(Vector3.LerpUnclamped(n,b,w.x),n)',
 'points[i]=Vector3.LerpUnclamped(p,a,w.x)+lower'
])assert.ok(source.includes(part),'Missing deformation normal invariant: '+part);
const dot=(a,b)=>a.reduce((s,x,i)=>s+x*b[i],0),norm=a=>Math.sqrt(dot(a,a)),scale=(a,s)=>a.map(x=>x*s);
const mix=(a,b,t)=>a.map((x,i)=>x+(b[i]-x)*t);
const unit=(a,f)=>dot(a,a)>1e-10?scale(a,1/norm(a)):dot(f,f)>1e-10?scale(f,1/norm(f)):[0,1,0];
const close=(a,b)=>assert.ok(Math.abs(a-b)<1e-9);
let blends=0,shortened=0,fallbacks=0,downstream=0;
for(const axis of [[1,0,0],[0,1,0],[0,0,1]])for(let deg=-180;deg<=180;deg+=3){
 const theta=deg*Math.PI/180,orth=axis[0]?[0,1,0]:[1,0,0];
 const b=axis.map((x,i)=>x*Math.cos(theta)+orth[i]*Math.sin(theta));
 for(let j=0;j<=100;j++){
  const t=j/100,raw=mix(axis,b,t),fixed=unit(raw,axis);
  close(norm(fixed),1);assert.ok(fixed.every(Number.isFinite));
  if(dot(raw,raw)>1e-10){
   close(dot(fixed,raw)/norm(raw),1);
   if(norm(raw)<.999)shortened++;
  }else{assert.deepEqual(fixed,axis);fallbacks++}
  if(t===0)assert.deepEqual(fixed,axis);
  if(t===1)close(dot(fixed,b),1);
  // Downstream equal-weight interpolation should not favor an adjacent
  // undeformed vertex simply because this input was shortened by blending.
  const neighbor=[0,0,1];
  if(Math.abs(dot(fixed,neighbor))<.99){
   const mid=unit(mix(fixed,neighbor,.5),fixed);
   close(dot(mid,fixed),dot(mid,neighbor));downstream++;
  }
  blends++;
 }
}
assert.deepEqual(unit([0,0,0],[0,0,0]),[0,1,0]);
assert.ok(shortened&&fallbacks&&downstream);
console.log(`Deformed normals: ${blends} rotational blends, ${shortened} shortened old normals repaired, ${fallbacks} antiparallel fallbacks, ${downstream} equal-weight downstream interpolation cases; all pass. Unity visual validation required.`);
