'use strict'
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict')
const root=path.resolve(__dirname,'../../Unity')
const {chapters:pages,sources}=JSON.parse(fs.readFileSync(path.join(root,'Assets/Resources/SpartanProfile.json'),'utf8'))
const safe=t=>t.replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;')
const number=i=>String(i).padStart(2,'0')
const links=new Set()
function picture(shot){
 const img=fs.readFileSync(path.join(root,'Logs/Spartan',shot+'.jpg'))
 assert(img.length>20000&&img.readUInt16BE(0)===0xffd8)
 return 'data:image/jpeg;base64,'+img.toString('base64')
}
const gallery={
  2:['Front','The game fighter in guard. Notice the left shoulder behind the broad shield and the room the spear needs on the right.'],
  7:['Portrait','The game helmet uses a Corinthian silhouette. Bronze cheeks shelter the face while reducing the view to either side.'],
  9:['ShieldGrip','Inside the game shield. The left hand controls the grip while the forearm supports the shield.'],
  10:['Grip','The spear rests across the hand. The game uses a shortened shaft to fit the arena.'],
  12:['Footwork','One reconstructed stance. A painted scene cannot tell us the exact angle of a living fighter’s toes.'],
  14:['FullReach','The game shows the moment of extension in isolation. In a phalanx, the next man would limit the room to recover.'],
  19:['Equipped','The Spartan as he appears in the Armory. All pictures in this profile are Unity renders of the game model.']
}
const contents=pages.map((p,i)=>`<a href="#c${i+1}"><b>${number(i+1)}</b>${safe(p.title)}</a>`).join('')
const essay=pages.map(({title,body,section,notes,refs},j)=>{
 const i=j+1
 assert(title&&body.length>300&&notes&&(refs.length||i===19))
 const cites=refs.map(n=>{assert(sources[n-1]);links.add(n);return `<a class="ref" href="#s${n}" aria-label="Source ${n}">[${n}]</a>`}).join(' ')
 const img=gallery[i]
 return `<section id="c${i}"><header><span>${number(i)} &nbsp; / &nbsp; ${safe(section)}</span><h2>${safe(title)}</h2></header>
 ${img?`<figure><img loading="lazy" alt="${safe(img[1])}" src="${picture(img[0])}"><figcaption>${safe(img[1])}</figcaption></figure>`:''}
 ${body.split('\n\n').map(t=>'<p>'+safe(t)+'</p>').join('')}
 <footer>${safe(notes)} &nbsp; ${cites}</footer></section>`
}).join('')
assert.equal(links.size,sources.length)
const bib=sources.map(({title,url},j)=>{
 assert(new URL(url).protocol==='https:')
 return `<li id="s${j+1}"><a href="${safe(url)}" rel="noopener" target="_blank">${safe(title)}</a> <small>${new URL(url).hostname.replace(/^www\./,'')}</small></li>`
}).join('')
const html=`<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>The Spartan | Gladiators • Bloodlines of War</title>
<style>
*{box-sizing:border-box}body{margin:0;background:#191818;color:#f4ebdc;font:20px/1.66 Georgia,serif}
a{color:inherit;text-decoration-color:#bd8c5a;text-underline-offset:4px}a:hover,a:focus-visible,nav a.active{color:#ffce87}
.cover{background:#140f10;display:grid;grid-template-columns:42% 58%;align-items:center;max-width:1550px;margin:auto;border-bottom:2px solid #a67c50}
.cover>div{padding:3.5vw 0 3.5vw 5vw;z-index:1;margin-right:-4vw}.cover img{width:100%;height:100%;object-fit:cover;mask-image:linear-gradient(90deg,transparent,#000 21%)}
span,h4{font:bold 12px/1.6 Arial,sans-serif;text-transform:uppercase;color:#e6b679;letter-spacing:.17em}
h1,h2,h3{font-weight:normal;line-height:1.02;letter-spacing:-.035em;margin:.28em 0 .42em}h1{font-size:clamp(52px,6.4vw,109px)}
.cover p{max-width:30em;line-height:1.45;font-size:clamp(18px,1.65vw,26px);color:#dfd0b8}.cover a{font:600 15px Arial,sans-serif;color:#efc68b}
main{display:grid;grid-template-columns:285px minmax(0,745px);max-width:1160px;gap:6%;padding:0 2%;margin:0 auto}
nav{position:sticky;top:0;max-height:100vh;overflow:auto;align-self:start;padding:36px 0}
nav a{display:block;text-decoration:none;font:15px/1.35 Arial,sans-serif;padding:6px 0;color:#d9ccb9}nav b{display:inline-block;width:32px;color:#bf9565;font:12px Arial}
section{padding:56px 0 45px;border-bottom:1px solid #584239}section:target span{color:#ffe4a2}section:target header{border-left:3px solid #bd7d49;padding-left:18px}
h2{font-size:clamp(36px,4vw,56px)}figure{margin:1.4em 0}figure img{width:100%;display:block;aspect-ratio:16/9}
figcaption,footer,small{font:15px/1.54 Arial,sans-serif;color:#cdbda9}figcaption{padding:.75em 0}
footer{border-left:2px solid #a5623b;padding:4px 16px;margin-top:28px}.ref{color:#efc28d;white-space:nowrap}
li{margin-bottom:1.15em;font-size:18px}li:target{background:#573225}small{display:block;margin-top:3px}
@media(max-width:850px){.cover{display:flex;flex-direction:column-reverse;align-items:stretch}.cover>div{padding:5vw;margin:0}.cover img{mask-image:none;height:auto;max-height:47vh}main{display:block;padding:0 6vw}nav{position:static;max-height:none;border-bottom:1px solid #684734}nav div{columns:2}nav a{break-inside:avoid}body{font-size:18px}}
@media(max-width:490px){nav div{columns:1}}
@media print{body{background:white;color:#222;font:11pt/1.36 Georgia}main,.cover{display:block}.cover{background:white}.cover p,span,footer,figcaption,small{color:#333}nav,.cover a{display:none}section{break-before:page;padding:0}figure,img,.cover img{max-width:14cm;height:auto;mask-image:none}h2{font-size:24pt}li{font-size:10pt;break-inside:avoid}li a:after{content:"  " attr(href);font:8pt Arial;overflow-wrap:anywhere}}
</style>
<div id="start" class="cover"><div><span>Gladiators &nbsp; / &nbsp; Bloodlines of War</span><h1>The Spartan</h1><span>Laconia &nbsp; • &nbsp; 480–371 BCE</span>
<p>Every step toward the shield on his right leaves a little less protection for the man on his left.</p><a href="#c1">Read the profile ↓</a> &nbsp; <a href="#sources">Sources</a></div><img alt="Spartan hoplite in the game" src="${picture('Face')}"></div>
<main><nav aria-label="Chapters"><h4>Warrior profile &nbsp; / &nbsp; 01</h4><div>${contents}<a href="#sources"><b>+</b>Sources and evidence</a></div></nav>
<article>${essay}<section id="sources"><span>Reading the evidence</span><h2>Sources and evidence</h2>
<p>Herodotus writes about wars fought before his account took shape. Thucydides describes the war of his own generation. Xenophon knew Sparta well and admired much about it. Aristotle tests its institutions against their costs. Plutarch preserves stories from a far later vantage point.</p><p>Objects show what a maker could build. Images suggest possible postures. Neither records what every man did. The game illustrations show our interpretation. Bracketed numbers under each chapter lead here. External texts require an internet connection.</p>
<ol>${bib}</ol><a href="#start">Back to the beginning ↑</a></section></article></main>
<script>if('IntersectionObserver' in window){const obs=new IntersectionObserver(entries=>{for(const e of entries)if(e.isIntersecting)document.querySelectorAll('nav a').forEach(a=>a.classList.toggle('active',a.hash==='#'+e.target.id))},{rootMargin:'-15% 0px -70%'});document.querySelectorAll('section').forEach(s=>obs.observe(s))}</script></html>`
fs.writeFileSync(path.join(root,'Spartan-Profile.html'),html)
console.log(pages.length+' chapters, '+links.size+' linked references and '+(Object.keys(gallery).length+1)+' captured images')
