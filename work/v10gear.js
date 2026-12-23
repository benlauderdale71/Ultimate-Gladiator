// Independently rigid props. Local Y follows the blade, local Z points toward
// the cutting edge. On a bow, Z is the line of flight and the nocks mirror in Y.
function sealEquipment(H,material){
 const {group,box,rod,mat,batch,ball}=H
 const helm=group(),vest=group(),web='#38444a',rubber='#171e24',tape='#738080'
 const steel=mat('#424b52',.64,.36),glass=mat('#29525e',.57,.14)
 box(helm,rubber,0,1.738,.159,.067,.063,.034)
 box(helm,web,0,1.764,.179,.038,.081,.024).rotation.x=-.21
 rod(helm,steel,[-.068,1.792,.15],[.068,1.792,.15],.011,.011,14)
 for(const s of [-1,1]){
  const p=t=>[.043*s,1.755+.078*t,.177-.055*t]
  rod(helm,rubber,p(0),p(1),.024,.027,24)
  for(let i=0;i<4;i++)rod(helm,web,p(.15+i*.18),p(.2+i*.18),.027,.027,24)
  rod(helm,steel,p(.83),p(1.05),.03,.03,24)
  rod(helm,glass,p(1.05),p(1.06),.024,.024,24)
  rod(helm,glass,p(-.06),p(0),.019,.019,24)
  box(helm,web,.109*s,1.713,.03,.02,.028,.135)
  for(let i=-2;i<=2;i++)box(helm,rubber,.119*s,1.714,.032+i*.022,.006,.021,.012)
 }
 const boom=[[.107,1.617,.028],[.116,1.606,.071],[.095,1.567,.139],[.044,1.576,.158]]
 for(let i=1;i<boom.length;i++)rod(helm,rubber,boom[i-1],boom[i],.005,.005,9)
 ball(helm,rubber,.042,1.576,.158,.019,.011,.012,12)
 for(let i=-1;i<=1;i++){
  const x=.078*i,z=.172-.012*i*i
  box(vest,rubber,x,1.226,z,.067,.163,.04)
  box(vest,web,x,1.193,z+.009,.077,.126,.055)
  for(let j=-1;j<=1;j++){
   box(vest,rubber,x,1.194+j*.037,z+.038,.075,.023,.006)
   box(vest,web,x,1.194+j*.037,z+.042,.043,.025,.004)
  }
  for(const s of [-1,1])rod(vest,rubber,[x+s*.029,1.25,z+.037],[x+s*.007,1.31,z+.017],.003,.003,8)
  box(vest,tape,x,1.303,z+.023,.023,.015,.009)
 }
 box(vest,rubber,0,1.353,.157,.112,.066,.015)
 for(let j=-3;j<=3;j++)box(vest,tape,0,1.353+.008*j,.166,.098,.0037,.002)
 box(vest,web,.027,1.365,.168,.046,.032,.003)
 for(let j=0;j<5;j++)for(let k=0;k<3;k++)box(vest,tape,.01+j*.008,1.357+.008*k,.17,.003,.003,.002)
 const belt=group(),aerial=group(),pouches=[]
 box(vest,web,0,1.29,-.168,.236,.315,.101)
 box(vest,rubber,-.173,1.342,.102,.071,.15,.058)
 rod(aerial,rubber,[0,0,0],[-.037,.197,-.072],.005,.003,10)
 ball(aerial,web,-.037,.197,-.072,.004,.004,.004,10)
 batch(aerial).material=material
 aerial.position.set(-.19,1.393,.1)
 for(let i=0;i<5;i++)box(vest,web,-.172,1.322+.012*i,.133,.052,.006,.004)
 for(const s of [-1,1]){
  rod(vest,web,[.108*s,1.28,.15],[.125*s,1.468,.077],.035,.029,16)
  for(let i=0;i<4;i++)box(vest,rubber,.11*s,1.302+i*.029,.18-.008*i,.054,.014,.01)
  box(vest,rubber,.098*s,1.29,-.222,.024,.309,.011)
  const pouch=group()
  box(pouch,web,0,-.041,0,.086,.135,.116)
  box(pouch,rubber,0,-.014,.005,.094,.063,.121)
  box(pouch,tape,0,-.034,.069,.026,.042,.009)
  for(let i=-1;i<=1;i++)box(pouch,rubber,s*.044,-.061+.018*i,0,.005,.012,.103)
  batch(pouch).material=material
  pouch.position.set(.178*s,1.008,.041)
  pouches.push(pouch)
 }
 for(let i=0;i<40;i++){
  const at=(j,h)=>[.175*Math.cos(j*Math.PI/20),.991+h,.138*Math.sin(j*Math.PI/20)]
  for(const h of [-.019,0,.019])rod(belt,h?rubber:web,at(i,h),at(i+1,h),.016,.016,8)
  if(i%3===0)rod(belt,web,at(i,-.03),at(i,.03),.019,.019,8)
 }
 box(belt,rubber,0,.991,.153,.111,.064,.021)
 box(belt,tape,0,.991,.167,.069,.039,.009)
 for(const part of [helm,vest,belt]){
  batch(part).material=material
  part.matrixAutoUpdate=false
 }
 vest.add(aerial);belt.add(...pouches)
 let past=null,owner,v=0,bend=0,rate=0
 function follow(dt,actor){
  const a=vest.matrix.elements
  const x=-.19*a[0]+1.393*a[4]+.1*a[8]+a[12]
  if(!past||owner!==actor||dt>3){
   rate=bend=v=0
  }else if(dt>0){
   const next=clamp((x-past)*60/dt,-4,4)
   const goal=clamp((next-v)*.28/dt,-.24,.24)
   v=next
   const n=Math.ceil(2*dt),h=dt/(60*n)
   for(let j=0;j<n;j++){
    rate+=((goal-bend)*364-rate*21)*h
    bend+=rate*h
   }
  }
  past=x;owner=actor
  aerial.rotation.z=bend
  pouches[0].rotation.z=-.052-.54*bend
  pouches[1].rotation.z=.052-.42*bend
 }
 return {helm,vest,belt,follow}
}
function equipGear(H,id,weapon,shield,P,rifle=false){
 const {T,group,mesh,ball,box,cyl,rod,ring,form,strip,mat}=H
 const W=weapon,S=shield,L=[.91,.84,rifle?.61:.289,.62,.84,1,.62,.72,.85,1.12,.72,1.09,.87,1.12,.86,.72,.97,1.04,1.30,.60][id]
 const grip=[1,5,13].includes(id)?[0,-.139,0]:[11,18].includes(id)?[0,.36,0]:rifle?[0,.084,.285]:null
 const bow=null
 const bronze=stock(14,'#ad6c3b',.65,.39),gold=stock(14,'#d6a452',.70,.30),brass=stock(14,'#f2ce8a',.66,.26)
 // Clone the shared base material before declaring a surface so other
 // equipment using a matching tint never inherits a blade's grain.
 function stock(kind,c,m,r){const f=mat(c,m,r).clone();f.userData.surfaceKind=kind;return f}
 const iron=stock(13,'#414a54',.62,.48),dark=mat('#222831',.38,.53),steel=stock(13,'#95a3b2',.63,.34),edge=stock(13,'#e4eff0',.57,.228)
 const inlay=mat('#f2ca76',.35,.45),birch=stock(12,'#deb979',.04,.7),wood=stock(12,'#84432a',.02,.64),wrap=stock(4,P.leather,.03,.68)
 const crimson=stock(15,'#8d2420',.09,.48),obsidian=mat('#19272e',.50,.24),enamel=mat('#19364b',.18,.47)
 const twopi=Math.PI*2,signs=[-1,1]
 // Triangulate a ruled patch. Each bevel gets its own normals to catch the rim light.
 function patch(g,m,rows,flip=false){
  const geo=new T.BufferGeometry(),indices=[],w=rows[0].length
  for(let i=0;i<rows.length-1;i++)for(let j=0;j<w-1;j++){
   const a=i*w+j,b=a+w
   if(flip)indices.push(a,a+1,b,b,a+1,b+1)
   else indices.push(a,b,a+1,b,b+1,a+1)
  }
  geo.setAttribute('position',new T.Float32BufferAttribute(rows.flat(2),3))
  geo.setIndex(indices);geo.computeVertexNormals()
  return mesh(g,geo,m)
 }
 function bind(y,r=.026,w=.016,m=gold){cyl(W,m,0,y,0,r,r,w,12)}
 function lash(a,b,r=.023,m=wrap,n=7,cord=bronze){
  cyl(W,m,0,(a+b)/2,0,r-.0004,r-.0004,b-a,18)
  const turns=[1,8,14,18].includes(id)?1.3:id===2?1.6:1
  n=Math.round(n*turns)
  const pitch=(b-a)/n,rows=[],lip=[]
  for(let k=0;k<=24*n;k++){
   const q=k/(n*24),y=a+q*(b-a),ca=Math.cos(twopi*k/24),sa=Math.sin(twopi*k/24)
   const p=(f,h)=>[ca*(r+h),Math.max(a,Math.min(b,y+pitch*f)),sa*(r+h)]
   rows.push([p(-.5,-.0005),p(-.41,.001),p(.18,.0018),p(.415,.0014)])
   lip.push([p(.40,.0014),p(.465,.0016),p(.50,.0002)])
  }
  patch(W,m,rows);patch(W,cord,lip)
  for(const y of [a,b])bind(y,r+.0015,.004,cord)
 }
 function handle(a,b,r=.016){
  lash(a,b,r,wrap,Math.round((b-a)/.024),id===1?dark:mat('#502718',.02,.7))
  for(const y of [a,b])bind(y,r+.006,.014)
 }
 // Cross-sections [distance, spine, edge, half thickness]. A fuller,
 // two opposed facets, a small bright bevel and a darker spine.
 function blade(rows,parts=[iron,steel,edge],double=false){
  // Light travels across the bevel rather than a painted-on silver stripe.
  // Diamond-sectioned spearheads, fullered swords and single-edged sabres
  // each have a distinct longitudinal grind and a fine polished apex.
  const ridge=double&&[0,6,7,9,16].includes(id),katana=id===1||id===18
  const cold=stock(13,'#647585',.81,.29),silver=stock(13,'#b5c4ca',.83,.215)
  const flat=parts[1],polished=parts[2]
  const fractions=ridge?[0,.023,.104,.404,.479,.521,.596,.896,.977,1]:
    double?[0,.029,.132,.342,.405,.471,.529,.595,.658,.868,.971,1]:
    [0,.042,.126,.18,.239,.311,.682,.89,.964,1]
  const profile=ridge?[.027,.126,.283,.768,1,1,.768,.283,.126,.027]:
    double?[.035,.134,.37,.968,1,.722,.722,1,.968,.37,.134,.035]:
    [.68,.943,.943,.806,.946,1,.625,.271,.124,.034]
  const m=ridge?[polished,silver,flat,cold,silver,cold,flat,silver,polished]:
    double?[polished,silver,flat,silver,cold,parts[0],cold,silver,flat,silver,polished]:
    [silver,flat,cold,flat,silver,flat,katana?silver:flat,silver,polished]
  // Scabbard-facing spine thickness in the working blade is about 6–10 mm.
  rows=rows.map(([y,a,b,h])=>[y,a,b,h*(ridge?.61:double?.534:id===19?.54:.466)])
  const point=([y,a,b,h],j,s)=>[s*h*profile[j],y,a+(b-a)*fractions[j]]
  for(const s of signs)for(let i=0;i<m.length;i++)
   patch(W,m[i],rows.map(r=>[point(r,i,s),point(r,i+1,s)]),s<0)
  for(const i of [0,m.length])patch(W,parts[0],rows.map(r=>[point(r,i,-1),point(r,i,1)]),i!==0)
  if(id===16)return
  // Engraving follows each panel's actual surface through recurve and
  // taper. This keeps the gold wire flush to the blade under all angles.
  function inlayPoint(t,v,s){
    const p=t*(rows.length-1),i=Math.min(rows.length-2,Math.floor(p)),f=p-i
    const [y,a,b,h]=rows[i].map((x,j)=>x+f*(rows[i+1][j]-x))
    let j=0
    while(j<fractions.length-2&&v>fractions[j+1])j++
    const a1=profile[j],b1=profile[j+1],x=a1+(b1-a1)*(v-fractions[j])/(fractions[j+1]-fractions[j])
    return [s*(x*h+.00037),y,a+(b-a)*v]
  }
  const goldwork=[8,9,12,13,14,15,18].includes(id)
  for(const s of signs){
   if(goldwork){
    // Fine chased palmettes remain on the strong base of the blade.
    for(const d of signs){
     const length=double?.196:id===18?.29:.164
     const rowsA=Array.from({length:37},(_,j)=>{
      const q=j/36,leaf=Math.sin(Math.PI*q*3)**2,stem=.009+.009*leaf
      const v=(double?.5:.457)+d*(.016+.108*leaf)*(1-.7*q*q)
      return [inlayPoint(.059+length*q,v-stem,s),inlayPoint(.059+length*q,v+stem,s)]
     })
     patch(W,gold,rowsA,s<0)
    }
   }
   if(katana){
    const line=Array.from({length:125},(_,k)=>{
     const q=k/124,v=.767+.040*Math.sin(q*twopi*7)+.018*Math.cos(q*twopi*14)+.008*Math.cos(q*twopi*27)
     return [inlayPoint(.041+.867*q,v-.011,s),inlayPoint(.041+.867*q,v+.011,s)]
    })
    patch(W,edge,line,s<0)
   }
  }
 }
 function spear(){
  const persian=id===9,zulu=id===7,head=persian?.30:zulu?.32:.285
  const y=L-head,b=persian?-.82:zulu?-.286:-.435
  const shaft=zulu?stock(12,'#6c3b25',.01,.57):persian?wood:stock(12,'#a56536',.02,.61)
  const socket=persian?bronze:iron
  cyl(W,shaft,0,(y+b)/2,0,.014,.016,y-b,18)
  lash(-.109,.109,.0174,wrap,9,zulu?dark:bronze)
  bind(b+.02,.017,.048,socket);bind(b+.05,.018,.005,brass)
  if(persian) {
   form(W,gold,[[b-.059,.005,.005],[b-.042,.021,.021],[b-.028,.026,.026],[b-.013,.029,.029],[b+.006,.02,.02],[b+.012,.017,.017]],18)
   for(let j=0;j<6;j++){
    const q=j*twopi/6
    strip(W,bronze,[[b-.048,.015],[b-.032,.026],[b-.014,.029],[b+.006,.019]].map(([u,r])=>[Math.cos(q)*r,u,Math.sin(q)*r]),.0021,5)
   }
  }else cyl(W,iron,0,b-.024,0,.017,.002,.062,12)
  form(W,socket,[[y-.127,.016,.016],[y-.122,.019,.019],[y-.097,.017,.017],[y-.033,.015,.016],[y-.007,.012,.014],[y+.014,.009,.010]],16)
  for(let j=0;j<3;j++)bind(y-.118+.009*j,.0194-.0004*j,.0038,j===0||zulu?wrap:gold)
  for(const d of signs)ball(W,brass,.0171*d,y-.071,0,.0037,.0044,.0044,8)
  const w=zulu?.023:persian?.031:.033
  const profile=zulu?[[0,.35],[.038,.48],[.082,.87],[.14,1],[.46,.94],[.70,.779],[.845,.482],[.94,.214],[1,.014]]:
   persian?[[0,.33],[.072,.57],[.179,.921],[.286,1],[.442,.945],[.621,.756],[.842,.328],[1,.009]]:
   [[0,.277],[.069,.49],[.153,.852],[.256,1],[.393,.92],[.577,.692],[.832,.269],[1,.010]]
  blade(profile.map(([v,k])=>[y+head*v,-w*k,w*k,.0006+.012*Math.pow(1-v,.61)]),[socket,steel,edge],true)
 }
 function sword(){
  const long=grip!==null,short=id===6,fine=id===16,eastern=[1,14].includes(id)
  const pom=long?-.204:short?-.068:id===16||id===8?-.074:-.087,guard=.071
  if(!eastern&&![15,19].includes(id))handle(pom,guard,fine?.014:.016)
  if(eastern){
   const silk=stock(5,id===1?'#23212c':'#853028',.02,.67),rayskin=stock(4,'#c2a678',.03,.60)
   // Opposing silk tapes rise and fall over one another, exposing a row of
   // lozenges of the pale backing along both flats of the tang.
   cyl(W,rayskin,0,(pom+guard)/2,0,.0156,.0156,guard-pom,18)
   const turns=long?5:3,pitch=(guard-pom)/turns
   for(const d of signs){
    const rows=[]
    for(let i=0;i<=turns*24+18;i++){
     const u=(i-9)/24,q=u*twopi,a=q*d,r=.0168+.00145*d*Math.cos(2*q)
     rows.push([[-.147,-.0008],[-.104,.001],[.034,.0018],[.149,0]].map(([f,h])=>
      [Math.cos(a)*(r+h),Math.max(pom,Math.min(guard,pom+pitch*(u+f))),Math.sin(a)*(r+h)]))
    }
    patch(W,silk,rows,d<0)
   }
   bind(pom-.006,.0205,.016,iron);bind(pom+.004,.0207,.003,gold)
   bind(guard-.012,.021,.012,iron);bind(guard-.018,.021,.003,bronze)
   for(const side of signs)for(let i=0;i<3;i++)
    ball(W,gold,.017*side,pom+.021+i*.008,.003*Math.sin(i),.0027,.005,.0037,6)
   // Openwork tsuba. Raised scalloped rim and hollow petals frame a solid hub.
   const petals=id===1?8:6,step=twopi/petals
   const P=(q,r,h)=>[r*Math.cos(q),guard+h,r*Math.sin(q)]
   const rim=q=>.056-.004*Math.cos(q*petals)
   const band=(m,f)=>{
    patch(W,m,Array.from({length:petals*10+1},(_,k)=>{
     const q=k*step/10,r=rim(q)
     return f(r).map(([rad,h])=>P(q,rad,h))
    }))
   }
   bind(guard,.025,.014,iron)
   band(iron,r=>[[r-.009,-.006],[r-.009,.006],[r-.004,.007],[r,.004],[r,-.004],[r-.003,-.006],[r-.009,-.006]])
   band(gold,r=>[[r-.001,.005],[r-.003,.007],[r-.005,.0072]])
   band(bronze,r=>[[r-.001,-.005],[r-.004,-.0065]])
   band(bronze,r=>[[.020,.007],[.023,.009],[.025,.007]])
   for(let i=0;i<petals;i++)for(const d of signs){
    const mid=i*step
    const rows=(v,h)=>Array.from({length:10},(_,j)=>{
     const u=j/9,r=.022+u*.031,a=mid+d*step*(.035+.272*Math.sin(u*Math.PI))
     return [P(a-.003*v/r,r,h),P(a+.003*v/r,r,h)]
    })
    patch(W,id===1?iron:bronze,rows(1.4,.004))
    patch(W,id===1?iron:bronze,rows(1.4,-.006),true)
    for(let k=0;k<2;k++){
     const lo=rows(1.4,-.006)
     patch(W,iron,rows(1.4,.004).map((row,j)=>[row[k],lo[j][k]]),k===0)
    }
    patch(W,id===1?bronze:brass,rows(.43,.0045))
   }
   form(W,gold,[[guard+.005,.015,.026],[guard+.012,.013,.024],[guard+.030,.007,.021]],12)
   if(id===14){
    strip(W,gold,[[0,pom,0],[-.032,pom-.015,0],[-.034,pom-.020,.024],[0,pom,.012]],.005)
    for(let i=-1;i<=1;i++)rod(W,crimson,[-.027,pom-.019,.012],[-.115,pom-.082+.013*i,.034+.021*i],.007,.012)
   }
  }else if(short){
   const olive=stock(12,'#6f3924',.015,.48)
   form(W,olive,[[guard-.018,.020,.027],[guard-.008,.026,.044],[guard+.006,.030,.051],[guard+.016,.030,.053]],18)
   form(W,bronze,[[guard+.013,.030,.054],[guard+.018,.031,.055],[guard+.022,.028,.053]],18)
   for(const d of signs)ball(W,brass,.029*d,guard+.003,0,.004,.006,.006,8)
   form(W,olive,[[pom-.058,.008,.009],[pom-.049,.023,.024],[pom-.03,.034,.037],[pom-.018,.032,.036],[pom-.005,.022,.023],[pom,.017,.019]],16)
   bind(pom-.056,.012,.011,brass)
   bind(pom-.029,.035,.004,bronze)
  }else if(id===15||id===19){
   const ivory=id===15?mat('#dfc9a2',.09,.45):wood
   form(W,ivory,[[pom-.016,.014,.023,0,-.018],[pom-.01,.021,.032,0,-.015],[pom,.023,.031,0,-.011],
    [pom+.016,.018,.021,0,-.003],[pom+.037,.016,.018],[.035,.017,.019],[guard-.011,.02,.022]],16)
   bind(guard-.003,.024,.017,bronze);bind(guard+.007,.0245,.006,gold)
   for(const s of signs){
    ball(W,gold,.023*s,pom,-.01,.0033,.008,.008,8)
    for(const y of [pom+.031,.032])ball(W,brass,.017*s,y,0,.002,.004,.004,8)
   }
  }else if(fine){
   form(W,steel,[[.051,.021,.021],[.057,.051,.051],[.070,.067,.067],[.090,.073,.073],[.108,.075,.075]],24)
   bind(.108,.076,.004,gold)
   for(let i=0;i<8;i++){
    const a=i*twopi/8,z=Math.cos(a),x=Math.sin(a)
    strip(W,iron,[[x*.025,.051,z*.025],[x*.059,.061,z*.059],[x*.072,.08,z*.072],[x*.075,.108,z*.075]],.0023)
   }
   rod(W,steel,[0,.109,-.151],[0,.109,.151],.0065)
   strip(W,gold,[[0,.11,.134],[-.031,.019,.111],[-.041,-.04,.065],[0,pom,0]],.009)
   ball(W,steel,0,pom-.031,0,.027,.030,.027)
  }else{
   const clay=id===13,crusade=id===5,r=clay?.195:crusade?.122:.091,mt=clay||crusade?steel:bronze
   const y=guard+.007
   for(const s of signs){
    const y2=y+(clay?.052:crusade?-.007:-.018)
    const steps=[[0,.018,.014],[.2,.014,.012],[.38,.012,.009],[.76,.008,.008],[.89,.008,.008],[.973,.012,.012],[1,.008,.007]]
    const shapes=steps.map(([t,w,h])=>Array.from({length:9},(_,j)=>{
     const a=twopi*(j+.5)/8
     return [w*Math.cos(a),y+(y2-y)*t+h*Math.sin(a),s*t*r]
    }))
    for(let j=0;j<8;j++)patch(W,j%2?mt:clay||crusade?edge:gold,shapes.map(x=>[x[j],x[j+1]]),s>0)
    if(clay){
     for(let k=0;k<4;k++){
      const t=k*twopi/4
      ring(W,steel,0,y2+.012*Math.sin(t),s*(r+.013+.012*Math.cos(t)),.009,.0039,12).rotation.y=Math.PI/2
     }
    }else ball(W,crusade?steel:gold,0,y2,s*r,.009,.01,.012,10)
   }
   form(W,crusade||clay?steel:bronze,[[y-.025,.017,.021],[y-.013,.020,.025],[y,.021,.031],[y+.015,.015,.027],[y+.02,.011,.019]],10)
   for(const s of signs){
    ring(W,gold,s*.02,y,0,.009,.002,12).rotation.y=Math.PI/2
    ball(W,crusade||clay?iron:brass,s*.02,y,0,.003,.007,.007,8)
   }
   if(id===8){
    strip(W,gold,[[0,y,.097],[-.023,.031,.104],[-.03,-.027,.078],[-.03,-.039,.067]],.009)
    bind(pom-.014,.044,.013,bronze);bind(pom-.022,.043,.008,gold)
    ball(W,brass,0,pom-.026,0,.026,.026,.026)
   }else if(id===12){
    form(W,brass,[[pom-.04,.017,.024,0,.031],[pom-.018,.033,.035,0,.014],[pom+.016,.025,.026]])
   }else{
    const y=pom-.027
    for(const s of signs){
     const shell=group(W);shell.rotation.z=s*Math.PI/2
     form(shell,steel,[[0,.035,.035,s*y,0],[.009,.034,.034,s*y,0],[.014,.029,.029,s*y,0],[.017,.021,.021,s*y,0]],20)
     ring(W,gold,s*.016,y,0,.021,.0023,24).rotation.y=Math.PI/2
     ball(W,iron,s*.017,y,0,.004,.02,.02,12)
     for(const d of signs)box(W,brass,s*.021,y,0,.002,d>0?.027:.005,d>0?.005:.027)
    }
   }
  }
  const a=.077,b=L-a
  if(short||long&&!eastern||fine){
   const w=fine?.0105:short?.031:id===13?.032:.028
   const sections=short?[[0,.947],[.113,.91],[.42,.83],[.609,.899],[.718,.895],[.778,.86],[.912,.347],[1,.008]]:
    [[0,1],[.065,.968],[.18,.915],[.327,.829],[.514,.721],[.73,.601],[.856,.467],[.952,.187],[1,.009]]
   blade(sections.map(([q,t])=>[a+b*q,-w*t,w*t,(fine?.0065:.0103)*(1-q*.47)*Math.sqrt(Math.min(1,.002+(1-q)*14))]),[iron,steel,edge],true)
  }else{
   const [w,bend]=({1:[.018,.043],4:[.019,.096],8:[.0185,.137],12:[.018,.188],14:[.0195,.091],15:[.018,.094],19:[.023,.064]})[id]
   const rows=[]
   for(let i=0;i<=40;i++){
    const q=i/40,curl=-bend*(id===15?q*q*q*1.5-q*.50:q*q*(.69+q*.31))
    const flare=1+(id===14?.426:id===19?.75:id===8?.125:0)*q*q
    const tip=id===1?.926:id===19?.821:.875,u=Math.max(0,(q-tip)/(1-tip))
    const taper=Math.max(.003,1-(id===1?.57*u+.43*u*u:id===19?u**2.7:u**1.42))
    const half=w*flare*(1-.177*q),spine=curl-half*(.95-.82*u**3)
    rows.push([a+q*b,spine,spine+2*half*taper,.0097*(1-.25*q)*Math.sqrt(taper)])
   }
   blade(rows)
  }
 }
 function axe(){
  const y=L-.09
  form(W,wood,[[-.185,.023,.030,0,-.016],[-.156,.022,.024,0,-.009],[.066,.018,.022],[y-.094,.019,.026,0,-.007],[y+.06,.023,.027]])
  handle(-.13,.110,.0178)
  lash(.289,y-.055,.026,wrap,9,bronze)
  bind(-.172,.029,.017,iron);bind(-.181,.028,.005,bronze)
  bind(y+.062,.031,.011,iron)
  for(const s of signs){
   const p=(w,b)=>[s*.028,y+b,w]
   patch(W,iron,[[p(-.018,-.041),p(.018,-.041)],[p(-.012,-.121),p(.012,-.121)],[p(-.001,-.187),p(.001,-.187)]])
   for(const t of [-.146,-.105,-.064])
    ball(W,brass,s*.029,y+t,0,.003,.006,.006,7)
  }
  // Broad bearded head. The blade fans outward from the socket to a bright bevel.
  const shape=[[-.083,y-.037,y+.041,.032],[-.036,y-.043,y+.047,.034],[-.026,y-.055,y+.056,.037],[.025,y-.057,y+.052,.037],
   [.048,y-.048,y+.047,.034],[.082,y-.04,y+.047,.025],[.104,y-.047,y+.05,.022],[.125,y-.065,y+.055,.019],[.137,y-.092,y+.06,.017],[.14,y-.139,y+.062,.016],[.144,y-.167,y+.063,.015],
   [.160,y-.17,y+.070,.014],[.181,y-.176,y+.080,.013],[.194,y-.18,L,.011]]
  for(const s of signs){
   const face=([z,lo,hi,h],d)=>[s*(h-.004*Math.abs(d)**8),d>=0?hi-(1-d)*.018:lo+(1+d)*.018,z]
   const pane=(d,e,m)=>patch(W,m,shape.map(c=>[face(c,d),face(c,e)]),s>0)
   pane(-1,-.76,steel);pane(-.76,-.67,bronze);pane(-.67,.67,iron);pane(.67,.76,bronze);pane(.76,1,steel)
   patch(W,steel,shape.map(([z,lo,hi,h])=>[[h-.004,s>0?hi:lo,z],[-h+.004,s>0?hi:lo,z]]),s>0)
   const curve=Array.from({length:31},(_,j)=>{
    const q=j/30,k=Math.sin(q*Math.PI)
    return [[s*.011,y-.18+.27*q,.194],[s*.008,y-.18+.27*q,.201+.011*k],[s*.0008,y-.18+.27*q,.212+.024*k]]
   })
   patch(W,steel,curve.map(c=>c.slice(0,2)),s<0)
   patch(W,edge,curve.map(c=>c.slice(1)),s<0)
   for(const d of signs){
    const bands=Array.from({length:60},(_,k)=>{
      const q=k/59,z=.028+.158*q,t=Math.PI*3*q,h=y+.003-.051*q**4+(.022+.049*q**4)*d*Math.sin(t)
      const i=shape.findIndex(item=>item[0]>z),a=shape[i-1],b=shape[i]
      const x=a[3]+(b[3]-a[3])*(z-a[0])/(b[0]-a[0])+.0012+.00055*d*Math.cos(t)
      return [[s*x,h-.003,z],[s*x,h+.003,z]]
    })
    patch(W,d>0?bronze:brass,bands,s>0)
   }
   for(let j=0;j<3;j++){
    const z=.054+j*.052,x=[.033,.022,.015][j]
    ball(W,bronze,x*s,y+.002-.05*(j/2)**4, z,.0025,.008,.008,8)
   }
   ring(W,gold,s*.037,y,0,.021,.0036,18).rotation.y=Math.PI/2
   ball(W,bronze,s*.038,y,0,.006,.014,.014,10)
   ball(W,brass,s*.044,y,0,.003,.006,.006,7)
  }
  box(W,steel,0,y,-.084,.065,.088,.014)
 }
 function macuahuitl(){
  handle(-.135,.094)
  ball(W,wood,0,-.151,0,.037,.027,.037)
  bind(.1,.044,.026,bronze)
  box(W,wood,0,.407,0,.046,.615,.109)
  for(const s of signs){
   box(W,wrap,.023*s,.411,0,.005,.599,.069)
   box(W,bronze,.026*s,.41,0,.004,.578,.009)
   for(let j=0;j<9;j++){
    const y=.139+j*.065
    ball(W,inlay,s*.027,y,0,.004,.006,.006,7)
    const z=.059*s
    box(W,obsidian,0,y,z,.026,.058,.035)
    const k=group(W,0,y,z+.015*s)
    k.rotation.x=s*Math.PI/2
    const tip=.017+.003*Math.sin(j)
    form(k,obsidian,[[0,.014,.03],[.011,.009,.026],[tip,.002,.021]],6)
    for(const t of signs)patch(k,obsidian,Array.from({length:10},(_,i)=>{
      const f=i/9,ridge=.005*Math.sin(f*twopi*3.6)
      return [[.013*t,.002,.052*f-.026],[t*(.007+ridge),.012,.047*f-.023],[.001*t,tip+.0013*Math.cos(i),.046*f-.023]]
    }),t<0)
   }
   for(const u of signs)box(W,bronze,s*.024,.416,.045*u,.004,.58,.005)
  }
  for(let j=0;j<5;j++)bind(.134+j*.018,.028,.01,j%2?gold:P.trim)
 }
 function taiaha(){
  const red=stock(12,'#862d21',.05,.47)
  form(W,red,[[-.46,.023,.048],[-.434,.025,.061],[-.29,.026,.052],[-.082,.017,.019],[.62,.017,.020],[.777,.035,.038],
   [.813,.042,.054],[.887,.034,.045],[.924,.027,.038],[1,.02,.036],[1.056,.012,.023],[L,.003,.004]])
  for(const y of [-.093,.11,.664,.682,.70,.722,.761,.91,.925])bind(y,y>.64?.037:.025,.009,bronze)
  for(const s of signs){
   for(let j=0;j<3;j++){
    const x=.015*(j-1)
    rod(W,crimson,[x,.722,s*.024],[x,.54+.032*j,s*(.073+.016*j)],.009,.023,8)
   }
   ball(W,dark,s*.041,.834,0,.006,.024,.03)
   ball(W,birch,s*.047,.834,0,.004,.015,.019)
   ball(W,dark,s*.052,.834,0,.004,.008,.008)
   for(const side of signs){
    const spiral=Array.from({length:24},(_,i)=>{
      const q=i/23,a=q*twopi*1.48,r=.020*(1-.89*q)
      const h=.852+r*Math.cos(a),z=(.029+r*Math.sin(a))*side
      return [s*(.037-.007*q),h,z]
    })
    strip(W,birch,spiral,.00172,4)
   }
   for(let i=0;i<4;i++)for(const u of signs){
    const y=.943+.024*i,x=s*(.028-i*.003)
    rod(W,bronze,[x,y,0],[x*.78,y+.017,.026*u],.004,.004,6)
   }
  }
 }
 function naginata(){
  const lacquer=mat('#67292a',.12,.39)
  cyl(W,lacquer,0,.174,0,.016,.017,1.285,18)
  bind(-.456,.025,.065,bronze);bind(-.418,.026,.018,gold)
  for(const y of [-.132,.116,.646,.674,.782,.811])bind(y,.024,.012,gold)
  lash(.685,.788,.024,dark,7,gold)
  bind(.82,.034,.025,bronze)
  for(let i=-1;i<=1;i++)rod(W,crimson,[.018,.69,.012],[i*.019,.524,.102+.02*i],.006,.017)
  blade([[.826,-.019,.022,.01],[.889,-.023,.028,.011],[.999,-.034,.027,.01],[1.1,-.053,.012,.009],
   [1.173,-.082,-.022,.008],[1.244,-.127,-.086,.007],[1.278,-.156,-.135,.004],[L,-.182,-.181,.001]])
 }
 function archery(){
  const mongol=id===4,limb=mongol?wood:stock(12,'#704021',.04,.55)
  const coords=mongol?[[.05,0,.025],[.104,.012,.029],[.169,.019,.028],[.24,.001,.025],[.32,-.046,.022],[.411,-.125,.019],[.474,-.178,.016],[.517,-.2,.015],[.555,-.196,.014],[L,bow[2],.009]]:
   [[.05,0,.024],[.15,-.003,.022],[.331,-.029,.021],[.47,-.075,.018],[.563,-.126,.015],[.642,-.179,.014],[.68,-.197,.012],[L,bow[2],.008]]
  for(const s of signs){
   const rows=coords.map(([y,z,r])=>[y*s,r*.84,r,0,z])
   form(W,limb,s>0?rows:rows.reverse(),12)
   for(const d of signs)strip(W,mongol?gold:birch,coords.map(([y,z,r])=>[d*r*.82,y*s,z]),.0036,5)
   for(let j=1;j<coords.length;j++){
    if(j!==1&&j!==coords.length-1&&j!==coords.length-3)continue
    const [y,z,r]=coords[j],[yp,zp]=coords[j-1],q=j===coords.length-1?.65:.22
    const point=u=>[0,s*(y+(yp-y)*u),z+(zp-z)*u]
    rod(W,gold,point(q),point(0),r+.004,r+.0025)
    rod(W,wrap,point(q+.15),point(q),r+.006,r+.005)
    for(const t of [.18,.43,.78])rod(W,brass,point(q*t+.021),point(q*t),r+.0047,r+.0047,7)
   }
   ball(W,brass,0,L*s,bow[2],.012,.012,.012,9)
  }
  lash(-.069,.069,.0176,wrap,8,bronze)
  for(const s of signs)bind(s*.075,.028,.014,gold)
 }
 // Worn carbine, sight glass and protective ribbed casing.
 function carbine(){
  const shell=stock(13,'#454642',.38,.57),steelBlue=stock(13,'#22282b',.44,.48),glass=mat('#528c91',.54,.18)
  // Chamfered receiver and stock, with flat normals on the milled shoulders.
  function casing(m,x,y,z,w,h,d,rot=0){
   const bevel=Math.min(w,h,d)*.14,g=group(W,x,y,z)
   g.rotation.x=rot
   const line=(v,b)=>{const X=w/2-b,Y=h/2-b,t=bevel*.64
    return [[-X,-Y+t,v],[-X+t,-Y,v],[X-t,-Y,v],[X,-Y+t,v],[X,Y-t,v],[X-t,Y,v],[-X+t,Y,v],[-X,Y-t,v]]}
   const v=d/2,sh=[line(-v,bevel*.55),line(-v+bevel,0),line(v-bevel,0),line(v,bevel*.55)]
   for(let j=0;j<8;j++){
    const k=(j+1)%8
    patch(g,m,sh.map(a=>[a[j],a[k]]),true)
    for(const s of signs){const a=sh[s>0?3:0];patch(g,m,[[a[j],a[k]],[[0,0,v*s],[0,0,v*s]]],s>0)}
   }
  }
  // A relieved lower frame leaves a clean aperture for the wrapped
  // trigger hand. The leading palm seats around the narrow fore-end.
  casing(dark,0,.084,.081,.059,.078,.253)
  casing(shell,0,.084,.336,.051,.052,.278)
  casing(iron,0,.114,.099,.043,.011,.208)
  casing(dark,0,.134,.103,.044,.026,.075)
  casing(dark,0,.034,.125,.053,.069,.086,-.12)
  casing(steelBlue,0,-.038,.134,.039,.146,.067,-.203)
  casing(dark,0,-.106,.148,.047,.017,.073,-.203)
  casing(dark,0,-.006,0,.034,.128,.041,.182)
  casing(steelBlue,0,-.063,-.010,.037,.012,.045,.182)
  casing(shell,0,.084,-.15,.046,.057,.155)
  casing(dark,0,.069,-.222,.048,.104,.034,-.051)
  strip(W,steelBlue,[[0,.05,.021],[0,.009,.039],[0,.009,.065],[0,.026,.084],[0,.05,.085]],.0033,8)
  strip(W,iron,[[0,.043,.046],[0,.027,.041],[0,.022,.047]],.0035,8)
  rod(W,steelBlue,[0,.024,-.222],[0,.067,-.083],.014,.011,10)
  rod(W,steelBlue,[0,.084,-.111],[0,.084,-.029],.017,.017,14)
  for(let i=0;i<4;i++)rod(W,iron,[0,.084,.453+.009*i],[0,.084,.459+.009*i],.02,.02,12)
  rod(W,dark,[0,.084,.451],[0,.084,L],.011,.011,16)
  rod(W,iron,[0,.084,L-.053],[0,.084,L],.017,.017,16)
  for(const s of signs){
   box(W,iron,s*.029,.057,.072,.005,.011,.135)
   box(W,steelBlue,s*.029,.101,.096,.005,.012,.181)
   for(let j=0;j<3;j++){
     const z=.004+.078*j
     rod(W,iron,[s*.029,.073,z],[s*.033,.073,z],.0051,.0041,9)
     box(W,dark,s*.033,.073,z,.001,.001,.006).rotation.x=.54
   }
   for(let i=0;i<7;i++)for(const y of [.075,.091])
    casing(steelBlue,s*.0255,y,.227+.035*i,.002,.009,.024)
   for(let j=0;j<3;j++)box(W,shell,s*.0195,-.043,.115+.019*j,.004,.101,.005).rotation.x=-.203
   for(let j=0;j<3;j++)box(W,dark,s*.0165,.084,.57+.013*j,.001,.008,.006).rotation.x=.3
  }
  for(let i=0;i<15;i++)box(W,dark,0,.123,.002+i*.013,.036,.009,.008)
  rod(W,steelBlue,[0,.158,.059],[0,.158,.146],.024,.024,18)
  rod(W,dark,[0,.158,.135],[0,.158,.156],.027,.027,18)
  for(const d of [.056,.157])rod(W,glass,[0,.158,d-.002],[0,.158,d+.002],.019,.019,18)
  rod(W,dark,[0,.084,L-.007],[0,.084,L+.001],.013,.013,12)
 }
 if([0,7,9,17].includes(id))spear()
 else if(rifle)carbine()
 else if(id===2){
  // Full tang, ribbed grip and a ground bevel on each face.
  cyl(W,dark,0,0,0,.02,.021,.151,16)
  for(let i=-5;i<=5;i++)bind(.012*i,.022,.004,iron)
  bind(-.078,.023,.012,steel)
  box(W,iron,0,.078,0,.03,.013,.084)
  const blade=[[.084,-.021,.022,.006],[.115,-.021,.022,.006],
    [.211,-.021,.021,.005],[.252,-.008,.016,.004],[.289,.003,.003,0]]
  for(const sign of signs){
   const rows=blade.map(([y,a,b,x])=>[[0,y,a],[x*sign,y,a+.15*(b-a)],[x*sign,y,b-.28*(b-a)],[0,y,b]])
   for(let i=0;i<3;i++)patch(W,[steel,iron,edge][i],rows.map(row=>row.slice(i,i+2)),sign<0)
  }
 }
 else if(id===3)axe()
 else if(bow)archery()
 else if(id===10)macuahuitl()
 else if(id===11)taiaha()
 else if(id===18)naginata()
 else sword()

 function shieldGrip(){
  // The hand stays centered on this bar as the shield turns with the arm.
  const leather=stock(4,'#4d2c20',.015,.66)
  rod(S,leather,[0,-.086,-.119],[0,.086,-.119],.015,.015,14)
  const braid=Array.from({length:97},(_,j)=>{
   const a=j*twopi/12,y=-.067+.134*j/96
   const p=(d,r)=>[r*Math.sin(a),y+d,r*Math.cos(a)-.119]
   return [p(-.005,.014),p(-.002,.0165),p(.004,.017),p(.007,.015)]
  })
  patch(S,wrap,braid)
  for(const s of signs){
   const plate=id===7?wood:iron
   strip(S,plate,[[0,.077*s,-.119],[0,.089*s,-.113],[0,.098*s,-.096],[0,.106*s,-.054],[0,.114*s,-.018]],.011,10)
   rod(S,bronze,[0,.067*s,-.119],[0,.081*s,-.119],.017,.017,14)
   rod(S,plate,[0,.114*s,-.031],[0,.114*s,id===7?.038:.008],.012,.013,12)
   for(const x of signs){
    strip(S,plate,[[0,.104*s,-.061],[.031*x,.122*s,-.052],[.049*x,.137*s,-.033],[.062*x,.145*s,id===7?.03:0]],.0063,7)
    ball(S,bronze,.057*x,.141*s,-.048,.009,.009,.006,8)
   }
  }
 }
 function disc(){
  const sparta=id===0,viking=id===3,r=sparta?.41:viking?.39:id===17?.31:id===4?.265:.242
  const base=sparta?bronze:viking?enamel:id===17?wrap:id===4?wood:dark,rim=viking?steel:gold
  const slope=sparta?.059:viking?.008:.043,height=radius=>slope*(1-radius*radius/(r*r))
  const xy=(radius,a,dz=0)=>[radius*Math.cos(a),radius*Math.sin(a),height(radius)+dz]
  const cap=group(S);cap.rotation.x=Math.PI/2
  cyl(cap,wrap,0,-.025,0,r,r-.003,.046,48)
  const rings=[.00001,.10,.19,.28,.37,.46,.55,.64,.73,.82,.91,1]
  function panel(start,end,material,n,dz){
   const rows=rings.map(k=>Array.from({length:n+1},(_,i)=>xy(k*r,start+(end-start)*i/n,dz)))
   patch(S,material,rows)
  }
  if(viking){
   // Carvel-set linden boards, iron rim, narrow chamfered seams and aged paint.
   const face=['#284250','#204051','#2d4851','#273b49','#284956'].map(c=>stock(12,c,.02,.66)),
    back=['#875635','#694128','#745332','#906443'].map(c=>stock(12,c,.01,.73)),
    pale=stock(12,'#d4bc8e',.02,.69),fade=stock(12,'#b19260',.02,.75)
   for(let i=0;i<10;i++){
    const lo=-.39+.078*i+.001,hi=lo+.076
    for(const side of signs){
     const rows=[]
     for(let j=0;j<=10;j++){
      const x=lo+(hi-lo)*j/10,len=Math.sqrt(r*r-x*x)
      rows.push(Array.from({length:9},(_,k)=>{
       const y=len*(k/4-1)
       return [x,y,side>0?height(Math.hypot(x,y)):-.049]
      }))
     }
     patch(S,side>0?face[(i*3+i%3)%5]:back[i%4],rows,side<0)
     for(const x of [lo,hi]){
      const h=Math.sqrt(r*r-x*x)
      patch(S,side>0?fade:wood,Array.from({length:10},(_,k)=>{
       const y=h*(k/4.5-1),z=side>0?height(Math.hypot(x,y)):-.049
       return [[x,y,z],[x+(x===lo?-.001:.001),y,z-.002*side]]
      }),side*(x===lo?1:-1)<0)
     }
    }
   }
   // Opposed ravens laid out in the plane of the shallow dish.
   const stamp=(s,pts,m=pale,dz=.0026)=>{
    const p=([x,y])=>[x*s,y*s,height(Math.hypot(x,y))+dz]
    patch(S,m,pts.map(([x,y,v,w])=>[p([x,y]),p([v,w])]))
   }
   for(const s of signs){
    stamp(s,[[-.086,.209,-.086,.21],[-.015,.207,-.028,.23],[.021,.162,.001,.247],[.078,.128,.062,.242],[.12,.083,.102,.207],[.15,.012,.209,.136],[.158,-.054,.248,.028],[.147,-.117,.266,-.083],[.113,-.181,.244,-.16],[.06,-.228,.198,-.214]],pale,.004)
    stamp(s,[[-.203,.093,-.203,.093],[-.129,.13,-.189,.157],[-.057,.106,-.123,.194],[.006,.122,-.015,.165],[.113,.134,.045,.176]],fade)
    for(let i=0;i<5;i++){
     const x=.055+i*.038
     stamp(s,[[x,-.202+i*.024,x+.036,-.198+i*.023],[x-.062,-.274+i*.016,x+.001,-.236+i*.022],[x-.095,-.301+i*.006,x-.093,-.302+i*.006]],i%2?pale:fade)
     const y=.165-i*.048
     stamp(s,[[.115,y,.115,y],[.156,y-.028,.186,y-.021],[.182,y-.061,.22,y-.082],[.18,y-.076,.218,y-.09]],face[1],.005)
    }
    stamp(s,[[-.025,.222,-.009,.227],[.001,.209,.022,.223],[.029,.215,.027,.219]],dark,.006)
    stamp(s,[[.003,.218,.009,.223],[.011,.212,.014,.218]],gold,.007)
   }
   // Interlocking strands cross at alternating heights around the outer binding.
   for(const d of signs){
    patch(S,d>0?bronze:fade,Array.from({length:193},(_,i)=>{
     const a=i*twopi/192,t=a*16,z=.0035+.001*d*Math.cos(t),w=.329+.014*d*Math.sin(t)
     return [xy(w-.003,a,z),xy(w+.003,a,z)]
    }))
   }
   for(let i=0;i<83;i++){
    const a=i*2.3996,q=.119+.247*((i*53)%83)/83,[x,y,z]=xy(q,a,.0072),u=.004+.057*(.5+.5*Math.sin(i*7.73))
    if(Math.hypot(x,y-u)>.334)continue
    const lean=i%4?.002:.033
    patch(S,i%3?face[i%5]:back[i%4],[[[x,y,z],[x+.001,y,z]],[[x-lean*.4-.001,y-.4*u,z],[x-lean*.4+.002,y-.4*u,z]],[[x-lean,y-u,z],[x-lean+.0001,y-u,z]]])
   }
   ring(S,bronze,0,0,height(.307),.307,.0024,68)
   ring(S,iron,0,0,-.049,.376,.009,48)
  }else panel(0,twopi,base,84,0)
  // Bent metal over a wooden core. The narrow rolled edge has distinct
  // front bevel, rounded nose and rear return visible across the arena.
  const band=(m,coords)=>patch(S,m,Array.from({length:97},(_,j)=>coords.map(([u,z])=>[u*Math.cos(twopi*j/96),u*Math.sin(twopi*j/96),z])))
  band(viking?iron:bronze,[[r-.046,-.0489],[r-.015,-.050],[r-.003,-.049],[r+.003,-.044],[r+.004,-.011],[r+.003,.001],[r-.002,.005],[r-.016,.0055],[r-.029,.003]])
  band(rim,[[r+.003,-.041],[r+.0049,-.036],[r+.0055,-.032],[r+.004,-.026]])
  band(viking?steel:gold,[[r+.003,-.007],[r+.006,-.003],[r+.004,.003],[r,.007],[r-.005,.007],[r-.009,.005]])
  ring(S,bronze,0,0,-.049,r-.022,.003,72)
  if(viking)for(let k=0;k<12;k++){
   const a=k*twopi/12
   for(const f of [-.025,0,.025]){
    strip(S,wrap,[[r-.024,.006],[r,.009],[r+.008,.002],[r+.007,-.039],[r,-.051],[r-.031,-.051]].map(([d,z])=>[d*Math.cos(a+f),d*Math.sin(a+f),z]),.0027,5)
   }
  }
  for(const s of signs){
   const y=s*r*.49
   box(S,viking?wood:wrap,0,y,-.052,1.55*r,.053,.013)
   for(const d of signs)ball(S,bronze,d*r*.69,y,-.061,.007,.007,.0036,6)
  }
  ring(S,viking?iron:gold,0,0,height(r*.904)+.0015,r*.904,.0048,76)
  const count=sparta?32:viking?24:16
  for(let i=0;i<count;i++){
   const a=(i+.5)*twopi/count,[x,y,z]=xy(.949*r,a)
   ring(S,viking?iron:bronze,x,y,.004,.009,.002,10)
   ball(S,viking?steel:brass,x,y,.005,.0067,.0067,.0057,8)
   ball(S,bronze,x,y,-.05,.0054,.0054,.0032,7)
   if(sparta){
    const b=twopi/count,u=.771*r,v=.876*r
    const path=[[u,a],[u,a+b*.21],[v,a+b*.21],[v,a+b*.84],[u+.012,a+b*.84],[u+.012,a+b*.47],[v-.012,a+b*.47]]
    strip(S,gold,path.map(([q,t])=>xy(q,t,.001)),.0034,5)
   }
  }
  if(sparta){
   ring(S,gold,0,0,height(r*.738),r*.738,.0045,76)
   ring(S,bronze,0,0,height(r*.713),r*.713,.0025,76)
   // Chamfered enamel lambda in a narrow recessed bronze keyway.
   for(const s of signs){
    const ridge=(u,k)=>Array.from({length:27},(_,i)=>{
     const v=i/26,y=-.182+v*.389,x=.186*(1-v)+u*(.028+.005*(1-v))
     const xx=s*Math.max(0,x)
     return [xx,y+u*.047*v**9,height(Math.hypot(xx,y))+.003+k]
    })
    for(const [u,v,k,t,m] of [[-1.16,-1,.001,.004,gold],[-1,-.86,.004,.007,bronze],[-.86,.86,.007,.007,crimson],[.86,1,.007,.004,bronze],[1,1.16,.004,.001,gold]]){
      const a=ridge(u,k),b=ridge(v,t)
      patch(S,m,a.map((pt,i)=>[pt,b[i]]),s>0)
    }
   }
   // Fine patina and blade scuffs break up the circular reflections.
   for(let i=0;i<54;i++){
    const a=i*2.39996,r0=.066+.203*((i*31)%57)/57,d=.007+.019*(1+Math.cos(7*i))
    const [x,y]=xy(r0,a)
    if(Math.abs(Math.abs(x)-.49*(.204-y))<.033)continue
    const p=(u,v)=>{let X=x+u*.49+v,Y=y-u;return [X,Y,height(Math.hypot(X,Y))+.001]}
    patch(S,i%3?bronze:gold,[[p(0,0),p(0,.0001)],[p(d*.4,-.0009),p(d*.4,.001)],[p(d,0),p(d,.0001)]])
   }
  }else{
   const rBoss=viking?.084:.035
   ring(S,rim,0,0,slope,rBoss+.016,.012,30)
   if(viking){
    ring(S,bronze,0,0,slope+.007,rBoss+.005,.006,40)
    ring(S,iron,0,0,slope+.004,rBoss+.036,.006,40)
    ring(S,bronze,0,0,slope+.064,.053,.0034,36)
    ring(S,bronze,0,0,slope+.078,.026,.0026,28)
    ball(S,brass,0,0,slope+.081,.012,.012,.006,10)
   }
   ball(S,viking?iron:gold,0,0,slope,rBoss,rBoss,rBoss*.97,18)
   for(let i=0;i<8;i++){
    const [x,y,z]=xy(rBoss+.017,i*twopi/8,.011)
    ball(S,brass,x,y,z,.007,.007,.007,7)
   }
   if(!viking){
    ring(S,gold,0,0,height(r*.73),r*.73,.004,56)
    ring(S,bronze,0,0,height(r*.695),r*.695,.0023,56)
    for(let i=0;i<4;i++){
     const [x,y,z]=xy(.112,(i+.5)*twopi/4)
     ball(S,bronze,x,y,z,.042,.042,.014)
     ball(S,brass,x,y,z+.012,.032,.032,.019)
     ring(S,gold,x,y,z+.011,.035,.0027,28)
     ring(S,bronze,x,y,z+.028,.016,.0023,18)
     ball(S,bronze,x,y,z+.030,.009,.009,.005,9)
    }
    for(let j=0;j<20;j++){
     const a=twopi*j/20
     for(const d of signs){
      const leaf=Array.from({length:11},(_,k)=>{
       const u=k/10,v=.179+.03*u,t=a+d*.099*Math.sin(Math.PI*u)
       return [xy(v,t-.007,.0012),xy(v,t+.007,.0012)]
      })
      patch(S,d<0?gold:bronze,leaf)
     }
    }
   }
  }
  shieldGrip()
 }
 function scutum(){
  const f=(x,y,d=0)=>[x,y,.035-1.12*x*x+d]
  const w=y=>.267-.027*(1-Math.sqrt(1-Math.max(0,(Math.abs(y)-.442)/.031)**2))
  const ys=[-.473,-.47,-.463,-.452,-.442,-.31,-.15,0,.15,.31,.442,.452,.463,.47,.473]
  const side=(m,d)=>patch(S,m,ys.map(y=>Array.from({length:33},(_,k)=>f((k/16-1)*w(y),y,d))),d===0)
  side(crimson,0);side(wood,-.024)
  // Laminated scutum. Turned corners, slatted inner back and bronze bindings.
  for(let j=-4;j<=4;j++){
   const x=j*.049
   strip(S,wrap,[f(x,-.462,-.025),f(x,.462,-.025)],.0017,5)
  }
  for(const sy of signs){
   const across=(y,d=0)=>Array.from({length:23},(_,k)=>f((k/11-1)*w(y),sy*y,d))
   strip(S,bronze,across(.472,-.012),.0145,8)
   strip(S,gold,across(.464,.001),.0044,6)
   strip(S,gold,across(.435,.002),.0028,5)
   strip(S,bronze,ys.map(y=>f(sy*w(y),y,-.012)),.0148,8)
   strip(S,gold,ys.map(y=>f(sy*(w(y)-.009),y,.001)),.0044,6)
   strip(S,gold,ys.map(y=>f(sy*(w(y)-.032),y,.002)),.0032,5)
   strip(S,wrap,across(.228,-.025),.009,6)
   for(const sx of signs){
    // Wing quills taper individually across the convex field.
    for(let j=0;j<8;j++){
     const root=.027+j*.017,tip=.052+.023*j,h=.386-.031*j
     const lane=(v,offset)=>f(sx*(root+(tip-root)*(2*v-v*v)+offset),sy*(.071+.045*Math.cos(j*.21)+v*(h-.071)),.004)
     const flare=(v,d)=>.016*d*(.42+.68*Math.sin(Math.PI*v))*(1-.99*v**5)
     const pass=(a,b)=>Array.from({length:14},(_,i)=>{
      const v=i/13
      return [lane(v,flare(v,a)),lane(v,flare(v,b))]
     })
     patch(S,brass,pass(-1,0),sx*sy>0);patch(S,gold,pass(0,1),sx*sy>0)
    }
    for(let j=0;j<7;j++)ball(S,brass,...f(.248*sx,sy*(j*.063+.035),.002),.005,.005,.004,7)
    for(let j=0;j<4;j++)ball(S,brass,...f((.035+j*.057)*sx,sy*.45,.002),.005,.005,.004,7)
    const points=[[.097,.026],[.145,.047],[.129,.027],[.182,.043],[.171,.024],[.223,.022]]
    strip(S,gold,points.map(([x,y])=>f(sx*x,sy*y,.004)),.006,5)
   }
  }
  box(S,bronze,0,0,.030,.181,.181,.027)
  for(const a of signs)for(const b of signs)ball(S,brass,a*.078,b*.078,.044,.005,.005,.004,7)
  ring(S,gold,0,0,.046,.079,.006,40)
  ring(S,iron,0,0,.051,.069,.004,40)
  ball(S,bronze,0,0,.05,.069,.069,.061,22)
  ring(S,gold,0,0,.106,.027,.0034,24)
  ball(S,brass,0,0,.111,.012,.012,.005,9)
  shieldGrip()
 }
 function hideShield(){
  const w=y=>.221*(1-(y/.535)**2)**.81,f=(u,y,d=0)=>[w(y)*u,y,.036*(1-u*u)+d]
  const hide=stock(8,'#cba97d',.01,.86),patches=stock(8,'#37261f',.01,.91)
  const ys=Array.from({length:29},(_,i)=>(i-14)*.038)
  const surface=d=>ys.map(y=>[-1,-.5,0,.5,1].map(x=>f(x,y,d)))
  patch(S,hide,surface(0),true);patch(S,wrap,surface(-.017))
  rod(S,wood,[0,-.62,.041],[0,.64,.041],.013,.011,13)
  for(const s of signs)for(let k=0;k<8;k++){
   const y=s*(.539+k*.0067)
   rod(S,k%3?wrap:birch,[0,y,.041],[0,y+.0051*s,.041],.015,.015,8)
  }
  for(const s of signs){
   strip(S,birch,ys.filter((y,j)=>j%2===0).map(y=>f(s,y,-.007)),.012)
   for(let k=0;k<2;k++){
    const rows=Array.from({length:12},(_,j)=>{
     const y=-.397+.42*k+.028*j+(s===1?.035:0),a=Math.sin(j*Math.PI/11)**.38
     return [f(s*(.45-a*(.28+.094*Math.cos(j+k))),y,.006),f(s*(.45+a*(.38+.078*Math.sin(j*4))),y,.006)]
    })
    patch(S,patches,rows,s>0)
   }
   for(let j=0;j<17;j++){
    const y=(j-8)*.049
    const p=f(s*.34,y+.004,.003)
    strip(S,j%2?birch:wrap,[[0,y,.056],[s*.017,y,.054],p,[p[0],p[1]+.009,.011]],.006,7)
    ball(S,wrap,p[0],p[1],p[2],.008,.009,.0035,7)
   }
  }
  shieldGrip()
 }
 if([0,3,4,8,17].includes(id))disc()
 else if(id===6)scutum()
 else if(id===7)hideShield()
 // Character-local collision proxies. Each entry [x,y,z,radius] belongs to
 // the rigid weapon, including the butt and any extended crossguard.
 const hull=[]
 function lineHull(a,b,r=.026){
  const n=Math.ceil(Math.hypot(...b.map((v,j)=>v-a[j]))/.065)
  for(let i=0;i<=n;i++)hull.push([...a.map((v,j)=>v+(b[j]-v)*i/n),r])
 }
 let tip=[0,L,0],back=[0,-.146,0]
 if(bow){
  for(const s of signs){
   lineHull([0,0,0],[0,.31*s,-.035])
   lineHull([0,.31*s,-.035],[0,L*s,bow[2]])
  }
 }else if(rifle){
  lineHull([0,.084,-.226],[0,.084,.44],.055)
  lineHull([0,-.01,0],[0,-.06,0],.026)
  lineHull([0,.084,.44],[0,.084,L],.022)
  lineHull([0,.145,.064],[0,.145,.164],.035)
  lineHull([0,-.115,.142],[0,.021,.110],.041)
  tip=[0,.084,L]
 }else{
  const bottom=({0:-.50,1:-.244,2:-.084,3:-.185,5:-.293,6:-.158,7:-.35,8:-.131,9:-.882,11:-.46,13:-.293,16:-.141,17:-.53,18:-.489})[id]??-.173
  back=[0,bottom,0]
  lineHull([0,bottom,0],[0,0,0],id===11?.06:.033)
  const curve=({1:.047,4:.102,8:.144,12:.205,14:.101,15:.095,18:.182,19:.074})[id]||0
  const n=Math.ceil(L/.055)
  for(let i=1;i<=n;i++){
   const t=i/n,y=t*L,q=id===18?Math.max(0,(y-.826)/(L-.826)):Math.max(0,(y-.095)/(L-.095))
   const curl=-curve*(id===15?q*q*q*1.5-q*.5:id===18?q*q:q*q*(.69+q*.31))
   hull.push([0,y,curl,id===10?.09:id===11&&t>.48?.08:id===18&&q===0?.03:id===16?.022:.045])
  }
  tip=[0,L,-curve]
  if(id===3){
   lineHull([0,.55,-.091],[0,.55,.217],.053)
   lineHull([0,.36,.203],[0,.62,.203],.035)
   tip=[0,.578,.225]
  }
  const bar=({1:.075,5:.149,8:.105,12:.104,13:.242,14:.076,16:.172})[id]
  if(id===16||id===8)lineHull([-.01,.053,.102],[-.035,-.036,.069],.024)
  if(id===16)hull.push([0,.109,0,.105])
  if(id===14)lineHull([-.031,-.13,.015],[-.115,-.19,.034],.043)
  if(bar){
   const h=id===13?.15:.092
   lineHull([0,h,-bar],[0,h,bar],id===16?.045:.033)
  }
 }
 const shieldRadius=({0:.429,3:.41,6:.298,7:.24,4:.285,8:.262,17:.33})[id]||0
 return {length:L,grip,bow,hull,tip,back,shieldRadius,handle:[0,0,-.119]}
}
