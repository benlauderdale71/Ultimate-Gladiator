'use strict'
const fs=require('node:fs'), path=require('node:path')
const root=path.resolve(__dirname,'../../Unity/Assets/Resources')
function relief(bytes) {
  const view=new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength)
  const n=view.getInt32(4,true),bytesInRig=view.getInt32(12,true)
  if(view.getUint32(0,true)!==0x31574247)throw Error('Expected GBW1')
  const p=new Float32Array(bytes.buffer,bytes.byteOffset+16,n*3)
  const normals=new Float32Array(bytes.buffer,bytes.byteOffset+16+n*12,n*3)
  const tri=new Uint16Array(bytes.buffer,bytes.byteOffset+16+n*40,(bytesInRig-n*40)/2)
  // Weld split UVs before fitting a tangent plane to the one-ring.
  const weld=new Map(),ids=new Int32Array(n),adj=new Map()
  const avg=new Float64Array(n*3)
  for(let i=0;i<n;i++){
    const k=[0,1,2].map(j=>Math.round(p[3*i+j]*50000)).join(',')
    if(!weld.has(k)){weld.set(k,i);adj.set(i,new Set())}
    let a=ids[i]=weld.get(k)
    for(let j=0;j<3;j++)avg[3*a+j]+=normals[3*i+j]
  }
  for(let i=0;i<tri.length;i++){
    let a=ids[tri[i]],b=ids[tri[i%3===2?i-2:i+1]]
    if(a!==b){adj.get(a).add(b);adj.get(b).add(a)}
  }
  const result=new Uint8Array(n),curv=new Float32Array(n)
  for(const [a,neighbors] of adj){
    let sum=0,weight=0
    const nx=avg[a*3],ny=avg[a*3+1],nz=avg[a*3+2]
    const norm=Math.max(.00001,Math.sqrt(nx*nx+ny*ny+nz*nz))
    for(const b of neighbors){
      const x=p[a*3]-p[b*3],y=p[a*3+1]-p[b*3+1],z=p[a*3+2]-p[b*3+2]
      const len=Math.sqrt(x*x+y*y+z*z)
      if(len<.0004||len>.094)continue
      const w=.018/(.018+len)
      sum+=w*(nx*x+ny*y+nz*z)/(norm*len)
      weight+=w
    }
    curv[a]=sum/Math.max(weight,.01)
  }
  for(const [a,neighbors] of adj){
    let local=0
    for(const b of neighbors)local+=curv[b]
    const edge=curv[a]-.55*local/Math.max(1,neighbors.size)
    result[a]=Math.round(128+127*Math.max(-1,Math.min(1,edge*4.7)))
  }
  for(let i=0;i<n;i++)result[i]=result[ids[i]]
  return result
}
const maps=Array.from({length:20},(_,i)=>relief(new Uint8Array(fs.readFileSync(path.join(root,'Models',i+'.bytes')))))
const header=Buffer.alloc(88)
header.writeUInt32LE(0x31524757)
let offset=header.length
maps.forEach((map,i)=>{header.writeUInt32LE(offset,4+4*i);offset+=map.length})
header.writeUInt32LE(offset,84)
const file=path.join(root,'Desktop','Ridges.bytes')
const output=Buffer.concat([header,...maps])
if(process.argv.includes('--check'))require('node:assert/strict')(fs.readFileSync(file).equals(output))
else fs.writeFileSync(file,output)
