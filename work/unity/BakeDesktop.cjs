'use strict'
// Rebuild native Unity assets from the Windows release inputs. Run after npm run build.
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm')
const {gzipSync}=require('node:zlib'),sharp=require('sharp')
const {runtime,capture,validate}=require('./BakeMotion.cjs')
const work=path.resolve(__dirname,'..')
const out=path.resolve(work,'../Unity/Assets/Resources/Desktop')
fs.mkdirSync(out,{recursive:true})
const put=(name,data)=>fs.writeFileSync(path.join(out,name+'.bytes'),data)
const array=a=>Buffer.from(a.buffer,a.byteOffset,a.byteLength)
const int=n=>array(Int32Array.of(n))
const read=n=>fs.readFileSync(path.join(work,n),'utf8')
const color=x=>Math.round(Math.max(0,Math.min(1,x))*255)
function geometry(g,stage=false){
 const a=g.attributes,v=a.position,n=a.normal,c=stage?a.finish9:a.pigment
 const count=v.count,buf=Buffer.alloc(count*16),scale=stage?4096:12000
 for(let j=0;j<count;j++){
  const p=j*16
  for(let k=0;k<3;k++){
   const x=v.array[j*3+k]
   if(!isFinite(x)||Math.abs(x)*scale>32767)throw Error('position overflow '+x)
   buf.writeInt16LE(Math.round(x*scale),p+2*k)
   buf[p+6+k]=color(.5+.5*(n.normalized?n.array[3*j+k]/32767:n.array[3*j+k]))
   buf[p+9+k]=color((stage?c.array[j*4+k]:c.array[j*3+k]/255))
  }
  buf[p+12]=color(stage?c.getW(j):a.surface.array[2*j]/255)
  buf[p+13]=color(stage?.51:a.surface.array[2*j+1]/255)
  buf[p+14]=stage?(c.getW(j)<0?1:c.getW(j)>1?2:0):a.surfaceKind.getX(j)
  buf[p+15]=stage?color(-c.getW(j)):color(a.cloth?.getX(j)||0)
 }
 const indices=count>65535?Uint32Array.from(g.index.array):Uint16Array.from(g.index.array)
 return Buffer.concat([int(count),int(indices.length),buf,array(indices)])
}
async function artwork(){
 const html=read('base9.html')
 const source=k=>{const marker='id="'+k+'" alt="" src="data:image/',at=html.indexOf(marker)
  if(at<0)throw Error(k)
  const start=html.indexOf('base64,',at)+7
  return Buffer.from(html.slice(start,html.indexOf('"',start)),'base64')}
 const {anchor,motion,pieces}=vm.runInNewContext(read('v10mapping.js')+';({anchor,motion,pieces})')
 for(let i=0;i<20;i++){
  const frames=[...anchor[i],...motion[i]],parts=[int(frames.length)]
  for(const [j,[x,y,w,h,ax,ay,s]] of frames.entries()){
   const pix=await sharp(source('art'+(j<12?i:26+Math.floor(i/3)))).ensureAlpha().extract({left:x,top:y,width:w,height:h}).raw().toBuffer()
   const regions=pieces[i+':'+j]
   if(regions)for(let b=0;b<h;b++)for(let a=0;a<w;a++)
    if(!regions.some(([u,v,W,H])=>a+x>=u&&b+y>=v&&a+x<u+W&&b+y<v+H))pix[(b*w+a)*4+3]=0
   const png=await sharp(pix,{raw:{width:w,height:h,channels:4}}).png({palette:true,quality:91,effort:2}).toBuffer()
   parts.push(array(Float32Array.of((ax-x)/w,1-(ay-y)/h,w*s/197,h*s/197)),int(png.length),png)
  }
  put('Cels'+i,Buffer.concat(parts))
  const [x,y,w,h]=anchor[i][0]
  put('Portrait'+i,await sharp(source('art'+i)).extract({left:x,top:y,width:w,height:Math.min(h,Math.round(w*.56))}).resize(260,142).png().toBuffer())
  console.log('Illustrations',i)
 }
 for(const k of ['bronze','rough','bump','reliefAtlas','skinAtlas'])put(k,await sharp(source(k)).png().toBuffer())
 put('weave',await sharp(path.join(work,'matter9/atlas.webp')).png().toBuffer())
 put('lion',fs.readFileSync(path.join(work,'arena8/lion.bin')))
 put('casts',fs.readFileSync(path.join(work,'arena8/casts.bin')))
}
function props(T,api){
 const scene=new T.Scene(),dress=api.stageDressing9(T,scene,{},1.135)
 for(let i=0;i<4;i++){dress(i);put('Prop'+i,geometry(scene.children[i].geometry,true))}
}
function classic(){
 const chunks=[],tracks=[]
 let list,frames
 return {init(r,src){
   list=r.hero9.movable.filter(b=>b.children.some(m=>m.geometry?.attributes.pigment))
   if(chunks.length){frames=[];return}
   chunks.push(int(list.length))
   for(const b of list)chunks.push(geometry(b.children.find(m=>m.geometry?.attributes.pigment).geometry))
   frames=[]
  },
  frame(){const a=[]
   for(const b of list)a.push(...b.position.toArray(),...b.quaternion.toArray(),...b.scale.toArray())
   frames.push(array(Float32Array.from(a)))
  },
  clip(ticks,loop){for(let j=0;j<ticks.length;j++)tracks.push(frames[loop&&j===ticks.length-1?0:ticks[j]]);frames=[]},
  write(i){put('Classic'+i,gzipSync(Buffer.concat([...chunks,...tracks]),{level:4}))}
 }
}
async function main(){
 if(process.argv.includes('--art'))return artwork()
 const {T,H,api}=runtime()
 props(T,api)
 const ids=process.argv.slice(2).map(Number)
 for(const id of ids.length?ids:Array.from({length:20},(_,i)=>i)){
  const extra=classic()
  api.enable(true)
  const {output}=capture(T,api,H,id,extra)
  if(!output.equals(fs.readFileSync(path.join(out,'../Motion/'+id+'.bytes'))))throw Error('Stale motion '+id)
  api.enable(false)
  const alt=capture(T,api,H,id,extra)
  validate(alt.output,alt.joints)
  // Geometry is common to both animation sets.
  extra.write(id)
  put('Authored'+id,gzipSync(alt.output))
  const joints=api.source(id).joints,head=joints.findIndex(j=>j[0]==='Head')
  put('Face'+id,array(Float32Array.of(head,...joints[head].slice(1,4),...api.eyes10[id])))
  console.log('Baked',id)
 }
}
main().catch(e=>{console.error(e);process.exitCode=1})
