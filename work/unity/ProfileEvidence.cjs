'use strict'
// Map published stance numbers to roster order. Source notes, game animation
// directions and combat measurements have distinct meanings in the guide.
const fs=require('node:fs'),assert=require('node:assert/strict')
const root='Unity/Assets/Resources/'
function attach(roster){
 const lines=fs.readFileSync('Unity/Stance-Evidence.md','utf8').split(/\r?\n/).filter(s=>/^\| \d+\./.test(s))
 assert.equal(lines.length,114)
 const seen=new Set()
 for(const line of lines){
   const [,name,src,context,animation]=line.split('|').map(s=>s.trim())
   const id=Number(name.match(/^\d+/)[0])
   assert(Number.isInteger(id)&&id>=1&&id<=114&&!seen.has(id),'Bad stance ID '+id)
   seen.add(id)
   const f=roster[id-1],bio=f.story
   const [,type,label,url]=src.match(/^(\w+).*?\[([^\]]+)\]\((https:\/\/.+)\)$/)||[]
   assert(['Manual','Equipment','Depiction','Analogy'].includes(type)&&label&&context&&animation,'Incomplete evidence '+id)
   const docs=[]
   const cite=(name,url)=>{
      if(!url)return
      assert(/^https:\/\//.test(url)&&new URL(url).hostname,'Invalid source '+url)
      if(!docs.some(d=>d.url===url))docs.push({name,url})
   }
   cite(label,url)
   if(bio.id<20){
     const file=bio.id===0?'SpartanProfile.json':'Histories/'+String(bio.id).padStart(2,'0')+'.json'
     const history=JSON.parse(fs.readFileSync(root+file,'utf8'))
     assert.equal(history.id,bio.id)
     for(const entry of history.sources||[])cite(entry.title,entry.url)
   }
   const note=bio.chapters[0].notes.split(/\s+\/\s+/).at(-1)
   cite(note||'Period reference',bio.reference)
   cite('Further reading',bio.additional)
   f.evidence={type,context,animation,docs}
 }
 assert(roster.length===114&&roster.every(f=>f.evidence?.docs.length>0))
 return roster
}
module.exports=attach
if(require.main===module){
 const r=attach(JSON.parse(fs.readFileSync('Unity/Logs/RosterGuide.json','utf8')))
 const urls=r.flatMap(f=>f.evidence.docs.map(d=>d.url))
 console.log('114 published IDs, '+urls.length+' source entries, '+new Set(urls).size+' distinct URLs, '+r.filter(f=>f.evidence.docs.length>=2).length+' profiles with multiple links. Structure only, no network check.')
}
