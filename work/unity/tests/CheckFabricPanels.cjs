'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/FighterSurface.cs'),'utf8');
for(const part of [
 'const int Columns=13,Rows=16','if(dt>.12f||dt<0)','sub<ticks&&h>0',
 'var trial=drape[i]+h*drift[i]','var relative=trial-pin','const float limit=.031f',
 'drape[i]=pin+Vector3.ClampMagnitude(relative,limit)',
 'float escape=Vector3.Dot(drift[i]-drift[i-Columns],outward)',
 'if(escape>0)drift[i]-=outward*escape'
])assert.ok(source.includes(part),'Missing panel constraint invariant: '+part);
const C=13,R=16,N=C*R,z=()=>Array.from({length:N},()=>[0,0,0]);
const add=(a,b)=>a.map((x,i)=>x+b[i]),sub=(a,b)=>a.map((x,i)=>x-b[i]),mul=(a,k)=>a.map(x=>x*k),dot=(a,b)=>a.reduce((x,v,i)=>x+v*b[i],0),len=a=>Math.sqrt(dot(a,a)),clip=(v,a,b)=>Math.min(b,Math.max(a,v));
let frames=0,panelChecks=0,projections=0,corrections=0,pauses=0,resets=0;
for(const cadence of [1/30,1/60,1/120])for(const role of [0,5,12,18])for(const power of [1,2,4]){
 let drape=z(),drift=z(),priorTurn=0;
 for(let frame=0;frame<240;frame++){
  const time=frame*cadence,turn=60*Math.sin(time*7),flow=power*Math.sin(time*3),velocity=power*Math.cos(time*5);
  let dt=frame===100?.2:frame%53===0?-.01:frame%41===0?0:cadence;
  if(dt>.12||dt<0){drape=z();drift=z();priorTurn=turn;resets++;continue}
  const spin=clip((turn-priorTurn)*.003/Math.max(.005,dt),-1,1);priorTurn=turn;
  const ticks=Math.max(1,Math.ceil(dt*120)),h=dt/ticks;
  const before=JSON.stringify([drape,drift]);
  for(let t=0;t<ticks&&h>0;t++){
   for(let r=1;r<R;r++)for(let c=0;c<C;c++){
    const i=r*C+c,depth=r/(R-1),side=(c-2)*.5,wave=Math.sin(time*5.3+role-depth*4+side*2.7);
    const eddy=wave*(.006+.009*Math.abs(flow)),lag=-flow*.094-.041*velocity+.029*spin;
    const target=[lag+eddy,.27*Math.abs(lag)+eddy*.32,.027*Math.abs(velocity)+.036*spin*side+eddy+side*.013*flow];
    const pull=sub(mul(target,depth*depth),drape[i]),across=sub(add(drape[c>0?i-1:i],drape[c<C-1?i+1:i]),mul(drape[i],2));
    drift[i]=add(drift[i],mul(sub(add(add(mul(pull,136),mul(sub(drape[i-C],drape[i]),224)),mul(across,92)),mul(drift[i],16)),h));
   }
   for(let i=C;i<N;i++){
    const pin=drape[i-C],relative=sub(add(drape[i],mul(drift[i],h)),pin),mag=len(relative);
    drape[i]=add(pin,mag>.031?mul(relative,.031/mag):relative);
    if(mag>.031){
     projections++;const outward=mul(relative,1/mag),escape=dot(sub(drift[i],drift[i-C]),outward);
     if(escape>0){drift[i]=sub(drift[i],mul(outward,escape));corrections++}
     assert.ok(dot(sub(drift[i],drift[i-C]),outward)<=1e-10);
    }
    assert.ok(len(sub(drape[i],drape[i-C]))<=.031+1e-10);
    assert.ok(drape[i].concat(drift[i]).every(Number.isFinite));panelChecks++;
   }
  }
  if(dt===0){assert.equal(JSON.stringify([drape,drift]),before);pauses++}
  frames++;
 }
}
assert.ok(projections>0&&corrections>0&&pauses>0&&resets>0);
console.log(`Fabric panels: ${frames} frames, ${panelChecks} panel constraints, ${projections} projections, ${corrections} outward corrections, ${pauses} preserved pauses, ${resets} resets; all pass. Unity visual validation required.`);
