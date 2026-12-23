'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const shader=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/WindowsSurface.cginc'),'utf8');
const bake=fs.readFileSync(path.resolve(__dirname,'../BakeSurface.cjs'),'utf8');
for(const p of [
 'float3 finishDx=ddx(n),finishDy=upDerivative(n)',
 'float finalVariance=clamp(.116*(dot(finishDx,finishDx)+dot(finishDy,finishDy)),0.0,.088)',
 'variance+=max(0.0,finalVariance-variance)*(1.0-saturate(eye))',
 'rough=sqrt(sqrt(rough*rough*rough*rough+variance));'
])for(const s of [shader,bake])assert.ok(s.includes(p),'Missing final variance invariant: '+p);
assert.ok(shader.indexOf('float3 finishDx=')>shader.indexOf('costume21(role9'));
const clamp=(x,a,b)=>Math.min(b,Math.max(a,x));
const roots=(r,v)=>Math.sqrt(Math.sqrt(r**4+v));
let cases=0,eyeUnchanged=0,baseUnchanged=0,expanded=0,full=0;
for(const r of [.19,.237,.3,.4,.5,.6,.75,.9,.95])for(const prior of [0,.001,.004,.009,.02,.04,.07,.088])
 for(const dx of [0,.002,.01,.04,.1,.2,.4,.8,1.2,2])for(const dy of [0,.002,.01,.04,.1,.2,.4,.8,1.2,2])
 for(const eye of [0,.1,.25,.5,.75,1]){
  const final=clamp(.116*(dx*dx+dy*dy),0,.088),v=prior+Math.max(0,final-prior)*(1-eye);
  const before=roots(r,prior),after=roots(r,v);
  assert.ok(v>=prior-1e-10&&v<=.088+1e-10);
  assert.ok(after>=before-1e-10&&after<1&&Number.isFinite(after));
  if(eye===1){assert.equal(after,before);eyeUnchanged++}
  if(final<=prior){assert.equal(after,before);baseUnchanged++}
  if(eye===0){assert.ok(Math.abs(v-Math.max(prior,final))<1e-10);full++}
  if(after>before+1e-10)expanded++;
  cases++;
 }
assert.ok(expanded>0&&baseUnchanged>0&&eyeUnchanged>0);
console.log(`Final normal variance: ${cases} roughness/normal cases, ${eyeUnchanged} eye cases unchanged, ${baseUnchanged} no extra broadening cases, ${expanded} broadened lobes, ${full} max-not-sum cases; all pass. Unity visual validation required.`);
