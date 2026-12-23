// Metric hand geometry. +Y is the prop axis. The knuckles point toward +Z,
// and the cuff's resting -Z axis is fitted to the forearm on each pose.
function makeGrasp10(H,g,id,j,P,build,surface){
 const {T,mat,ball,rod}=H,side=j?1:-1,pi=Math.PI,sin=Math.sin,cos=Math.cos
 const width=1+(build-1)*.6,gloved=[1,2,3,5,12].includes(id)
 const offFree=j&&![0,1,2,3,4,5,6,7,8,11,13,17,18].includes(id)
 const archer=false,draw=archer&&!j,shield=j&&[0,3,4,6,7,8,17].includes(id)
 const R=draw?.009:offFree?.012:shield?.016:
  [19,18,21,19,19,17,17,19,17,19,17,18,17,17,18,17,15,19,17,17][id]*.001
 const wide=id===2&&j
 const X=wide?.031:R,Z=wide?.031:id===2?.023:id===11||id===3?.020:R
 const bell=t=>Math.exp(-t*t)
 function stock(t,k,m=.015,r=.62){const c=mat(t,m,r).clone();c.userData.surfaceKind=k;return c}
 // Skin values sampled beneath each model's original knuckles, adjusted
 // for the different light response of the bare hand and the textile shader.
 const tones=['b57c5d','221f23','222325','573224','a67052','513222','c58965','754029','ad7050','955f40',
 '854d37','955f47','583729','c78c70','ce9474','b67553','d8947c','78452c','d59a7e','996142']
 const palm=stock('#'+tones[id],gloved?4:1,.02,gloved?.67:.61)
 const seam=stock(id===2?'#4b504a':id===1?'#968170':'#987155',5)
 const leather=stock(id===2?'#252723':id===1?'#231c26':P.leather,4)
 const dark=stock(id===2?'#171815':'#261716',4)
 const plate=stock(P.metal,13,.69,.33),gilt=stock(id===2?'#43463d':'#b6874c',14,.63,.39)
 const nail=stock('#'+palm.color.clone().lerp(new T.Color('#efb798'),.28).getHexString(),1,.04,.42)
 const tipMat=gloved?dark:nail
 const tag=(q,code)=>{q.userData.face=code;return q}
 function skin(m,n,k,fn,code=0){return tag(surface(g,m,0,n,k,fn),code)}
 // The four metacarpals share the broad extensor hood. Its grip-side
 // concavity follows the actual radius of the selected hilt or bow stave.
 const palmProfile=[
  [-.069,.003,.008,.004],[-.060,.023,.027,.004],[-.047,.030,.036,.004],[-.039,.031,.040,.006],
  [-.030,.028,.043,.010],[-.021,.021,.044,.017],[-.014,.016,.045,.022],[-.007,.014,.045,.025],
  [.001,.013,.045,.026],[.008,.012,.044,.026],[.014,.010,.039,.025],[.018,.004,.024,.024]]
 const hand=(a,v,k)=>{
  let [z,rx,ry,c]=palmProfile[k]
  const y=width*ry*sin(a),b=cos(a),outside=Math.max(0,b)
  z*=Math.max(.87,(Z+.027)/.046)
  const heel=.0037*bell((v-.46)/.21)*bell((y+.023)/.016)
  const tendon=.00216*outside**4*bell((v-.6)/.29)*cos((y-v*.003)*305)
  const valley=.00105*bell((v-.77)/.20)*cos(y*298)
  const drift=(X-.017)*Math.min(1,k/6)
  const x=side*(c+drift+(rx+heel+tendon-valley)*b)
  return [x,y,z,.86+.092*outside+.051*bell((v-.84)/.19)-.15*valley*350]
 }
 skin(palm,palmProfile.length,34,hand)
 // Curled finger sections follow the centreline of a clenched grip. The
 // raised knuckles, compressed distal pads and nail plates share flex tags.
 for(let f=0;f<4;f++){
  const y=width*[.031,.010,-.0108,-.0302][f],r=width*[.0108,.0112,.0103,.0096][f]
  const knuckle=side*(X+.0096),angle=v=>-.235+v*(3.66-.084*f+(draw?.26:0))
  const p=(v,a)=>{
   const t=angle(v),s=sin(t),c=cos(t)
   const joint=bell((v-.395)/.103)+.71*bell((v-.715)/.075)
   const fold=bell((v-.414)/.025)+.77*bell((v-.719)/.026)
   const end=Math.sqrt(Math.max(.002,1-Math.max(0,(v-.879)/.121)**2))
   const rad=r*(1-.159*v+.093*joint+.064*bell((v-.852)/.094)-.083*fold)*end
   const outside=cos(a),pad=rad*(1+.092*Math.max(0,-outside))
   const lift=.0018*joint+.0013*bell((v-.105)/.107)
   const tint=.89+.087*outside-.16*fold-.09*Math.abs(sin(a))**6+.043*joint
   const reach=f===3?.86:f===2?.965:f===1?1.035:1
   const tuck=(.0037*f-.0036)*v+.0015*s*s
   return [side*c*(X+r*.86+pad*outside+lift-.0011*f*s*s),y+rad*sin(a)*(1-.09*fold)+tuck,s*(Z+.86*r+pad*outside+lift)*reach,tint]
  }
  skin(palm,27,14,(a,v)=>p(v,a),100+f)
  const kx=knuckle+side*.0028
  ball(g,palm,kx-side*.0026,y,.004-.001*f,r*.969,r*.98,r*1.44,10)
  if(gloved){
   const m=id===5||id===1?plate:dark
   ball(g,m,kx+side*.009,y,.003,.004,r*.94,.0124,9)
   if(id===2){
    const end=.011-.0013*f*f
    ball(g,leather,side*(.039-.001*f),y,end,.0069,.0084,.0145-.0013*f,12)
    for(let k=-1;k<=1;k++)rod(g,dark,[side*.045,y-.005,end+.004*k],[side*.045,y+.005,end+.004*k],.0009,.0009,6)
   }
   for(let n=0;n<2;n++){
    const q=.292+n*.31,t=angle(q),[x,h,z]=p(q,0)
    const guard=ball(g,id===5?plate:dark,x*.977,h,z*.977,.0023,r*.781,.007,9)
    guard.rotation.y=-side*t;tag(guard,100+f)
   }
  }else{
   const t=angle(.857),pos=p(.857,0)
   const nailTip=ball(g,nail,pos[0]*.977,pos[1],pos[2]*.977,.0011,r*.604,r*.573,10)
   nailTip.rotation.y=-side*t;tag(nailTip,100+f)
  }
 }
 // Opposing thumb sweeps forward over the index and middle fingers.
 const ctrl=[[.019,.001,-Z-.019],[.007,.017,-Z-.016],[-.008,.027,-Z-.012],
  [-X-.011,.030,-Z-.005],[-X-.021,.024,-.004],[-X-.024,.014,.010],[-X-.021,.006,.016]]
 const path=new T.CatmullRomCurve3(ctrl.map(a=>new T.Vector3(...a)))
 const frames=path.computeFrenetFrames(22,false)
 skin(palm,23,14,(a,v,i)=>{
  const q=path.getPointAt(v)
  const pinch=bell((v-.532)/.037)+.84*bell((v-.784)/.031)
  const radius=(.019-.0075*v+.0017*bell((v-.587)/.087)-.001*pinch)*Math.sqrt(Math.max(.002,1-Math.max(0,(v-.84)/.16)**2))
  q.addScaledVector(frames.normals[i],radius*cos(a)).addScaledVector(frames.binormals[i],radius*sin(a)*.92)
  return [q.x*side,q.y*width,q.z,.91-.21*pinch+.064*cos(a)]
 })
 const thumb=path.getPointAt(.865)
 ball(g,tipMat,(thumb.x-.0107)*side,thumb.y*width,thumb.z,.0018,.0067,.0075,10).rotation.x=-.664
 if(gloved){
  const line=(a,v)=>hand(a,v,Math.round(4+4*v))
  for(const s of [-1,1]){
   let prior
   for(let i=0;i<=4;i++){
    const [x,y,z]=line(s*(.57+.34*i/4),i/4),end=[x+side*.0011,y,z]
    if(prior)rod(g,seam,prior,end,.00086,.00086,4)
    prior=end
   }
  }
 }
 // The cuff overlaps the clipped ends of both the low and high detail arms.
 // Each concentric row is fitted at its own bend angle by tickGrip10.
 const plated=[1,5,6,8,9,12,14,18].includes(id)
 const soft=[7,10,11,17,19].includes(id),rim=plated?plate:soft?seam:dark
 const cuffMat=soft?stock(P.leather,4):id===2?stock('#393e32',5):leather
 const size=.95+.05*width
 const cuff=[[.030,.008],[.035,.025],[.039,.033],[.044,.039],[.048,.042],[.052,.043],
 [.056,.042],[.064,.0418],[.072,.043],[.077,.044],[.084,.045],[.092,.045],[.094,.042],[.095,.0005]]
 function row(a,d,r){
  const bend=1+.018*sin(a*3+.83)+.015*cos(a*7)
  return [cos(a)*r*size*bend,sin(a)*r*width*bend,-d,.85+.083*cos(a*5+.61)+.051*sin(362*d)]
 }
 skin(cuffMat,cuff.length,28,(a,v,i)=>row(a,...cuff[i]),110)
 for(const [d,r,h,m] of [[.049,.043,.003,rim],[.054,.043,.0014,seam],[.078,.045,.005,rim],[.09,.046,.002,plated?gilt:rim]]){
  skin(m,5,28,(a,v)=>row(a,d+(v-.5)*h*2,r-.0011+.0022*sin(pi*v)),110)
 }
 if(plated||id===3||id===13)for(let k=0;k<8;k++){
  const a=k*pi/4
  tag(ball(g,gilt,.041*cos(a),.042*sin(a),-.065,.0038,.0038,.0037,7),110)
 }
}
// Form a connective cuff around the actual wrist direction. Using hand-space
// rest attributes here keeps bow releases independent of this deformation.
function tickGrip10(H,r){
 for(const L of r.limbs){
  const state=L.cuff10||(L.cuff10=bindCuff10(H,L))
  if(!state)continue
  const {dir,inv,axis,q,rot,pos,norm,P,N,rows,v}=state
  dir.copy(L.lower.position).sub(L.hand.position).applyQuaternion(inv.copy(L.hand.quaternion).invert()).normalize()
  if(dir.z>.19){
   // A wrist folded past a right angle retains a round leather edge.
   // Avoid the pole flip at an antiparallel frame during a recovery.
   const xy=Math.max(1e-6,Math.hypot(dir.x,dir.y))
   dir.set(.982*dir.x/xy,.982*dir.y/xy,.189)
  }
  q.setFromUnitVectors(axis,dir)
  const a=pos.array,b=norm.array
  for(const {f,indices} of rows){
   rot.identity().slerp(q,f)
   for(let k=0;k<indices.length;k++){
    const i=indices[k]
    v.fromArray(P,i).applyQuaternion(rot).toArray(a,i)
    v.fromArray(N,i).applyQuaternion(rot).toArray(b,i)
   }
  }
  pos.needsUpdate=norm.needsUpdate=true
 }
}
function bindCuff10(H,L){
 const A=L.hand.children.find(o=>o.isMesh)?.geometry?.attributes
 if(!A?.face)return null
 const rows=new Map(),P=A.restPoint.array,{Vector3:V,Quaternion:Q}=H.T
 for(let k=0;k<A.face.count;k++)if(A.face.array[k]===110){
  const d=-P[3*k+2],key=Math.round(d*1000)
  if(!rows.has(key)){
   // A linear progression across the cuff avoids an inflection and the
   // resulting rolled-back seam on the inside of tightly bent wrists.
   const x=Math.min(1,Math.max(0,(d-.018)/.073))
   rows.set(key,{f:x,indices:[]})
  }
  rows.get(key).indices.push(k*3)
 }
 return {dir:new V(),inv:new Q(),axis:new V(0,0,-1),q:new Q(),rot:new Q(),v:new V(),
  pos:A.position,norm:A.normal,P,N:A.restNormal.array,rows:[...rows.values()]}
}
