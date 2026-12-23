'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/Sparks.shader'),'utf8');
for(const p of [
 '#pragma target 3.0','float EdgeIntegral(float x)','return .5*p*p+max(0,x-1)',
 'float raw=1-dot(i.uv.xy,i.uv.xy)','clamp(6*fwidth(raw),.001,6)',
 'EdgeIntegral(a+.5*span)-EdgeIntegral(a-.5*span)',
 'lerp(sharp,r*r,saturate(i.uv.z))','Blend SrcAlpha OneMinusSrcAlpha ZWrite Off'
])assert.ok(source.includes(p),'Missing particle edge invariant: '+p);
const clamp=(x,a,b)=>Math.min(b,Math.max(a,x)),sat=x=>clamp(x,0,1);
const integral=x=>.5*sat(x)**2+Math.max(0,x-1);
const coverage=(a,w)=>sat((integral(a+w/2)-integral(a-w/2))/w);
let integralCases=0,alphaCases=0,softUnchanged=0,interior=0;
for(const span of [.001,.01,.05,.125,.25,.5,1,2,4,6])for(let k=-140;k<=140;k++){
 const a=k/20,exact=coverage(a,span);
 let sample=0;for(let i=0;i<300;i++)sample+=sat(a-span/2+(i+.5)*span/300);
 assert.ok(Math.abs(exact-sample/300)<.00002);
 assert.ok(exact>=0&&exact<=1);
 if(a-span/2>=1){assert.ok(Math.abs(exact-1)<1e-9);interior++}
 if(a+span/2<=0){assert.equal(exact,0);interior++}
 integralCases++;
 const r=sat(a/6);
 for(const softness of [0,.2,.45,.7,1])for(const alpha of [0,.1,.35,.7,1]){
  const out=alpha*(exact+(r*r-exact)*softness);
  assert.ok(out>=0&&out<=alpha+1e-10&&Number.isFinite(out));
  if(softness===1){assert.ok(Math.abs(out-alpha*r*r)<1e-12);softUnchanged++}
  alphaCases++;
 }
}
console.log(`Particle edge: ${integralCases} analytic-vs-sampled integral cases, ${alphaCases} alpha/softness combinations, ${softUnchanged} fully soft cases unchanged, ${interior} full/zero coverage cases; all pass. Unity rendering required.`);
