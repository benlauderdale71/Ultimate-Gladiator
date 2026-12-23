'use strict'
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict')
const make=new Function(fs.readFileSync(path.join(__dirname,'../v10lasts.js'),'utf8')+';return footwear10')()
const root=path.join(__dirname,'../../Unity/Assets/Resources')
const data=[]
let total=0
for(let id=0;id<20;id++){
 const b=fs.readFileSync(path.join(root,'Models',id+'.bytes'))
 const p=make(id,new Float32Array(b.buffer,b.byteOffset+16,b.readInt32LE(4)*3))
 const n=p.side.length
 assert.ok(n<65536&&p.positions.every(Number.isFinite)&&p.indices.every(i=>i>=0&&i<n))
 assert.equal(n===0,id===7)
 total+=p.indices.length/3
 const header=Buffer.alloc(12)
 header.writeUInt32LE(n);header.writeUInt32LE(p.indices.length,4);header.writeFloatLE(p.cut,8)
 data.push(Buffer.concat([header,Buffer.from(Float32Array.from(p.positions).buffer),Buffer.from(p.ink),Buffer.from(p.side),Buffer.from(Uint16Array.from(p.indices).buffer)]))
}
const header=Buffer.alloc(84)
header.write('LAST')
let cursor=header.length
data.forEach((v,i)=>{header.writeUInt32LE(cursor,4+4*i);cursor+=v.length})
const file=path.join(root,'Desktop/Lasts.bytes'),bytes=Buffer.concat([header,...data])
if(process.argv.includes('--check'))assert.ok(bytes.equals(fs.readFileSync(file)))
else fs.writeFileSync(file,bytes)
console.log('Footwear checked for 20 fighters, '+total+' triangles')
