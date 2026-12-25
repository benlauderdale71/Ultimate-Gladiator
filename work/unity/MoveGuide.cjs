// Build a portable companion from production moves, timings and portrait atlas.
// Run work/unity/tests/CheckLive.ps1 --guide first.
const fs=require('fs'), path=require('path');
const roster=JSON.parse(fs.readFileSync('Unity/Logs/MoveGuide.json','utf8'));
const atlas=fs.readFileSync('Unity/Assets/Resources/CourtPortraits.bytes');
const file=process.argv[2]||'Unity/Logs/Gladiators-Move-Guide.html';
if(roster.length!==114||roster.some((f,i)=>f.number!==i+1||f.moves.length!==56||new Set(f.moves.map(m=>m.input)).size!==56||new Set(f.moves.map(m=>m.code)).size!==56||f.moves.some(m=>!/^[ASDF]{3}$/.test(m.code))))throw Error("Incomplete game data");
const page=`<!doctype html>
<html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Gladiators · Combo atlas</title>
<style>
*{box-sizing:border-box}body{margin:0;background:#121314;color:#f4e9d7;font:16px/1.45 system-ui,sans-serif}
main{max-width:1170px;margin:auto;padding:0 clamp(14px,4vw,55px) 48px}header{display:flex;align-items:center;gap:20px;flex-wrap:wrap;justify-content:space-between;border-bottom:1px solid #62462e;padding:20px 0}
.brand{font:24px Georgia;letter-spacing:3px}.eyebrow,th,label{color:#e8be81;font-size:12px;letter-spacing:1.8px;text-transform:uppercase;font-weight:600}
h1{font:clamp(24px,4.2vw,48px)/1 Georgia;letter-spacing:.02em;margin:11px 0 8px}p{margin:6px 0;color:#c7bfb4}
.profile{display:flex;flex-wrap:wrap;align-items:center;gap:12px 24px;padding:24px 0 16px}
#portrait{background:#261d1a url(data:image/jpeg;base64,${atlas.toString('base64')}) no-repeat;background-size:1900% 600%;width:clamp(112px,18vw,188px);aspect-ratio:1;outline:1px solid #ae8753;outline-offset:-4px;border-radius:3px}
#bio{flex:1 1 260px}.panel{border-left:3px solid #c08c4f;padding:5px 15px;background:#1c1c1c;flex:1 0 235px}
.controls{display:flex;flex-wrap:wrap;gap:12px 16px;align-items:end;margin:18px 0}
label{display:grid;gap:6px;flex:1}select,input,button{background:#202326;color:#f6ecdc;padding:10px 11px;border:1px solid #65513c;border-radius:3px;font:15px system-ui;width:100%;min-width:140px}
button{width:auto;cursor:pointer;background:#56241c;border-color:#935739}
:focus-visible{outline:2px solid #b4dbff;outline-offset:2px}select:hover,button:hover,input:hover{border-color:#c89560}
#pick{min-width:230px}#find{min-width:200px}kbd{border:1px solid #705e45;background:#30281e;border-radius:4px;color:#f4d8a3;padding:3px 6px;font:600 13px system-ui;display:inline-block;min-width:25px;text-align:center}
#tips{margin:9px 0;color:#dbc7a9}#count{font-size:14px;color:#97c5d4;margin:12px 0}.scroll{overflow:auto;border-top:1px solid #987549}table{border-collapse:collapse;width:100%;white-space:nowrap;font-variant-numeric:tabular-nums}
td,th{text-align:left;padding:10px 11px;border-bottom:1px solid #39322c}td{font-size:15px}th{background:#27211b}td:nth-child(n+6),th:nth-child(n+6){text-align:right}
tr:nth-child(even){background:#1a1c1e}tr:hover{background:#38281e}td:first-child{color:#c1925f}td:nth-child(5){color:#aac9dc}small{font-size:12px;color:#d4aa69;display:block}footer{margin-top:18px}details{margin:14px 0;background:#202020;padding:12px 14px}summary{cursor:pointer;color:#ecd0a2}strong{color:#fff1dc}
@media(max-width:600px){.profile{gap:10px}#bio{flex-basis:170px}#portrait{width:99px}.panel{flex-basis:100%}td,th{padding:8px;font-size:13px}header{gap:8px}select,button,input{font-size:16px}.brand{font-size:20px}body{font-size:14px}}
</style><main>
<header><div class="brand">GLADIATORS</div><div class="eyebrow">Bloodlines of War &nbsp; / &nbsp; Combo atlas</div><select aria-label="Select fighter" id="pick" style="width:auto;max-width:100%"></select></header>
<section class="profile"><div id="portrait" role="img"></div><div id="bio"><div class="eyebrow" id="origin"></div><h1 id="name"></h1><p id="style"></p><p id="equipment"></p></div>
<div class="panel"><p><kbd>A</kbd> <kbd>S</kbd> &nbsp;Upper body</p><p><kbd>D</kbd> <kbd>F</kbd> &nbsp;Lower body</p><p><kbd>E</kbd> &nbsp;<span id="distance"></span></p><p><kbd>Q</kbd> &nbsp;<span id="special"></span> · Full meter</p></div></section>
<p id="tips"><strong>To perform one technique</strong>, hold <kbd>Shift</kbd> and tap the three letters in order. Leave no more than 0.45 seconds between taps. The code works facing either way. You can also use the original input.</p>
<details open><summary>Three-hit combinations &nbsp; · &nbsp; Play without Shift</summary><p>Tap each button within 0.30 seconds of the last. A miss or a block can break the chain.</p><div id="routes"></div></details>
<details><summary>How to practice and read the numbers</summary><p>Press <strong>L</strong> at fighter select to open the move list. Pick an action and press Enter for the Armory preview. Press <strong>T</strong> at fighter select for practice, then F1 to choose a move and Enter to try it. Tap Down to guard, Up to dash or Space to jump.</p>
<p>For the original input, tap each direction, then the attack. For two attacks, press the second within 0.30 seconds. In means toward your opponent. Out means away. Release a direction between repeated taps. Change direction within 15 ticks, then attack within 14 ticks. The game runs 60 combat ticks per second. Impact and recovery show ticks before contact and time to reset. Reach uses game units. Power precedes armor, range and counter adjustments.</p>
<p>Guard and parry depend on timing. Slips work against some lines, while retreats need space. A finishing hold in Simulation requires control at close range and can fail. Damage, names and stances are interpretations for the game.</p></details>
<section class="controls"><label>Find an action<input type="search" id="find" placeholder="e.g. ASD or sweep"></label>
<label>Moves<select id="kind"><option value="">All moves</option><option>Basic</option><option>Combination</option><option>Upper body</option><option>Lower body</option><option>Distance</option><option>Finishing hold</option></select></label>
<label>Defense<select id="guard"><option value="">All defenses</option></select></label>
<label>Sort by<select id="order"><option value="">Input</option><option value="damage">Power</option><option value="hit">Fastest impact</option><option value="range">Reach</option><option value="recovery">Fastest recovery</option></select></label>
<button id="face" aria-pressed="false">Facing right →</button></section>
<div id="count" role="status"></div><div class="scroll" tabindex="0"><table><thead><tr><th>Hold Shift</th><th>Original input</th><th>Technique</th><th>Intent</th><th>Defense</th><th>Power</th><th>Impact</th><th>Recovery</th><th>Reach</th></tr></thead><tbody id="list"></tbody></table></div>
<footer><p>114 fighters &nbsp; · &nbsp; 56 direct codes per fighter &nbsp; · &nbsp; 6,384 actions</p></footer></main>
<script>
const fighters=${JSON.stringify(roster).replace(/</g,'\\u003c')};
const el=id=>document.getElementById(id),pick=el("pick"),rows=el("list");
let flip=false;
for(const f of [...fighters].sort((a,b)=>a.title.localeCompare(b.title)))pick.add(new Option(f.title,f.number));
for(const g of [...new Set(fighters.flatMap(f=>f.moves.map(m=>m.defense)))].sort())el("guard").add(new Option(g,g));
pick.value='49';
function draw(){
 const f=fighters[+pick.value-1], i=f.number-1;
 el('portrait').style.backgroundPosition=(i%19)*100/18+'% '+Math.floor(i/19)*20+'%';
 el('portrait').setAttribute('aria-label',f.title+' waist-up game portrait');
 for(const [field,text] of Object.entries({name:f.title,origin:f.origin,style:f.style,equipment:f.equipment,distance:f.distance,special:f.specialName}))el(field).textContent=text;
 const q=el('find').value.toLowerCase().trim(),filter=el('kind').selectedIndex,g=el('guard').value,sort=el('order').value;
 let moves=f.moves.filter((m,j)=>[true,j<4,j>=4,!m.lower&&!m.ranged,m.lower,m.ranged,m.finish][filter]&&(!g||m.defense===g)&&[m.name,m.kind,m.target,m.input,m.defense,m.code].join(' ').toLowerCase().includes(q));
 if(sort)moves.sort((a,b)=>(sort==='hit'||sort==='recovery'?1:-1)*(a[sort]-b[sort]));
 const routes=el('routes');routes.replaceChildren();
 for(const line of f.combinations){
  const p=document.createElement('p'),keys=document.createElement('kbd');
  keys.textContent=line.input;p.append(keys,'   '+line.slots.map(i=>f.moves[i].name).join(' → '));routes.append(p);
 }
 rows.replaceChildren();
 for(const m of moves){
  let tr=rows.insertRow(),code=tr.insertCell(),seq=tr.insertCell();
  code.style.whiteSpace='nowrap';code.title='Hold Shift and tap '+m.code;
  for(const c of m.code){let tag=document.createElement('kbd');tag.textContent=c;code.append(tag,' ')}
  for(const key of m.input.split(/\\s*[+>]\\s*/)){
   if(seq.children.length)seq.append(' › ');
   let tag=document.createElement('kbd');tag.textContent=key==='Down'?'↓':key==='In'?(flip?'←':'→'):key==='Out'?(flip?'→':'←'):key;seq.append(tag);
  }
  seq.title=m.input;let title=tr.insertCell();title.textContent=m.name;
  let sub=document.createElement('small');sub.textContent=m.target+(m.finish?' · Finishing hold':m.ranged?' · Distance':'');title.append(sub);
  for(const v of [m.kind,m.defense==='None'?'—':m.defense,m.damage,m.hit,m.recovery,m.range])tr.insertCell().textContent=v;
 }
 el('count').textContent=moves.length?moves.length+' of 56 moves · '+(flip?'In ←   Out →':'In →   Out ←'):'No matches. Clear the filters or try another fighter.';
}
pick.onchange=()=>{el('find').value='';el('guard').value='';el('kind').selectedIndex=0;draw()};
for(const key of ['kind','guard','order','find'])el(key).oninput=draw;
el('face').onclick=()=>{flip=!flip;el('face').textContent=flip?'← Facing left':'Facing right →';el('face').setAttribute('aria-pressed',String(flip));draw()};
draw();
</script></html>`;
fs.writeFileSync(file,page,{flag:'wx'});console.log('Wrote',path.resolve(file));
