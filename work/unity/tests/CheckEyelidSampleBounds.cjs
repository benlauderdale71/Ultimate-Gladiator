const assert=require('node:assert/strict'),fs=require('node:fs');
const s=fs.readFileSync('Unity/Assets/Resources/WindowsSurface.cginc','utf8'),g=fs.readFileSync('work/unity/BakeSurface.cjs','utf8');
for(const q of ['lidFoot=max(float2(.0005,.0005),abs(tuL)+abs(tvL))','lidMargin=min(float2(.24,.24),.5*lidFoot)','lidValid=smoothstep(0,1,min(lidEdge.x,lidEdge.y))','lookupL=clamp(lookupL,lidMargin,1-lidMargin)','coverL*lidValid*(1.0-.23*smoothstep(.32,.72,softnessL))'])assert(s.includes(q)&&g.includes(q));
const clamp=(x,a,b)=>Math.max(a,Math.min(b,x)),smooth=x=>{x=clamp(x,0,1);return x*x*(3-2*x)};
const uv=[-.2,-.01,0,.0001,.001,.005,.012,.024,.05,.1,.5,.9,.95,.976,.988,.995,.999,.9999,1,1.01,1.2],foot=[0,.0003,.001,.004,.012,.026,.1,.5];
let total=0,interior=0,suppressed=0,feather=0,colors=0,active=0;
for(const x of uv)for(const y of uv)for(const fx of foot)for(const fy of foot){
 const f=[Math.max(.0005,fx),Math.max(.0005,fy)],m=f.map(q=>Math.min(.24,.5*q)),p=[x,y];
 const edge=p.map((q,i)=>Math.min(q-m[i],1-m[i]-q)/f[i]),valid=smooth(Math.min(...edge)),safe=p.map((q,i)=>clamp(q,m[i],1-m[i]));
 total++; assert(valid>=0&&valid<=1);
 for(let i=0;i<2;i++){assert(safe[i]>=m[i]&&safe[i]<=1-m[i]);}
 if(fx+fy<.027){active++;for(let i=0;i<2;i++){assert(safe[i]-f[i]*.5>=-1e-12&&safe[i]+f[i]*.5<=1+1e-12);}}
 if(valid===1){assert.deepEqual(safe,p);interior++;}else if(valid===0)suppressed++;else feather++;
 for(const blink of [0,.25,.5,1])for(const aperture of [0,.3,1]){
  const cover=blink*(1-aperture)*.81,old=.36+(.73-.36)*cover,newColor=.36+(.73-.36)*cover*valid;
  if(valid===1)assert.equal(newColor,old);if(valid===0||blink===0||aperture===1)assert.equal(newColor,.36);
  assert(newColor>=.36&&newColor<=old);colors++;
 }
}
console.log('Eyelid sample bounds: '+total+' coordinate/footprint cases, '+interior+' interior unchanged, '+suppressed+' suppressed, '+feather+' feathered, '+active+' active-gradient footprint checks, '+colors+' pigment blends. Unity visual validation required.');
