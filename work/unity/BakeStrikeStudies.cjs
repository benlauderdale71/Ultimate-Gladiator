'use strict'
// CMU Graphics Lab, NSF EIA-0196217. Bruce Hahne BVH conversion.
// Bakes scaled, mirrored displacements relative to the entry/recovery chord.
const fs=require('node:fs'), path=require('node:path'),assert=require('node:assert/strict')
const {createHash}=require('node:crypto'),{decode}=require('./BakeCapture.cjs'),{bake}=require('./BakeBodyPerformance.cjs')
const source=process.argv[2],check=process.argv.includes('--check')
const root='https://raw.githubusercontent.com/una-dinosauria/cmu-mocap/master/data/'
const selections=[
 ['front','135_04 812 F','135_04 582 G'],['round','135_07 441 G','135_07 771 F'],
 ['side','135_11 609 F','135_11 1572 G'],['drive','135_09 762 R','135_09 530 L'],
 ['lead','17_10 271 L','17_10 1608 L'],['rear','13_18 1445 R','13_18 2144 R'],
 ['body','14_02 981 R','14_02 4439 R'],['low guard','135_05 1034 L','135_05 1645 R'],
 ['open guard','135_10 1570 L','135_10 1375 R'],['low hand','135_03 1782 L','135_03 2181 L'],
 ['arc','135_01 3118 R','135_01 3474 R'],
 ['rising','02_05 692 R','02_05 168 R'],
 ['short','144_07 772 L','144_08 1109 L'],
 ['inside','144_17 1856 R','144_18 1156 R'],
 ['draw in','18_03 214 L','18_06 239 R'],
 ['release','19_03 368 L','19_06 232 L'],
 ['point','02_07 1124 R','02_07 2027 L'],
 ['high line','02_08 241 R','02_09 261 R'],
 ['cross cut','02_08 1158 R','02_09 494 R'],
 ['rising cut','02_08 839 R','02_08 548 R'],
 ['short lever','144_27 617 R','144_26 722 R'],
 ['guard press','144_28 604 R','144_29 463 R'],
 ['low rotation','135_07 117 G','135_07 1121 G'],
 ['hip lift','135_11 885 F','135_11 2131 G'],
 ['step through','144_17 1719 R','144_18 2524 R'],
 ['unwind','18_03 377 L','18_06 320 L']
]
const layout=selections.flatMap(x=>x.slice(1)),hash=new Map(),seen=new Set()
const values=bake(id=>{
 const b=fs.readFileSync(path.join(source,id+'.bvh'))
 hash.set(id,createHash('sha256').update(b).digest('hex'))
 return decode(b.toString('utf8'))
},layout)
const bytes=Buffer.alloc(2*values.length)
values.forEach((x,i)=>{assert(Number.isInteger(x));bytes.writeInt16LE(x,i*2)})
assert.equal(bytes.length,52*2310)
const manifest=['track,family,trial,limb,first120Hz,center120Hz,last120Hz,sha256,url']
layout.forEach((row,i)=>{
 const [id,n,side]=row.split(' '),r='FG'.includes(side)?65:id.startsWith('02_0')?57:id.startsWith('144_1')?59:44
 const sample=bytes.subarray(i*2310,(i+1)*2310)
 assert(sample.subarray(0,70).every(x=>x===0)&&sample.subarray(-70).every(x=>x===0))
 assert(sample.some(x=>x!==0));seen.add(sample.toString('hex'))
 manifest.push([i,selections[i>>1][0],id,side,n-r,n,+n+r,hash.get(id),root+id.split('_')[0].padStart(3,'0')+'/'+id+'.bvh'].join(','))
})
assert.equal(seen.size,52)
for(const [file,b] of [['Unity/Assets/Resources/Desktop/StrikeStudies.bytes',bytes],['work/unity/StrikeStudies.csv',Buffer.from(manifest.join('\n')+'\n')]]){
 if(check)assert.deepEqual(fs.readFileSync(file),b)
 else fs.writeFileSync(file,b)
}
console.log(hash.size+' source trials, '+seen.size+' measured windows, '+bytes.length+' bytes')
