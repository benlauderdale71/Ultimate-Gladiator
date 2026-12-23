'use strict';
const fs=require('node:fs'), assert=require('node:assert/strict'), path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/WetFloor.shader'),'utf8');
for(const part of [
  'p=clamp(p,margin,1-margin)', 'ReflectionFootprint(sampleUV,blur+margin)',
  'float contactFeather=smoothstep(0,.045,depth)', 'wet*falloff*contactFeather*safe',
  'if(wet>0)', 'ring*contactFeather*falloff'
]) assert.ok(source.includes(part), 'Shader missing invariant: '+part);
const smooth=(a,b,v)=>{const t=Math.min(1,Math.max(0,(v-a)/(b-a)));return t*t*(3-2*t)};
const clamp=(v,a,b)=>Math.min(b,Math.max(a,v));
let cases=0,unsafeLegacy=0;
for(const [width,height] of [[1600,900],[900,1600],[2560,1080],[640,480]]) {
 const view=[2*1.59*width/height,2*1.59], margin=[.5/width,.5/height];
 for(const venue of [0,1,2,3]) for(const flip of [false,true]) {
  const wet=[.095,.42,.265,0][venue],rough=[.77,1,1.32,.77][venue];
  for(const line of [.08,.15,.3,.55,.75]) for(const depth of [0,.00001,.02,.045,.2,.5,.815,1.25]) {
   const h=depth/view[1];
   for(const u of [0,.001,.03,.2,.5,.8,.97,.999,1]) for(const ripple of [-1,0,1]) {
    const scatter=clamp(depth*3,0,1),ring=venue===1?.5:0;
    const s=[u+(.033*ripple*scatter+.017*ring)/view[0],line+h*1.43+.015*ripple*scatter/view[1]];
    const blur=view.map((v,i)=>Math.max((.012+.06*scatter)*rough/v,2*margin[i]));
    const extent=blur.map((v,i)=>v+margin[i]);
    const safe=smooth(0,.045,Math.min(...s.map((v,i)=>Math.min(v,1-v)-extent[i])));
    const amount=wet*(1-smooth(.05,.815,depth))*smooth(0,.045,depth)*safe*(.87+.13*ripple);
    assert.ok(amount>=0&&amount<=wet+1e-9);
    if(depth===0||depth>=.815||venue===3) assert.equal(amount,0);
    if(s.some(v=>v<0||v>1)) { unsafeLegacy++; assert.equal(amount,0); }
    for(const tap of [s,[s[0]+blur[0],s[1]],[s[0]-blur[0],s[1]],[s[0],s[1]+blur[1]],[s[0],s[1]-blur[1]]]) {
      const p=tap.map((v,i)=>clamp(v,margin[i],1-margin[i]));
      if(flip)p[1]=1-p[1];
      for(let i=0;i<2;i++)assert.ok(p[i]>=margin[i]-1e-12&&p[i]<=1-margin[i]+1e-12);
    }
    cases++;
   }
  }
 }
}
assert.ok(unsafeLegacy>0,'Must exercise formerly out-of-frame taps');
console.log(`Wet-floor reflection math: ${cases} cases; ${unsafeLegacy} former out-of-frame center samples suppressed. Unity render validation still required.`);
