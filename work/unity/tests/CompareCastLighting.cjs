'use strict'
// Compare the original player JPEGs without cropping, aligning or re-encoding.
// Usage: node CompareCastLighting.cjs OLD_CAST NEW_CAST OLD_TAG NEW_TAG OUTPUT.html
const fs = require('node:fs')
const path = require('node:path')
const assert = require('node:assert/strict')
const {measure,compare} = require('./CastStatistics.cjs')
const sharp = require('sharp')
const {pixels,distance} = require('./CompareRecoveredFrames.cjs')

async function build(previous,current,oldTag,newTag,destination) {
  const tags = [oldTag,newTag]
  for (const tag of tags) assert.match(tag,/^Q\d+[a-z]?$/)
  assert.notEqual(oldTag,newTag)
  assert.match(destination,/\.html$/i)
  const roster = JSON.parse(fs.readFileSync('Unity/Logs/MoveGuide.json','utf8'))
  assert.equal(roster.length,114)
  const dirs = [previous,current]
  for (const dir of dirs) {
    const log = fs.readFileSync(path.join(dir,'player.log'),'utf8')
    assert.match(log,/^CAST_COMPLETE count=114 errors=0\r?$/m)
    assert.doesNotMatch(log,/^(MAP_FAULT|RESERVE_MAPS|BASE_MAPS|Shader error)/m)
  }
  const groups = []
  const detailed = ['FaceProofHD','CastProofHD'].some(name=>fs.existsSync(path.join(current,name)))
  const unique = new Set()
  for (const view of ['FaceProof','CastProof']) {
    const rows = []
    for (const {number,title} of roster) {
      assert.equal(number,rows.length+1)
      const buffers = await Promise.all(dirs.map(dir=>pixels(dir,view,number)))
      const frames = dirs.map(dir=>fs.readFileSync(path.join(dir,view,String(number).padStart(3,'0')+'.jpg'),'base64'))
      const result = distance(...buffers)
      const stats = compare(...buffers.map(buffer=>measure(buffer,480,270)))
      let hd
      if (detailed) {
        const src=path.join(current,view+'HD',String(number).padStart(3,'0')+'.jpg')
        const original=fs.readFileSync(src)
        const meta=await sharp(original).metadata()
        assert.deepEqual([meta.format,meta.width,meta.height],['jpeg',1920,1080],src)
        const digest=require('node:crypto').createHash('sha256').update(original).digest('hex')
        assert(!unique.has(digest),'Duplicate HD capture '+src)
        unique.add(digest)
        hd=original.toString('base64')
      }
      rows.push({number,title,frames,hd,stats,...result})
    }
    console.log(view, 'pairs',rows.length,'identical',rows.filter(r=>!r.meanAbsoluteError).length,
      'average channel change', (rows.reduce((n,r)=>n+r.meanAbsoluteError,0)/rows.length).toFixed(3),
      'largest changes',rows.slice().sort((a,b)=>b.meanAbsoluteError-a.meanAbsoluteError).slice(0,4).map(r=>r.title))
    for(const key of ['fine','contrast','chroma']){
      const values=rows.map(r=>r.stats[key])
      assert(values.every(Number.isFinite),view+' '+key)
      console.log(view,key,'mean % change', (values.reduce((a,b)=>a+b,0)/values.length).toFixed(2),
        'increased',values.filter(x=>x>0).length,'at least 70%',values.filter(x=>x>=70).length)
    }
    console.log(view,'max % pixels with a channel at 255',Math.max(...rows.map(row=>row.stats.clipAfter)).toFixed(4))
    groups.push(rows)
  }
  console.log('Verified HD frames',unique.size)
  const data = JSON.stringify({tags,groups,detailed}).replace(/</g,'\\u003c')
  const html = `<!doctype html><html lang="en"><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>Gladiators | Roster comparison</title>
<style>
*{box-sizing:border-box}body{background:#101315;color:#f1eee5;margin:auto;padding:clamp(12px,4vw,54px);font:16px/1.5 system-ui;max-width:1340px}
small,figcaption,output{color:#dcb678;font-weight:650;letter-spacing:.1em;text-transform:uppercase}h1{font:400 clamp(28px,4vw,52px) Georgia;margin:.38em 0 .55em}
nav,section{display:flex;gap:12px;align-items:center;flex-wrap:wrap}
button,select{font:inherit;border:1px solid #565955;color:inherit;background:#212728;border-radius:5px;padding:10px;max-width:100%}
button{cursor:pointer}button:hover,button[aria-pressed=true]{background:#dcb678;color:#171311}select{flex:auto}
section{margin:22px 0}figure{flex:1 1 min(420px,100%);margin:0}img{display:block;width:100%;height:auto;background:#090c0f}
figcaption{border-top:1px solid #464848;padding:9px 0}p{color:#bcc2bd;max-width:77ch}output{display:block;margin:12px 0;font-size:14px}
#detail[hidden]{display:none}#detail{overflow:auto;max-height:82vh;margin-top:20px}
#detail img{cursor:zoom-in}#detail img.zoom{width:1920px;max-width:none;cursor:zoom-out}
#measure{font-variant-numeric:tabular-nums;color:#dcb678}summary{cursor:pointer}
</style>
<small>Gladiators &nbsp; / &nbsp; Bloodlines of War</small>
<h1>Fighter lighting review</h1>
<nav aria-label="Fighter and camera">
<button id="prev" aria-label="Previous fighter">←</button><select id="warrior" aria-label="Fighter"></select>
<button id="next" aria-label="Next fighter">→</button>
<button id="face">Portrait</button><button id="cast">Full body</button><button hidden id="hd">Inspect HD</button></nav>
<div id="detail" hidden><img width="1920" height="1080" alt="Current HD capture"></div>
<section><figure><figcaption></figcaption><img width="480" height="270" alt=""></figure>
<figure><figcaption></figcaption><img width="480" height="270" alt=""></figure></section>
<output aria-live="polite"></output>
<details><summary>Measurements at the same resolution</summary>
<p id="measure"></p><p>Percent changes use both 480 × 270 frames. Fine contrast measures the difference between each pixel and its four nearest neighbors. Edge contrast uses the luminance gradient across four pixels. Chroma uses the range of RGB values per pixel. These figures include scenery and possible compression artifacts. A higher value does not establish better realism.</p></details>
<p>Use the arrow keys to step through all 114 fighters. Both views use the original 480 × 270 player captures. Lighting, pose timing and JPEG compression can all change pixels. Review the eyes, skin, fabric and metal by sight. Where available, select Inspect HD and click the new capture to zoom to native size.</p>
<script>
const {groups,tags,detailed}=${data}
const get=id=>document.getElementById(id)
const picker=get('warrior')
let view=0
for(const {title,number} of groups[0]) picker.add(new Option(String(number).padStart(3,'0')+' · '+title))
function draw(step=0) {
  picker.selectedIndex=(picker.selectedIndex+step+groups[0].length)%groups[0].length
  const row=groups[view][picker.selectedIndex]
  if(detailed && !get('detail').hidden){
    const img=get('detail').querySelector('img')
    img.src='data:image/jpeg;base64,'+row.hd
    img.alt=tags[1]+' '+row.title+(view?' full body':' portrait')
  }
  get('measure').textContent=['Fine contrast '+row.stats.fine.toFixed(1)+'%',
    'Edge contrast '+row.stats.contrast.toFixed(1)+'%','Chroma '+row.stats.chroma.toFixed(1)+'%'].join('  ·  ')
  document.querySelectorAll('figure').forEach((f,i)=>{
    f.querySelector('figcaption').textContent=tags[i]+(i?' · Current':' · Previous')
    const img=f.querySelector('img')
    img.alt=tags[i]+' '+row.title+(view?' full body':' portrait')
    img.src='data:image/jpeg;base64,'+row.frames[i]
  })
  get('face').setAttribute('aria-pressed',view===0)
  get('cast').setAttribute('aria-pressed',view===1)
  document.querySelector('output').textContent=row.number+' / 114   ·   '+row.title
}
get('hd').hidden=!detailed
get('hd').onclick=()=>{
  const box=get('detail')
  box.hidden=!box.hidden
  get('hd').setAttribute('aria-pressed',!box.hidden)
  get('hd').textContent=box.hidden?'Inspect HD':'Hide HD'
  draw()
}
get('detail').querySelector('img').onclick=e=>{
  const box=get('detail')
  const img=e.currentTarget
  const rect=img.getBoundingClientRect()
  const x=(e.clientX-rect.left)/rect.width
  const y=(e.clientY-rect.top)/rect.height
  const zoom=img.classList.toggle('zoom')
  box.scrollLeft=zoom?Math.max(0,x*img.clientWidth-box.clientWidth/2):0
  box.scrollTop=zoom?Math.max(0,y*img.clientHeight-box.clientHeight/2):0
}
get('face').onclick=()=>{view=0;draw()}
get('cast').onclick=()=>{view=1;draw()}
get('prev').onclick=()=>draw(-1)
get('next').onclick=()=>draw(1)
picker.onchange=()=>draw()
document.onkeydown=e=>{
  if(e.target===picker||e.altKey||e.metaKey||e.ctrlKey)return
  if(e.key==='ArrowLeft')draw(-1)
  if(e.key==='ArrowRight')draw(1)
}
draw()
</script></html>`
  fs.writeFileSync(destination,html,{flag:'wx'})
}
if (require.main === module) build(...process.argv.slice(2)).catch(error=>{console.error(error);process.exitCode=1})
