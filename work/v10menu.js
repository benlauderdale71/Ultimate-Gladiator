let targets=[],pointer={x:-1,y:-1}
function area(x,y,w,h,k){
 targets.push({x,y,w,h,k})
 return inside(pointer,targets[targets.length-1])
}
function inside(p,a){return p.x>=a.x&&p.y>=a.y&&p.x<a.x+a.w&&p.y<a.y+a.h}
function cursor(e){
 const r=stage.getBoundingClientRect()
 pointer={x:(e.clientX-r.left)*1280/r.width,y:(e.clientY-r.top)*720/r.height}
 return targets.find(a=>inside(pointer,a))
}
stage.addEventListener('pointermove',e=>{stage.style.cursor=cursor(e)?'pointer':'default'})
stage.addEventListener('pointerleave',()=>{pointer={x:-1,y:-1}})
stage.addEventListener('pointerdown',e=>{
 stage.focus()
 const a=cursor(e)
 if(!a)return
 if(a.k.startsWith('place')){arenaIndex=Number(a.k.slice(-1));return}
 if(a.k.startsWith('demo')&&modelView){demoAttack(a.k.slice(-1));return}
 if(['g','v','b','l','k','z','u','c','n','x','j','h'].includes(a.k)||a.k==='r'&&modelView||a.k.startsWith('zoom')){handleView(a.k);return}
 if(mode==='select'&&/^\d+$/.test(a.k)&&(e.button===2||e.shiftKey)){
  if(+a.k-1!==pick)rival=+a.k-1
  return
 }
 const input={key:a.k,preventDefault(){}}
 onkeydown(input);onkeyup(input)
})
stage.addEventListener('contextmenu',e=>e.preventDefault())
function face(i,x,y,w,h,top=0,flip=false){
 const img=art[21+Math.floor(i/4)]
 const zone=img.naturalWidth/4
 const sw=zone*.975,sh=Math.min(img.naturalHeight,sw*h/w)
 const sy=clamp(top*img.naturalHeight/810,0,img.naturalHeight-sh)
 c.save();c.translate(x+(flip?w:0),y);if(flip)c.scale(-1,1)
 c.drawImage(img,zone*(i%4)+zone*.0125,sy,sw,sh,0,0,w,h);c.restore()
}
function rule(x,y,w,accent=gold){
 const m=x+w/2
 line(x,y,m-11,y,gradient(x,y,m,y,accent+'00',accent))
 line(m+11,y,x+w,y,gradient(m,y,x+w,y,accent,accent+'00'))
 diamond(m,y,7,accent)
}
// The same edge and highlight order is used on both metal trims.
function bronze9(y,h,ice=false){
 return gradient(0,y,0,y+h,...(ice?['#d9fdff','#72c1d1','#325360','#a4e9ed','#496b77']:['#fff2c6','#be9359','#765430','#eac086','#6c4623']))
}
function armoryButton9(x,y,w,key,label,hot=false){
 const hover=area(x,y,w,34,key),active=hover||hot
 const frame=active?bronze9(y,34):gradient(0,y,0,y+34,'#959183','#444850','#656060')
 const fill=gradient(0,y,0,y+34,hover?'#604a30':hot?'#32291f':'#242930','#080d15f8')
 metal9(x,y,w,34,fill,frame,6,active?1.3:.9)
 cap(key==='arrowleft'?'←':key==='arrowright'?'→':key.toUpperCase(),x+18,y+17,22,active,gold,21)
 word(label,x+38,y+16.7,14,active?gold:white,'left',670,.5,false,w-49)
 if(hot)diamond(x+w-10,y+17,4.4,gold)
}
function menuLink9(x,y,w,key,label,enabled=false){
 const over=area(x,y,w,32,key)
 const reverse=x>640
 c.save()
 c.translate(x+(reverse?w:0),y);if(reverse)c.scale(-1,1)
 rect(-32,-3,w+43,40,gradient(-32,0,w+11,0,'#04070bc9','#070d1397','#05070a00'))
 line(0,32,w,32,gradient(0,0,w,0,over?gold:'#f1d2a65e','#f1d2a600'))
 c.restore()
 const a=reverse?x+w:x
 cap(key.toUpperCase(),a+(reverse?-13:13),y+15,24,over,enabled?gold:white,22)
 word(label,a+(reverse?-39:39),y+15,14.2,enabled||over?gold:white,reverse?'right':'left',670,1,false,w-39)
}
function button(x,y,w,k,label,main=false){
 const hover=area(x,y,w,51,k.toLowerCase()),m=x+w/2
 if(main){
  glow(m,y+26,w*.72,61,hover?'#ffa92f6c':'#f7b35938')
  metal9(x-3,y-3,w+6,57,'#23180f',bronze9(y,51),12,1.4)
  metal9(x,y,w,51,gradient(0,y,0,y+51,hover?'#fffef0':'#ffe7ad','#e9b96a','#bc803a'),white,10,.8)
  metal9(x+4,y+4,w-8,43,null,'#805222',8,1)
  for(const s of [-1,1]){
   const a=m+s*(w/2-17)
   diamond(a,y+26,5,ink);diamond(a,y+26,2,white)
  }
  const sweep=(t%245)/245
  c.save();facet9(x,y,w,51,10);c.clip()
  const flash=x-86+(w+172)*sweep
  rect(x,y,w,51,gradient(flash-58,y,flash+38,y+51,'#ffffff00','#fff9cd67','#ffffff00'))
  c.restore()
 }else{
  const clear='#e1bc7600',stroke=gradient(x,0,x+w,0,clear,hover?gold:'#e1bc76ad',clear)
  rect(x,y,w,51,gradient(x,0,x+w,0,'#090d1400',hover?'#473724':'#1e2022','#090d1400'))
  for(const v of [y,y+51])line(x,v,x+w,v,stroke,1.2)
 }
 const a=main?x+73:x+(k==='T'?59:37)
 cap(k,a,y+25.5,main?65:26,hover&&!main,gold,25)
 word(label,a+(main?46:26),y+26,main?20:16,main?'#271708':hover?gold:white,'left',730,1.1,true,main?w-144:w-71)
}
// Leave the outer portrait edge open and fade the inner edge into the roster.
function feature(i,cpu){
 const col=cpu?aqua:gold,x=cpu?914:0,w=366,m=cpu?1116:164,kit=styles[i]
 layer(cpu?'rightPic':'leftPic',i,x,0,w,548,()=>{
  c.save()
  rect(x,0,w,548,'#070b11')
  face(i,x,0,w,548,0,cpu)
  c.restore()
  const outer=cpu?1280:0,inner=cpu?914:366
  rect(x,0,w,548,gradient(outer,0,inner,0,'#01051019','#02040c00','#06090d00','#06090d00','#06090d00','#06090d00','#06090dff'))
  rect(x,0,w,100,gradient(0,0,0,100,'#03080ef2','#020407a5','#02040700'))
  rect(x,288,w,260,gradient(0,288,0,529,'#06080b00','#070a0dbb','#06090def','#06090d','#06090d'))
  const edge=cpu?x:x+w-46
  rect(edge,0,46,548,gradient(cpu?x+46:x+w-46,0,cpu?x:x+w,0,'#06090d00','#06090d'))
  glow(m,430,179,100,col+'12')
  const a=cpu?1251:29
  word(cpu?'RIVAL':'PLAYER  1',m,365,12.4,col,'center',700,2.65)
  for(const s of [-1,1]){
   const left=m+s*59,right=m+s*133
   line(left,365,right,365,gradient(left,0,right,0,col,col+'00'))
   diamond(left,365,4,col)
  }
  c.save();c.shadowColor='#000';c.shadowBlur=5
  word(kit.title,m,403,33,gradient(0,380,0,422,'#fffef4','#fff1d0','#ccaf83'),'center',720,1.1,true,300)
  c.restore()
  word(kit.style.toUpperCase(),m,439,14.4,col,'center',700,1.63,false,306)
  word(kit.prop,m,472,17.5,white,'center',520,.85,true,285)
 })
 const u=cpu?958:322
 line(u,85,u,501,gradient(0,85,0,501,col+'00',col+'b0',col+'00'))
}
const portraitNames9=['Spartan','Samurai','Navy SEAL','Viking','Mongol','Crusader','Legionary','Zulu','Rajput','Immortal','Jaguar','Maori','Mamluk','Highlander','Ming Guard','Janissary','Musketeer','Nubian','Onna-bugeisha','Agojie']
function thumb(i){
 const x=335+124*(i%5),y=98+103*Math.floor(i/5),w=114,h=94
 const hover=area(x,y,w,h,String(i+1)),me=i===pick,them=i===rival,lit=me||them
 const col=me?gold:them?aqua:hover?white:'#977f61'
 if(lit)glow(x+w/2,y+h/2,107,89,col+'8b')
 layer('thumb'+i,'',x,y,w,h,()=>{
  c.save();facet9(x,y,w,h,8);c.clip()
  face(i,x,y,w,h,[134,119,98,123,123,130,117,118,137,116,117,98,148,101,136,149,128,112,103,92][i])
  rect(x,y+h-39,w,39,gradient(0,y+h-39,0,y+h,'#00000000','#050910d0','#02070cff'))
  word(portraitNames9[i],x+w/2,y+h-12,14.8,white,'center',680,.12,false,w-6)
  c.restore()
 })
 if(lit){
  metal9(x-2,y-2,w+4,h+4,null,col,9,2)
  metal9(x+1,y+1,w-2,h-2,null,bronze9(y,h,them),7,1.2)
  const bx=me?x+14:x+w-14
  metal9(bx-16,y-3,32,20,col,'#05080c',4)
  word(me?'P1':'CPU',bx,y+7.5,12,ink,'center',850,.6)
  const u=me?x+w-13:x+13
  glow(u,y+1,19,4,'#ffffffbf')
 }else metal9(x,y,w,h,hover?'#fff3d30f':'#0106131c',hover?white:bronze9(y,h),8,hover?1.5:.85)
}
