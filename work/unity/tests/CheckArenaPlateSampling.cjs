'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const shader=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/ArenaPlate.shader'),'utf8');
for(const part of [
 'float2 rawDx=ddx(uv),rawDy=ddy(uv)',
 'float2 mirrorSlope=1-2*step(.5,frac(uv*.5))',
 'wakePhaseSpan=dot(footprint,float2(134,384))',
 'wakeFilter=1-smoothstep(1.2,3.141593,wakePhaseSpan)',
 'uv.y=saturate(uv.y+water*wake*.0018*edge)',
 'tex2Dgrad(_MainTex,uv,rawDx*mirrorSlope*lodScale,rawDy*mirrorSlope*lodScale)',
 'if(_Contact > .5)', 'if(_Sprite>.5)'
]) assert.ok(shader.includes(part),'Missing backdrop invariant: '+part);
const frac=v=>v-Math.floor(v),mirror=u=>1-Math.abs(frac(u*.5)*2-1);
const slope=u=>frac(u*.5)<.5?1:-1;
const sat=v=>Math.min(1,Math.max(0,v));
const s=(a,b,v)=>{const t=sat((v-a)/(b-a));return t*t*(3-2*t)};
let seamCases=0,rippleCases=0,edgeCases=0;
for(let fold=-16;fold<=16;fold++) for(const pixel of [.0001,.001,.01,.1,.5]) {
 const left=fold-pixel/2,right=fold+pixel/2;
 const old=Math.abs(mirror(right)-mirror(left));
 const footprint=Math.abs((right-left)*slope(left));
 assert.ok(old<1e-10&&Math.abs(footprint-pixel)<1e-10);
 assert.equal(Math.abs(slope(left)),1);assert.equal(slope(left),-slope(right));
 seamCases++;
}
for(const dx of [0,.0001,.001,.005,.01,.025,.05])for(const dy of [0,.0001,.001,.005,.01,.025,.05]){
 const span=134*dx+384*dy,filter=1-s(1.2,3.141593,span);
 assert.ok(filter>=0&&filter<=1);
 if(span<=1.2)assert.equal(filter,1);
 if(span>=3.141593)assert.equal(filter,0);
 for(const venue of [0,1,2,3])for(const y of [0,.001,.004,.015,.016,.05,.12,.29,.3,.5,.984,.999,1])for(const wave of [-1,-.5,0,.5,1]){
  const water=(venue===1||venue===2?1:0)*(1-s(.12,.30,y));
  const edge=s(0,.016,y)*(1-s(.984,1,y));
  const shifted=y+water*wave*filter*.0018*edge;
  assert.ok(shifted>=0&&shifted<=1,'Texture displacement crosses edge');
  if(y===0||y===1||venue===0||venue===3)assert.equal(shifted,y);
  rippleCases++;
  if(y===0||y===1||y===.001||y===.999)edgeCases++;
 }
}
console.log(`Arena backdrop: ${seamCases} mirrored-fold footprint cases, ${rippleCases} bounded ripple cases (including ${edgeCases} edge cases); all pass. Unity render validation required.`);
