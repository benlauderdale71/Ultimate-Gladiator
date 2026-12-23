// E uses a separate cast profile for each warrior. The first field selects a
// real CMU take. The others adjust elbow height, windup depth, forward weight,
// release height and the arc of the trailing hand to suit each piece of gear.
const throwStyle8=[
 ['javelin',.64,-.29,.176,.607,.22], ['relay',.529,-.115,.13,.554,.19],['rifle',.29,.174,.04,.496,.12],
 ['pitch',.757,-.295,.214,.682,.343],['javelin',.625,-.24,.182,.587,.27],['hammer',.647,-.269,.137,.639,.24],
 ['pitch',.704,-.342,.185,.65,.295],['javelin',.583,-.241,.222,.575,.36],
 ['hammer',.633,-.222,.196,.578,.28],['javelin',.664,-.331,.142,.635,.204],
 ['pitch',.741,-.283,.207,.664,.331],['fling',.024,-.194,.176,.146,.369],
 ['dart',.557,-.133,.197,.592,.261],['pitch',.773,-.374,.213,.62,.348],
 ['relay',.483,-.14,.12,.509,.184],['rifle',.29,.174,.04,.496,.12],
 ['recoil',.311,.218,.089,.558,.138],['javelin',.69,-.32,.207,.637,.233],['dart',.66,-.162,.142,.581,.262],
 ['hammer',.592,-.147,.223,.515,.317]
]
function setupThrow(H,r){
 const id=r.id,kind=styles[id].distance?.kind,kit=throwStyle8[id]
 const {T,mat,group,form,ball,rod,cyl,strip,box,batch}=H
 r.throwing=false
 for(const j of [0,1]){
   const fingers=r.limbs[j].hand.children.find(e=>e.isMesh)?.geometry?.attributes
   if(!fingers?.face)continue
   if(j&&(r.gear.grip||r.gear.bow||r.hasShield))continue
   const sign=j?1:-1,rad=(id===7?.024:.022)+.011
   const index=[],codes=fingers.face,base=fingers.position.array.slice()
   for(let i=0;i<codes.count;i++){
    let code=codes.getX(i)
    if(code>=100&&code<=103){
     let k=3*i
     let ang=Math.atan2(base[k+2]/.034,sign*base[k]/rad)
     if(ang< -1.57)ang+=Math.PI*2
     if(ang>.07)index.push([k,ang,code-100,sign*base[k]-rad*Math.cos(ang),base[k+2]-.034*Math.sin(ang)])
    }
   }
   if(index.length)r[j?'otherFingers':'follow']={index,base,attr:fingers.position,sign,rad,last:0,normal:fingers.normal,N:fingers.normal.array.slice()}
 }
 if(!kit||!kind)return
 const p=group(),theme=warriorTheme(id),light=mat('#e2e6ed',.73,.27)
 const iron=mat('#414655',.83,.347),brass=mat('#c79947',.66,.36)
 const silver=mat('#959fae',.74,.308),bronze=mat('#b67c42',.72,.446)
 const brown=mat('#62351c',.03,.61),black=mat('#211c1a',.13,.55),rib=mat('#b17f48',.17,.55)
 const wood=mat([0,6,9].includes(id)?'#95613a':id===7?'#643927':'#854725',.025,.655)
 const hue=mat(theme.trim,.06,.53),hide=mat(theme.leather,.02,.719)
 const hull=[],line=(x,y,z,s)=>hull.push([x,y,z,s])
 function grip(rad=.018,start=-.055,end=.062){
   cyl(p,hide,0,(start+end)/2,0,rad,rad+.002,end-start,12)
   for(let k=0;k<9;k++)cyl(p,k===0||k===8?brass:brown,0,start+k*(end-start)/8,0,rad+.0018,rad+.0026,k%8===0?.009:.0055,12).rotation.x=k%8===0?0:-.134
 }
 function forged(rows,c=light){
   return form(p,c,rows,4)
 }
 let tip
 if(id===2){
   const rifle=equipGear(H,id,p,group(),theme,true)
   hull.push(...rifle.hull)
   tip=rifle.tip
   r.rifleGrip=rifle.grip
 }else if(kind==='bullet'){
   const L=id===15?.318:.363
   const side=id===15?bronze:silver
   // Gunstock, curved butt, barrel bands, frizzen, lock plate and ramrod.
   strip(p,wood,[[.001,-.091,-.046],[0,-.071,-.024],[0,-.046,-.006],[0,.028,0],[0,.056,.018],[0,.065,.079],[0,.056,.142]],.021,12)
   ball(p,brass,.001,-.091,-.046,.024,.02,.029,14)
   ball(p,brown,0,.056,.079,.027,.031,.091,12)
   rod(p,brown,[0,.06,.103],[0,.06,L-.053],.022,.015,10)
   rod(p,iron,[0,.078,-.028],[0,.078,L],.022,.014,12)
   for(let z of [.023,.091,L-.069,L-.013])rod(p,side,[0,.078,z],[0,.078,z+.009],.022,.021,12)
   rod(p,black,[0,.078,L],[0,.078,L+.004],.011,.01,12)
   rod(p,silver,[0,.043,.141],[0,.043,L-.037],.004,.006,9)
   strip(p,brass,[[0,.023,.017],[0,.016,.053],[0,.03,.083],[0,.047,.099]],.005,7)
   strip(p,side,[[-.02,.066,.024],[-.024,.092,.008],[-.021,.118,.034],[-.022,.116,.046]],.008,7)
   for(let s of [-1,1]){
    ball(p,brass,.023*s,.065,.042,.006,.015,.054,14)
    for(let z of [.021,.064])ball(p,iron,.028*s,.067,z,.0035,.004,.004)
    for(let j=0;j<3;j++)rod(p,rib,[s*.02,-.036+j*.023,-.018],[s*.021,-.018+j*.023,.006],.002,.0018,5)
   }
   for(let k=0;k<=7;k++)line(0,.071,L*k/7,.029)
   line(0,-.078,-.029,.028);tip=[0,.078,L]
 }else if(kind==='axe'){
   const h=id===3?.346:.37
   grip()
   form(p,wood,[[-.106,.014,.026,0,-.01],[-.084,.018,.025,0,-.01],[.076,.014,.02],[.19,.015,.022,0,.011],[h,.017,.021,0,.009]],12)
   // Tempered edge fitted over a swept beard, with a central haft socket.
   const wing=(z,c,w)=>form(p,c,[[h-.126,w*.32,.009,0,z+.044],[h-.091,w*.48,.031,0,z+.024],[h-.047,w,.057,0,z],[h-.006,w*.95,.057,0,z+.012],[h+.025,w*.46,.051,0,z+.012]],9)
   wing(.078,iron,.018);wing(.085,light,.009)
   box(p,silver,0,h-.025,-.01,.043,.069,.105)
   cyl(p,bronze,0,h-.057,0,.025,.022,.021,10)
   for(let k=0;k<4;k++)cyl(p,k%2?brass:black,0,h-.087-k*.008,0,.022,.022,.006,10)
   for(let k=-1;k<=5;k++)line(0,h*k/5,0,.024)
   for(let k=0;k<3;k++)line(0,h-.079+.038*k,.113,.049)
   tip=[0,h,.134]
 }else if(kind==='stone'){
   const q=ball(p,mat('#736b61',.06,.882),0,.011,.002,.035,.046,.032,12)
   q.rotation.z=.297;line(0,.011,0,.038);tip=[0,.011,0]
 }else if(kind==='knife'){
   grip(.015,-.073,.068)
   forged([[.076,.006,.018],[.113,.009,.021],[.265,.005,.021,0,.007],[.315,.003,.012,0,.017],[.349,.001,.001,0,.025]])
   box(p,brass,0,.069,0,.014,.009,.079);ball(p,bronze,0,-.078,0,.023,.013,.023)
   for(let k=-1;k<=5;k++)line(0,.065*k,0,.023)
   tip=[0,.349,.025]
 }else{
   const short=kind==='dart'&&id!==10,roman=id===6
   const L=[.79,.194,0,0,0,.823,.92,.702,.756,.837,.653,0,.712,0,.256,0,0,0,0,.727][id]
   const rear=short?.085:id===10?.261:roman?.579:.49
   const socket=roman?.425:short?L-.089:L-.143
   const steel=id===10?iron:id===0?bronze:light
   if(!short){
    cyl(p,wood,0,(socket-rear)/2,0,.011,.013,socket+rear,12)
    grip(.015,-.067,.074)
    cyl(p,iron,0,-rear,0,.014,.006,.043,10)
    for(let y of [socket-.035,socket-.058,-rear+.081,-rear+.104]){
      cyl(p,hue,0,y,0,.014,.014,.012,10)
      cyl(p,brass,0,y+.009,0,.015,.014,.003,10)
    }
    if(roman)cyl(p,iron,0,.602,0,.009,.012,.38,10)
    if(id===10){
      // Bone spur and a feathered dart resting above the atlatl's shaft.
      rod(p,brown,[0,-.268,.017],[0,.04,.021],.014,.009,8)
      for(let j=0;j<3;j++)ball(p,j===0?brass:hue,0,-.181,0,.006,.076,.026,10).rotation.y=j*2.094
    }
   }else{
    cyl(p,iron,0,(socket-rear)/2,0,.009,.011,socket+rear,10);grip(.012)
    if(id===14)for(let s of [-1,1])ball(p,hue,.008*s,-.078,0,.021,.049,.006,9)
   }
   const h=roman?.775:socket
   cyl(p,bronze,0,h,0,.015,.019,.041,10)
   forged([[h,.009,.012],[h+.016,.009,.026],[h+(L-h)*.45,.007,.023],[L-.017,.004,.005],[L,.001,.001]],steel)
   for(let k=0;k<=Math.ceil((L+rear)/.061);k++)line(0,Math.min(L,k*.061-rear),0,.02)
   line(0,h+.036,0,.027);tip=[0,L,0]
 }
 const aux=batch(p)
 aux.material=r.material;aux.visible=false
 r.primary=r.weapon.children.slice()
 r.weapon.add(aux)
 r.throwMesh=aux
 r.auxGear={kind,hull,tip,grip:r.rifleGrip,length:Math.hypot(...tip),shieldRadius:r.gear.shieldRadius,handle:r.gear.handle}
 r.throwHull=[]
}
// Wrist-to-prop transforms are bound to the live rig, including mirror and
// smoothed position. Returning null lets the flat renderer retain its anchor.
function releasePoint(r,p,H){
 if(!p?.atk?.rangeCast||!r.weapon)return null
 const v=new H.T.Vector3()
 if(r.gear.bow)v.set(.41,0,0).applyQuaternion(r.arrow.quaternion).add(r.arrow.position)
 else if(r.throwing&&r.auxGear.kind!=='bullet')v.copy(r.limbs[0].hand.position)
 else v.fromArray((r.throwing?r.auxGear:r.gear).tip).applyQuaternion(r.weapon.quaternion).add(r.weapon.position)
 v.applyMatrix4(r.root.matrixWorld)
 return {x:640+v.x,y:360-v.y}
}
function gripFollow8(r,q){
 // Preserve the length of each digit during extension. The corresponding
 // nail and glove plates rotate with the local tangent of the finger.
 function flex(f,amount){
  if(!f||amount===f.last)return
  const out=f.attr.array,b=f.base,n=f.normal.array,{sign,rad,N}=f
  if(amount===0){out.set(b);n.set(N)}
  else for(const [j,a,k,dx,dz] of f.index){
    const reach=amount*(.875-k*.06),bend=1-reach,u=a*bend
    const s=Math.sin(u-a),c=Math.cos(u-a)
    out[j]=sign*(rad*(1+(Math.cos(u)-1)/bend)+c*dx-s*dz)
    out[j+1]=b[j+1]+reach*(.005-.003*k)
    out[j+2]=.034*Math.sin(u)/bend+s*dx+c*dz
    n[j]=c*N[j]-sign*s*N[j+2]
    n[j+2]=sign*s*N[j]+c*N[j+2]
  }
  f.attr.needsUpdate=f.normal.needsUpdate=true;f.last=amount
 }
 flex(r.follow,q)
 flex(r.otherFingers,-.177)
}
