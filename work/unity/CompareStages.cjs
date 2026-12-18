// Run the Unity stage study on each revision first. Preserve the original
// stills in a separate folder. Everything in the viewer works offline.
const fs=require('fs'), path=require('path'), sharp=require('sharp')
const logs='Unity/Logs', old=process.argv[2], roster=require('../../Unity/Assets/Resources/Roster.json').fighters
const stages=['Valley of Ash','Jade Gate','Raven Fjord','Red Amphitheatre']
const ids=[0,6,1,18,3,4,19,5,2,13,9,7,10,11,12,8,17,16,15,14]
async function sheet(){
  const layers=[],w=880,h=495,margin=32
  const add=(input,left,top)=>layers.push({input,left,top})
  const label=(text,x,y,size,color='#efc582')=>{
    const svg='<svg xmlns="http://www.w3.org/2000/svg" width="880" height="62"><text x="0" y="'+size+'" fill="'+color+'" font-family="Arial" font-weight="bold" font-size="'+size+'" letter-spacing="2">'+text+'</text></svg>'
    add(Buffer.from(svg),x,y)
  }
  label('BLOODLINES OF WAR',margin,20,35,'#fff5df')
  label('UNITY   /   GAMEPLAY CAPTURES',margin+w+16,30,20)
  label('BEFORE    /    02C7F13',margin,85,18)
  label('UPDATED BUILD',margin+w+16,85,18)
  for(let i=0;i<4;i++){
    const y=132+i*(h+68)
    for(let k=0;k<2;k++){
      const p=path.join(k?logs:old,'Stage-'+i+'-0.jpg')
      add(await sharp(p).resize(w,h).png().toBuffer(),margin+k*(w+16),y)
    }
    label(stages[i].toUpperCase(),margin,y+h+11,18)
    label(roster[ids[2*i]].title+'   /   '+roster[ids[2*i+1]].title,margin+w+16,y+h+11,18,'#d1c9bc')
  }
  await sharp({create:{width:2*(w+margin)+16,height:132+4*(h+68),channels:3,background:'#101217'}})
    .composite(layers).jpeg({quality:96,chromaSubsampling:'4:4:4'}).toFile(path.join(logs,'Bloodlines-Arenas.jpg'))
}
async function compare(){
  await sheet()
  const shots=[], names=[]
  for(let i=0;i<10;i++){
    names.push(roster[ids[i*2]].title+' / '+roster[ids[i*2+1]].title)
    for(let j=0;j<3;j++){
      const pair=[]
      for(let dir of [old,logs]){
        const p=path.join(dir,'Stage-'+i+'-'+j+'.jpg')
        const b=await sharp(p).webp({quality:90}).toBuffer()
        pair.push('data:image/webp;base64,'+b.toString('base64'))
      }
      if(pair[0]===pair[1])throw Error('Identical captures '+i+' '+j)
      shots.push(pair)
    }
  }
  const html=(`<!doctype html><html lang=en><meta charset=utf-8><meta name=viewport content="width=device-width,initial-scale=1">
<title>Bloodlines of War | The fighting arenas</title>
<style>
*{box-sizing:border-box}body{margin:auto;max-width:1480px;padding:2.3vw;background:#0c0d10;color:#f7efdf;font:15px/1.4 system-ui}header,nav,footer,.legend{display:flex;justify-content:space-between;align-items:center;gap:10px;flex-wrap:wrap}
h1{font:clamp(26px,3.4vw,52px)/1.1 Georgia;margin:6px 0 16px}small,b{font:600 12px system-ui;letter-spacing:2px;color:#e6bd7c;text-transform:uppercase}button,select{padding:12px 15px;border-radius:4px;color:inherit;background:#1c1c20;border:1px solid #47403a;font:600 13px system-ui;max-width:100%;cursor:pointer}button[aria-pressed=true]{background:#dfbb83;color:#16110d}button:hover,select:hover{border-color:#edc685}
figure{margin:14px 0;position:relative;aspect-ratio:16/9;overflow:hidden;background:black}img{display:block;width:100%;position:absolute}#split{position:absolute;top:0;bottom:0;width:2px;background:#ffdb9c;box-shadow:0 0 7px black}input{width:100%;accent-color:#eac180;cursor:ew-resize}p{color:#bbb4aa;font-size:14px}footer{margin-top:12px}#arena{color:#d7c3a2;font:italic 23px Georgia}nav div{display:flex;gap:4px}
</style>
<header><div><small>Bloodlines of War &nbsp; / &nbsp; Unity</small><h1>Twenty warriors, four arenas</h1></div><span id=arena></span></header>
<nav><select id=pair aria-label="Matchup"></select><div id=poses><button>Ready</button><button>Strike</button><button>Guard</button></div></nav>
<figure><img id=before alt="Previous build"><img id=after alt="Updated build"><div id=split></div></figure>
<div class=legend><b>Previous</b><span id=readout></span><b>Updated</b></div>
<input type=range id=slider min=0 max=100 value=50 aria-label="Amount of the previous view shown">
<footer><div><button id=prev>Previous build</button> <button id=both>Split</button> <button id=next>Updated build</button></div><p>Move the slider to compare the same input frame. The camera framing also changed.</p></footer>
<script>
const shots=${JSON.stringify(shots)}, names=${JSON.stringify(names)}, arenas=${JSON.stringify(stages)}
const el=id=>document.getElementById(id), menu=el('pair'), slider=el('slider'), tabs=Array.from(el('poses').children)
let pose=0
names.forEach((n,i)=>menu.add(new Option(String(i+1).padStart(2,'0')+'   '+n,i)))
function show(){
 const i=Number(menu.value), pair=shots[i*3+pose]
 el('arena').textContent=arenas[i%4]
 el('before').src=pair[0]; el('after').src=pair[1]
 tabs.forEach((a,k)=>a.setAttribute('aria-pressed',k===pose))
}
function move(v){
 slider.value=v
 el('after').style.clipPath='inset(0 0 0 '+v+'%)'
 el('split').style.left=v+'%'
 el('split').hidden=v==0||v==100
 el('readout').textContent=v==0?'Updated build':v==100?'Previous build':'Split view'
}
tabs.forEach((a,k)=>a.onclick=()=>{pose=k;show()})
menu.onchange=show;slider.oninput=()=>move(slider.value)
el('prev').onclick=()=>move(100);el('next').onclick=()=>move(0);el('both').onclick=()=>move(50)
show(); move(50)
</script></html>`)
  const elements={}
  const el=id=>elements[id]??={value:'0',style:{},add(){},children:[]}
  el('poses').children=Array.from({length:3},()=>({setAttribute(){}}))
  require('vm').runInNewContext(html.split('<script>')[1].split('</script>')[0],
    {document:{getElementById:el},Option:function(){}})
  const assert=require('node:assert/strict')
  for(let i=0;i<10;i++){
    el('pair').value=String(i)
    el('pair').onchange()
    for(let j=0;j<3;j++){
      el('poses').children[j].onclick()
      assert.ok(el('before').src===shots[i*3+j][0]&&el('after').src===shots[i*3+j][1])
    }
  }
  el('next').onclick();assert.equal(el('slider').value,0)
  el('prev').onclick();assert.equal(el('slider').value,100)
  el('both').onclick();assert.equal(el('slider').value,50)
  fs.writeFileSync(path.join(logs,'Bloodlines-Comparison.html'),html)
  console.log('Verified 30 before/after pairs and build controls.')
}
compare().catch(e=>{console.error(e);process.exitCode=1})
