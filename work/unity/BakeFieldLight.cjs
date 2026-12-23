// Per-vertex garment folds, surface exposure and silhouette relief for the
// skinned character stream. Bake in metric bind space, before posing.
// A disk at each triangle centroid approximates its solid angle. Close
// cavities, open edges and broad occlusion are integrated separately.
const fs=require('fs');
const folder='Unity/Assets/StreamingAssets/Expansion/';
const out='Unity/Assets/Resources/FieldLight/';
fs.mkdirSync(out,{recursive:true});
function bake(id) {
 const fd=fs.openSync(folder+id+'.bytes','r');
 const buf=Buffer.alloc(4*1024*1024);fs.readSync(fd,buf,0,buf.length,0);fs.closeSync(fd);
 let n=buf.readUInt32LE(8),tri=buf.readUInt32LE(12),o=20;
 for(let i=0;i<buf.readUInt32LE(16);i++)o+=13+buf[o];
 let p=new Float32Array(3*n),normal=new Float32Array(3*n);
 for(const a of [p,normal])for(let j=0;j<a.length;j++,o+=4)a[j]=buf.readFloatLE(o);
 o+=16*n;
 let cells=new Map(),c=.056,offsets=[];
 for(let x=-2;x<=2;x++)for(let y=-2;y<=2;y++)for(let z=-2;z<=2;z++)offsets.push(x+y*64+z*4096);
 const key=(x,y,z)=>Math.floor(x/c)+64*Math.floor(y/c)+4096*Math.floor(z/c);
 for(let i=0;i<tri;i+=3){
   let a=buf.readUInt16LE(o+2*i)*3,b=buf.readUInt16LE(o+2*i+2)*3,d=buf.readUInt16LE(o+2*i+4)*3;
   let x=(p[a]+p[b]+p[d])/3,y=(p[a+1]+p[b+1]+p[d+1])/3,z=(p[a+2]+p[b+2]+p[d+2])/3;
   let u=p[b]-p[a],v=p[b+1]-p[a+1],w=p[b+2]-p[a+2],s=p[d]-p[a],t=p[d+1]-p[a+1],h=p[d+2]-p[a+2];
   let ar=.5*Math.hypot(v*h-w*t,w*s-u*h,u*t-v*s)/Math.PI;
   if(ar<1e-10)continue;
   let k=key(x,y,z),bucket=cells.get(k);if(!bucket)cells.set(k,bucket=[]);
   bucket.push(x,y,z,(normal[a]+normal[b]+normal[d])/3,(normal[a+1]+normal[b+1]+normal[d+1])/3,(normal[a+2]+normal[b+2]+normal[d+2])/3,ar);
 }
 let result=Buffer.alloc(12+n*4);result.write('FLD1');result.writeUInt32LE(id,4);result.writeUInt32LE(n,8);
 let sum=0;
 for(let i=0;i<n;i++){
   let j=i*3,x=p[j],y=p[j+1],z=p[j+2],nx=normal[j],ny=normal[j+1],nz=normal[j+2],k=key(x,y,z);
   let broad=0,fold=0,edge=0,weight=0;
   for(let offset of offsets){
     const a=cells.get(k+offset);if(!a)continue;
     for(let h=0;h<a.length;h+=7){
       let u=a[h]-x,v=a[h+1]-y,w=a[h+2]-z,r2=u*u+v*v+w*w;if(r2>.0121||r2<1e-9)continue;
       let ar=a[h+6],dot=u*nx+v*ny+w*nz;
       if(r2<.0013){
         let f=ar/(.000095+r2)*(1-r2/.0013);
         edge+=f*dot/Math.sqrt(r2+.000016);weight+=f;
       }
       if(dot<.00055)continue;
       let den=1/(r2+ar+.000003);
       let opposed=Math.max(0,-u*a[h+3]-v*a[h+4]-w*a[h+5]);
       let d=(dot-.00055)*opposed*ar*den*den;
       broad+=d*(1-r2/.0121);fold+=d*.00065/(r2+.00065);
     }
   }
   let j0=12+i*4;
   result[j0]=Math.round(255*Math.exp(-1.83*broad));
   result[j0+1]=Math.round(255*Math.exp(-3.35*fold));
   result[j0+2]=Math.round(255*Math.min(1,Math.max(0,.5-1.42*edge/Math.max(1e-6,weight))));
   result[j0+3]=255;sum+=result[j0];
 }
 if(sum<=n*70||sum>=n*254.99)throw Error('Check exposure '+id);
 fs.writeFileSync(out+id+'.bytes',result);
 console.log(id,n,(sum/n).toFixed(2));
}
let ids=process.argv.slice(2).map(Number);
if(!ids.length)ids=fs.readdirSync(folder).filter(f=>/^\d+\.bytes$/.test(f)).map(f=>parseInt(f,10));
ids.forEach(bake);
