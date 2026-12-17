'use strict'
// Build the Unity-ready roster, geometry and material inputs without a glTF plug-in.
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm')
const sharp=require('sharp'),{readModel,fighterIds}=require('../ten/textures.cjs')
const work=path.resolve(__dirname,'..'), out=path.join(work,'../Unity/Assets/Resources')
const source=file=>fs.readFileSync(path.join(work,file),'utf8')
const profiles=vm.runInNewContext(source('v10spec.js')+'\nJSON.stringify({fighters:styles},null,2)',{clamp:(v,a,b)=>Math.max(a,Math.min(b,v))})
const fighters=JSON.parse(profiles).fighters
if(fighters.length!==20||fighters.some((s,i)=>s.id!==i||s.combos.length!==2))throw Error('Roster mismatch')
for(const k of ['Models','Arenas'])fs.mkdirSync(path.join(out,k),{recursive:true})
fs.writeFileSync(path.join(out,'Roster.json'),profiles+'\n')
const size=n=>{const b=Buffer.alloc(4);b.writeInt32LE(n);return b}
async function bake(i){
 const {g,buf}=readModel(i),m=g.materials[g.meshes[0].primitives[0].material],p=m.pbrMetallicRoughness
 const tex=t=>sharp(buf(g.images[g.textures[t.index].source].bufferView))
 const {n,joints,data}=JSON.parse(source('heroes9/'+i+'.json'))
 const rig=Buffer.from(data,'base64')
 if(rig.length<=40*n||(rig.length-40*n)%6||joints.length!==g.skins[0].joints.length)throw Error('Bad mesh '+i)
 const chunks=[Buffer.from('GBW1'),size(n),size(joints.length),size(rig.length),rig]
 const color=await tex(p.baseColorTexture).resize(2048,2048,{fit:'fill'}).jpeg({quality:95,chromaSubsampling:'4:4:4'}).toBuffer()
 const normals=await tex(m.normalTexture).resize(1024,1024,{fit:'fill'}).jpeg({quality:95,chromaSubsampling:'4:4:4'}).toBuffer()
 const metal=await tex(p.metallicRoughnessTexture).resize(1024,1024,{fit:'fill'}).jpeg({quality:95,chromaSubsampling:'4:4:4'}).toBuffer()
 for(const b of [color,normals,metal])chunks.push(size(b.length),b)
 fs.writeFileSync(path.join(out,'Models',i+'.bytes'),Buffer.concat(chunks))
 console.log('Model',i,fighters[i].title,n,joints.length)
}
async function main(){
 const html=source('base9.html')
 const plates=[...html.matchAll(/<img hidden [^>]*>/g)].map(m=>m[0])
 for(let i=0;i<4;i++){
  const tag=plates.find(s=>s.includes('id="'+(i?'view'+i:'art20')+'"'))
  if(!tag)throw Error('Missing arena '+i)
  const data=Buffer.from(tag.split('base64,')[1].split('"')[0],'base64')
  fs.writeFileSync(path.join(out,'Arenas',i+'.bytes'),await sharp(data).jpeg({quality:94}).toBuffer())
 }
 for(const i of fighterIds(process.argv.slice(2)))await bake(i)
}
main().catch(e=>{console.error(e);process.exitCode=1})
