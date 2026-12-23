'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const s=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/PerformanceRig.cs'),'utf8');
for(const q of ['if(t<=0||t>=1)return sample','v0*v1<=0||Mathf.Abs(v0)<.45f||Mathf.Abs(v1)<.45f','!compressed&&volume*v0>0&&Mathf.Abs(volume)>.15f','Quaternion.SlerpUnclamped(start,end,t)','Vector3 center=sample.MultiplyPoint3x4(centers[i])','var observed=RecoverSampleFrame(i,Matrix(jointMap[i],incoming),data,b,c,t)','BlendBone(i,joint,observed,mix)','sample.SetColumn(3,new Vector4(shift.x,shift.y,shift.z,1))'])assert.ok(s.includes(q),q);
const dot=(a,b)=>a.reduce((sum,v,i)=>sum+v*b[i],0),cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],norm=a=>Math.hypot(...a),lerp=(a,b,t)=>a.map((x,i)=>(1-t)*x+t*b[i]),scale=(a,n)=>a.map(x=>x*n);
const rot=(theta,p)=>[p[0]*Math.cos(theta)-p[2]*Math.sin(theta),p[1],p[0]*Math.sin(theta)+p[2]*Math.cos(theta)];
const volume=m=>{const n=m.map(norm).reduce((a,b)=>a*b,1);return n>1e-9?dot(cross(m[0],m[1]),m[2])/n:0};
const mul=(m,p)=>m[0].map((_,i)=>dot(m.map(v=>v[i]),p));
const add=(a,b)=>a.map((v,i)=>v+b[i]),sub=(a,b)=>a.map((v,i)=>v-b[i]);
let cases=0,changed=0,retained=0,mirrored=0;
for(let k=-180;k<=180;k+=3)for(let j=0;j<=40;j++){
 const theta=k*Math.PI/180,t=j/40;
 for(const sign of [-1,1])for(const scaleA of [.4,1,2])for(const scaleB of [.4,1,2]){
  const a=[[sign*scaleA,0,0],[0,1.2*scaleA,0],[0,0,.8*scaleA]],b=[[sign*scaleB,0,0],[0,1.2*scaleB,0],[0,0,.8*scaleB]].map(p=>rot(theta,p));
  let m=a.map((p,i)=>lerp(p,b[i],t)),v=volume(m),v0=volume(a),v1=volume(b);
  const compressed=m.some((x,i)=>dot(x,x)<.30*Math.min(dot(a[i],a[i]),dot(b[i],b[i])));
  const repair=t>0&&t<1&&v0*v1>0&&Math.abs(v0)>=.45&&Math.abs(v1)>=.45&&(compressed||v*v0<=0||Math.abs(v)<=.15);
  const orig=m.map(x=>x.slice()),p=[.17,.81,-.24],translation=[.04,.03,.02],center=add(mul(m,p),translation);
  if(repair){
   m=a.map((x,i)=>lerp(rot(theta*t,x),rot(theta*(t-1),b[i]),t));
   const shift=sub(center,mul(m,p));assert.ok(norm(sub(add(mul(m,p),shift),center))<1e-10);
   assert.ok(Math.abs(volume(m))>.99999);assert.ok(volume(m)*v0>0);
   assert.ok(m.every((x,i)=>norm(x)>=Math.min(norm(a[i]),norm(b[i]))-1e-10));changed++;if(sign<0)mirrored++;
  } else {assert.deepEqual(m,orig);retained++}
  cases++;
 }
}
assert.ok(changed&&retained&&mirrored);
console.log(`Captured frame recovery: ${cases} cases, ${changed} severe collapses repaired in mathematical model, ${retained} unchanged, ${mirrored} mirrored convention preserved; current Unity playback requires visual validation.`);
