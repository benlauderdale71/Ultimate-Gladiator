'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/PerformanceRig.cs'),'utf8');
for(const p of [
 'float supportWeight=Ramp(.275f,.153f,heel.y)',
 'var forward=rows[start].MultiplyVector(Vector3.back)','var toe=forward','toe.y=0',
 'toe.sqrMagnitude/Mathf.Max(1e-8f,forward.sqrMagnitude)',
 'supportWeight*=Ramp(.015f,.18f,horizontal)',
 'Quaternion.AngleAxis(angle*open*supportWeight,Vector3.up)*toe',
 'correction=Vector3.ClampMagnitude(correction,side==0?.059f:.039f)*supportWeight',
 'm.SetColumn(0,q*u*(1+.027f*pad))'
])assert.ok(source.includes(p),'Missing boot-heading invariant: '+p);
const clamp=(x,a,b)=>Math.min(b,Math.max(a,x));
const ramp=(a,b,x)=>{const t=clamp((x-a)/(b-a),0,1);return t*t*(3-2*t)};
let samples=0,unchanged=0,suppressed=0,fadeCases=0,budgetCases=0;
for(const scale of [.001,.05,.25,.8,1,2])for(const heel of [.10,.153,.19,.23,.275,.32])for(const side of [0,1])for(let degrees=-90;degrees<=90;degrees++){
 const elev=degrees*Math.PI/180,x=scale*Math.cos(elev),y=scale*Math.sin(elev);
 const ratio=x*x/Math.max(1e-8,x*x+y*y);
 const old=ramp(.275,.153,heel),gate=ramp(.015,.18,ratio),weight=old*gate;
 assert.ok(weight>=0&&weight<=old+1e-12&&Number.isFinite(weight));
 const max=side===0?.059:.039,angle=side===0?14:3;
 assert.ok(max*weight>=0&&max*weight<=max+1e-12&&angle*weight<=angle+1e-12);budgetCases++;
 if(ratio>=.18){assert.ok(Math.abs(weight-old)<1e-10);unchanged++}
 else if(ratio<=.015){assert.equal(weight,0);suppressed++}
 else {assert.ok(gate>0&&gate<1);fadeCases++}
 samples++;
}
for(let i=0;i<=1000;i++){
 const ratio=i/1000;assert.ok(ramp(.015,.18,ratio)<=ramp(.015,.18,ratio+.001)+1e-12);
}
assert.ok(unchanged&&suppressed&&fadeCases);
console.log(`Boot heading: ${samples} pose/height cases, ${unchanged} readable headings unchanged, ${suppressed} near-vertical corrections suppressed, ${fadeCases} gradual fade cases, ${budgetCases} correction-budget checks; all pass. Unity visual validation required.`);
