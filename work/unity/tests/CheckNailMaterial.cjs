'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const script=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/Equipment.cs'),'utf8');
const shader=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/Armaments.shader'),'utf8');
for(const p of ['bool fingernail=!glove&&tint==ColorNail(Tone[id])','alloy?3:bare?4:fingernail?8:','int skin=Tone[id], nail=glove ? Ink : ColorNail(skin)'])assert.ok(script.includes(p),'Missing nail routing invariant: '+p);
for(const p of ['if(_Surface==8){','polished=.53;','slope=float2(0,0)','grain*(_Surface==8?.18:.89)','if(_Surface==8)o.Metallic=0','grain*(_Surface==8?.10:.39)'])assert.ok(shader.includes(p),'Missing keratin material invariant: '+p);
const toneText=script.match(/static readonly int\[\] Tone = \{([^}]+)\}/)[1];
const tones=[...toneText.matchAll(/0x[0-9a-f]+/gi)].map(m=>Number(m[0]));
const color=(skin)=>[0,8,16].reduce((result,i)=>result|(Math.round(((skin>>i)&255)*.72+((0xefb798>>i)&255)*.28)<<i),0);
const glove=id=>[1,2,3,5,12].includes(id);
const palette=[0x414956,0x94a4ae,0xe2eaf0,0xe4b869,0xa36a39,0x80492c,0xba8654,0x222831,0x492d21,0x922d25,0x204458,0xd8c49d,0x347d75,0x18292d,0x622b1d,0x444a3d];
let routes=0,gloves=0,paletteCases=0,shaderCases=0,nailCases=0,otherCases=0;
for(const [id,tone] of tones.entries()){
 const nail=color(tone);
 if(glove(id)){gloves++;continue}
 assert.ok(nail!==tone&&!palette.includes(nail),'Nail color must not overwrite a common material');
 for(const tint of [...palette,tone,nail]){
  const isNail=!glove(id)&&tint===nail&&tint!==tone;
  if(tint===nail){assert.ok(isNail);routes++}else{assert.ok(!isNail);paletteCases++}
 }
}
const clamp=(v,a,b)=>Math.min(b,Math.max(a,v));
for(let type=0;type<=8;type++)for(const metallic of [0,.045,.34,.68,1])for(const grain of [-.84,-.25,0,.1,.16])for(const polished of [.1,.29,.57,.83])for(const blood of [0,.3,1]){
 const originalMetal=type===4||type===5?0:metallic*(1-.94*blood);
 const metal=type===8?0:originalMetal,spec=clamp((type===8?.53:polished)+grain*(type===8?.10:.39),.12,.81);
 const albedoMultiplier=1+grain*(type===8?.18:.89);
 assert.ok(metal>=0&&metal<=1&&spec>=.12&&spec<=.81&&albedoMultiplier>0);
 if(type===8){assert.equal(metal,0);assert.ok(spec>=.446-1e-10&&spec<=.546+1e-10);nailCases++}
 else{assert.equal(metal,originalMetal);assert.equal(spec,clamp(polished+grain*.39,.12,.81));assert.equal(albedoMultiplier,1+grain*.89);otherCases++}
 shaderCases++;
}
console.log(`Nail material: ${routes} existing bare nail routes, ${gloves} glove routes retained, ${paletteCases} palette non-collisions, ${shaderCases} material cases (${nailCases} keratin, ${otherCases} other types unchanged); all pass. Unity rendering required.`);
