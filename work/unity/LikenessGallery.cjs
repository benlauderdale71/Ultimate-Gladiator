// Run CheckLive.ps1 --guide, then supply paths to the saved face: and proof:
// Unity review folders and an output .html file. Uses the in-game roster order.
const fs=require("fs"),path=require("path"),sharp=require("sharp");
const [baseline,review,destination]=process.argv.slice(2);
const data=JSON.parse(fs.readFileSync("Unity/Logs/MoveGuide.json","utf8").replace(/^\uFEFF/,""));
const court=fs.readFileSync("Unity/Assets/Resources/CourtPortraits.bytes");
if(!baseline||!review||!destination||baseline===review||data.length!==114)throw Error("Missing comparison data");
async function encode(img,width,q=86){
    const result=await img.resize({width,withoutEnlargement:true}).webp({quality:q,effort:4}).toBuffer();
    return "data:image/webp;base64,"+result.toString("base64");
}
async function fighter(f,i){
    if(f.number!==i+1||f.moves.length!==56||new Set(f.moves.map(m=>m.input)).size!==56||
       f.combinations.length!==3||f.combinations.some(r=>r.slots.length!==3||r.slots.some(n=>!f.moves[n])))
        throw Error("Incomplete commands for "+f.title);
    const stem=String(f.number).padStart(3,"0");
    const capture=(folder,suffix)=>sharp(path.join(folder,stem+"-"+suffix+".jpg"));
    f.photos=await Promise.all([
        encode(sharp(court).extract({left:i%19*352,top:Math.floor(i/19)*352,width:352,height:352}),352,91),
        encode(capture(baseline,"00"),760,88),encode(capture(review,"00"),760,91),encode(capture(review,"Full"),630,88)]);
}
async function build(){
    for(let n=0;n<data.length;n+=4)
        await Promise.all(data.slice(n,n+4).map((f,j)=>fighter(f,n+j)));
    fs.writeFileSync(destination,page.replace("/*FIGHTERS*/",()=>JSON.stringify(data).replaceAll("<","\\u003c")),{flag:"wx"});
    console.log(path.resolve(destination),fs.statSync(destination).size,"bytes",data.length,"fighters");
}
const page=`<!doctype html>
<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Gladiators &middot; Fighter study and move book</title><style>
*{box-sizing:border-box}body{margin:0;background:#121416;color:#ece7db;font:15px/1.5 system-ui,sans-serif}
main{width:min(1370px,94%);margin:auto;padding:24px 0 60px}
header,nav,.toolbar,.line,.row{display:flex;align-items:center;gap:12px;flex-wrap:wrap}
header,.line{justify-content:space-between}
header{border-bottom:1px solid #6c5637;padding-bottom:17px}
.brand{letter-spacing:.16em;font:23px Georgia;letter-spacing:.15em;color:#ebcd98}
small,figcaption,th,label,.over{color:#dcb278;letter-spacing:.125em;font-size:11px;font-weight:650;text-transform:uppercase}
h1,h2{font:normal clamp(24px,3vw,42px)/1.15 Georgia;letter-spacing:.025em;margin:6px 0}
h2{font-size:26px;margin-top:24px}p{margin:5px 0;color:#c5c1b9}
select,button,input{padding:10px 13px;background:#202325;border:1px solid #5d5346;color:#f3ead8;border-radius:4px;font:14px system-ui;min-height:42px}
button,select,summary{cursor:pointer}button:hover,button[aria-pressed=true]{border-color:#d19754;background:#392820}
:focus-visible{outline:2px solid #97d9ef;outline-offset:2px}
#pick{max-width:78vw}#info{margin:17px 0 14px}.muted{color:#adc2c9}
#cards{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:12px}
figure{margin:0;min-width:0;position:relative}figcaption{padding:8px 0;display:flex;justify-content:space-between;align-items:center}
.photo{display:block;width:100%;padding:0;overflow:hidden;border-radius:1px;cursor:zoom-in;background:#282c33}
img{display:block;width:100%;aspect-ratio:760/980;object-fit:contain}.reference{object-fit:cover;object-position:54% center}
#routes{display:grid;grid-template-columns:repeat(3,1fr);gap:12px;margin:14px 0}
article{border:1px solid #494337;border-top:2px solid #b48d4e;background:#1c1f20;padding:14px 16px}
article strong{display:block;font:22px Georgia;margin:12px 0 8px}article p{font-size:14px}
kbd{font:600 14px system-ui;padding:3px 7px;min-width:30px;text-align:center;color:#f7e4c2;display:inline-block;background:#352d25;border:1px solid #776142;border-bottom-width:2px;border-radius:4px}
.keys{white-space:nowrap;letter-spacing:0;word-spacing:3px;color:#cb9a65}article .line{gap:8px}
.how{font-size:14px;background:#222427;border-left:2px solid #9b7447;padding:12px 17px}
.toolbar{margin:14px 0}.scroll{overflow:auto;max-height:550px}th{position:sticky;top:0;background:#352c22}
table{border-collapse:collapse;width:100%;white-space:nowrap}td,th{text-align:left;padding:10px 12px;border-bottom:1px solid #343536;font-variant-numeric:tabular-nums}td:nth-child(n+6),th:nth-child(n+6){text-align:right}
tbody tr:nth-child(even){background:#191b1d}tr:hover{background:#2b302f}
dialog{width:min(900px,96vw);max-height:96dvh;padding:15px;background:#171a1d;color:#edd3a8;border:1px solid #8d6d42}dialog::backdrop{background:#050608de}dialog img{width:100%;height:75dvh;margin:9px auto;object-fit:contain}
footer{margin-top:28px;padding-top:16px;border-top:1px solid #504339;font-size:13px}
@media(max-width:850px){#cards{grid-template-columns:repeat(2,1fr)}#routes{grid-template-columns:1fr}nav{gap:6px}#pick{max-width:63vw;flex:1}#query{width:100%}.brand{font-size:19px}#info{margin:10px 0}#cards{gap:5px 10px}}
#compare{color:#ffdfa4;border-color:#997049}
#study{width:min(690px,96vw)}
#split{position:relative;width:min(100%,54vh);margin:14px auto 0;aspect-ratio:760/980;--at:48%;overflow:hidden}
#split img{position:absolute;inset:0;height:100%;width:100%;margin:0;object-fit:cover}
#split #old{clip-path:inset(0 calc(100% - var(--at)) 0 0)}
#split i{position:absolute;top:0;bottom:0;left:var(--at);background:#ffd49e;width:2px}
#slide{display:block;width:min(100%,54vh);margin:9px auto;height:28px;accent-color:#db9d54;cursor:ew-resize}
</style></head>
<body><main><header><div><div class="brand">GLADIATORS</div><small>Bloodlines of War &nbsp; / &nbsp; Fighter study</small></div>
<nav aria-label="Fighter"><button id="back" aria-label="Previous fighter">&#8592;</button><select id="pick" aria-label="Choose fighter"></select><button id="next" aria-label="Next fighter">&#8594;</button><button id="sumo">Sumo</button></nav></header>
<div class="line" id="info"><div aria-live="polite"><small id="where"></small><h1 id="who"></h1><p id="style"></p></div>
<button id="compare">Compare faces &nbsp; &#8596;</button></div>
<section id="cards" aria-label="Model comparison"></section>
<h2>Three-hit combinations</h2><p>Tap the three keys in sequence. Both opening attacks must connect. A block or dodge breaks the chain.</p>
<section id="routes"></section>
<div class="how">Press <b>L</b> on the roster or <b>F1</b> in the Armory, practice or a match. Press <b>Tab</b> for combos and use the up and down arrows to choose one. <b>Enter</b> previews it in the Armory or tries it in practice.</div>
<h2>Individual techniques</h2>
<p>A and S use the upper body. D and F use the lower body. Tap the arrows in order, then attack. For two attack buttons, tap them in quick succession. Timing is shown in game ticks at 60 per second.</p>
<div class="toolbar"><input id="query" type="search" aria-label="Search moves" placeholder="Find a technique or target">
<select id="group" aria-label="Type"><option>All moves</option><option>Basic attacks</option><option>Upper body</option><option>Lower body</option><option>Defensive options</option><option>Ranged</option><option>Finishers</option></select>
<button id="flip" aria-pressed="false"></button><span class="muted" id="count" aria-live="polite"></span></div>
<div class="scroll"><table><thead><tr><th>Input</th><th>Technique</th><th>Target</th><th>Impact</th><th>Defense</th><th>Base damage</th><th>Contact</th><th>Recovery</th></tr></thead><tbody id="moves"></tbody></table></div>
<footer><p>The first image comes from the selector. The next two show Unity close-ups of the previous and updated models. For a few fighters the close-up uses another angle or hides a raised shield or club to reveal the face. The final view shows the updated fighter in guard. Lighting in a match varies with the arena.</p>
<p>All 114 fighters &middot; 6,384 move entries &middot; 342 combinations built from those moves. Damage in combat depends on contact, defense and equipment.</p></footer>
</main><dialog id="zoom"><div class="line"><b id="caption"></b><button id="close">Close</button></div><img id="large" alt=""><div class="line"><button id="prevPhoto">&#8592; Previous view</button><button id="nextPhoto">Next view &#8594;</button></div></dialog>
<dialog id="study"><div class="line"><b id="studyTitle"></b><button id="done">Close</button></div>
<div id="split"><img id="updated" alt="Updated model"><img id="old" alt="Previous model"><i></i></div>
<input id="slide" aria-label="Move the dividing line between the previous and updated faces" type="range" min="0" max="100" value="48">
<div class="line"><small>Before</small><span>Drag to compare</span><small>Updated</small></div></dialog>
<script>
const data=/*FIGHTERS*/;
const $=id=>document.getElementById(id), names=["Selector","Before","Updated","Full body"];
let index=50, photo=0, flipped=false;
const pick=$("pick"),zoom=$("zoom");
function el(tag,txt,cls){const e=document.createElement(tag);if(txt!==undefined)e.textContent=txt;if(cls)e.className=cls;return e;}
function keys(str){
 const wrap=el("span",undefined,"keys");
 for(const part of str.split(/([+>])/)){
  const key=part.trim();
  if(!key)continue;
  if(key==="+"||key===">"){wrap.append(" \u203a ");continue}
  const glyph={Down:"\u2193",In:flipped?"\u2190":"\u2192",Out:flipped?"\u2192":"\u2190"}[key]||key;
  wrap.append(el("kbd",glyph));
 }
 return wrap;
}
function enlarge(n){
 photo=(n+4)%4;const f=data[index];$("caption").textContent=f.title+" / "+names[photo];
 $("large").src=f.photos[photo];$("large").alt=$("caption").textContent;
 if(!zoom.open)zoom.showModal();
}
$("slide").oninput=()=>$("split").setAttribute("style","--at:"+$("slide").value+"%");
$("compare").onclick=()=>{
 const f=data[index];$("studyTitle").textContent=f.title;
 $("old").src=f.photos[1];$("updated").src=f.photos[2];$("slide").value=48;
 $("slide").oninput();$("study").showModal();
};
$("done").onclick=()=>$("study").close();
function render(){
 const f=data[index];pick.value=index;
 $("where").textContent=f.origin+"   /   "+(index+1)+" of "+data.length;
 $("who").textContent=f.title;$("style").textContent=[f.style,f.equipment,f.distance].join("   \u00b7   ");
 $("cards").replaceChildren();$("routes").replaceChildren();
 f.photos.forEach((src,n)=>{
  const fig=el("figure"),button=el("button",undefined,"photo"),img=el("img");
  img.src=src;img.alt=f.title+" "+names[n];if(!n)img.className="reference";
  button.onclick=()=>enlarge(n);button.append(img);fig.append(el("figcaption",names[n]),button);$("cards").append(fig);
 });
 for(const c of f.combinations){
  const box=el("article"),head=el("div",undefined,"line"),attacks=c.slots.map(i=>f.moves[i].name);
  head.append(keys(c.input),el("small",c.intent));box.append(head,el("strong",attacks[2]),el("p",attacks.join(" \u2192 ")));$("routes").append(box);
 }
 $("query").value="";$("group").selectedIndex=0;drawMoves();
}
function drawMoves(){
 const f=data[index],s=$("query").value.toLowerCase().trim(),group=$("group").selectedIndex;
 $("flip").textContent=flipped?"\u2190 Facing left":"Facing right \u2192";
 $("flip").setAttribute("aria-pressed",String(flipped));
 const rows=$("moves");rows.replaceChildren();
 f.moves.forEach((m,i)=>{
  if(![true,i<4,!m.lower,m.lower,m.defense!=="None",m.ranged,m.finish][group])return;
  if(![m.input,m.name,m.kind,m.target,m.defense].join(" ").toLowerCase().includes(s))return;
  const tr=rows.insertRow();tr.insertCell().append(keys(m.input));
  for(const v of [m.name,m.target,m.kind,m.defense==="None"?"\u2014":m.defense,m.damage,m.hit,m.recovery])tr.insertCell().textContent=v;
 });
 $("count").textContent=rows.rows.length+" of "+f.moves.length+" techniques";
 rows.parentElement.parentElement.scrollTop=0;
}
data.forEach((f,i)=>pick.add(new Option(f.title,String(i))));
function go(n){index=(n+data.length)%data.length;render()}
pick.onchange=()=>go(Number(pick.value));$("back").onclick=()=>go(index-1);$("next").onclick=()=>go(index+1);$("sumo").onclick=()=>go(50);
$("query").oninput=$("group").onchange=drawMoves;$("flip").onclick=()=>{flipped=!flipped;drawMoves()};
$("prevPhoto").onclick=()=>enlarge(photo-1);$("nextPhoto").onclick=()=>enlarge(photo+1);$("close").onclick=()=>zoom.close();
document.onkeydown=e=>{if(!zoom.open)return;if(e.key==="ArrowRight")enlarge(photo+1);if(e.key==="ArrowLeft")enlarge(photo-1)};
render();
</script></body></html>`;
build().catch(error=>{console.error(error);process.exitCode=1});
