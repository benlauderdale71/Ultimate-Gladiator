'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const shader=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/Fibres.shader'),'utf8');
for(const p of [
 '#pragma target 3.0','float variance=min(.12,span*span/12)','float broaden=1+2*sharpness*variance',
 'rsqrt(broaden)*exp(-sharpness*d*d/broaden)','float thSpan=fwidth(th)',
 'FibreLobe(th-.09,41,thSpan)','FibreLobe(th+.22-.13*grain,85',
 'FibreLobe(th+.075-.16*clump,75.553','FibreLobe(glint,88.723,glintSpan)',
 'FibreLobe(glint+.39,24.953,glintSpan)','if(cutout)discard'
])assert.ok(shader.includes(p),'Missing hair shading invariant: '+p);
assert.ok(shader.indexOf('if(cutout)discard')>shader.indexOf('float glintSpan='));
const clamp=x=>Math.min(1,Math.max(0,x)),smooth=(a,b,v)=>{let t=clamp((v-a)/(b-a));return t*t*(3-2*t)};
const lobe=(d,a,span)=>{const b=1+2*a*Math.min(.12,span*span/12);return Math.exp(-a*d*d/b)/Math.sqrt(b)};
let lobeCases=0,energyCases=0,patternCases=0;
for(const a of [18,24.953,41,75.553,85,88.723])for(const span of [0,.005,.02,.05,.1,.25,.5,1,2]){
 let area=0;
 for(let i=0;i<4000;i++){
  const d=-5+(i+.5)/400;
  const v=lobe(d,a,span);
  assert.ok(v>=0&&v<=1&&Number.isFinite(v));
  if(span===0)assert.ok(Math.abs(v-Math.exp(-a*d*d))<1e-12);
  area+=v/400;lobeCases++;
 }
 const analytic=Math.sqrt(Math.PI/a);
 assert.ok(Math.abs(area-analytic)<1e-9,'Lobe energy changed on filtering');
 assert.ok(lobe(0,a,span)<=lobe(0,a,0));
 energyCases++;
}
for(const d of [0,.05,.25,.5,.75,1,1.5,2,3.141593,4,6]){
 for(let i=0;i<1000;i++){
  let phase=i*.023,frac=phase-Math.floor(phase);
  const grain=frac+(.5-frac)*smooth(.5,1.5,d);
  const family=.5+.5*Math.sin(phase)*(1-smooth(1.2,3.141593,d));
  assert.ok(grain>=0&&grain<=1&&family>=0&&family<=1);
  if(d>=1.5)assert.equal(grain,.5);
  if(d>=3.141593)assert.equal(family,.5);
  patternCases++;
 }
}
console.log(`Hair highlights: ${lobeCases} lobe samples, ${energyCases} integrated-energy checks, ${patternCases} patterned-fibre samples; all pass. Unity render validation required.`);
