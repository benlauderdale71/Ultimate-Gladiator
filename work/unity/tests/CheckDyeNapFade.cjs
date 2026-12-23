'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/Dyes.cginc'),'utf8');
for(const p of [
 'float3 footprint=abs(ddx(p))+abs(upDerivative(p))',
 'napKeep=1-smoothstep(.5,1.35,dot(footprint,float3(62,115,53)))',
 'nap=(grain3(p*float3(62,115,53)+_Fighter*.43)-.5)*napKeep',
 'clothColor*=1+.13*family+.19*nap-.13*recess',
 'baseColor=lerp(baseColor,clothColor,usable)',
 'rough=clamp(rough+.105*pits-.076*metal*(.62+.38*exposed)+cloth*nap*.13,.195,.96)'
])assert.ok(source.includes(p),'Missing dye nap invariant: '+p);
const clamp=(x,a,b)=>Math.min(b,Math.max(a,x)),smooth=(a,b,x)=>{let t=clamp((x-a)/(b-a),0,1);return t*t*(3-2*t)};
let filters=0,materials=0,resolved=0,unresolved=0,means=0,protectedCases=0;
const steps=[0,.0001,.0005,.001,.003,.005,.01,.02];
for(const x of steps)for(const y of steps)for(const z of steps){
 const span=62*x+115*y+53*z,k=1-smooth(.5,1.35,span);
 assert.ok(k>=0&&k<=1);if(k===0)unresolved++;if(k===1)resolved++;
 let mean=0;
 for(let i=0;i<10;i++){
  const raw=(i+.5)/10-.5,nap=raw*k;mean+=nap;
  for(const family of [0,.5,1])for(const recess of [0,.5,1])for(const cloth of [0,1])for(const usable of [0,1]){
   const dye=1+.13*family+.19*nap-.13*recess,rough=.5+cloth*nap*.13;
   const final=1+(dye-1)*usable;
   assert.ok(dye>0&&final>0&&rough>=.435-1e-10&&rough<=.565+1e-10);
   if(usable===0){assert.equal(final,1);protectedCases++}
   if(k===0){assert.equal(dye,1+.13*family-.13*recess);assert.equal(rough,.5)}
   if(k===1)assert.equal(dye,1+.13*family+.19*raw-.13*recess);
   materials++;
  }
 }
 assert.ok(Math.abs(mean)<1e-10);means++;filters++;
}
assert.ok(resolved&&unresolved);
console.log(`Dye nap: ${filters} footprint cases, ${materials} color/roughness cases, ${resolved} fully resolved, ${unresolved} averaged, ${means} mean checks, ${protectedCases} protected-color cases; all pass. Unity visual validation required.`);
