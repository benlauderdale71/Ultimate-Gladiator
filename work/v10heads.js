// Helmet shells, faces and dress are fitted in millimetres around the cranium.
// The head follows the rig's look direction independently of the shoulders.
function equipHead(H,id,g,P){
 const {T,mesh,ball,form,rod,ring,mat}=H, {sin,cos,PI}=Math
 const metal=c=>mat(c,.69,.35),gold=metal(P.gold),steel=metal(P.steel),iron=metal(P.metal)
 const bronze=metal('#be8140'),bright=metal('#eac481'),dark=metal('#34333a'),ink='#161217',bone='#ffdfaa'
 const skin=P.skin,hair=P.hair,cloth=P.cloth,trim=P.trim,ladies=id>=18
 const sides=[-1,1]
 const m=a=>[a[0]*.001,a[1]*.001,a[2]*.001]
 const oval=(c,x,y,z,w,h=w,d=w,n=10)=>ball(g,c,x*.001,y*.001,z*.001,w*.001,h*.001,d*.001,n)
 const line=(c,a,b,w,v=w,n=7)=>rod(g,c,m(a),m(b),w*.001,v*.001,n)
 const hoop=(c,x,y,z,r,t,s=0)=>{const b=ring(g,c,x*.001,y*.001,z*.001,r*.001,t*.001,16);b.rotation.y=s;return b}
 const loft=(c,rows,n=22)=>form(g,c,rows.map(a=>[a[0],a[1],a[2],a[4]||0,a[3]||0].map(x=>x*.001)),n)
 function weave(c,rows,reverse=false,wrap=false){
  const pts=[],indices=[],uv=[],N=rows[0].length
  for(let j=0;j<rows.length;j++)for(let i=0;i<N;i++){
   pts.push(...m(rows[j][i]));uv.push(i/(N-1),j/(rows.length-1))
   if(j>0&&(i<N-1||wrap)){
    const a=(j-1)*N+i,b=(j-1)*N+(i+1)%N
    if(reverse)indices.push(a,a+N,b,b,a+N,b+N)
    else indices.push(a,b,a+N,b,b+N,a+N)
   }
  }
  const geom=new T.BufferGeometry()
  geom.setAttribute('position',new T.Float32BufferAttribute(pts,3))
  geom.setAttribute('uv',new T.Float32BufferAttribute(uv,2))
  geom.setIndex(indices);geom.computeVertexNormals()
  return mesh(g,geom,c)
 }
 // A swept tapered curve. The carried frame keeps twists out of tight corners.
 function strand(c,path,n=6){
  const rows=[]
  let side
  for(let j=0;j<path.length;j++){
   const [x,y,z,r,b=r]=path[j],a=path[Math.max(0,j-1)],d=path[Math.min(path.length-1,j+1)]
   const v=new T.Vector3(d[0]-a[0],d[1]-a[1],d[2]-a[2]).normalize()
   if(!side||Math.abs(side.dot(v))>.98)side=Math.abs(v.x)<.93?new T.Vector3(1,0,0):new T.Vector3(0,1,0)
   const front=new T.Vector3().crossVectors(v,side).normalize()
   side=new T.Vector3().crossVectors(front,v).normalize()
   rows.push(Array.from({length:n},(_,i)=>{
    const u=cos(i*2*PI/n)*r,w=sin(i*2*PI/n)*b
    return [x+u*side.x+w*front.x,y+u*side.y+w*front.y,z+u*side.z+w*front.z]
   }))
  }
  return weave(c,rows,false,true)
 }
 const rim=(c,y,w,d,h,z=0)=>loft(c,[[y-h/2,w-1,d-1,z],[y-h*.33,w,d,z],[y+h*.33,w,d,z],[y+h/2,w-1,d-1,z]],48)
 // Carved brass and dark inlay are tied to the local radius of the band.
 // Crossing relief gives a separate grazing highlight to each strand.
 function interlace(y,w,d,amp,N,toneA,toneB,span=PI,offset=0,thickness=1.05){
  const samples=Math.ceil(2*N*span/PI)*7
  for(const direction of [-1,1]){
   const path=Array.from({length:samples+1},(_,i)=>{
    const angle=span*(2*i/samples-1),a=angle*N+.18*id
    const depth=1.54+direction*1.08*cos(a)
    return [sin(angle)*(w+depth),y+amp*direction*sin(a),offset+cos(angle)*(d+depth),thickness]
   })
   strand(direction<0?toneA:toneB,path,5)
  }
 }
 function stud(c,y,w,d,r=3,k=16,z=0){
  for(let j=0;j<k;j++)oval(c,w*sin(2*PI*j/k),y,z+d*cos(2*PI*j/k),r,r,r,6)
 }
 function shell(c,w,d,base,h,flute,flutes=6){
  const rows=Array.from({length:14},(_,i)=>{
    const a=i*1.568/13,t=sin(a)
    return [base+t*h,cos(a)*w,cos(a)*d,-2]
  })
  loft(c,rows,46)
  if(flute)for(let j=0;j<flutes;j++){
   const a=PI*2*j/flutes
   strand(flute,rows.map(([y,x,z],i)=>[x*sin(a),y,z*cos(a)-2,(id===3?4.28:3.1)*(1-.44*i/13)]),7)
   if([0,1,3,6,12,14].includes(id))for(let i=2;i<10;i+=3){
     const [y,x,z]=rows[i]
     oval(id===3?bronze:bright,(x+2.1)*sin(a),y+i*.17,(z+2.1)*cos(a)-2,2.38,2.53,2.38,8)
   }
  }
 }
 function badge(c,x,y,z,r,s=0,center=bright){
  oval(c,x,y,z,r,r,r*.3,18).rotation.y=s
  hoop(gold,x,y,z,r,.12*r,s)
  hoop(bright,x+sin(s)*r*.28,y,z+cos(s)*r*.28,r*.57,.063*r,s)
  for(let k=0;k<9;k++){
   const a=k*PI*2/9,dx=cos(a)*r*.74,h=r*.23
   oval(bright,x+dx*cos(s)+sin(s)*h,y+r*.74*sin(a),z-dx*sin(s)+cos(s)*h,r*.092,r*.092,r*.092,6)
  }
  oval(center,x+sin(s)*r*.31,y,z+cos(s)*r*.31,r*.44,r*.44,r*.28,16).rotation.y=s
 }
 function whiskers(wide=false){
  // The strip carries the base color. Finer hairs spiral from the philtrum
  // around the corners of the mouth and are attached to the lip channels.
  g.userData.hairLocal.whiskers={wide,mouth,lipY}
 }
 function beard(len,braid=false){
  g.userData.hairLocal.beard=len
  const chin=-133-len
  mark(loft(hair,[[chin,6,7,68],[chin+len*.44,33,26,63],[-129,55,43,47],[-111,63,59,34],[-95,64,42,17]]),8)
  for(const s of sides){
   if(id!==0&&id!==6)mark(strand(hairDark,[[s*76,-24,12,3],[s*69,-63,32,11],[s*60,-89,47,15],[s*49,-105,59,16],[s*28,-118,75,17],[0,-120,78,14]],9),8)
   for(let i=0;i<11;i++){
    const a=i/11*([0,6].includes(id)?.51:1.25)
    mark(strand(i%3?hair:hairMid,[[66*s*sin(a),-98-14*cos(a),29+57*cos(a),7],[63*s*sin(a),-123,42+51*cos(a),9],[s*(48*sin(a)+sin(i*3.8)*3),-134-len*.4,53+40*cos(a),8],[s*(2+i*3),chin+len*(1-cos(a))*.8+sin(7*i)*4,76,1]],7),8)
   }
   if(braid){
    for(let i=0;i<9;i++)oval(hair,s*(56-i*2),-115-i*11,78+i*2,11,14,10,7).rotation.z=sin(i*PI*.5)*.45
    for(const i of [2,7])line(steel,[s*(56-i*2),-110-i*11,78+i*2],[s*(54-i*2),-121-i*11,80+i*2],12)
   }
  }
  whiskers()
 }
 function mane(h,wave,depth=135){
  oval(hair,0,-19,-62,91,104,65,16)
  for(let i=-7;i<=7;i++){
   const a=i*.216+.025*sin(i*23.8+id),x=sin(a),z=cos(a),q=h*(.73+.245*(1+cos(i*3.3+id))*.5)
   mark(strand(i%3?hair:hairMid,[[x*45,70,-z*44,19],[x*81,20,-z*95,18],[x*83+wave*sin(i),-34,-z*110,17],
    [x*89,-q*.48,-z*depth-4,15],[x*93+wave*cos(i),-q*.75,-z*depth-17,10],[x*99+wave*sin(i),-q,-z*depth-27,.34]],7),6)
  }
 }
 // All distances below are in head-local mm. The face is a single continuous
 // shell. Its anterior samples are denser across the lips, nose and eye sockets.
 // Width, jaw taper, eyelid fold, mouth, cheek, nose and brow vary independently.
 const [wide,jaw,eyeGap,fold,slant,noseW,noseH,bridge,mouth,full,cheek,age]=[
  [1,1.01,31,1,.35,1,1.08,1.06,24,.88,1,1.1],
  [1.01,1.03,32,.83,1.2,.96,.92,.88,25,.96,1.08,.96],
  [1,1.12,31,.94,.21,1,1,1.05,25,.92,1,.92],
  [1.045,1.12,32,.96,-.39,1.04,1.08,1.12,26,.95,1.06,1.27],
  [1.035,1.03,33,.78,1.74,1.02,.87,.84,26,.99,1.22,.95],
  [.988,1,31,.93,.44,1.04,.97,1.09,25,.93,1,1.18],
  [.996,.99,31,.95,.37,1.04,1.07,1.18,24,.95,1.03,1.06],
  [1.014,1.035,33,.91,.87,1.2,.88,.83,27,1.16,1.13,.81],
  [.995,1.018,32,1,.57,1,1.06,1.11,25,.97,.97,.92],
  [1.025,1.05,31,.98,.09,1.07,1.04,1.21,26,1.02,1.1,1.17],
  [1.045,1.08,32,.92,1.12,1.09,.94,.97,26,1.08,1.21,.89],
  [1.038,1.1,33,.95,1.19,1.13,.96,.987,27,1.03,1.16,1.09],
  [.98,.977,30.8,.95,.52,1.03,1.075,1.16,25,.91,1.03,.99],
  [1.02,1.02,31.7,.92,-.57,.96,1.1,1.09,24,.89,1.08,1.14],
  [.99,.99,32,.835,1.38,.98,.94,.91,24,.95,1.13,.91],
  [1.025,1.04,31.4,.94,.29,1.05,1.02,1.11,25,.987,.97,1.04],
  [.976,.95,31.7,1.035,.53,.93,1.06,1.03,24,.93,1.03,.86],
  [.969,.975,32.9,.98,.66,1.18,.91,.89,26,1.22,1.08,.97],
  [.939,.855,31.65,.963,1.68,.885,.88,.83,22,1.01,1.08,.66],
  [.948,.897,32,.93,1.14,1.135,.89,.87,25,1.17,1.04,.75]
 ][id]
 // The vertical proportions, mandible breadth, orbital fossa and weight of
 // the masseter are independent. Preserve the shared eye and mouth rig.
 const [squint,socket,angleJaw,chinWidth,temple,tip,forehead,stern]=[
  [.89,1.16,2.8,2.6, 1.7,1.3,1.6,.91],
  [.95,.86,1.6,1.2,-.6,-.8,.4,.76],
  [.93,1,2.1,.4,.1,0,.4,.78],
  [.82,1.23,3.6,3.4,1.9,2.5,2.3,1],
  [.94,.74,3.2,2.2,-1.9,-.6,.3,.52],
  [.84,1.1,3,1,2,2,1.3,.98],
  [.87,1.22,1.8,1.7,.9,2.7,2.8,.88],
  [.93,1.05,1.7,2,1.4,-.9,1,.77],
  [.88,1.08,.3,.4,.8,1.6,1.8,.89],
  [.86,1.07,1.8,1,1.5,2.9,2.1,.67],
  [.91,.87,3.6,2,-.6,.5,.3,.81],
  [.91,.84,2.8,2.6,-.7,-.5,1.6,.82],
  [.89,1.14,.8,.1,1.8,1.1,1.3,.61],
  [.80,1.32,2.5,1.1,2.4,2.5,2.5,1],
  [.94,.72,-1,1,-1.4,-1.1,-.1,.62],
  [.94,1.1,2,2.3,1.5,.5,.9,.71],
  [.89,1.26,-1.4,-.3,1.8,1.6,1.2,.57],
  [.93,1.15,-1,.1,.6,-.3,.6,.78],
  [.96,.78,.9,1.3,-.4,-1.3,-.3,.67],
  [.93,.88,1.9,2,.21,-1.6,.7,.76]
 ][id]
 const broad=wide,clamp=(a,b,c)=>Math.min(c,Math.max(a,b)),lerp=(a,b,t)=>a+(b-a)*t
 const smooth=(l,u,v)=>{const t=clamp((v-l)/(u-l),0,1);return t*t*(3-2*t)}
 const bell=(x,s)=>Math.exp(-x*x/(s*s)),abs=Math.abs
 const tone=(c,x=1,y=x,z=x)=>{const v=new T.Color(c);return '#'+v.setRGB(v.r*x,v.g*y,v.b*z).getHexString()}
 const mark=(q,k)=>{q.userData.face=k;return q}
 const colors=new Map()
 function sample(c){
  if(!colors.has(c))colors.set(c,new T.Color(c))
  return colors.get(c)
 }
 const tint=(c,s=1,t=s,u=s)=>{let a=sample(c);return [a.r*s,a.g*t,a.b*u]}
 const lidRig=g.userData.lids=[],eyeAtlas=g.userData.eyeAtlas=[]
 function paint(rows,wrap=false,channel=0,gloss=.64,backward=false,kind=1){
  const q=weave(mat('#ffffff',0,gloss),rows,backward,wrap)
  q.userData.surfaceKind=kind
  const rgb=[],flags=[]
  for(const row of rows)for(const v of row){
   const [r,g,b]=v[3]||[1,1,1];rgb.push(r,g,b)
   flags.push(v[4]??channel)
  }
  q.geometry.setAttribute('color',new T.Float32BufferAttribute(rgb,3))
  q.geometry.setAttribute('face',new T.Float32BufferAttribute(flags,1))
  return q
 }
 const each=(n,f)=>Array.from({length:n},(_,i)=>f(i/(n-1),i))
 const headRows=[[-141.5,.4,62,63],[-140,14,38,82],[-136,26,23,89],[-128,38,4,92],[-118,51,-16,90],
  [-106,61,-34,91.5],[-96,65,-51,93],[-85,67.5,-68,93],[-70,68,-80,92],[-58,70,-88,91],
  [-45,74,-96,92],[-33,76,-99,90],[-24,76,-103,89],[-16,76,-107,91],[-5,77,-108,94],
  [8,79,-108,95],[27,78,-104,92],[44,76,-98,87],[61,70,-89,76],[77,60,-76,62],[90,46,-58,44],[101,25,-34,20],[105.5,1,-8,-7]]
 const sections=new Map()
 function section(y){
  if(sections.has(y))return sections.get(y)
  let j=0
  while(j<headRows.length-2&&headRows[j+1][0]<y)j++
  const a=headRows[Math.max(j-1,0)],b=headRows[j],c=headRows[j+1],d=headRows[Math.min(headRows.length-1,j+2)]
  const k=clamp((y-b[0])/(c[0]-b[0]),0,1),u=k*(1-k)*(c[0]-b[0])
  const sample=i=>lerp(b[i],c[i],k*k*(3-2*k))+u*((1-k)*(c[i]-a[i])/(c[0]-a[0])-k*(d[i]-b[i])/(d[0]-b[0]))
  const chin=bell(y+132,14),angle=bell(y+99,18),hollow=bell(y+67,21)
  const out=[sample(1)*wide*lerp(jaw,1,smooth(-126,-47,y))+
   chin*(chinWidth+(ladies?.12:2+1.7*sin(id*.76)))+(angleJaw+(ladies?-.85:1.25+1.61*cos(id*.82)))*angle
   -(1.28+1.28*sin(id*1.71)+temple*.56)*hollow-temple*bell(y+18,16),
   sample(2),sample(3)-forehead*bell(y-27,32)+.91*chinWidth*bell(y+122,21)]
  sections.set(y,out)
  return out
 }
 // Landmark coordinates are measured in the head's local millimetres. Shapes
 // are deliberately asymmetric, with separate nasal and mandibular axes.
 const yEye=-25,lipY=-92.75+(id%3-1)*1.25
 const sideBias=sin(id*3.786+1),noseBias=cos(id*2.319+.3)
 const crease=x=>lipY-.34*bell(x,4.9)+.47*bell(abs(x)-7.63,6.41)-(.38+.93*age)*(x/mouth)**2+
  1.23*sideBias*(x/mouth)+.22*sin(.213*x+id)+.79*bell(abs(x)-mouth+2.7,3.03)
 const browAt=(u,s)=>yEye+(ladies?12.18:10.8)+(slant*.28+1.48)*u+(ladies?3.58:2.21)*bell(u-.24,.68)-
  (ladies?3.4:3.93)*smooth(.33,1,u)+sideBias*s*1.02+.73*sin(1.85*id+.76*u)-stern*3.4*bell(u+.89,.63)
 // Faint healed notches follow skin deformation and break the symmetry of
 // selected fighters. Local coordinates keep them on the same cheek in profile.
 const healed=[
   [-46,-49,-28,-66],null,null,[36,-43,48,-61],[-45,-39,-39,-53],
   null,[39,-48,31,-56],[-55,-43,-34,-58],null,[21,-53,39,-58],
   [-46,-44,-38,-58],null,[26,-47,52,-54],[49,-41,38,-57],null,
   [-41,-47,-49,-57],null,[37,-40,46,-54],null,[-49,-50,-30,-67]
 ][id]
 const scar=(x,y,r=1)=>{
   if(!healed||y>-36||y<-71)return 0
   const [a,b,c,d]=healed,dx=c-a,dy=d-b
   const t=((x-a)*dx+(y-b)*dy)/(dx*dx+dy*dy)
   if(t<0||t>1)return 0
   const tr=x-a-t*dx,ty=y-b-t*dy
   const edge=((tr*dy-ty*dx)/Math.sqrt(dx*dx+dy*dy)+.67*sin(12*t+.67*id))
   return bell(edge,r)*sin(PI*t)**.71
 }
 const nasalFold=(u,y)=>u-(17.6+(-y-65)*.44+.94*bell(y+78,7))
 function sculpt(x,y,row=section(y)){
  const [w,b,f]=row,k=clamp(x/w,-1,1)
  // The mandibular angle recedes sooner than the temporal plane in profile.
  const shape=.430+.081*bell(y+108,26)-.058*bell(y+42,22)+.044*bell(y-39,35)
  const z=(b+f)*.5+(f-b)*.5*Math.pow(Math.max(0,1-k*k),shape)
  const u=abs(x),t=u-eyeGap
  if(y>53||u>w*.96)return z
  const face=(1-smooth(.79,.96,abs(k)))*(1-smooth(23,53,y))*smooth(-145,-135,y)
  const s=x<0?-1:1,a=sideBias*s
  // Orbital planes and tear trough, curving out toward the zygomatic arch.
  const brow=browAt(t/22,s)
  let dz=(ladies?3.61:5.64)*bell(t+2,23)*bell(y-brow-3.3,8.61)-8.03*socket*bell(t+1.1,18.42)*bell(y-yEye,11.46)
  dz+=2.18*bell(u,9)*bell(y+12,12)-.65*age*bell(u-7.8,3.2)*bell(y+4.5,9)
  const glabella=u-6.9-.147*y-.53*sin(y*.41+id+s)
  dz+=stern*(1.79*bell(t+14.5,6.51)*bell(y+12,9)-1.1*bell(glabella,1.56)*bell(y+6.6,9.7))
  const tear=y+36.94-.018*t*t+.25*t+.52*a+.33*sin(.41*t)
  dz+=1.88*bell(t,14)*bell(tear-2.74,2.86)-1.02*age*bell(t+4,14.9)*bell(tear,1.63)
  dz+=1.24*bell(t-18,8)*bell(y+30,10)-.78*bell(t+14,5.29)*bell(y+30.4,5.97)
  dz+=5.88*cheek*(1+a*.078)*bell(u-44,22)*bell(y+48-.23*t,18.2)
  dz+=2.85*bell(u-25,16)*bell(y+49+.40*t,17.4)
  dz-=(3.7*age+temple*.38)*bell(u-45,15)*bell(y+77-.35*t,18)+(3.29+temple)*bell(u-62,12)*bell(y+9,17)
  dz+=(3.4+angleJaw*.37)*(ladies?.65:1)*bell(u-56,13)*bell(y+100-.35*t,18)
  // The bridge widens toward the alae. The tip and columella sit on separate
  // planes so the tip still reads when seen three quarters from the side.
  const X=(x-1.59*noseBias*bell(y+59,27)-1.03*sideBias*bell(y+40.3,10))/noseW,U=abs(X)
  const bridgeWidth=8.36+1.57*bell(y+28,20)+1.49*bell(y+54,12)
  dz+=bridge*15.63*bell(X,bridgeWidth)*bell(y+46.4,30.3)*(1-smooth(-60,-74,y))
  dz+=tip*bell(X,7.14)*bell(y+41,10.7)+1.4*bell(U-3,3.2)*bell(y+58.3,7.3)
  dz+=3.04*bell(X,16.43)*bell(y+44,20)
  dz+=noseH*11.9*bell(X,9.65)*bell(y+60.4+tip*.56,8.08)+noseH*7.77*bell(X,4.8)*bell(y+68.94,5.1)
  dz-=1.08*bell(U-10.57,2.83)*bell(y+60.42,5.12)
  dz+=(11.2+a)*bell(U-12.75,5.49)*bell(y+64.19,6.39)-1.45*bell(U-18.25,2.38)*bell(y+66,5.5)
  dz-=3.55*bell(U-9.48,4.17)*bell(y+69.31-.26*(U-9),2.10)
  dz+=1.38*bell(U-4.76,2.71)*bell(y+78.5,6.84)-.89*bell(U,3.09)*bell(y+79,7)
  const nas=noseW<1?1:.87
  dz-=1.94*nas*age*bell(nasalFold(u,y),2.71)*bell(y+82,16)
  dz+=2.37*bell(nasalFold(u,y)-5.25,6.9)*bell(y+80,17.2)
  // Perioral cushion, commissures, mentolabial sulcus and chin pad.
  dz+=4.96*bell(u,23.2)*bell(y+92.3,18.2)*full
  dz-=1.58*bell(u-mouth,4.2)*bell(y-lipY+2.52,5.4)
  dz-=2.14*bell(u,16.1)*bell(y+106.3,5.6)
  dz+=(ladies?3.24:5.16)*bell(x-1.5*sideBias,18.6+chinWidth)*bell(y+120.5,11.2)-(1.23+.52*sideBias)*bell(x-.8,3.5)*bell(y+124,7.9)
  dz-=(.84+.79*age)*bell(u-mouth-1.75-.38*(-y-94),3.6)*bell(y+101,8.8)
  dz+=.31*sin(x*.147+.57*id)*bell(y+84,56)
  if(healed)dz+=.23*scar(x,y,2.46)-.75*scar(x,y,1.12)
  return z+face*dz
 }
 function skinTone(x,y,dir){
  const u=abs(x),t=u-eyeGap,a=sideBias*Math.sign(x)
  const eye=bell(t,19.6)*bell(y-yEye,10.6),cheek=bell(u-40,20.5)*bell(y+54+a*1.48,17.5)
  const shadowNose=bell(u,17.1)*bell(y+71.4,3.9)+.35*bell(u-16.9*noseW,2.36)*bell(y+63,6.79)
  const blush=.102*bell(u,15)*bell(y+62,12)+.12*cheek+.096*bell(t+10,9.8)*bell(y+33,5.38)
  const line=bell(nasalFold(u,y),2.78)*bell(y+81,15)
  const whisker=[0,3,4,6,8,9,12,13,14,15,16].includes(id)
  const root=bell(y+83+u*u*.011,7.83)*bell(u-15,16)
  const mask=smooth(-65,-109,y-.31*u)*(1-bell(u,20)*bell(y+98,11))
  const shave=ladies?.02:whisker?.41:id===7||id===17?.087:.21
  const beardShade=shave*Math.max(mask,root)+.093*age*bell(t+7,13.7)*bell(y+33+.18*t,4.9)
  const browShadow=bell(y-browAt(t/22,Math.sign(x)),3.55)*bell(t,20)
  const spot=bell(u-mouth,3.7)*bell(y-lipY+1.66,2.15)
  const aging=clamp((age-.73)*2.55,0,1)
  let creaseDark=0
  if(aging){
   // Fade fine creases into the skin instead of outlining them with tubes.
   for(let j=0;j<3;j++){
    const at=4+j*5.9+1.01*cos(.15*x+.5*j)+1.33*sin(.055*x+id)
    creaseDark+=.11*aging*bell(y-at,1.23)*bell(x-j*4,32)
    const outer=t-15.2
    creaseDark+=.115*aging*bell(y+24.6+(j-.57)*(.45*outer+.49)+.41*sin(x*.71),1.1)*bell(outer-7,8.1)
   }
  }
  const vein=.012*sin(.48*x+.16*y)*cos(.18*y+.29*x+id*3.1)
  const hollows=(.14+.027*temple)*bell(u-47,12.9)*bell(y+74-.54*t,14.2)
  const under=bell(t+6,13)*bell(y+37.3-.018*t*t+.25*t,2.8)
  const browCrease=stern*bell(u-6.9-.147*y-.53*sin(y*.41+id+Math.sign(x)),1.5)*bell(y+6.6,8.4)
  const sun=1-(.44+.036*socket)*eye-.29*shadowNose-.21*age*line-.105*bell(u-59,9)*bell(y+74,20)
    -.126*bell(y-lipY,11)*bell(u,28)-.243*spot-.33*browShadow-beardShade-creaseDark+vein+.018*sin(x*2.39+y*1.48)*cos(x+id*52)
    -hollows-.18*under-.21*browCrease+.061*cheek-.073*bell(y+110,5.3)*bell(u,15)
  const v=Math.max(.082,lerp(.731,sun,smooth(.08,.55,dir))*(1-.171*smooth(7,37,y))*(1-.205*smooth(-117,-146,y)))
  const healedEdge=healed?scar(x,y,1.11)*smooth(.09,.64,dir):0
  const flush=healed?.21*(scar(x,y,2.41)-healedEdge):0
  return tint(skin,v*(1+blush+.137*healedEdge-.086*under),v*(1-.73*blush+.19*healedEdge-flush-.071*under),v*(1-.59*blush+.101*eye+.196*healedEdge-.85*flush))
 }
 g.userData.hairLocal={sculpt,section,age,brow:[]}
 const levels=[-141.5,-141,-140,-139,-137,-134,-130,-126,-122,-118,-114,...each(39,u=>-111+u*34),
  ...each(33,u=>-76+u*22),...each(48,u=>-53+u*64),13,16,19,23,27,32,38,44,51,60,69,76,83,89,94,98,102,105.5]
 const faceRows=levels.map(y=>{
  const row=section(y),[w,b,f]=row
  return Array.from({length:142},(_,i)=>{
    const d=(i-58)/58
    const a=i<=116?d*PI*.5*(.53+.47*d*d):PI/2+(i-116)*PI/26,h=cos(a),x=w*sin(a)
    let z=h>0?sculpt(x,y,row):(b+f)*.5+(f-b)*.5*h
    if(h>.77&&abs(x)<mouth+3)z-=1.7*bell(y-crease(x),3.6)*smooth(mouth+3,mouth-3,abs(x))
    const tag=h>.23?(y<crease(x)?1:y<-51?12:y<-30?13:y>-13&&y<18?14:0):0
    return [x,y,z,skinTone(x,y,h),tag]
  })
 })
 paint(faceRows,true,0,.64,false,9)
 const shadeSkin=tone(skin,.72,.57,.55),shadowSkin=tone(skin,.43,.31,.29),warm=tone(skin,1.02,.77,.68)
 const depth=(u,y)=>sculpt(u,y)
 const hairLight=tone(hair,1.8,1.6,1.63),hairDark=tone(hair,.43,.34,.39)
 const hairMid=tone(hair,1.24,1.16,1.12)
 const brown=['#5b4129','#49301f','#647471','#58777d','#553722','#616d68','#60432d','#45271a','#775728','#5a3e23',
  '#52311e','#58341b','#654939','#73868a','#4c2e1b','#695539','#6c785d','#533222','#4f3024','#532e1e'][id]
 // A continuous pinna, with the outer helix rolled back into the skull and
 // the antihelix branching as it climbs out of the shaded concha.
 for(const s of sides){
  const ex=75.6*wide*s,earScale=(ladies?.983:1.044)*(1+sideBias*s*.021)
  const earAt=(x,y,z)=>[ex+(x*.94-z*.49)*s,-48.4+y*earScale,z-y*.24+x*.648-6.9]
  const loops=[
   [.005,5,.52],[.28,6,.56],[.54,9,.69],[.68,12,.83],[.74,10,.72],[.81,13,.99],[.905,14.3,1.02],[1,9,.81],[.966,3,.74],[.803,-1,.65],[.37,-8,.63],[.01,-11,.63]
  ].map(([r,x,t])=>Array.from({length:28},(_,i)=>{
   const a=PI*i/14,y=r*(29.1+.86*cos(a))*sin(a),z=14.6*r*cos(a)*(1+.23*sin(a))+.09*y
   const dx=1.73*r*cos(a)-.126*Math.max(0,-y),shadow=.18*bell(z-3.8,5.2)*bell(y+5.5,7)
   return [...earAt(x+dx,y,z),tint(skin,1.03*t-shadow,.75*t-shadow,.66*t-.73*shadow)]
  }))
  paint(loops,true,0,.69,s>0)
  for(const path of [[[9,-16,-2,1.2],[11,-11,-4,2.2],[12,-4,-6,2.35],[12,5,-7.2,2.57],[12,11,-4.2,2.12],[12.8,16,-2,1.9],[11.2,19,.5,.48]],[[12.1,5,-7,2.1],[12.7,8.2,-3,1.8],[11.7,8.9,2,.92]]]){
   strand(warm,path.map(([x,y,z,t])=>[...earAt(x,y,z),t]),8).userData.surfaceKind=1
  }
  oval(warm,...earAt(10,-6.2,6.5),3.5,5.7,4.6,12).userData.surfaceKind=1
  // The inward-facing nostril is a recess with a warm rim, not a drawn line.
  const noseAt=(x,y)=>{x=s*x*noseW+1.59*noseBias*bell(y+59,27);return [x,y,depth(x,y)]}
  const pit=[[.005,.96,'#20100f',1],[.51,.88,'#25120e',1],[.76,.77,'#30130e',1],[.89,.79,skin,.31],[1,.77,skin,.63],[1.25,-.47,skin,.69]]
  paint(pit.map(([r,d,c,v])=>Array.from({length:22},(_,i)=>{
   const a=PI*i/11,xx=9.54+4.48*r*cos(a),y=-69.55+1.61*r*sin(a)+.22*(xx-9.54)+.32*sin(a*2)*r
   const p=noseAt(xx,y);p[2]+=d;return [...p,tint(c,v,v*.84,v*.79)]
  })),true,0,.81,s>0,0)
 }
 // The tear duct and wing sit on a curved cornea. Each lash uses the same
 // closed position as its lid, keeping the eyelid edge continuous on a blink.
 for(const s of sides){
  const eyeWidth=(ladies?15.26:14.87)*(1+.021*s*sideBias),eyeHeight=(ladies?5.53:5.03)*fold*squint*(1+.051*s*sideBias)
  // The upper lid peaks just medial to the pupil, the lower farther out.
  const eyelid=u=>Math.max(0,1-u*u)**.96
  const center=u=>yEye+(.61+.76*slant)*u-.31*cos(u*PI*.51)+.51*s*sideBias-.52*bell(u+.75,.21)
  const upper=u=>eyelid(u)*eyeHeight*(.987-.25*u-.14*bell(u+.86,.19)-.113*stern*bell(u+.47,.31))
  const lower=u=>-eyelid(u)*eyeHeight*(.801+.264*u-.065*bell(u-.72,.17))
  const XX=u=>s*(eyeGap+eyeWidth*u)
  const cornea=(u,y)=>{
    const x=XX(u),Y=center(u)
    return depth(x,Y)+.19+4.84*(1-u*u)-.042*(y-Y)*(y-Y)
  }
  eyeAtlas[s>0?1:0]=each(41,t=>{
   const u=(20*t-10)/eyeWidth
   return [center(u),cornea(u,center(u))]
  })
  const eyeGrid=each(11,v=>each(33,q=>{
   const u=q*2-1,y=center(u)+lerp(lower(u),upper(u),v)
   const occlusion=(.255+.239*(1-v)-.168*bell(v-.98,.24))*(.23+.77*sin(PI*q)**.78)
   const light=occlusion*([7,17,19].includes(id)?.86:1)
   const rim=.13*bell(u-.86,.22)+.48*bell(u+.96,.23)+.085*bell(v,.29)
   const duct=bell(u+.89,.152)*(.61+.39*sin(PI*v))
   return [XX(u),y,cornea(u,y)+duct*.36,tint('#faeee6',light*(1+.63*rim+.4*duct),light*(1-.82*rim-.31*duct),light*(1-.69*rim-.22*duct))]
  }))
  paint(eyeGrid,false,0,.24,s<0,3)
  const irisX=s*(eyeGap-.49),irisY=center(0)+.39
  const iris=(x,y)=>[x,y,cornea((s*x-eyeGap)/eyeWidth,y)]
  const rings=[.03,1.75,2.15,2.28,2.62,3.33,4.29,4.94,5.38,5.67,5.85]
  paint(rings.map((r,j)=>each(47,t=>{
   const a=t*PI*2,groove=sin(21*a+.46*id)*.11+cos(14*a)*.044
   const span=r+(j>=3&&j<=7?.46:0)*groove
   const x=irisX+cos(a)*span,y=irisY+sin(a)*span
   const fibers=.88+.24*cos(a*19+.74)+.13*sin(j*1.2+a*11)+groove
   const light=(1.03-.47*sin(a))*(.61+.43*bell(r-4.72,1.34))*fibers
   const rgba=j<3?tint('#0c0c10'):j===3?tint(brown,.35*light):j<8?tint(brown,light*(1+.24*bell(r-3.4,.47)),light,light):j===8?tint(brown,.51*light):tint('#281c1a',.6)
   return [x,y,iris(x,y)[2]+.68-.24*r/6,rgba]
  })),false,5,.23,true,11)
  for(const [x,y,r,c] of [[irisX+1.67,irisY+1.33,.692,'#fff0de'],[irisX-3.44,irisY-.85,.382,'#87aac2']]){
   const glint=mark(oval(c,x,y,iris(x,y)[2]+.74,r,.95*r,.13,7),5)
   glint.userData.surfaceKind=3
  }
  function lidCode(y,z,top,v,q){
   const code=64+lidRig.length
   lidRig.push([y,z,top?1:0,v,q,s])
   return code
  }
  for(const direction of [-1,1]){
   const top=direction>0
   const folds=top?[0,.033,.066,.142,.25,.38,.49,.566,.625,.71,.86,1]:[0,.037,.08,.166,.279,.397,.51,.655,.79,.92,1]
   const point=(u,v)=>{
    const x=XX(u),arch=eyelid(u),Y=center(u)
    const edge=top?upper(u):lower(u)
    const end=direction*(top?16.1:14.6)*(.13+.87*arch**.67)
    const corner=(top?-.29:.25)*(.22+.78*arch)
    const y=Y+lerp(edge+corner,end,v),closed=Y+lerp(-1.04*arch+corner*1.42,end,v)
    const surface=yy=>{
     const ridge=top?1.23*bell(v-.19,.21)-.67*bell(v-.48,.089)+1.38*bell(v-.69,.19):.86*bell(v-.16,.16)-.62*bell(v-.52,.134)
     const f=depth(x,yy),d=cornea(u,yy)+.92
     const weight=(1-smooth(.025,.706,v))*lerp(.46,1,smooth(.02,.77,arch))
     const border=lerp(f-.062,Math.max(f,d),weight)+ridge*(.12+.88*arch)
     const seat=Math.hypot((x-s*eyeGap)*.88,yy-Y)
     return Math.max(border-.47*smooth(.77,.99,v),d-8*smooth(5.87,8.23,seat))
    }
    const z=surface(y),Z=Math.max(surface(closed),cornea(u,closed)+.62-1.77*smooth(.53,.97,v))
    return [x,y,z,closed-y,Z-z]
   }
   const lid=folds.map((v,j)=>each(33,q=>{
    const u=q*2-1,[x,y,z,dy,dz]=point(u,v)
    const code=lidCode(dy,dz,top,v,q)
    let f=top?[.05,.082,.18,.38,.601,.47,.153,.272,.45,.581,.772,.95][j]:[.38,.49,.68,.817,.69,.58,.332,.478,.69,.88,.97][j]
    const corner=bell(u+.977,.196)*(1-v)
    const val=lerp(.68,f,.19+.81*eyelid(u)**.42)
    const fade=Math.max(smooth(.405,.85,v),smooth(.67,1,abs(u)))*.99
    const complexion=skinTone(x,y,1)
    const shadow=(top&&j<2)?tint(hairDark,1.13):tint(skin,val*(1.04+.11*corner),val*(.931-.22*corner),val*(.881-.135*corner))
    const rgba=shadow.map((a,i)=>lerp(a,complexion[i],fade))
    return [x,y,z,rgba,code]
   }))
   paint(lid,false,0,.55,(s<0)!==(!top))
   // The upper lash line is denser toward the lateral canthus.
   const N=top?(ladies?29:24):13
   for(let i=0;i<N;i++){
    const q=(i+.5+.24*sin(i*4.25))/(N+1),u=-.81+1.79*q
    const [x,y,z,dy,dz]=point(u,top?.023:.042)
    const len=(top?(ladies?3.43:2.18):1.25)*(.52+q*.44+.24*sin(i*16.1))
    const width=(top?.18:.11)*(.78+.22*q)
    const rows=each(3,t=>[-1,1].map(d=>{
     const code=lidCode(dy-direction*len*t*.55,dz,top,.032,q)
     return [x+d*width*(1-.946*t)+s*len*t*(.35+u*.36),y+direction*len*t*t*.75,z+.19+len*t*.71,tint(top?hairDark:shadeSkin),code]
    }))
    paint(rows,false,0,.63,false,2)
   }
  }
  const brow=each(19,q=>{
   const u=q*2-1,x=s*(eyeGap+u*21.4+.34),y=browAt(u,s)
   const radius=(ladies?1.82:2.56+stern*.39)*(.21+1.07*sin(PI*q**.72)**.75)
   return [x,y,depth(x,y)+.65,radius,1.16]
  })
  g.userData.hairLocal.brow.push(brow)
  const browRows=each(7,(t,j)=>brow.map(([x,y,z,r],i)=>{
    const edge=(t-.5)*2,yy=y+edge*r*1.09,xx=x+s*.56*edge
    const shade=.08+.63*(1-edge*edge)*smooth(-1,3,i)*(1-smooth(14,19,i))
    const complexion=sample(skin),fiber=sample(hairDark)
    const dye=['r','g','b'].map(c=>lerp(complexion[c]*.64,fiber[c],shade))
    return [xx,yy,depth(xx,yy)+.92-.74*edge*edge,dye]
  }))
  paint(browRows,false,2,.74,s<0,2)
  for(let i=0;i<3;i++){
   mark(strand(i%2?hairDark:hair,brow.map(([x,y,z,r],j)=>[x,y+r*((i-1)*.57-.18*sin(j)),z+.55,(.367+.104*sin(j))*smooth(-1,4,j)*(1-smooth(14,19,j))]),4),2).userData.surfaceKind=2
  }
 }
 // A compliant upper lip, jaw-driven lower lip and aperture with recessed
 // enamel. The aperture remains sandwiched between the two vermilion edges.
 const oral=g.userData.oral=[],mouthScale=ladies?.88:1
 const jawDrop=(id===1||id===2||id===5)?3.9:mouthScale*(9.7+1.63*full+.46*sideBias)
 const insert=(x,v,hue,layer,tag)=>{
  const a=x/mouth,w=Math.max(0,1-a*a)**.81
  const y=crease(x)+(v-.5)*.38*w,z=depth(x,y)+layer*w+.082
  oral.push([w*(1.97*v-jawDrop*(1-v)),w*(.38*v-1.28*(1-v)),w])
  return [x,y,z,hue,tag]
 }
 paint(each(5,v=>each(47,q=>{
  const x=(2*q-1)*mouth
  const tongue=bell(v-.17,.19)*bell(x,mouth*.84)
  return insert(x,v,tint('#542029',.133+.49*tongue,.119+.41*tongue,.14+.36*tongue),1.11,9)
 })),false,9,.85,false,0)
 const teeth=[0,8.21,14.24,19.55,23.75]
 for(const s of sides)for(let k=0;k<4;k++){
  paint(each(5,v=>each(6,q=>{
   const x=lerp(teeth[k],teeth[k+1],q*.984+.008)*s*mouth/25.2
   const light=(.116+.491*(1-v)*sin(PI*q)**.47)*(1-.56*(x/mouth)**2)
   return insert(x,.675+.233*v+.057*(1-sin(PI*q))+.034*k,tint('#f1e2c5',light,light*.87,light*.81),1.38+.17*sin(q*PI),10)
  })),false,10,.42,s<0,0)
 }
 for(const sign of [-1,1]){
  paint(each(11,v=>each(43,q=>{
   const x=(2*q-1)*mouth,u=abs(x)/mouth
   const band=sign===1?(5.97+1.41*bell(abs(x)-6.2,4.38)):8.91
   const thick=full*(1-u*u)**.81,y=crease(x)+sign*(.225+band*v)*thick
   const ridge=sin(PI*Math.pow(v,sign>0?.83:.682))
   const shape=1.12+(sign>0?2.31:2.78)*ridge-1.28*v*v
   const groove=.089*cos(x*2.7-.52*v)+.047*sin(x*5.68+v*2+id)
   const z=depth(x,y)+(shape+.13)*thick-.47*v**4+groove*ridge
   const value=(.737+.19*ridge-.16*u**4+groove*.31-.29*bell(v,.176))*(sign===1?.808:.99)
   const outer=Math.max(smooth(.41,.985,v),.94*smooth(.67,1,u))
   const lip=tint(skin,value*(ladies?1.064:1.01),value*(ladies?.574:.636),value*(ladies?.711:.777))
   const complexion=skinTone(x,y,1)
   const hue=lip.map((a,j)=>lerp(a,complexion[j],outer))
   const w=(1-u*u)**.81
   const dy=(sign>0?1.97*(1-.48*v): -jawDrop*(1-.113*v))*w
   const dz=(sign>0?.38*(1-v): -1.28)*w
   oral.push([dy,dz,w])
   return [x,y,z,hue]
  })),false,sign===1?3:4,.51,sign<0,10)
 }
 g.userData.features={lipY,jawDrop,eyeGap,mouth,sideBias,age,crease}
 // A short beard shadow softens the transition from the temples to the cheek.
 if([3,4,8,9,13,15,16].includes(id))for(const s of sides){
  for(let i=0;i<46;i++){
   const x=35+28*(1+sin(37*i+13*id))*.5,y=-72-35*(1+cos(9*i+18))*.5+.71*(x-35)
   const radius=.14+.055*cos(i)
   const xx=x*s
   line(shadeSkin,[xx,y,depth(xx,y)-.014],[xx-.28*s,y-.84,depth(xx-.28*s,y-.84)],radius,.073,4)
  }
 }
 function haircap(){
  const exposed=[7,11,13,16,18,19].includes(id)
  const lineY=id===7?17:id===19?13:id===11?30:id===13?45:40
  const scalp=(a,t,puff=0)=>{
   const h=cos(a),recede=id===13?8:id===18?3.5:5
   const crown=1.47*sin(17*a+id)+.74*cos(48*a+id)+.48*sin(95*a)
   const l=lineY*h+recede*(.37-cos(a*4))-30*Math.max(0,1-h)+crown
   const y=105.45-(105.45-l)*t**1.57
   const [w,b,f]=section(y),x=sin(a)*w
   const d=h>0?depth(x,y):(f+b)*.5+h*(f-b)*.5
   const pad=.77+1.65*smooth(1,.923,t)+puff+4*(1-t)
   return [x+sin(a)*pad,y+5*t*(1-t)+3*(1-t),d+cos(a)*pad]
  }
  g.userData.hairLocal.scalp=scalp
  if(!exposed)return
  const rows=each(19,q=>Array.from({length:52},(_,i)=>{
   const a=2*PI*i/52
   return [...scalp(a,.999-q*.999),tint(hair,.83+.22*cos(i*2.2))]
  }))
  paint(rows,true,0,.71,false,2)
  for(let i=0;i<54;i++){
   const a=i*2*PI/54
   const ridge=each(9,t=>{
    const b=a+.33*t*(sin(a)+.21),u=(.985+sin(i*7)*.016)*(1-.874*t)
    return [...scalp(b,u,1.2),.48+1.82*sin(t*PI)]
   })
   strand(i%3?hairMid:hairDark,ridge,5)
  }
 }
 haircap()
 function crest(roman){
  const base=roman?31:8,start=roman?-1.04:-1.72,finish=roman?1.04:.83
  const point=(a,r,x=0)=>roman?[r*sin(a),base+r*cos(a),x]:[x,base+r*cos(a),r*sin(a)-9]
  const scan=Array.from({length:26},(_,i)=>start+i*(finish-start)/25)
  strand(bronze,scan.map(a=>[...point(a,121),18,17]),8)
  for(const s of sides)strand(bright,scan.map(a=>[...point(a,127,17*s),3]))
  const shadow='#63151a',red='#ad2227'
  for(let i=0;i<36;i++){
   const a=start+i*(finish-start)/35,h=(roman?198:217)+sin(i*8.73)*5+cos(i*.71)*3
   strand(i%3?red:shadow,[[...point(a,131),14,10],[...point(a-.03,160),24,14],[...point(a-.09,h-8+3*sin(i*3)),17,9],[...point(a-.096,h+3*sin(i*3)),1.1,.69]],7)
  }
 }
 function flaps(c,trim,h,w=145){
  for(let j=0;j<4;j++){
   const a0=.93+j*.039,points=Array.from({length:22},(_,i)=>a0+(PI-a0)*2*i/21)
   const row=(y,off)=>points.map(a=>[sin(a)*(102+off*(w-102)),y-(1-cos(a))*off*7,cos(a)*(115+off*(w-88))-8])
   const a=(j+1)/4,b=j/4
   const low=row(-a*h-3,a),high=row(-b*h+4,b-.03)
   weave(c,[low,high]);strand(trim,low.map(p=>[...p,3]))
   for(const i of [0,21])line(trim,high[i],low[i],3.4)
   for(let i=0;i<22;i+=3)oval(gold,...low[i],3.9,3.9,4,6)
   // Lacing passes through the overlap and turns back through the next plate.
   for(let i=0;i<21;i+=2){
    for(const f of [.27,.61]){
      const at=(v,gap)=>{
       const s=low[i].map((x,k)=>lerp(x,high[i][k],v)),e=low[i+1].map((x,k)=>lerp(x,high[i+1][k],v))
       const t=lerp(points[i],points[i+1],f)
       return [lerp(s[0],e[0],f)+gap*sin(t),lerp(s[1],e[1],f),lerp(s[2],e[2],f)+gap*cos(t),1.89]
      }
      strand(j%2?'#73342b':'#a45d38',[at(.18,-1),at(.23,3),at(.54,4),at(.72,3),at(.76,-1)],5)
    }
   }
  }
 }
 function tail(c){
  oval(gold,0,138,0,15,24,15)
  for(let j=-4;j<=4;j++)strand(j%2?c:'#831b13',[[j*1.8,145,0,7],[j*3,174,-28,12],[j*4,168,-84,11],[j*4,124+j*4,-142,12],[j*3,84+j*7,-207,9],[0,81+j*9,-256+j*7,1]])
 }
 function tusk(s,x=89){
  hoop(gold,s*x,-78,3,9,2,s*PI*.5)
  strand(bone,[[s*x,-82,3,6],[s*(x+3),-97,4,9],[s*x,-124,3,6],[s*(x-5),-141,11,1]])
 }
 function feather(c,x,y,z,dx,dy,dz,width=17){
  const points=[[0,1],[.32,.82],[.58,1],[.84,.67],[1,.035]].map(([f,w])=>[x+dx*f,y+dy*f+26*sin(f*PI),z+dz*f,Math.max(1,(f===0?2:w*width)),Math.max(1,w*6)])
  strand(c,points,6)
  strand('#997142',points.map(([xx,yy,zz])=>[xx,yy,zz+4,1.2]),4)
 }
 function turban(c,size){
  oval(c,0,59,-5,117,77*size,128,18)
  for(let j=0;j<6;j++){
   const w=111-j*2,y=(16+j*12)*size
   const row=Array.from({length:30},(_,i)=>{
    const a=i*2*PI/29
    return [sin(a)*w,y+24*sin(a+j*.29)+cos(a)*8,cos(a)*(w+11)-4,16,18]
   })
   strand(c,row,8)
   if(!j||j===3)strand(gold,row.map(([x,Y,z])=>[x*1.148,Y+1,z*1.148,2.5]))
  }
 }
 switch(id){
 case 0:
 case 6:{
  const roman=id===6,c=roman?steel:bronze
  beard(16)
  shell(c,100,119,0,118,roman?gold:null)
  rim(c,11,104,122,36)
  interlace(11,104,122,8,roman?15:11,dark,bright)
  rim(gold,28,107,125,6);rim(bright,-5,106,123,4)
  stud(bright,12,105,124,3.5)
  for(const s of sides){
   const panel=roman?[[[40,-130,92],[87,-116,50],[96,-84,-6]],[[57,-82,92],[93,-72,47],[96,-66,-9]],[[69,-13,82],[98,-9,36],[99,0,-10]]]:
    [[[29,-161,104],[80,-129,57],[92,-96,11]],[[28,-56,112],[86,-58,60],[98,-60,7]],[[22,-40,114],[84,-27,66],[99,-4,8]]]
   const rows=panel.map(row=>row.map(([x,y,z])=>[s*x,y,z]))
   rows.splice(1,0,rows[0].map((p,i)=>[p[0]*1.024,lerp(p[1],rows[1][i][1],.44),lerp(p[2],rows[1][i][2],.44)+6]))
   for(const r of rows){
    const [p,q,o]=r
    r.splice(1,0,[lerp(p[0],q[0],.58)+s*3,lerp(p[1],q[1],.58),lerp(p[2],q[2],.58)+8])
    r.splice(3,0,[lerp(q[0],o[0],.44)+s*1,lerp(q[1],o[1],.44),lerp(q[2],o[2],.44)+3])
   }
   weave(c,rows,s<0)
   for(const seq of [rows[0],rows[3],rows.map(row=>row[0])])strand(bright,seq.map(p=>[...p,2.5]))
   const boneLine=(r,a,b)=>r.map((p,i)=>p+(i===0?a*s:i===2?b:0))
   for(const k of [1,2])strand(k===1?bright:dark,rows.map(row=>[...boneLine(row[k],1.5,1.73),k===1?1.46:1.15]))
   for(const r of rows.slice(1,3))oval(bright,...boneLine(r[2],1.21,1.84),3.8)
   if(roman)badge(gold,s*95,-17,42,16,s*1.32)
   else {
    strand(bronze,[[0,-11,120,10],[s*51,-1,103,12],[s*89,10,69,7]],8)
    strand(bright,[[0,-15,130,2],[s*49,-6,114,2.3],[s*82,8,82,.77]],6)
   }
  }
  if(!roman)strand(bronze,[[0,25,116,19],[0,-19,121,12],[0,-78,127,7],[0,-85,128,1]],8)
  loft(c,[[-97,109,58,-91],[-93,106,55,-91],[-41,90,46,-67],[8,90,48,-69]])
  if(roman)oval(gold,0,122,0,25,27,25)
  crest(roman)
  break
 }
 case 1:{
  const lacquer=metal('#222632'),mask=mat('#701f19',.38,.315)
  shell(lacquer,111,130,0,119,dark,10);flaps(lacquer,gold,121,164)
  rim(lacquer,6,128,147,21);rim(gold,-3,129,148,3);stud(gold,8,127,148,4,16)
  interlace(7,128,147,4.1,21,bronze,bright,2.02)
  // An articulated menpo with raised cheekbones and a sharply cut mouth.
  const menpo=[[-154,18,23,68],[-148,35,39,64],[-137,54,56,51],[-124,67,72,38],[-117,73,78,29],[-107,76,78,29],[-92,79,82,27],[-80,82,87,23],[-66,86,85,22],[-56,87,82,21],[-43,85,74,23]]
  const guardPoint=(r,t,h=0)=>{
   const [y,w,d,z]=r,a=(2*t-1)*1.59,b=abs(a),f=cos(a),lift=bell(y+45,11)
   return [(w+h)*sin(a),y+lift*(9*bell(b-.88,.32)-8*bell(b-.38,.25))+(11*bell(y+70,27)+6)*b*b*.4,z+(d+h)*f+9*bell(y+65,12)*bell(b-.71,.25)]
  }
  weave(mask,menpo.map(r=>each(48,t=>guardPoint(r,t))))
  for(const i of [1,3,10])strand(i===3?dark:bronze,each(42,t=>[...guardPoint(menpo[i],t,1),1.79]))
  loft(mask,[[-77,9,10,114],[-71,18,16,116],[-66,21,19,114],[-61,17,15,116],[-47,12,13,106],[-37,6,7,100]],24)
  const mouthGuard=(q,h)=>{const x=46*q;return [x,-100+6*q*q+h*(10-7*q*q),111.4-16*q*q+1.31*cos(q*3)]}
  weave(ink,[-1,0,1].map(v=>each(28,t=>mouthGuard(2*t-1,v))))
  for(const v of [-1,1])strand(mask,each(28,t=>[...mouthGuard(2*t-1,v),2.64]))
  for(const s of sides){
   const prongs=[[0,27,144,18],[37,29,143,19],[63,43,139,17],[83,57,133,16],[99,77,126,14],[111,103,118,11],[116,130,112,8],[116,151,107,5],[109,183,105,.3]]
   const crestline=(v,depth)=>prongs.map(([x,y,z,w],j)=>[s*(x-v*w*Math.min(1,j/3)),y+v*w*Math.max(0,1-j/5),z+depth])
   weave(gold,[crestline(-1,0),crestline(0,7),crestline(1,0)],s>0)
   weave(bronze,[crestline(-1,0),crestline(0,-5),crestline(1,0)],s<0)
   strand(bright,crestline(0,7).map(v=>[...v,1.14]))
   for(let j=0;j<3;j++)strand(j===0?mask:dark,[[s*15,-73-j*4,111,1.5],[s*34,-68-j*5,105,2.23],[s*57,-57-j*5,91,1.87],[s*77,-41-j*5,66,.72]])
   oval(ink,s*12,-69,129,4.5,3.16,2.1,10)
   for(let k=0;k<3;k++)line('#c6a978',[s*(4+7*k),-92,113-.68*k*k],[s*(4+7*k),-96,113-.68*k*k],3.12,2.58)
   strand(bone,[[s*29,-106,108,4.8],[s*31,-100,112,4],[s*33,-94,114,2.55],[s*33,-86,114,.33]],8)
   badge(gold,s*115,-2,63,15,s*1.25)
  }
  badge(gold,0,32,152,22,0,bronze)
  break
 }
 case 2:{
  const matte='#25272a'
  shell(cloth,109,121,-2,118,trim)
  rim(trim,4,111,124,22)
  rim(matte,-5,112,125,4)
  loft(matte,[[-155,41,48,40],[-116,73,81,29],[-76,83,90,30],[-63,82,98,30],[-48,80,95,28]])
  const lens=mat('#287177',.53,.105)
  const vent=mat('#101016',.21,.66)
  for(const s of sides){
   oval(matte,s*97,-39,-7,22,47,37,18)
   oval(trim,s*107,-41,-4,19,37,30,18)
   oval(matte,s*116,-41,-4,12,31,24,16)
   for(let j=-2;j<=2;j++)line(trim,[s*125,-35+6*j,-18],[s*126,-42+6*j,7],1.2)
   oval(matte,s*44,-26,90,53,27,24,20).rotation.y=s*.4
   oval(lens,s*44,-26,94,49,21,24,24).rotation.y=s*.4
   const outer=each(44,v=>{
    const a=v*2*PI,x=47*cos(a),y=20*sin(a)
    return [s*(44+x*.917+5.3),-26+y+2*cos(a),105-.394*x,2.9]
   })
   strand(matte,outer,6)
   strand(matte,[[s*88,-19,86,11],[s*90,-19,64,12],[s*98,-20,31,12],[s*97,-20,-42,11]],7)
   for(let j=0;j<5;j++){
    const y=-66-10*j
    strand(vent,[[s*19,y,126-j*3.84,2],[s*38,y-5,117-j*3.57,2.1],[s*53,y-3,102-j*3.61,1.1]],5)
   }
   strand(trim,[[s*75,-40,66,2],[s*69,-60,95,2],[s*48,-98,103,2],[s*18,-134,104,1.7]],6)
   if(s===-1){
    line(matte,[s*109,-70,-4],[s*99,-98,101],3.2)
    line(matte,[s*99,-98,101],[s*42,-92,127],3.2)
   }
  }
  oval(vent,-41,-92,127,11,6,6,14)
  rim(matte,-11,104,112,21)
  line(matte,[0,14,124],[0,78,103],20,15)
  line(matte,[-9,-20,112],[9,-20,112],7)
  oval(matte,0,-41,112,20,17,12)
  break
 }
 case 3:{
  mane(178,9);beard(99,true)
  shell(iron,101,118,2,125,steel,6)
  rim(dark,8,105,124,33);rim(steel,-7,106,125,4);rim(steel,24,106,125,4)
  interlace(8,105,124,7.3,12,bronze,bright)
  stud(steel,7,106,125,3.5,18)
  for(const s of sides){
   const guard=each(34,u=>{
    const a=u*PI*2,x=40+33*cos(a)
    return [s*x,-26+17*sin(a)+4*cos(a),127-30*(x/74)**2,4.1+1.26*sin(a),5]
   })
   strand(iron,guard,7)
   strand(bronze,guard.map(([x,y,z])=>[x,y,z+4.8,1.26]),5)
   strand(steel,[[s*66,-11,103,8],[s*75,-18,93,8],[s*90,-8,64,4]],7)
   oval(bright,s*72,-18,104,3.35,3.35,3.6,7)
  }
  const nose=[[0,71,99,8],[0,19,124,12],[0,-28,123,9],[0,-58,125,10],[0,-69,124,1]]
  strand(steel,nose,8)
  for(const s of sides)strand(bronze,nose.map(([x,y,z,w])=>[s*w*.52,y,z+w*.78,1.14]),5)
  for(let j=0;j<5;j++)oval(bronze,0,8-j*15,134-j*.74,2.35,2.35,3,6)
  badge(bronze,0,9,136,10,0)
  break
 }
 case 4:{
  mane(141,4)
  shell(bronze,103,117,19,120,cloth)
  tail('#c62c1b')
  rim('#4a3322',24,121,137,47)
  for(const s of sides){
   badge(bronze,s*99,-35,10,22,s*1.3)
   for(let i=0;i<11;i++)oval(i===5?bronze:hair,s*(92+i*1.2),-58-i*14,2+i*5,11,15,12,7)
  }
  whiskers();strand(hair,[[0,-129,83,22],[0,-144,77,23],[0,-188,67,4]],8)
  break
 }
 case 5:{
  // Upper visor and lower plate meet at the rear. Leave a sight slot in
  // front of the animated eyes, with an inner shadow lining around the slit.
  const browCut=each(36,q=>.712+q*(2*PI-1.424))
  const inner=(y,d)=>browCut.map(a=>[108*sin(a),y,d*cos(a)+7])
  weave(ink,[inner(-45,131),inner(-6,133)])
  for(const s of sides)line(dark,[s*76,-36,110],[s*76,-12,110],6)
  for(const j of [-1,1])strand(ink,each(27,q=>{
   const a=q*1.55-.775
   return [105*sin(a),-24+j*9.7,136*cos(a)+8.5,3.3]
  }))
  loft(iron,[[-155,120,147,7],[-132,118,146,7],[-46,112,139,10],[-35,113,141,10]],14)
  loft(iron,[[-13,115,142,10],[83,110,133,4],[89,109,132,4],[120,4,4]],14)
  for(const [y,w,d,z] of [[-153,122,149,7],[-38,114,142,10],[-10,116,143,10],[79,112,136,5]]){
   rim(gold,y,w,d,9,z);stud(bronze,y,w,d,3,18,z)
  }
  strand(gold,[[0,-158,157,11],[0,-122,155,13],[0,-38,153,13],[0,19,152,13],[0,83,142,12],[0,121,0,8]],8)
  badge(bronze,0,51,154,17)
  for(const s of sides){
   badge(bronze,s*112,7,53,13,s*1.24)
   for(const r of [0,1])strand(r?bronze:dark,each(14,t=>{
    const a=.074+1.29*t
    return [s*(112+r*.6)*sin(a),19+19*t+5*r+5*sin(t*PI),10+(141+r*.26)*cos(a),1.78-.54*t]
   }),5)
   strand(bronze,each(23,t=>{
    const a=.084+1.294*t
    return [s*114*sin(a),-47-8*t,9+142*cos(a),1.72]
   }),6)
  }
  for(const s of sides)for(let j=0;j<3;j++)for(let i=1;i<5;i++){
   const a=i*.285
   const x=s*(114+j*2)*sin(a),y=-62-24*j-i*2,z=9+(143+j*3)*cos(a)
   oval(ink,x,y,z,5.5,6,6,10)
   hoop(dark,x,y,z,6,1.1,s*a)
  }
  break
 }
 case 7:{
  rim('#b58149',20,97,115,36)
  rim('#643c27',35,98,116,4);rim('#643c27',4,98,116,4)
  interlace(20,97,115,13,10,ink,bone,PI,0,1.42)
  for(let j=0;j<20;j++){
   const a=2*PI*j/20
   oval(j%2?hair:bone,96*sin(a),20,115*cos(a),6.5,9,6,10)
  }
  for(let j=-6;j<=6;j++){
   const a=j*.215
   feather(j%3?hair:bone,80*sin(a),38,48*cos(a),113*sin(a),165*cos(a)+45,-148+8*Math.abs(j),20)
  }
  for(const s of sides)tusk(s)
  break
 }
 case 8:{
  mane(112,7);whiskers(true)
  turban('#db7819',1.28)
  badge(gold,0,81,138,23,0,'#aa1522')
  for(const s of sides){
   hoop(gold,s*94,-91,4,15,3,s*1.18)
   oval(bone,s*95,-109,4,6,10,6)
   for(let j=0;j<14;j++){
    const a=j*.159
    oval(bone,s*130*sin(a),97-73*sin(a*1.3),140*cos(a),5,5,5,6)
   }
  }
  break
 }
 case 9:{
  mane(165,9);beard(112)
  for(let j=0;j<6;j++)for(let i=-4;i<=4;i++){
   const w=(1-j*.088),a=i*.31
   oval(hair,66*w*sin(a),-112-j*20,43+j*4+59*w*cos(a),13,16,15,7)
  }
  loft(cloth,[[2,99,114],[122,115,128],[142,105,116]])
  rim(gold,8,103,117,14);rim(gold,129,116,129,10)
  interlace(8,103,117,4.1,14,dark,bright)
  for(let j=0;j<12;j++){
   const a=j*PI/6
   oval(gold,109*sin(a),65,122*cos(a),9,29,9).rotation.z=.19
  }
  for(const s of sides)badge(gold,s*92,-74,8,19,s*1.42)
  break
 }
 case 10:{
  const fur='#ce8d3c',black='#281910',jade=metal('#24bfb2')
  mane(203,9);shell(fur,106,133,5,129,black,4)
  for(let j=-7;j<=7;j++){
   const a=j*.192
   feather(j%2?trim:'#145249',96*sin(a),105*cos(a),-31,118*sin(a),130*cos(a)-60,-223,23)
  }
  for(const s of sides){
   oval(fur,s*94,80,-5,27,34,19)
   oval(black,s*94,79,5,19,25,14)
   oval(fur,s*31,33,124,39,29,47)
   oval(bone,s*28,16,137,32,17,36)
   line(bone,[s*44,22,156],[s*42,-42,157],10,.75)
   oval(black,s*52,68,101,21,12,13)
   oval(bright,s*52,68,110,9,8,7)
   badge(jade,s*105,-76,13,28,s*1.44)
   line(jade,[s*105,-99,13],[s*102,-152,8],10)
   for(let j=0;j<18;j++){
    const a=.66+j%6*.39,f=Math.floor(j/6)*.21+.09
    oval(black,s*sin(a)*106*cos(f),5+129*sin(f),133*cos(a)*cos(f),7,8,8,6)
   }
  }
  oval(black,0,46,166,28,20,19)
  break
 }
 case 11:
 case 18:{
  const onna=id===18
  if(!onna)mane(194,16)
  oval(hair,0,109,-46,50,45,54,14)
  line(onna?'#9e1923':gold,[0,82,-34],[0,98,-43],38)
  if(onna){
   for(let j=-5;j<=5;j++){
    const x=j*5
    mark(strand(hair,[[x,116,-58,9],[x*1.4,133,-106,14],[x*1.5,114,-149,16],[x*1.4,27,-189,15],[x,-56,-203-j*3,13],[x,-112+j*6,-261,2]],7),6)
   }
   for(const s of sides){
    strand(hair,[[0,77,65,16],[s*46,48,70,15],[s*77,8,29,8],[s*76,-61,31,4],[s*84,-103,48,.6]])
    badge(gold,s*52,108,-35,11,s*1.2)
   }
   line('#a12a31',[0,120,-75],[0,62,-218],8,3)
  }else{
   for(const s of sides){
    tusk(s)
    feather(hair,s*17,122,-45,s*28,24,-181,13)
    // Tattooed curves sit flush against the animated malar plane. Pigment
    // fades at the edges and shares the skin normal with surrounding tissue.
    const ink=(path)=>{
      const rows=path.map(([x,y,r],i)=>{
        const prev=path[Math.max(0,i-1)],next=path[Math.min(path.length-1,i+1)]
        const dx=next[0]-prev[0],dy=next[1]-prev[1],mag=Math.hypot(dx,dy)||1
        const radius=r*(.23+.77*smooth(0,4,i))*(.27+.73*smooth(path.length-1,path.length-5,i))
        return each(7,t=>{
          const u=t*2-1,xx=(x+u*radius*dy/mag)*s,yy=y-u*radius*dx/mag
          const shade=skinTone(xx,yy,1),resin=tint('#1e2625',.56)
          const pigment=shade.map((a,k)=>lerp(resin[k],a,.046+.91*Math.pow(abs(u),4)))
          return [xx,yy,depth(xx,yy)+.31-.11*u*u,pigment,yy<-51?12:13]
        })
      })
      paint(rows,false,0,.61,s<0,9)
    }
    ink(each(44,q=>[48+11*cos(q*PI*2+.67)*(1-.67*q),-79-16*sin(q*PI*2+.67)*(1-.67*q),1.78-.76*q]))
    ink(each(36,q=>[60-24*sin(q*PI*.835),-39-q*52,1.42+.54*cos(q*5)]))
    ink(each(30,q=>[54-21*sin(q*PI*.607),-40-q*22,.74+.71*q]))
   }
   line(bone,[-72,98,-26],[72,100,-38],6)
  }
  break
 }
 case 12:{
  beard(42)
  shell(iron,101,119,1,144,gold);rim(gold,4,105,120,12)
  line(gold,[0,136,0],[0,187,0],14,1);oval(gold,0,153,0,12)
  for(const s of sides){
   const flap=[[s*96,-126,22],[s*93,-22,19]]
   oval(iron,s*91,-71,6,21,71,60)
   strand(gold,flap.map(p=>[...p,4]))
   badge(gold,s*112,-68,7,14,s*1.4)
  }
  for(let i=0;i<3;i++){
   const a=Array.from({length:29},(_,j)=>[122*sin(j*PI/14),31+i*15+34*cos(j*PI/14)+sin(j*PI/14)*18*(i-1),132*cos(j*PI/14),17,16])
   strand(trim,a,8)
  }
  strand(trim,[[0,24,-108,43,18],[0,-72,-138,52,17],[0,-217,-183,54,16],[0,-307,-272,45,8]],9)
  break
 }
 case 13:{
  mane(221,20,147);beard(33)
  for(const s of sides){
   strand(hair,[[0,68,60,18],[s*47,67,55,24],[s*82,27,15,18],[s*83,-48,-22,13],[s*100,-90,-44,9],[s*102,-145,-80,.8]],7)
   hoop(gold,s*90,-79,-2,13,2,s*1.34)
  }
  break
 }
 case 14:{
  const red=metal('#962824')
  shell(red,108,125,3,120,gold,8);flaps(red,gold,138,142)
  rim(gold,1,118,138,11);stud(gold,17,109,125,4,16)
  tail('#db2227');whiskers()
  strand(hair,[[0,-130,82,21],[0,-151,73,19],[0,-172,73,.8]])
  badge(bronze,0,44,121,17)
  break
 }
 case 15:{
  whiskers(true)
  loft(trim,[[-2,96,111],[112,119,121,-23],[166,123,105,-45],[178,110,91,-54]])
  loft(trim,[[-196,83,28,-155],[-155,104,32,-150],[36,115,33,-139],[152,123,54,-111],[181,120,60,-82]])
  rim(gold,77,116,124,24,-14)
  strand(gold,[[0,44,102,14],[0,84,113,21],[0,142,95,17],[0,184,84,2]])
  badge(gold,0,93,119,13)
  break
 }
 case 16:{
  mane(154,16);whiskers(true)
  const hat='#182234'
  strand(hair,[[0,-127,82,21],[0,-144,77,24],[0,-162,78,1]])
  shell(hat,111,120,19,116)
  const row=(r,y)=>Array.from({length:32},(_,i)=>{
   const a=i*PI/16
   return [r*sin(a),y+((r-94)/109)*(48*Math.pow(sin(a-.4),4)+21*cos(a)-18),1.1*r*cos(a)]
  })
  const edge=row(198,16)
  weave(hat,[edge,row(137,16),row(90,14)],false,true)
  weave(hat,[row(90,9),row(137,11),row(198,11)],false,true)
  strand(gold,[...edge,edge[0]].map(p=>[...p,3.4]))
  rim(cloth,44,113,122,34)
  badge(gold,-64,61,103,15,-.55)
  for(let j=-2;j<=2;j++)feather(trim,-75,65+j*4,95,-70-j*7,51+j*20,-299+j*10,25)
  break
 }
 case 17:{
  oval(hair,0,48,-25,98,78,100,16)
  for(let i=0;i<41;i++){
   const f=Math.acos((i+.3)/44),a=2.39996*i
   oval(hair,86*sin(f)*sin(a),27+86*cos(f),-12+98*sin(f)*cos(a),18,19,19,7)
  }
  rim(bronze,11,97,115,22);rim(gold,22,99,117,4);badge(gold,0,12,117,13)
  for(const s of sides)hoop(gold,s*90,-82,2,9,2,s*1.23)
  break
 }
 case 19:{
  oval(hair,0,76,-88,82,81,82,16)
  for(let j=-6;j<=6;j++){
   const a=j*.227
   const at=f=>[sin(a)*81*(1-.27*f),21+108*sin(f*2.44)*cos(a*.71),cos(a)*94-174*f]
   const row=Array.from({length:11},(_,i)=>[...at(i*.1),11+sin(i*2.4)*2])
   strand(hair,row,7)
   const b=.22+.05*cos(j*1.79)
   if(j%2===0)line(gold,at(b),at(b+.055),13.8)
  }
  for(const s of sides){
   hoop(gold,s*92,-82,4,11,2,s*1.45)
   badge(gold,s*95,-109,5,25,s*1.43,bronze)
  }
  break
 }
 }
}


// Expression vertices are stored once in local head space. Only the vertices
// that belong to the eyes, jaw, lips and moving hair are streamed each tick.
function setupFace(H,r){
 const q=r.head.children.find(q=>q.isMesh)
 if(!q)return
 const {position,face}=q.geometry.attributes
 const base=position.array.slice(),moving=[],data=r.head.userData
 const {features,lids=[],oral=[],eyeAtlas=[]}=data
 const {lipY,jawDrop,eyeGap,mouth,sideBias,crease}=features
 const sat=a=>Math.min(1,Math.max(0,a)),bell=(x,s)=>Math.exp(-x*x/(s*s))
 let oralIndex=0
 if(face)for(let i=0;i<position.count;i++){
  const k=face.getX(i)
  if(!k)continue
  const j=i*3,x=base[j]*1e3,y=base[j+1]*1e3,z=base[j+2]*1e3
  const u=Math.abs(x),s=x<0?-1:1
  let w=1,a=0,b=0,c=0
  if(k>=64){
   const lid=lids[k-64]
   if(!lid)continue
   w=lid[0];a=lid[1];b=lid[2]*lid[3];c=s
  }else if(k===1){
   const chin=sat((-y+lipY+2)/28)
   const lip=Math.max(0,1-(u/mouth)**2)**.81
   w=Math.max(lip*sat((crease(x)-y)/5),chin)*sat((z-19)/62)
   a=sat((-y-99)/21)*sat((z-3)/66)
  }else if(k===2){
   w=Math.max(.07,1.58-.028*u);a=s;b=(u-eyeGap)*.038
  }else if(k===3||k===4||k===9||k===10){
   const pt=oral[oralIndex++]
   w=pt[0];a=pt[1];b=pt[2];c=x/mouth
  }else if(k===5){
   // Move the iris along the cornea, including its change in depth.
   const surface=(u,y)=>{
    const f=sat((u-eyeGap+10)*.05)*40,i=Math.min(39,Math.floor(f))
    const row=eyeAtlas[s>0?1:0],l=row[i],right=row[i+1],v=f-i
    const h=l[0]+(right[0]-l[0])*v,d=l[1]+(right[1]-l[1])*v
    return d-.042*(y-h)**2
   }
   c=q.geometry.attributes.surfaceKind.getX(i)===3?1:0
   a=s*(surface(u+.5,y)-surface(u-.5,y))
   b=surface(u,y+.5)-surface(u,y-.5)
  }else if(k===6||k===8)w=sat((-y-54)/122)**1.75
  else if(k===12){
   w=bell(u-19,13)*bell(y+77,16)*sat(z/72)
   a=s*bell(u-14,6.7)*bell(y+65,7)
   b=bell(u,21)*bell(y+88,7.4)
  }else if(k===13){
   w=bell(u-36,20.8)*bell(y+43,11.25)*sat(z/60);a=s
  }else if(k===14){
   w=bell(u-16.2,15.4)*bell(y+5,9.5)*sat(z/76);a=s
  }
  if(k>=12&&k<=14&&w+Math.abs(a)*(k===12?1:0)+b<.017)continue
  moving.push({j,k,w,a,b,c})
 }
 position.setUsage(H.T.DynamicDrawUsage)
 // Keep the specular roll attached to the lid and vermilion as they fold.
 // Restrict geometry work to these moving patches, leaving the much larger
 // sculpt, lashes, teeth, hair, and helmet in their original buffers.
 const {normal,surfaceKind}=q.geometry.attributes,ix=q.geometry.index?.array
 let relight=null
 if(normal&&face&&surfaceKind&&ix){
  const active=new Uint8Array(position.count),selected=[],index=[]
  for(const {j,k} of moving){
    const surface=surfaceKind.getX(j/3)
    if((k>=64&&surface===1)||((k===3||k===4)&&surface===10)){
     active[j/3]=1;selected.push(j)
    }
  }
  if(selected.length){
   const start=selected[0],end=selected[selected.length-1]+3
   const sum=new Float32Array(end-start),raw=normal.array
   for(let j=0;j<ix.length;j+=3){
    const a=ix[j],b=ix[j+1],c=ix[j+2]
    if(active[a]&&active[b]&&active[c])index.push(a*3,b*3,c*3)
   }
   const tri=Uint32Array.from(index),verts=Uint32Array.from(selected)
   const units=normal.normalized?32767:1
   normal.setUsage(H.T.DynamicDrawUsage)
   relight=v=>{
    sum.fill(0)
    for(let j=0;j<tri.length;j+=3){
     const a=tri[j],b=tri[j+1],c=tri[j+2]
     const x=v[b]-v[a],y=v[b+1]-v[a+1],z=v[b+2]-v[a+2]
     const u=v[c]-v[a],h=v[c+1]-v[a+1],w=v[c+2]-v[a+2]
     const nx=y*w-z*h,ny=z*u-x*w,nz=x*h-y*u
     for(let l=j;l<j+3;l++){
      const k=tri[l]-start
      sum[k]+=nx;sum[k+1]+=ny;sum[k+2]+=nz
     }
    }
    for(let j=0;j<verts.length;j++){
     const a=verts[j],i=a-start,x=sum[i],y=sum[i+1],z=sum[i+2]
     const d=x*x+y*y+z*z
     if(d>1e-23){
      const m=units/Math.sqrt(d)
      raw[a]=x*m;raw[a+1]=y*m;raw[a+2]=z*m
     }
    }
    normal.clearUpdateRanges?.()
    normal.addUpdateRange?.(start,end-start)
    normal.needsUpdate=true
   }
  }
 }
 r.expression={position,base,moving,relight,blink:0,mouth:0,stress:0,lag:0,speed:0,lastTilt:0,
  gazeX:0,gazeY:0,pain:0,sideBias,jawDrop,
  force:[.86,.64,.45,1,.86,.5,.86,1,.48,.61,.98,1,.66,.94,.76,.43,.51,.78,.59,.88][r.id]}
}
function tickFace(H,r,p,dt,clock,effort=0,hurt=0){
 const face=r.expression
 if(!face||!dt)return
 const pi=Math.PI,lerp=(a,b,t)=>a+(b-a)*t
 const clamp=x=>Math.min(1,Math.max(0,x))
 const smooth=v=>{const u=clamp(v);return u*u*(3-2*u)}
 const flex=clamp(effort),hit=clamp(hurt),down=p?.hp<=0
 const period=8.43+.52*(r.id%4),phase=(clock+1.57*r.id+period)%period
 const blinkAt=q=>smooth(q/.137)*(1-smooth((q-.235)/.273))
 const blink=Math.max(blinkAt(phase),r.id%6===2?blinkAt(phase-.789):0)
 const target=down?1:Math.max(blink,hit*.79,smooth(flex)*.221+(p?.block?.098:0))
 face.blink=lerp(face.blink,target,1-(target>face.blink?.089:.21)**dt)
 const power=p?.atk?.kind==='f'||p?.atk?.finish
 const breath=.012+.058*smooth(.5+.49*Math.sin(clock*1.46-.5*r.id))
 const bark=p?.atk?face.force*(power?.985:p.atk.kind==='a'?.475:.759):.123
 face.mouth=lerp(face.mouth,down?.21:clamp(breath+smooth(flex)*bark+hit*.62),1-.572**dt)
 face.stress=lerp(face.stress,Math.max(flex,hit),1-.545**dt)
 face.pain=lerp(face.pain,hit,1-.47**dt)
 const tilt=r.head.rotation.z+(p?.vx||0)*.013-.135*flex
 const impulse=Math.max(-.32,Math.min(.32,tilt-face.lastTilt))
 face.lastTilt=tilt
 face.speed=(face.speed-impulse*3.6-.21*face.lag*dt)*.72**dt
 face.lag=Math.max(-1.64,Math.min(1.64,face.lag+face.speed*Math.min(1.5,dt)))
 // Small saccades separated by fixation, damped when sighting down a weapon.
 const fix=clock*.79+r.id*.13,slot=Math.floor(fix),saccade=smooth((fix-slot)*8.1)
 const dart=(f,d)=>lerp(Math.sin((slot-1)*f+d),Math.sin(slot*f+d),saccade)
 const look=down?0:1-.61*flex
 face.gazeX=lerp(face.gazeX,look*(1.08*dart(4.271,r.id)+.09*Math.sin(clock*4.77)),1-.21**dt)
 face.gazeY=lerp(face.gazeY,look*(.61*dart(2.372,3.87*r.id)-.073*Math.cos(clock*3.52))+.21*hit,1-.27**dt)
 const {moving,position,base,gazeX,gazeY,jawDrop}=face,v=position.array
 const shut=face.blink,o=face.mouth,e=face.stress,pain=face.pain
 const asym=.19*Math.sin(clock*.76+face.sideBias)+.23*face.sideBias+.38*pain*face.sideBias
 const h=shut*(1-shut)*asym
 const swing=face.lag+.12*Math.sin(clock*2)
 const browLift=.51*Math.sin(clock*1.31)+.14*Math.cos(clock*3.36)-.54*shut
 const effortBrow=-2.17*e+.31*pain
 const jawSide=.38*o*face.sideBias+.66*pain
 const showTeeth=smooth((o-.116)/.208)
 for(let i=0;i<moving.length;i++){
  const {j,k,w,a,b,c}=moving[i]
  let x=0,y=0,z=0
  if(k>=64){
   const close=shut+h*c
   y=w*close-.59*e*b
   z=a*close+1.77*close*(1-close)
  }else if(k===1){
   y=(-jawDrop+1.14)*o*w;z=-1.51*o*w-1.29*o*a
   x=jawSide*a
  }else if(k===2){
   y=effortBrow*w+browLift+a*asym*(.65+.48*b)
   x=-a*.72*e*w;z=.19*e*w
  }else if(k===3||k===4||k===9||k===10){
   y=w*o-(.622*e+3.53*o)*(1-b)+.46*asym*c
   x=c*(.76*e-1.36*o)+((k===4||k===9)?jawSide*b*.28:0)
   z=a*o+.42*(1-b)*o
   if(k===10)z-=1.86*(1-showTeeth)
  }else if(k===5){
   x=gazeX;y=gazeY;z=a*x+b*y-.035*(x*x+y*y)-c*.81*smooth((shut-.55)/.41)
  }else if(k===6){z=-7.45*swing*w;x=w*(2.2*Math.cos(clock)+3.75*swing);y=-2.04*w*swing}
  else if(k===7){y=1.02*o;z=.38*o}
  else if(k===8){y=-.71*jawDrop*o*w;z=w*(2.23*swing-1.52*o)}
  else if(k===12){x=.32*a*e;y=.83*e*w+.78*b*o;z=.59*e*w}
  else if(k===13){y=.79*e*w;x=-.19*e*a*w;z=.58*w*e}
  else if(k===14){x=-.23*e*a*w;z=.88*w*e;y=-.84*e*w}
  v[j]=base[j]+.001*x;v[j+1]=base[j+1]+.001*y;v[j+2]=base[j+2]+.001*z
 }
 face.relight?.(v)
 position.needsUpdate=true
}
