'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const shader=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/Guardian.shader'),'utf8');
for(const part of [
 'uv-float2(t.x,0)', 'uv+float2(t.x,0)', 'uv-float2(0,t.y)', 'uv+float2(0,t.y)',
 'normalize(half3(dx*1.5h,dy*1.5h,1))', 'o.Albedo=tex2D(_MainTex,uv).rgb',
 'o.Smoothness=lerp(.88h,.22h,rough)', 'o.Occlusion=lerp(.18h,1.0h,cast)',
 'o.Metallic=.72'
]) assert.ok(shader.includes(part),'Missing guardian invariant: '+part);
const normal=(l,r,b,t)=>{const x=1.5*(l-r),y=1.5*(b-t),m=Math.hypot(x,y,1);return [x/m,y/m,1/m]};
const close=(a,b)=>assert.ok(Math.abs(a-b)<1e-10);
let normalCases=0,materialCases=0,oldCrush=0;
const range=Array.from({length:11},(_,i)=>i/10);
for(const l of range)for(const r of range)for(const b of range)for(const t of range){
 const n=normal(l,r,b,t),xMirror=normal(r,l,b,t),yMirror=normal(l,r,t,b);
 close(Math.hypot(...n),1);assert.ok(n[2]>0);
 close(n[0],-xMirror[0]);close(n[1],xMirror[1]);close(n[2],xMirror[2]);
 close(n[0],yMirror[0]);close(n[1],-yMirror[1]);close(n[2],yMirror[2]);
 normalCases++;
}
for(const center of range){
 const n=normal(center,center,center,center);assert.deepEqual(n,[0,0,1]);
}
for(const cast of range)for(const rough of range)for(const pigment of range){
 const ao=.18+.82*cast,smooth=.88-.66*rough,albedo=pigment;
 assert.ok(ao>=.18-1e-10&&ao<=1+1e-10);
 assert.ok(smooth>=.22-1e-10&&smooth<=.88+1e-10);
 close(albedo,pigment);
 const oldAlbedo=pigment*(.32+.68*cast);
 if(pigment>0&&cast<.5){assert.ok(albedo>oldAlbedo);oldCrush++}
 materialCases++;
}
console.log(`Guardian material: ${normalCases} mirrored unit-normal cases, ${materialCases} material combinations, ${oldCrush} dark-cast samples retaining painted base colour; all pass. Unity rendering still required.`);
