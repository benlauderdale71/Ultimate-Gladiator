'use strict';
// Offline viewer. Refer to the actual player PNG files, keeping original pixels.
const fs = require('node:fs');
const path = require('node:path');
const root=path.resolve(process.argv[2] || 'Unity/Builds/RosterPreview');
const read=f=>fs.readFileSync(path.join(root,'Checks',f),'utf8').trim().split(/\r?\n/);
const titles = new Map(read('Fit.log').map(s=> {
  const [n,...words]=s.split(' |')[0].trim().split(' ');
  return [+n,words.join(' ')];
}));
const focus=[
 [13,980,795],[17,1272,969],[1,1032,864],[71,1108,862],
 [22,997,840],[23,1284,738],[24,1354,913],[26,1024,977],
 [32,1100,869],[34,1282,1000],[36,1045,830],[40,1380,970],
 [43,1017,1058],[70,1203,871],[74,1220,869],[103,1014,840],[107,1074,1030],
 [51,1160,1208],[56,1190,1282]
];
const records=focus.map(([id,x,y])=>{
  const src='Checks/UHD/Guard-'+id+'.png';
  const name=titles.get(id);
  if(!name)throw Error('Missing fighter '+id);
  const files=[src,'Checks/Earlier/Menu-'+id+'.jpg','Checks/Menu-'+id+'.jpg','Checks/Motion-'+id+'-6.jpg','Checks/Motion-'+id+'-7.jpg'];
  files.forEach(file=>{if(!fs.existsSync(path.join(root,file)))throw Error('Missing capture '+file);});
  return {x,y,name,files};
});
const html=`<!doctype html>
<html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Gladiators · The Armory</title>
<style>
*{box-sizing:border-box}body{margin:0;background:#100f0e;color:#ede9dd;font:15px system-ui,sans-serif}
main{max-width:2000px;margin:auto;padding:16px 2.3vw}
header,nav,footer,.modes{display:flex;align-items:center;gap:9px;flex-wrap:wrap}
header,nav,footer{justify-content:space-between}header{border-bottom:1px solid #4a3a2e;padding:3px 0 15px}
b{font:22px Georgia,serif;letter-spacing:.12em}small{letter-spacing:.17em;color:#c7a575;font-size:12px}
nav{padding:15px 0}button,select,a{color:inherit;border:1px solid #60503d;background:#201c19;text-decoration:none;padding:10px 15px;font:inherit;border-radius:2px}
button,select{cursor:pointer}button:hover,a:hover,select:hover{border-color:#f6d39b}
button[aria-pressed=true]{background:#dbc097;color:#191510;border-color:#dbc097}
select{font:18px Georgia,serif;letter-spacing:.035em;max-width:66vw}
section{position:relative;overflow:hidden;touch-action:none;height:calc(100svh - 251px);min-height:340px;background:#090908;outline:1px solid #574534;cursor:grab}
section:active{cursor:grabbing}img{position:absolute;pointer-events:none;user-select:none;max-width:none}footer{padding:13px 0;color:#cbbca8;font-size:14px}a{padding:7px 12px}
@media(max-width:820px){section{height:62svh}header small{display:none}select{font-size:15px}button{padding:9px 10px}nav{gap:12px}}
</style>
<main><header><b>GLADIATORS</b><small id="size">THE ARMORY &nbsp; / &nbsp; 3840 × 2160</small><a href="FieldGuide.html">Field guide ↗</a></header>
<nav><div class="modes"><button aria-label="Previous fighter" id="prev">←</button><select id="roster" aria-label="Fighter"></select><button aria-label="Next fighter" id="next">→</button></div>
<div class="modes"><button data-mode="0">Full scene</button><button data-mode="1">Fighter</button><button data-mode="2">Detail</button><button data-mode="3">Actual pixels</button></div></nav>
<div class="modes" style="padding-bottom:14px"><button data-view="0">4K guard</button><button data-view="1">Earlier guard</button><button data-view="2">Updated guard</button><button data-view="3">Attack</button><button data-view="4">Distance</button></div>
<section id="stage" aria-label="Game capture"><img id="shot" alt="" draggable="false"></section>
<footer><span id="help">Drag to pan · Scroll to zoom · Arrow keys change fighters</span><a id="original" target="_blank" rel="noopener">Open original PNG ↗</a></footer>
</main>
<script>
const records=${JSON.stringify(records).replace(/</g,'\\u003c')};
const $=id=>document.getElementById(id);
const stage=$('stage'),shot=$('shot'),roster=$('roster'),options=[...document.querySelectorAll('[data-mode]')];
const takes=[...document.querySelectorAll('[data-view]')];
let index=0,mode=1,scale=1,x=0,y=0,drag=null,take=0;
const clamp=(f,b)=>Math.min(b,Math.max(-b,f));
function paint(){
 const w=stage.clientWidth,h=stage.clientHeight;
 const dx=clamp((1920-x)*scale,Math.max(0,(3840*scale-w)/2));
 const dy=clamp((1080-y)*scale,Math.max(0,(2160*scale-h)/2));
 x=1920-dx/scale;y=1080-dy/scale;
 Object.assign(shot.style,{width:3840*scale+'px',height:2160*scale+'px',left:w/2-x*scale+'px',top:h/2-y*scale+'px'});
}
function view(n){
 mode=n;
 const w=stage.clientWidth,h=stage.clientHeight,r=records[index];
 scale=[Math.min(w/3840,h/2160),Math.min(w/1175,h/1480),Math.min(w/665,h/540),(take===0?1:.375)/devicePixelRatio][n];
 x=take>=3?1920:[1920,1140,r.x,r.x][n];y=take>=3?1080:[1080,1005,r.y,r.y][n];
 options.forEach((b,i)=>b.setAttribute('aria-pressed',i===n));
 paint();
}
function select(i){
 index=(i+records.length)%records.length;
 roster.selectedIndex=index;
 const r=records[index],file=r.files[take];shot.alt=r.name+' · '+takes[take].textContent;
 shot.src=file;$('original').href=file;
 $('original').textContent=take===0?'Open original PNG ↗':'Open original JPEG ↗';
 $('size').textContent='THE ARMORY   /   '+(take===0?'3840 × 2160':'1440 × 810');
 takes.forEach((b,i)=>b.setAttribute('aria-pressed',i===take));
 options[2].textContent=take>=3?'Center':'Grip';
 view(mode);
}
records.forEach(r=>roster.add(new Option(r.name)));
options.forEach((b,i)=>b.onclick=()=>view(i));
takes.forEach((b,i)=>b.onclick=()=>{
 const compare=(take===1&&i===2)||(take===2&&i===1);
 const was=[scale,x,y];take=i;select(index);
 if(compare){[scale,x,y]=was;paint()}
});
roster.onchange=()=>select(roster.selectedIndex);
$('prev').onclick=()=>select(index-1);$('next').onclick=()=>select(index+1);
window.onkeydown=e=>{if(e.target===roster)return;if(e.key==='ArrowRight')select(index+1);if(e.key==='ArrowLeft')select(index-1)};
stage.onpointerdown=e=>{stage.setPointerCapture(e.pointerId);drag=[e.clientX,e.clientY,x,y]};
stage.onpointermove=e=>{if(!drag)return;x=drag[2]-(e.clientX-drag[0])/scale;y=drag[3]-(e.clientY-drag[1])/scale;paint()};
stage.onlostpointercapture=()=>drag=null;
stage.addEventListener('wheel',e=>{
 e.preventDefault();const box=stage.getBoundingClientRect(),old=scale;
 scale=Math.max(Math.min(box.width/3840,box.height/2160),Math.min(5,scale*Math.exp(-e.deltaY*.0013)));
 x+=(e.clientX-box.x-box.width/2)*(1/old-1/scale);y+=(e.clientY-box.y-box.height/2)*(1/old-1/scale);
 options.forEach(b=>b.setAttribute('aria-pressed',false));paint()
},{passive:false});
window.onresize=()=>view(mode);select(0);
</script></html>`;
new Function(html.split('<script>')[1].split('</script>')[0]);
fs.writeFileSync(path.join(root,'GripReview.html'),html);
console.log('Verified comparison, action and 4K links and viewer syntax for '+records.length+' fighters');
