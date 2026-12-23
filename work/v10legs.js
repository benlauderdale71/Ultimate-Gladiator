// Transport the lower body's cross sections in the anatomical frames of
// the two legs. The combat skeleton stays unchanged. Shape data is built
// once at costume load and never read back from the preceding animation.
function legs10({T,r,mesh,geo,pt,no,ji,wt,src,joints,n,pivot}){
 const V=T.Vector3,Q=T.Quaternion,M=T.Matrix4
 const trim=(x,a=0,b=1)=>Math.max(a,Math.min(b,x)),mix=(a,b,u)=>a+(b-a)*u
 function ease(a,b,x){const t=trim((x-a)/(b-a));return t*t*(3-2*t)}
 const abs=Math.abs,hyp=Math.hypot,pi=Math.PI,axisY=new V(0,1,0)
 const floor=0.0015,rows=128,step=1/rows,ring=20
 const A=geo.attributes.position.array,B=geo.attributes.normal.array,I=geo.index.array
 const profiles=[],sides=[]
 for(const name of ['Right','Left']){
  const limb=r.limbs.find(a=>a.sign===(name==='Right'?-1:1))
  const upper=src[name+'UpLeg'].clone(),knee=src[name+'Leg'].clone(),foot=src[name+'Foot'].clone()
  const toes=src[name+'ToeBase']
  // Some sources place the pelvis above the waist, or the shin pivot on
  // a hanging panel. Limit these markers before measuring the actual mesh.
  const length=trim((src.LeftArm.y+src.RightArm.y)*.5/1.38,.913,1.05)
  upper.y=trim(upper.y,.8*length,pivot.y+.009)
  // The SEAL's black pad has a hinge around 47.8 cm from the sole.
  // The original bind marker sits above the cushion, in the trouser thigh.
  if(r.id===2){knee.y=.478;knee.z=-.051}
  else knee.y=trim(knee.y,.465*length,.548*length)
  foot.y=trim(foot.y,.105,.147)
  sides.push({limb,name,upper,knee,foot,toes,rows:new Float32Array((rows+1)*16)})
 }
 // Slice the indexed surface in horizontal planes. The closest intersection
 // in each direction is usually the leg, while a cape, split skirt or apron
 // intersects the same ray farther away. No per-frame ray casting is needed.
 const h0=.107,dy=.035,bands=22,ca=[],sa=[]
 for(let k=0;k<ring;k++){ca.push(Math.cos(k*2*pi/ring));sa.push(Math.sin(k*2*pi/ring))}
 const cross=Array.from({length:bands},()=>[])
 for(let j=0;j<I.length;j+=3){
  const a=I[j]*3,b=I[j+1]*3,c=I[j+2]*3
  const ya=pt[a+1],yb=pt[b+1],yc=pt[c+1]
  let k=Math.max(0,Math.ceil((Math.min(ya,yb,yc)-h0)/dy)),hi=Math.min(bands-1,Math.floor((Math.max(ya,yb,yc)-h0)/dy))
  for(;k<=hi;k++){
   const y=h0+dy*k,list=cross[k]
   for(let t=0;t<3;t++){
    const u=t===0?a:t===1?b:c,v=t===0?b:t===1?c:a
    if((pt[u+1]>y)===(pt[v+1]>y))continue
    const f=(y-pt[u+1])/(pt[v+1]-pt[u+1])
    list.push(mix(pt[u],pt[v],f),mix(pt[u+2],pt[v+2],f))
   }
  }
 }
 function probe(x,z,lines){
  const edge=new Float32Array(ring).fill(.305)
  for(let i=0;i<lines.length;i+=4){
   const ax=lines[i]-x,az=lines[i+1]-z,dx=lines[i+2]-lines[i],dz=lines[i+3]-lines[i+1]
   const det=ax*dz-az*dx
   for(let k=0;k<ring;k++){
    const den=ca[k]*dz-sa[k]*dx
    if(abs(den)<1e-9)continue
    const t=det/den
    if(t>.006&&t<edge[k]){
     const f=(sa[k]*ax-ca[k]*az)/den
     if(f>=0&&f<=1)edge[k]=t
    }
   }
  }
  return edge
 }
 const linear=(s,y)=>{
  const {upper:h,knee:k,foot:f}=s
  return y>=k.y?k.clone().lerp(h,trim((y-k.y)/(h.y-k.y))):f.clone().lerp(k,trim((y-f.y)/(k.y-f.y)))
 }
 for(const s of sides){
  const {upper:h,knee:k,foot:f}=s
  const profile=cross.map((lines,j)=>{
   const y=h0+dy*j,p=linear(s,y)
   let x=p.x,z=p.z
   for(let iteration=0;iteration<2;iteration++){
    const e=probe(x,z,lines)
    let dx=0,dz=0
    for(let d=0;d<ring;d++){
      const r=Math.min(e[d],y<.29?.088:y<.58?.107:.133)
      dx+=r*ca[d];dz+=r*sa[d]
    }
    x=p.x+trim(x-p.x+dx*1.45/ring,-.024,.024)
    z=p.z+trim(z-p.z+dz*1.45/ring,-.026,.026)
   }
   const edge=probe(x,z,lines)
   const radius=[...edge].sort((a,b)=>a-b)[ring/2]
   return {x,z,y,edge,radius}
  })
  profiles.push(profile)
  for(const [p,amount] of [[f,.57],[k,.55],[h,.25]]){
   const j=trim(Math.round((p.y-h0)/dy),1,bands-2)
   for(const c of ['x','z']){
    const d=profile[j][c]*.5+.25*(profile[j-1][c]+profile[j+1][c])
    p[c]=mix(p[c],d,amount)
   }
  }
  s.radius=trim(profile[Math.round((k.y-h0)/dy)].radius,.051,.096)
  s.calf=trim(profile[5].radius,.033,.095)
  s.sole=[]
 }
 // Infer how far the boot turns outward independently of its bind joint.
 // Measuring the actual support polygon also handles tall heels, curled
 // soles and different foot heights on the left and right side.
 for(let i=0;i<pt.length;i+=3){
  if(pt[i+1]>.083)continue
  const d0=hyp(pt[i]-sides[0].foot.x,pt[i+2]-sides[0].foot.z),d1=hyp(pt[i]-sides[1].foot.x,pt[i+2]-sides[1].foot.z)
  sides[d1<d0?1:0].sole.push(i)
 }
 for(const s of sides){
  const {foot:f,toes:t,sole}=s
  let yaw=trim(Math.atan2(t.x-f.x,t.z-f.z),-.67,.67)
  const low=new Float32Array(20).fill(9),points=[]
  let front=-9,back=9
  for(const i of sole){
    const x=pt[i]-f.x,z=pt[i+2]-f.z
    const d=x*Math.sin(yaw)+z*Math.cos(yaw)
    front=Math.max(front,d);back=Math.min(back,d)
  }
  let toeX=0,toeZ=0,count=0
  for(const i of sole){
    const x=pt[i]-f.x,z=pt[i+2]-f.z,y=pt[i+1]
    const d=x*Math.sin(yaw)+z*Math.cos(yaw)
    if(d>mix(back,front,.71)){toeX+=x;toeZ+=z;count++}
    const j=trim(Math.floor((d-back)/(front-back+.0001)*20),0,19)
    if(y<low[j]){low[j]=y;points[j]=i}
  }
  if(count>2)yaw=mix(yaw,trim(Math.atan2(toeX,toeZ),-.69,.69),.74)
  s.yaw=yaw
  s.bootY=trim(.116/f.y,.84,1.032)
  s.bootX=trim(.264/Math.max(.2,front-back),.9,1.105)
  s.support=points.filter(i=>i!=null).map(i=>new V((pt[i]-f.x)*s.bootX,(pt[i+1]-f.y)*s.bootY,(pt[i+2]-f.z)*s.bootX))
 }
 // A bilateral mask distinguishes wrapped fabric from two separate
 // trouser legs. Filtering along the UV-welded surface keeps pleats intact.
 const raw=new Float32Array(n),cloak=new Float32Array(n),active=[]
 const full=[4,5,9,11,17,19].includes(r.id)
 const cape=[0,5,6,12,18].includes(r.id)
 const side0=sides[0],side1=sides[1]
 const cutoff=Math.min(.995,pivot.y+.043)
 for(let i=0;i<n;i++){
  const p=i*3,x=pt[p],y=pt[p+1],z=pt[p+2]
  if(y>cutoff||abs(x)>.54)continue
  const j=trim(Math.round((y-h0)/dy),0,bands-1)
  const d0=profiles[0][j],d1=profiles[1][j]
  const mid=.5*(d0.x+d1.x)
  const profile=x>mid?d1:d0
  const dx=x-profile.x,dz=z-profile.z,len=hyp(dx,dz)
  const theta=(Math.atan2(dz,dx)/2/pi+1)*ring,t=Math.floor(theta)
  const wall=mix(profile.edge[t%ring],profile.edge[(t+1)%ring],theta-t)
  const base=ease(.125,.32,y)
  const limit=trim(profile.radius*1.45,.079,y>.48?.146:.112)
  const outer=ease(.007,.038,len-Math.min(wall,limit))*base
  const open=ease(.106,.017,abs(x-mid))*ease(.071,.125,abs(z-profile.z))*base
  const shell=r.id===11?ease(.178,.302,y):0
  raw[i]=Math.max(shell,outer,open*(full?1:.81),ease(limit+.004,limit+.056,len)*base)
  if(cape)cloak[i]=Math.max(outer,ease(limit+.004,limit+.06,len)*base)*ease(-.125,-.175,z)
  active.push(i)
 }
 for(const a of [raw,cloak]){
  if(a===cloak&&!cape)continue
  const accum=new Float32Array(n),div=new Uint16Array(n)
  for(let pass=0;pass<3;pass++){
    accum.fill(0);div.fill(0)
    for(let j=0;j<I.length;j+=3){
      const i=I[j],k=I[j+1],l=I[j+2]
      if(!a[i]&&!a[k]&&!a[l])continue
      accum[i]+=a[k]+a[l];accum[k]+=a[l]+a[i];accum[l]+=a[i]+a[k]
      div[i]+=2;div[k]+=2;div[l]+=2
    }
    for(const i of active)if(div[i])a[i]=.41*a[i]+.59*accum[i]/div[i]
  }
 }
 const sync=new Map(),data=[]
 const bias=side0.foot.x+side1.foot.x
 for(const i of active){
  const p=3*i,x=pt[p],y=pt[p+1],z=pt[p+2]
  const influence=ease(cutoff,pivot.y-.157,y)
  if(influence<.0001)continue
  const a=linear(side0,y),b=linear(side1,y)
  const mid=mix(.5*bias,.5*(a.x+b.x),ease(.1,.226,y))
  const cloth=trim(raw[i]),back=trim(cloak[i])
  let wl=0,wr=0
  for(let k=i*4;k<i*4+4;k++){
   if(wt[k]===0)continue
   const bone=joints[ji[k]][0]
   if(bone.startsWith('Left'))wl+=wt[k]
   if(bone.startsWith('Right'))wr+=wt[k]
  }
  // Use signed skin weights across shared panels. For a separate boot
  // use one frame all the way to the sole, including the inside edge.
  const radius=full?.125:.097
  const width=mix(.023,radius,ease(.151,.412,y))
  const sideGeo=ease(-width,width,x-mid)
  const orig=(wl+wr)>2?wl/(wl+wr):sideGeo
  const separate=+((x-a.x)**2+(z-a.z)**2>(x-b.x)**2+(z-b.z)**2)
  const bridge=r.id===17?ease(.051,.129,y):ease(.114,.288,y)
  const source=(.76+.19*cloth)*ease(.13,.24,y)
  let side=mix(separate,mix(sideGeo,orig,source),bridge)
  if(r.id===17)side=mix(side,ease(-.083,.083,x),ease(.078,.125,y)*ease(.085,.119,abs(z)))
  const identity=Math.round(1e5*x)+'/'+Math.round(1e5*y)+'/'+Math.round(1e5*z)
  if(!sync.has(identity))sync.set(identity,[side,cloth,back])
  const [s,f,c]=sync.get(identity)
  const h=trim(y/step,0,rows-.001)
  const gather=full||r.id===18||cape?ease(.112,.35,y)*ease(.784,.42,y)*Math.max(f,.72*c)*ease(.036,.136,hyp(x-mid,z)):0
  data.push(p,Math.floor(h)*16,h%1,s,influence,f,c,gather)
 }
 const list=Float32Array.from(data)
 // Fit in bind space, then transport the offsets with the leg rings.
 // The same rings still drive the exported motion and combat skeleton.
 const contour=new Float32Array(pt.length)
 const bare=[6,7,10,17,19].includes(r.id),plate=[0,12,14,15].includes(r.id)
 const fitted=bare?.128:plate||full?.039:.074
 const bell=(value,center,span)=>Math.exp(-(((value-center)/span)**2))
 for(let j=0;j<list.length;j+=8){
   const i=list[j],y=pt[i+1],s=sides[+(list[j+3]>.5)]
   const center=linear(s,y),dx=pt[i]-center.x,dz=pt[i+2]-center.z
   const mask=1-Math.max(list[j+5],list[j+6])
   const calf=bell(y,.68*s.knee.y,.092),knee=bell(y,s.knee.y,.062)
   const shin=ease(.08,.142,y)*ease(.92,.74,y)*ease(.16,.084,hyp(dx,dz))
   const shape=fitted*(calf*(.68+.76*ease(.02,-.04,dz))+.46*knee+.39*bell(y,s.knee.y+.16,.14))
   const ankle=bell(y,.153,.052)*(bare?.135:.048)
   const sx=Math.sin(s.yaw),sz=Math.cos(s.yaw)
   const along=dx*sx+dz*sz,across=dx*sz-dz*sx
   const shoe=ease(.20,.087,y),inside=ease(-.024,.044,across*(s===side0?1:-1))
   const arch=inside*bell(along,.043,.041),toe=bell(along,.121,.05)
   const width=.039+.077*toe-.064*arch+(r.id===2?.046:0)
   const longer=along*(r.id===3?.012:.052)
   const lip=r.id===7?0:.0024*bell(y,bare?.015:.026,.006)
   const scale=shin*(shape+ankle)+lip/Math.max(.04,hyp(dx,dz))
   contour[i]=mask*(dx*scale+shoe*(sz*across*width+sx*longer))
   contour[i+1]=mask*shoe*((bare?.008:.004)*arch*ease(.04,.009,y)+.006*toe*ease(.008,.055,y))
   contour[i+2]=mask*(dz*scale+shin*fitted*(.027*knee*ease(-.02,.04,dz)-.018*calf)+shoe*(sz*longer-sx*across*width))
 }
 const down=new V(0,-1,0),localX=new V(1,0,0),localZ=new V(0,0,1)
 const mat=new M(),qRow=new Q(),pivot3=new V(),t0=new V(),t1=new V()
 function place(s,visual){
  const {limb:L,foot:f,knee:k,upper:h,rows:pal,yaw}=s
  const turn=r.waist.quaternion
  const H=h.clone().sub(pivot).applyQuaternion(turn).add(r.waist.position).lerp(L.thigh.position,.49)
  const K=L.shin.position.clone(),F=L.foot.position.clone()
  const lift=ease(.115,.365,F.y)
  const qBoot=L.foot.quaternion.clone().multiply(new Q().setFromAxisAngle(axisY,pi*.5-.76*yaw))
  if(visual&&r.id===2){
   const rear=L.sign<0,load=1-lift
   F.x+=(rear?.055:-.034)*load
   K.x+=(rear?.042:-.02)*load
   qBoot.slerp(new Q().setFromAxisAngle(axisY,(rear?67:94)*pi/180-yaw),load)
  }
  // A kicking foot should turn with the shin. Only constrain the hidden
  // ankle beyond the comfortable plantar- and dorsiflexion range.
  const aim=F.clone().sub(K).normalize(),sole=localZ.clone().applyQuaternion(qBoot)
  const incidence=Math.asin(trim(aim.dot(sole),-1,1))
  const excess=incidence-trim(incidence,-.47,.76)
  if(abs(excess)>.0001&&lift>0){
   const axis=aim.clone().cross(sole).normalize()
   qBoot.premultiply(new Q().setFromAxisAngle(axis,excess*lift))
  }
  F.add(t0.set(0,f.y*s.bootY-.081,-.009).applyQuaternion(qBoot))
  let below=10
  for(const p of s.support)below=Math.min(below,F.y+t0.copy(p).applyQuaternion(qBoot).y)
  const offset=floor-below
  F.y+=offset>0?Math.min(.118,offset):Math.max(-.038,offset)*(1-ease(.084,.131,L.foot.position.y))
  // When a low guard overdrives the trailing ankle, bring the knee back
  // over the toe box and let the patella turn outward. Only displace the
  // visual hinge. Foot contacts and strike traces use the gameplay rig.
  if(L.sign<0&&F.x<H.x){
   const lean=(K.x-F.x)/Math.max(.14,K.y-F.y)
   const brace=ease(.66,1.39,lean)*(1-lift)
   const reserve=trim(K.x-F.x-.195,0,.133)*brace
   K.x-=reserve*(r.id===2?.87:.64)
   K.y+=reserve*.204
   K.z+=reserve*.395
  }
  const upper=K.clone().sub(H),lower=F.clone().sub(K)
  const du=upper.length()/(h.y-k.y),dl=lower.length()/(k.y-f.y)
  upper.normalize();lower.normalize()
  const flex=trim(.5-.5*upper.dot(lower)),fold=Math.sqrt(flex),active=ease(.14,.77,fold)
  // Build a physical hinge basis from the bend plane. Close to extension
  // the cross product is unstable. Fade toward a hip/foot reference there.
  const side=localX.clone().applyQuaternion(qBoot)
  side.lerp(t0.copy(localX).applyQuaternion(turn),.36).normalize()
  const hinge=t0.copy(upper).cross(lower)
  const facing=hinge.dot(side)
  side.lerp(hinge.normalize(),.65*ease(.032,.42,facing))
  side.addScaledVector(lower,-side.dot(lower)).normalize()
  const shin=new Q().setFromRotationMatrix(mat.makeBasis(side,t0.copy(lower).negate(),t1.copy(lower).cross(side)))
  const thigh=new Q().setFromUnitVectors(lower,upper).multiply(shin)
  const straight=new Q().setFromUnitVectors(t0.copy(down).applyQuaternion(turn),upper).multiply(turn)
  const band=trim(.112+(s.radius-.055)*.68+.047*active,.119,.18)
  const shape=1+trim((.065-s.radius)*2.25,-.027,.063)
  const calf=1+trim((.063-s.calf)*3.03,-.045,.084)
  const ankleLo=f.y-.058,ankleHi=f.y+.144
  for(let j=0;j<=rows;j++){
   const y=j*step,d=k.y-y,t=trim(.5+.5*d/band)
   const knee=t*t*(3-2*t)
   const ankle=ease(ankleHi,ankleLo,y)
   const upperBind=ease(k.y+.031,h.y+.015,y)
   const u=trim((y-k.y)/(h.y-k.y)),v=trim((y-f.y)/(k.y-f.y))
   const x0=mix(mix(f.x,k.x,v),h.x,u),z0=mix(mix(f.z,k.z,v),h.z,u)
   qRow.slerpQuaternions(thigh,shin,knee)
   if(upperBind>0)qRow.slerp(straight,.84*upperBind)
   if(ankle>0)qRow.slerp(qBoot,ankle)
   // A rounded centerline and transported sections avoid a pinched joint.
   // Shift compressed tissue toward the outer arc and spread it laterally.
   const bend=1-Math.min(1,abs(d)/band),patella=bend*bend,bulge=4*knee*(1-knee)
   pivot3.copy(K).addScaledVector(d<0?upper:lower,d*(d<0?du:dl))
     .addScaledVector(t1.copy(lower).sub(upper),.105*band*patella)
   if(ankle>0){
     t1.set(0,(y-f.y)*s.bootY,0).applyQuaternion(qBoot).add(F)
     // Rotate the boot shaft progressively. A shorter centerline blend
     // avoids a second, opposite bend where the trouser tucks into leather.
     const reach=trim((y-f.y)/.142)
     pivot3.lerp(t1,y<=f.y?1:.51*(1-reach)*(1-reach))
   }
   mat.makeRotationFromQuaternion(qRow)
   const e=mat.elements,index=16*j
   const kneeShape=shape+.055*bulge*active
   const swelling=mix(mix(calf,kneeShape,ease(f.y+.112,k.y,y)),1,upperBind)
   const width=mix(swelling+.083*bulge*active,s.bootX,ankle)
   const radius=mix(swelling-.231*active*bulge,s.bootX,ankle)
   const push=.015*active*bulge+.006*fold*patella
   // Store affine transforms per horizontal section. Runtime work is two
   // row lookups per vertex, even when the shin and ankle both articulate.
   for(let c=0;c<3;c++){
    const sx=e[c]*width,sz=e[c+8]*radius
    pal[index+c]=sx;pal[index+4+c]=e[4+c];pal[index+8+c]=sz
    pal[index+12+c]=pivot3.getComponent(c)-sx*x0-sz*z0+push*e[c+8]
   }
  }
  return fold
 }
 const M0=side0.rows,M1=side1.rows
 const soleFit=footwear10(r.id,pt)
 let shoes,coords,paint
 if(soleFit.positions.length){
  const g=new T.BufferGeometry(),ink=Float32Array.from(soleFit.ink,v=>v/255)
  coords=new T.BufferAttribute(new Float32Array(soleFit.positions.length),3).setUsage(T.DynamicDrawUsage)
  g.setAttribute('position',coords)
  g.setAttribute('uv',new T.BufferAttribute(Float32Array.from(soleFit.pattern),2))
  g.setAttribute('dye',new T.BufferAttribute(ink,4))
  g.setAttribute('rest',new T.BufferAttribute(Float32Array.from(soleFit.positions),3))
  g.setIndex(soleFit.indices)
  paint=new T.ShaderMaterial({side:T.DoubleSide,
   vertexShader:`attribute vec4 dye;attribute vec3 rest;
   varying vec3 N,P;varying vec4 C;varying vec2 seam;
   void main(){N=normalMatrix*normal;seam=uv;C=dye;P=rest;
    gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}`,
   fragmentShader:`varying vec3 N,P;varying vec4 C;varying vec2 seam;
   void main(){
    vec3 n=normalize(N);
    float light=clamp(.2+.78*dot(n,normalize(vec3(-.42,.81,.47))),0.,1.);
    float grain=fract(sin(dot(floor(P*310.),vec3(34.,93.,11.)))*432.9)-.5;
    float tread=(1.-smoothstep(.1,.7,C.a*255.))*smoothstep(.25,.56,sin(346.*P.z+92.*abs(P.x)));
    float toe=(seam.y-.754)*.28+seam.x*seam.x*4.;
    float heel=(seam.y-.261)*.28+.28*(P.y-.054);
    float edge=min(abs(toe),abs(heel));
    float panel=clamp(1.-abs(C.a*255.-2.),0.,1.)*(1.-smoothstep(.063,.101,P.y));
    float seamLine=1.-smoothstep(.0005,.0023,edge);
    float thread=(1.-smoothstep(.0003,.0017,abs(edge-.0036)))*smoothstep(-.22,.18,sin((P.y+abs(seam.x))*850.));
    vec3 dyeOut=C.rgb*(1.-panel*(.34*seamLine+.15*step(0.,toe)))+vec3(.18,.15,.11)*thread*panel;
    gl_FragColor=vec4(dyeOut*(vec3(.48,.53,.59)+light*vec3(.56,.49,.43))*(1.+.12*grain-.24*tread),1.);
   }`})
  shoes=new T.Mesh(g,paint)
  shoes.frustumCulled=false;mesh.add(shoes)
 }
 function poseSoles(){
  if(!shoes)return
  const dst=coords.array,b=soleFit.positions,low=[10,10],target=[10,10]
  for(let side=0;side<2;side++){
   for(const i of sides[side].sole)target[side]=Math.min(target[side],A[i+1])
  }
  for(let i=0;i<b.length;i+=3){
   const side=soleFit.side[i/3],m=side?M1:M0,row=b[i+1]*128,f=row%1
   for(let c=0;c<3;c++){
    const k=16*Math.floor(row)+c
    dst[i+c]=b[i]*mix(m[k],m[k+16],f)+b[i+2]*mix(m[k+8],m[k+24],f)+mix(m[k+12],m[k+28],f)
   }
   if(soleFit.cut>.05){
    const lift=target[side],fraction=soleFit.pattern[i/3*2+1]
    dst[i+1]+=.039*ease(.013,.067,lift)*ease(.225,.114,lift)*Math.max(0,fraction-.62)*ease(.57,.78,fraction)
   }
   low[side]=Math.min(low[side],dst[i+1])
  }
  for(let i=0;i<b.length;i+=3){
   const s=soleFit.side[i/3]
   dst[i+1]+=trim(Math.max(floor,target[s])-low[s],-.045,.045)*ease(.15,.064,b[i+1])
  }
  coords.needsUpdate=true;shoes.geometry.computeVertexNormals()
 }
 alignLegs.dispose=()=>shoes?.geometry.dispose()
 return alignLegs
 function alignLegs(visual=false){
  const flex=Math.max(place(side0,visual),place(side1,visual))
  const a=r.waist.quaternion,o=r.waist.position
  const pelvis=mat.makeRotationFromQuaternion(a).elements
  const rise=ease(.225,.98,side1.limb.foot.position.y)
  const lift=side1.limb.foot.position
  // Export solved rings
  for(let j=0;j<list.length;j+=8){
   const i=list[j],row=list[j+1],frac=list[j+2],w=list[j+3],f=list[j+4]
   const cloth=list[j+5],cape=list[j+6],x=pt[i],z=pt[i+2],y=pt[i+1]
   const m=w===1?M1:M0
   const front=ease(-.103,.031,z),hem=ease(.211,.447,y)
   const fall=cloth*.065*(1-front)+cape*.63
   const loose=(1-cape)*((full?.53:.38)*cloth+.18*hem)
   const free=1-loose-fall
   const bias=flex*cloth*.026*hem
   for(let c=0;c<3;c++){
    const k=row+c
    let sx=m[k]+frac*(m[k+16]-m[k])
    let sy=m[k+4]+frac*(m[k+20]-m[k+4])
    let sz=m[k+8]+frac*(m[k+24]-m[k+8])
    let offset=m[k+12]+frac*(m[k+28]-m[k+12])
    if(w>0&&w<1){
      sx+=w*(M1[k]+frac*(M1[k+16]-M1[k])-sx)
      sy+=w*(M1[k+4]+frac*(M1[k+20]-M1[k+4])-sy)
      sz+=w*(M1[k+8]+frac*(M1[k+24]-M1[k+8])-sz)
      offset+=w*(M1[k+12]+frac*(M1[k+28]-M1[k+12])-offset)
    }
    let result=sx*(x+contour[i])+sy*contour[i+1]+sz*(z+contour[i+2])+offset
    if(cloth||cape){
     const hang=pelvis[c]*(x-pivot.x)+pelvis[c+4]*(y-pivot.y)+pelvis[c+8]*(z-pivot.z-.059*cape)+o.getComponent(c)
     result=result*free+A[i+c]*loose+hang*fall+bias*(front*2-1)*sz
    }
    A[i+c]+=f*(result-A[i+c])
    B[i+c]+=f*(1-.44*cloth-.37*cape)*(sx*no[i]+sy*no[i+1]+sz*no[i+2]-B[i+c])
   }
   // Long tabards pull up toward the raised thigh. Gather the outer
   // garment along the line of the kick, preserving its cross section.
   // The under-trouser, shin and boot remain locked to the skeleton.
   if(rise&&list[j+7]){
    const dx=lift.x-o.x,dy=lift.y-o.y,dz=lift.z-o.z
    const px=A[i]-o.x,py=A[i+1]-o.y,pz=A[i+2]-o.z
    const travel=(px*dx+py*dy+pz*dz)/(.003+dx*dx+dy*dy+dz*dz)
    const pull=list[j+7]*rise*ease(.023,.68,travel)
    const slide=pull*Math.min(r.id===19?.33:.212,.53*(travel-.023))
    A[i]-=slide*dx
    A[i+1]+=.036*pull-slide*dy
    A[i+2]-=slide*dz
   }
  }
  // Leave airborne feet alone. Raise the entire boot and taper below
  // the calf if an edge of the sole passed through the stage.
  for(const s of sides){
   let low=0
   for(const i of s.sole)if(pt[i+1]<.025)low=Math.min(low,A[i+1])
   if(low>=0)continue
   const lift=Math.min(-low,.042)
   for(let j=0;j<list.length;j+=8){
    const i=list[j]
    if(pt[i+1]<.39&&(list[j+3]>.5)===(s===side1))A[i+1]+=lift*ease(.39,.155,pt[i+1])
   }
  }
  poseSoles()
 }
}
