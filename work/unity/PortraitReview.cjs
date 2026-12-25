'use strict';
// node work/unity/PortraitReview.cjs <quick roster capture folder> <output.html>
// The photograph, the two in-engine views and the shield fitting share a
// publication number. Grid slot order can differ from publication order.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const sharp=require('sharp');
const {entries}=require('../../Unity/Assets/Resources/Bloodlines.json');
const [folder,target]=process.argv.slice(2);
const gear={brace:'Forearm band and handgrip',central:'Central handle',stave:'Stave grip',crossbar:'Horizontal handgrip',loops:'Paired hand straps',suspension:'Suspension strap'};
async function build(){
    assert.equal(entries.length,114);
    const shield=new Map();
    for(const row of fs.readFileSync(path.join(folder,'shields.csv'),'utf8').trim().split(/\r?\n/).slice(1)){
        const [id,,,grip]=row.split(',');
        assert(gear[grip]);shield.set(+id,gear[grip]);
    }
    assert.equal(shield.size,26);
    const atlas=fs.readFileSync(path.join(__dirname,'../../Unity/Assets/Resources/CourtPortraits.bytes'));
    const {width,height}=await sharp(atlas).metadata();
    const size=width/19;
    assert.equal(height/6,size);
    const roster=[];
    for(const {number:n,name,origin} of entries){
        assert.equal(n,roster.length+1);
        const portrait=await sharp(atlas).extract({left:((n-1)%19)*size,top:Math.floor((n-1)/19)*size,width:size,height:size}).webp({quality:93}).toBuffer();
        const pose=async suffix=>{
            const source=path.join(folder,String(n).padStart(3,'0')+'-'+suffix+'.jpg');
            const bytes=await sharp(source).resize(600).webp({quality:90}).toBuffer();
            return bytes.toString('base64');
        };
        roster.push({name,origin,grip:shield.get(n),art:portrait.toString('base64'),stance:await pose('00'),step:await pose('06')});
    }
    for(const key of ['name','art','stance','step'])assert.equal(new Set(roster.map(r=>r[key])).size,114,key);
    fs.writeFileSync(target,html.replace('/*data*/',()=>JSON.stringify(roster).replaceAll('<','\\u003c')),{flag:'wx'});
    console.log('Built',roster.length,'portrait comparisons with',shield.size,'shields.');
}
const html=`<!doctype html>
<html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Gladiators • The fighter gallery</title>
<style>
*{box-sizing:border-box}body{margin:auto;max-width:1450px;padding:24px 4vw;color:#f4e4cb;background:#101216;font:16px system-ui}header,nav,footer,.title{display:flex;flex-wrap:wrap;align-items:center;gap:10px 16px}header{border-bottom:1px solid #605341;padding-bottom:20px;justify-content:space-between}small,figcaption{font-size:12px;letter-spacing:.16em;text-transform:uppercase;color:#e0b272}h1,h2{font:normal 2.1em Georgia,serif;margin:4px 0}h2{font-size:1.7em}main{display:grid;grid-template-columns: minmax(320px,1fr) minmax(0,1.65fr);gap:3vw;margin-top:22px}.title{justify-content:space-between}input,button,select{font:inherit;color:#f6e6cd;border:1px solid #7a6853;background:#202327;padding:10px 13px;border-radius:5px}button,select{cursor:pointer}button:hover,button[aria-pressed=true]{background:#ebbe80;color:#231c13}button:focus-visible,input:focus-visible,select:focus-visible{outline:3px solid #a9d6e7}#tiles{display:grid;grid-template-columns:repeat(auto-fill,minmax(60px,1fr));gap:5px;max-height:70vh;overflow:auto;padding:4px;align-content:start}#tiles button{padding:0;aspect-ratio:1;overflow:hidden;border:1px solid #52483c}#tiles button[aria-pressed=true],#tiles button:hover{outline:2px solid #efc079}#tiles img{display:block;width:100%;height:100%}figure{margin:0}article{display:grid;grid-template-columns:1fr 1fr;gap:14px;margin:18px auto}figure img{display:block;width:100%;background:#292d33;aspect-ratio:1;object-fit:contain;border:1px solid #615443}figcaption{padding:10px 0}#detail,footer,#count{color:#c5bdaf}#detail{min-height:22px}#count{font-size:14px;margin:0 0 12px}footer{margin-top:22px;border-top:1px solid #605341;padding-top:14px;font-size:14px}button:disabled{opacity:.4;cursor:default}#none{margin:1em 0}section[hidden]{display:none}#poses{justify-content:center}
@media(max-width:900px){main{display:flex;flex-direction:column-reverse}#tiles{max-height:32vh;grid-template-columns:repeat(auto-fill,minmax(49px,1fr))}body{padding:18px}header{padding-bottom:12px}h1{font-size:1.6em}h2{font-size:1.35em}nav{gap:7px}input{width:180px}button,select{font-size:14px;padding:8px}figcaption{font-size:10px;letter-spacing:.1em}article{gap:8px;margin:8px 0}}
</style>
<header><div><small>Gladiators &nbsp; / &nbsp; Bloodlines of War</small><h1>Fighter gallery</h1></div>
<nav><input id="query" type="search" aria-label="Search fighters and regions" placeholder="Fighter or region"><select id="filter" aria-label="Shield fitting"><option value="">All fighters</option><option value="shield">With shields</option><option value="brace">Forearm bands</option></select></nav></header>
<main><aside><p id="count" aria-live="polite"></p><div id="tiles"></div><p id="none" hidden>No matching fighters. Clear the search or change the shield filter.</p></aside>
<section id="panel"><div class="title"><h2 id="name"></h2><nav><button id="prev" aria-label="Previous fighter">←</button><button id="next" aria-label="Next fighter">→</button></nav></div>
<div id="detail" aria-live="polite"></div><article><figure><figcaption>Selection portrait</figcaption><img id="art" alt="Selection artwork"></figure><figure><figcaption>Arcade model</figcaption><img id="model" alt="Fitted 3D model"></figure></article><nav id="poses"><button id="stance">Guard stance</button><button id="step">Mid-stride</button></nav></section></main>
<footer>Use the arrow keys to switch fighters. The portraits are illustrations based on the game models. The Unity captures show the models under neutral lighting. Shield fittings reflect the loadout used in this game.</footer>
<script>
const roster=/*data*/;
const el=id=>document.getElementById(id),src=data=>'data:image/webp;base64,'+data;
let selected=12,pose='stance',list=[];
function show(id,scroll=true){
    selected=id;
    const fighter=roster[id];
    el('name').textContent=fighter.name;
    el('detail').textContent=[fighter.origin,fighter.grip].filter(Boolean).join('   ·   ');
    el('art').src=src(fighter.art);
    el('model').src=src(fighter[pose]);
    for(const key of ['stance','step'])el(key).setAttribute('aria-pressed',key===pose);
    for(const b of el('tiles').children)b.setAttribute('aria-pressed',+b.dataset.id===id);
    const tile=el('tiles').children[list.indexOf(id)];
    if(scroll&&tile){const box=el('tiles'),bounds=box.getBoundingClientRect(),r=tile.getBoundingClientRect();if(r.top<bounds.top||r.bottom>bounds.bottom)box.scrollTop+=r.top-bounds.top-box.clientHeight*.4}
}
function refresh(){
    const q=el('query').value.trim().toLowerCase(),f=el('filter').value;
    list=[];el('tiles').replaceChildren();
    roster.forEach((r,id)=>{
        if(!(r.name+' '+r.origin).toLowerCase().includes(q)||f&&!r.grip||f==='brace'&&!r.grip.startsWith('Forearm'))return;
        list.push(id);
        const b=document.createElement('button'),img=document.createElement('img');
        b.title=r.name;b.dataset.id=id;img.src=src(r.art);img.alt=r.name;b.append(img);b.onclick=()=>show(id,false);el('tiles').append(b);
    });
    el('count').textContent=list.length+' of '+roster.length+' fighters';
    el('none').hidden=list.length>0;el('panel').hidden=!list.length;
    if(list.length)show(list.includes(selected)?selected:list[0]);
}
function step(n){if(list.length)show(list[(list.indexOf(selected)+n+list.length)%list.length])}
el('prev').onclick=()=>step(-1);el('next').onclick=()=>step(1);
for(const p of ['stance','step'])el(p).onclick=()=>{pose=p;show(selected,false)};
el('query').oninput=el('filter').onchange=refresh;
document.addEventListener('keydown',e=>{if(!['INPUT','SELECT'].includes(e.target.tagName)&&['ArrowLeft','ArrowRight'].includes(e.key)){e.preventDefault();step(e.key==='ArrowLeft'?-1:1)}});
refresh();
</script></html>`;
build().catch(e=>{console.error(e);process.exitCode=1});
