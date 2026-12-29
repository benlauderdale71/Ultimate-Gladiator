'use strict'
// Read captured pixels without rescaling, registration or image edits.
// Report differences for review. Pose timing can change between loads.
const fs = require('node:fs')
const path = require('node:path')
const assert = require('node:assert/strict')
const sharp = require('sharp')
async function pixels(dir,view,id) {
  const file = path.join(dir,view,String(id).padStart(3,'0')+'.jpg')
  const {data,info} = await sharp(file,{failOn:'error'}).raw().toBuffer({resolveWithObject:true})
  assert.deepEqual([info.width,info.height,info.channels],[480,270,3],file)
  return data
}
function distance(a,b) {
  let error = 0, changed = 0
  for(let i=0;i<a.length;i+=3) {
    const r = Math.abs(a[i]-b[i]), g = Math.abs(a[i+1]-b[i+1]), blue = Math.abs(a[i+2]-b[i+2])
    error += r+g+blue
    if(Math.max(r,g,blue)>16)changed++
  }
  return {meanAbsoluteError:error/a.length,changedPercent:300*changed/a.length}
}
async function compare(full,recovered,baseline) {
  const logs = [full,recovered].map(dir=>fs.readFileSync(path.join(dir,'player.log'),'utf8'))
  for (const log of logs) assert.match(log,/^CAST_COMPLETE count=114 errors=0$/m)
  assert.doesNotMatch(logs[0],/^(MAP_FAULT|MAP_RESTORED|RESERVE_MAPS|BASE_MAPS) /m)
  if (baseline) {
    const log = fs.readFileSync(path.join(baseline,"player.log"),"utf8")
    assert.match(log,/^CAST_COMPLETE count=114 errors=0$/m)
    assert.doesNotMatch(log,/^(MAP_FAULT|MAP_RESTORED|RESERVE_MAPS|BASE_MAPS) /m)
  }
  const restored = new Set([...logs[1].matchAll(/^MAP_RESTORED fighter=(\d+)$/gm)].map(m=>Number(m[1])))
  const views = {}
  for (const view of ['FaceProof','CastProof']) {
    const pairs = []
    for(let fighter=1;fighter<=114;fighter++){
      assert(restored.has(fighter),'Missing recovery for '+fighter)
      const [a,b] = await Promise.all([pixels(full,view,fighter),pixels(recovered,view,fighter)])
      const baselineDelta = baseline ? distance(a,await pixels(baseline,view,fighter)) : undefined
      pairs.push({fighter,...distance(a,b),baselineDelta})
    }
    pairs.sort((a,b)=>b.meanAbsoluteError-a.meanAbsoluteError)
    views[view] = {identicalToBaseline:baseline ? pairs.filter(p=>p.baselineDelta.meanAbsoluteError===0).length : undefined,
      worstBaselineError:baseline ? Math.max(...pairs.map(p=>p.baselineDelta.meanAbsoluteError)) : undefined,
      maxBaselineChangedPercent:baseline ? Math.max(...pairs.map(p=>p.baselineDelta.changedPercent)) : undefined,
      mean:pairs.reduce((sum,r)=>sum+r.meanAbsoluteError,0)/114,worst:pairs[0],pairs}
  }
  return views
}
if(require.main===module) compare(...process.argv.slice(2)).then(views=>console.log(JSON.stringify(views,null,2)))
module.exports={pixels,distance,compare}
