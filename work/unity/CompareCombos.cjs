'use strict'
// From the repo root, pass the previous version's ten Routes-N.mp4 files
// as a directory. The current recordings come from Unity/Logs.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict')
const fighters=require('../../Unity/Assets/Resources/Roster.json').fighters
const folder=process.argv[2]
if(!folder)throw Error('Specify the previous chapter folder')
const out='Unity/Logs/'
const chapters=Array.from({length:10},(_,k)=>[folder,out].map(dir=>{
 const file=path.join(dir,'Routes-'+(k+1)+'.mp4')
 const b=fs.readFileSync(file)
 const table=b.lastIndexOf(Buffer.from('stsz'))
 assert.ok(table>0&&b.readUInt32BE(table+12)===384,file)
 return b.toString('base64')
}))
function peaks(dir){
 const file=path.join(dir,'Editor.log')
 if(!fs.existsSync(file))return new Map()
 const run=fs.readFileSync(file,'utf8').split('GLADIATORS_VERIFY_START').pop()
 if(!run.includes('GLADIATORS_VERIFY_COMPLETE errors=0'))return new Map()
 return new Map([...run.matchAll(/^ROUTE (\d+) (\w+) .* peak=([\d.]+)/gm)].map(m=>[m[1]+'-'+m[2],+m[3]]))
}
const measurements=[folder,out].map(peaks)
const routes=fighters.flatMap(f=>f.combos.map(c=>[f.title,c.name,c.keys.toUpperCase(),...measurements.map(table=>table.get(f.id+'-'+c.keys.toLowerCase())??null)]))
assert.equal(routes.length,40)
const template=fs.readFileSync('work/unity/CompareCombos.html','utf8')
const html=template.replace('ROUTES_JSON',JSON.stringify(routes)).replace('VIDEO_JSON',JSON.stringify(chapters))
const script=html.split('<script>')[1].split('</script>')[0]
const elements={},document={getElementById(id){return elements[id]??={
 style:{},value:id==='speed'?'.5':'',add(){},load(){this.onloadedmetadata()},pause(){},readyState:4,currentTime:0}}}
require('node:vm').runInNewContext(script,{document,Option:function(){},requestAnimationFrame(){}})
assert.equal(elements.route.value,18)
for(const [button,keys] of [['immortal','DAD'],['mamluk','DDAS'],['agojie','DAA']]){
 elements[button].onclick()
 assert.equal(elements.keys.textContent,keys.split('').join('  '))
 assert.equal(elements.before.currentTime,elements.after.currentTime)
}
for(const zoom of [1,2,0]){
 elements.zoom.value=zoom
 elements.zoom.onchange()
 assert.deepEqual(elements.before.style,elements.after.style)
 assert.equal(elements.after.style.transform,zoom?'scale(1.9)':'none')
}
for(let i=0;i<40;i++){
 elements.route.value=i
 elements.route.onchange()
 assert.equal(elements.keys.textContent,routes[i][2].split('').join('  '))
 assert.equal(elements.before.currentTime,elements.after.currentTime)
 assert.ok(elements.before.src.endsWith(chapters[i>>2][0]))
 assert.ok(elements.after.src.endsWith(chapters[i>>2][1]))
 for(let k=0;k<96;k++){
  assert.equal(Math.floor(elements.after.currentTime*60),96*(i%4)+k)
  elements.forward.onclick()
 }
 elements.back.onclick()
 assert.equal(Math.floor(elements.before.currentTime*60),96*(i%4)+95)
}
fs.writeFileSync(out+'Individual-Motion-Review.html',html)
console.log('Checked 40 paired routes and 3840 scrub positions.',html.length,'bytes')
