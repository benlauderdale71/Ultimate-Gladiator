'use strict'
// node work/ten/textures.cjs [--pc | --browser] [0 1 ... 19]
// By default, rebuild both sets of maps from the 20 original fighter GLBs.
const fs=require('node:fs')
const path=require('node:path')
const sharp=require('sharp')
const heroes=path.resolve(__dirname,'../heroes9')
const browserDir=path.join(__dirname,'maps')
const pcDir=path.join(__dirname,'Game','assets')

function modelPath(id){
 return path.join(heroes,({1:'samurai',3:'viking'}[id]??id)+'.glb')
}
function fighterIds(args){
 if(args.some(s=>!/^(?:[0-9]|1[0-9])$/.test(s)))throw Error('Expected space-separated fighter IDs from 0 to 19.')
 const ids=args.length?[...new Set(args.map(Number))]:Array.from({length:20},(_,i)=>i)
 const missing=ids.map(modelPath).filter(file=>!fs.existsSync(file))
 if(missing.length)throw Error('Missing original models:\n'+missing.join('\n'))
 return ids
}
function readModel(id){
 const file=modelPath(id),bytes=fs.readFileSync(file)
 if(bytes.length<28||bytes.toString('ascii',0,4)!=='glTF'||bytes.readUInt32LE(4)!==2||
    bytes.readUInt32LE(8)!==bytes.length||bytes.readUInt32LE(16)!==0x4e4f534a)throw Error('Expected a GLB 2.0 file: '+file)
 const end=20+bytes.readUInt32LE(12)
 if(end+8>bytes.length||bytes.readUInt32LE(end+4)!==0x004e4942||end+8+bytes.readUInt32LE(end)!==bytes.length)
  throw Error('Expected a single embedded BIN chunk in '+file)
 const g=JSON.parse(bytes.toString('utf8',20,end))
 const buf=index=>{
  const view=g.bufferViews[index]
  if(!view||view.buffer!==0)throw Error('Expected an embedded buffer view in '+file)
  const start=end+8+(view.byteOffset??0)
  if(start<end+8||view.byteLength<=0||start+view.byteLength>bytes.length)throw Error('Invalid buffer view in '+file)
  return bytes.subarray(start,start+view.byteLength)
 }
 return {id,g,buf}
}
async function writeMaps({id,g,buf},{pc=true,browser=true}={}){
 const m=g.materials[g.meshes[0].primitives[0].material],p=m.pbrMetallicRoughness
 if(pc)fs.mkdirSync(pcDir,{recursive:true})
 if(browser)fs.mkdirSync(browserDir,{recursive:true})
 for(const [suffix,texture,quality] of [['a',p.baseColorTexture,94],['n',m.normalTexture,96],['r',p.metallicRoughnessTexture,93]]){
  const image=g.images[g.textures[texture.index].source]
  const data=buf(image.bufferView),stem=String(id)+suffix
  if(pc){
   // Original JPEG color and packed PNG material channels survive unchanged.
   // Re-encode only the normal map, losslessly and at native resolution.
   const ext={a:'.jpg',r:'.png',n:'.webp'}[suffix]
   const dest=path.join(pcDir,stem+ext)
   if(suffix==='n')await sharp(data).webp({lossless:true,effort:3}).toFile(dest)
   else if(image.mimeType===(suffix==='a'?'image/jpeg':'image/png'))fs.writeFileSync(dest,data)
   else throw Error('Unexpected source format for '+stem+': '+image.mimeType)
  }
  if(browser){
   const im=sharp(data)
   if(suffix!=='n')im.resize({width:suffix==='a'?4096:2048,withoutEnlargement:true})
   await im.webp({quality,smartSubsample:true,effort:4}).toFile(path.join(browserDir,stem+'.webp'))
  }
 }
}
async function main(args){
 const pc=!args.includes('--browser'),browser=!args.includes('--pc')
 if(!pc&&!browser)throw Error('Use one of --pc or --browser, or omit both to rebuild both sets.')
 const ids=fighterIds(args.filter(a=>a!=='--pc'&&a!=='--browser'))
 sharp.concurrency(2)
 // Limit concurrent 4K decodes so a full rebuild stays at a bounded memory cost.
 let next=0
 async function worker(){
  while(next<ids.length){
   const id=ids[next++]
   await writeMaps(readModel(id),{pc,browser})
   console.log('Updated textures for fighter',id)
  }
 }
 await Promise.all([worker(),worker()])
}
module.exports={fighterIds,readModel,writeMaps}
if(require.main===module)main(process.argv.slice(2)).catch(e=>{console.error(e);process.exitCode=1})

