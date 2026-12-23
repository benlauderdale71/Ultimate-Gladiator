'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/Portrait.cginc'),'utf8');
for(const p of [
 'float2 footprint=max(float2(.0005,.0005),abs(ds)+abs(dt))',
 'float2 margin=min(float2(.24,.24),.5*footprint)',
 'float2 edge=min(source-margin,1-margin-source)/footprint',
 'float valid=smoothstep(0,1,min(edge.x,edge.y))',
 'float2 safeSource=clamp(source,margin,1-margin)',
 'tex2Dgrad(_MainTex,flipUV(safeSource),ds*float2(1,-1),dt*float2(1,-1))',
 'dye=lerp(dye,shifted,visible*valid*(1-smoothstep(5,10,radius)))',
 'highlight=lerp(highlight,aperture*density*(reflection*.87+meniscus*.24),safe)'
])assert.ok(source.includes(p),'Missing cornea sampling invariant: '+p);
const clamp=(x,a,b)=>Math.min(b,Math.max(a,x)),smooth=x=>{const t=clamp(x,0,1);return t*t*(3-2*t)};
let cases=0,invalid=0,interior=0,feather=0,active=0;
const coords=[-.2,-.02,-.001,0,.0001,.001,.005,.015,.03,.2,.5,.8,.97,.985,.995,.999,1,1.001,1.02,1.2];
const steps=[0,.0001,.0005,.002,.005,.01,.02,.03,.12,.6];
for(const dx of steps)for(const dy of steps)for(const x of coords)for(const y of coords){
 const footprint=[Math.max(.0005,dx),Math.max(.0005,dy)],margin=footprint.map(v=>Math.min(.24,.5*v)),source=[x,y];
 const edge=source.map((v,i)=>Math.min(v-margin[i],1-margin[i]-v)/footprint[i]);
 const valid=smooth(Math.min(...edge)),safe=source.map((v,i)=>clamp(v,margin[i],1-margin[i]));
 assert.ok(safe.every((v,i)=>v>=margin[i]&&v<=1-margin[i]));
 if(dx+dy<.027){
  active++;
  assert.ok(safe.every((v,i)=>v-.5*footprint[i]>=-1e-10&&v+.5*footprint[i]<=1+1e-10));
 }
 if(edge.some(e=>e<=0)){assert.equal(valid,0);invalid++}
 else if(edge.every(e=>e>=1)){assert.equal(valid,1);assert.deepEqual(safe,source);interior++}
 else{assert.ok(valid>=0&&valid<=1);feather++}
 assert.ok(valid>=0&&valid<=1&&Number.isFinite(valid));cases++;
}
assert.ok(invalid>0&&interior>0&&feather>0);
console.log(`Cornea sample bounds: ${cases} coordinate/gradient cases, ${invalid} unsafe samples masked, ${interior} interior responses unchanged, ${feather} fade cases, ${active} existing active-gradient footprint checks; all pass. Unity visual validation required.`);
