'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/Portrait.cginc'),'utf8');
for(const p of [
 'float nearDetail=1-smoothstep(.0011,.005,frame.pixel)',
 'float footprint=length(frame.dx)+length(frame.dy)',
 'blotchKeep=1-smoothstep(.5,1.35,footprint*143)',
 'stippleKeep=1-smoothstep(.5,1.35,footprint*351)',
 'blotch=(grain3(local*143+seed*39)-.5)*blotchKeep',
 'stipple=(grain3(local*351+seed*61)-.5)*stippleKeep',
 'float strength=nearDetail*skin','1+flesh*(redness*float3(.088,-.082,-.067)'
])assert.ok(source.includes(p),'Missing complexion-band invariant: '+p);
const sat=x=>Math.max(0,Math.min(1,x)),s=(a,b,x)=>{const t=sat((x-a)/(b-a));return t*t*(3-2*t)};
let bands=0,samples=0,unchanged=0,averaged=0,coarseRetained=0,means=0;
const lengths=[0,.0001,.0005,.001,.0015,.002,.003,.004,.005,.007,.01];
for(const dx of lengths)for(const dy of lengths){
 const footprint=dx+dy,bk=1-s(.5,1.35,footprint*143),sk=1-s(.5,1.35,footprint*351);
 assert.ok(bk>=sk&&sk>=0&&bk<=1);
 if(bk===1&&sk===1)unchanged++;
 if(sk===0&&bk>0)coarseRetained++;
 if(sk===0&&bk===0)averaged++;
 let sumB=0,sumS=0;
 for(let j=0;j<100;j++){
  const raw=(j+.5)/100-.5,blotch=raw*bk,stipple=raw*sk;
  sumB+=blotch;sumS+=stipple;
  for(const skin of [0,.2,.5,1]){
   const near=1-s(.0011,.005,Math.max(dx,dy)),strength=near*skin;
   const pigment=[.107,.163,.157].map(c=>1+strength*(blotch*c+stipple*.083));
   const rough=strength*(.092*stipple+.065*blotch);
   assert.ok(pigment.every(x=>x>=.8&&x<=1.2)&&Math.abs(rough)<=.0785+1e-10);
   if(!skin||!near||(!bk&&!sk)){assert.ok(pigment.every(x=>x===1));assert.ok(rough===0)}
   samples++;
  }
 }
 assert.ok(Math.abs(sumB)<1e-10&&Math.abs(sumS)<1e-10);means++;bands++;
}
assert.ok(unchanged&&averaged&&coarseRetained);
console.log(`Complexion bands: ${bands} footprint orders, ${samples} colour/roughness samples, ${unchanged} fully resolved unchanged, ${coarseRetained} coarse-only retained, ${averaged} averaged, ${means} noise-mean checks; all pass. Unity rendering required.`);
