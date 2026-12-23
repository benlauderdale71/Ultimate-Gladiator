'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/ArticulatedSurface.cs'),'utf8');
for(const p of ['float.IsNaN(v)||float.IsInfinity(v)','Mathf.Abs(Vector3.Dot(Vector3.Cross(x/a,y/b),z/c))','return volume>.001f','leftUsable?left.inverse:Matrix4x4.identity','rightUsable?right.inverse:Matrix4x4.identity','leftUsable=leftUsable&&CuffFrameUsable(invLeft)','if(l?!leftUsable:!rightUsable)continue;'])assert.ok(source.includes(p),p);
const dot=(a,b)=>a.reduce((s,x,i)=>s+x*b[i],0),cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],norm=a=>Math.hypot(...a),unit=a=>a.map(x=>x/norm(a));
function usable(axes,t=[0,0,0]){
 if(!axes.flat().concat(t).every(Number.isFinite))return false;
 if(axes.some(a=>norm(a)<.0001||norm(a)>100))return false;
 return Math.abs(dot(cross(unit(axes[0]),unit(axes[1])),unit(axes[2])))>.001;
}
let valid=0,rejected=0;
for(let i=0;i<720;i++){
 const t=i*Math.PI/360,c=Math.cos(t),s=Math.sin(t),x=[c,0,-s],y=[0,1,0],z=[s,0,c];
 for(const a of [.01,.25,1,3,10,99])for(const b of [.01,.5,1,4,99])for(const d of [.01,.5,1,10,99]){
  const m=[x.map(v=>v*a),y.map(v=>v*b),z.map(v=>v*d)];
  assert.ok(usable(m));valid++;
  assert.ok(!usable([m[0],m[0].map(v=>v*b),m[2]]));rejected++;
  assert.ok(!usable([m[0],m[1],m[0].map((v,j)=>v+1e-7*m[2][j])]));rejected++;
  assert.ok(!usable([m[0],m[1],[0,0,0]]));rejected++;
 }
}
assert.ok(!usable([[1,0,0],[0,1,0],[0,0,1]],[Infinity,0,0]));
assert.ok(!usable([[NaN,0,0],[0,1,0],[0,0,1]]));
assert.ok(usable([[-1,0,0],[0,1,0],[0,0,1]])); // preserve valid mirrored conventions
assert.ok(!usable([[.000001,0,0],[0,1,0],[0,0,1]]));
assert.ok(!usable([[101,0,0],[0,1,0],[0,0,1]]));
console.log('Cuff frame safety: '+valid+' valid and '+(rejected+4)+' rejected checks. Unity runtime review required.');
