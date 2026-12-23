'use strict'
// Input: Poly Haven 2K JPG downloads, https://polyhaven.com/license (CC0).
// Channel pack ambient occlusion into the diffuse and roughness into normal B.
const fs=require('fs'),sharp=require('sharp'),path=require('path')
const dir='Unity/Assets/Resources/Stages/'
fs.mkdirSync(dir,{recursive:true})
async function bake(){
 for(const name of ['park_sand','grassy_cobblestone','forest_ground_04','snow_02','stone_floor','weathered_planks']){
  const [albedo,normals,arm]=await Promise.all(['diff','nor_gl','arm'].map(tag=>
     sharp(path.join(process.argv[2],name+'_'+tag+'_2k.jpg')).removeAlpha().toColourspace('srgb').raw().toBuffer()))
  if([albedo,normals,arm].some(b=>b.length!==2048*2048*3))throw Error(name)
  for(let i=0;i<arm.length;i+=3){
   const light=.58+.42*arm[i]/255
   for(let j=i;j<i+3;j++)albedo[j]=Math.round(albedo[j]*light)
   normals[i+2]=arm[i+1]
  }
  for(const [data,tag] of [[albedo,''],[normals,'_n']]){
    const encoded=await sharp(data,{raw:{width:2048,height:2048,channels:3}})
      .jpeg({quality:91,chromaSubsampling:'4:4:4',mozjpeg:true}).toBuffer()
    fs.writeFileSync(dir+name+tag+'.bytes',encoded)
    console.log(name+tag,encoded.length)
  }
 }
}
bake().catch(e=>{console.error(e);process.exitCode=1})
