'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Resources/Portrait.cginc'),'utf8');
for(const p of [
 'float corneaGlint(float2 position,float2 width,float2 dx,float2 dy)',
 'float2 variance=(dx*dx+dy*dy)/12','float2 broad=1+1.38629436*width*width*variance',
 'exp2(-dot(q*q,1/broad))*rsqrt(broad.x*broad.y)',
 'float reflection=windowReflection(p,_FocusOffset,dxMM,dyMM)',
 'float2 offset=baseP-halfRay.xy*5.7',
 'corneaGlint(offset,float2(1.16,1.77),dx,dy)',
 'corneaGlint(offset+float2(0,.43),float2(.54,1.39),dx,dy)',
 'corneaGlint(secondary,float2(1.64,1.93),dx,dy)',
 'return .85*glint+.15*span+.22*bounce',
 'dxMM.y-.03*p.x*dxMM.x','dyMM.y-.03*p.x*dyMM.x',
 'corneaGlint(float2(p.x,p.y+3.93-.015*p.x*p.x),float2(.096,2.64),tearDx,tearDy)',
 'highlight=lerp(highlight,aperture*density*(reflection*.87+meniscus*.24),safe)'
])assert.ok(source.includes(p),'Missing cornea filter invariant: '+p);
const broad=(w,dx,dy)=>1+1.38629436*w*w*(dx*dx+dy*dy)/12;
const lobe=(p,w,b)=>Math.pow(2,-p*p*w*w/b)/Math.sqrt(b);
let energyCases=0,glintCases=0,zeroCases=0,tearCases=0;
for(const [wx,wy] of [[1.16,1.77],[.54,1.39],[1.64,1.93],[.096,2.64]])for(const dx of [0,.01,.1,.3,.75,1.5,3])for(const dy of [0,.02,.15,.5,1,2,3]){
 const bx=broad(wx,dx,dy*.2),by=broad(wy,dx*.2,dy);
 let intX=0,intY=0;
 for(let i=0;i<1000;i++){
  const t=-6+(i+.5)*.012;
  intX+=lobe(t*Math.sqrt(bx)/wx,wx,bx)*.012*Math.sqrt(bx)/wx;
  intY+=lobe(t*Math.sqrt(by)/wy,wy,by)*.012*Math.sqrt(by)/wy;
 }
 const expected=Math.PI/(Math.log(2)*wx*wy);
 assert.ok(Math.abs(intX*intY-expected)<1e-6);
 energyCases++;
 for(const x of [-4,-1,0,1,4])for(const y of [-4,-1,0,1,4]){
  const g=lobe(x,wx,bx)*lobe(y,wy,by);
  assert.ok(g>=0&&g<=1&&Number.isFinite(g));
  if(dx===0&&dy===0){assert.ok(Math.abs(g-Math.pow(2,-x*x*wx*wx-y*y*wy*wy))<1e-12);zeroCases++}
  glintCases++;
 }
 for(const x of [-10,-5,0,5,10]){
  const tearDy=dy-.03*x*dx,bt=broad(2.64,dx*.2-.03*x*dx,tearDy);
  assert.ok(bt>=1&&Number.isFinite(bt));tearCases++;
 }
}
console.log(`Cornea highlights: ${energyCases} integrated-energy checks, ${glintCases} glint evaluations, ${zeroCases} zero-footprint unchanged cases, ${tearCases} tear-line gradient cases; all pass. Unity visual validation required.`);
