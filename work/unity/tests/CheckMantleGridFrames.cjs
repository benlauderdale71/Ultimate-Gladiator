const assert=require('node:assert/strict'),fs=require('node:fs');
const source=fs.readFileSync('Unity/Assets/Scripts/Mantle.cs','utf8');
for(const q of ['Vector3.Cross(gridAcross,along)','Vector3.ProjectOnPlane(gridAcross,n)','train.SetNormals(mantleNormals);train.SetTangents(mantleTangents)'])assert(source.includes(q));
const dot=(a,b)=>a.reduce((r,x,i)=>r+x*b[i],0),sub=(a,b)=>a.map((x,i)=>x-b[i]),mul=(a,k)=>a.map(x=>x*k);
const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const norm=(a,b=[0,1,0])=>dot(a,a)>1e-10?mul(a,1/Math.sqrt(dot(a,a))):dot(b,b)>1e-10?mul(b,1/Math.sqrt(dot(b,b))):[0,1,0];
const frame=(across,along,prior=[1,0,0])=>{let n=norm(cross(across,along),prior),t=norm(sub(across,mul(n,dot(across,n))),cross(along,n));if(Math.abs(dot(t,n))>.001)t=norm(cross(n,Math.abs(n[1])<.9?[0,1,0]:[1,0,0]),[0,0,1]);return[n,t]};
const near=(a,b)=>assert(Math.abs(a-b)<1e-8);
let samples=0,edges=0,normalCases=0,degenerate=0;
for(const time of [0,.2,.7,1.2,2.8,5,9])for(const length of [.79,.88,1.06])for(const flow of [-1,0,1])for(const anchorY of [.4,1.5]){
  const width=length===.79?.69:length===.88?.84:1;
  const grid=Array.from({length:29*33},(_,i)=>{let j=Math.floor(i/33),c=i%33,t=j/28,u=2*c/32-1,open=1-Math.exp(-5*t),drag=.09*Math.sin(t*4+time)*t,back=.205*open+.19*t+.042*Math.sin(t*3.14)-drag,fall=Math.min(length,Math.max(.06,anchorY-.088))*t,lift=Math.min(.7*fall,.102*open+.39*Math.max(0,-drag)),wave=u*13+1.5*t+Math.sin(time*4-t*5+u*3)*t,seam=.044*Math.sin(wave)+.012*Math.sin(wave*2.4);
  return[-back+u*(.061+.123*t)*width+seam*open,Math.max(.022,anchorY-fall+lift+.035*t*u*u+.038*Math.sin(time*5+u*4)*t*t),u*(.142+.128*open)*width+.12*open+.055*t*flow+.024*Math.cos(wave)*open];});
  for(let j=0;j<29;j++)for(let c=0;c<33;c++){
   const a=sub(grid[j*33+Math.min(32,c+1)],grid[j*33+Math.max(0,c-1)]),b=sub(grid[Math.min(28,j+1)*33+c],grid[Math.max(0,j-1)*33+c]),[n,t]=frame(a,b);
   near(dot(n,n),1);near(dot(t,t),1);near(dot(n,t),0);
   if(dot(cross(a,b),cross(a,b))>1e-10){near(dot(n,a),0);near(dot(n,b),0);assert(dot(cross(n,t),b)>=-1e-10);normalCases++;}
   samples++;if(j===0||j===28||c===0||c===32)edges++;
  }
}
for(const a of [[0,0,0],[1,0,0],[0,1,0],[0,0,1]])for(const p of [[1,0,0],[0,1,0],[0,0,1]]){const [n,t]=frame(a,mul(a,2),p);near(dot(n,n),1);near(dot(t,t),1);near(dot(n,t),0);degenerate++;}
console.log('Mantle frames: '+samples+' grid vertices, '+edges+' edge frames, '+normalCases+' nondegenerate tangent-plane checks, '+degenerate+' collapsed derivative cases. Unity visual validation required.');
