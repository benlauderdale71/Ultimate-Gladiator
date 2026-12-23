'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/Pigment.shader'),'utf8');
for(const part of [
 'if(_Stage>.5 && abs(o.finish.y-1)<.1)','float strength=o.finish.z',
 'v.vertex.z-=strength*(.041*sin(phase)+.017*sin(phase2))','v.vertex.y+=strength*.008*cos(phase*2)',
 'float slopeY=-strength*.016*sin(phase*2)','float slopeZ=-strength*(.041*cos(phase)+.0289*cos(phase2))',
 'float ny=(n.y-7*slopeZ*n.z)/(1+7*slopeY)','float nx=n.x-10*slopeY*ny-10*slopeZ*n.z',
 'v.normal=normalize(float3(nx,ny,n.z))','if(_Stage<.5)'
])assert.ok(source.includes(part),'Missing stage-cloth invariant: '+part);
const dot=(a,b)=>a.reduce((s,x,i)=>s+x*b[i],0),norm=a=>Math.sqrt(dot(a,a)),unit=a=>a.map(x=>x/norm(a));
const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
let cases=0,anchors=0,legacyDeviations=0;
for(const strength of [0,.1,.25,.5,.75,1])for(let k=0;k<120;k++)for(const time of [0,.25,.9,2.4,5.2]){
 const phase=k*.13,phase2=phase*1.7+time;
 const sy=-strength*.016*Math.sin(phase*2),sz=-strength*(.041*Math.cos(phase)+.0289*Math.cos(phase2));
 assert.ok(1+7*sy>=.888-1e-10);
 for(const v of [[0,0,1],[0,1,0],[1,0,0],[1,1,1],[-1,.5,.7],[.3,-.8,.1]]){
  const n=unit(v),ny=(n[1]-7*sz*n[2])/(1+7*sy),nx=n[0]-10*sy*ny-10*sz*n[2];
  const fixed=unit([nx,ny,n[2]]);
  const helper=Math.abs(n[0])<.9?[1,0,0]:[0,1,0],t1=unit(cross(n,helper)),t2=unit(cross(n,t1));
  const transform=t=>[t[0],10*sy*t[0]+(1+7*sy)*t[1],10*sz*t[0]+7*sz*t[1]+t[2]];
  for(const tangent of [t1,t2]){
   const bent=transform(tangent);
   assert.ok(Math.abs(dot(fixed,bent))<1e-10,'Normal not perpendicular to deformed cloth');
   if(Math.abs(dot(n,bent))>.001)legacyDeviations++;
  }
  assert.ok(Math.abs(norm(fixed)-1)<1e-10&&fixed.every(Number.isFinite));
  if(strength===0){assert.ok(Math.abs(dot(fixed,n)-1)<1e-10);anchors++}
  cases++;
 }
}
assert.ok(legacyDeviations>0);
console.log(`Stage cloth normals: ${cases} deformed normal cases, ${anchors} anchored samples unchanged, ${legacyDeviations} legacy nonperpendicular tangent comparisons corrected; all pass. Unity visual validation required.`);
