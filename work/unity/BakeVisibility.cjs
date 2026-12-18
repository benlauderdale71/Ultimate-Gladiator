'use strict'
// Bake the angular distribution of blocked light and a wider-band sculpt
// field on the actual topology. Use the same vertex order as the CPU rig.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict')
const root=path.resolve(__dirname,'../../Unity/Assets/Resources')
const {min,max,floor,ceil,sqrt,round,cos,sin,abs}=Math
function bake(id){
  const b=fs.readFileSync(path.join(root,'Models',id+'.bytes'))
  assert.equal(b.readUInt32LE(0),0x31574247)
  const n=b.readUInt32LE(4), count=(b.readUInt32LE(12)-40*n)/2
  const p=new Float32Array(b.buffer,b.byteOffset+16,3*n)
  const normal=new Float32Array(b.buffer,b.byteOffset+16+12*n,3*n)
  const tri=new Uint16Array(b.buffer,b.byteOffset+16+40*n,count)
  const out=Buffer.alloc(4*n), M=640, K=96
  const px=new Float64Array(n),py=new Float64Array(n),pz=new Float64Array(n)
  const depth=new Float32Array(M*M), moment=new Float64Array(5*n)
  // Fibonacci directions over the full sphere. Orthographic shadow maps
  // use the fighter bounds, with the y origin at the waist.
  for(let pass=0;pass<K;pass++){
    const y=(pass+.5)*2/K-1,r=sqrt(1-y*y),c=cos(pass*2.39996323),s=sin(pass*2.39996323)
    const x=c*r,z=s*r
    depth.fill(-10)
    for(let i=0;i<n;i++){
      let a=p[i*3],b=p[i*3+1]-.99,d=p[i*3+2]
      px[i]=M*(.5+(.45*(s*a-c*d)))
      py[i]=M*(.5+.45*(b*r-y*(a*c+d*s)))
      pz[i]=a*x+b*y+d*z
    }
    for(let i=0;i<count;i+=3){
      let a=tri[i],b=tri[i+1],d=tri[i+2]
      let ax=px[a],ay=py[a],bx=px[b],by=py[b],dx=px[d],dy=py[d]
      let l=max(0,ceil(min(ax,bx,dx))),h=min(M-1,floor(max(ax,bx,dx)))
      let t=max(0,ceil(min(ay,by,dy))),end=min(M-1,floor(max(ay,by,dy)))
      let det=(by-dy)*(ax-dx)+(dx-bx)*(ay-dy)
      if(abs(det)<1e-6)continue
      for(let v=t;v<=end;v++)for(let u=l;u<=h;u++){
        let w=((by-dy)*(u-dx)+(dx-bx)*(v-dy))/det
        let q=((dy-ay)*(u-dx)+(ax-dx)*(v-dy))/det
        if(w>=0&&q>=0&&w+q<=1){
          let j=v*M+u
          depth[j]=max(depth[j],w*pz[a]+q*pz[b]+(1-w-q)*pz[d])
        }
      }
    }
    for(let i=0;i<n;i++){
      let facing=normal[i*3]*x+normal[i*3+1]*y+normal[i*3+2]*z
      if(facing<.06)continue
      let j=5*i
      moment[j]+=facing
      let u=round(px[i]),v=round(py[i])
      if(u<0||v<0||u>=M||v>=M)continue
      let d=depth[v*M+u]-pz[i]
      // Bias depends on projected slope. Distant limbs move independently,
      // so fade their influence instead of baking their shadows on the chest.
      let block=facing*max(0,min(1,(d-.002-.0017/facing)/.007,(.245-d)/.16))
      moment[j+1]+=block
      moment[j+2]+=block*x;moment[j+3]+=block*y;moment[j+4]+=block*z
    }
  }
  const weld=new Map(),ids=new Int32Array(n),adj=new Map()
  for(let i=0;i<n;i++){
    const key=[0,1,2].map(k=>round(p[i*3+k]*50000)).join(',')
    if(!weld.has(key)){weld.set(key,i);adj.set(i,new Set())}
    ids[i]=weld.get(key)
  }
  for(let i=0;i<count;i++){
    let a=ids[tri[i]],b=ids[tri[i%3===2?i-2:i+1]]
    if(a!==b){adj.get(a).add(b);adj.get(b).add(a)}
  }
  // Distance from the local tangent plane to two smoothed copies of the
  // rest surface. Use graph neighbours to avoid bridging lips and armour.
  let smooth=Float64Array.from(p),next=new Float64Array(p.length),fine
  for(let step=0;step<9;step++){
    for(let [a,ring] of adj){
      let x=0,y=0,z=0,sum=0
      for(let b of ring){
        let d=0
        for(let k=0;k<3;k++)d+=(p[3*a+k]-p[3*b+k])**2
        let w=1/(.000045+d)
        x+=w*smooth[3*b];y+=w*smooth[3*b+1];z+=w*smooth[3*b+2];sum+=w
      }
      if(!sum)continue
      next[3*a]=x/sum;next[3*a+1]=y/sum;next[3*a+2]=z/sum
    }
    ;[smooth,next]=[next,smooth]
    if(step===1)fine=smooth.slice()
  }
  for(let i=0;i<n;i++){
    let j=i*5,occ=moment[j+1]/max(.001,moment[j])
    let x=moment[j+2],y=moment[j+3],z=moment[j+4]
    let len=max(1e-8,abs(x)+abs(y)+abs(z))
    x/=len;y/=len
    if(z<0)[x,y]=[(1-abs(y))*(x>=0?1:-1),(1-abs(x))*(y>=0?1:-1)]
    let ridge=0
    for(let k=0;k<3;k++){
      let a=3*ids[i]+k
      ridge+=normal[3*i+k]*(fine[a]-smooth[a])
    }
    assert(Number.isFinite(ridge+occ+x+y))
    let o=i*4
    out[o]=round(127.5*(1+x));out[o+1]=round(127.5*(1+y))
    out[o+2]=round(255*sqrt(occ))
    out[o+3]=128+round(127*Math.tanh(230*ridge))
  }
  return out
}
const head=Buffer.alloc(88),chunks=[head]
head.write('VIS1')
let bytes=head.length
for(let i=0;i<20;i++){
  head.writeUInt32LE(bytes,4+4*i)
  let data=bake(i)
  chunks.push(data);bytes+=data.length
  console.log(i,data.length/4)
}
head.writeUInt32LE(bytes,84)
const file=path.join(root,'Desktop','Visibility.bytes')
const output=Buffer.concat(chunks)
if(process.argv.includes('--check'))assert(fs.readFileSync(file).equals(output))
else fs.writeFileSync(file,output)
