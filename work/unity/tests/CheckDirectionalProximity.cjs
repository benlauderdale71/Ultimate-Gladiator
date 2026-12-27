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

// Compare the projected view-space offset against two direct projections.
// Exercise asymmetric positions, both directions in Z and the image border.
for(const part of ['start+slope*(range/max(.001,expected))','expected-LinearEyeDepth(raw)','reach+2.5/screenSize'])assert.ok(source.includes(part));
let film=0,fast=0;
for(const [w,h] of [[3840,2160],[1280,720],[1024,768]]){
 for(const z of [.23,.5,1,2,5,11])for(const fov of [27,40,61,87]){
  const fy=.5/Math.tan(fov*Math.PI/360);
  for(const [f,pixels] of [[fy,h],[fy*h/w,w]])for(const u of coords)for(const dz of [-.74,-.2,.1,.55,.92]){
   const x=z*(u-.5)/f,dx=Math.sqrt(1-dz*dz)*(dz>0?-1:1);
   const slope=f*dx+(u-.5)*dz,inside=Math.min(u,1-u)>.061*Math.abs(slope)/(z-.061*Math.abs(dz))+2.5/pixels;
   for(let k=0;k<12;k++){
    const r=.003+.0039*k+.00012*k*k,depth=z-r*dz,uv=u+slope*r/depth;
    assert.ok(Math.abs(uv-(.5+f*(x+dx*r)/depth))<1e-12);
    if(inside){assert.ok(Math.min(uv,1-uv)*pixels>=2.5);fast++}
    film++;
   }
  }
 }
}
assert.ok(fast>0&&film>fast);
console.log('Perspective shadow rays',film,'inside feather-safe bounds',fast);

// Check the unrolled perspective path using float32 arithmetic near the
// transition. An offset ramp must match the guarded path inside the screen.
for(const part of ['[branch] if(safe){','start+slope*(r/max(.001,expected))',
 'smoothstep(0,.005+.13*r,gap-bias)','[loop]for(int k=0;k<12;k++)'])assert.ok(source.includes(part));
{
 const F=Math.fround;
 let n=0,peak=0;
 for(let k=0;k<12;k++)for(const pitch of [0,.00007,.0003,.0008,.0015,.0028,.01,.023]){
   const r=F(.003+.0039*k+.00012*k*k);
   assert.ok(r<=.061);
   const bias=F(.002+.95*pitch+.035*r);
   const span=F(.005+.13*r),end=F(F(bias+.005)+F(.13*r));
   for(let i=-16;i<=1040;i++){
     const gap=F(bias+(i/1024)*span);
     const original=s(0,1,F(F(gap-bias)/F(end-bias)));
     const fastPath=s(0,1,F(F(gap-bias)/span));
     peak=Math.max(peak,Math.abs(original-fastPath));n++;
   }
 }
 assert.ok(peak<.000002,'Interior transition exceeds precision budget');
 console.log('Perspective float32 transition cases',n,'maximum difference',peak);
}
