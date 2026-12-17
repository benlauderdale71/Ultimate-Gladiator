const stage=document.getElementById('stage')
let c=stage.getContext('2d',{alpha:false})
const art=Array.from({length:33},(_,i)=>document.getElementById('art'+i))
const gold='#f6ce85',white='#fff4dd',ink='#0a1018',muted='#c4c9cf',sin=Math.sin,cos=Math.cos,abs=Math.abs,clamp=(x,a,b)=>Math.max(a,Math.min(b,x))
let t=0,pick=3,rival=1,mode='select',keys={},tap={},players=[],wins=[0,0],timer,delay,notice='',pause=false,ai={},fx=[],freeze=0,audio,mute=false,round=1
c.scale(stage.width/1280,stage.height/720)
c.imageSmoothingQuality='low'
const surfaces=new Map()
function layer(name,tag,x,y,w,h,draw){
 const scale=stage.width/1280
 let surface=surfaces.get(name)
 if(!surface||surface.tag!==tag||surface.scale!==scale){
  const target=surface?.target||document.createElement('canvas'),context=c
  target.width=Math.round(w*scale);target.height=Math.round(h*scale)
  c=target.getContext('2d')
  c.save();c.scale(scale,scale);c.translate(-x,-y);c.imageSmoothingQuality='high'
  try{draw()}finally{c.restore();c=context}
  surface={target,tag,scale};surfaces.set(name,surface)
 }
 c.drawImage(surface.target,x,y,w,h)
}
function sound(freq,d=.1){
 if(mute||!audio)return
 const ct=audio.currentTime, hit=freq<215||d>.22, g=audio.createGain(), o=audio.createOscillator()
 o.type=hit?'sine':'triangle'
 o.frequency.setValueAtTime(freq*(hit?1.5:1),ct)
 o.frequency.exponentialRampToValueAtTime(Math.max(36,freq*(hit?.32:.82)),ct+d)
 g.gain.setValueAtTime(.0001,ct);g.gain.exponentialRampToValueAtTime(hit?.19:.042,ct+.006);g.gain.exponentialRampToValueAtTime(.0001,ct+d)
 o.connect(g).connect(audio.destination);o.start();o.stop(ct+d+.008)
 if(hit){
  const buf=audio.createBuffer(1,Math.ceil(audio.sampleRate*d*.62),audio.sampleRate),ar=buf.getChannelData(0),n=audio.createBufferSource(),filter=audio.createBiquadFilter()
  for(let j=0;j<ar.length;j++)ar[j]=(Math.random()*2-1)*(1-j/ar.length)**2
  filter.type='lowpass';filter.frequency.value=d<.1?1250:3200;n.buffer=buf;n.connect(filter).connect(g);n.start()
 }
}
function rect(x,y,w,h,fill){c.fillStyle=fill;c.fillRect(x,y,w,h)}
function border(x,y,w,h,col,l=1){c.strokeStyle=col;c.lineWidth=l;c.strokeRect(x,y,w,h)}
function line(x,y,X,Y,col,l=1){c.beginPath();c.moveTo(x,y);c.lineTo(X,Y);c.strokeStyle=col;c.lineWidth=l;c.stroke()}
function gradient(x,y,X,Y,...stops){
 const g=c.createLinearGradient(x,y,X,Y)
 stops.forEach((s,i)=>g.addColorStop(i/(stops.length-1),s));return g
}
function glow(x,y,w,h,inner,outer='#0000'){
 c.save();c.translate(x,y);c.scale(w,h);const g=c.createRadialGradient(0,0,0,0,0,1);g.addColorStop(0,inner);g.addColorStop(1,outer);rect(-1,-1,2,2,g);c.restore()
}
function word(s,x,y,size,col=white,align='center',weight=650,track=0,serif=false,max=1250){
 c.font=weight+' '+size+'px '+(serif?'Georgia, "Times New Roman",serif':'"Segoe UI",Arial,sans-serif')
 c.letterSpacing=track+'px';c.fillStyle=col;c.textAlign=align;c.textBaseline='middle';c.fillText(s,x,y,max)
}
function diamond(x,y,w,col,fill=true){
 c.save();c.translate(x,y);c.rotate(Math.PI/4);if(fill)rect(-w/2,-w/2,w,w,col);else border(-w/2,-w/2,w,w,col,1.4);c.restore()
}
// Sharpened corners on etched metal and leather. All cuts are in game units.
function facet9(x,y,w,h,cut=4,skew=0){
 const a=Math.min(cut,h*.5,w*.5)
 c.beginPath()
 c.moveTo(x+a+skew,y);c.lineTo(x+w-a+skew,y);c.lineTo(x+w+skew,y+a)
 c.lineTo(x+w-skew,y+h-a);c.lineTo(x+w-a-skew,y+h);c.lineTo(x+a-skew,y+h)
 c.lineTo(x-skew,y+h-a);c.lineTo(x+skew,y+a);c.closePath()
}
function metal9(x,y,w,h,fill,stroke,cut=4,size=1){
 facet9(x,y,w,h,cut)
 if(fill){c.fillStyle=fill;c.fill()}
 if(stroke){c.strokeStyle=stroke;c.lineWidth=size;c.stroke()}
}
function cap(key,x,y,w=29,active=false,col=gold,h=27){
 const u=x-w/2,v=y-h/2
 const edge=active?col:'#817b70'
 const fill=active?gradient(0,v,0,v+h,white,col,col):gradient(0,v,0,v+h,'#35363af3','#151b22f8','#0b1014f3')
 metal9(u,v+1,w,h,ink,null,4)
 metal9(u,v,w,h,fill,active?white:edge,4)
 line(u+4,v+.7,u+w-4,v+.7,active?white:'#faf4df65',.7)
 const arrow=key.includes('←')||key==='↑'||key==='↓'
 word(key,x,y-.25,arrow?20:key.length>2?12.4:15.5,active?ink:white,'center',700,.28,false,w-3)
}
function showKeys(q,x,y,p,sz=27){
 const prefix=p&&(p.showRoute||p.window?p.path:p.atk?.path)||''
 const started=prefix&&q.keys.startsWith(prefix),n=started?prefix.length:0
 if(n===q.keys.length)glow(x+sz,y,95,32,'#ffc06266')
 for(let i=0;i<q.keys.length;i++)cap(q.keys[i].toUpperCase(),x+i*(sz+6),y,sz,i<n,i<n&&n===q.keys.length?gold:aqua,sz)
}
