// Derive the articulated, clothed fighter's exposed limbs from the MakeHuman CC0 body.
const fs=require('fs'), hm=__dirname+'/human/',dest=__dirname+'/../../Unity/Assets/Resources/Desktop/';
const {Vector3:V}=require('three');
const base=fs.readFileSync(hm+'base.obj','utf8').split(/\r?\n/),p=base.filter(x=>x.startsWith('v ')).map(x=>x.slice(2).trim().split(/\s+/).map(Number)),sk=JSON.parse(fs.readFileSync(hm+'default.mhskel')),w=JSON.parse(fs.readFileSync(hm+'default_weights.mhw')).weights;
for(let [f,weight] of [['caucasian-male-young',1],['universal-male-young-maxmuscle-averageweight',.74],['universal-male-young-maxmuscle-maxweight',.26]])for(let l of fs.readFileSync(hm+f+'.target','utf8').split(/\r?\n/)){if(!/^\d/.test(l))continue;let [i,...q]=l.split(/\s+/).map(Number);for(let j=0;j<3;j++)p[i][j]+=weight*q[j]}
const joint=name=>sk.joints[name].reduce((a,i)=>p[i].map((x,k)=>a[k]+x/sk.joints[name].length),[0,0,0]);
const head=n=>joint(sk.bones[n].head),tail=n=>joint(sk.bones[n].tail);
const point=a=>new V(.1*a[0],.1*a[1],-.1*a[2]);
const A=n=>point(head(n+'.R')), B=n=>point(tail(n+'.R')), sub=(a,b)=>a.clone().sub(b);
const shoulder=A('upperarm01'),elbow=A('lowerarm01'),wrist=A('wrist'),hip=A('upperleg01'),knee=A('lowerleg01'),ankle=A('foot');
const index=A('finger2-1'),little=A('finger5-1'),middle=A('finger3-1'), thumb=sub(index,little);
function frame(a,b,ref){
  const axis=sub(b,a),length=axis.length(),z=axis.normalize(),x=ref.clone().cross(z).normalize(),y=z.clone().cross(x);
  return {length, local(t){const d=sub(t,a);return [x.dot(d),y.dot(d),z.dot(d)]}};
}
const palm=frame(wrist,middle,thumb), upper=frame(shoulder,elbow,sub(wrist,elbow)),lower=frame(elbow,wrist,sub(shoulder,elbow));

const front=new V(0,0,-1),up=new V(0,1,0),sole=frame(ankle,ankle.clone().add(front),up);
const groups=[],frames=[];
function add(f,...names){frames.push(f);groups.push(names)}
add(upper,'upperarm01','upperarm02');
add(lower,'lowerarm01');
add(frame(elbow,wrist,thumb),'lowerarm02');
add(palm,'wrist','metacarpal1','metacarpal2','metacarpal3','metacarpal4');
for(let i=1;i<=5;i++)for(let k=1;k<=3;k++){
  let n='finger'+i+'-'+k;
  add(frame(A(n),B(n),i===1?sub(middle,wrist):thumb),n);
}
add(frame(hip,knee,front),'upperleg01','upperleg02');
add(frame(knee,ankle,front),'lowerleg01','lowerleg02');
add(sole,'foot');
for(let i=1;i<=5;i++)add(sole,...Array.from({length:i===1?2:3},(_,k)=>'toe'+i+'-'+(k+1)));
const source=p.map(v=>({v:point(v),skin:new Map(),sum:0}));
for(const [i,names] of groups.entries())for(const n of names)for(const [id,value] of w[n+'.R']){
 const a=source[id];a.skin.set(i,(a.skin.get(i)||0)+value);a.sum+=value;
}
for(const a of source)for(const [i,x] of a.skin)a.skin.set(i,x/a.sum);
const tex=base.filter(l=>l.startsWith('vt ')).map(l=>l.substring(3).trim().split(/\s+/).map(Number));
let faces=base.slice(base.indexOf('g body'),base.indexOf('g helper-tights')).filter(l=>l.startsWith('f '))
.map(l=>l.slice(2).trim().split(/\s+/).map(t=>t.split('/').map(n=>+n-1)))
.filter(face=>face.every(([i])=>{
 const a=source[i];
 if(a.sum<.025)return false;
 return a.skin.keys().next().value<19 ? upper.local(a.v)[2]>.008 : a.v.y<hip.y-.025;
})&&face.reduce((s,[i])=>s+source[i].sum,0)>.89);
function combine(ids){
 const v=new V(),skin=new Map();
 for(const id of ids){
   const a=source[id];v.addScaledVector(a.v,1/ids.length);
   for(const [k,x] of a.skin)skin.set(k,(skin.get(k)||0)+x/ids.length);
 }
 return {v,skin};
}
// Subdivide across UV seams in object space. UV interpolation stays within each island.
function refine(quads){
 const out=[],edges=new Map(),adj=new Map(),smoothed=new Map();
 function mean(verts){
   return [source.push(combine(verts.map(e=>e[0])))-1,tex.push([0,1].map(k=>verts.reduce((r,p)=>r+tex[p[1]][k]/verts.length,0)))-1];
 }
 for(const f of quads){
   const c=mean(f),mid=f.map((a,i)=>{
     const b=f[(i+1)%4],key=Math.min(a[0],b[0])*1e6+Math.max(a[0],b[0]),m=mean([a,b]);
     if(edges.has(key)){const e=edges.get(key);smoothed.set(e.id,combine([a[0],b[0],e.c,c[0]]));m[0]=e.id;}
     else edges.set(key,{id:m[0],c:c[0]});
     if(!adj.has(a[0]))adj.set(a[0],[]);
     adj.get(a[0]).push([b[0],c[0]]);
     return m;
   });
   f.forEach((a,i)=>out.push([a,mid[i],c,mid[(i+3)%4]]));
 }
 for(const [id,n] of adj)if(n.length>2)smoothed.set(id,combine(n.flatMap(([e,c])=>[e,c,...Array(n.length-2).fill(id)])));
 for(const [id,a] of smoothed)source[id]=a;
 return out;
}
faces=refine(faces);
const vertices=[],lookup=new Map(),triangles=[],seams=[],weld=new Map();
for(const f of faces){
 const [a,b,c,d]=f.map(([i,t])=>{
   const key=i+'/'+tex[t].join('/');
   if(!lookup.has(key)){
     const j=vertices.length;
     if(weld.has(i))seams.push([weld.get(i),j]);else weld.set(i,j);
     lookup.set(key,j);vertices.push({...source[i],uv:tex[t]});
   }return lookup.get(key);
 });
 triangles.push(a,c,b,a,d,c);
}
let data=Buffer.alloc(128*vertices.length+4*triangles.length+8192),at=0;
const int=x=>at=data.writeInt32LE(x,at),flt=x=>{if(!Number.isFinite(x))throw Error('invalid vector');at=data.writeFloatLE(x,at)},vec=x=>x.forEach(flt);
[0x414e5431,vertices.length,triangles.length,seams.length].forEach(int);
frames.forEach(f=>flt(f.length));
for(let i=1;i<=5;i++){vec(palm.local(A('finger'+i+'-1')));vec(sole.local(A('toe'+i+'-1')))}
// Reject any accidental cuts through hands, elbows, knees or feet.
const boundary=new Map();
for(const f of faces)f.forEach(([a],j)=>{
 const b=f[(j+1)%4][0];
 if(!boundary.delete(b+'-'+a))boundary.set(a+'-'+b,a);
});
for(const id of boundary.values()){
 const a=source[id],bone=[...a.skin].sort((l,r)=>r[1]-l[1])[0][0];
 if(bone!==0&&bone!==19)throw Error('Unexpected opening at bone '+bone);
}
const feet=vertices.filter(a=>a.skin.has(21)||[...a.skin.keys()].some(k=>k>=22)).map(a=>sole.local(a.v));
const bounds=[0,1,2].map(k=>[Math.min(...feet.map(q=>q[k])),Math.max(...feet.map(q=>q[k]))]);
vec([bounds[1][0],...bounds[2]]);
for(const {v,skin,uv} of vertices){
 vec(uv);
 const s=[...skin].sort((a,b)=>b[1]-a[1]).slice(0,4),sum=s.reduce((r,x)=>r+x[1],0);
 for(let j=0;j<4;j++){
   const [id,weight]=s[j]||[0,0];int(id);flt(weight/sum);const q=frames[id].local(v);
   if(id===0){
     // Cap the axillary cut within the shoulder leather, away from the deltoid.
     const z=q[2],r=Math.hypot(q[0],q[1]);
     const s=Math.min(1,(.066+.014*Math.min(1,Math.max(0,(z-.055)/.046)))/Math.max(.0001,r));
     q[0]*=s;q[1]*=s;
     q[1]+=Math.max(0,q[1])*.15*Math.exp(-Math.pow((z-.143)/.047,2));
   }
   if(id===19){q[0]+=.012;q[1]-=.017}
   if(id===20){q[0]-=.006;q[1]+=.017*Math.sin(Math.PI*Math.max(0,q[2])/.437)}
   vec(q);
 }
}
triangles.forEach(int);seams.flat().forEach(int);
const mesh=data.subarray(0,at),texture=fs.readFileSync(hm+'athlete.png');
const assert=require('node:assert/strict');
assert.equal(frames.length,27);
assert.equal(triangles.length%3,0);
assert(vertices.length*2<65536);
assert.equal(texture.readUInt32BE(16),2048);
assert.equal(texture.readUInt32BE(20),2048);
const count=frames.map(()=>0);
for(const a of vertices){
 const main=[...a.skin.entries()].sort((l,r)=>r[1]-l[1])[0];
 assert(main[1]>0);count[main[0]]++;
 assert(a.uv.every(x=>Number.isFinite(x)&&x>=0&&x<=1));
}
assert(count.every(n=>n>0),'Joint with no skin coverage');
if(process.argv.includes('--check')){
 assert(fs.readFileSync(dest+'Athlete.bytes').equals(mesh),'Regenerate the limb rig');
 assert(fs.readFileSync(dest+'AthleteSkin.bytes').equals(texture),'Regenerate the skin chart');
}else{
 fs.writeFileSync(dest+'Athlete.bytes',mesh);
 fs.writeFileSync(dest+'AthleteSkin.bytes',texture);
}
console.log(2*vertices.length,'vertices',2*triangles.length/3,'triangles',2*frames.length,'weighted joints');
