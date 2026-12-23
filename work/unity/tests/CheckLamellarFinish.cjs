'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const shader=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/Lamellar.shader'),'utf8');
for(const part of [
 'float2 footprint=fwidth(q)','dot(footprint,float2(188,227))','dot(footprint,float2(63,86))',
 'float wear=lerp(.5,rawWear,fine)','edgeWear=lerp(.08,step(.92,rawWear),fine)',
 '218*fwidth(uv.y)','dot(footprint,float2(48,2))',
 'o.Metallic=lerp(.025,.84,accent)','float coating=lerp(.47,.29,lace)',
 'o.Smoothness=clamp(lerp(coating,.61,accent)+finish,.18,.78)'
])assert.ok(shader.includes(part),'Missing lamellar invariant: '+part);
assert.ok(!shader.includes('float glint=')&&!shader.includes('*.071)*glint'),'Painted directional highlight still present');
const clamp=(x,a,b)=>Math.max(a,Math.min(b,x)),s=(a,b,v)=>{const t=clamp((v-a)/(b-a),0,1);return t*t*(3-2*t)},mix=(a,b,t)=>a+(b-a)*t;
let filterCases=0,coverageCases=0,materialCases=0;
const pixels=[0,.0001,.0005,.001,.002,.004,.008,.016,.032,.064];
for(const dx of pixels)for(const dy of pixels){
 const fine=1-s(.65,1.4,188*dx+227*dy),coarse=1-s(.65,1.4,63*dx+86*dy);
 assert.ok(fine>=0&&fine<=coarse&&coarse<=1);
 let meanWear=0,meanChip=0;
 for(let k=0;k<100;k++){
  const raw=(k+.5)/100,wear=mix(.5,raw,fine),chip=mix(.08,raw>=.92?1:0,fine);
  assert.ok(wear>=0&&wear<=1&&chip>=0&&chip<=1);
  if(fine===0){assert.equal(wear,.5);assert.equal(chip,.08)}
  meanWear+=wear;meanChip+=chip;filterCases++;
 }
 assert.ok(Math.abs(meanWear/100-.5)<1e-10&&Math.abs(meanChip/100-.08)<1e-10);
 coverageCases++;
}
for(const accent of [0,.15,.3,.5,.68,.8,1])for(const lace of [0,.25,.5,.75,1])for(const f of [-.12,-.06,0,.06,.12]){
 const metal=mix(.025,.84,accent);
 const coating=mix(.47,.29,lace);
 const smooth=clamp(mix(coating,.61,accent)+f,.18,.78);
 assert.ok(metal>=.025-1e-10&&metal<=.84+1e-10&&smooth>=.18&&smooth<=.78);
 if(accent===0)assert.equal(metal,.025);
 if(accent===1)assert.ok(Math.abs(metal-.84)<1e-10);
 materialCases++;
}
console.log(`Lamellar finish: ${filterCases} wear-filter cases, ${coverageCases} mean-coverage cases, ${materialCases} dielectric/brass combinations; all pass. Unity visual validation required.`);
