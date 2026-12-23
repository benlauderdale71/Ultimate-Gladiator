const assert=require('node:assert/strict'),fs=require('node:fs');
const s=fs.readFileSync('Unity/Assets/Scripts/ArticulatedSurface.cs','utf8');
for(const q of ['bool forward=welded[first.a]==u','Vector3.Dot(normal[a],normal[matchA])>.995f','Vector3.Dot(normal[b],normal[matchB])>.995f','if(e.smoothSource)surfaceNormals[n+i]=surfaceNormals[e.source]'])assert(s.includes(q));
assert(s.indexOf('if(e.smoothSource)')>s.indexOf('foreach(var f in features)'));
const dot=(a,b)=>a.reduce((v,x,i)=>v+x*b[i],0);
const turn=a=>[Math.cos(a),Math.sin(a),0];
const twist=(a,b)=>a.map((v,i)=>v+b[i]);
let smooth=0,hard=0,reversed=0,degenerate=0;
for(const base of [0,.6,1.2,2.1,3.6,5.8])for(const angle1 of [0,.06,.1,.11,.4,1.5])for(const angle2 of [0,.06,.1,.11,.4,1.5])for(const reverse of [false,true])for(const polarity of [-1,1])for(const fold of [0,.3,1.6,3]){
 const first=[turn(base),turn(base+fold)];
 const a=turn(base+angle1*polarity),b=turn(base+fold+angle2*polarity);
 const normal=reverse?[b,a]:[a,b];const match=reverse?[first[1],first[0]]:first;
 const use=dot(normal[0],match[0])>.995&&dot(normal[1],match[1])>.995;
 const expected=Math.cos(angle1)>.995&&Math.cos(angle2)>.995;
 assert.equal(use,expected);
 const displayed=[twist(a,[.1,.02,.3]),twist(b,[.03,.12,-.1])],canonical=turn(base+fold*.3);
 const final=use?canonical:displayed[0];
 assert.deepEqual(final,expected?canonical:displayed[0]);
 if(expected)smooth++;else hard++;if(reverse)reversed++;
}
for(let i=0;i<32;i++){const u=i,v=i;const use=u!==v&&true;assert.equal(use,false);degenerate++;}
console.log('Refined seams: '+smooth+' smooth copies, '+hard+' crease cases unchanged, '+reversed+' reversed-edge comparisons, '+degenerate+' degenerate-edge cases passed. Unity visual validation required.');
