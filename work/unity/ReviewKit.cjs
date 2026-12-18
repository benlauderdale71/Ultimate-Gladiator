'use strict'
// Run after Gladiators > Verify arena and fighters in the Unity editor.
const fs=require('node:fs'),assert=require('node:assert/strict')
const dir='Unity/Logs/'
const roster=require('../../Unity/Assets/Resources/Roster.json').fighters
const old=process.argv[2]
function jpg(name,base=dir){
 const image=fs.readFileSync(require('node:path').join(base,name+'.jpg'))
 assert.equal(image.readUInt16BE(0),0xffd8)
 assert.equal(image.readUInt16BE(image.length-2),0xffd9)
 return 'data:image/jpeg;base64,'+image.toString('base64')
}
const run=fs.readFileSync(dir+'Editor.log','utf8').split('GLADIATORS_VERIFY_START').pop()
assert.match(run,/GLADIATORS_VERIFY_COMPLETE errors=0/)
const kit=roster.map(({id,title,style,prop,specialName})=>{
 const fabric=run.match(new RegExp('FABRIC '+id+' bound=([0-9]+) travel=([0-9.]+) mm stable=True'))
 assert.ok(fabric&&+fabric[1]>0&&+fabric[2]>0,title)
 return {title,style,prop,specialName,shots:[jpg('Kit-'+id+'-1'),jpg('Kit-'+id+'--1'),jpg('Portrait-'+id)]}
})
assert.equal(kit.length,20)
const close=[0,1,2].map(id=>jpg('Carbine-'+id))
const before=old?{
 kit:roster.map(({id})=>['Kit-'+id+'-1','Kit-'+id+'--1','Portrait-'+id].map(n=>jpg(n,old))),
 rifle:[0,1,2].map(id=>jpg('Carbine-'+id,old))
}:null
const template=fs.readFileSync('work/unity/ReviewKit.html','utf8')
const html=template.replace('CAPTURES19',()=>JSON.stringify({kit,close,before}))
assert.equal(html.split('data:image/jpeg;base64,').length,before?127:64)
new Function(html.split('<script>')[1].split('</script>')[0])
fs.writeFileSync(dir+'Warrior-Equipment-Review.html',html)
console.log('Verified 60 roster views and 3 carbine views, all 20 garment tests passed.')
