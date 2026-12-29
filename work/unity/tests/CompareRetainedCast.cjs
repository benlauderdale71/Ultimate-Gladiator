'use strict'
// Compare retained Q27c JPEGs with one complete, full-map candidate cast.
// This does not reconstruct lost player logs or award realism from pixel statistics.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict')
const sharp=require('sharp'),{createHash,randomInt}=require('node:crypto')
const {measure,compare}=require('./CastStatistics.cjs')
const [base,cast,out]=process.argv.slice(2)
async function run(){
  const log=fs.readFileSync(path.join(cast,'player.log'),'utf8')
  assert.match(log,/^CAST_COMPLETE count=114 errors=0\r?$/m)
  assert.match(log,/Builds[\\/]QualityPreviewQ28[\\/]Gladiators_Data/)
  assert.doesNotMatch(log,/^(MAP_FAULT|BASE_MAPS|RESERVE_MAPS|Shader error|Gladiators verification failed)/m)
  const roster=JSON.parse(fs.readFileSync('Unity/Logs/MoveGuide.json','utf8'))
  assert.equal(roster.length,114)
  fs.mkdirSync(out)
  const seen=[new Set(),new Set()],metrics=[],cases=[],hashes={}
  for(const [index,{number,title}] of roster.entries()){
    assert.equal(index+1,number)
    const id=String(number).padStart(3,'0'),flip=randomInt(2)
    cases.push({id,title,flip})
    for(const [v,view] of ['FaceProofHD','CastProofHD'].entries()){
      const files=[path.join(base,'Q27c-'+v+'-'+id+'.jpg'),path.join(cast,view,id+'.jpg')]
      const stats=[]
      for(const [j,file] of files.entries()){
        const bytes=fs.readFileSync(file)
        const hash=createHash('sha256').update(bytes).digest('hex')
        assert(!seen[j].has(hash),'Repeated image '+file)
        seen[j].add(hash)
        const {data,info}=await sharp(bytes,{failOn:'error'}).raw().toBuffer({resolveWithObject:true})
        assert.deepEqual([info.width,info.height,info.channels],[1920,1080,3])
        const name=id+'-'+v+'-'+(j^flip)+'.jpg'
        hashes[name]=hash
        fs.writeFileSync(path.join(out,name),bytes,{flag:'wx'})
        stats.push(measure(data,1920,1080))
      }
      metrics.push({number,title,view,...compare(...stats)})
    }
  }
  fs.writeFileSync(path.join(out,'evidence.json'),JSON.stringify({cases,metrics,hashes},null,2))
  const template=fs.readFileSync(path.join(__dirname,'BlindReview.html'),'utf8')
  fs.writeFileSync(path.join(out,'index.html'),template.replace('/*CASES*/',()=>JSON.stringify(cases).replaceAll('<','\\u003c')))
  for(const view of ['FaceProofHD','CastProofHD']){
    const rows=metrics.filter(r=>r.view===view)
    console.log(view,rows.length,'positive fine contrast',rows.filter(r=>r.fine>0).length,
      'mean fine contrast delta %',rows.reduce((n,r)=>n+r.fine,0)/rows.length)
  }
}
run().catch(error=>{console.error(error);process.exitCode=1})
