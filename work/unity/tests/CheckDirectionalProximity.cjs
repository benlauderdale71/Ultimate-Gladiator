'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/Relief.cginc'),'utf8');
for(const p of [
 'float proximity11(float4 screen,float3 pos,float3 light)','if(_ContactQuality<.5)return 1',
 'float2 margin=.5/screenSize','float2 uv=start+light.xy*range/unity_OrthoParams.xy',
 'min(uv-margin,1-margin-uv)*screenSize','smoothstep(0,2,min(edge.x,edge.y))',
 'float2 safeUV=clamp(uv,margin,1-margin)','float4(safeUV,0,0)',
 'occ+=valid*overlap*(1-smoothstep(.025,.061,range))','return 1-.64*smoothstep(.1,6.1,occ)'
])assert.ok(source.includes(p),'Missing directional depth invariant: '+p);
const clamp=(x,a,b)=>Math.max(a,Math.min(b,x)),s=(a,b,x)=>{let t=clamp((x-a)/(b-a),0,1);return t*t*(3-2*t)};
let rays=0,unsafe=0,inside=0,feathered=0,sums=0;
const coords=[-.02,-.001,0,.0002,.001,.005,.03,.2,.5,.8,.97,.995,.999,1,1.001,1.02];
for(const [width,height] of [[320,240],[640,480],[1280,720],[1920,1080],[900,1600],[2560,1080],[3840,2160]]){
 const size=[width,height],margin=size.map(x=>.5/x),h=2*Math.max(1.59,2.79*height/width),view=[h*width/height,h];
 for(const light of [[.45,.83],[-.48,.81],[.74,.69],[-.74,.84]])for(const x of coords)for(const y of coords){
  let occ=0,old=0;
  for(let k=0;k<12;k++){
   const range=.003+.0039*k+.00012*k*k;
   const uv=[x+light[0]*range/view[0],y+light[1]*range/view[1]];
   const edge=uv.map((v,i)=>Math.min(v-margin[i],1-margin[i]-v)*size[i]);
   const safe=uv.map((v,i)=>clamp(v,margin[i],1-margin[i])),valid=s(0,2,Math.min(...edge));
   assert.ok(safe.every((v,i)=>v>=margin[i]&&v<=1-margin[i]));
   if(edge.some(v=>v<=0)){assert.equal(valid,0);unsafe++}
   else if(edge.every(v=>v>=2)){assert.equal(valid,1);inside++}
   else feathered++;
   const bias=.002+.95*h/height+.035*range,gap=.026+(k%3)*.01;
   const overlap=s(bias,bias+.005+.13*range,gap)*(1-s(.038,.119,gap));
   const contribution=overlap*(1-s(.025,.061,range));
   occ+=valid*contribution;old+=contribution;rays++;
  }
  const shade=1-.64*s(.1,6.1,occ),legacy=1-.64*s(.1,6.1,old);
  assert.ok(shade>=legacy-1e-10&&shade>=.36-1e-10&&shade<=1);sums++;
 }
}
assert.ok(unsafe&&inside&&feathered);
console.log(`Directional proximity: ${rays} depth rays, ${unsafe} unsafe samples suppressed, ${inside} interior unchanged, ${feathered} edge-fade cases, ${sums} shadow sums; all pass. Unity rendering required.`);
