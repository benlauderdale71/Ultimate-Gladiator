'use strict'
// Lay short facial hairs on the actual visible surface of each rig. Rasterise
// front-facing landmarks once here, then track the skinned triangles in Unity.
const fs=require('node:fs'),path=require('node:path'),sharp=require('sharp')
const root=path.resolve(__dirname,'../../Unity/Assets/Resources')
const W=172,H=414,output=[],offsets=[0]
async function groom(id){
  if(id===10)return [] // Jaguar mask
  const b=fs.readFileSync(path.join(root,'Models',id+'.bytes'))
  const e=fs.readFileSync(path.join(root,'Desktop','Face'+id+'.bytes'))
  const face=new Float32Array(e.buffer,e.byteOffset+16,5)
  const cx=(face[0]+face[1])/2,cy=face[2],cz=(face[3]+face[4])/2
  const m=64/(face[1]-face[0])
  const n=b.readUInt32LE(4),end=b.readUInt32LE(12)+16
  const p=new Float32Array(b.buffer,b.byteOffset+16,n*3)
  const uv=new Float32Array(b.buffer,b.byteOffset+16+n*24,n*2)
  const tri=new Uint16Array(b.buffer,b.byteOffset+16+n*40,(end-16-n*40)/2)
  const {data,info}=await sharp(b.subarray(end+4,end+4+b.readUInt32LE(end))).removeAlpha().raw().toBuffer({resolveWithObject:true})
  const hits=new Array(W*H),depth=new Float32Array(W*H).fill(-34)
  const X=i=>(p[3*i]*1000-cx)*m+86,Y=i=>176-(p[3*i+1]*1000-cy)*m,Z=i=>(p[3*i+2]*1000-cz)*m
  for(let k=0;k<tri.length;k+=3){
    const a=tri[k],b=tri[k+1],c=tri[k+2]
    const ax=X(a),bx=X(b),cx=X(c),ay=Y(a),by=Y(b),cy=Y(c)
    const l=Math.max(0,Math.ceil(Math.min(ax,bx,cx))),r=Math.min(W-1,Math.floor(Math.max(ax,bx,cx)))
    const t=Math.max(0,Math.ceil(Math.min(ay,by,cy))),bottom=Math.min(H-1,Math.floor(Math.max(ay,by,cy)))
    if(l>r||t>bottom)continue
    const den=(by-cy)*(ax-cx)+(cx-bx)*(ay-cy)
    if(Math.abs(den)<1e-5)continue
    for(let y=t;y<=bottom;y++)for(let x=l;x<=r;x++){
      const s=((by-cy)*(x-cx)+(cx-bx)*(y-cy))/den
      const u=((cy-ay)*(x-cx)+(ax-cx)*(y-cy))/den,h=1-s-u
      if(s<0||u<0||h<0)continue
      const i=x+W*y,z=s*Z(a)+u*Z(b)+h*Z(c)
      if(z<=depth[i])continue
      depth[i]=z
      hits[i]={a,b,c,s,u,h}
    }
  }
  let seed=179+id*117
  const rnd=()=>((seed=Math.imul(seed,1664525)+1013904223)>>>0)/4294967296
  const records=[]
  for(let i=0;i<hits.length;i++){
    if(!hits[i])continue
    const x=i%W-86,y=176-Math.floor(i/W),w=Math.abs(x)
    const brow=y>=7&&y<22&&w>=13&&w<=51&&depth[i]<15&&![0,1,3,6,12].includes(id)
    const lip=[4,7,11,14,15,16].includes(id)&&y< -36&&y> -58&&w<32&&y< -39-.26*w&&y> -50-.37*w
    const chin=[4,7,11,14,16].includes(id)&&y< -69&&y> -102&&w<(id===7?45:19)
    const jaw=id===7&&w>33&&w<58&&y< -24&&y> -87&&w>51+.32*y
    const locks=id===3&&depth[i]>14&&y< -81&&y> -226&&w<70+.14*y
    const whisker=[5,8,9,12,13].includes(id)&&y< -68&&y>(id===13?-198:id===5?-142:-119)&&
        depth[i]>-12&&w<52+(.13*(y+80))&&w>Math.max(0,29+.85*(y+64))
    const curl=id===7&&y< -81&&y> -131&&w<50
    if(!(brow||lip||chin||jaw||locks||curl||whisker))continue
    const {a,b,c,s,u,h}=hits[i]
    const at=j=>s*uv[2*a+j]+u*uv[2*b+j]+h*uv[2*c+j]
    const j=3*(Math.floor(at(0)*info.width)+Math.floor(at(1)*info.height)*info.width)
    const [red,g,blue]=data.subarray(j,j+3)
    const light=.25*red+.6*g+.15*blue
    if(!locks&&!curl&&!whisker&&(!(light>14&&light<(id===15?115:id===7?63:95))||red-blue>43||blue-red>28))continue
    if(whisker&&(id===5?light<74||red-blue>28:id===13?light>181||red<blue+14:light>82||red-blue>38))continue
    if(locks&&(light<17||light>181||blue>red+11))continue
    if(curl&&light>56)continue
    if(rnd()>(locks?.76:whisker?.54:curl?.69:brow?.75:lip?.84:.6))continue
    const buf=Buffer.alloc(12)
    buf.writeUInt16LE(a);buf.writeUInt16LE(b,2);buf.writeUInt16LE(c,4)
    buf[6]=Math.floor(s*255);buf[7]=Math.floor(u*255)
    buf[8]=Math.round((brow?2.2+2*rnd():lip?3.4+4*rnd():5+6*rnd())*16)
    buf[9]=Math.round(128+Math.sign(x)*(brow?84:lip?51:10)+34*(rnd()-.5))
    buf[10]=Math.floor(rnd()*256);buf[11]=locks?2:curl?3:whisker?4:brow?1:0
    records.push(buf)
  }
  // Cover the crown, sides and back by triangle area. A front raster
  // misses the silhouette and leaves a sharp boundary in a turned pose.
  if([7,11,13,17,18,19].includes(id)){
    const cropped=id===7||id===19
    const density=id===7?.205:id===19?.058:id===17?.044:.089
    const coord=(i,k)=>p[3*i+k]*1000*m
    for(let j=0;j<tri.length;j+=3){
      const a=tri[j],b=tri[j+1],c=tri[j+2]
      if(Math.min(Y(a),Y(b),Y(c))>192)continue
      const [x,y,z]=[0,1,2].map(k=>coord(b,k)-coord(a,k))
      const [u,v,w]=[0,1,2].map(k=>coord(c,k)-coord(a,k))
      const count=Math.floor(.5*density*Math.hypot(y*w-z*v,z*u-x*w,x*v-y*u)+rnd())
      for(let q=0;q<count;q++){
        const r=Math.sqrt(rnd()),s=1-r,t=r*rnd(),h=r-t
        const level=176-(s*Y(a)+t*Y(b)+h*Y(c))
        const side=Math.abs(s*X(a)+t*X(b)+h*X(c)-86)
        const depth=s*Z(a)+t*Z(b)+h*Z(c)
        if(side>106||level>271||depth < -234)continue
        const hairline=id===7?69:id===17?86:id===19?46:45
        if(level<hairline&&!(id!==7&&id!==17&&level> -18&&(side>56||depth< -82)))continue
        const at=k=>s*uv[a*2+k]+t*uv[b*2+k]+h*uv[c*2+k]
        const off=3*(Math.floor(at(0)*info.width)+info.width*Math.floor(at(1)*info.height))
        const red=data[off],g=data[off+1],blue=data[off+2]
        const light=.25*red+.6*g+.15*blue
        if(light>(id===13?143:78)||red-blue>(id===13?55:21)||g-blue>24)continue
        const buf=Buffer.alloc(12)
        buf.writeUInt16LE(a);buf.writeUInt16LE(b,2);buf.writeUInt16LE(c,4)
        buf[6]=Math.floor(s*255);buf[7]=Math.floor(t*255)
        buf[9]=Math.round(128+67*(rnd()-.5));buf[10]=Math.floor(rnd()*256)
        buf[11]=cropped?5:6;records.push(buf)
      }
    }
  }
  return records
}
async function bake(){
  for(let i=0;i<20;i++){
    const rows=await groom(i)
    console.log(i,rows.length)
    output.push(...rows);offsets.push(output.length)
  }
  const header=Buffer.alloc(88)
  header.write('GRM1')
  offsets.forEach((n,i)=>header.writeUInt32LE(n,4+i*4))
  const data=Buffer.concat([header,...output])
  const file=path.join(root,'Desktop','Groom.bytes')
  if(process.argv.includes('--check'))require('node:assert/strict')(fs.readFileSync(file).equals(data))
  else fs.writeFileSync(file,data)
}
bake().catch(e=>{console.error(e);process.exitCode=1})
