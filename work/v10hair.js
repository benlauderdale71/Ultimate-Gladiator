// Groom guides are in head-local millimetres. Fiber tangents are authored
// alongside the mesh so highlights follow each lock under any head rotation.
function groomHair(H,id,head,P){
 const {T}=H,{sin,cos,PI,abs}=Math,TAU=PI*2,V=T.Vector3
 const guides=head.userData.hairLocal||{},scalp=guides.scalp
 delete head.userData.hairLocal
 let seed=0x6de59017^Math.imul(1969,id+19)
 function rand(){seed=Math.imul(seed,1664525)+1013904223|0;return (seed>>>0)/4294967296}
 const sign=()=>2*rand()-1,mix=(a,b,t)=>a+(b-a)*t,sat=x=>Math.max(0,Math.min(1,x))
 const hair=new T.Color(P.hair)
 const swatch=(r,g,b)=>new T.Color().setRGB(hair.r*r,hair.g*g,hair.b*b).getHex()
 const ash=swatch(.43,.34,.39),mid=swatch(1.24,1.16,1.12)
 const shades=[hair.getHex(),ash,mid,swatch(1.8,1.6,1.63)]
 const brown=new T.Color(id===3?'#b66c43':'#71412b')
 const red=new T.Color('#b42a1f')
 const grey=new T.Color('#92877b')
 const color=(a=hair,k=1)=>a.clone().multiplyScalar(k)
 const swerve=(k=1,greyRate=0)=>{
  const src=rand()<greyRate?grey:hair
  return color(src,k*(.44+.93*rand())).lerp(brown,src===hair?.023*rand():0)
 }
 // Fiber strips, tapered locks and braids are one mesh. Only broad guides
 // spend vertices on full round sections. Thin strands have transported sides.
 const xyz=[],normal=[],rgb=[],flow=[],tri=[],face=[],spans=[]
 const V3=(x,y,z)=>new V(x,y,z),pt=a=>new V().fromArray(a)
 const up=V3(0,1,0),front=V3(0,0,1),right=V3(1,0,0)
 const lerpPath=(p,t)=>{
  const a=sat(t)*(p.length-1),i=Math.min(p.length-2,Math.floor(a)),u=a-i
  const v0=p[Math.max(0,i-1)],v1=p[i],v2=p[i+1],v3=p[Math.min(p.length-1,i+2)]
  const t2=u*u,t3=t2*u
  return v1.clone().multiplyScalar(1-2.5*t2+1.5*t3).addScaledVector(v0,-.5*u+t2-.5*t3)
    .addScaledVector(v2,.5*u+2*t2-1.5*t3).addScaledVector(v3,.5*(t3-t2))
 }
 const path=(n,at)=>Array.from({length:n+1},(_,j)=>at(j/n,j))
 function ribbon(points,c,radius,n0=front,group=0,tag=0,N=2,fade=true){
  const start=face.length,L=points.length
  let carried=null
  const t=new V(),a=new V(),b=new V(),u=new V(),v=new V()
  for(let j=0;j<L;j++){
   const p=points[j],f=j/(L-1)
   t.subVectors(points[Math.min(L-1,j+1)],points[Math.max(0,j-1)])
   if(t.lengthSq()<1e-10)t.copy(up)
   t.normalize()
   const norm=typeof n0==='function'?n0(p,f,j):n0
   if(!carried||N===2){
    a.crossVectors(t,norm)
    if(a.lengthSq()<1e-6)a.crossVectors(t,abs(t.x)<.9?right:up)
    if(carried&&a.dot(carried)<0)a.negate()
   }else a.copy(carried).addScaledVector(t,-carried.dot(t))
   if(a.lengthSq()<1e-8)a.crossVectors(t,abs(t.x)<.9?right:up)
   a.normalize()
   if(!carried)carried=new V()
   carried.copy(a);b.crossVectors(a,t).normalize()
   const taper=fade?.86+.22*sin(PI*f)-.823*f**4:1
   const w=typeof radius==='function'?radius(f):radius*taper
   const tone=(.47+.53*Math.sin(f*2.37))*(.97+.051*sin(11*f))+.21*f**4
   for(let side=0;side<N;side++){
    if(N===2){
     v.copy(a).multiplyScalar(side?1:-1)
     u.copy(b).addScaledVector(v,.31).normalize()
    }else{
     v.copy(a).multiplyScalar(sin(side*TAU/N)).addScaledVector(b,cos(side*TAU/N))
     u.copy(v)
    }
    xyz.push((p.x+w*v.x)*.001,(p.y+w*v.y)*.001,(p.z+w*v.z)*.001)
    normal.push(u.x,u.y,u.z);flow.push(t.x,t.y,t.z)
    rgb.push(c.r*tone,c.g*tone,c.b*tone);face.push(tag)
    if(j&&(side===0||N>2)){
     const k=start+N*(j-1)+side,l=start+N*(j-1)+(side+1)%N
     tri.push(k,l,k+N,l,l+N,k+N)
    }
   }
  }
  if(group)spans.push([start,L*N,group])
 }
 // Existing swept meshes provide centerlines for the larger locks, moustaches,
 // cheek hair, plumes and ponytails. Subdivide each surface into secondary
 // bundles. A few whiskers reach the silhouette and curl back independently.
 function comb(q,kind,count,spray,dark=1){
  const g=q.geometry,A=g.attributes,pos=A.position,uv=A.uv
  if(!uv)return
  let n=1
  while(n<pos.count&&uv.getY(n)===0)n++
  const rows=pos.count/n
  if(n<3||rows<2||!Number.isInteger(rows))return
  const grid=[],centers=[],tangent=new Float32Array(pos.count*3)
  for(let j=0;j<rows;j++){
   const center=new V(),points=[]
   for(let i=0;i<n;i++){
    const a=new V().fromBufferAttribute(pos,j*n+i).multiplyScalar(1000)
    center.add(a);points.push(a)
   }
   center.multiplyScalar(1/n)
   grid.push(points);centers.push(center)
  }
  for(let j=0;j<rows;j++)for(let i=0;i<n;i++){
   const t=grid[Math.min(j+1,rows-1)][i].clone().sub(grid[Math.max(0,j-1)][i]).normalize()
   t.toArray(tangent,3*(j*n+i))
  }
  g.setAttribute('fiber',new T.BufferAttribute(tangent,3))
  q.userData.surfaceKind=2
  if(kind)q.userData.hairGroup=kind
  if(!count)return
  const isBeard=kind===2,crest=kind===3||kind===4
  for(let k=0;k<count;k++){
   const a=(k+rand())*TAU/count,p=sign()*PI,w=sign()*.24,loose=k%8===0
   const width=(loose?.29:.35)+rand()*(crest?.69:isBeard?.35:.42)
   const base=kind===1&&id!==18||kind===2?.06+.11*rand():.01
   const end=(loose?1:.81+rand()*.19)
   const path0=[],off=[]
   for(let j=0;j<rows;j++){
    const u=j/(rows-1),s=((a+w*u+.11*sin(u*7+p)+TAU)/TAU*n)%n
    const v=Math.floor(s),vec=grid[j][v].clone().lerp(grid[j][(v+1)%n],s-v).sub(centers[j])
    const dir=vec.clone().normalize()
    const extra=sin(PI*u)*(.59+.59*sin(11*u+p)+(loose?2*spray:.38*spray))+.04+u*u*(1.24+spray*rand())
    const point=centers[j].clone().addScaledVector(vec,1.062).addScaledVector(dir,extra)
    if(j===rows-1&&loose)point.addScaledVector(centers[j].clone().sub(centers[j-1]).normalize(),spray*rand()*3)
    path0.push(point);off.push(dir)
   }
   const nSeg=Math.max(6,Math.min(14,rows*2))
   const points=path(nSeg,t=>{
    const h=lerpPath(path0,mix(base,end,t)),r=t*t*spray*(loose?2.47:1.12)
    h.x+=r*sin(6*t+p)
    h.y+=r*cos(8*t-p)
    h.z+=r*sin(5*t+a)
    return h
   })
   const c=crest?color(red,.45+rand()):swerve(dark,(id===3||id===13)?.012:0)
   ribbon(points,c,width,(_,t)=>lerpPath(off,mix(base,end,t)),kind,q.userData.face===7?7:0)
  }
  if(kind===1){
   // Split the wet silhouette into soft, uneven clumps. Different tip
   // lengths remove the regular sawtooth edge of a single swept section.
   for(let k=0;k<5;k++){
    const a=TAU*(k+rand())/5,phase=TAU*rand(),offset=sign()*14
    const direction=V3(cos(a),0,sin(a))
    const start=.37+rand()*.1,end=.83+rand()*.16
    const points=path(9,t=>{
     const u=mix(start,end,t),p=lerpPath(centers,u),r=9+sin(PI*t)*9+4*t
     p.addScaledVector(direction,r)
     p.x+=sin(phase+9*t)*t*6+cos(a)*t*3
     p.y+=(offset-9)*t
     p.z+=t*5*cos(phase+6*t)
     return p
    })
    ribbon(points,swerve(),2.5+rand()*3.5,direction,kind,0,4)
    for(let i=0;i<2;i++){
     const side=i?1:-1
     const loose=points.map((p,j)=>p.clone().add(V3(side*2+1.7*sin(.7*j+a),-j*.4,side*2)))
     ribbon(loose,swerve(),.67,direction,kind)
    }
   }
  }
 }
 const scalpSet=[7,11,13,16,18,19].includes(id)
 const baseMeshes=head.children.slice()
 for(const q of baseMeshes){
  if(!q.isMesh)continue
  const code=q.userData.face,geom=q.geometry,size=geom.attributes.position.count
  const hex=q.material.color.getHex(),darkHair=shades.includes(hex),uv=geom.attributes.uv
  const sphere=geom.type==='SphereGeometry',cylinder=geom.type==='CylinderGeometry'
  const x=q.position.x*1000,y=q.position.y*1000,z=q.position.z*1000
  const horse=[0,6].includes(id)&&[0x63151a,0xad2227].includes(hex)&&size===28
  const plume=[4,14].includes(id)&&[0x831b13,0xc62c1b,0xdb2227].includes(hex)&&size===36
  if(horse||plume){comb(q,horse?3:4,horse?9:18,horse?2.7:3.6);continue}
  if(id===3&&cylinder&&y<-118&&z>70&&q.material.metalness>.38)q.userData.hairGroup=2
  if(id===4&&sphere&&y<-57&&abs(x)>90&&abs(x)<107&&q.material.metalness>.3)q.userData.hairGroup=5
  if(id===19&&cylinder&&Math.abs(geom.parameters.radiusTop-.0138)<.00001){head.remove(q);continue}
  if(id===18&&cylinder&&hex===0xa12a31){head.remove(q);continue}
  if(!darkHair)continue
  const width=q.scale.x*1000
  if((id===17&&sphere)||(id===19&&size===77&&uv)||(id===18&&size===30&&uv&&!code)||
    (scalpSet&&size===45&&uv&&!code)||(id===3&&sphere&&y<-110&&z>70&&width<12)||
    (id===4&&sphere&&y<-57&&abs(x)>90&&abs(width-11)<.01)||
    (sphere&&abs(y+19)<.1&&abs(z+62)<.1)||
    (id===9&&sphere&&y<-100&&z>45&&width<15)){
     head.remove(q);continue
  }
  if(code===6){
   const pos=geom.attributes.position
   const cap=[3,4,8,9,10,16].includes(id),delta=rand()*.045
   for(let j=0;j<size;j++){
    const x=pos.getX(j),y=pos.getY(j),z=pos.getZ(j)
    const inset=cap?sat((y+.054)/.035):0
    const end=sat((-y-.061)/.13)**2
    pos.setXYZ(j,x*(1-.181*inset),y+end*delta,z*(1-.195*inset))
   }
   geom.computeVertexNormals()
   comb(q,1,id===18?15:13,2.6);continue
  }
  if(code===8&&uv){comb(q,2,12,.87);continue}
  if(code===7){comb(q,0,size>42?22:0,1.2,.74);continue}
  if(code===2){comb(q,0,0,0);continue}
  if(code===8){q.userData.surfaceKind=2;q.userData.hairGroup=2;continue}
  if(uv&&!sphere&&!cylinder&&size===54&&[3,9,12,13].includes(id)){comb(q,2,33,.94,.68);continue}
  if(uv&&!sphere&&!cylinder&&size>=18&&[4,14,16].includes(id)){comb(q,2,46,1);continue}
  if(uv&&!sphere&&!cylinder&&size===42&&id===13){head.remove(q);continue}
  if(sphere&&[19,18,11].includes(id)&&y>72){
   const type=geom.clone(),verts=type.attributes.position,dir=new Float32Array(3*verts.count)
   for(let i=0;i<verts.count;i++)V3(-verts.getY(i),verts.getX(i),.13).normalize().toArray(dir,3*i)
   type.setAttribute('fiber',new T.BufferAttribute(dir,3));q.geometry=type
  }
 }
 // Stagger the short underfur and tapered guard hairs around the felt band.
 if(id===4){
  const fleece=new T.Color('#7c5433'),tip=new T.Color('#a9815b')
  for(let i=0;i<648;i++){
   const a=TAU*(i+rand())/648,phase=rand()*TAU,outer=i%4===0
   const h=48+sign()*4,l=h+sign()*3+3.1*sin(13*a)+(outer?9:4)
   const w=1.7*sin(22*a)+rand()*3,twist=sign()*.063+.068*cos(17*a)
   const pts=path(6,t=>{
    const u=a+t*twist+.016*sin(t*6+phase)
    const spread=1.1+w+(outer?12:8)*sin(t*2.8)+2.3*cos(6*t+phase)
    return V3((121+spread)*sin(u),h-t*l,(137+spread)*cos(u))
   })
   const c=fleece.clone().lerp(tip,outer?rand()*.69:0).multiplyScalar(.38+.91*rand())
   ribbon(pts,c,outer?.3+.77*rand():1.2+2.14*rand(),V3(sin(a),0,cos(a)))
  }
 }
 // A fitted nape sits inside the shell edge. Short cuts fade towards the
 // neckline; longer locks overlap this foundation without entering the crown.
 if(guides.section&&[2,3,4,8,9,10,12,15,17].includes(id)){
  const cropped=[2,12,15,17].includes(id)
  const nape=(a,t,d=0)=>{
   const h=cos(a),side=Math.abs(sin(a))
   const end=cropped?-82+54*side**3+1.2*sin(34*a):-90+45*side**4
   const y=mix(id===17?15:9,end,t),[w,b,f]=guides.section(y)
   const pad=(cropped?1.28:2.36)+d+(cropped?.56:6.4)*t
   return V3((w+pad)*sin(a),y,(f+b)*.5+h*((f-b)*.5+pad))
  }
  const n=47,rows=11,skin=new T.Color(P.skin)
  for(let i=0;i<=n;i++){
   const a=PI+(i/n-.5)*(cropped?3.17:3.42)
   for(let j=0;j<=rows;j++){
    const t=j/rows,p=nape(a,t)
    const edge=cropped?.50*t**3+.07*rand():0
    const c=swerve(.73).lerp(skin,edge)
    xyz.push(.001*p.x,.001*p.y,.001*p.z);rgb.push(c.r,c.g,c.b);face.push(0)
    normal.push(sin(a),0,cos(a));flow.push(.03,-1,-.15)
    if(i&&j){
      const k=face.length-1,l=k-rows-1
      tri.push(k,l,k-1,k-1,l,l-1)
    }
   }
  }
  for(let k=0;k<(cropped?104:155);k++){
   const a=PI+sign()*(cropped?1.53:1.68)
   const end=mix(.43,.994,rand()),bias=sign()*.081
   const curve=path(6,t=>nape(a+bias*t,t*end,.69+(cropped?.41:1.73)*sin(t*PI)))
   ribbon(curve,swerve(.83),cropped?.34:.72,V3(sin(a),0,cos(a)))
  }
 }
 if(id===13&&scalp){
  for(const s of [-1,1])for(let k=0;k<45;k++){
   const u=(k+rand())/45,bias=sign()
   const root=pt(scalp(s*(.08+u*.58),.62+u*.36,-2.75))
   const points=[root,V3(s*(41+u*22),63-16*u,61+5*bias),V3(s*(72+6*u),43-21*u,38+12*u),
    V3(s*(87+5*bias),7-33*u,6+12*bias),V3(s*(82+11*u),-34-14*u,-17+12*bias),
    V3(s*(98+4*bias),-65-29*u,-27),V3(s*(91+7*bias),-124-18*u,-52+9*bias)]
   const curve=path(13,t=>lerpPath(points,t))
   ribbon(curve,swerve(),k%5===0?3.8:.85,V3(.65*s,.13,.71),1,0,k%5===0?4:2)
  }
 }
 // The brow lies in a fanned comb, rising vertically near its inner edge,
 // rolling outward and thinning at the tail. Keep it attached to expressions.
 for(const brow of guides.brow||[]){
  const p=brow.map(pt)
  for(let i=0;i<91;i++){
   const u=.945*(i+rand())/91,h=sign(),side=Math.sign(p[0].x)
   const lean=.045+.111*u+.036*rand(),j=Math.round((p.length-1)*u)
   const r=brow[j][3]
   const points=path(3,t=>{
     const v=Math.min(1.017,u+lean*t),a=lerpPath(p,v)
     const yy=a.y+r*(h*.93-.36+.62*t)+sin(PI*t)*.65+(1-u)**5*t*2
     const xx=a.x+side*(u<.16?-.26:.27)*t
     const z=guides.sculpt(xx,yy)+.42+1.45*sin(PI*t*.84)+.22*h
     return V3(xx,yy,z)
   })
   ribbon(points,swerve(.59),.20+.22*rand(),front,0,2)
  }
 }
 // Tight curls trace a naturally scalloped hairline. Their planes turn
 // independently so the silhouette breaks into fine loops at shallow angles.
 if(id===7||id===17){
  const tall=id===17
  const surface=(a,q)=>{
   const d=(1.54-1.51*q)+.033*sin(12*a)*Math.pow(1-q,5)
   return V3((tall?93:83)*cos(a)*sin(d),(tall?18:29)+(tall?99:80)*cos(d),-10+(tall?104:99)*sin(a)*sin(d))
  }
  if(tall){
    const sections=path(18,t=>{
     const a=t*1.568
     return [.014+.104*sin(a),.093*cos(a),.105*cos(a),0,-.009]
    })
    H.form(head,P.hair,sections,42).userData.surfaceKind=2
  }
  for(let k=0;k<(tall?610:365);k++){
   const a=TAU*((k*.618033)%1),u=.055+.945*(1-Math.acos(.995*rand())*2/PI)
   const p=surface(a,u),dir=p.clone().sub(V3(0,tall?18:29,-10)).normalize()
   const tangent=V3(-sin(a),0,cos(a)),b=dir.clone().cross(tangent)
   const phase=rand()*TAU,r=(tall?3.4:2.5)+rand()*1.9
   const path0=path(7,t=>p.clone().addScaledVector(tangent,r*cos(phase+9*t))
    .addScaledVector(b,r*sin(phase+9*t)).addScaledVector(dir,-2+r*1.57*sin(PI*t)))
   ribbon(path0,swerve(.78),r*(.43+.23*rand()),dir)
  }
 }
 if(scalp&&scalpSet&&id!==7){
  const pony=id===18,braid=id===19
  const swept=id===13||id===16
  const count=braid?177:swept?289:255
  for(let k=0;k<count;k++){
   const a=(k+rand())*TAU/count,fly=k%13===4,wave=sign()
   const start=.977+rand()*.049+(fly?.024:0)
   const end=rand()*.18
   const strand=path(10,t=>{
    const dir=a+.26*sin(a)*t+(swept?.095:.026)*sin(a*5+t*9)*t+.04*wave*t
    const f=mix(start,end,t)
    const offset=.04+(.39+.69*rand())*sin(PI*t)+.2+.55*wave+(fly?6.2:2.7)*sin(PI*t)
    const q=pt(scalp(dir,f,offset))
    if(pony)q.z-=t**5*13
    return q
   })
   ribbon(strand,swerve(),.32+rand()*.59,p=>V3(p.x,p.y+2,p.z+12).normalize())
  }
  // Taper the leading edge into the skin with short, swept-back hairs.
  // The temple peaks and center part deliberately break the straight line.
  if(id!==16){
   const skin=new T.Color(P.skin)
   const cap=baseMeshes.find(q=>q.userData.surfaceKind===2&&q.geometry.attributes.position.count===19*52)
   if(cap){
    const attr=cap.geometry.attributes
    for(let i=0;i<52;i++){
     const a=TAU*i/52
     if(cos(a)<.37)continue
     const c=hair.clone().lerp(skin,.46+.14*cos(13*a))
     attr.color.setXYZ(i,c.r,c.g,c.b)
    }
   }
   for(let k=0;k<225;k++){
    const a=(2*(k+rand())/225-1)*1.09
    const bias=.012*cos(a*14)+.009*sin(a*21)+.021*Math.exp(-a*a*67)
    const start=.993+bias+.034*rand()
    const turn=.007*sin(a*6)+sign()*.014+sin(a)*.025
    const c=swerve(.81).lerp(skin,.053+.247*rand())
    ribbon(path(4,t=>pt(scalp(a+turn*t,start-t*.102,-.94+2.48*sin(t*PI*.71)))),c,
     t=>.058+.23*sin(PI*t),V3(sin(a),.31,cos(a)))
   }
  }
 }
 // Small plaits are three counterweaving guides, with a warm crown at
 // each turn and finer strands following the same helix.
 function plait(path0,radius,cycles,tag,width=.47){
  const n=path0.length-1
  const sides=[],fronts=[]
  let u=right.clone()
  for(let k=0;k<=n;k++){
   const t=path0[Math.min(n,k+1)].clone().sub(path0[Math.max(0,k-1)]).normalize()
   u=u.clone().addScaledVector(t,-u.dot(t)).normalize()
   sides.push(u);fronts.push(u.clone().cross(t).normalize())
  }
  for(let j=0;j<3;j++){
   const track=path0.map((p,k)=>{
    const v=k/n,a=v*cycles*TAU+TAU*j/3,rad=radius(v)
    return p.clone().addScaledVector(sides[k],rad*.52*sin(a))
      .addScaledVector(fronts[k],rad*.38*sin(2*a+.7))
   })
   ribbon(track,swerve(.96),t=>radius(t)*width,front,tag,0,5,false)
   for(let h=0;h<2;h++){
    const k0=h?1:-1
    const wisp=track.map((p,k)=>p.clone().addScaledVector(sides[k],radius(k/n)*.21*k0)
       .addScaledVector(fronts[k],radius(k/n)*-.465))
    ribbon(wisp,swerve(1.41),.55,front,tag)
   }
  }
 }
 if(id===3||id===4){
  for(const s of [-1,1]){
   const track=path(32,t=>id===3?V3(s*(56-16*t),-110-106*t,79+17*t):V3(s*(92+13*t),-49-166*t,2+55*t))
   plait(track,t=>(id===3?11:12)*(.99-.65*t**11),4.41,id===3?2:5,.55)
  }
 }
 if(id===9){
  for(let k=-4;k<=4;k++){
   const x=k*.303
   const guide=path(23,t=>{
    const r=1-t*.59
    return V3((70-36*t)*sin(x)+1.6*sin(14*t+k),-108-117*t+23*abs(x),46+27*t+57*r*cos(x))
   })
   plait(guide,t=>(11-4*t)*(1-.85*t**7),3.17,2,.62)
  }
 }
 if(scalp&&id===19){
  for(let j=-6;j<=6;j++){
   const a=j*.238
   const guide=path(34,t=>{
    const angle=a+.36*t*sin(a),point=pt(scalp(angle,.979-.88*t,4+4.3*sin(PI*t)))
    point.z-=34*t**5
    return point
   })
   plait(guide,t=>6.55*(.63+.52*sin(PI*t)),4.09,0,.62)
   if(j%2===0){
    const i=6+Math.round(1.5*cos(j*1.73))
    const p=guide[i],q=guide[i+2]
    H.rod(head,H.mat(P.gold,.69,.35),p.clone().multiplyScalar(.001).toArray(),q.clone().multiplyScalar(.001).toArray(),.0084,.0087,13)
   }
  }
 }
 if(id===19||id===11||id===18){
  const agg=id===19,rx=agg?82:50,ry=agg?81:45,rz=agg?82:54
  const base=V3(0,agg?76:109,agg?-88:-46)
  for(let k=0;k<112;k++){
   const a=(k+sign()*.31)*TAU/112
   const radius=1.013+.017*sin(a*16)+.018*sign()
   const track=path(13,t=>{
    const b=a+t*.94,c=PI*(.015+t*.97)
    return base.clone().addScaledVector(V3(sin(c)*cos(b)*rx,ry*sin(c)*sin(b),rz*cos(c)),radius)
   })
   ribbon(track,swerve(),.74+rand()*.84,p=>p.clone().sub(base).normalize())
  }
 }
 // Break the cheek line where chin hair becomes a fuller end. Starts are
 // tucked into the cheek, avoiding floating stubble under the jaw.
 if([3,9,13].includes(id)&&guides.sculpt)for(const s of [-1,1]){
  for(let k=0;k<118;k++){
   const f=rand(),x=(25+43*f)*s,y=-112+f*48+4.9*sign(),z=guides.sculpt(x,y)
   const target=V3(s*(12+39*f),-128+f*12+2*sign(),96-f*f*13)
   const p=V3(x,y,z-.32)
   const strand=path(5,t=>p.clone().lerp(target,t).add(V3(1.2*sin(t*5),-2.3*sin(PI*t),4.7*sin(PI*t))))
   ribbon(strand,swerve(.93,.027),.36+rand()*.83,front,2)
  }
  for(let k=0;k<52;k++){
   const x=s*(k+rand())*.31,y=-106-.28*abs(x)+2*sign()
   const z=guides.sculpt(x,y)
   const target=V3(x*.77+sign()*2,-127+sign()*3,101+2*sign())
   const strand=path(4,t=>V3(x,y,z-.56).lerp(target,t).add(V3(.42*sin(8*t),0,2.6*sin(PI*t))))
   ribbon(strand,swerve(.83,.017),.39+rand()*.49,front,2)
  }
 }
 if(id===18||id===13)for(const s of [-1,1]){
  const tail=id===18
  const direct=tail?
    [[55,24,71],[68,8,56],[73,-14,42],[76,-34,36],[79,-72,40],[84,-109,42]]:
    [[58,23,62],[76,19,35],[82,-4,27],[78,-35,20],[87,-67,34],[84,-91,22]]
  const root=direct.map(pt)
  for(let k=0;k<42;k++){
   const bend=sign(),end=mix(.51,1,rand())
   const curve=path(10,t=>{
    const p=lerpPath(root,t*end)
    p.x=s*(p.x+4.5*bend+3.8*sin(t*6+2*bend))
    p.z+=4.8*bend+1.9*cos(9*t)
    return p
   })
   ribbon(curve,swerve(.85),.39+.71*rand(),V3(.63*s,.06,.74),1)
  }
 }
 // Lip-rooted whiskers are laid in rows pointing away from the philtrum.
 // Their root follows the face sculpt and the free end follows the style.
 if(guides.whiskers&&guides.sculpt){
  const {wide,mouth,lipY}=guides.whiskers
  const short=[0,6,4,14].includes(id),streak=id===13||id===3?.036:.009
  const end=wide?58:short?30:42
  const soft=(a,b,x)=>{let t=sat((x-a)/(b-a));return t*t*(3-2*t)}
  for(const side of [-1,1]){
   const bias=sign()*1.25,droop=short?7:id===13?12:15
   function lip(q,h){
    const u=q*end,x=side*u
    const tipped=wide?soft(.58,1.03,q):0
    const y=lipY+9.6-1.4*Math.exp(-u*u/19)+.63*sin(id*.72+u*.25)+q*bias+1.2*sideBias(side)
      -Math.min(11,4.31*(u/mouth)**2)-droop*q**3*(1-tipped)+tipped*5.27
    const width=(short?4.27:6.27)*(1-.758*q**5)*(.62+.55*soft(0,.28,q))
    const surface=guides.sculpt(x,y)
    const loose=wide?16*tipped:1.7*q*q
    const yy=y+h*width
    const zz=.67*surface+.33*guides.sculpt(x,yy)+2.5+loose+width*.79*(1-h*h)
    return V3(x,yy,zz)
   }
   function sideBias(s){return s*.41*sin(id*2.33)}
   // An irregular core under the finer comb avoids a hard helmet-like edge.
   for(let j=0;j<10;j++){
     const v=(j-4.5)/5.1,start=(short?.009:-.014)+.032*rand(),stop=.83+.17*rand()
     let p=path(12,t=>lip(mix(start,stop,t),v+.086*sin(7*t+j)))
     ribbon(p,swerve(.73),t=>(.52+1.21*Math.sqrt(Math.max(0,sin(PI*t))))*(1-.54*t*t),front,0,7)
   }
   for(let j=0;j<(short?102:142);j++){
     const q=rand(),h=sign(),temp=sign(),stray=j%13===0
     const start=(short?.006:-.018)+q*(wide?.68:.51),stop=Math.min(1.036,start+(.11+rand()*.69)*(.66+.34*q))
     const points=path(7,t=>{
       const a=1-(1-t)**1.43
       const v=mix(.48+h*.46,h-1.25,a)+temp*.13*sin(8*t)
       const p=lip(mix(start,stop,t),Math.max(-1,Math.min(1,v)))
       p.y+=mix(1.92*temp,2.5*temp-1.03,t)+sin(5*t+q*32)+.94
       p.z+=.52+rand()*.33+(stray?2.3:1.09)*sin(PI*t)+.89*h
       p.x+=side*temp*(stray?4.8:2.92)*t
       if(t===0)p.z=guides.sculpt(p.x,p.y)-.12
       return p
     })
     ribbon(points,swerve(.88,streak),stray?.17+.24*rand():.32+.32*rand(),front,0,7)
   }
  }
 }
 // A textured jawline built on the skin, with transitions from temple
 // stubble into longer clumps. Beard lengths and chin width differ by style.
 if(guides.beard&&guides.sculpt){
  const large=[3,9,13].includes(id),long=id===3||id===9
  for(const s of [-1,1]){
   for(let k=0;k<(large?284:164);k++){
    const u=rand(),f=k%11===0
    const cheek=large?u:.36*u
    let x=cheek*67
    const root=-108+Math.pow(cheek,2.54)*68+5.81*sign()-5.9*Math.exp(-Math.pow((x-13)/7,2))
    const y0=Math.min(root,-107+Math.max(0,x-19)*1.29+3*sign())
    const x0=x*s,z0=guides.sculpt(x0,y0)
    const hairline=68*cheek,zz=mix(99,36,cheek**1.78)
    const lower=Math.min(-117+23*cheek,root-12)-14*rand()
    const base=V3(x0,y0,z0-.72)
    const mid=V3(s*(hairline+4*sign()),lower,zz+3*sign())
    const follow=V3(s*(hairline*.78+4*sign()),Math.min(lower-3,-131+11*cheek)-6*rand(),90-29*cheek+2*sign())
    const twist=rand()*TAU,coarse=rand()
    const ctr=[base,base.clone().lerp(mid,.49).add(V3(3*s,-1.2,3+4*coarse)),mid,follow]
    if(long)ctr.push(V3(mid.x*(.59+.21*coarse)+sign()*2,lower-45-rand()*49,94-26*cheek+5*sign()))
    const h=st=>lerpPath(ctr,st)
    const end=mix(.47,1,rand())
    const pts=path(long?8:6,t=>{
     let v=h(t*end),a=twist+t*(9+3*coarse)
     v.x+=sin(a)*1.57*t*s;v.z+=sin(a*1.57)*1.14*t
     if(v.y>-138&&t>0){
       const [width]=guides.section(v.y)
       if(Math.abs(v.x)<width)v.z=Math.max(v.z,guides.sculpt(v.x,v.y)+.36+2.13*sin(PI*t))
     }
     if(f)v.z+=3*sin(PI*t*.77)
     return v
    })
    const tint=swerve(.91,(id===3||id===13)?.039:.013)
    ribbon(pts,tint,f?.26:.35+.66*coarse,V3(s*u*.38,-.06,.9),2)
   }
  }
 }
 // Secondary fuzz bridges the nape and the jaw behind the jaw angle. Anchor
 // each sideburn along a section of the skull rather than a straight strip.
 if([3,9,12,13].includes(id)){
  for(const s of [-1,1]){
   const strand=(u,j)=>{
    const angle=1.077+u*.54-Math.pow(j,1.74)*(.33+.21*u)
    const y=-9-117*j+u*12+4.1*sin(6.2*u+3*j)
    const [w,b,f]=guides.section(y)
    const x=s*w*sin(angle),z=cos(angle)>0?guides.sculpt(x,y):.5*(b+f)
    return V3(x+s*(.8+4.24*j+1.2*sin(u*41)),y,z+1+5.2*j)
   }
   for(let i=0;i<96;i++){
    const u=(i+rand())/96,h=rand(),phase=sign()*PI
    const start=rand()*.16,end=.71+rand()*.29
    const pts=path(8,t=>{
      let p=strand(u,mix(start,end,t))
      p.x+=s*(2.8*h-1.2+sin(phase+7*t))
      p.y+=h*8*t+2.65*cos(i*5.43)
      p.z+=2.81*sign()+1.78*cos(phase+6*t)
      return p
    })
    ribbon(pts,swerve(.77,.017),t=>.16+(i%6?1.01:2.21)*sin(PI*t)**.56,V3(.53*s,0,.93),2)
   }
  }
 }
 if([4,14,16].includes(id))for(let k=0;k<155;k++){
  const x=sign()*21,phase=rand()*.47
  const y0=-110-13*abs(x/22)+4*sign(),z=guides.sculpt(x,y0)
  const v=V3(x,y0,z-.54)
  const root=V3(x*.71,-132,103-.54*abs(x))
  const end=V3(.23*x,-143-21*rand()-(id===4?15:0),87+4*sign())
  const pts=path(6,t=>lerpPath([v,root,end],t*(.8+.19*phase)))
  ribbon(pts,swerve(.71),.41+.67*rand(),front,2)
 }
 const ranges=[]
 let count=0
 head.traverseVisible(q=>{
   if(!q.isMesh)return
   const n=q.geometry.attributes.position.count
   if(q.userData.hairGroup)ranges.push([count,n,q.userData.hairGroup])
   count+=n
 })
 if(face.length){
  const geometry=new T.BufferGeometry()
  for(const [name,values,dim] of [['position',xyz,3],['normal',normal,3],['fiber',flow,3],['color',rgb,3],['face',face,1]])
   geometry.setAttribute(name,new T.Float32BufferAttribute(values,dim))
  geometry.setIndex(tri)
  const groom=H.mesh(head,geometry,H.mat('#ffffff',0,.62))
  groom.userData.surfaceKind=2
  for(const [start,n,k] of spans)ranges.push([count+start,n,k])
 }
 head.userData.hairSpans=ranges
}

// Build streams once. Short cropped hair follows the skin. Loose locks,
// plaits, chin hair, crests and helmet tails have separate inertia and roots.
function setupHair(H,r){
 const spans=r.head.userData.hairSpans||[]
 delete r.head.userData.hairSpans
 r.groom=null
 if(!spans.length)return
 const attr=r.head.children[0].geometry.attributes
 const position=attr.position,base=r.expression?.base||position.array.slice()
 const streams=[]
 let size=0
 for(const [start,n,kind] of spans){
  for(let i=start;i<start+n;i++){
   const j=i*3,x=base[j],y=base[j+1],z=base[j+2]
   let d=0
   if(kind===1)d=(r.id===18&&z<-.072)?Math.max((-z-.075)/.218,(-y+.007)/.131):(-y-.023)/.185
   if(kind===2)d=(-y-.104)/.134
   if(kind===3)d=(Math.hypot(r.id===6?x:z+.009,y-(r.id===6?.031:.008))-.134)/.084
   if(kind===4)d=(-z-.021)/.237
   if(kind===5)d=(-y-.024)/.192
   if(!(d>0))continue
   d=Math.min(1,d)
   const key=kind*2+(x<0?0:1)
   const s=streams[key]||(streams[key]={kind,sign:x<0?-1:1,j:[],w:[],x:0,y:0,z:0,dx:0,dy:0,dz:0})
   s.j.push(j);s.w.push(d*d*(1.76-.76*d));size++
  }
 }
 if(!size)return
 const groups=streams.filter(Boolean)
 for(const s of groups){s.j=Uint32Array.from(s.j);s.w=Float32Array.from(s.w)}
 position.setUsage(H.T.DynamicDrawUsage)
 r.groom={groups,base,position,size,lastPos:new H.T.Vector3(),prevVel:new H.T.Vector3(),q:new H.T.Quaternion(),v:new H.T.Vector3()}
}
function tickHair(H,r,p,dt,clock,effort=0,hurt=0){
 const g=r.groom
 if(!g||!dt)return
 const {base,position,groups,q,v}=g,xyz=position.array
 const actor=p.actorRef||p,reset=g.owner!==actor
 const limit=(x,r)=>Math.max(-r,Math.min(r,x))
 const velocity=(p.vx||0)*(p.dir||1)
 v.copy(r.head.position).sub(g.lastPos).divideScalar(Math.max(.3,dt))
 v.x+=velocity/196;v.y-=(p.v||0)/196
 const ax=reset?0:limit(v.x-g.prevVel.x,.097),ay=reset?0:limit(v.y-g.prevVel.y,.095)
 const az=reset?0:limit(v.z-g.prevVel.z,.048)
 const spin=reset?0:limit(r.head.rotation.y-g.yaw,.21)
 g.owner=actor;g.yaw=r.head.rotation.y;g.lastPos.copy(r.head.position);g.prevVel.copy(v)
 const sub=Math.max(1,Math.ceil(dt)),h=dt/sub
 q.copy(r.head.quaternion).invert()
 const chestInHead=q.clone().multiply(r.chest.quaternion),mat=new H.T.Matrix4().makeRotationFromQuaternion(chestInHead).elements
 const c0=mat[0],c1=mat[1],c2=mat[2],d0=mat[4],d1=mat[5],d2=mat[6],e0=mat[8],e1=mat[9],e2=mat[10]
 v.copy(r.chest.position).sub(r.head.position).applyQuaternion(q)
 const cx=v.x,cy=v.y,cz=v.z
 const jaw=.0028*(r.expression?.mouth||0),t=r.head.rotation.x
 for(const s of groups){
  const {j,w,kind:k,sign}=s
  if(reset)s.x=s.y=s.z=s.dx=s.dy=s.dz=0
  const plume=k===3||k===4,beard=k===2
  const flex=plume?k===3?.0075:.046:beard?.013:k===5?.021:r.id===18?.041:.025
  const stiff=plume?.142:beard?.203:k===5?.121:.092
  const phase=k+clock*(1.74+.09*k)+sign*.27
  const wind=limit(velocity*.045+(p.dash?.42:0),.87)
  const gx=flex*(.14*Math.sin(phase)+.042*sign+.044*Math.sin(phase*2.4))
  const gz=flex*limit(.23*Math.cos(phase*.75)-wind-.38*effort+.35*hurt-(plume?-.53:t)*.62,1)
  const gy=flex*limit(.12*Math.sin(phase*.92)-.02+.65*Math.abs(wind)-.045*(p.v||0),1)
  s.dx+=flex*limit(az*9+spin*3,1)
  s.dy+=flex*limit(-ay*6-.6*spin,.68)
  s.dz+=flex*limit(-ax*6.1+sign*spin*.62,.7)
  const drag=Math.pow(beard?.67:.733,h)
  for(let m=0;m<sub;m++){
   s.dx=limit((s.dx+(gx-s.x)*h*stiff)*drag,flex*.39)
   s.dy=limit((s.dy+(gy-s.y)*h*stiff)*drag,flex*.35)
   s.dz=limit((s.dz+(gz-s.z)*h*stiff)*drag,flex*.49)
   s.x=limit(s.x+s.dx*h,flex);s.y=limit(s.y+s.dy*h,flex*.81);s.z=limit(s.z+s.dz*h,flex)
  }
  for(let a=0;a<j.length;a++){
   const i=j[a],weight=w[a]
   let x=base[i]+s.x*weight,y=base[i+1]+(s.y-(beard?jaw:0))*weight,z=base[i+2]+s.z*weight
   // Fit free ends to the moving collar, in the chest's own coordinate frame.
   if(!plume&&y<-.109){
    const dx=x-cx,dy=y-cy,dz=z-cz
    const Y=d0*dx+d1*dy+d2*dz
    if(Y<.612){
     const X=c0*dx+c1*dy+c2*dz,Z=e0*dx+e1*dy+e2*dz
     const a=Math.min(1,Math.max(0,(.561-Y)/.133)),f=a*a*(3-2*a)
     const rx=.075+.154*f,rz=.077+.086*f
     const m=X*X/(rx*rx)+Z*Z/(rz*rz)
     if(m<1){
      const push=Math.min(.041*weight,.79*(1-Math.sqrt(m))*rz)
      const dist=Math.max(.033,Math.sqrt(X*X+Z*Z))
      const px=X/dist*push,pz=Z/dist*push
      x+=c0*px+e0*pz;y+=c1*px+e1*pz;z+=c2*px+e2*pz
     }
    }
   }
   xyz[i]=x;xyz[i+1]=y;xyz[i+2]=z
  }
 }
 position.needsUpdate=true
}
