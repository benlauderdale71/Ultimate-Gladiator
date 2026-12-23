'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/PerformanceRig.cs'),'utf8');
for(const p of [
 'static Vector3 SleeveRadius(Vector3 a,Vector3 b,float t)',
 'Vector3.LerpUnclamped(a,b,t)','Mathf.LerpUnclamped(a.magnitude,b.magnitude,t)',
 'Mathf.Clamp(expected/Mathf.Max(.00001f,radial.magnitude),1,1.18f)',
 'SleeveRadius(rows[a.row].MultiplyVector(a.radial),rows[a.row+1].MultiplyVector(a.radial),a.frac)',
 'Vector3 goal=center+radial*(1+a.swell*flex)',
 'Vector3 center=elbow+(a.s<0?upper:lower)*a.s+(v-u)*a.curve',
 'normals[a.i]=Vector3.LerpUnclamped(normals[a.i],rotation.MultiplyVector(a.normal),a.weight)'
])assert.ok(source.includes(p),'Missing sleeve radius invariant: '+p);
const clamp=(x,a,b)=>Math.min(b,Math.max(a,x)),norm=a=>Math.hypot(...a);
let cases=0,endpoint=0,repaired=0,limited=0,unchanged=0;
for(const radiusA of [.001,.005,.02,.04,.07,.12,.2])for(const radiusB of [.001,.005,.02,.04,.07,.12,.2])
 for(let degrees=0;degrees<=180;degrees+=5)for(let i=0;i<=40;i++){
  const theta=degrees*Math.PI/180,t=i/40,a=[radiusA,0,0],b=[radiusB*Math.cos(theta),radiusB*Math.sin(theta),0];
  const radial=a.map((x,j)=>x+(b[j]-x)*t),raw=norm(radial),expected=radiusA+(radiusB-radiusA)*t;
  const gain=clamp(expected/Math.max(.00001,raw),1,1.18),result=raw*gain;
  assert.ok(Number.isFinite(result)&&result>=raw-1e-12&&result<=raw*1.18+1e-12&&result<=expected+1e-12);
  if(i===0||i===40){assert.ok(Math.abs(result-expected)<1e-10);endpoint++}
  if(degrees===0){assert.ok(Math.abs(result-raw)<1e-10);unchanged++}
  if(result>raw+1e-8)repaired++;
  if(gain===1.18)limited++;
  cases++;
 }
assert.ok(repaired&&limited);
console.log(`Sleeve radius: ${cases} rotational cross-section cases, ${endpoint} preserved endpoint sizes, ${unchanged} collinear cases unchanged, ${repaired} partially restored radii, ${limited} bounded gains; all pass. Unity visual validation required.`);
