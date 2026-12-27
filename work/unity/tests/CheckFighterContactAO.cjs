'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const shader=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/WarriorPass.cginc'),'utf8');
for(const p of [
 'if(_ContactQuality<.5)return 1','float2 margin=.5/screenSize',
 'min(tap-margin,1-margin-tap)*screenSize','smoothstep(0,2,min(edge.x,edge.y))',
 'float2 safeTap=tap','if(!interior)','freeSpace>=.062*invMetric','safeTap=clamp(tap,margin,1-margin)','float4(safeTap,0,0)',
 'occ+=valid*max(0','return max(.436,1-occ*.128)'
])assert.ok(shader.includes(p),'Missing contact AO invariant: '+p);
const clamp=(x,a,b)=>Math.max(a,Math.min(b,x));
const smooth=(a,b,v)=>{let t=clamp((v-a)/(b-a),0,1);return t*t*(3-2*t)};
let taps=0,unsafe=0,interior=0,aoCases=0,edgeCases=0;
for(const [w,h] of [[320,240],[640,480],[1280,720],[1920,1080],[900,1600],[2560,1080],[3840,2160]]){
 const size=[w,h],margin=size.map(p=>.5/p);
 const unitH=2*Math.max(1.59,2.79*h/w),unit=[unitH*w/h,unitH];
 const coords=[-.1,-.01,0,.00025,.001,.005,.02,.1,.5,.9,.98,.995,.999,1,1.01,1.1];
 for(const x of coords)for(const y of coords){
  let ray=[.801,.598],occ=0,legacy=0;
  for(let j=0;j<12;j++){
   const delta=ray.map(v=>(.89+j*1.02)*v/197),tap=[x+delta[0]/unit[0],y+delta[1]/unit[1]];
   const edge=tap.map((v,i)=>Math.min(v-margin[i],1-margin[i]-v)*size[i]);
   const valid=smooth(0,2,Math.min(...edge));
   const clear=[x,y].every((v,i)=>Math.min(v,1-v)-margin[i]-2/size[i]>=.062/unit[i]);
   if(clear)assert.equal(valid,1,'Fast path cannot cross a feathered edge');
   assert(Math.hypot(...delta)<.062,'Contact kernel escaped the fast path bound');
   const safe=tap.map((v,i)=>clamp(v,margin[i],1-margin[i]));
   assert.ok(safe.every((v,i)=>v>=margin[i]&&v<=1-margin[i]));
   if(tap.some((v,i)=>v<margin[i]||v>1-margin[i])){unsafe++;assert.equal(valid,0)}
   else if(Math.min(...edge)>=2){interior++;assert.equal(valid,1)}
   else edgeCases++;
   // Synthetic contact occlusion contribution, same value for interior samples.
   const contribution=(j+1)/12*.82;
   occ+=valid*contribution;legacy+=contribution;
   assert.ok(valid>=0&&valid<=1);
   ray=[-.73737*ray[0]-.67549*ray[1],.67549*ray[0]-.73737*ray[1]];
   taps++;
  }
  const ao=Math.max(.436,1-occ*.128),legacyAO=Math.max(.436,1-legacy*.128);
  assert.ok(ao>=legacyAO&&ao<=1&&ao>=.436);aoCases++;
 }
}
assert.ok(unsafe>0&&interior>0&&edgeCases>0);
console.log(`Fighter contact AO: ${taps} sampled rays, ${unsafe} unsafe old taps suppressed, ${interior} interior taps unchanged, ${edgeCases} feathered edge taps, ${aoCases} occlusion sums; all pass. Unity render validation required.`);
