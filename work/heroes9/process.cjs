'use strict'
// node work/heroes9/process.cjs [0 1 ... 19] rebuilds rigs and browser maps.
const fs=require('node:fs'),T=require('three'),sharp=require('sharp')
const {fighterIds,readModel,writeMaps}=require('../ten/textures.cjs')
const dir=__dirname+'/'
async function processRig(id){
 const model=readModel(id),{g,buf}=model,s=g.skins[0],p=g.meshes[0].primitives[0],V=T.Vector3
 const read=i=>{let a=g.accessors[i],d=buf(a.bufferView),K={5126:Float32Array,5125:Uint32Array,5123:Uint16Array,5121:Uint8Array}[a.componentType];return new K(d.buffer,d.byteOffset+(a.byteOffset||0),a.count*({SCALAR:1,VEC2:2,VEC3:3,VEC4:4,MAT4:16}[a.type]))}
 const bind=read(s.inverseBindMatrices),A=name=>read(p.attributes[name]),pos=A('POSITION'),n=pos.length/3,norm=A('NORMAL'),uv=A('TEXCOORD_0'),ji=A('JOINTS_0'),weights=A('WEIGHTS_0'),index=read(p.indices)
 if(n>=65536||g.meshes.length!==1||g.meshes[0].primitives.length!==1)throw Error('layout '+id)
 let box=new T.Box3().setFromArray(pos),f=1.827/(box.max.y-box.min.y)
 const joints=s.joints.map((j,i)=>{let a=new T.Matrix4().fromArray(bind,i*16).invert(),v=new V().setFromMatrixPosition(a).sub(new V(0,box.min.y,0)).multiplyScalar(f);return [g.nodes[j].name.split(':').pop(),...v.toArray().map(x=>+x.toFixed(5))]})
 const J=name=>new V(...joints.find(x=>x[0]===name).slice(1))
 let drop=new Uint8Array(n),keep=[],q=new V()
 const wrists=['Left','Right'].map(side=>{let a=J(side+'ForeArm'),b=J(side+'Hand'),dir=b.clone().sub(a).normalize();return {b,dir}})
 const w=new Uint8Array(n*4)
 for(let i=0;i<n;i++){
  q.fromArray(pos,i*3);q.y-=box.min.y;q.multiplyScalar(f).toArray(pos,i*3)
  for(let {b,dir} of wrists)if(q.distanceTo(b)<.34&&(q.x-b.x)*dir.x+(q.y-b.y)*dir.y+(q.z-b.z)*dir.z>.006)drop[i]=1
  let k=i*4,acc=0,m=0
  for(let j=0;j<4;j++){if(weights[k+j]>weights[k+m])m=j;acc+=w[k+j]=Math.round(255*weights[k+j])}
  if(Math.abs(acc-255)>4)throw Error('bad weights')
  w[k+m]+=255-acc
 }
 for(let i=0;i<index.length;i+=3)if(!(drop[index[i]]+drop[index[i+1]]+drop[index[i+2]]>=2))keep.push(index[i],index[i+1],index[i+2])
 const data=Buffer.concat([pos,norm,uv,Uint8Array.from(ji),w,Uint16Array.from(keep)].map(x=>Buffer.from(x.buffer,x.byteOffset,x.byteLength))).toString('base64')
 console.log(id,n,'triangles',keep.length/3,'bind',joints.filter(a=>['Hips','LeftArm','LeftForeArm','Head','LeftHand','LeftFoot','LeftUpLeg'].includes(a[0])))
 await writeMaps(model,{pc:false})
 fs.writeFileSync(dir+id+'.json',JSON.stringify({n,joints,data}))
}
async function main(){
 sharp.concurrency(3)
 for(const id of fighterIds(process.argv.slice(2)))await processRig(id)
}
if(require.main===module)main().catch(e=>{console.error(e);process.exitCode=1})
