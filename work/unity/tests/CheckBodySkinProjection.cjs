'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const out=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/WindowsSurface.cginc'),'utf8');
const bake=fs.readFileSync(path.resolve(__dirname,'../BakeSurface.cjs'),'utf8');
for(const p of [
 'if(weight>.001)','blend*=blend;blend*=blend;blend+=1e-6','blend/=blend.x+blend.y+blend.z',
 'float2 posX=frac(vLocal.zy*scale+shift)*2-1','float2 posY=frac(vLocal.xz*scale+shift)*2-1',
 'float2 posZ=frac(vLocal.xy*scale+shift)*2-1',
 'float4 patchSkin=skinX*blend.x+skinY*blend.y+skinZ*blend.z',
 'smoothstep(0,.04,abs(posX))*(1-smoothstep(.96,1,abs(posX)))',
 'float3(0,poreX.y,poreX.x)','float3(poreY.x,0,poreY.y)','float3(poreZ.x,poreZ.y,0)'
])for(const s of [out,bake])assert.ok(s.includes(p),'Missing skin projection invariant: '+p);
const clamp=(x,a,b)=>Math.min(b,Math.max(a,x)),smooth=(a,b,v)=>{const t=clamp((v-a)/(b-a),0,1);return t*t*(3-2*t)};
const weights=n=>{let w=n.map(v=>v**4+1e-6),sum=w.reduce((a,b)=>a+b,0);return w.map(x=>x/sum)};
const sample=[-.24,.11,.18],mix=w=>w.reduce((a,b,i)=>a+b*sample[i],0);
let blends=0,seams=0,cusps=0,axisCases=0;
for(let i=-20;i<=20;i++)for(let j=-20;j<=20;j++)for(let k=-20;k<=20;k++){
 const w=weights([i/20,j/20,k/20]);assert.ok(w.every(x=>x>=0&&x<=1));
 assert.ok(Math.abs(w.reduce((a,b)=>a+b,0)-1)<1e-10);
 const p=mix(w);assert.ok(p>=-.24-1e-10&&p<=.18+1e-10);blends++;
}
for(const axis of [[0,1],[0,2],[1,2]])for(const other of [-.8,-.2,0,.2,.8])for(const eps of [1e-8,1e-6,1e-4]){
 const a=[other,other,other],b=[...a];a[axis[0]]=1+eps;a[axis[1]]=1;b[axis[0]]=1-eps;b[axis[1]]=1;
 assert.ok(Math.abs(mix(weights(a))-mix(weights(b)))<eps*2);seams++;
}
for(const slope of [-.117,-.05,0,.05,.117])for(const p of [-1,-.99999,-.98,-.5,-.04,-.00001,0,.00001,.04,.5,.98,.99999,1]){
 const edge=smooth(0,.04,Math.abs(p))*(1-smooth(.96,1,Math.abs(p)));
 const q=slope*Math.sign(p)*edge;assert.ok(Math.abs(q)<=Math.abs(slope)+1e-10);
 if(Math.abs(p)===1||p===0)assert.equal(Math.abs(q),0);
 if(Math.abs(p)<.0001||Math.abs(p)>.9999)assert.ok(Math.abs(q)<1e-6);cusps++;
}
for(const x of [-.117,0,.117])for(const y of [-.117,0,.117]){
 for(const pair of [[0,y,x],[x,0,y],[x,y,0]]){assert.ok(Math.abs(Math.hypot(...pair)-Math.hypot(x,y))<1e-12);axisCases++}
}
console.log(`Body skin: ${blends} normalized projection blends, ${seams} dominant-axis boundary continuities, ${cusps} mirror-cusp slope cases, ${axisCases} slope-axis mappings; all pass. Unity visual validation required.`);
