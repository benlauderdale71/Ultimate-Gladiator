// Offline conversion of the five CDC/NIOSH averaged ISO headforms.
// No dependencies beyond Node. Only the symmetric STL entries are read.
'use strict';
const fs=require('node:fs');
const path=require('node:path');
const zlib=require('node:zlib');
const crypto=require('node:crypto');
const digest=data=>crypto.createHash('sha256').update(data).digest('hex');
const root=path.resolve(__dirname,'../..');
const zip=fs.readFileSync(process.argv.slice(2).find(s=>s!=='--check')||path.join(root,'Unity/Logs/FaceRelief/niosh.zip'));
const pinned='f8633144d49cfd64aea2305edf8244d25d32bf12af596456e00f91ae1d5c5e8b';
if(digest(zip)!==pinned)throw Error('CDC archive checksum mismatch. Inspect version before converting.');
const stl={};
let j=zip.readUInt32LE(zip.lastIndexOf(Buffer.from('504b0506','hex'))+16);
while(zip.readUInt32LE(j)===0x02014b50){
    const off=zip.readUInt32LE(j+42),nl=zip.readUInt16LE(j+28);
    const name=zip.toString('utf8',j+46,j+46+nl);
    const size=zip.readUInt32LE(j+20);
    j+=46+nl+zip.readUInt16LE(j+30)+zip.readUInt16LE(j+32);
    if(!name.endsWith('_symmetry.stl'))continue;
    const start=off+30+zip.readUInt16LE(off+26)+zip.readUInt16LE(off+28);
    stl[path.basename(name,'_symmetry.stl')]=zip.subarray(start,start+size);
}
// X is lateral, Y up and positive Z anterior in these meshes. Rasterize
// triangle interiors into a frontmost depth buffer at half-millimetre pitch.
const W=361,H=401;
function project(data){
    const z=new Float64Array(W*H).fill(-Infinity);
    const p=[];
    let count=0;
    for(const m of data.matchAll(/vertex\s+(\S+)\s+(\S+)\s+(\S+)/g)){
        p.push(+m[1]*2+180,+m[2]*2+260,+m[3]);
        if(p.length!==9)continue;
        const [x,y,a,u,v,b,r,s,c]=p;
        p.length=0;count++;
        if(Math.max(a,b,c)<15)continue;
        const loX=Math.max(0,Math.ceil(Math.min(x,u,r))),hiX=Math.min(W-1,Math.floor(Math.max(x,u,r)));
        const loY=Math.max(0,Math.ceil(Math.min(y,v,s))),hiY=Math.min(H-1,Math.floor(Math.max(y,v,s)));
        const det=(u-x)*(s-y)-(r-x)*(v-y);
        if(Math.abs(det)<1e-9)continue;
        for(let q=loY;q<=hiY;q++)for(let t=loX;t<=hiX;t++){
            const f=((t-x)*(s-y)-(q-y)*(r-x))/det;
            const g=((q-y)*(u-x)-(t-x)*(v-y))/det;
            if(f< -1e-7||g< -1e-7||f+g>1.0000001)continue;
            const index=q*W+t;
            z[index]=Math.max(z[index],a+f*(b-a)+g*(c-a));
        }
    }
    if(p.length||count<250000)throw Error('Truncated STL');
    function sample(x,y){
        const i=2*x+180,j=2*y+260,k=Math.floor(j)*W+Math.floor(i);
        const u=i%1,v=j%1;
        return (1-v)*((1-u)*z[k]+u*z[k+1])+v*((1-u)*z[k+W]+u*z[k+W+1]);
    }
    return {sample,count};
}
// The IPD inputs are the constructed headform measurements in Table 4
// of Zhuang et al. (2010), not the survey population means.
const forms=[['small',59],['medium',62],['large',71],['Long_narrow',62],['Short_Wide',67]];
const bytes=Buffer.alloc(65*136*forms.length*2);
const log=[];
for(const [page,[name,ipd]] of forms.entries()){
    const {sample,count}=project(zlib.inflateRawSync(stl[name]).toString('ascii'));
    const bilateral=(x,y)=>(sample(x,y)+sample(-x,y))*.5;
    // Patched orbital rims lack pupils. Register vertical position at the
    // inner orbital depression, then centre depth on the two eye sites.
    const q=ipd/64;
    let eyeY=4;
    const socket=y=>bilateral(18*q,y)+bilateral(21*q,y);
    for(let y=4.5;y<=20;y+=.5)if(socket(y)<socket(eyeY))eyeY=y;
    const eyeZ=bilateral(ipd/2,eyeY);
    const depth=(x,y)=>(bilateral(x*q,y*q+eyeY)-eyeZ)/q;
    let nose=-1,tipY=0,unsupported=0;
    for(let y=-98;y<=37;y++)for(let x=0;x<=64;x++){
        let mm=depth(x,y);
        if(!Number.isFinite(mm)){mm=-80;unsupported++;}
        if(x===0&&mm>nose){nose=mm;tipY=y;}
        if(x<=40&&y>=-65&&mm< -64)throw Error(name+' missing central depth');
        bytes.writeInt16LE(Math.round(mm*100),2*((136*page+y+98)*65+x));
    }
    if(!(nose>24&&nose<47&&tipY>=-45&&tipY<=-20&&Math.abs(depth(32,0))<.0001))
        throw Error('Landmark mismatch '+name+' '+nose+' '+tipY);
    log.push({name,triangles:count,ipd,eyeY,eyeZ:+eyeZ.toFixed(3),tipY,tipDepth:+nose.toFixed(3),unsupported});
}
const target=path.join(root,'Unity/Assets/Resources/Desktop/HeadformDepth.bytes');
if(process.argv.includes('--check')){
    if(!fs.readFileSync(target).equals(bytes))throw Error('HeadformDepth.bytes has drifted');
}else fs.writeFileSync(target,bytes);
console.table(log);
console.log('SHA-256',digest(bytes));
