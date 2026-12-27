'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict');
// Use the source body's actual triangles as a bind-pose check. The forehead
// flange must seat in the helmet while the clear panel stays ahead of the
// face. Posed, fitted and falling bodies need separate frame tests.
const field=fs.readFileSync('Unity/Assets/Scripts/FieldMaterials.cs','utf8');
for(const token of ['const int cols=32,glassRows=4,rows=glassRows+1;',
    'Mathf.Lerp(.106f,.115f,t)','Mathf.Lerp(.196f-.089f*sq*sq,.214f-.016f*sq-.079f*sq*sq*sq,t)',
    'Mathf.Lerp(-.018f+.013f*sq,.144f-.012f*sq,t)',
    'if(y>glassRows){points[i].x*=.81f;points[i].y+=.009f;points[i].z+=.045f;}'])
    assert.ok(field.includes(token),'Recompute shield probe dimensions for '+token);
const b=fs.readFileSync('Unity/Assets/StreamingAssets/Expansion/80.bytes');
let next=20;
const v=()=>[0,1,2].map(()=>1000*b.readFloatLE((next+=4)-4));
let head;
for(let j=0;j<b.readInt32LE(16);j++){
 const len=b[next++],name=b.toString('utf8',next,next+len);
 next+=len;
 const pos=v();
 if(name==='Head')head=pos;
}
const count=b.readInt32LE(8);
const points=Array.from({length:count},()=>v().map((x,k)=>x-head[k]));
next+=count*28;
const tris=[];
for(let i=0;i<b.readInt32LE(12);i+=3){
 const tri=[0,1,2].map(()=>points[b.readUInt16LE((next+=2)-2)]);
 if(tri.every(p=>p[1]>-56&&p[2]>50&&Math.abs(p[0])<160))tris.push(tri);
}
// FieldMaterials stores forward as -Z in metres. Probe in the original
// file's positive Z, measured in millimetres relative to its Head bone.
const xyz=(u,v)=>{
 let x=u*2-1,s=x*x,t=Math.min(1,v),k=1-t;
 let q=[x*(106+9*t),k*(-18+13*s)+t*(144-12*s),k*(196-89*s*s)+t*(214-16*s-79*s*s*s)];
 return v>1?[q[0]*.81,q[1]+9,q[2]-45]:q;
};
// Intersect a front-to-back ray with the projected triangle.
function inFront([x,y,z],tri){
 const [[x1,y1,z1],[x2,y2,z2],[x3,y3,z3]]=tri;
 const d=(y2-y3)*(x1-x3)+(x3-x2)*(y1-y3);
 if(Math.abs(d)<1e-8)return Infinity;
 const a=((y2-y3)*(x-x3)+(x3-x2)*(y-y3))/d,bb=((y3-y1)*(x-x3)+(x1-x3)*(y-y3))/d;
 if(a<0||bb<0||a+bb>1)return Infinity;
 return z-a*z1-bb*z2-(1-a-bb)*z3;
}
let nearest=Infinity,within=0,attached=0,minGlobal=1e3,minU,minV;
for(let i=0;i<=128;i++)for(let j=0;j<=31;j++){
 let u=i/128,t=j/32;
 let lu=Math.floor(32*u)/32,lv=Math.floor(4*t)/4;
 let a=32*(u-lu),c=4*(t-lv);
 let pos=xyz(lu,lv).map((x,k)=>(1-Math.max(a,c))*x+Math.min(a,c)*xyz(lu+1/32,lv+.25)[k]+Math.max(a-c,0)*xyz(lu+1/32,lv)[k]+Math.max(c-a,0)*xyz(lu,lv+.25)[k]);
 let gap=tris.reduce((m,t)=>Math.min(m,inFront(pos,t)),1e5);
 if(gap<minGlobal){minGlobal=gap;minU=i;minV=j;}
 if(Math.abs(pos[0])>86||pos[1]>116)continue;
 if(gap<1e3){nearest=Math.min(nearest,gap);within++}
}
for(let i=0;i<=32;i++){
 const p=xyz(i/32,1.25);
 if(tris.some(t=> inFront(p,t)<=0))attached++;
}
assert.equal(attached,33,'Top flange does not reach the fitted helmet footprint');
assert.ok(within>2300&&nearest>24,'Inadequate central facial clearance');
assert.ok(minGlobal>4,'Visor meets the source model at '+minU+','+minV);
console.log('GIGN bind geometry • '+attached+' seated mounts, '+within+' central face samples, minimum '+nearest.toFixed(2)+' mm center and '+minGlobal.toFixed(2)+' mm across the shield');
