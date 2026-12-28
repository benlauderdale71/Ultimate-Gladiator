// Windows fallback pack. Run from the repository root before building.
const fs=require('node:fs'), sharp=require('sharp'),assert=require('node:assert/strict')
const src='Unity/Assets/StreamingAssets/Expansion/', out='Unity/Library/GladiatorsReserve/'
fs.mkdirSync(out,{recursive:true})
fs.rmSync(out+'complete.txt',{force:true})
sharp.cache(false); sharp.concurrency(3)
async function build(name){
 const data=fs.readFileSync(src+name)
 const id=data.readUInt32LE(4), n=data.readUInt32LE(8), indices=data.readUInt32LE(12),bones=data.readUInt32LE(16)
 assert.equal(id+'.bytes',name);assert.equal(data.readUInt32LE(),0x31505247)
 let p=20
 for(let j=0;j<bones;j++)p+=1+data[p]+12
 p+=n*40+indices*2
 let chunks=[data.subarray(0,8)]
 for(let i=0;i<3;i++){
   let len=data.readUInt32LE(p);p+=4
   const source=sharp(data.subarray(p,p+len));p+=len
   const meta=await source.metadata(), size=i===2?1024:2048
   assert.equal(meta.width,2*size);assert.equal(meta.height,2*size)
   let resized=source.resize(size,size,{kernel:'lanczos3'})
   const buf=await (meta.hasAlpha?resized.png({compressionLevel:2}):resized.jpeg({quality:94,chromaSubsampling:'4:4:4'})).toBuffer()
   const header=Buffer.alloc(4);header.writeUInt32LE(buf.length)
   chunks.push(header,buf)
 }
 assert.equal(p,data.length)
 fs.writeFileSync(out+name,Buffer.concat(chunks))
 console.log('reserve',name,p)
}
async function main(){
 let names=fs.readdirSync(src).filter(n=>n.endsWith('.bytes'))
 assert.equal(names.length,94)
 for(let name of names)await build(name)
 fs.writeFileSync(out+'complete.txt','94')
}
main().catch(e=>{console.error(e);process.exitCode=1})
