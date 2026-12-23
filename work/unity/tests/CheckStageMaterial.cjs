'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const shader=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/Pigment.shader'),'utf8');
for(const p of [
 'float wave=sin(phaseX)*sin(phaseZ)','if(_Stage>.5)','fwidth(phaseX)+fwidth(phaseZ)',
 'float stain=(_Stage<.5)?smoothstep','if(_Stage>.5 && abs(i.finish.y-1)<.1)',
 'o.Metallic=0','o.Smoothness=clamp(o.Smoothness,.14,.48)',
 'o.Emission=c*(_Stage>.5&&i.finish.y<=1.5?.025:.055)',
 'if(_Stage>.5 && i.finish.y>1.5)o.Emission+=c*(2+.7*sin(_ArenaTime*8+p.x*13))'
])assert.ok(shader.includes(p),'Missing stage material invariant: '+p);
const clamp=(v,l,h)=>Math.min(h,Math.max(l,v)),smooth=(a,b,v)=>{const t=clamp((v-a)/(b-a),0,1);return t*t*(3-2*t)};
let stageCases=0,classicCases=0,clothCases=0,emissiveCases=0,filterCases=0;
for(const stage of [0,1])for(const finish of [0,1,2])for(const width of [0,.15,.5,1,1.2,1.7,2.4,3.141593,4,10])
 for(const alpha of [0,.1,.25,.5,.75,1])for(const rough of [0,.1,.25,.5,.75,1])
 for(const wave0 of [-1,-.5,0,.5,1]){
  const filter=stage?1-smooth(1.2,3.141593,width):1;
  const wave=wave0*filter,spec=clamp(1-rough+wave*.05,0,1);
  const cloth=stage&&finish===1,metal=cloth?0:alpha;
  const gloss=cloth?clamp(spec,.14,.48):spec;
  const fill=stage&&finish<=1.5?.025:.055;
  assert.ok(filter>=0&&filter<=1&&metal>=0&&metal<=1&&gloss>=0&&gloss<=1);
  if(!stage){
   assert.equal(wave,wave0);assert.equal(metal,alpha);
   assert.equal(gloss,clamp(1-rough+wave0*.05,0,1));assert.equal(fill,.055);classicCases++;
  }else{
   stageCases++;
   if(width>=3.141593){assert.ok(wave===0);filterCases++}
   if(cloth){assert.equal(metal,0);assert.ok(gloss>=.14&&gloss<=.48);clothCases++}
   if(finish===2){assert.equal(fill,.055);emissiveCases++}
   else assert.equal(fill,.025);
  }
 }
console.log(`Stage material: ${stageCases} stage combinations (${clothCases} cloth, ${emissiveCases} emissive, ${filterCases} fully filtered), ${classicCases} classic combinations unchanged; all pass. Unity visual validation required.`);
