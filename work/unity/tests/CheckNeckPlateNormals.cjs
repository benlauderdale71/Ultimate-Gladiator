'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/ShoulderGuard.cs'),'utf8');
for(const p of [
 'int plate=k*97*11,index=plate+row*97+col',
 'plate+row*97+Math.Min(96,col+1)','plate+Math.Min(10,row+1)*97+col',
 'var n=Vector3.Cross(down,across)','if(n.sqrMagnitude>1e-16f)',
 'n/=Mathf.Sqrt(n.sqrMagnitude)','if(Vector3.Dot(n,restAxes[index])<0)n=-n',
 'restAxes[index]=n','var hinge=Quaternion.AngleAxis(neckLatch[band].value,Vector3.right)',
 'for(int i=band*sheet;i<(band+1)*sheet;i++)',
 'guardVertices[i]=m.MultiplyPoint3x4(pivot+hinge*(restGuard[i]-pivot))',
 'guardNormals[i]=m.MultiplyVector(hinge*restAxes[i]).normalized'
])assert.ok(source.includes(p),'Missing neck plate invariant: '+p);
const clamp=x=>Math.max(0,Math.min(1,x)),ramp=(a,b,x)=>{let t=clamp((x-a)/(b-a));return t*t*(3-2*t)};
const dot=(a,b)=>a.reduce((n,x,i)=>n+x*b[i],0),sub=(a,b)=>a.map((x,i)=>x-b[i]),norm=a=>Math.sqrt(dot(a,a)),mul=(a,k)=>a.map(x=>x*k),unit=a=>mul(a,1/norm(a)),cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const points=[],previous=[],normals=[];
for(let k=0;k<4;k++)for(let row=0;row<=10;row++)for(let i=0;i<=96;i++){
 const u=i/96,v=row*.1,t=(k+v*1.2)*.25,angle=(u-.5)*Math.PI/180*(244-23*t);
 const x=Math.sin(angle),z=Math.cos(angle),ridge=row===0||row===10?-.006:row===9?.002:0;
 const r=.115+.063*t-.004*k+ridge+.008*ramp(.31,.84,t)*ramp(.05,.75,z);
 points.push([x*r,1.605-.169*t+.009*(1-z),z*(r+.009+.022*t)-.005]);
 previous.push(unit([x,.37+(row===10?-.91:0),z]));
}
let cases=0,legacy=0,edges=0,smallCross=0,mirrors=0,posed=0;
for(let k=0;k<4;k++)for(let row=0;row<=10;row++)for(let col=0;col<=96;col++){
 const plate=k*97*11,index=plate+row*97+col;
 const across=sub(points[plate+row*97+Math.min(96,col+1)],points[plate+row*97+Math.max(0,col-1)]);
 const down=sub(points[plate+Math.min(10,row+1)*97+col],points[plate+Math.max(0,row-1)*97+col]);
 let n=cross(down,across);assert.ok(dot(n,n)>1e-16);
 if(norm(n)<1e-5)smallCross++;
 n=unit(n);if(dot(n,previous[index])<0)n=mul(n,-1);
 assert.ok(Math.abs(norm(n)-1)<1e-10&&dot(n,previous[index])>=0);
 for(const tangent of [across,down]){
  assert.ok(Math.abs(dot(n,unit(tangent)))<1e-10);
  if(Math.abs(dot(previous[index],unit(tangent)))>.01)legacy++;
 }
 // Hinging one rigid sheet must leave every point at its own
 // distance from the lacing and rotate its normal with the face.
 const pivot=[0,1.605-.04225*k,.109+.017*k];
 const p=sub(points[index],pivot);
 for(const pitch of [-1.55,-.45,.45,1.55]){
  const angle=pitch*k*Math.PI/180,c=Math.cos(angle),s=Math.sin(angle);
  const rotate=([x,y,z])=>[x,c*y-s*z,s*y+c*z];
  const q=rotate(p),normal=rotate(n);
  assert.ok(Math.abs(norm(q)-norm(p))<1e-10);
  if(!k)assert.ok(norm(sub(p,q))<1e-10);
  for(const edge of [across,down]){
   const moved=sub(rotate(sub(p,edge)),q);
   assert.ok(Math.abs(norm(moved)-norm(edge))<1e-10);
   assert.ok(Math.abs(dot(normal,unit(moved)))<1e-10);
  }
  posed++;
 }
 if(row===0||row===10||col===0||col===96)edges++;
 normals.push(n);cases++;
}
for(let k=0;k<4;k++)for(let row=0;row<=10;row++)for(let col=0;col<48;col++){
 const a=normals[k*97*11+row*97+col],b=normals[k*97*11+row*97+96-col];
 assert.ok(Math.abs(a[0]+b[0])<1e-10&&Math.abs(a[1]-b[1])<1e-10&&Math.abs(a[2]-b[2])<1e-10);mirrors++;
}
console.log(`Neck plate normals: ${cases} real rest-geometry vertices, ${edges} edge vertices, ${legacy} old nonperpendicular tangent comparisons corrected, ${smallCross} small cross products normalized, ${mirrors} bilateral checks, ${posed} hinged positions passed. Unity visual validation required.`);
