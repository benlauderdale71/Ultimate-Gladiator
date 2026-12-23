'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const source=fs.readFileSync(path.resolve(__dirname,'../../../Unity/Assets/Scripts/FighterDynamics.cs'),'utf8');
for(const p of [
 'foreach(int i in soles[side])low=Mathf.Min(low,points[i].y)',
 'float band=Mathf.Clamp01(1-(p.y-low)/.044f)',
 'float w=band*band*(3-2*band)',
 'x+=w*p.x;z+=w*p.z;sum+=w',
 'soleCenters[side]=new Vector3(x/sum,low,z/sum)'
])assert.ok(source.includes(p),'Missing sole center invariant: '+p);
const clamp=v=>Math.max(0,Math.min(1,v));
function center(points,smooth=true){
 const low=Math.min(...points.map(p=>p[1]));
 let x=0,z=0,sum=0;
 for(const p of points){
  const t=clamp(1-(p[1]-low)/.044),w=smooth?t*t*(3-2*t):t;
  x+=p[0]*w;z+=p[2]*w;sum+=w;
 }
 return [x/sum,low,z/sum,sum];
}
let cases=0,edgeCases=0,staticCases=0;
for(const yaw of [-.8,-.4,0,.4,.8])for(const roll of [-.5,-.1,0,.1,.5])for(let k=0;k<=180;k++){
 const t=k/180,points=[];
 for(let i=0;i<9;i++)for(let j=0;j<3;j++){
  const x=(i-4)*.03,z=(j-1)*.04;
  points.push([x*Math.cos(yaw)-z*Math.sin(yaw),.06*t+x*roll*Math.sin(t*Math.PI)+.004*j,z*Math.cos(yaw)+x*Math.sin(yaw)]);
 }
 const now=center(points),old=center(points,false);
 assert.ok(now.every(Number.isFinite)&&now[3]>=1);
 assert.equal(now[1],old[1]);
 for(const dim of [0,2])assert.ok(now[dim]>=Math.min(...points.map(p=>p[dim]))-1e-10&&now[dim]<=Math.max(...points.map(p=>p[dim]))+1e-10);
 if(points.every(p=>p[1]===points[0][1])){assert.ok(Math.abs(now[0]-old[0])<1e-10);staticCases++}
 cases++;
}
for(const span of [.08,.12,.24,.32])for(const eps of [1e-6,1e-5,1e-4]){
 const at=y=>[[-span,0,0],[span,y,0]],newAt=y=>center(at(y))[0],oldAt=y=>center(at(y),false)[0];
 const newSlope=(newAt(.044)-newAt(.044-eps))/eps,oldSlope=(oldAt(.044)-oldAt(.044-eps))/eps;
 assert.ok(Math.abs(newSlope)<Math.abs(oldSlope)*.01);
 assert.equal(newAt(.044+eps),newAt(.044));
 const nearFlat=(newAt(eps)-newAt(0))/eps,oldFlat=(oldAt(eps)-oldAt(0))/eps;
 assert.ok(Math.abs(nearFlat)<Math.abs(oldFlat)*.01);
 edgeCases++;
}
const flat=[[-.1,.01,-.03],[.1,.01,.03],[0,.01,0]];
assert.deepEqual(center(flat),center(flat,false));staticCases++;
console.log(`Sole centers: ${cases} synthetic roll/yaw cases, ${edgeCases} endpoint-slope checks, ${staticCases} coplanar unchanged cases; floor minimum and bounds retained. Unity visual validation required.`);
