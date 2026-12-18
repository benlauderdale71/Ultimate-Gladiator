'use strict'
// Reproduce the swing interval from the original SEAL rig's Meshy walk GLB.
// Only skeleton transforms are used. Do not decode the embedded textures.
const fs=require('node:fs'),assert=require('node:assert/strict')
const {Vector3,AnimationMixer}=require('three')
global.self=global
global.createImageBitmap=async()=>({width:1,height:1,close(){}})
global.ProgressEvent=class{}
async function main(){
 const {GLTFLoader}=await import('three/examples/jsm/loaders/GLTFLoader.js')
 const bytes=fs.readFileSync(process.argv[2])
 const gltf=await new GLTFLoader().parseAsync(bytes.buffer.slice(bytes.byteOffset,bytes.byteOffset+bytes.length),'')
 const bones={}
 gltf.scene.traverse(node=>{if(node.isBone)bones[node.name.replace('mixamorig','')]=node})
 const mixer=new AnimationMixer(gltf.scene),clip=gltf.animations[0]
 mixer.clipAction(clip).play()
 const pitch=Array.from({length:17},(_,i)=>{
   mixer.setTime((.23+.56*i/16)*clip.duration)
   const axis=bones.RightToeBase.getWorldPosition(new Vector3()).sub(bones.RightFoot.getWorldPosition(new Vector3()))
   return Math.round((Math.atan2(axis.y,axis.z)*180/Math.PI+54)*.28)||0
 })
 const file=fs.readFileSync('Unity/Assets/Scripts/FightMotion.cs','utf8')
 const roll=file.match(/float\[\] Roll=\{([^}]+)\}/)[1].split(',').map(Number)
 assert.deepEqual(pitch,roll)
 console.log('All 17 walking samples match the SEAL source rig.')
}
main().catch(e=>{console.error(e);process.exitCode=1})
