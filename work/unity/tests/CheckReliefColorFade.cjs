'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/Relief.cginc'),'utf8');
for(const p of [
 'float fade=1-smoothstep(.0037,.012,frame.pixel)','if(fade<=0||_ContactQuality<.5)return',
 'baseColor*=1+fade*skin*field.w*float3(.05,.25,.39)',
 'baseColor*=1+fade*flesh*(float3(.13,-.049,-.052)*cheek',
 'baseColor*=1+fade*metal*cavity*float3(.026,-.12,-.21)',
 'detail*=fade','rough+=textureRough*fade'
])assert.ok(source.includes(p),'Missing relief fade invariant: '+p);
const clamp=x=>Math.max(0,Math.min(1,x)),s=(a,b,x)=>{let t=clamp((x-a)/(b-a));return t*t*(3-2*t)};
let cases=0,near=0,far=0,cutoff=0;
function pigment(fade,skin,flesh,metal,field,cavity,cheek,mottling,upper,lower){
 const a=[.05,.25,.39],b=[.13,-.049,-.052],m=[.14,.23,.26],c=[.026,-.12,-.21];
 return a.map((v,i)=>(1+fade*skin*field*v)*(1+fade*flesh*(b[i]*cheek+mottling*m[i]-.26*upper-.15*lower))*(1+fade*metal*cavity*c[i]));
}
for(const skin of [0,.25,.7,1])for(const flesh of [0,.25,.7,1])for(const metal of [0,.5,1])
 for(const field of [-.5,0,.5])for(const cavity of [0,.5,1])for(const cheek of [0,.5,1])
 for(const mottling of [-.5,0,.5])for(const lid of [0,.25,1])for(const pixel of [0,.001,.0037,.004,.006,.009,.0119,.012,.0121,.016]){
  const fade=1-s(.0037,.012,pixel),color=pigment(fade,skin,flesh,metal,field,cavity,cheek,mottling,lid,lid);
  assert.ok(color.every(v=>v>0&&Number.isFinite(v)));
  if(pixel<=.0037){assert.deepEqual(color,pigment(1,skin,flesh,metal,field,cavity,cheek,mottling,lid,lid));near++}
  if(pixel>=.012){assert.deepEqual(color,[1,1,1]);far++}
  cases++;
 }
for(const epsilon of [1e-7,1e-6,.00001]){
 const below=pigment(1-s(.0037,.012,.012-epsilon),1,1,1,.5,1,1,-.5,1,1);
 assert.ok(below.every(x=>Math.abs(x-1)<.001));
 cutoff++;
}
console.log(`Relief color fade: ${cases} layered material/LOD combinations, ${near} close cases unchanged, ${far} far neutral cases, ${cutoff} cutoff continuity checks; all pass. Unity visual validation required.`);
