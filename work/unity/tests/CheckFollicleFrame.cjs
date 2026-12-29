const assert=require('node:assert/strict'),fs=require('node:fs');
const source=fs.readFileSync('Unity/Assets/Scripts/FighterFibres.cs','utf8');
assert(source.includes('PoseNormal(roots[a]*s+roots[b]*t+roots[c]*h,roots[a])'));
assert(source.includes('var forwardHair=head.MultiplyVector(Vector3.back);'));
assert(source.includes('PoseNormal(Vector3.LerpUnclamped(nn,forwardHair,.71f),nn)'));
assert(source.includes('tangent=lateral.sqrMagnitude>upright.sqrMagnitude?lateral:upright'));
const dot=(a,b)=>a.reduce((n,x,i)=>n+x*b[i],0), scale=(a,s)=>a.map(x=>x*s), add=(a,b)=>a.map((x,i)=>x+b[i]);
const norm=(a,f=[0,1,0])=>dot(a,a)>1e-10?scale(a,1/Math.sqrt(dot(a,a))):dot(f,f)>1e-10?scale(f,1/Math.sqrt(dot(f,f))):[0,1,0];
const project=(a,n)=>add(a,scale(n,-dot(a,n))),cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const near=(a,b)=>assert(Math.abs(a-b)<1e-9);
const dirs=[[1,0,0],[-1,0,0],[0,1,0],[0,-1,0],[0,0,1],[0,0,-1],[1,1,1],[-1,1,-1]].map(a=>norm(a));
let samples=0,shortened=0,collapsed=0,frames=0,fallbacks=0;
for(const a of dirs)for(const b of dirs)for(const c of dirs)for(let i=0;i<=8;i++)for(let j=0;j<=8-i;j++){
  let raw=add(add(scale(a,i/8),scale(b,j/8)),scale(c,1-(i+j)/8)), n=norm(raw,a);
  near(dot(n,n),1); near(Math.sqrt(dot(scale(n,.00034),scale(n,.00034))),.00034);
  samples++; if(dot(raw,raw)<.999999)shortened++; if(dot(raw,raw)<=1e-10)collapsed++;
  let braid=norm(add(scale(n,.29),[0,0,-.71]),n);near(dot(braid,braid),1);
}
for(const n of dirs)for(const a of [...dirs,n,scale(n,-1),[0,0,0]])for(const width of [.00019,.00034,.001]){
 let t=project(a,n); if(dot(t,t)<=1e-10){const l=project([1,0,0],n),u=project([0,1,0],n);t=dot(l,l)>dot(u,u)?l:u;fallbacks++;}
 const p=norm(t),span=scale(norm(cross(p,n)),width);
 near(dot(p,n),0);near(dot(span,p),0);near(dot(span,n),0);near(Math.sqrt(dot(span,span)),width);frames++;
}
assert(shortened>0&&collapsed>0&&fallbacks>0);
console.log('Follicle frames: '+samples+' interpolated roots, '+shortened+' shortened inputs, '+collapsed+' cancelled inputs, '+frames+' ribbon frames, '+fallbacks+' tangent fallbacks.');
