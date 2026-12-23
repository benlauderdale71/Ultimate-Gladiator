'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/Armaments.shader'),'utf8');
for(const p of [
 'if(_Surface==5){','float2 panelPixel=abs(ddx(panel))+abs(ddy(panel))',
 'dot(panelPixel,float2(2560,2250))','toothKeep=1-smoothstep(1.2,3.141593,toothSpan)',
 'dot(panelPixel,float2(1200,1550))+min(2,toothSpan)*toothKeep',
 'twillKeep=1-smoothstep(1.2,3.141593,twillSpan)',
 'float woven=.075*tooth+.062*twill','if(_Surface==5)o.Metallic=0',
 'o.Metallic=_Surface==4?0:_Metallic*metalFactor*(1-.94*blood)',
 'if(_Surface==9)o.Metallic=0','if(_Surface==8)o.Metallic=0',
 'o.Metallic=lerp(o.Metallic,.72,inlay*(1-blood))'
])assert.ok(source.includes(p),'Missing hide finish invariant: '+p);
const clamp=x=>Math.max(0,Math.min(1,x)),smooth=(a,b,x)=>{let t=clamp((x-a)/(b-a));return t*t*(3-2*t)};
let filters=0,shadeCases=0,fullAvg=0,metalCases=0,otherCases=0;
const pixel=[0,.00001,.0001,.00025,.0005,.001,.002,.004,.008,.016];
for(const dx of pixel)for(const dy of pixel){
 const toothSpan=2560*dx+2250*dy,toothKeep=1-smooth(1.2,3.141593,toothSpan);
 const twillSpan=1200*dx+1550*dy+Math.min(2,toothSpan)*toothKeep,twillKeep=1-smooth(1.2,3.141593,twillSpan);
 assert.ok(toothKeep>=0&&toothKeep<=1&&twillKeep>=0&&twillKeep<=1);
 if(toothSpan>=3.141593)assert.equal(toothKeep,0);
 if(twillSpan>=3.141593)assert.equal(twillKeep,0);
 for(let j=0;j<360;j++){
  const tooth=Math.sin(j*.047)*Math.sin(j*.133)*toothKeep;
  const twill=Math.sin(j*.053+tooth)*twillKeep,woven=.075*tooth+.062*twill;
  assert.ok(Math.abs(woven)<=.137+1e-10&&1+woven>0&&Number.isFinite(woven));
  if(toothKeep===0&&twillKeep===0){assert.ok(woven===0);fullAvg++}
  shadeCases++;
 }
 filters++;
}
for(let surface=0;surface<=9;surface++)for(const alloy of [0,.045,.34,.68,1])for(const blood of [0,.1,.3,.7,1])for(const patina of [0,.5,1]){
 const metal=alloy*(1-.59*patina)*(1-.94*blood);
 const base=surface===4?0:metal,now=[5,8,9].includes(surface)?0:base;
 if([4,5,8,9].includes(surface))assert.equal(now,0);else{assert.equal(now,metal);otherCases++}
 for(const amount of [0,.33,1]){
  const inlay=amount*(1-blood);
  const finish=now+(.72-now)*inlay;
  assert.ok(finish>=0&&finish<=1);
  if(blood===1||amount===0)assert.equal(finish,now);
  if(surface===5)assert.ok(Math.abs(finish-.72*inlay)<1e-9);
 }
 metalCases++;
}
console.log(`Hide finish: ${filters} phase-filter cases, ${shadeCases} shade samples (${fullAvg} fully averaged), ${metalCases} metallic-isolation cases (${otherCases} other types unchanged); all pass. Unity rendering required.`);
