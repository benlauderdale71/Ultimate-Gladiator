'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/FighterSurface.cs'),'utf8');
for(const p of [
 'static float FabricFloor(float offset,float pointHeight)','if(offset>=0)return offset',
 'float available=Mathf.Max(0,pointHeight-.019f)','if(available<=0)return 0',
 'float margin=Mathf.Min(.006f,available)','float start=available-margin',
 'if(request<=start)return offset','Mathf.Clamp01((request-start)/(2*margin))',
 'return -(start+margin*(2*t-t*t))','d.y=FabricFloor(d.y,points[j].y)'
])assert.ok(source.includes(p),'Missing fabric floor invariant: '+p);
const clamp=x=>Math.max(0,Math.min(1,x));
function floor(offset,height){
 if(offset>=0)return offset;
 const available=Math.max(0,height-.019);
 if(available<=0)return 0;
 const margin=Math.min(.006,available),start=available-margin,request=-offset;
 if(request<=start)return offset;
 const t=clamp((request-start)/(2*margin));
 return -(start+margin*(2*t-t*t));
}
let cases=0,upward=0,exact=0,soft=0,slopeCases=0;
for(let i=-20;i<=200;i++)for(let j=-150;j<=50;j++){
 const height=i*.001,offset=j*.001,actual=floor(offset,height),available=Math.max(0,height-.019);
 assert.ok(Number.isFinite(actual));
 if(offset>=0){assert.equal(actual,offset);upward++}
 else{
  assert.ok(actual>=offset-1e-10&&actual<=1e-10&&actual>=-available-1e-10);
  assert.ok(height+actual>=Math.min(height,.019)-1e-10);
  if(-offset<=available-Math.min(.006,available)){assert.equal(actual,offset);exact++}
  else if(actual>offset+1e-10&&actual>-available+1e-10)soft++;
 }
 cases++;
}
for(const h of [.0192,.02,.021,.025,.04,.1,.2])for(const frac of [1e-5,1e-4]){
 const available=h-.019,margin=Math.min(.006,available),start=available-margin,end=available+margin,eps=margin*frac;
 const f=q=>-floor(-q,h);
 if(start>0)assert.ok(Math.abs((f(start)-f(start-eps))/eps-1)<1e-8);
 assert.ok(Math.abs((f(start+eps)-f(start))/eps-1)<.0001);
 assert.ok(Math.abs((f(end)-f(end-eps))/eps)<.0001);
 assert.ok(Math.abs(f(end+eps)-available)<1e-10);
 slopeCases++;
}
assert.ok(soft>0);
console.log(`Fabric floor: ${cases} displacement/height cases, ${upward} upward and ${exact} free-motion cases unchanged, ${soft} eased contact cases, ${slopeCases} boundary derivative checks; all pass. Unity visual validation required.`);
