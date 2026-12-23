// Skin is swept over sections of each bone. The adjoining rings are brought
// into the same moving hinge plane in tickMuscle. Rigid shells remain separate.
function buildRawRig(H,id){
 const {T,group,mesh,ball,box,rod,cyl,ring,form,strip,mat,batch}=H,P=warriorTheme(id)
 const root=group(),bone=()=>group(root),chest=bone(),waist=bone(),head=bone(),weapon=bone(),shield=bone()
 const shoulders=[bone(),bone()],cape=bone()
 const M=mat(P.metal,.66,.33),G=mat(P.gold,.75,.33),S=mat(P.steel,.65,.32),L=mat(P.leather,.08,.66)
 const C=mat(P.cloth,.01,.83),D=mat(P.dark,.1,.58),B=mat(P.skin,.02,.65),fem=id>=18
 const uncovered=[0,7,10,11,17,19].includes(id),bare=[7,11].includes(id)
 const skinLeg=[0,6,7,10,11,13,17,19].includes(id),greaves=[0,1,5,6,8,9,14,18].includes(id)
 const build=[1.08,1,.98,1.10,.98,1.06,1.04,1.07,1.02,1.02,1.07,1.09,1.0,1.11,1.02,.99,.94,1.02,.90,.96][id]
 const tau=2*Math.PI,unit=x=>Math.min(1,Math.max(0,x)),bell=x=>Math.exp(-x*x)
 const mail=[3,5,8,9].includes(id),lacquer=[1,14,18].includes(id)
 const bronze=mat('#9f6732',.64,.43),edging=id===2?D:id===18?S:id===5?bronze:G
 function surface(parent,m,tag,rings,n,pos,closed=true){
   const vertex=[],indices=[],color=[]
   for(let j=0;j<rings;j++)for(let i=0;i<n;i++){
    const k=j*n+i,l=j*n+(i+1)%n
    const [x,y,z,v=1,g=v,b=v]=pos(tau*i/n,j/(rings-1),j,i)
    vertex.push(x,y,z);color.push(v,g,b)
    if(j&&(closed||i<n-1))indices.push(k-n,l-n,k,k,l-n,l)
   }
   // Thin, overlapping ends keep the folded inner elbow and knee opaque even
   // when each side of the joint is rotating about a different axis.
   if(tag>0&&tag<5)for(let i=1;i<n-1;i++){
    const last=(rings-1)*n
    indices.push(0,i+1,i,last,last+i,last+i+1)
   }
   const geo=new T.BufferGeometry()
   geo.setAttribute('position',new T.Float32BufferAttribute(vertex,3))
   geo.setAttribute('color',new T.Float32BufferAttribute(color,3))
   geo.setIndex(indices);geo.computeVertexNormals()
   const q=mesh(parent,geo,m);q.userData.muscle=tag
   if(m===B)q.userData.surfaceKind=1
   else if(m===L)q.userData.surfaceKind=4
   else if(m===M||m===S)q.userData.surfaceKind=13
   else if(mail&&tag===1)q.userData.surfaceKind=7
   else if(tag>0&&tag<=4&&m.metalness<.2)q.userData.surfaceKind=5
   return q
 }
 // Interpolate the section radii so that deltoid, biceps and triceps share
 // a continuous silhouette. Distances in the compact profiles are millimeters.
 function flesh(g,m,tag,rows,n,sculpt){
   const rr=[]
   for(let j=0;j<rows.length-1;j++){
    const a=rows[j],b=rows[j+1],l=rows[Math.max(0,j-1)],u=rows[Math.min(rows.length-1,j+2)]
    const gap=b[0]-a[0],step=tag===1||tag===3?6.7:11.6,steps=Math.ceil(gap/step)
    for(let m=0;m<steps;m++){
      const t=m/steps,s=1-t
      const out=[a[0]+gap*t]
      for(let c=1;c<=4;c++){
       const from=a[c]||0,to=b[c]||0
       const v1=(to-(l[c]||0))*gap/(b[0]-l[0]),v2=((u[c]||0)-from)*gap/(u[0]-a[0])
       out.push(from+(to-from)*t*t*(3-2*t)+t*s*(v1*s-v2*t))
      }
      rr.push(out)
    }
   }
   rr.push(rows[rows.length-1])
   return surface(g,m,tag,rr.length,n,(a,v,j,i)=>{
     const [y,w,d,cx=0,cz=0]=rr[j],x=Math.sin(a),z=Math.cos(a)
     const [shape=1,tone=1,warm=0]=sculpt(a,-y,x,z,i,j)
     return [(.001*w*shape)*x+.001*cx,y*.001,(.001*d*shape)*z+.001*cz,tone*(1+warm),tone,tone*(1-.63*warm)]
   })
 }
 // A bunched fold consists of a broad ridge drooping over a narrow
 // compressed valley. Bias the grain towards seam tension and gravity.
 function gather(t){
  return bell(t)-.74*bell((t-.99)/.54)+.18*bell((t-1.63)/.58)
 }
 function pants(a,d,x,z,sign){
  const wave=Math.sin(a*2+id*1.9),s=z*sign
  const outside=unit(.56-.46*s),rear=unit(.47-.75*x),f=id*.63+.48*sign
  const loose=[1,4,8,9,12,15,18].includes(id)?1:[2,3,14,16].includes(id)?.61:.29
  const cut=unit((d-123)/54)*unit((425-d)/69)
  const seam=bell((x+.19+.127*wave-.00061*(d-230))/.099)*outside
  const seam2=bell((x+.263+.127*wave-.00061*(d-230))/.071)*outside
  const flutes=(.54*Math.sin(8*a+f-.009*d)+.29*Math.cos(15*a+.021*d)-.24*Math.sin(5*a+.033*d+2*f))
  const line=(anchor,slant,reach,width)=>gather((d-anchor-slant*x-reach*s-(wave+Math.cos(f+2*a))*6)/width)
  const tension=(.77*line(195,32,-51,20)+.63*line(246,-47,39,16))*(.41+.69*outside)
  const cinch=(.84*line(288,21,-36,19)+.95*line(328,-27,21,14)+line(371,11,8,13))*(.58+.58*rear)
  const strain=(.66+loose*.42)*(.064*tension+.104*cinch)+.053*flutes*(.31+loose)
  const crease=.93+.35*strain+Math.max(-.4,Math.min(.25,strain*2.54))-.31*seam+.23*seam2
  return [cut*(.036+.184*loose+strain+.03*(seam2-seam)),Math.max(.35,crease),cut*.049*rear]
 }
 function band(g,m,y,r,h,zr=r,x=0){
   const middle=form(g,m,[[y-h*.50,r-.003,zr-.003,x],[y-h*.31,r,zr,x],[y+h*.31,r,zr,x],[y+h*.50,r-.003,zr-.003,x]],16)
   return middle
 }
 function studs(g,m,y,r,N,w=.004,cx=0){
   for(let k=0;k<N;k++){const a=tau*k/N
    ball(g,m,cx+Math.sin(a)*r,y,Math.cos(a)*r,w,w,w,6)
   }
 }
 function wideStrap(g,m,y,r,h,x=0){
   band(g,m,y,r,h,r,x)
   for(let sign of [-1,1])band(g,edging,y+h*.36*sign,r+.0016,h*.16,r+.0016,x)
 }
 if(!bare)form(chest,C,[[0,.144,.096],[.12,.137,.094],[.16,.144,.098],[.21,.151,.104],[.26,.162,.107],[.31,.178,.114],[.38,.206,.125],[.46,.204,.106],[.50,.13,.085],[.54,.069,.067]])
 form(waist,skinLeg?L:D,[[-.13,.128,.09],[-.06,.174,.122,0,-.01],[.02,.171,.116],[.11,.146,.105]])
 if(bare){
  // Continuous chest with a tapered lumbar section, serratus slips, latissimus,
  // clavicle, pectoral fold, rectus compartments and a recessed linea alba.
  const guide=[[0,.14,.094],[.10,.144,.103],[.17,.153,.108],[.26,.178,.119],[.34,.202,.129],[.418,.213,.126],[.456,.206,.113],[.48,.176,.10],[.504,.116,.079],[.532,.070,.063]]
  surface(chest,B,5,49,52,(a,v)=>{
   const y=.532*v,s=Math.sin(a),c=Math.cos(a),front=Math.max(0,c),back=Math.max(0,-c)
   const k=guide.findIndex(q=>q[0]>=y),u=guide[Math.max(0,k-1)],b=guide[Math.max(0,k)],f=(y-u[0])/(b[0]-u[0]||1)
   let x=s*(u[1]+f*(b[1]-u[1])),z=c*(u[2]+f*(b[2]-u[2]))
   const ax=Math.abs(x),px=bell((ax-.087)/.082),py=bell((y-.374+.025*s*s)/.061)
   const sternum=bell(x/.013)*bell((y-.279)/.168)
   const abx=bell((ax-.044)/.039),ribs=bell((ax-.127)/.037)*bell((y-.259)/.069)
   const abs=abx*(.86*bell((y-.145)/.028)+bell((y-.21)/.032)+bell((y-.275)/.03))
   const fold=bell((y-.311-.18*ax)/.014)*px,collar=bell((y-.454-.072*ax)/.010)*px
   const gap=bell((y-.174)/.006)+bell((y-.246)/.008)
   z+=front*(.038*px*py+.016*abs-.008*sternum-.004*fold+.006*collar+ribs*(.005+.002*Math.sin(155*y+70*ax)))
   z-=back*(.015*bell((ax-.092)/.086)*bell((y-.355)/.133)-.005*bell(ax/.016))
   const scapula=bell((ax-.136+.27*(y-.389))/.039)*bell((y-.378)/.071)
   const lumbar=bell((ax-.038)/.036)*bell((y-.213)/.117)
   const navel=bell((y-.155)/.008)*bell(x/.009)
   const clavicle=bell((y-.441-.18*ax)/.011)*bell((ax-.083)/.132)
   z+=front*(.004*clavicle-.006*navel)-back*(.008*scapula+.005*lumbar)
   x+=Math.sign(x)*(.009*bell((y-.304)/.067)*s*s+.0025*bell((y-.205)/.03))
   const tone=.96+front*(.105*px*py+.093*abs-.2*sternum-.26*fold-.117*gap*abx+.16*collar-.49*navel+.13*clavicle)-back*(.095+.11*bell(x/.015)-.08*scapula)
   // The ink is part of the skin and follows breathing and attack tension.
   const wrap=id===11&&ax>.06&&y>.296&&y<.45&&x>0
   const phase=Math.hypot(ax-.131,y-.388)+.013*Math.atan2(y-.388,ax-.131)
   const pigment=wrap&&phase>.015&&Math.cos(phase*418)>.06?.44:1
   return [x,y,z,tone*pigment,tone*(.18+.82*pigment),tone*(.17+.83*pigment)]
  })
 }
 // Semispinalis and paired clavicular tendons twist with the head. Flatten
 // the tissue under the jaw and throw the nape back into the trapezius.
 surface(chest,B,6,22,24,(a,v)=>{
   const x=Math.sin(a),z=Math.cos(a),f=fem?.886:1+(build-1)*.36
   const front=Math.max(0,z),rear=Math.max(0,-z),ax=Math.abs(x)
   const side=Math.abs(Math.atan2(x,z)),center=.16+1.16*v+.36*v*v
   const tendon=bell((side-center)/.174)*Math.sin(v*Math.PI)**.7
   const hollow=bell((side-center-.235)/.182)*Math.sin(v*Math.PI)
   const nape=bell((ax-.52)/.29)*rear*bell((v-.48)/.36)
   const trap=(1-v)**4*(.052+.062*rear)
   const throat=front*bell(x/.25)*bell((v-.612)/.093)
   const notch=front*bell(x/.236)*bell((v-.26)/.154)
   const curve=.0078*tendon-.0031*hollow+.006*nape
   const w=.055+.008*(1-v)**2+.003*v**4+trap+curve
   const rz=.057+.036*(1-v)**4+.004*rear+.65*curve+(fem?.0022:.006)*throat-.004*notch
   const y=.435+v*.229
   const shade=.79+.178*tendon+.105*v-.17*v**4-.13*hollow-.12*notch+.073*throat-.16*rear
   return [x*w*f,y,-.006+.011*v+z*rz*f,shade,shade*.974,shade*.938]
 })
 function handShape(g,j){
   makeGrasp10(H,g,id,j,P,build,surface)
 }
 function shoe(g,j){
   const sandals=[0,6,7,10,11,17].includes(id),orient=j?-1:1
   const footMat=sandals?B:id===2||id===1||id===18?D:L
   const soleMat=sandals?L:D
   // Cross sections sweep from heel to toes. The instep rises above the arch.
   const shape=[[-.076,.005,.013,-.029],[-.067,.035,.031,-.026],[-.046,.046,.045,-.017],[-.017,.049,.063,-.002],[.016,.049,.066,.001],[.038,.046,.053,-.007],[.059,.046,.044,-.014],[.086,.052,.034,-.025],[.108,.056,.029,-.034],[.13,.055,.026,-.039],[.153,.049,.022,-.041],[.177,.042,.017,-.042],[.19,.021,.011,-.041],[.194,.003,.004,-.04]]
   const sabaton=[5,14,18].includes(id),rise=id===4||id===15?.023:sandals?.002:.009
   const lift=x=>rise*unit((x-.113)/.082)**2
   // The upper, instep straps and steel scales use a shared last. Bend
   // creases follow the metatarsals. The toe is lifted clear of the floor.
   const last=(u,a,b=0)=>{
     const k=Math.min(12,Math.max(0,u|0)),v=u-k
     const [x,r,h,y]=shape[k].map((p,i)=>p+(shape[k+1][i]-p)*v)
     const c=Math.cos(a),s=Math.sin(a),front=unit((x+.01)/.18)
     const strain=x+.006*orient*s+.005*s*s
     const pinch=sandals?0:(.0032*bell((strain-.115)/.006)+.0026*bell((strain-.094)/.005)-.0019*bell((strain-.104)/.009))*Math.max(0,c)
     const pwr=q=>Math.sign(q)*Math.pow(Math.abs(q),sandals?.95:.78)
     const arch=.009*bell((x-.036)/.036)*Math.max(-s*orient,0)
     const z=(r+b-arch)*pwr(s)-.006*front*orient
     return [x,Math.max(-.065,y+(h+b)*pwr(c)-pinch)+lift(x),z,.88+.12*c-64*pinch]
   }
   surface(g,footMat,0,sandals?31:40,20,(a,v,k)=>last(k/3,a)).userData.surfaceKind=sandals?1:4
   function web(m,u,w,skew,h,span=1.89){
     const edge=(u,a,v)=>last(u+w*v+skew*Math.sin(a),a,h+.002*Math.sin(Math.PI*v))
     const q=surface(g,m,0,6,21,(a,v,k,i)=>{
      const t=span*(i*.1-1)
      const [x,y,z]=edge(u,t,v)
      return [x,y,z,.76+.27*Math.sin(v*Math.PI)+.16*bell((v-.81)/.13)]
     },false)
     q.userData.surfaceKind=m===M||m===S?13:4
     strip(g,m===M?S:m,Array.from({length:11},(_,i)=>edge(u,span*(i*.2-1),1).slice(0,3)),m===M?.0023:.0015,4)
   }
   if(sandals){
    const nail=mat(new T.Color(P.skin).lerp(new T.Color('#e1b398'),.29).getStyle(),.02,.51)
    for(let i=0;i<5;i++){
     const x=.164-.001*i*i,z=orient*(i*.020-.046)
     ball(g,B,x,-.046,z,.031-.0012*i,.017-i*.0012,i===0?.014:.0115,9)
     ball(g,nail,x+.018,-.032-i*.001,z,.009-i*.00055,.0025,i===0?.009:.006,7)
    }
    const hide=id===11?D:L
    web(hide,7.95,.95,.21,.003,2.58)
    web(hide,5.12,.71,-1.41,.003,2.41)
    web(hide,5.14,.69,1.43,.008,2.41)
    band(g,hide,.025,.059,.021,.053)
    strip(g,hide,Array.from({length:14},(_,i)=>last(4.32+.34*i,.004,.01).slice(0,3)),.006,6)
    for(const s of [-1,1])strip(g,hide,[[-.039,-.059,s*.046],[-.02,.024,s*.051],[.031,.029,s*.042]],.006,6)
    if(id===0||id===6)ball(g,G,.050,.049,0,.012,.005,.013,10)
   }else{
    band(g,footMat,.024,.054,.05,.052)
    web(footMat,3.67,1.01,.48,.0017)
    if(sabaton){
      for(let i=0;i<5;i++){
        const x=4.7+i*1.36
        web(M,x,1.43,-.24,.0048+.001*(4-i),1.85)
        for(let s of [-1,1])ball(g,id===5?bronze:S,...last(x+.53,1.43*s,.0115).slice(0,3),.004,.004,.004,6)
      }
    }else if([4,8,12,15,16,17,19].includes(id)){
      web(id===19?L:D,5.39,.84,-1.36,.0025)
      web(L,5.2,.71,1.16,.007)
      ball(g,bronze,...last(5.5,.08,.012).slice(0,3),.011,.005,.009,8)
    }else{
      web(footMat,8.72,1.68,.09,.002,1.94)
      for(let i=0;i<4;i++)for(let s of [-1,1]){
        const pts=Array.from({length:7},(_,k)=>last(4.4+i*.7+.121*k,(k-3)*.224*s,.0065).slice(0,3))
        strip(g,id===2?C:D,pts,.0031,6)
        ball(g,id===2?D:bronze,...pts[0],.0044,.0044,.0044,6)
      }
    }
    // Doubled leather heel counter slopes under the ankle bone.
    for(const s of [-1,1])strip(g,footMat,Array.from({length:14},(_,i)=>last(.4+i*.226,s*(.83+.0042*i*i),.002).slice(0,3)),.0045,5)
   }
   surface(g,soleMat,0,shape.length,16,(a,v,k)=>{
    const [x,r]=shape[k],z=Math.sin(a),y=Math.cos(a),thick=sandals?.009:.012
    return [x+.004*v,-.08+thick+thick*Math.sign(y)*Math.abs(y)**.35+.011*bell((x-.042)/.034)+lift(x),Math.sign(z)*Math.abs(z)**.48*(r+.004)-.006*unit((x+.01)/.18)*orient,.76+.19*y]
   }).userData.surfaceKind=4
   for(const s of [-1,1]){
     const seam=shape.map(([x,r],i)=>[x,-.064+.011*bell((x-.042)/.034)+lift(x),s*(r+.005)-.006*unit((x+.01)/.18)*orient])
     strip(g,sandals?L:mat('#5e4030',.06,.73),seam,.0028,5)
   }
   if(id===2)for(let j=0;j<9;j++)box(g,D,-.051+.027*j,-.077,0,.016,.007,j===8?.068:.086)
 }
 const limbs=[]
 for(let j=0;j<2;j++){
   const sign=j?1:-1,thigh=bone(),shin=bone(),foot=bone(),arm=bone(),lower=bone(),hand=bone()
   const cloth=[2,3,4,12,15,16].includes(id)?(id===2?C:D):C
   const leg=skinLeg?B:cloth,sleeve=uncovered?B:mail?mat('#48474b',.30,.58):id===2?C:cloth
   const girth=(build-1)*.46+1
   flesh(thigh,leg,3,[[-430,55,54],[-409,57,56],[-386,64,60],[-354,70,66],[-314,76,70],[-265,83,77,5],[-208,89,83,6],[-151,95,86,4],[-105,98,89],[-61,97,91,-5],[0,91,85,-6],[30,74,75,-6],[53,45,49,-3],[61,4,5]],20,(a,d,x,z)=>{
     const quad=bell((d-238)/115)*(.048*bell((x-.84)/.29)+.037*bell((x+.67)/.4))
     const line=bell((d-321)/64)*bell((x-.36-.0021*(d-300))/.14)
     const [tailor,dyed,dirt]=skinLeg?[0,.989,0]:pants(a,d,x,z,sign)
     const medialis=bell((d-358)/45)*bell((x-.82)/.32)*Math.max(0,-sign*z)
     const tendon=bell((d-386)/34)*bell((x+.81)/.16)
     const pocket=bell((d-395)/31)*bell(z/.34)*Math.max(0,-x)
     const front=bell((d-409)/29)*bell(z/.62)*Math.max(0,x)
     const style=skinLeg?(quad*1.34+.068*bell((d-303)/69)*Math.max(0,z*sign)+.119*medialis+.084*tendon-.13*pocket-.03*line):quad*.53
     const skinTone=skinLeg?.137*medialis+.13*tendon-.21*pocket-.127*line-.06*front:0
     return [1+(girth-1)*unit((400-d)/83)+tailor+style*unit((430-d)/37)+.073*front*unit((430-d)/15),dyed+skinTone-.25*bell((d-35)/80),dirt+.08*front]
   })
   flesh(shin,leg,4,[[-438,33,34],[-407,36,34],[-366,38,35,-2],[-318,40,38,-4],[-260,46,41,-5],[-211,52,48,-11],[-168,60,54,-13],[-131,63,58,-14],[-95,61,57,-9],[-67,58,53,-4],[-42,54,52],[-23,54,52],[0,55,54]],20,(a,d,x,z)=>{
     const calf=bell((d-159)/71)*Math.max(0,-x)
     const patella=bell((d-21)/21)*bell((x-.93)/.18)
     const tibia=bell((z+.16*sign)/.27)*Math.max(0,x)*bell((d-189)/114)
     const ankle=bell((d-386)/24)*Math.abs(z)**4
     return [1+(.104*patella+calf*(.086+.047*sign*z)+.038*bell((x-.98)/.1)+.048*tibia+.12*ankle)*unit(d/28),.94-.115*bell((d-64)/17)-.09*calf*bell(z/.21)+.105*patella+.101*tibia]
   })
   // Fitted greaves taper toward the ankle. The knee cap is a curved plate,
   // rather than a separate round joint over the trousers.
   if(greaves||!skinLeg||[6,13,17,19].includes(id)){
    const m=greaves?M:id===13?C:id===2?D:L
    // The calf is asymmetric. A back seam climbs over the Achilles,
    // with two darts above the heel, so the shaft reads as fitted leather.
    const wrapped=[3,4,12].includes(id),turned=[15,16].includes(id),highland=id===13
    const tape=id===3?mat('#74624f',.01,.9):id===4?mat('#493629',.01,.77):id===12?mat('#5a4435',.01,.68):id===2?C:L
    const matBoot=id===3?mat('#51463b',.01,.88):id===4||id===16?mat('#41271d',.025,.71):id===15?mat('#65291e',.016,.66):id===19?mat('#463025',.03,.73):m
    const shaft=(a,v,extra=0)=>{
      const y=-.44+v*.375,c=Math.sin(a),s=Math.cos(a),front=Math.max(c,0),rear=Math.max(-c,0)
      const belly=bell((v-.81)/.39),ankle=bell((v-.048)/.102)
      const bulge=.0097*belly*(.41+.63*rear-.29*s*sign)-.006*front*bell((v-.78)/.25)
      const off=-.009*belly+.004*ankle
      const arch=.0048*front*bell(s/.36)*v
      const buckle=bell((v-.266)/.15)*s*s
      const seam=bell(s/.11)*rear
      const wrinkle=t=>gather((v-t-.026*Math.sin(a*2+t)-.031*c)/.032)
      const slack=.87*wrinkle(.13)+.58*wrinkle(.229)+.67*wrinkle(.313)+.46*wrinkle(.42)
      const slump=turned?.007*bell((v-.83)/.12):0
      const detail=greaves?(.007*front*bell(s/.19)+.0017*Math.sin(8*a)*front):
       .0062*slack+.0014*Math.cos(7*a-.06*v)+.0028*seam+slump
      const volume=bulge+arch+detail+extra+.005*ankle+.0024*buckle
      const w=.046+.026*belly+volume
      const d=.048+.017*belly+volume
      const lip=(greaves?.017*front-.027*rear:.007*Math.sin(2*a+sign))*v**6
      const bright=.92+.167*v+.103*front-.21*rear-.28*seam+(greaves?.09*front:.25*slack)-.19*ankle
      return [off+c*w,y+lip,s*d,bright,bright-.055*(1-v),bright-.095*(1-v)]
    }
    const shell=surface(shin,matBoot,0,greaves?24:51,28,(a,v)=>shaft(a,v))
    shell.userData.surfaceKind=greaves?13:highland||id===3?5:4
    // A rolled hem reveals the grain of the hide above a split seam.
    function welt9(mat,t,width,puff,fn=()=>0,lift=0){
     const q=surface(shin,mat,0,6,36,(a,v,j)=>{
       const edge=[-.003,.001,.002,.002,.001,-.003][j]
       const [x,y,z]=shaft(a,t+width*(v-.5)+fn(a),edge+puff+lift)
       const val=[.47,.8,.98,1.13,.91,.52][j]
       return [x,y,z,val]
     })
     q.userData.surfaceKind=mat.metalness>.2?13:mat===C||mat===tape||mat===P.trim?5:4
    }
    const knot=(a,v,r)=>shaft(a,v,r).slice(0,3)
    if(turned){
     // Flared riding cuff pulled into a point at the outside seam.
     surface(shin,matBoot,0,10,32,(a,v)=>{
       const point=.16*Math.max(0,-sign*Math.cos(a))**5+.048*Math.sin(a)
       const f=.79+.215*v-point*(1-v)
       const [x,y,z]=shaft(a,f,.007+.013*(1-v)**2+.005*Math.sin(a*3+sign)*(1-v))
       return [x,y,z,.96+.19*bell((v-.085)/.08)-.29*v]
     }).userData.surfaceKind=4
     const pts=Array.from({length:41},(_,i)=>{
      const a=tau*i/40
      return knot(a,.79-.16*Math.max(0,-sign*Math.cos(a))**5-.048*Math.sin(a),.02+.005*Math.sin(3*a+sign))
     })
     strip(shin,id===15?bronze:L,pts,.0039,6)
    }else if(highland){
      welt9(P.trim,.94,.12,.004)
      welt9(C,.899,.067,.008)
      for(let i=0;i<2;i++)welt9(mat('#c5a688',0,.92),.881+.036*i,.012,.009)
    }else if(!wrapped){
     welt9(greaves?edging:matBoot,.985,.039,.003)
    }
    if(greaves||id===2){
     for(const t of [.336,.764])welt9(id===2?C:L,t,id===2?.085:.054,.003,a=>.013*Math.sin(2*a+.3*t))
     // Articulated side plates follow the front shin ridge. Gaps between
     // the lames show the darker backing instead of a uniformly lit tube.
     if(lacquer){
      for(let k=-2;k<=2;k++){
        const q=surface(shin,k%2?M:mat(P.metal,.54,.34),0,15,7,(a,v,j,i)=>{
         const span=.4*k+.176*(i/3-1)
         const point=knot(Math.PI*.5+span,.18+.769*v,.006+.004*bell((i-3)/2))
         return [...point,i===0||i===6?.42:.8+.35*bell((i-3)/2)]
        },false)
        q.userData.surfaceKind=13
      }
      for(let i=0;i<3;i++)welt9(mat(P.trim,.092,.64),.28+.253*i,.029,.011)
     }else if(greaves){
      for(let s of [-1,1]){
       const path=Array.from({length:13},(_,i)=>knot(Math.PI*.5+s*(.19+.038*i),.21+.056*i,.0017))
       strip(shin,edging,path,.002,4)
       for(let t of [.23,.47,.83])ball(shin,edging,...knot(Math.PI*.5+s*.89,t,.0022),.0045,.0045,.0045,6)
      }
     }
     const metal=id===2?D:M
     const knee=group(shin,.002,-.002,0)
     // A padded backing and an overlapping steel poleyn. The front ridge
     // clears the patella and the sides sit flush against the strapping.
     const cap=(u,v,b=0)=>{
       const a=u*1.46,bulge=Math.sin(v*Math.PI),fold=bell(u/.17)
       const y=(v-.49)*(.124+.017*fold-.033*u*u)
       return [Math.cos(a)*(.063+.021*bulge+.006*fold+b),y+.005*Math.cos(a),Math.sin(a)*(.061+.012*bulge+b)]
     }
     surface(knee,id===2?D:L,0,10,22,(a,v,k,i)=>cap((1-i/10.5)*1.3,v*1.165-.089,-.006),false)
     surface(knee,metal,0,13,25,(a,v,k,i)=>cap(1-i/12,v),false).userData.surfaceKind=id===2?4:13
     for(const v of [0,1])strip(knee,edging,Array.from({length:9},(_,i)=>cap(i/4-1,v,.001)),.0038,5)
     for(const s of [-1,1])ball(knee,edging,.037,.001,s*.071,.011,.011,.006,8)
     for(const s of [-1,1]){
       const seam=Array.from({length:7},(_,i)=>cap(s*(.82-i*.109),.74-.061*i,.001))
       strip(knee,lacquer?mat(P.trim,.12,.65):edging,seam,.0024,4)
       strip(shin,id===2?C:metal,[[.04,-.078,s*.045],[.038,-.131,s*.051],[.041,-.224,s*.037],[.042,-.361,s*.016]],.0035,5)
     }
     for(const t of [.764,.336]){
       const q=group(shin,...knot(sign===1?Math.PI:0,t,lacquer?.015:.01))
       for(const s of [-1,1]){
        box(q,id===2?C:edging,.014*s,0,0,.003,.023,.005)
        box(q,id===2?C:edging,0,.01*s,0,.028,.003,.005)
       }
       rod(q,id===2?C:edging,[-.014,0,0],[0,0,-sign*.003],.002,.0015,4)
     }
    }else if(wrapped){
     // Continuous overlapped wool tape around the leg, with a doubled
     // outer binding, contrasting selvage and a single secured end.
     const pitch=id===3?5.5:id===4?4.2:3.6
     const bandPos=(u,v,r)=>knot(u*pitch*tau,.164+.718*u+.15*v+.016*Math.sin(2*tau*u),r)
     const ribbon=surface(shin,tape,0,9,132,(a,v)=>{
       const u=a/tau,edge=bell((v-.875)/.153),tone=.56+.46*v+.17*edge+.098*Math.sin(39*u)
       return [...bandPos(u,v,.0024+.004*v+.0021*edge),tone]
     },false)
     ribbon.userData.surfaceKind=id===3?5:4
     const b=id===3?mat('#3e291f',.01,.7):D
     for(let k of [-1,1]){
       const loop=surface(shin,b,0,5,82,(a,v)=>{
        const u=a/tau
        return [...knot(a*k*2.42,.201+.736*u+.025*v+.008*Math.sin(21*u),.0082+k*.0015+.0012*Math.sin(Math.PI*v)),.82+.38*v]
       },false)
       loop.userData.surfaceKind=4
     }
     welt9(b,.956,.041,.008)
     const points=knot(.58+(j?Math.PI:0),.954,.013)
     ball(shin,bronze,...points,.009,.01,.007,9)
    }else if(!highland){
     for(let k=0;k<2;k++)welt9(tape,.29+.13*k,.055,.003,a=>.076*Math.sin(a+k*Math.PI))
     for(let s of [-1,1])strip(shin,tape,Array.from({length:18},(_,i)=>knot(-Math.PI*.5+s*.12,.06+.052*i,.0015)),.0024,5)
    }
   }else{
    for(const y of [-.315,-.354,-.392])band(shin,id===11?D:G,y,.047,.021)
    if(id===7)for(let i=0;i<16;i++)rod(shin,i%3?'#d1b385':'#6e482c',[-.009+.071*cos(i*.393),-.13,.067*sin(i*.393)],[-.015+.085*cos(i*.393),-.221,.083*sin(i*.393)],.016,.002,6)
   }
   shoe(foot,j)
   const size=1+(build-1)*.7
   flesh(arm,sleeve,1,[[-309,44,44],[-293,45,43],[-270,47,44],[-242,51,48],[-217,57,52],[-177,62,58],[-142,61,59],[-116,58,60],[-91,62,67],[-61,69,74],[-21,74,81],[8,76,78],[31,69,68],[50,56,54],[64,37,36],[69,11,12],[71,1,1]],20,(a,d,x,z,i,k)=>{
     const shoulder=bell((d-32)/54),under=bell((d-138)/66),triceps=bell((d-119)/62)*Math.max(0,-x),edge=bell((d-99+28*z*sign)/14)
     const ridge=bell((d-139)/62)*bell((x-.66+.18*z)/.37)
     const seam=bell((d-142)/65)*bell((x-.23-.18*z)/.19)
     const drape=unit((d-33)/63)*unit((296-d)/47),belt=bell((d-222)/15)
     const flounce=smoothTail(d,x,z,a)
     function smoothTail(d,x,z,a){
       const line=(b,r,s,w)=>gather((d-b-r*x-s*z*sign-5*Math.cos(2*a+id*.6))/w)
       const hanging=bell((d-183+11*x)/35)
       const baggy=[1,4,8,12,15,16,18].includes(id)
       const folds=.091*line(136,-26,21,17)+.068*line(164,23,-8,14)+.081*line(198,6,8,12)+.102*line(258,-9,7,11)
       const bulk=hanging*(baggy?.137:.08)-.054*belt
       return [folds+bulk,folds*2.7-.17*belt]
     }
     const mailRib=mail?(((i+(k>>1)*2)%4<2?1:-1)*.013+.41*flounce[0]):0
     const cut=uncovered?0:mail?mailRib:flounce[0]
     const hem=uncovered?0:mail?mailRib*4.4:flounce[1]
     const radial=bell((x-.08-.17*Math.cos(.029*d))/.119)*bell((d-181)/49)*Math.max(0,-sign*z)
     const anatomy=.077*triceps+.058*under-.039*edge+.049*ridge-.024*seam+(uncovered?.022*radial:0)
     return [1+(size-1)*unit((291-d)/67)+anatomy*unit((309-d)/38)+cut*drape,.95+.064*shoulder-.167*edge+hem*drape+.078*ridge-.097*seam-.04*radial,(uncovered?.054:0)*bell((d-272)/48)]
   })
   if(uncovered){
    if(id!==11)wideStrap(arm,id===7?L:bronze,-.097,.077*size,.027)
    if([7,17,19].includes(id))studs(arm,id===7?'#eddfb9':G,-.098,.077*size,14,.004)
    if(id===11){
      // Broken chevron ink follows the shoulder and wraps the triceps.
      for(let y of [-.067,-.09,-.114])band(arm,'#1c2727',y,.075*size,.012)
    }
   }else{
    wideStrap(arm,id===2?C:L,-.222,.065*size,.036)
    if(id===16)band(arm,P.trim,-.215,.068,.015)
   }
   flesh(lower,uncovered?B:sleeve,2,[[-329,29,27],[-295,32,31],[-256,34,34],[-209,36,36],[-159,44,43],[-120,52,49],[-81,55,52],[-51,52,48],[-26,46,44],[0,44,44]],20,(a,d,x,z)=>{
     const bulge=bell((d-96)/64)
     const tendon=bell((d-232)/84)*bell((x-.71-.001*(d-212))/.17)
     const seam=bell((x+.54-.0011*d)/.112)*bell((d-242)/81)
     const bunched=uncovered?0:(.096*gather((d-49+13*x-14*z)/11)+.076*gather((d-32-9*x+9*z)/10))*unit(d/27)
     return [1+bulge*(.05+.047*z*sign)*unit(d/32)+.044*tendon+.022*seam+bunched,.94-.081*bulge*bell((x-.45)/.11)+.10*tendon+.076*seam+bunched*2.35]
   })
   const bracer=greaves?M:id===2?D:L
   const wrappedArm=[3,7,10,17,19].includes(id),archer=false
   // A guard follows the forearm's taper. Its outer point covers the
   // extensor side without obstructing the folding elbow.
   const radius=u=>.039+.015*u+.01*unit((u-.46)/.48)**1.3
   const guard=(a,u,lift=0)=>{
     const f=Math.cos(a),side=Math.sin(a),r=radius(u)+lift
     const peak=(archer?.012:greaves?.023:.009)*Math.max(0,f*sign)**5
     return [side*r,-.276+.196*u+peak*u**4,f*(r-.0016)]
   }
   if(id!==11){
    const back=wrappedArm||lacquer?D:bracer
    surface(lower,back,0,15,28,(a,v)=>{
      const b=bell((v-.945)/.045)+bell((v-.048)/.041)
      return [...guard(a,v,.002*b),.82+.26*b+.12*Math.cos(a*3.1)]
    }).userData.surfaceKind=back===M?13:4
   }
   if(wrappedArm){
     const mArm=id===7?mat('#b08859',.015,.78):id===3?mat('#6b4730',.03,.75):id===19?mat(P.trim,.012,.71):L
     const wrapCount=id===19||id===7?5:3.65
     surface(lower,mArm,0,8,102,(a,v)=>{
      const u=.089+a/tau*.723+v*.208+.021*Math.sin(a*5)
      const pleat=Math.sin(Math.PI*v)
      return [...guard(a*wrapCount,u,.002+.0029*pleat+.001*v),.51+.41*v+.34*pleat]
     },false).userData.surfaceKind=id===7||id===19?5:4
     const knot=id===3?D:id===7?L:edging
     for(const t of [.124,.834])band(lower,knot,-.276+.196*t,radius(t)+.006,.014)
     strip(lower,knot,Array.from({length:26},(_,k)=>guard(-k*.34,.126+.028*k,.0064)),.0031,5)
     for(let k=0;k<3;k++)ball(lower,id===3?bronze:edging,...guard(.4*k+(j?0:Math.PI),.848,.006),.004,.004,.004,6)
   }else if(id!==11){
    const nb=lacquer?7:id===5?3:greaves?4:2
    const span=2*Math.PI/nb*.772
    for(let k=0;k<nb;k++){
      const ang=k*tau/nb+(j?0:Math.PI)
      const skinTile=greaves?M:id===2?C:L
      surface(lower,skinTile,0,12,11,(a,v,l,i)=>{
       const s=i/5-1,b=bell(s/.21),t=.051+.919*v-.072*s*s*v
       const edge=bell((Math.abs(s)-1)/.17)
       return [...guard(ang+span*.5*s,t,.0017+.0031*b+.0018*edge),.72+.33*b+.26*edge]
      },false).userData.surfaceKind=skinTile===M?13:id===2?5:4
      const stud=id===2?D:edging
      for(const t of [.29,.742])ball(lower,stud,...guard(ang,t,.005),.0039,.0042,.0039,6)
    }
    for(const t of [.146,.858]){
      const rail=lacquer?P.trim:id===2?D:L
      band(lower,rail,-.276+.196*t,radius(t)+.006,lacquer?.014:.021)
      if(id!==2)band(lower,edging,-.276+.196*t+.007,radius(t)+.007,.006)
    }
    for(const flip of [-1,1]){
     const p=Array.from({length:9},(_,k)=>guard(.153*flip*(k%2?-1:1)+Math.PI*.5*sign,.216+.072*k,.006))
     strip(lower,id===2?D:lacquer?P.trim:L,p,.0025,4)
    }
   }else{
    wideStrap(lower,L,-.105,.066,.028)
    wideStrap(lower,D,-.247,.046,.037)
    for(let i=0;i<4;i++)band(lower,D,-.119-i*.024,.056-i*.0035,.009)
   }
   handShape(hand,j)
   limbs.push({thigh,shin,foot,arm,lower,hand,sign})
 }
 equipHead(H,id,head,P)
 if(typeof groomHair==='function')groomHair(H,id,head,P)
 equipArmour(H,id,{waist,chest,shoulders,cape},P)
 const gear=equipGear(H,id,weapon,shield,P)
 const bones=root.children.slice()
 const material=H.shader.clone()
 if(H.dress)H.dress(material,id)
 const hasShield=shield.children.length>0
 material.uniforms.tone.value=1
 function pack(b){
   const q=batch(b)
   if(!q)return
   q.material=material
   if(typeof applyBakedShadows==='function')applyBakedShadows(q,id,bones.indexOf(b))
 }
 for(const bone of bones)pack(bone)
 const strings=[]
 let arrow=null
 if(gear.bow){
  for(let j=0;j<2;j++){
   const string=bone()
   cyl(string,'#ecd4a8',0,0,0,.002,.002,1,5)
   pack(string);strings.push(string)
  }
  arrow=bone()
  const shaft=mat(id===4?'#8d5227':'#ca8b48',.01,.59).clone()
  shaft.userData.surfaceKind=12
  rod(arrow,shaft,[0,0,0],[.739,0,0],.0047,.0055,12)
  const vane=mat(id===4?'#7c251f':'#f0ca8f',.012,.71),lip=mat('#d6bf8b',.04,.63)
  for(let j=0;j<3;j++){
   const wing=group(arrow);wing.rotation.x=tau*j/3
   surface(wing,vane,0,22,6,(a,v)=>{
    const width=.014*(1-.59*v)*Math.min(1,v*21,(1-v)*15)
    return [.023+.104*v,.004+width*(1+Math.sin(a)),.0013*Math.cos(a)+.002*v,(v<.22||v>.39)?.96:.54]
   })
   for(let i=0;i<9;i++){
    const x=.034+.009*i
    rod(wing,lip,[x,.005,0],[x+.007,.025-.0014*i,.001],.00082,.0003,4)
   }
   const edge=group(arrow,.728,0,0)
   edge.rotation.x=tau*(j+.5)/3
   surface(edge,S,0,10,4,(a,v)=>{
    const h=.016*Math.min(.995,v*9,(1-v)*1.15)
    return [.063*v,(.007-.005*v)+h*Math.sin(a),.0035*(1-v)*Math.cos(a),.71+.27*Math.sin(a)]
   })
  }
  for(const x of [.018,.126,.715,.725])rod(arrow,x>.7?M:lip,[x-.004,0,0],[x+.004,0,0],.0067,.0067,12)
  pack(arrow)
 }
 const navalKit=id===2?()=>sealEquipment(H,material):null
 return {root,id,chest,waist,head,cape,limbs,weapon,shield,gear,hasShield,material,strings,arrow,shoulders,navalKit}
}
