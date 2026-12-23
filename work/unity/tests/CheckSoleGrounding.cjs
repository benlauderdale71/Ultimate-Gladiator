'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/FightMotion.cs'),'utf8');
for(const part of [
 'if(f.down&&lift>.029f)f.down=false',
 'if(!f.down&&f.unlocking<=0&&lift<.024f)',
 'float vertical=f.down?Mathf.Clamp(-lift,-.024f,.036f):Mathf.Clamp(-lift,0,.036f)',
 'f.ankle=Vector3.LerpUnclamped(f.ankle,goal,1-Mathf.Exp(-dt*(f.down?122:29)))',
 'f.ankle.y=Mathf.Max(f.ankle.y,Mathf.Clamp(-lift,-.024f,.036f))',
 'f.ankle.x=travel;f.ankle.z=f.anchorZ-depth',
 'Vector3 h=hip+Pelvis(side),d=ankle+f.ankle-h'
]) assert.ok(source.includes(part),'Missing visual sole invariant: '+part);
const clamp=(x,a,b)=>Math.min(b,Math.max(a,x));
const step=(prior,lift,down,dt)=>{
 const goal=down?clamp(-lift,-.024,.036):clamp(-lift,0,.036);
 const current=prior+(goal-prior)*(1-Math.exp(-dt*(down?122:29)));
 return Math.max(current,clamp(-lift,-.024,.036));
};
let groundingCases=0,settlingCases=0,swingCases=0;
for(const dt of [1/240,1/120,1/60,1/30,1/15])for(const down of [true,false])
 for(let mm=-80;mm<=150;mm++)for(const prior of [-.024,-.012,0,.012,.036,.10]){
 const lift=mm/1000,now=step(prior,lift,down,dt);
 assert.ok(Number.isFinite(now)&&now>=-.024-1e-10);
 if(lift>=-.036)assert.ok(lift+now>=-1e-10,'Sole below floor in correction budget');
 if(lift<-.036)assert.ok(now>=.036-1e-10,'Deep penetration correction capped');
 if(lift>.024&&!down&&prior>=0) {
  const expected=prior*Math.exp(-dt*29);
  assert.ok(Math.abs(now-expected)<1e-10,'Airborne swing changed unexpectedly');
  swingCases++;
 }
 groundingCases++;
}
for(const dt of [1/240,1/120,1/60,1/30,1/15])for(const lift of [-.036,-.03,-.015,0,.005,.015,.024,.029]){
 let y=.04;
 for(let i=0;i<Math.ceil(.25/dt);i++){
  const next=step(y,lift,true,dt);
  assert.ok(next<=y+1e-10&&lift+next>=-1e-10);y=next;settlingCases++;
 }
 assert.ok(Math.abs(lift+y-Math.max(0,lift-.024))<1e-8);
}
console.log(`Sole grounding: ${groundingCases} height/step cases, ${settlingCases} planted settling steps, ${swingCases} unchanged airborne cases included; all pass. Unity motion validation required.`);
