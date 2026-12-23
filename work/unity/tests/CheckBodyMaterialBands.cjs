'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const generated=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/WindowsSurface.cginc'),'utf8');
const baker=fs.readFileSync(path.resolve(__dirname,'../BakeSurface.cjs'),'utf8');
for(const p of [
 'float2 pixel19=abs(ddx(bolt19))+abs(ddy(bolt19))',
 'float noiseSpan19=fwidth(patina)','dot(pixel19,float2(2050,2630))',
 'dot(pixel19,float2(1025,2630))','dot(pixel19,float2(194,216))+6*noiseSpan19',
 'dot(pixel19,float2(2740,203))+19*noiseSpan19',
 'float weave19=cotton19*(.123*thread19+.043*nap19)',
 'float alloy19=metal*(1-eye)*(.085*brushed19+.15*(patina-.5))',
 'costume21(role9,vLocal,bolt19,footprint19'
])for(const file of [generated,baker])assert.ok(file.includes(p),'Missing baked material invariant: '+p);
const clamp=x=>Math.min(1,Math.max(0,x)),smooth=(a,b,v)=>{let t=clamp((v-a)/(b-a));return t*t*(3-2*t)},filter=x=>1-smooth(1.2,3.141593,x);
let bands=0,materialCases=0,meanCases=0,baseCases=0;
const pixels=[0,.00001,.0001,.00025,.0005,.001,.002,.005,.01,.02];
for(const dx of pixels)for(const dy of pixels)for(const noise of [0,.01,.1,.2,.5,1]){
 const spans=[2050*dx+2630*dy,1025*dx+2630*dy,194*dx+216*dy+6*noise,2740*dx+203*dy+19*noise];
 const f=spans.map(filter);
 for(let i=0;i<f.length;i++){assert.ok(f[i]>=0&&f[i]<=1);if(spans[i]>=3.141593)assert.equal(f[i],0);if(spans[i]<=1.2)assert.equal(f[i],1);bands++}
 for(const patina of [0,.25,.5,.75,1])for(const cotton of [0,.5,1])for(const metal of [0,.5,1]){
  const thread=.7*f[0]+.4*.8*f[1],nap=-.6*f[2],brush=.9*f[3];
  const weave=cotton*(.123*thread+.043*nap),alloy=metal*(.085*brush+.15*(patina-.5));
  const albedo=1+weave+alloy;
  assert.ok(Number.isFinite(albedo)&&albedo>0);
  if(f[2]===0&&f[0]===0&&f[1]===0){assert.equal(weave,0);meanCases++}
  if(f[3]===0){assert.equal(alloy,metal*(.15*(patina-.5)));baseCases++}
  materialCases++;
 }
}
console.log(`Body material bands: ${bands} phase-filter checks, ${materialCases} material combinations, ${meanCases} fully averaged cloth cases, ${baseCases} oxide-only cases; all pass. Unity rendering required.`);
