'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/ArenaPlate.shader'),'utf8');
for(const p of [
 'float2 plateUV=uv','uv.x=1-abs(frac(uv.x*.5)*2-1)',
 'radius=dot((plateUV-.5)*2,(plateUV-.5)*2)','c=max(c,half3(0,0,0))',
 'return half4(c*_Tint.rgb*(1-.156*saturate(radius))*exp2(-extra*6)*(.4+.6*fade),1)',
 'if(_Contact > .5)','if(_Sprite>.5)'
])assert.ok(source.includes(p),'Missing backdrop vignette invariant: '+p);
const clamp=x=>Math.max(0,Math.min(1,x)),frac=x=>x-Math.floor(x),mirror=u=>1-Math.abs(frac(u*.5)*2-1);
const shade=(u,v)=>1-.156*clamp(4*(u-.5)**2+4*(v-.5)**2);
let center=0,monotonic=0,oldBrightening=0,symmetry=0,colors=0;
for(let i=0;i<=100;i++)for(let j=0;j<=100;j++){
 const x=i/100,y=j/100;
 assert.ok(Math.abs(shade(x,y)-shade(mirror(x),mirror(y)))<1e-12);center++;
}
for(const y of [-2,-1,-.1,0,.25,.5,.75,1,1.1,2,3]){
 let previous=shade(.5,y),priorOld=shade(mirror(.5),mirror(y));
 for(let j=1;j<=500;j++){
  const d=j/100,x=.5+d,next=shade(x,y),old=shade(mirror(x),mirror(y));
  assert.ok(next<=previous+1e-10&&next>=.844-1e-10&&next<=1);
  if(old>priorOld+1e-6)oldBrightening++;
  assert.ok(Math.abs(next-shade(.5-d,y))<1e-10);symmetry++;
  previous=next;priorOld=old;monotonic++;
 }
}
for(const rgb of [[0,0,0],[-.02,.04,.07],[.5,.6,-.1],[.8,1.1,2],[-1,-.2,-.01]])for(const fade of [.1,.4,.844,1]){
 const result=rgb.map(x=>Math.max(0,x)*fade);
 assert.ok(result.every(x=>x>=0&&Number.isFinite(x)));
 for(let i=0;i<3;i++)if(rgb[i]>=0)assert.equal(result[i],rgb[i]*fade);
 colors++;
}
assert.ok(oldBrightening>0);
console.log(`Backdrop vignette: ${center} in-tile equality cases, ${monotonic} outward controls, ${symmetry} left-right comparisons, ${oldBrightening} old repeat brightenings removed, ${colors} nonnegative colour checks; all pass. Unity render validation required.`);
