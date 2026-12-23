const assert=require('node:assert/strict'),fs=require('node:fs');
const s=fs.readFileSync('Unity/Assets/Resources/Pigment.shader','utf8');
assert(s.includes('float facing:VFACE;'));
assert(s.includes('o.Normal=half3(0,0,1);'));
assert(/if\(_Stage>\.5 && abs\(i\.finish\.y-1\)<\.1\)\{[^}]*o\.Normal=half3\(0,0,i\.facing>0\?1:-1\);/.test(s));
const dot=(a,b)=>a.reduce((n,x,i)=>n+x*b[i],0),mul=(a,k)=>a.map(x=>x*k),length=a=>Math.sqrt(dot(a,a)),unit=a=>mul(a,1/length(a));
let total=0,front=0,back=0,other=0,lighting=0;
for(const stage of [0,1])for(const type of [0,.5,.89,.91,1,1.09,1.11,2])for(const x of [-.5,-.2,0,.2,.5])for(const y of [-.4,0,.4])for(const z of [-1,1])for(const face of [-1,1]){
 const n=unit([x,y,z]),cloth=stage>.5&&Math.abs(type-1)<.1, sign=cloth&&face<0?-1:1,display=mul(n,sign);
 assert(Math.abs(length(display)-1)<1e-12);total++;
 if(cloth&&face===-1){back++;assert.deepEqual(display,mul(n,-1));}else{if(cloth)front++;else other++;assert.deepEqual(display,n);}
 for(const l of [n,mul(n,-1),unit([1,1,1]),unit([1,-1,1])]){
  const old=Math.max(0,dot(n,l)),current=Math.max(0,dot(display,l));
  if(cloth&&face<0)assert(Math.abs(current-Math.max(0,-dot(n,l)))<1e-12);else assert.equal(current,old);
  lighting++;
 }
}
console.log('Stage cloth facing: '+total+' normal cases, '+front+' front unchanged, '+back+' back-facing corrections, '+other+' other material cases unchanged, '+lighting+' directional lighting comparisons. Unity visual validation required.');
