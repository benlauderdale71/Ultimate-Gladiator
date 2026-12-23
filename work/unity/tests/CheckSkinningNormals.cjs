'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/FighterView.cs'),'utf8');
for(const p of [
 'static Vector3 SkinNormal(Matrix4x4 m,Vector3 n)',
 'Vector3.Cross(b,c)','Vector3.Cross(c,a)','Vector3.Cross(a,b)',
 'float determinant=Vector3.Dot(a,x)','if(Mathf.Abs(determinant)<1e-6f)return PoseNormal',
 'if(determinant<0)transformed=-transformed','return PoseNormal(transformed,n)',
 'if(weights[j]==255){m=a;rigid=true;break;}','points[i]=m.MultiplyPoint3x4(shape[i])',
 'normals[i]=rigid?PoseNormal(m.MultiplyVector(normal[i]),normal[i]):SkinNormal(m,normal[i])'
])assert.ok(source.includes(p),'Missing skin normal invariant: '+p);
const dot=(a,b)=>a.reduce((n,v,i)=>n+v*b[i],0),norm=a=>Math.sqrt(dot(a,a)),mul=(a,k)=>a.map(x=>x*k);
const add=(a,b)=>a.map((x,i)=>x+b[i]),unit=a=>mul(a,1/norm(a));
const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const mv=(m,v)=>add(add(mul(m[0],v[0]),mul(m[1],v[1])),mul(m[2],v[2]));
const safe=(v,f)=>norm(v)>1e-5?unit(v):norm(f)>1e-5?unit(f):[0,1,0];
let cases=0,corrected=0,reflections=0,singular=0;
for(const sx of [-1.2,-1,-.2,0,.2,1,1.4])for(const sy of [.25,.5,1,1.5])for(const sz of [0,.35,.8,1,2])for(const shear of [-.5,0,.2,.7]){
 const m=[[sx,0,0],[shear,sy,0],[.1,shear*.5,sz]],a=m[0],b=m[1],c=m[2];
 const x=cross(b,c),y=cross(c,a),z=cross(a,b),det=dot(a,x);
 for(const n0 of [[1,0,0],[0,1,0],[0,0,1],[1,1,1],[-1,2,.5],[.7,-.3,1]]){
  const n=unit(n0),old=safe(mv(m,n),n);
  let now;
  if(Math.abs(det)<1e-6){now=old;singular++}
  else{
   now=safe(mul(mv([x,y,z],n),det<0?-1:1),n);
   const tangent=unit(cross(n,Math.abs(n[0])<.8?[1,0,0]:[0,1,0]));
   const bitangent=cross(n,tangent);
   for(const t of [tangent,bitangent]){
    assert.ok(Math.abs(dot(now,mv(m,t)))<1e-9);
    if(Math.abs(dot(old,mv(m,t)))>1e-5)corrected++;
   }
   if(det<0)reflections++;
  }
  assert.ok(now.every(Number.isFinite)&&Math.abs(norm(now)-1)<1e-10);cases++;
 }
}
assert.ok(singular&&reflections&&corrected);
console.log(`Skinning normals: ${cases} matrix/normal combinations, ${corrected} old nonperpendicular tangent comparisons corrected, ${reflections} reflected cases, ${singular} singular fallbacks; all pass. Unity visual/performance validation required.`);
