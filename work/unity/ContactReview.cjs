'use strict'
const fs=require('node:fs'),path=require('node:path'),sharp=require('sharp'),assert=require('node:assert/strict')
const root=path.resolve(__dirname,'../../Unity')
const roster=JSON.parse(fs.readFileSync(path.join(root,'Assets/Resources/Roster.json'),'utf8')).fighters
const pics=['Guard','Hand','Off','Feet']
const names=['Guard','Right hand','Left hand','Feet']
const folders=['ContactsBefore','Contacts']
const fits=folders.map(dir=>fs.readFileSync(path.join(root,'Logs',dir,'HopliteFit.csv'),'utf8').trim().split(/\r?\n/).slice(1).map(a=>a.split(',').map(Number)))
const reports=['BeforeRosterHands/Verify.log','GladiatorsVerification.log'].map(file=>{
 const log=fs.readFileSync(path.join(root,'Logs',file),'utf8').split('GLADIATORS_VERIFY_START').pop()
 assert(log.includes('GLADIATORS_VERIFY_COMPLETE errors=0'),'Complete a successful Windows run before updating the viewer')
 const wrist=new Map([...log.matchAll(/^GRIP (\d+) source=[\d.]+ delta=([\d.]+) peak=([\d.]+)/gm)].map(([,id,d,p])=>[+id,[+d,+p]]))
 const slide=new Map([...log.matchAll(/^MOTION (\d+) .*?slide=([\d.]+)/gm)].map(([,id,d])=>[+id,+d]))
 assert(wrist.size===20&&slide.size===20)
 return roster.map(f=>[...wrist.get(f.id),slide.get(f.id)])
})
const mean=arr=>arr.reduce((a,b)=>a+b,0)/arr.length
const short=n=>n.toFixed(1)
function metrics(id,k){
 const rows=fits[k].filter(r=>r[0]===id)
 assert(rows.length===30&&rows.every((r,i)=>r[1]===i&&r.length===7&&r.every(Number.isFinite)))
 return [2,3,4,5].map(idx=>mean(rows.map(row=>row[idx])))
}
async function run(){
 const all=[]
 for(const f of roster){
  const i=f.id, m=folders.map((_,j)=>metrics(i,j))
  const views=[]
  for(const cam of pics){
   const pair=await Promise.all(folders.map(async dir=>{
    const src=path.join(root,'Logs',dir,String(i).padStart(2,'0')+cam+'.jpg')
    assert(fs.statSync(src).size>12000)
    const jpg=await sharp(src).resize(1280).jpeg({quality:91,chromaSubsampling:'4:4:4'}).toBuffer()
    return 'data:image/jpeg;base64,'+jpg.toString('base64')
   }))
   views.push(pair)
  }
  const open=[0,3,4,6,7,8,17].includes(i)?'data:image/jpeg;base64,'+(await sharp(path.join(root,'Logs/Contacts',String(i).padStart(2,'0')+'Uncovered.jpg')).resize(1280).jpeg({quality:93}).toBuffer()).toString('base64'):null
  all.push({name:f.title,prop:f.prop,m,views,open,action:reports.map(run=>run[i])})
 }
 assert(all.length===20)
 const total=k=>all.flatMap(x=>x.m[k].slice(0,2))
 console.log('Mean angular mismatch before/after',short(mean(total(0))),short(mean(total(1))),'Largest average',short(Math.max(...total(1))))
 console.log('Averages per fighter (right, left, rear, lead)')
 for(const x of all)console.log(x.name,x.m.map(row=>row.map(short).join(' ')).join(' -> '))
 console.log('Count of more aligned hands',total(1).filter((n,i)=>n<total(0)[i]).length)
 const page=`<!doctype html><html lang="en"><meta charset="UTF-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Hands and feet • Gladiators</title><style>
*{box-sizing:border-box}body{background:#121110;color:#f4ecdd;margin:0 auto;padding:24px 4% 50px;font-family:system-ui,sans-serif;max-width:1900px}
header,.toolbar,.switch,.pair{display:flex;align-items:center;justify-content:space-between;gap:14px;flex-wrap:wrap}
header{border-bottom:1px solid #574331;padding-bottom:15px}h1{font:normal clamp(32px,3.8vw,58px) Georgia;margin:6px 0}
small,label{color:#ddb578;text-transform:uppercase;font-size:12px;letter-spacing:.16em;font-weight:700}
button,select{color:inherit;font-size:16px;background:#241f1b;border:1px solid #72563c;border-radius:3px;padding:10px 16px;cursor:pointer}
button:hover,select:hover{border-color:#f4d8a8}button[aria-pressed=true]{color:#211b14;background:#dab47d}
.toolbar{margin:20px 0}.switch{gap:6px;justify-content:flex-start}.pair{align-items:start}.pair figure{flex:1;min-width:0;margin:0;position:relative}
img{width:100%;aspect-ratio:16/9;display:block;background:#191816}figcaption{position:absolute;background:#100e0cdb;left:8px;top:8px;padding:5px 10px;font-size:14px;border-left:3px solid #e0b272}
#numbers{display:grid;grid-template-columns:repeat(4,1fr);gap:8px;margin:19px 0}#numbers div{padding:16px;background:#23201d;border-top:1px solid #856440}
#numbers strong{font:normal clamp(22px,2.2vw,35px) Georgia;display:block;margin:7px 0}p{max-width:90ch;font-size:16px;line-height:1.55;color:#d6c8b6}
table{margin:18px 0;border-collapse:collapse;width:min(760px,100%);font-variant-numeric:tabular-nums}td,th{border-bottom:1px solid #534333;padding:8px 4px;text-align:right}td:first-child,th:first-child{text-align:left}th{color:#e1ba89}details{margin-top:1em}a{color:#e7bf81}summary{cursor:pointer;color:#f4d09b}button:focus-visible,select:focus-visible{outline:2px solid white}
@media(max-width:820px){.pair{display:block}figure+figure{margin-top:10px!important}#numbers{grid-template-columns:repeat(2,1fr)}button,select{padding:9px 11px}body{padding:20px 3%}}
</style>
<header><div><small>Gladiators &nbsp; / &nbsp; Bloodlines of War</small><h1>Hands and feet</h1></div><div class="switch"><button id="prev" aria-label="Previous fighter">‹</button><select id="fighter" aria-label="Fighter"></select><button id="next" aria-label="Next fighter">›</button></div></header>
<div class="toolbar"><div><small id="name"></small></div><div class="switch" id="views"></div></div>
<div class="pair"><figure><img id="first" alt="Previous pose"><figcaption>Before</figcaption></figure><figure><img id="last" alt="Updated pose"><figcaption>Current</figcaption></figure></div>
<div id="numbers" aria-live="polite"></div><p id="caption"></p><figure id="extra" style="max-width:760px;margin:0 0 1em;position:relative" hidden><img alt="Current left hand with props hidden" id="cut"><figcaption>Current &nbsp; / &nbsp; Props hidden</figcaption></figure>
<details open><summary>Attack motion in the Windows player</summary>
<table><thead><tr><th>Seven sequences</th><th>Before</th><th>Current</th></tr></thead><tbody id="motion"></tbody></table>
<p>The player tests the normal attacks, distance attack, special and both combo finishes at 60 steps per second. The first row measures how abruptly the grip center changes direction or speed. It is the root mean square of the change in the displacement vector between steps, in millimeters per step squared. The second shows the largest single step. The third measures average sideways travel while the foot is planted. These tests measure the movement of points on the rig. They do not test every finger or identify every collision.</p></details>
<details open><summary>Reading the measurements</summary>
<p>Each pair shows the previous and current Unity guards. Angles are averages over 30 samples at 60 steps per second after a half-second warmup. The pictures show the last sample. Use the arrows to change fighter and 1–4 to change camera.</p>
<p>For the Spartan, wrist bend compares the elbow-to-wrist line to the palm axis. For the other 19, the estimate compares the line from a sleeve cross-section to the center of the grip against the rendered hand axis. A lower value means a straighter line. A living wrist needs some bend, especially around a hilt. These angles measure alignment, not comfort or clipping.</p>
<p>Foot headings come from low vertices near heel and toe, relative to straight ahead. Positive is toward the fighter’s right. The Spartan’s sandals follow the measured sole mesh. The barefoot Zulu uses the body mesh. A contact heading describes a stance, not a walking cycle. The game’s separate player checks cover movement.</p></details>
<script>
const all=${JSON.stringify(all)},names=${JSON.stringify(names)}
const get=id=>document.getElementById(id), select=get('fighter')
let idx=0,cam=1
all.forEach((f,i)=>select.add(new Option(String(i+1).padStart(2,'0')+'   '+f.name,String(i))))
names.forEach((n,i)=>{const b=document.createElement('button');b.textContent=n;b.onclick=()=>{cam=i;render()};get('views').appendChild(b)})
function render(){
 const x=all[idx];select.value=idx;get('name').textContent=x.name+'   /   '+x.prop
 ;[...get('views').children].forEach((b,i)=>b.setAttribute('aria-pressed',i===cam))
 ;['first','last'].forEach((id,k)=>{get(id).src=x.views[cam][k];get(id).alt=x.name+' '+names[cam]+(k?' current':' before')})
 get('numbers').innerHTML=['Right wrist','Left wrist','Rear foot','Lead foot'].map((label,j)=>'<div><small>'+label+'</small><strong>'+x.m[0][j].toFixed(1)+'° → '+x.m[1][j].toFixed(1)+'°</strong></div>').join('')
 get('motion').innerHTML=['Change in grip motion','Largest grip step (mm)','Planted foot travel (mm/step)'].map((s,i)=>'<tr><td>'+s+'</td>'+x.action.map(row=>'<td>'+row[i].toFixed(i===2?3:2)+'</td>').join('')+'</tr>').join('')
 get('extra').hidden=cam!==2||!x.open;if(!get('extra').hidden)get('cut').src=x.open
 get('caption').textContent=cam===2&&x.open?'The shield blocks the front view. The additional image below shows this same pose with the props hidden.':''
}
function change(step){idx=(idx+step+all.length)%all.length;render()}
get('prev').onclick=()=>change(-1);get('next').onclick=()=>change(1)
select.onchange=()=>{idx=+select.value;render()}
onkeydown=e=>{if(e.target===select||e.altKey||e.ctrlKey||e.metaKey)return;if(e.key==='ArrowLeft')change(-1);else if(e.key==='ArrowRight')change(1);else if(/^[1-4]$/.test(e.key)){cam=+e.key-1;render()}}
render()
</script></html>`
 fs.writeFileSync(path.join(root,'Fighter-Review.html'),page)
}
run().catch(e=>{console.error(e);process.exitCode=1})
