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

// Reject masked roots after the derivatives, before texture reads. Sample
// every corner of the scanned alpha range and the fade from root to tip.
assert.ok(shader.indexOf('if(cutout)discard')>shader.indexOf('axisU=ddx(cardLocal)'));
assert.ok(shader.indexOf('if(cutout)discard')<shader.indexOf('tex2Dgrad(_StudioStrands'));
assert.match(shader,/1-taper\*\(\.055\+\.30\*\(1-card\.a\)\+\.12\*\(1-grain\)\)/);
{
 let count=0;
 for(let a=0;a<=16;a++)for(let g=0;g<=16;g++){
    let previous=1;
    for(let i=0;i<=128;i++){
       const t=i/128,alpha=a/16,grain=g/16;
       const taper=smooth(.24,.86,t);
       const coverage=(1-.58*smooth(.64,1,t))*(1-taper*(.055+.30*(1-alpha)+.12*(1-grain)))*(.76+.24*alpha);
       assert.ok(coverage>=0 && coverage<=previous+1e-12);
       const contrast=1+(.19*(alpha-.5)+.085*(grain-.5))*(.44+.56*smooth(.48,.98,t));
       assert.ok(contrast>=.86 && contrast<=1.14);
       previous=coverage;count++;
    }
 }
 console.log('Long beard root-to-tip coverage samples',count);
}
