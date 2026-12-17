// The spine carries the cuirass. Separate sliding shoulder pieces cover the arm
// sockets. Per-vertex material tags survive batching for the garment solvers.
function equipArmour(H,id,parts,P){
 const {T,group,mesh,ball,box,rod,ring,form,strip,mat}=H
 const {chest:C,waist:W,shoulders,cape:K}=parts
 const beltStart=W.children.length
 function drapeTag(g,index,value){
  for(let i=index;i<g.children.length;i++)g.children[i].traverse(q=>{
   if(q.isMesh&&!q.userData.cloth)q.userData.cloth=value
  })
 }
 const pi=Math.PI, tau=2*pi, si=Math.sin, co=Math.cos, ab=Math.abs
 const sides=[-1,1],clamp01=x=>Math.min(1,Math.max(0,x))
 function tagged(m,kind){
  const q=m.clone()
  q.userData.surfaceKind=kind
  return q
 }
 const gold=tagged(mat('#d9b36f',.77,.33),14),iron=tagged(mat(P.steel,.69,.33),13)
 const metal=tagged(id===1?mat('#212935',.37,.239):mat(P.metal,.67,.36),id===1?15:13)
 const brass=tagged(mat('#a07946',.66,.39),14),bronze=tagged(mat('#aa6b38',.65,.36),14)
 const darkBronze=tagged(mat('#664226',.62,.43),14),blueSteel=tagged(mat('#384350',.68,.35),13)
 const leather=mat(P.leather,.03,.59),welt='#2c1e1b',cloth=P.cloth,trim=P.trim
 const bone='#f6dfb3',red='#9e2721',ink='#1a1720',jade='#199995'
 const shellColors=new Map()
 const color=s=>{if(!shellColors.has(s))shellColors.set(s,s.isMaterial?s.color:new T.Color(s));return shellColors.get(s)}
 const faces=new Map()
 const finish=(m)=>{
  if(!faces.has(m)){
   const src=m.isMaterial?m:mat(m),q=mat('#ffffff',src.metalness,src.roughness).clone()
   // Panel dyes are baked in vertex colors. Preserve their material identity.
   if(src.userData.surfaceKind)q.userData.surfaceKind=src.userData.surfaceKind
   else if(src.metalness<.2)q.userData.surfaceKind=m===leather||m===welt||m===P.leather?4:5
   else if(m===metal||m===iron)q.userData.surfaceKind=13
   q.vertexColors=true;q.side=T.DoubleSide;faces.set(m,q)
  }
  return faces.get(m)
 }
 // UV cloth panels, with folds and woven color in the actual vertex data.
 function panel(g,m,n,h,pos,dye){
  const p=[],rgb=[],tri=[]
  for(let j=0;j<=h;j++)for(let i=0;i<=n;i++){
   const u=i/n,v=j/h,pt=pos(u,v),k=p.length/3
   p.push(...pt)
   const tint=dye?dye(u,v,i,j,pt):m
   const a=color(typeof tint==='number'?m:tint),b=typeof tint==='number'?tint:1
   rgb.push(a.r*b,a.g*b,a.b*b)
   if(i<n&&j<h)tri.push(k,k+1,k+n+1,k+n+1,k+1,k+n+2)
  }
  const geo=new T.BufferGeometry()
  geo.setAttribute('position',new T.Float32BufferAttribute(p,3))
  geo.setAttribute('color',new T.Float32BufferAttribute(rgb,3))
  geo.setIndex(tri);geo.computeVertexNormals()
  return mesh(g,geo,finish(m))
 }
 // Chest sections are in pelvis-local meters, following the actor's underbody.
 const dims=[[0,.150,.102],[.10,.146,.107],[.19,.159,.111],[.27,.182,.122],
             [.36,.215,.137],[.42,.220,.132],[.462,.215,.120],[.50,.145,.096],[.54,.076,.07]]
 function radius(y){
  let k=1
  while(k<dims.length-1&&dims[k][0]<y)k++
  const a=dims[k-1],b=dims[k],t=clamp01((y-a[0])/(b[0]-a[0]))
  return [a[1]+(b[1]-a[1])*t,a[2]+(b[2]-a[2])*t]
 }
 function body(a,y,d=0){
  const [rx,rz]=radius(y)
  return [(rx+d)*si(a),y,(rz+d)*co(a)]
 }
 function shirt(m,d=0,fabric=''){
  const metalMail=fabric==='mail',spots=fabric==='hide',quilt=fabric==='quilt'
  const coat=panel(C,m,metalMail?96:spots?84:quilt?64:56,metalMail?56:spots?36:quilt?25:29,(u,v)=>{
   const a=u*tau,y=.061+v*.466
   // Fold lines radiate from an underarm, tapering near the collar and
   // center line. Shallow transverse folds gather above the cinched belt.
   const radial=.59*si(17*a+v*8)+.29*co(11*a-13*v)+.16*si(24*a+9*v)
   const t=clamp01(.9+.38*ab(si(a))-.45*v)
   const belt=si(39*v+5*si(3*a))*(1-clamp01(v*1.81))
   let off=(metalMail||quilt?.0017:.0046)*(radial*t+.93*belt)*si(pi*v)
   if(quilt)off+=.004*si(16*pi*u+6*pi*v)*si(16*pi*u-6*pi*v)
   return body(a,y,d+off)
  },(u,v,i,j)=>{
   if(metalMail)return [.44,.92,1.28,.54][(i+((j>>1)%2)*2)%4]*(j%2?.78:1.03)
   if(spots){
    const a=i+(j>>2)*2,k=ab(si(a*.67)+.53*co(j*1.21+i*.75))
    return k>1.28?'#231b18':k>.95?'#5b331e':.86+.17*co(i+j)
   }
   if(quilt)return (i+j)%4===0||(i-j)%4===0?.6:1
   return .91+.055*si(18*u*pi+v)+.038*si(34*pi*u+8*v)+.04*si(39*v+5*si(6*pi*u))
  })
  if(metalMail)coat.userData.surfaceKind=6
  if(!metalMail&&id!==2)for(const sign of [-1,1]){
    const stitch=(u,v)=>body(sign*(1.63+.106*si(4*v)+.028*(u-.5)),.157+.295*v,d+.0045)
    panel(C,m===leather?welt:m,1,18,stitch,(u,v,i,j)=>j%3===0?.39:.72)
  }
 }
 function band(g,m,y,r,d,w=.016){
  return form(g,m,[[y-w*.5,r-.004,d-.004],[y-w*.37,r,d],[y+w*.36,r,d],[y+w*.5,r-.003,d-.003]],28)
 }
 function disc(g,x,y,z,r,surface=gold,center=brass,yaw=0){
  const q=group(g,x,y,z);q.rotation.y=yaw
  const count=[8,5,8,3,6,4,8,6,8,12,10,3,6,4,8,6,4,12,5,5][id]
  ball(q,surface,0,0,0,r,r,.22*r,16)
  ring(q,center,0,0,.132*r,.807*r,.062*r,22)
  // Chased relief catches the changing rim light. Each petal sweeps out
  // of a recess with a polished ridge and returns to the bed at the edge.
  panel(q,center,count*6,4,(u,v)=>{
    const a=tau*u+(id===3||id===11?1.72*v:.04*v),h=.5-.5*co(tau*count*u)
    const rho=.195+.545*v
    return [r*rho*si(a),r*rho*co(a),r*(.228-.104*rho*rho+.119*si(pi*v)*h)]
  },(u,v,i)=>.47+.59*si(pi*v)+.17*co(i*pi/3+.4))
  ball(q,surface,0,0,r*.23,r*.19,r*.19,r*.135,8)
  if(r>.035){
    for(let j=0;j<count;j++){
     const a=(j+.5)*tau/count
     ball(q,surface,.909*r*si(a),.909*r*co(a),r*.089,r*.04,r*.04,r*.042,5)
    }
  }
  return q
 }
 const dot=(g,m,pos,r=.006)=>ball(g,m,...pos,r,r,r,6)
 function belt(base=leather,edge=brass,broad=.069){
  const y=.101
  band(W,base,y,.173,.135,broad)
  for(const s of sides)band(W,edge,y+s*(broad*.5-.005),.174,.136,.005)
  for(let i=0;i<16;i++){
   const a=i*pi/8
   dot(W,edge,[.174*si(a),y,.135*co(a)],.0055)
  }
  for(const s of sides){
    const port=a=>[.177*si(a*s),y,.137*co(a)]
    const a=.84
    const keeper=group(W,...port(a))
    keeper.rotation.y=s*a
    box(keeper,base,0,0,0,.02,broad+.005,.012)
    for(const s2 of sides){
      box(keeper,edge,0,s2*(broad*.37),.006,.021,.003,.004)
      panel(W,edge,35,1,(u,v)=>[.175*si(tau*u),y+s2*(broad*.5-.012+.0022*v),.136*co(tau*u)],(u,v,i)=>i%2?.39:.84)
    }
  }
  box(W,base,0,y,.136,.077,.68*broad,.01)
  const h=.386*broad,w=.041
  for(const s of sides){
     rod(W,edge,[-w,y+s*h,.144],[w,y+s*h,.144],.0054,.0054,7)
     rod(W,edge,[s*w,y-h,.144],[s*w,y+h,.144],.0052,.0052,7)
  }
  for(let i=1;i<5;i++)ball(W,welt,.026*i,y,.142-.003*i*i,.0038,.0038,.0034,5)
  rod(W,edge,[-.006,y-h,.144],[-.006,y+h,.144],.0038,.0038,7)
  rod(W,edge,[-.006,y,.145],[.045,y,.149],.0041,.0021,7)
 }
 // Sashes and baldric straps contour the body, including the curved top of the shoulder.
 function sling(s,m,edge,width=.05,offset=.015,lean=1){
  const pos=(u,v,extra=0)=>{
   const y=.104+.39*v,a=s*(v*1.94-.90)*lean
   return body(a+(u-.5)*width/radius(y)[0],y,offset+extra+.005*si(pi*u))
  }
  panel(C,m,8,30,pos,(u,v)=>.73+.25*si(pi*u)+.07*co(4*pi*u))
  if(edge)for(let i of [0,1])panel(C,edge,1,15,(u,v)=>pos(i+.052*(u-.5),v,.0015))
  for(let t of [.18,.23,.79,.84])dot(C,edge||gold,pos(.5,t,.003),.0048)
  for(const side of sides)panel(C,edge||brass,1,65,(u,v)=>pos(.5+side*.367+.0019/width*u,v,.0028),(u,v,i,j)=>j%3?.68:.126)
  if(width<=.062){
   const rise=s<0?.679:.29
   for(const i of sides){
     strip(C,brass,[0,.5,1].map(t=>pos(t,rise+i*.036,.006)),.0038,5)
     strip(C,brass,[-1,0,1].map(t=>pos(.5+i*.529,rise+t*.036,.006)),.0038,5)
   }
   rod(C,brass,pos(.5,rise-.039,.008),pos(.5,rise+.018,.008),.003,.002,6)
  }
 }
 function skirt(m,edge,len=.217,n=12,type='cloth'){
  // Each cut has its own ease, hem length, slot and fastening.
  len=[.221,.258,0,.344,.372,.489,.232,.191,.38,.351,.207,0,.438,.406,.31,.454,.333,.227,.283,.23][id]||len
  const plated=type==='plates'||type==='lamellar',lamellar=type==='lamellar',tartan=type==='tartan'
  const first=W.children.length
  const splits=({0:0,1:0,3:.058,4:.062,5:.123,6:.00,7:.02,8:.122,9:.067,10:.088,12:.148,13:0,14:.056,15:.133,16:.126,17:.03,18:.04,19:.111})[id]||0
  const slitAngle=({3:1.54,4:.77,5:1.42,8:.22,9:1.48,12:.46,14:1.38,15:.11,16:1.56,19:.86})[id]??.03
  const shear=({4:-.027,5:.013,7:.049,8:-.052,9:.027,10:.046,12:.062,13:-.014,14:.027,15:.034,17:.033,18:-.022,19:.041})[id]||0
  const flare=[.043,.081,0,.023,.031,.028,.029,.015,.026,.039,.036,0,.028,.043,.049,.026,.043,.033,.064,.024][id]||.05
  W.userData.drop=len
  W.userData.plated=plated
  const at=(a,v,o)=>{
   const f=1-v,r=si(a),z=co(a)
   const t=a*n+.46*f+.49*co(3*a+2*v)+.37*si(7*a+v)
   const pleat=(.001+f*(plated?.002:.0102))*(si(t)+.36*co(2*t+.53)+.24*si(3*t+v))*(tartan?1.39:1)
   const slit=Math.exp(-66*si(a-slitAngle)**2),wave=.009*si(a*6)+.005*si(a*11+id)+shear*r
   const apron=({0:.038,5:.079,6:.033,7:.052,9:.071,10:.094,16:.042,17:.071,19:.046})[id]||0
   const y=.091-f*(len+f*(wave+apron*(z*z-.55)-splits*slit))
   const radius=flare*f+.036*(1-v**3)+pleat+o
   return [(.167+radius)*r,y,(.131+.85*radius)*z]
  }
  // Separate guards follow the same waist hinge but have individual tapered ends.
  if(plated){
   for(let i=0;i<n;i++){
    const arg=(u,v)=>(i+(u-.5)*(.997-v*.017-(.13+.04*co(i*3))*(1-v)**8))*tau/n
    const plate=(u,v,extra=0)=>{
      const a=arg(u,v),h=at(a,v,(.003+.009*si(u*pi))*(1-v)+extra)
      h[1]+=(.012*co(i*2.25+id)+.014*(1-si(u*pi))**2)*(1-v)**3
      return h
    }
    const field=lamellar?m:i%3===1&&m===leather?welt:m
    panel(W,field,8,10,plate,(u,v)=>.68+.28*si(u*pi)+.086*co(4*u*pi))
    panel(W,edge,8,2,(u,v)=>plate(u,.009+.047*v,.002))
    panel(W,welt,8,2,(u,v)=>plate(u,.009*v,.002-.009*(1-v)))
    for(const k of sides)panel(W,edge,1,9,(u,v)=>plate(.5+k*(.443+.024*u),.064+v*.743,.0022),(u,v)=>.62+.33*si(v*pi))
    if(lamellar){
     const silk=id===18?'#e4bd98':id===1?'#aa3230':id===4?'#663b26':'#972526'
     for(let j=0;j<4;j++){
      const base=.064+.177*j
      panel(W,m,8,4,(u,v)=>plate(u,base+.182*v,.0085-.006*v),(u,v)=>.91+.115*si(v*pi)-.49*v**5)
      panel(W,j?welt:edge,8,1,(u,v)=>plate(u,base+.018*v,.0092))
      for(const t of [.215,.785])for(const d of sides){
       panel(W,silk,3,4,(u,v)=>plate(t+d*(.037+.034*u-.094*v),base+.023+.135*v,.0112+.0022*si(u*pi)-.005*v+.0016*d*si(v*pi)),(u,v)=>.51+.78*si(u*pi))
      }
     }
     for(let u of [.212,.78])dot(W,edge,plate(u,.082,.014),.0051)
    }else{
     for(let u of [.186,.814])dot(W,edge,plate(u,.106,.004),.0042)
     panel(W,edge,4,11,(u,v)=>plate(.5+.106*(u-.5)*(.2+.8*si(pi*v)),.084+.223*v,.003))
    }
   }
  }
  const hem=panel(W,m,tartan?144:plated?100:144,tartan?24:plated?11:20,(u,v)=>at(tau*u,v,plated?-.012:0),
   tartan?plaid:(u,v)=>.83+.134*si(u*n*tau+.32*v)-.16*co(u*2*n*tau+v))
  if(id===3)hem.userData.surfaceKind=6
  if([5,8,12,15,16,19].includes(id)){
   const side=id===8||id===15?1:-1
   const lappet=(u,v,e=0)=>{
    const a=.38*side*(1-v)+(.57+(1-v)*.49)*(u-.5)
    const f=at(a,v,.009+.005*si(2*pi*u+v)+e)
    f[1]-=(.038+.032*si(pi*u)+.025*co(pi*u))*(1-v)
    return f
   }
   const sash=id===5?cloth:id===19?trim:id===16?cloth:id===8?red:id===12?cloth:'#7d2323'
   panel(W,sash,24,16,lappet,(u,v)=>.8+.19*co(4*pi*u+.5*v))
   panel(W,edge,24,1,(u,v)=>lappet(u,.016+.021*v,.002))
   for(const d of sides)panel(W,edge,1,16,(u,v)=>lappet(.5+d*(.481-.018*u),v,.002))
  }
  if(edge&&!plated){
   panel(W,edge,144,2,(u,v)=>at(tau*u,.019+.043*v,.003))
   panel(W,edge,144,1,(u,v)=>at(tau*u,.095+.012*v,.0023))
   if([8,9,12,15,17,19].includes(id))panel(W,edge,224,1,(u,v)=>at(tau*u,.152+.029*si(56*tau*u+.93)+.011*v,.0025),(u,v,i)=>i%2?.95:.62)
   if(splits>.05)for(let sign of [0,pi])for(let side of sides){
    panel(W,edge,1,13,(u,v)=>at(slitAngle+sign+side*(.069*(1-v)**2+.022*u),.036+.676*v,.0034))
   }
  }
  // Heavy wool and silk folds exhale beneath the waist wrap in uneven falls.
  if(id===3||id===5||id===16||id===19){
   const lining=id===3?'#672429':id===5?'#522620':id===19?'#8d2a23':'#6b191e'
   panel(W,lining,144,4,(u,v)=>{const p=at(u*tau,.118*v,-.008);p[1]-=.017+.008*co(21*tau*u);return p})
  }
  drapeTag(W,first,plated?2:1)
 }
 function plaid(u,v,i,j){
  const a=i%18,b=j%18
  if(a===0||b===0)return '#c99442'
  if(a===10||b===10)return '#993432'
  if(a===8||a===12||b===8||b===12)return '#11151d'
  return a<7&&b<7?'#446f59':a>6&&b>6?'#14202a':'#1e423a'
 }
 function mantle(m,edge,len=.903,kind=''){
  const tartan=kind==='tartan',fur=kind==='fur'
  K.userData.drop=len
  K.userData.fur=fur
  K.userData.offset=tartan?-.039:0
  const drape=(u,v,extra=0)=>{
   const t=1-v,l=u*2-1,roll=10*pi*u+.48*t+.58*si(u*tau+2*t)
   const wave=(.018+.015*t)*si(roll)+.008*si(22*pi*u+t)+.006*co(roll*2.94+t*.42)
   const x=l*(.182+.106*t)+(tartan?-.039:0)
   const y=.034-l*l*.043-t*(len+.025*si(13*u)+.036*co(u*tau)+.01*co(32*u))
   return [x,y,-.026-.078*t+.029*l*l+wave-extra]
  }
  const sheet=panel(K,m,tartan?54:60,tartan?58:20,drape,tartan?plaid:(u,v)=>.85+.10*si(u*pi*10+v)+.06*co(21*pi*u))
  if(fur)sheet.userData.surfaceKind=8
  if(edge){
   for(let i of [0,1])panel(K,edge,2,20,(u,v)=>drape(i+(u-i)*.024,v,.002))
   panel(K,edge,60,1,(u,v)=>drape(u,.016*v+.025,.002))
   if(!tartan){
     for(const i of [0,1])panel(K,edge,1,20,(u,v)=>drape(i+(u-i)*.005+(i?-.04:.04),v,.002))
     panel(K,edge,60,1,(u,v)=>drape(u,.006*v+.055,.002))
     panel(K,edge,60,1,(u,v)=>drape(u,.006*v+.084+.017*co(30*tau*u),.002))
   }
  }
  if(fur){
   // Long, overlapping pelt locks are skinned to the mantle grid.
   for(let i=0;i<433;i++){
    const u=((i*317)%433+.5)/433,v=.015+((i*41)%433)/455
    const hue=si(i*1.61)+co(v*3+u*12)
    const dye=hue>.95?'#75635a':hue<.09?'#39312e':'#55473d'
    const from=drape(u,v,.004),sway=.012*si(i),end=.058+.032*si(i*1.69)
    panel(K,dye,2,3,(t,f)=>{
     const w=.014*(2*t-1)*(1-.991*f*f)
     return [from[0]+w+sway*si(f*pi)+.011*f,from[1]-end*f,from[2]-.008*si(pi*t)-.017*si(pi*f)-.012*f]
    },(t,f)=>.51+.39*f+.18*si(t*pi)).userData.surfaceKind=8
   }
  }
  drapeTag(K,0,4)
 }
 function shawl(m,edge=null,drop=.06){
  for(let i=0;i<3;i++){
   panel(C,i===2&&edge?edge:m,38,6,(u,v)=>{
    const a=u*tau,w=v*pi,front=Math.max(0,co(a)),offset=si(w)*.012
    return [si(a)*(.233-.037*i+offset),.442+.026*i+.035*v-drop*front**2+.012*si(a*3+i*.37),
      co(a)*((id===11?.194:.174)-.012*i+offset)-.012]
   },(u,v)=>.6+.42*si(v*pi))
  }
 }
 // Tiered steel, laced lamellae and overlapping bronze scales share a fitted foundation.
 function plates(m,rim,n=6,mode='rib'){
  const scales=mode==='scales'
  shirt(mode==='rib'?metal:ink,.002)
  for(let i=0;i<n;i++){
   const y0=.133+.313*i/n,h=.313/n
   const point=(u,v,extra=0)=>{
    const a=tau*u
   const scallop=scales?(.011+.012*co(a*19+i*pi))*(1-v):0
    const y=y0+h*v-.01*co(a*2)-scallop
    const bead=scales?.0036*co(a*19+i*pi):.0018*si(a*18+.42)
    return body(a,y,.014+.005*(1-v)+.002*si(v*pi)+bead*si(v*pi)+extra)
   }
   panel(C,m,scales?114:48,4,point,(u,v,k)=>scales?(.83+co(k*pi/3+i*pi)*.17)*(.71+.38*si(v*pi)): .73+.29*si(v*pi))
   panel(C,rim,scales?114:48,1,(u,v)=>point(u,.01+v*.092,.001))
   if(scales)continue
   if(mode==='rib'){
    box(C,brass,0,y0+h*.5-.01,radius(y0+h*.5-.01)[1]+.019,.036,.018,.013)
    for(const s of sides){
     for(const u of [.067,.159,.356])dot(C,brass,point(s*u,.47,.002),.0046)
     rod(C,brass,point(s*.005,.23,.006),point(s*.005,.771,.006),.002,.002,5)
    }
    continue
   }
   for(let j=-6;j<=6;j++){
    const a=j/22
    panel(C,welt,1,1,(u,v)=>point(a+u*.002,v,.0015))
    if(mode==='lace'){
     const cx=a+.021,tint=id===18?j%4===0?bone:'#b89358':i===0?gold:'#9f2128'
     for(const d of sides){
      const twine=(u,v)=>point(cx+d*(.009-.018*v)+.006*(u-.5),.176+.702*v,.0023+.0028*si(u*pi)+.0017*d*si(v*pi))
      panel(C,tint,3,5,twine,(u,v)=>.69+.36*si(pi*u))
     }
    }else dot(C,rim,point(a+.019,.64,.002),.0041)
   }
  }
 }
 // The compound crown and side lames share one shoulder pivot. The metal
 // overhang stays on the outside of the joint as it rotates into guard.
 function pauldrons(m,rim,layers=3,type='round'){
  shoulders.forEach((joint,i)=>{
   const s=sides[i],sode=type==='sode',flat=type==='cloth'
   const arch=(u,v,e=0)=>{
    const a=tau*u,t=.072+(1-v)*1.754,n=si(t)
    const bead=si(a*(id===5?6:10))**4*(sode?.002:flat?.005:.003)*n+e
    return [s*(.006+si(a)*(.104+bead)*n),.008+co(t)*(.09+bead)+.005*si(3*a)*n,co(a)*(.109+bead)*n]
   }
   panel(joint,m,54,11,arch,(u,v)=>.78+.206*si(v*pi)+.07*co(6*tau*u))
   ball(joint,m,0,.096,0,.015,.003,.016,8)
   for(let j=0;j<layers;j++){
    const y=.041-j*(flat?.082:.049)
    const point=(u,v,e=0)=>{
     const a=(u-.5)*(sode?2.22:2.9),h=flat?.13:.056
     const d=.106+.007*j+.011*(1-v)+.0025*si(pi*v)+e
     const corner=(1-si(pi*u))**3
     const flare=sode?.012*si(pi*u):id===6?.005:0
     const wave=flat?.007*co(6*a):.002*si(6*a)
     return [s*(co(a)*(d+wave)-.024*(1-j/layers)*v+flare),y-h*(1-v)-.023*si(a)**2+.011*corner*(1-v)**3,
      si(a)*(d+.018)*(sode?1.09:1)]
    }
    panel(joint,m,24,6,point,(u,v)=>.68+.31*si(v*pi)+.063*co(tau*u*5))
    panel(joint,rim,24,3,(u,v)=>point(u,v*.106,.001+.002*si(pi*v)))
    panel(joint,flat?rim:welt,24,2,(u,v)=>point(u,.12+.05*v,.0011))
    panel(joint,rim,24,1,(u,v)=>point(u,.844+.04*v,.0011),(u,v,i)=>i%2?.51:.88)
    panel(joint,welt,24,1,(u,v)=>point(u,0,-.009*v))
    panel(joint,m,24,2,(u,v)=>point(u,1,-(j?.018:.026)*v))
    for(const end of [0,1])panel(joint,welt,2,6,(u,v)=>point(end,v,-.012*u))
    for(let edge of [0,1])panel(joint,rim,2,5,(u,v)=>point(edge+(1-2*edge)*.025*u,v,.002))
    if(!flat)for(let k=0;k<7;k++){
     const u=(k+.5)/7
     if(sode){
      for(const d of sides)panel(joint,k%3===0?rim:red,3,5,(a,b)=>point(u+d*(.04+.021*(a-.5)-.08*b),.223+.612*b,.0037+.0029*si(pi*a)+d*.0017*si(pi*b)),(a,b)=>.55+.69*si(pi*a))
      dot(joint,rim,point(u,.229,.004),.0037)
     }else dot(joint,rim,point(u,.216,.004),.0049)
    }
    if(j===0){
     panel(joint,m,28,5,(u,v)=>{const p=point(u,1,.002);return [p[0]+s*(.044-.036*v),p[1]+.042*v,p[2]*(.98-.21*v)]},(u,v)=>.61+.42*si(v*pi))
     panel(joint,rim,28,2,(u,v)=>{const p=point(u,1,.004);return [p[0]+s*(.011-.004*v),p[1]+.038+.004*v,p[2]*.772]})
    }
   }
  })
 }
 // The undercoat forms a continuous volume. Guard hairs are grouped into
 // parted, curled clumps with chambered facets, a dark root and pale tip.
 function pelt(m,tuft,light){
  const bear=id===3,density=bear?425:217
  const surface=(a,v,off=0)=>{
   const d=1-v,z=co(a),front=Math.max(0,z),s=si(a),crown=si(v*pi)
   const width=.119+(bear?.189:.15)*d+.032*crown
   const height=.537-d*(bear?.09:.093)+.046*crown-.022*front-.027*d*co(2*a)+.011*s
   const depth=.096+.094*d+.026*crown
   const roll=.005*si(16*a+3*v)+.0031*si(25*a-4*v)
   return [s*(width+roll+off),height+roll-.05*front**4*d,(depth+roll+off)*z-.027]
  }
  panel(C,m,84,16,(u,v)=>surface(u*tau,v),(u,v)=>.8+.155*si(17*u*tau)+.18*v).userData.surfaceKind=8
  const pos=[],rgb=[],ix=[]
  let state=id*786137
  const next=()=>((state=(Math.imul(state,1664525)+1013904223)>>>0)/4294967296)
  for(let j=0;j<density;j++){
   const a=j*2.39996,v=.016+.959*next(),s=si(a),c=co(a),d=1-v
   const bias=si(14*a+2*d)*.5+co(7*a-1.7*d)*.4
   const length=(bear?.105:.074)*(.66+.52*next())*(.94+.16*bias)
   const hue=next()+.20*si(8*a+d)+.16*v
   const color0=color(hue>.786?light:hue>.4?m:tuft)
   for(let k=0;k<5;k++){
    const u=a+.062*(next()-.5),q=surface(u,v,-.0011)
    const mid=.19*bias+.16*(next()-.5)-.17*s
    const b=k===0?.014:.0011+.0031*next(),fall=length*(k?.82+.61*next():.99)
    const tint=.51+.54*next(),reach=(.38+.61*v+.24*next())*fall,slant=next()-.5
    const bend=.019*si(19*u)+.034*(next()-.5)
    const shade=k>2&&next()>.69?color(light):color0
    for(let m=0;m<=3;m++){
     const t=m/3,side=mid*fall*si(t*pi)+t*bend
     const z=reach*(t+.219*si(t*pi))*(.93-.39*Math.max(c,0))
     const y=q[1]-fall*(t*t*.54+.47*t)+.019*si(t*pi)
     const x=q[0]+s*z+c*side,p=q[2]+c*z-s*side
     const width=b*(1-t*t*.992),gain=tint*(.38+.85*t)
     const i=pos.length/3
     for(const edge of [-1,1]){
      pos.push(x+width*c*edge,y+slant*width*edge,p-width*s*edge)
      const f=gain*(1+edge*.24)
      rgb.push(shade.r*f,shade.g*f,shade.b*f)
     }
     if(m>0)ix.push(i-2,i-1,i,i,i-1,i+1)
    }
   }
  }
  const geo=new T.BufferGeometry()
  geo.setAttribute('position',new T.Float32BufferAttribute(pos,3))
  geo.setAttribute('color',new T.Float32BufferAttribute(rgb,3))
  geo.setIndex(ix);geo.computeVertexNormals()
  mesh(C,geo,finish(m)).userData.surfaceKind=8
 }
 function chain(){
  // A draped penannular fastener traverses the mail from shoulder to shoulder.
  for(const sign of sides){
   const at=body(sign*.779,.389,.068)
   disc(C,...at,.036,iron,brass,sign*.47)
  }
  const path=t=>body((t-.5)*1.51,.375-.075*si(pi*t),.036+.027*(2*t-1)**2)
  for(let i=0;i<31;i++){
   const t=i/30,q=ring(C,i%2?brass:iron,...path(t),.0081,.0022,9)
   q.rotation.order='YXZ';q.rotation.y=(t-.5)*1.09
   q.rotation.z=-.55*co(t*pi);q.rotation.x=i%2?.84:-.43
  }
  const g=group(C,...path(.5))
  ring(g,iron,0,-.013,.002,.011,.0037,12)
  panel(g,iron,8,15,(u,v)=>{
   const flare=clamp01((v-.57)*8),w=.007+.016*flare-.002*si(pi*v)
   return [(2*u-1)*w,-.02-.048*v+.005*si(u*pi)*v,.004+.007*si(pi*u)]
  })
  strip(g,brass,[[-.019,-.056,.008],[0,-.037,.012],[.019,-.056,.008]],.0023,5)
 }
 function gorget(){
  for(let i=0;i<3;i++){
   const at=(u,v,d=0)=>{
    const a=tau*u,k=.042-.012*i+.008*si(v*pi)+d
    return [(.095+k)*si(a),.48+i*.02+.029*v-.017*co(a)-.012*si(2*a),(.083+.73*k)*co(a)+.008]
   }
   panel(C,i===2?ink:metal,44,5,at,(u,v)=>.49+.57*si(pi*v))
   panel(C,i===2?cloth:brass,44,1,(u,v)=>at(u,v*.135,.003))
  }
 }
 function quiver(){
  const q=group(C,-.015,.075,-.186)
  q.rotation.z=.282;q.rotation.x=-.068
  for(let y of [.09,.33])box(q,leather,0,y,.073,.062,.042,.074)
  form(q,leather,[[0,.047,.047],[.055,.053,.053],[.446,.063,.063],[.467,.061,.061]],14)
  for(let y of [.036,.082,.404,.45])band(q,gold,y,y>.1?.068:.056,y>.1?.068:.056,.013)
  for(let i=0;i<7;i++){
   const a=i*.8976,x=.054*si(a),z=.052*co(a),top=.65+si(i*3.86)*.033
   rod(q,'#a3754e',[x*.69,.458,z*.69],[x*1.49,top,z*1.49],.004,.0035,6)
   for(let s of sides){
    const f=ball(q,i%2?bone:'#826755',x*1.4+s*.006,top-.033,z*1.4,.007,.033,.004,6)
    f.rotation.z=-s*.17-x*3.5
   }
  }
  // The case moves with the ribcage, including its bottom below the belt.
  q.traverse(o=>{if(o.isMesh)o.userData.muscle=-1})
 }
 function bib(bands,tusks=false,depth=.05){
  for(let j=0;j<bands.length;j++){
   const y=.498-j*.017,m=bands[j]
   const pos=(u,v)=>{
    const a=(u-.5)*3.45
    return body(a,y+.018*v-depth*Math.max(co(a),0),(id===7?.044:.024)+.002*j)
   }
   panel(C,m,48,3,pos,(u,v,k)=>k%4===0?.54:1)
   if(tusks&&j===bands.length-1)for(let k=0;k<13;k++){
    const f=pos(.1+.8*k/12,0)
    rod(C,bone,f,[f[0]*1.032,f[1]-.057+.012*co(k*3),f[2]+.012],.009,.001,7)
   }
  }
 }
 function clasp(s,m,r=.037,d=.023){
  const a=s*.663
  disc(C,...body(a,.428,d),r,m,welt,a*.76)
 }
 function ribbon(s,m){
  const a=.68*s
  panel(C,m,4,12,(u,v)=>body(a+(u-.5)*.215,.12+.361*v,.025+.003*si(u*pi)))
  for(let j=0;j<5;j++)dot(C,gold,body(a,.158+j*.066,.03),.0052)
 }
 function musculature(m){
  // Broad clavicle and rib contours, then a taper to the waist.
  panel(C,m,50,28,(u,v)=>{
   const a=tau*u,y=.069+.425*v,front=Math.max(0,co(a))
   const xy=ab(si(a))
   const d=Math.max(0,si((y-.294)*pi/.158))**1.5*(.007+.033*si(pi*xy))*(y>.29)
   const abdom=.014*ab(si((y-.15)*pi/.07))*Math.max(0,si(pi*xy*1.94))*(y<.29)
   return body(a,y,(d+abdom)*front+.003)
  })
 }
 function fringe(g,m,y,span,depth){
  for(let j=0;j<22;j++){
   const a=j*tau/22,x=si(a)*span,z=co(a)*depth
   rod(g,j%3?m:bone,[x,y,z],[x*1.06,y-.074+.015*co(a*7),z*1.09],.009,.002,6)
  }
 }
 // Cordura panels sewn over rounded rectangular inserts. Bulges are
 // constrained against the flat side of the adjacent carrier.
 function carrier(g,m,w,h,d){
  const arc=x=>Math.sign(x)*Math.pow(ab(x),.37)
  const rows=[[-.50,.01],[-.498,.65],[-.469,.92],[-.402,.998],[-.21,1],[.1,.985],[.353,1],[.433,.97],[.492,.79],[.50,.01]]
  const pos=(u,v)=>{
   const [t,f]=rows[Math.round(v*(rows.length-1))],a=tau*u
   return [w*.5*f*arc(si(a)),h*t,d*.5*f*arc(co(a))+.0017*si(v*9+u*17)*f]
  }
  panel(g,m,24,rows.length-1,pos,(u,v)=>.78+.18*si(pi*v)+.08*co(7*tau*u))
 }
 function pouch(g,x,y,z,m,w=.052,h=.115,angle=0){
  const p=group(g,x,y,z);p.rotation.y=angle
  carrier(p,m,w,h,.053)
  const flap=(u,v,d=0)=>[(u-.5)*w*.98,h*(.12+.356*v+.035*co(u*tau)),.024+.008*si(u*pi)+.0035*co(v*pi)-.011*v**4+d]
  panel(p,trim,9,5,flap,(u,v)=>.75+.21*si(pi*v))
  panel(p,welt,9,1,(u,v)=>flap(u,.045+.048*v,.001))
  panel(p,cloth,5,9,(u,v)=>[(u-.5)*w*.34,h*(-.265+.61*v),.03+.006*v+.003*si(u*pi)],(u,v)=>.77+.24*si(pi*u))
  box(p,'#22201c',0,0,.037,w*.49,.017,.008)
  box(p,'#655c48',0,.001,.041,w*.39,.005,.002)
  for(let s of sides)rod(p,welt,[s*w*.386,-h*.404,.023],[s*w*.386,h*.162,.024],.0014,.0014,4)
 }
 function braid(g,m,y,n=2){
  panel(g,m,42,4*n,(u,v)=>{
   const a=u*tau,f=.0027*si(n*v*tau)+.009*(1-v)**3,s=.008*si(a+v)
   return [(.173+f)*si(a),y+.076*v+s,(.135+f)*co(a)]
  },(u,v)=>.74+.27*si(n*v*tau))
 }
 switch(id){
 case 0: // Spartan. Muscle cuirass and bronze-tipped leather pteruges.
  musculature(bronze);skirt(leather,gold,.282,17,'plates')
  for(const s of sides){
   panel(C,metal,4,10,(u,v)=>body(s*(.688+(u-.5)*.34),.356+.133*v,.028))
   clasp(s,gold,.033,.038)
  }
  belt(leather,gold);mantle(cloth,'#ae3926',.96);shawl(cloth,null,.035)
  break
 case 1: // Samurai. Black lacquer and red silk lacing.
  gorget();plates(metal,brass,6,'lace');pauldrons(metal,gold,4,'sode')
  skirt(metal,brass,.263,8,'lamellar');braid(W,'#882028',.073)
  for(const s of sides){ribbon(s,ink);clasp(s,gold,.023,.034)}
  disc(W,0,.117,.143,.031,gold,welt)
  break
 case 2: // Field vest. Webbing and utility pockets on the front and back.
  shirt(cloth,.009);belt('#333933',welt)
  for(const s of sides){
   ribbon(s,leather)
   box(C,'#363832',s*.125,.389,.126,.059,.045,.025).rotation.y=s*.44
   box(C,trim,s*.125,.39,.136,.033,.026,.014).rotation.y=s*.44
  }
  carrier(group(C,0,.316,.118),'#444733',.248,.219,.068)
  carrier(group(C,0,.295,-.122),'#33372a',.269,.253,.09)
  for(let i=0;i<5;i++){
   const y=.333+i*.017
   panel(C,i%2===0?'#62634a':'#2b3022',42,3,(u,v)=>[(u-.5)*.223,y+v*.015,.148+.006*si(pi*u)+.002*si(pi*v)+.002*co(14*pi*u)])
  }
  for(let s of sides){
   const sling=(u,v,e=0)=>body(s*(.52+.335*(u-.5)+.219*(1-v)),.173+.325*v,.037+.0025*co(17*v)+e)
   panel(C,'#525741',6,18,sling,(u,v)=>.74+.37*si(pi*u))
   for(let i=0;i<2;i++)panel(C,'#ac9b70',1,39,(u,v)=>sling(.036+.866*i+.032*u,v,.001),(u,v,i,j)=>j%3?.67:.09)
   panel(C,welt,5,2,(u,v)=>sling(u,.624+.113*v,.003))
   for(let b of [.63,.714])panel(C,'#6d7152',6,2,(u,v)=>sling(.089+.821*u,b+.014*v,.004))
   for(let j=0;j<3;j++){
    const clip=(u,v)=>body(s*(.916+.871*u),.19+.061*j+.041*v,.019+.006*si(4*u*pi)**2)
    panel(C,'#404432',24,4,clip,(u,v)=>.68+.31*si(pi*v))
   }
  }
  for(let i=-2;i<3;i++)pouch(C,i*.054,.259,.168-.005*i*i,cloth,.049,.125+.01*si(i*7),i*.173)
  for(let i=-1;i<2;i++)pouch(C,i*.07,.306,-.177,cloth,.067,.193,pi-.21*i)
  pouch(W,-.169,.072,.009,'#555941',.105,.138,-pi*.46)
  pouch(W,.163,.086,.007,'#3e4738',.086,.125,pi*.43)
  W.userData.drop=.235
  for(const s of sides){
   const first=W.children.length
   // The loose ends of the two retention straps can move independently.
   function tape(u,v,o=0){
    const f=1-v,a=s*(.963+(u-.5)*.253+.16*f),w=.003*si(v*8)+o
    return [(.187+.073*f+w)*si(a),.087-.235*f,(.136+.071*f+w)*co(a)]
   }
   panel(W,cloth,6,10,tape,(u,v)=>.96-.22*co(u*tau)+.04*si(v*56))
   for(let i of [0,1])panel(W,welt,1,10,(u,v)=>tape(i*.93+.07*u,v,.001))
   panel(W,metal,6,2,(u,v)=>tape(u,.021+v*.072,.0025))
   drapeTag(W,first,5)
  }
  break
 case 3: // Viking. Mail, bear-pelt mantle and crossed leather.
  shirt(mat('#63646c',.42,.56),.004,'mail');skirt(mat('#494951',.29,.5),brass,.284,14)
  mantle('#4d413c',null,.744,'fur');pelt('#766458','#483932','#b3a48f')
  sling(-1,leather,welt,.054,.016);belt(leather,brass,.087)
  chain()
  for(let s of sides){
   const pouch=group(W,s*.173,.043,.02);pouch.rotation.y=s*1.41
   box(pouch,leather,0,0,0,.094,.118,.049)
   box(pouch,'#694330',0,.028,.022,.1,.051,.022)
   dot(pouch,brass,[0,.018,.033])
  }
  break
 case 4: // Mongol archer. Fitted leather scales, fur collar and arrow case.
  plates(leather,brass,6,'stud');skirt(leather,brass,.254,12,'lamellar')
  pauldrons(metal,brass,3);quiver();sling(-1,welt,brass,.04,.029)
  pelt('#966745','#5e412b','#e4b680');clasp(-1,gold,.034,.043);braid(W,trim,.061)
  break
 case 5: // Crusader. Cross surcoat over chain sleeves.
  shirt(cloth,.009);skirt(cloth,'#bca983',.318,15)
  for(const s of sides)ribbon(s,leather)
  panel(C,trim,7,14,(u,v)=>body((u-.5)*.36,.132+v*.324,.015))
  panel(C,trim,14,2,(u,v)=>body((u-.5)*1.35,.307+v*.071,.016))
  pauldrons(metal,brass,3);belt(leather,brass)
  mantle(trim,null,.962);shawl(trim,null,.021)
  for(const s of sides)clasp(s,gold,.032,.032)
  break
 case 6: // Roman. Segmented lorica, girdle and shoulder clasp.
  plates(metal,brass,6);pauldrons(metal,gold,3)
  for(const s of sides)ribbon(s,leather)
  skirt(leather,brass,.248,15,'plates');belt(leather,gold,.085)
  mantle(cloth,null,.706);shawl(cloth,null,.037);clasp(-1,gold,.045,.04)
  break
 case 7: // Zulu. Beaded collar, hide wrap and ivory fringe.
  bib([bone,welt,red,brass,welt,bone],true,.062)
  skirt(leather,bone,.246,17,'plates');fringe(W,'#cca368',.028,.204,.164)
  braid(W,cloth,.067);band(W,bone,.122,.175,.136,.012)
  for(let i=0;i<2;i++){
   const g=shoulders[i]
   ball(g,cloth,0,.046,0,.084,.037,.086,12)
   fringe(g,'#8a5b3c',.063,.073,.075)
  }
  break
 case 8: // Rajput. Fine metal mail with saffron sash and pearls.
  shirt(metal,.007,'mail');sling(-1,red,gold,.086,.016)
  skirt(cloth,gold,.287,14);braid(W,trim,.056);disc(W,0,.095,.145,.034,gold,brass)
  for(let k=0;k<2;k++)for(let i=-9;i<=9;i++){
   const a=i*.12
   dot(C,bone,body(a,.472-(.088+.044*k)*co(a),.035),.0084)
  }
  disc(C,0,.34,.17,.042,gold,brass);mantle(red,gold,.72)
  break
 case 9: // Persian Immortal. Staggered scalloped scale and purple mantle.
  plates(metal,gold,9,'scales');skirt(cloth,gold,.288,11)
  for(let s of sides){ribbon(s,cloth);clasp(s,gold,.035,.031)}
  shawl(cloth,gold,.04);mantle(cloth,gold,1.02);belt(leather,gold)
  pauldrons(metal,gold,2)
  break
 case 10: // Jaguar. Spotted padded suit, jade, plumage.
  shirt(cloth,.004,'hide');skirt(trim,gold,.252,13,'plates')
  braid(W,'#a83522',.058);bib([trim,gold,trim,gold],false,.078)
  disc(C,0,.334,.165,.051,jade,gold)
  shoulders.forEach((g,i)=>{
   // Sweep the off-hand fan behind the shoulder. The supporting hand folds
   // up in front of that arm during guard and needs room to turn inward.
   const s=sides[i]
   ball(g,cloth,0,.048,i?-.009:0,.095,.044,.113)
   g.userData.plumes=[]
   for(let k=-5;k<=5;k++){
    const a=i?k*.192-.93:k*.276,x=co(a),z=si(a)
    const pigment=[red,'#0d665d',jade,welt][(k+5)%4]
    const point=(u,v)=>{
     const f=1-v,spread=(u-.5)*(i?.048:.055)*(.15+.85*si(pi*v)**.62)
     const lift=.006*si(pi*u)*si(pi*v)
     const reach=.086+f*.067+.013*si(pi*f)+lift
     return [s*(x*reach-z*spread),.062-f*(.162+.012*si(k*2)-.018*z*z)+.013*si(pi*f),
       z*(reach+.019)+x*spread-(i?.009+.106*f:0)]
    }
    const fan=panel(g,pigment,4,10,point,(u,v)=>u===.5?1.23:v<.15?.44:.73+.35*si(pi*v))
    fan.userData.cloth=100+g.userData.plumes.push([point(.5,1),point(.5,0)])
    dot(g,gold,point(.5,1),.009)
   }
  })
  break
 case 11: // Māori. Woven mantle, pegged flax cords and bone pendant.
  mantle(ink,trim,.746)
  shawl(cloth,trim,.068);disc(C,0,.38,.201,.038,bone,'#29564b')
  W.userData.drop=.30
  panel(W,cloth,92,10,(u,v)=>{
   const a=u*tau
   return [(.26-.092*v)*si(a),.086-.30*(1-v)+.008*co(6*a),(.209-.083*v)*co(a)]
  },(u,v,i,j)=>[bone,'#af854f',ink,'#b4935c'][((i>>1)+j)%4]).userData.cloth=1
  braid(W,trim,.067);band(W,ink,.094,.177,.138,.024)
  for(let j=-9;j<=9;j++){
   const a=j*.12
   dot(C,j%2?bone:trim,body(a,.448-.063*co(a),.044),.0095)
  }
  break
 case 12: // Mamluk. Teal quilting and ivory scarf.
  shirt(cloth,.005,'quilt');skirt(cloth,gold,.263,16)
  sling(1,leather,gold,.048,.017);sling(-1,leather,gold,.048,.029)
  shawl(trim,null,.062);disc(C,0,.292,.158,.032,gold,brass)
  for(const s of sides)clasp(s,gold,.032,.036)
  belt(leather,gold,.083);mantle(trim,null,.568)
  break
 case 13: // Highlander. Draped tartan, baldric, leather sporran.
  shirt(leather,.004);skirt(cloth,null,.394,19,'tartan');mantle(cloth,null,.784,'tartan')
  sling(1,leather,brass,.055,.018);sling(-1,cloth,trim,.111,.029)
  shawl(cloth,null,.034);clasp(-1,gold,.046,.044)
  belt(leather,brass,.078)
  ball(W,leather,0,-.036,.17,.082,.102,.034)
  ball(W,'#b59d80',0,-.057,.182,.073,.072,.03)
  disc(W,0,.009,.204,.025,brass,welt)
  break
 case 14: // Ming. Red-edged riveted lamellae with a central gilt boss.
  plates(metal,gold,6,'stud');skirt(metal,cloth,.269,10,'lamellar');pauldrons(metal,gold,3)
  for(const s of sides)ribbon(s,leather)
  disc(C,0,.312,.154,.07,gold,metal);braid(W,cloth,.068);disc(W,0,.105,.139,.028,gold,welt)
  break
 case 15: // Janissary. Braided doublet with frogged front.
  shirt(cloth,.004);skirt(cloth,gold,.306,13);pauldrons(cloth,gold,1,'cloth')
  for(let j=0;j<6;j++){
   const y=.174+j*.052
   panel(C,gold,12,1,(u,v)=>body((u-.5)*1.23,y+.011*v,.009))
   for(let a of [-.615,0,.615])dot(C,gold,body(a,y+.005,.015),.0094)
  }
  sling(-1,leather,brass,.044,.026);braid(W,trim,.065)
  break
 case 16: // Musketeer. Blue capelet and a silver flared cross.
  shirt(cloth,.004);skirt(cloth,gold,.272,11);mantle(cloth,gold,.74)
  pauldrons(cloth,gold,1,'cloth')
  const cross=(u,v)=>.24+.53*ab(v-.5)**3
  panel(C,trim,8,14,(u,v)=>body((u-.5)*cross(u,v),.174+.264*v,.014))
  panel(C,trim,16,3,(u,v)=>body((u-.5)*1.09,.278+.055*v,.015))
  sling(-1,leather,gold,.056,.021);belt(leather,brass)
  shawl(trim,null,.043)
  for(let j=-2;j<=2;j++)ball(C,trim,.019*j,.423-.015*co(j),.159,.014,.058,.021,8).rotation.z=.19*j
  break
 case 17: // Nubian archer. Pleated linen and broad layered gold collar.
  shirt(cloth,.005);skirt(cloth,gold,.283,18);quiver()
  sling(-1,leather,brass,.061,.017);sling(1,leather,brass,.061,.031)
  disc(C,0,.293,.166,.046,gold,brass);bib([gold,brass,gold,trim],false,.05)
  braid(W,trim,.064);disc(W,0,.105,.14,.031,gold,brass)
  break
 case 18: // Onna-bugeisha. Vermilion lacquer with silver rosettes.
  const lacquer=tagged(mat('#892e29',.36,.273),15)
  gorget();plates(lacquer,iron,5,'lace');skirt(lacquer,iron,.261,8,'lamellar')
  pauldrons(lacquer,iron,3,'sode')
  for(const s of sides){ribbon(s,ink);clasp(s,iron,.026,.034)}
  disc(C,0,.357,.157,.04,iron,trim);braid(W,'#992534',.065)
  break
 case 19: // Agojie. Striped indigo tunic, cowries and crimson waist sash.
  shirt(cloth,.006)
  for(let j=-2;j<=2;j++){
   panel(C,bone,2,10,(u,v)=>body(j*.447+.031*u+.21*v,.109+.343*v,.008))
  }
  sling(1,trim,brass,.059,.017);sling(-1,leather,welt,.05,.026)
  for(let j=0;j<9;j++){
   const v=.21+.081*j,a=.9-1.94*v,y=.104+.39*v
   ball(C,bone,...body(a,y,.033),.011,.017,.009,8).rotation.z=.62
  }
  skirt(cloth,bone,.25,15);braid(W,trim,.065,3);disc(W,0,.111,.139,.037,gold,welt)
  break
 }
 drapeTag(W,beltStart,3)
}
