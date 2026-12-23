'use strict'
// Poly Haven CC0 material data. Pack normal XY, luminance relative to mean, and roughness.
const fs=require('node:fs'),sharp=require('sharp'),path=require('node:path'),{execFileSync}=require('node:child_process')
const root=path.resolve(__dirname,'../../Unity'),dir=path.join(root,'Logs')
const detail=process.argv.includes('--detail'),pixels=detail?2048:1024
const sources=detail?['metal_plate_02','oak_veneer_02','brown_leather','poly_wool_herringbone']:['rough_linen','poly_wool_herringbone','brown_leather','rusty_metal_04','cotton_jersey','quatrefoil_jacquard_fabric']
function download(url,file){
 if(!fs.existsSync(file))execFileSync('curl.exe',['-fsSL','--retry','2','-A','GladiatorsGameArt/1.0',url,'-o',file])
}
async function layer(id){
 const meta=path.join(dir,id+'.json')
 download('https://api.polyhaven.com/files/'+id,meta)
 const files=JSON.parse(fs.readFileSync(meta))
 async function read(key){
  const {url,size}=files[key][detail?'2k':'1k'].jpg,f=path.join(dir,id+'-'+key+(detail?'-2k':'')+'.jpg')
  download(url,f)
  if(size!==fs.statSync(f).size)throw Error(f)
  let src=sharp(f).resize(pixels,pixels)
  return (key==='nor_gl'?src.toColourspace('srgb'):src.greyscale()).raw().toBuffer()
 }
 const [n,d,r]=await Promise.all(['nor_gl','Diffuse','Rough'].map(read))
 const mean=d.reduce((a,b)=>a+b,0)/d.length,buf=Buffer.alloc(4*d.length)
 for(let i=0;i<d.length;i++){
  buf[4*i]=n[3*i];buf[4*i+1]=n[3*i+1]
  buf[4*i+2]=Math.max(0,Math.min(255,128+176*(d[i]/mean-1)))
  buf[4*i+3]=r[i]
 }
 return buf
}
async function run(){
 fs.mkdirSync(dir,{recursive:true})
 const data=Buffer.concat(await Promise.all(sources.map(layer)))
 const file=path.join(root,'Assets/Resources',detail?'Chasing.bytes':'Loom.bytes')
 if(process.argv.includes('--check'))require('node:assert')(fs.readFileSync(file).equals(data))
 else fs.writeFileSync(file,data)
 console.log('Packed',sources.length,'material layers',data.length)
}
run().catch(e=>{console.error(e);process.exitCode=1})
