'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/ShoulderGuard.cs'),'utf8');
for(const p of [
 'static Vector3 UnitOr(Vector3 value,Vector3 prior,Vector3 fallback)',
 'if(value.sqrMagnitude>1e-8f)return value.normalized',
 'static Vector3 PlaneOr(Vector3 value,Vector3 prior,Vector3 normal)',
 'if(projected.sqrMagnitude>1e-8f)return projected.normalized',
 'across[k]=UnitOr(back-front,across[k],Vector3.forward)',
 'axes[k]=PlaneOr(along,axes[k],across[k])',
 'var z=UnitOr(Vector3.Lerp(across[a],across[a+1],t),across[near],Vector3.forward)',
 'var x=PlaneOr(Vector3.Lerp(axes[a],axes[a+1],t),axes[near],z)'
])assert.ok(source.includes(p),'Missing shoulder frame invariant: '+p);
const dot=(a,b)=>a.reduce((n,x,i)=>n+x*b[i],0),norm=a=>Math.sqrt(dot(a,a)),mul=(a,k)=>a.map(x=>x*k),sub=(a,b)=>a.map((x,i)=>x-b[i]),unit=a=>mul(a,1/norm(a));
const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],project=(a,n)=>sub(a,mul(n,dot(a,n)));
const unitOr=(a,b,f)=>dot(a,a)>1e-8?unit(a):dot(b,b)>1e-8?unit(b):f;
let frames=0,axisFallbacks=0,spanFallbacks=0,unchanged=0;
const vectors=[];
for(let i=-1;i<=1;i++)for(let j=-1;j<=1;j++)for(let k=-1;k<=1;k++)vectors.push([i,j,k]);
vectors.push([0,0,1e-6],[1e-6,0,0]);
for(const value of vectors)for(const prior of vectors)for(const along of vectors){
 const z=unitOr(value,prior,[0,0,1]);
 const projected=project(along,z);
 const prev=project(prior,z);
 const reference=Math.abs(z[0])<.8?[1,0,0]:[0,1,0];
 const fallback=unit(project(reference,z));
 const x=unitOr(projected,prev,fallback),y=cross(z,x);
 for(const v of [x,y,z])assert.ok(v.every(Number.isFinite)&&Math.abs(norm(v)-1)<1e-10);
 assert.ok(Math.abs(dot(x,z))<1e-10&&Math.abs(dot(x,y))<1e-10&&Math.abs(dot(y,z))<1e-10);
 if(dot(value,value)<=1e-8)spanFallbacks++;
 if(dot(projected,projected)<=1e-8)axisFallbacks++;
 if(dot(value,value)>1e-8&&dot(projected,projected)>1e-8){assert.ok(dot(unit(value),z)>1-1e-10&&dot(unit(projected),x)>1-1e-10);unchanged++}
 frames++;
}
assert.ok(axisFallbacks&&spanFallbacks&&unchanged);
console.log(`Shoulder plates: ${frames} orthonormal display frames, ${spanFallbacks} collapsed-span fallbacks, ${axisFallbacks} collinear-axis fallbacks, ${unchanged} nondegenerate frames unchanged; all pass. Unity visual validation required.`);
