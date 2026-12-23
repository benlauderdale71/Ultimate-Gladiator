'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/ArenaEffects.cs'),'utf8');
for(const part of [
  'Mathf.Clamp01(Mathf.Min(t,1-t)/width)', 'return u*u*(3-2*u)',
  'WeatherEdge(x,.065f)*WeatherEdge(y,.085f)',
  'WeatherEdge(petalX,.065f)*WeatherEdge(petalY,.10f)',
  'tint.a*=petalFade*visibility', 'tint.a*=fade*visibility',
  '(.14f+.17f*seed)*fade*visibility', 'low?90:venue==1?440:220',
  'if(preview)return'
]) assert.ok(source.includes(part),'Weather implementation invariant missing: '+part);
const frac=n=>n-Math.floor(n), edge=(t,w)=>{const u=Math.min(1,Math.max(0,Math.min(t,1-t)/w));return u*u*(3-2*u)};
let boundaryCases=0,samples=0;
for(const w of [.065,.085,.10]) {
  for(const d of [0,1e-8,.00001,.001,.01,w/2,w,2*w]) {
    assert.ok(Math.abs(edge(d,w)-edge(1-d,w))<1e-12);
    assert.ok(edge(d,w)>=0&&edge(d,w)<=1);
    boundaryCases++;
  }
  assert.equal(edge(0,w),0); assert.equal(edge(1,w),0);
  assert.equal(edge(.5,w),1);
  assert.ok(edge(.00001,w)<1e-6&&edge(.99999,w)<1e-6);
}
for(const low of [false,true]) for(const venue of [0,1,2,3]) {
  let count=low?90:venue===1?440:220;
  for(const clock of [0,.0167,.1,1,2.5,10,60,300,3600,86400]) for(let j=1;j<=count;j++) {
    const seed=frac(j*.417019),speed=.55+frac(j*.733),foreground=j%5===0;
    const x=frac(j*.618034+clock*.009+Math.sin(j+clock*.923)*.011);
    const y=frac(j*.347+clock*speed*(venue===1?-1.08:venue===2?-.089:.074));
    const fade=edge(x,.065)*edge(y,.085),vis=foreground?.68:1;
    const alpha=venue===1&&foreground?(.46+.20*seed)*edge(frac(j*.618+clock*.04),.065)*edge(frac(j*.347-clock*.115*speed),.10)*vis:
      (venue===1?.14+.17*seed:venue===2?.42+.26*seed:venue===0?.42+.28*seed:.24+.22*seed)*fade*vis;
    assert.ok(Number.isFinite(alpha)&&alpha>=0&&alpha<=1);
    if(foreground)assert.ok(alpha<=.68);
    if(venue!==1||!foreground) {
      assert.ok(alpha<=fade*vis+1e-12);
      if(x===0||y===0)assert.equal(alpha,0);
    }
    samples++;
  }
}
console.log(`Arena weather: ${boundaryCases} wrap symmetry cases; ${samples} particle samples; all fades finite/bounded. Unity visual validation still required.`);
