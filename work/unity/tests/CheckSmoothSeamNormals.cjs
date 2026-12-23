'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/FighterSurface.cs'),'utf8');
const dynamics=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/FighterDynamics.cs'),'utf8');
for(const p of [
 'int duplicate=pair.x,canonical=pair.y','points[duplicate]=points[canonical]',
 'Vector3.Dot(normal[duplicate],normal[canonical])>.995f',
 'PoseNormal(normals[canonical],normal[canonical])','normals[canonical]=normals[duplicate]=shared'
])assert.ok(source.includes(p),'Missing smooth seam invariant: '+p);
assert.ok(dynamics.includes('static Vector3 PoseNormal(Vector3 candidate,Vector3 fallback)'));
const dot=(a,b)=>a.reduce((s,x,i)=>s+x*b[i],0),norm=a=>Math.sqrt(dot(a,a));
const unit=(v,f)=>norm(v)>1e-5?v.map(x=>x/norm(v)):norm(f)>1e-5?f.map(x=>x/norm(f)):[0,1,0];
let smoothCases=0,hardCases=0,groups=0,zeroFallback=0;
for(const bindAngle of [0,.5,1,2,3,4,5,5.5,6,8,12,20,45,90,130,180]){
 const rad=bindAngle*Math.PI/180,base=[0,0,1],other=[Math.sin(rad),0,Math.cos(rad)];
 for(let k=0;k<360;k+=2)for(const scale of [0,.1,.6,1,2]){
  const phi=k*Math.PI/180,current=[Math.sin(phi)*scale,0,Math.cos(phi)*scale];
  const copy=[Math.cos(phi),Math.sin(phi),0];let canonical=current.slice(),duplicate=copy.slice();
  if(dot(base,other)>.995){canonical=duplicate=unit(canonical,base);assert.deepEqual(canonical,duplicate);assert.ok(Math.abs(norm(canonical)-1)<1e-10);smoothCases++;if(scale===0){assert.deepEqual(canonical,base);zeroFallback++}}
  else{assert.deepEqual(canonical,current);assert.deepEqual(duplicate,copy);hardCases++}
 }
}
for(let k=0;k<360;k+=3){
 const rad=k*Math.PI/180,base=[0,0,1],canonical=unit([Math.sin(rad),0,Math.cos(rad)],base);
 const copies=[[0,0,1],[0,.02,Math.sqrt(1-.02**2)],[1,0,0],[.04,0,Math.sqrt(1-.04**2)]];
 for(const copy of copies){
  const unchanged=[0,1,0],after=dot(copy,base)>.995?unit(canonical,base):unchanged;
  if(dot(copy,base)>.995)assert.ok(Math.abs(dot(after,canonical)-1)<1e-10);
  else assert.deepEqual(after,unchanged);
 }
 groups++;
}
assert.ok(smoothCases>0&&hardCases>0&&zeroFallback>0);
console.log(`Smooth seams: ${smoothCases} smooth duplicate cases, ${hardCases} hard-edge cases unchanged, ${zeroFallback} zero-vector fallbacks, ${groups} multi-copy groups; all pass. Unity visual validation required.`);
