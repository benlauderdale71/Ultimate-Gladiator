'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const shader=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/Armaments.shader'),'utf8');
for(const p of [
 'if(_Surface==4)', 'float phase=6.28318*row',
 'resolve=1-smoothstep(1.0,3.141593,fwidth(phase))',
 'lerp(.2122066,pow(saturate(cos(phase)),3),resolve)*fingers',
 'lerp(.15625,pow(saturate(-cos(phase)),6),resolve)*fingers',
 'sin(phase)*.0016*resolve', '*fine*fingers*resolve',
 'float2(.12*fold,.09*web*sin(phase)*resolve)',
 'metalFactor=1-.59*patina',
 'o.Metallic=_Surface==4?0:_Metallic*metalFactor*(1-.94*blood)',
 'if(_Surface==4)o.Emission+=o.Albedo*half3(.043,.019,.014)'
])assert.ok(shader.includes(p),'Missing hand skin invariant: '+p);
const clamp=x=>Math.min(1,Math.max(0,x)),s=(a,b,v)=>{const t=clamp((v-a)/(b-a));return t*t*(3-2*t)};
const mix=(a,b,t)=>a+(b-a)*t;
let materialCases=0,averageCases=0,subpixelCases=0,metalCases=0;
for(const f of [0,.1,.25,.5,.75,1])for(const footprint of [0,.01,.1,.5,1,1.2,1.5,2,2.5,3.141593,4,12]){
 const resolve=1-s(1,3.141593,footprint);
 let jAvg=0,wAvg=0;
 for(let k=0;k<720;k++){
  const phase=(k+.5)/720*Math.PI*2;
  const joint=mix(.2122066,Math.pow(clamp(Math.cos(phase)),3),resolve)*f;
  const web=mix(.15625,Math.pow(clamp(-Math.cos(phase)),6),resolve)*f;
  assert.ok(joint>=0&&joint<=1&&web>=0&&web<=1);
  const fold=.6*f*resolve;
  const polished=.31+.055*joint-.13*web-.07*fold;
  const tint=[.094,-.037,-.034].map(x=>1+joint*x-.32*web-.19*fold);
  assert.ok(polished>=.12&&polished<=.365);
  assert.ok(tint.every(x=>x>=0&&x<=1.094));
  if(footprint>=3.141593){
   assert.equal(joint,.2122066*f);assert.equal(web,.15625*f);
   assert.equal(fold,0);subpixelCases++;
  }
  jAvg+=joint;wAvg+=web;
  materialCases++;
 }
 assert.ok(Math.abs(jAvg/720-.2122066*f)<1e-6);
 assert.ok(Math.abs(wAvg/720-.15625*f)<1e-6);
 averageCases++;
}
// Check base response before the separate finish and wire inlay passes.
for(let surface=0;surface<=9;surface++)for(const metal of [0,.045,.34,.68,1])for(const blood of [0,.1,.5,1])for(const patina of [0,.5,1]){
 const result=surface===4?0:metal*(1-.59*patina)*(1-.94*blood);
 assert.ok(result>=0&&result<=1);
 if(surface===4)assert.equal(result,0);
 else if(!patina)assert.equal(result,metal*(1-.94*blood));
 else assert.ok(result<=metal*(1-.94*blood));
 metalCases++;
}
console.log(`Hand skin: ${materialCases} shade/crease cases, ${averageCases} averaged coverage cases, ${subpixelCases} fully filtered cases included, ${metalCases} dielectric-isolation cases; all pass. Unity visual validation required.`);
