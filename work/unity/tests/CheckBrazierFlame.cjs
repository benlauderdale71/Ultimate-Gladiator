'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/ArenaEffects.cs'),'utf8');
for (const p of [
 'float phase=clock*4.13f+side*1.67f',
 'float flicker=.9f+.065f*Mathf.Sin(phase)+.035f*Mathf.Sin(phase*2.37f+.82f)',
 'Mathf.Clamp01(tick/.09f)', 'Mathf.Clamp01((tick-.18f)/.82f)',
 'flame.a*=ignite*decay*(.83f+.17f*seed)*flicker',
 'for(int k=0;k<24;k++)', 'if(!film&&(venue==0||venue==2))'
]) assert.ok(source.includes(p),'Missing flame invariant: '+p);
const frac=n=>n-Math.floor(n),smooth=x=>{const t=Math.max(0,Math.min(1,x));return t*t*(3-2*t)};
const alpha=(t,seed,flicker)=>.94*smooth(t/.09)*(1-smooth((t-.18)/.82))*(.83+.17*seed)*flicker;
let boundaryCases=0,flameCases=0,glowPairs=0;
for(const seed of [0,.15,.5,.85,1]) for(const flicker of [.8,.9,1]) {
 assert.equal(alpha(0,seed,flicker),0);
 assert.equal(alpha(1,seed,flicker),0);
 for(const epsilon of [1e-6,.0001,.001]) {
   const jump=Math.abs(alpha(epsilon,seed,flicker)-alpha(1-epsilon,seed,flicker));
   assert.ok(jump<.001,'Visible wrap jump');
   boundaryCases++;
 }
}
for (const venue of [0,2]) for(const sec of Array.from({length:240},(_,i)=>i/60)) {
 const glows=[];
 for(const side of [-1,1]) {
  const phase=sec*4.13+side*1.67;
  const flicker=.9+.065*Math.sin(phase)+.035*Math.sin(phase*2.37+.82);
  assert.ok(flicker>=.8-1e-10&&flicker<=1+1e-10);
  glows.push(flicker*.57);
  for(let k=0;k<24;k++) {
   const seed=frac(k*.317+side*.137),tick=frac(sec*(1.47+frac(k*.716)*.85)+k*.247+side*.193);
   const a=alpha(tick,seed,flicker),scale=venue===0?.42:.42;
   const offset=.109*Math.sin(k*4.93+side)+tick*.061*Math.sin(k*.45+sec*4.7+side);
   const height=scale*(.081+tick*(.22+.216*seed)-.25*Math.abs(offset));
   const radius=scale*(.087-.058*tick);
   assert.ok(Number.isFinite(a)&&a>=0&&a<=.94);
   assert.ok(height>=0&&radius>0);
   flameCases++;
  }
 }
 assert.ok(glows.every(a=>a>=.456-1e-10&&a<=.57+1e-10));
 if(Math.abs(glows[0]-glows[1])>1e-4)glowPairs++;
}
assert.ok(glowPairs>470);
console.log(`Brazier flames: ${boundaryCases} near-wrap checks, ${flameCases} flame-particle samples, ${glowPairs}/480 asymmetric glow pairs; all pass. Unity visual validation remains required.`);
