'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const shader=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/Mantle.shader'),'utf8');
for(const p of [
 'floor(t)*(2*halfWidth)+clamp(frac(t)-(.5-halfWidth),0,2*halfWidth)',
 'ThreadIntegral(t+.5*w,halfWidth)-ThreadIntegral(t-.5*w,halfWidth)',
 'ThreadCoverage(q.x*24,.375,pixel.x*24)', 'ThreadCoverage(q.y*24,.375,pixel.y*24)',
 'thin.x+thin.y-thin.x*thin.y','dot(pixel,float2(1550,2721))','dot(pixel,float2(171,310))',
 'o.Emission=o.Albedo*.024', 'if(_Role==13)'
])assert.ok(shader.includes(p),'Missing mantle invariant: '+p);
const clamp=(x,a,b)=>Math.max(a,Math.min(b,x)),frac=x=>x-Math.floor(x);
const integral=(t,h)=>Math.floor(t)*2*h+clamp(frac(t)-(.5-h),0,2*h);
const cover=(t,h,f)=>{const w=Math.max(.001,f);return clamp((integral(t+w/2,h)-integral(t-w/2,h))/w,0,1)};
const smooth=(a,b,v)=>{const x=clamp((v-a)/(b-a),0,1);return x*x*(3-2*x)};
let coverageCases=0,averageCases=0,frequencyCases=0,unionCases=0;
for(const h of [.022,.27,.375])for(const f of [0,.001,.015,.05,.2,.75,1,2,4,10]){
 for(let i=-100;i<=100;i++){
  const t=i/23,c=cover(t,h,f);
  assert.ok(c>=0&&c<=1);
  assert.ok(Math.abs(c-cover(t+1,h,f))<1e-9);
  if(Number.isInteger(f)&&f>=1)assert.ok(Math.abs(c-2*h)<1e-9);
  coverageCases++;
 }
 let sum=0;
 for(let k=0;k<2000;k++)sum+=cover((k+.5)/2000,h,f);
 assert.ok(Math.abs(sum/2000-2*h)<.0005,'Average thread area changed');
 averageCases++;
}
for(const dx of [0,.00001,.0001,.0005,.001,.002,.005,.01,.02,.05])for(const dy of [0,.00001,.0001,.0005,.001,.002,.005,.01,.02,.05]){
 const fine=1-smooth(1.2,3.141593,1550*dx+2721*dy);
 const medium=1-smooth(1.2,3.141593,171*dx+310*dy);
 assert.ok(fine>=0&&fine<=medium&&medium<=1);
 if(1550*dx+2721*dy>=3.141593)assert.equal(fine,0);
 if(171*dx+310*dy>=3.141593)assert.equal(medium,0);
 frequencyCases++;
 for(const x of [0,.1,.3,.5,.7,.9])for(const y of [0,.1,.3,.5,.7,.9]){
  const a=cover(x,.022,dx*6.5),b=cover(y,.022,dy*6.5),u=a+b-a*b;
  assert.ok(u>=Math.max(a,b)-1e-9&&u<=1+1e-9);
  unionCases++;
 }
}
console.log(`Mantle threads: ${coverageCases} periodic coverage samples, ${averageCases} area averages, ${frequencyCases} frequency-filter cases, ${unionCases} tartan union cases; all pass. Unity visual validation required.`);
