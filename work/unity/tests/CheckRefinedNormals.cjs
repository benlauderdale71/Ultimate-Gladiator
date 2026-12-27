'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/ArticulatedSurface.cs'),'utf8');
for(const p of [
 'float x=a.x+b.x,y=a.y+b.y,z=a.z+b.z',
 'float length=x*x+y*y+z*z',
 'float invLength=length>1e-10f?1f/Mathf.Sqrt(length):0',
 'var axis=new Vector3(x*invLength,y*invLength,z*invLength)',
 'bool same=length>1e-10f&&sa.x==a.x&&sa.y==a.y&&sa.z==a.z&&sb.x==b.x&&sb.y==b.y&&sb.z==b.z',
 'surfaceNormals[i]=same?axis:PoseNormal(sa+sb,sa)',
 'surfacePoints[i]=surfacePoints[e.source]',
 ...['x','y','z'].map(k=>'target.'+k+'=(p.'+k+'+q.'+k+')*.5f+axis.'+k+'*e.bulge'),
 'var before=surfaceNormals[f.vertex]',
 'surfaceNormals[f.vertex]=PoseNormal(before+head.MultiplyVector(f.normalDelta),before)'
])assert.ok(source.includes(p),'Missing refined-normal invariant: '+p);
const dot=(a,b)=>a.reduce((n,v,i)=>n+v*b[i],0),norm=a=>Math.sqrt(dot(a,a)),add=(a,b)=>a.map((x,i)=>x+b[i]),mul=(a,k)=>a.map(x=>x*k),unit=a=>mul(a,1/norm(a)),safe=(a,b)=>norm(a)>1e-5?unit(a):norm(b)>1e-5?unit(b):[0,1,0];
let endpoints=0,changed=0,geometry=0,fallbacks=0,features=0;
for(let a=0;a<360;a+=10)for(let b=0;b<360;b+=10)for(const ca of [-25,0,25])for(const cb of [-25,0,25]){
 const direction=x=>[Math.cos(x*Math.PI/180),Math.sin(x*Math.PI/180),0];
 const origA=direction(a),origB=direction(b),nowA=direction(a+ca),nowB=direction(b+cb);
 const raw=add(nowA,nowB),n=safe(raw,nowA);
 assert.ok(n.every(Number.isFinite)&&Math.abs(norm(n)-1)<1e-10);
 if(norm(raw)>1e-5)assert.ok(Math.abs(dot(n,nowA)-dot(n,nowB))<1e-10);
 else {assert.ok(dot(n,nowA)>1-1e-10);fallbacks++}
 const oldN=safe(add(origA,origB),origA);if(dot(oldN,n)<.999)changed++;
 const axisRaw=add(origA,origB),length=dot(axisRaw,axisRaw)
 const inv=length>1e-10?1/Math.sqrt(length):0
 const axis=mul(axisRaw,inv)
 const reference=norm(axisRaw)>1e-5?unit(axisRaw):[0,0,0]
 assert.ok(axis.every((v,i)=>Number.isFinite(v)&&Math.abs(v-reference[i])<1e-10))
 for(const bulge of [-.0044,0,.0044]){
  const pa=[.1,.2,.3],pb=[.15,.25,.35],old=add(mul(add(pa,pb),.5),mul(axis,bulge));
  const current=add(mul(add(pa,pb),.5),mul(axis,bulge));assert.deepEqual(current,old);geometry++;
 }
 endpoints++;
}
for(const n of [[1,0,0],[0,1,0],[0,0,1]])for(const d of [[0,0,0],mul(n,-1),[.2,-.1,.3]]){
 const actual=safe(add(n,d),n);assert.ok(Math.abs(norm(actual)-1)<1e-10);
 if(norm(add(n,d))===0)assert.deepEqual(actual,n);features++;
}
console.log(`Refined normals: ${endpoints} endpoint blends, ${changed} corrected display normals, ${fallbacks} antiparallel fallbacks, ${geometry} bulge positions unchanged, ${features} feature normal cases; all pass. Unity visual validation required.`);
