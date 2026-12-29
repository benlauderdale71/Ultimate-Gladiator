'use strict'
// Compare two full-quality HD cast captures and keep the original JPEG bytes.
// Usage: node CompareCastHD.cjs OLD_DIR NEW_DIR Q25 Q26 Unity/Logs/Gladiators-Q26-Detail.html
const fs=require('node:fs'), path=require('node:path'), assert=require('node:assert/strict')
const {createHash}=require('node:crypto')
const sharp=require('sharp')
const {measure,compare}=require('./CastStatistics.cjs')
const {distance}=require('./CompareRecoveredFrames.cjs')
const views=['FaceProofHD','CastProofHD']
const names=['Portrait','Full body']
const fields=['fine','contrast','chroma']
function readLog(dir){
  const log=fs.readFileSync(path.join(dir,'player.log'),'utf8')
  assert.match(log,/^CAST_COMPLETE count=114 errors=0\r?$/m)
  assert.doesNotMatch(log,/^(MAP_FAULT|BASE_MAPS|RESERVE_MAPS|Shader error|Gladiators verification failed)/m)
  return log
}
function geometry(log){
  const out=new Map()
  for(const [,key,b,a,c] of log.matchAll(/^BODY_DETAIL fighter=(\d+) before=(\d+) after=(\d+) curved=(\d+)\r?$/gm)){
    const id=Number(key)
    assert.ok(id>=1&&id<=114&&Number(a)>Number(b)&&Number(b)>0&&Number(c)>0)
    const detail={before:+b,after:+a,curved:+c,delta:100*(a/b-1)}
    if(out.has(id))assert.deepEqual(out.get(id),detail)
    out.set(id,detail)
  }
  return out
}
function pairedGeometry(previous,current,older) {
  // Q25 predates BODY_DETAIL. Its body mesh is the unsplit reference
  // recorded by Q26. Later comparisons must use both actual outputs.
  if (older==='Q25' && previous.size===0) return current
  assert.equal(previous.size,current.size,'Incomplete reference mesh coverage')
  const rows=new Map()
  for(const [id,mesh] of current) {
    const old=previous.get(id)
    assert(old,'Missing baseline mesh '+id)
    rows.set(id,{...mesh,before:old.after,delta:100*(mesh.after/old.after-1)})
  }
  return rows
}
async function readFrame(src,dest,seen){
  const bytes=fs.readFileSync(src)
  const digest=createHash('sha256').update(bytes).digest('hex')
  assert(!seen.has(digest),'Duplicate capture '+src)
  seen.add(digest)
  const {info,data}=await sharp(bytes,{failOn:'error'}).raw().toBuffer({resolveWithObject:true})
  assert.deepEqual([info.width,info.height,info.channels],[1920,1080,3],src)
  fs.writeFileSync(dest,bytes,{flag:'wx'})
  return {data,stats:measure(data,1920,1080)}
}
// Use one set of windows for both versions and the whole roster. A fixed
// crop is reproducible even when equipment or the silhouette changes.
const regions=[
  ['head','Head and helmet',112,360],
  ['arms','Arms and chest',360,508],
  ['belt','Waist and gear',508,640],
  ['legs','Legs',640,808],
  ['feet','Footwear',808,940]
]
function band(image,top,bottom) {
  const left=640,width=640,height=bottom-top,stride=width*3
  const rgb=Buffer.allocUnsafe(height*stride)
  for(let y=0;y<height;y++){
    const pos=((y+top)*1920+left)*3
    image.copy(rgb,y*stride,pos,pos+stride)
  }
  return measure(rgb,width,height)
}
async function build(before,after,older,newer,html){
  const roster=JSON.parse(fs.readFileSync('Unity/Logs/MoveGuide.json','utf8'))
  assert.equal(roster.length,114)
  for(const tag of [older,newer])assert.match(tag,/^Q\d+[a-z]?$/)
  assert.notEqual(older,newer)
  assert.match(path.basename(html),/^[a-z0-9_-]+\.html$/i)
  const dirs=[before,after]
  const meshes=pairedGeometry(geometry(readLog(before)),geometry(readLog(after)),older)
  assert.equal(meshes.size,94,'Expected body subdivision evidence for all expansion fighters')
  const folder=path.basename(html,'.html')+'-frames'
  const target=path.join(path.dirname(html),folder)
  assert(!fs.existsSync(html)&&!fs.existsSync(target),'Choose a new destination')
  fs.mkdirSync(target)
  const seen=[new Set(),new Set()],rows=[]
  for(const {number,title} of roster){
    assert.equal(number,rows.length+1)
    const row={number,title,mesh:meshes.get(number),frames:[]}
    for(const [v,view] of views.entries()){
      const id=String(number).padStart(3,'0')
      const files=[older,newer].map(tag=>tag+'-'+v+'-'+id+'.jpg')
      const [a,b]=await Promise.all(dirs.map((dir,j)=>readFrame(path.join(dir,view,id+'.jpg'),path.join(target,files[j]),seen[j])))
      const stats=compare(a.stats,b.stats)
      assert(fields.every(k=>Number.isFinite(stats[k])))
      if(v===1)row.regions=regions.map(([id,label,top,bottom])=>{
        const stats=compare(band(a.data,top,bottom),band(b.data,top,bottom))
        assert(fields.every(k=>Number.isFinite(stats[k])),id+' '+number)
        return {id,label,top,bottom,stats}
      })
      row.frames.push({files,stats,...distance(a.data,b.data)})
    }
    rows.push(row)
  }
  const meta={older,newer,folder,rows}
  const csv=[['number','fighter','view','fine_percent','edge_percent','chroma_percent','channel_clipped_before_percent','channel_clipped_after_percent','pre_garment_body_triangles_before','pre_garment_body_triangles_after','curved_midpoints'].join(',')]
  for(const row of rows)for(const [v,{stats:s}] of row.frames.entries()){
    csv.push([row.number,'"'+row.title.replaceAll('"','""')+'"',names[v],...fields.map(k=>s[k].toFixed(3)),s.clipBefore.toFixed(4),s.clipAfter.toFixed(4),row.mesh?.before,row.mesh?.after,row.mesh?.curved].join(','))
  }
  fs.writeFileSync(html.replace(/\.html$/i,'.csv'),csv.join('\r\n')+'\r\n',{flag:'wx'})
  const bands=['number,fighter,area,top,bottom,fine_percent,edge_percent,chroma_percent']
  for(const row of rows)for(const area of row.regions){
    bands.push([row.number,'"'+row.title.replaceAll('"','""')+'"',area.label,area.top,area.bottom,
      ...fields.map(k=>area.stats[k].toFixed(3))].join(','))
  }
  fs.writeFileSync(html.replace(/\.html$/i,'-areas.csv'),bands.join('\r\n')+'\r\n',{flag:'wx'})
  const template=fs.readFileSync(path.join(__dirname,'CastHD.html'),'utf8')
  fs.writeFileSync(html,template.replace('/*CAPTURE_DATA*/',()=>JSON.stringify(meta).replaceAll('<','\\u003c')),{flag:'wx'})
  const mean=a=>a.reduce((x,y)=>x+y,0)/a.length
  for(let v=0;v<2;v++){
    const frames=rows.map(row=>row.frames[v])
    console.log(names[v],'identical',frames.filter(f=>!f.meanAbsoluteError).length)
    for(const k of fields){
      const vals=frames.map(f=>f.stats[k])
      console.log(k,'change',mean(vals).toFixed(2),'positive',vals.filter(x=>x>0).length,'>=70%',vals.filter(x=>x>=70).length,
        'range',Math.min(...vals).toFixed(2),Math.max(...vals).toFixed(2))
    }
    console.log('Mean clipped % before / after',...['clipBefore','clipAfter'].map(k=>mean(frames.map(f=>f.stats[k])).toFixed(4)))
  }
  const gains=Array.from(meshes.values(),m=>m.delta)
  console.log('Expansion triangles % min, mean, max, count >=70%',Math.min(...gains).toFixed(2),mean(gains).toFixed(2),Math.max(...gains).toFixed(2),gains.filter(x=>x>=70).length)
  console.log('HD files',...seen.map(s=>s.size))
}
if(require.main===module)build(...process.argv.slice(2)).catch(e=>{console.error(e);process.exitCode=1})
module.exports={geometry,readLog,pairedGeometry}
