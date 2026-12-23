'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/ArticulatedSurface.cs'),'utf8');
for(const p of [
 'var leftToNormal=left.transpose;var rightToNormal=right.transpose',
 'var leftFromNormal=invLeft.transpose;var rightFromNormal=invRight.transpose',
 'var applied=Vector3.ClampMagnitude(delta,.007f)','surfacePoints[i]+=applied',
 'if(radial>.0001f&&applied.sqrMagnitude>1e-10f)',
 'Mathf.Clamp(Mathf.Sqrt(fitted.x*fitted.x+fitted.y*fitted.y)/radial,.2f,1)',
 'local.x/=actual;local.y/=actual',
 'surfaceNormals[i]=PoseNormal((l?leftFromNormal:rightFromNormal).MultiplyVector(local),before)'
])assert.ok(source.includes(p),'Missing cuff tuck normal invariant: '+p);
const clamp=(x,a,b)=>Math.min(b,Math.max(a,x)),dot=(a,b)=>a.reduce((n,v,i)=>n+v*b[i],0);
const norm=a=>Math.hypot(...a),unit=a=>a.map(x=>x/norm(a)),cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
let cases=0,changed=0,unchanged=0,bounded=0,comparisons=0;
for(const radial of [.001,.005,.01,.02,.03,.04,.05,.08,.1])for(const target of [.022,.028,.039])for(const fit of [0,.2,.4,.6,.8,1])for(const yaw of [0,.4,1,2,3]){
 const scale=1+(Math.min(1,target/Math.max(.0001,radial))-1)*fit;
 const requested=radial*(1-scale),applied=Math.min(.007,requested);
 const actual=clamp((radial-applied)/radial,.2,1);
 assert.ok(applied>=0&&applied<=.007+1e-12&&actual>=.2&&actual<=1);bounded++;
 const localToWorld=p=>[Math.cos(yaw)*p[0]+Math.sin(yaw)*p[2],p[1],-Math.sin(yaw)*p[0]+Math.cos(yaw)*p[2]];
 for(const v of [[1,0,0],[0,1,0],[0,0,1],[1,2,3],[-1,1,.5]]){
  const n=unit(v),before=localToWorld(n);
  const after=applied*applied<=1e-10?before:localToWorld(unit([n[0]/actual,n[1]/actual,n[2]]));
  assert.ok(after.every(Number.isFinite)&&Math.abs(norm(after)-1)<1e-10);
  if(applied*applied<=1e-10){assert.deepEqual(after,before);unchanged++}
  else{
   changed++;
   const t1=unit(cross(n,Math.abs(n[0])<.8?[1,0,0]:[0,1,0])),t2=cross(n,t1);
   for(const t of [t1,t2]){
    const transformed=localToWorld([t[0]*actual,t[1]*actual,t[2]]);
    assert.ok(Math.abs(dot(after,transformed))<1e-10);comparisons++;
   }
  }
  cases++;
 }
}
assert.ok(changed&&unchanged);
console.log(`Cuff tuck normals: ${cases} normal cases, ${changed} fitted-normal cases, ${unchanged} unchanged/no-tuck cases, ${bounded} displacement-budget checks and ${comparisons} tangent comparisons; all pass. Unity rendering required.`);
