'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/ArenaEffects.cs'),'utf8');
for(const p of [
 'for(int layer=0;layer<2;layer++)','for(int j=1;j<=(low?90:venue==1?440:220);j++)',
 'bool foreground=j%5==0','if(foreground!=(layer==1))continue',
 'foreground?-.82f:1.32f','float seed=Frac(j*.417019f)'
])assert.ok(source.includes(p),'Missing weather order invariant: '+p);
const depth=j=>j%5===0?-.82:1.32;
let configurations=0,particles=0,legacyInversions=0,orderedPairs=0,blendCases=0;
for(const low of [false,true])for(const venue of [0,1,2,3]){
 const count=low?90:venue===1?440:220;
 const original=Array.from({length:count},(_,i)=>i+1),ordered=[];
 for(let layer=0;layer<2;layer++)for(let j=1;j<=count;j++)if((j%5===0)===(layer===1))ordered.push(j);
 assert.equal(ordered.length,count);
 assert.deepEqual(ordered.slice().sort((a,b)=>a-b),original);
 for(let i=1;i<count;i++)assert.ok(depth(ordered[i-1])>=depth(ordered[i]));
 for(let i=0;i<count;i++)for(let k=i+1;k<count;k++){
  if(depth(original[i])<depth(original[k]))legacyInversions++;
  if(depth(ordered[i])>depth(ordered[k]))orderedPairs++;
  assert.ok(depth(ordered[i])>=depth(ordered[k]));
 }
 configurations++;particles+=count;
}
const over=(behind,front,alpha)=>behind.map((x,i)=>x*(1-alpha)+front[i]*alpha);
for(const a of [.05,.1,.25,.5,.75,1])for(const b of [.05,.1,.25,.5,.75,1]){
 const background=[.1,.2,.3],far=[.7,.8,.9],near=[.8,.2,.3];
 const sorted=over(over(background,far,a),near,b);
 const reversed=over(over(background,near,b),far,a);
 for(let i=0;i<3;i++)assert.ok(Math.abs((sorted[i]-reversed[i])-a*b*(near[i]-far[i]))<1e-12);
 blendCases++;
}
assert.ok(legacyInversions>0&&orderedPairs>0);
console.log(`Weather depth order: ${configurations} venue/quality budgets, ${particles} retained particles, ${legacyInversions} old depth inversions removed, ${orderedPairs} correctly ordered cross-layer pairs, ${blendCases} over-compositing cases; all pass. Unity render validation required.`);
