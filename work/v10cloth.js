// Secondary garment animation. The simulation works in actor-local metres;
// neither the mirrored display transform nor the camera is part of its state.
function setupCloth(H,r){
 const T=H.T,V=T.Vector3,TAU=Math.PI*2,N=48
 const f=x=>new Float32Array(x)
 function surface(node){
  const q=node.children.find(q=>q.isMesh)
  if(!q)return null
  q.frustumCulled=false
  const geo=q.geometry,atts=geo.attributes,base=atts.position.array.slice()
  atts.position.setUsage(T.DynamicDrawUsage)
  atts.normal.setUsage(T.DynamicDrawUsage)
  const codes=atts.cloth?.array,ix=geo.index.array
  const triangles=[],vertices=[]
  for(let i=0;i<base.length/3;i++)if(!codes||codes[i])vertices.push(i)
  for(let k=0;k<ix.length;k+=3)if(!codes||codes[ix[k]])triangles.push(ix[k]*3,ix[k+1]*3,ix[k+2]*3)
  const multiples=Uint32Array.from(vertices,i=>i*3),tri=Uint32Array.from(triangles)
  const pos=atts.position.array,norm=atts.normal.array,unit=norm instanceof Int16Array?32767:1,tmp=f(base.length)
  // Reaccumulate only the flexible part, leaving the fixed surfaces intact.
  function normals(){
   tmp.fill(0)
   for(let k=0;k<tri.length;k+=3){
    const i=tri[k],j=tri[k+1],l=tri[k+2]
    const a=pos[j]-pos[i],b=pos[j+1]-pos[i+1],c=pos[j+2]-pos[i+2]
    const d=pos[l]-pos[i],e=pos[l+1]-pos[i+1],g=pos[l+2]-pos[i+2]
    const x=b*g-c*e,y=c*d-a*g,z=a*e-b*d
    tmp[i]+=x;tmp[i+1]+=y;tmp[i+2]+=z
    tmp[j]+=x;tmp[j+1]+=y;tmp[j+2]+=z
    tmp[l]+=x;tmp[l+1]+=y;tmp[l+2]+=z
   }
   for(let k=0;k<multiples.length;k++){
    const i=multiples[k],x=tmp[i],y=tmp[i+1],z=tmp[i+2],m=x*x+y*y+z*z
    if(m<1e-20)continue
    const inv=unit/Math.sqrt(m)
    norm[i]=x*inv;norm[i+1]=y*inv;norm[i+2]=z*inv
   }
   atts.normal.needsUpdate=true;atts.position.needsUpdate=true
  }
  return {node,base,codes,pos,normals,vertices}
 }
 const s=surface(r.waist),c=surface(r.cape)
 const wrap={mass:r.waist.userData.plated?1.65:r.id===3?1.22:r.id===2?.62:.92,
   drop:r.waist.userData.drop||.25,co:f(N),si:f(N),anchor:f(N),angle:f(N),speed:f(N),clear:f(N),target:f(N),
   filter:f(N),leg:Array.from({length:2},()=>({a:new V(),b:new V(),d:new V()})),q:new T.Quaternion()}
 // Bind the cloth collision volume to the cut of the actual trousers.
 // Radius samples cover a 43 cm thigh. Smooth max filtering caps the
 // curvature so neighboring hem triangles cannot cut through a high fold.
 for(let j=0;j<2;j++){
   const leg=wrap.leg[j],size=leg.profile=f(25),limb=r.anatomy?.legs?.[j]?.[0]
   if(!limb||!limb.fabric)continue
   const {base,rows}=limb
   for(const row of rows){
    if(row.d<0)continue
    const bin=Math.min(24,Math.max(0,Math.round(24*row.d/.43)))
    for(let i=row.from;i<row.to;i+=3)size[bin]=Math.max(size[bin],Math.hypot(base[i],base[i+2]))
   }
   for(let k=0;k<25;k++){
    const t=k/24
    size[k]=Math.max(0,size[k]+.008+.009*Math.sin(Math.PI*t)-(.115-.04*Math.max(0,t-.255)))
   }
   for(let k=1;k<25;k++)size[k]=Math.max(size[k],size[k-1]-.0048)
   for(let k=23;k>=0;k--)size[k]=Math.max(size[k],size[k+1]-.0048)
 }
 for(let j=0;j<N;j++){
  const a=j*TAU/N,x=wrap.si[j]=Math.sin(a),z=wrap.co[j]=Math.cos(a)
  wrap.anchor[j]=1/Math.sqrt((x/.165)**2+(z/.131)**2)
 }
 // Bind the hem and plate trim to the same angular sectors. Metal scales slide
 // together; fringe and webbing use the lighter spring response.
 const links=[]
 for(const i of s.vertices){
  const j=i*3,x=s.base[j],y=s.base[j+1],z=s.base[j+2],code=s.codes?.[i]||1
  if(y>=.086||x*x+z*z<.0132)continue
  const radius=Math.sqrt(x*x+z*z),u=x/radius,v=z/radius
  const f=(Math.atan2(x,z)*N/TAU+N)%N,k=Math.floor(f)
  const ax=1/Math.sqrt((u/.165)**2+(v/.131)**2)
  const fall=Math.max(.001,.09-y)
  // The top seam is sewn behind the sash. Free motion begins below it.
  const seam=code===1||code===2?smooth5(.012,.056,y):0
  const mask=(code===3?Math.min(1,fall*6):Math.min(1,fall*14))*(1-.95*seam)
  const inset=seam*Math.max(0,radius-ax+.002)
  links.push({j,u,v,ax,fall,dr:radius-ax-inset,k,l:(k+1)%N,t:f-k,mask,trim:code===3?.019:code===2?.009:0})
 }
 wrap.links=links
 let flag
 if(c){
  const cols=9,rows=11,size=rows*cols
  const drop=c.node.userData.drop||.86,fur=c.node.userData.fur,offset=c.node.userData.offset||0
  const grid=[],blends=[],edges=[]
  for(let j=0;j<rows;j++)for(let i=0;i<cols;i++){
   const u=i/(cols-1)*2-1,f=j/(rows-1),k=grid.length
   const rest=new V(u*(.182+.106*f)+offset,.034-.043*u*u-drop*f,-.026-.078*f+.029*u*u)
   grid.push({u,f,rest,start:new V(),pos:new V(),old:new V(),goal:new V(),shift:new V()})
   const link=(i,b)=>edges.push({a:k,b:i,l:rest.distanceTo(grid[i].rest),stiff:b})
   if(i)link(k-1,.71)
   if(j)link(k-cols,.94)
   if(j&&i)link(k-cols-1,.35)
   if(j&&i<cols-1)link(k-cols+1,.35)
   if(j>=2)link(k-cols*2,.24)
   if(i>=2)link(k-2,.19)
  }
  // A dense folded fabric is bound to a smaller position-based dynamics grid.
  for(const i of c.vertices){
   const j=i*3,x=c.base[j]-offset,y=c.base[j+1]
   let v=Math.min(1,Math.max(0,(.034-y)/drop)),u=x/(.182+.106*v)
   v=Math.min(.999999,Math.max(0,(.034-.043*u*u-y)/drop))*(rows-1)
   u=Math.min(.999999,Math.max(0,x/(.364+.212*v/(rows-1))+.5))*(cols-1)
   const k=Math.floor(v)*cols+Math.floor(u),t=u%1,w=v%1
   blends.push({j,a:grid[k].shift,b:grid[k+1].shift,c:grid[k+cols].shift,d:grid[k+cols+1].shift,h:(1-t)*(1-w),i:t*(1-w),m:(1-t)*w,n:t*w})
  }
  flag={grid,edges,blends,drop,fur,cols,rows,caps:[],offset,inv:new T.Quaternion(),pt:new V(),d:new V(),normal:new V(),up:new V(),gravity:new V(0,-1,0)}
 }
 const fans=[]
 for(const [i,node] of r.shoulders.entries()){
  if(!node.userData.plumes)continue
  const fabric=surface(node),{base,codes}=fabric
  const quills=node.userData.plumes.map(([a,b])=>{
    const x=b[0]-a[0],z=b[2]-a[2],reach=Math.hypot(x,z)
    return {root:a,u:x/reach,v:z/reach,reach,drop:a[1]-b[1],verts:[],angle:0,speed:0}
  })
  for(const k of fabric.vertices){
    const q=quills[codes[k]-101],j=k*3,a=q.root
    q.verts.push({j,rho:q.u*(base[j]-a[0])+q.v*(base[j+2]-a[2]),fall:a[1]-base[j+1]})
  }
  fans.push({node,i,fabric,quills,inv:new T.Quaternion(),caps:[0,1].map(()=>({p:new V(),d:new V()}))})
 }
 r.fabric={wrap,s,c,flag,fans,x:0,y:0,prevX:0,prevY:0,actor:null}
}

function tickCloth(H,r,p,dt,clock,effort,hurt){
 const data=r.fabric
 if(!data)return
 const actor=p.actorRef||p,x=(p.shown??p.x??0)*(p.dir||1)/195,y=-(p.y||0)/195
 const reset=actor!==data.actor||Math.abs(x-data.x)>.43||Math.abs(y-data.y)>.52
 if(!reset&&dt<=0)return
 if(reset){data.actor=actor;data.x=x;data.y=y;data.prevX=data.prevY=0}
 const time=Math.max(.005,Math.min(dt||1,5)),n=Math.ceil(time),h=time/n
 const dx=(x-data.x)/time,dy=(y-data.y)/time
 const clamp=(x,a,b)=>Math.max(a,Math.min(b,x))
 const dvx=clamp(dx-data.prevX,-.064,.064),dvy=clamp(dy-data.prevY,-.055,.055)
 data.x=x;data.y=y;data.prevX=dx;data.prevY=dy
 const {s,c,wrap:w,flag:g}=data,{waist,limbs,cape,chest}=r
 const N=w.angle.length,si=Math.sin,co=Math.cos
 const inv=w.q.copy(waist.quaternion).invert()
 for(let j=0;j<2;j++){
  const l=w.leg[j]
  l.a.copy(limbs[j].thigh.position).sub(waist.position).applyQuaternion(inv)
  l.b.copy(limbs[j].shin.position).sub(waist.position).applyQuaternion(inv)
  l.d.copy(l.b).sub(l.a)
  l.den=1/Math.max(.0001,l.d.lengthSq())
 }
 // Solve each panel's minimum swing angle about its belt anchor. Tangents to
 // the upper and lower thigh spheres lift the panel ahead of a rising knee.
 const samples=13,span=Math.min(.155,w.drop*.68)
 w.clear.fill(0)
 for(let l of w.leg){
  for(let j=0;j<=samples;j++){
   const t=(.012+(w.drop-.002)*j/samples)/.43
   const px=l.a.x+t*l.d.x,pz=l.a.z+t*l.d.z,down=.09-l.a.y-t*l.d.y
   const rad=.1135-.029*Math.max(0,t-.28)*1.31
   for(let k=0;k<N;k++){
    const a=w.si[k],b=w.co[k],proj=a*px+b*pz,side=px*b-pz*a
    if(Math.abs(side)>rad||proj<.018)continue
    const rx=proj-w.anchor[k],width=Math.sqrt(Math.max(0,rad*rad-side*side))
    const d2=rx*rx+down*down
    if(d2>w.drop*w.drop*1.25+width*width||rx+width<0)continue
    // Cloth immediately beside the belt can bunch over the hip. A tangent
    // inside that region would flip the entire hem at the start of a kick.
    const d=Math.sqrt(d2+.000001)
    if(d+width<=span)continue
    const arc=d2-width*width<span*span
      ?Math.acos(clamp((d2+span*span-width*width)/(2*span*d),-1,1))
      :Math.asin(Math.min(.9999,width/d))
    const angle=Math.atan2(rx,down)+arc
    w.clear[k]=Math.max(w.clear[k],Math.min(2.05,angle-.292))
   }
  }
 }
 // A knee can change the tangent angle abruptly when it crosses the belt.
 // Let the flexible outer panel curl over that contact, rather than levering
 // the entire skirt up over the sash. The vertex solve below clears the thigh.
 for(let k=0;k<N;k++){
  const a=w.clear[k]
  if(a>.91)w.clear[k]=.91+.48*Math.tanh((a-.91)/.48)
 }
 // Adjacent links resist folding through one another. The constrained result
 // drives springs with separate rigidity for leather, plates, and woven cloth.
 for(let k=0;k<N;k++){
  let peak=w.clear[k]
  for(let offset=1;offset<=9;offset++){
   const end=Math.max(w.clear[(k+offset)%N],w.clear[(k+N-offset)%N])
   peak=Math.max(peak,end-.223*offset)
  }
  w.filter[k]=peak
 }
 for(let k=0;k<N;k++){
  const flow=Math.max(0,-w.si[k]*.65-w.co[k]*.74)
  const wave=.017*si(1.83*clock+k*.393)+.011*co(2.24*clock-k*.262)
  w.target[k]=Math.max(w.clear[k],(w.filter[(k+N-1)%N]+w.filter[k]*2+w.filter[(k+1)%N])*.25)+
     (wave+.97*dx*flow+.23*Math.max(0,-dy)+.046*effort*flow)/w.mass
 }
 // Bound the linear speed of a lifted hem, including the impulse from the
 // collision floor. A long surcoat has more inertia than short scale plates.
 const sweep=Math.min(.31,.108/w.drop)
 for(let step=0;step<n;step++)for(let k=0;k<N;k++){
  const drive=.35*(w.target[k]-w.angle[k])/w.mass
  let speed=(w.speed[k]+drive*h-(w.si[k]+w.co[k])*.7*dvx/n)*Math.pow(.52,h/w.mass)
  let theta=w.angle[k]+speed*h
  const stop=w.filter[k]-.013
  if(theta<stop){theta=stop;speed=Math.max(0,speed)}
  const next=clamp(theta,w.angle[k]-sweep*h,w.angle[k]+sweep*h)
  w.angle[k]=clamp(reset?w.target[k]:next,-.1,1.40)
  w.speed[k]=reset?0:clamp(speed,-sweep,sweep)
 }
 const pos=s.pos
 for(let j=0;j<w.links.length;j++){
  const b=w.links[j],turn=(w.angle[b.k]*(1-b.t)+w.angle[b.l]*b.t)*b.mask
  const cv=co(turn),sv=si(turn)
  let radial=b.ax+b.dr*cv+b.fall*sv
  let x=b.u*radial,z=b.v*radial,y=.09+b.dr*sv-b.fall*cv
  const i=b.j
  if(!reset){
   const dx=x-pos[i],dy=y-pos[i+1],dz=z-pos[i+2]
   const distance=dx*dx+dy*dy+dz*dz,maxStep=.114*time
   if(distance>maxStep*maxStep){
    const f=maxStep/Math.sqrt(distance)
    x=pos[i]+dx*f;y=pos[i+1]+dy*f;z=pos[i+2]+dz*f
   }
  }
  for(let side=0;side<2;side++){
   const l=w.leg[side],a=l.a,d=l.d
   const rx=x-a.x,ry=y-a.y,rz=z-a.z
   const t=clamp((rx*d.x+ry*d.y+rz*d.z)*l.den,0,1)
   const qx=rx-d.x*t,qy=ry-d.y*t,qz=rz-d.z*t
   const f=t*24,k=Math.min(23,f|0),allowance=l.profile[k]+(l.profile[k+1]-l.profile[k])*(f-k)
   const rr=qx*qx+qy*qy+qz*qz,needed=.115+b.trim-.04*Math.max(0,t-.255)+allowance
   if(rr<needed*needed){
    // At deep contact the closest-point normal can reverse by 180 degrees.
    // Keep the fabric sliding on its previous side of the moving capsule.
    const drag=reset?0:Math.min(.91,.97*(1-rr/(needed*needed))/Math.max(1,time))
    let nx=qx+(pos[i]-x)*drag,ny=qy+(pos[i+1]-y)*drag,nz=qz+(pos[i+2]-z)*drag
    const axial=(nx*d.x+ny*d.y+nz*d.z)*l.den
    if(t===0?axial>0:t===1?axial<0:true){
     nx-=d.x*axial;ny-=d.y*axial;nz-=d.z*axial
    }
    const push=needed/Math.sqrt(Math.max(.0000001,nx*nx+ny*ny+nz*nz))
    x+=nx*push-qx;y+=ny*push-qy;z+=nz*push-qz
   }
  }
  pos[i]=x;pos[i+1]=y;pos[i+2]=z
 }
 s.normals()
 // Each quill bends from a fixed pin on the shoulder. Elevate the whole vane
 // as a unit when the forearm folds, then let it settle on a damped spring.
 for(const fan of data.fans){
  const {node,caps,i,fabric,quills}=fan
  const arm=limbs[i],inv=fan.inv.copy(node.quaternion).invert()
  for(let j=0;j<2;j++){
   const a=j?arm.lower:arm.arm,b=j?arm.hand:arm.lower,cap=caps[j]
   cap.p.copy(a.position).sub(node.position).applyQuaternion(inv)
   cap.d.copy(b.position).sub(a.position).applyQuaternion(inv)
   cap.inv=1/Math.max(.001,cap.d.lengthSq())
  }
  for(let k=0;k<quills.length;k++){
   const q=quills[k],a=q.root
   const target=.058+.044*si(clock*2.1+k*.52)+effort*.041+.49*Math.abs(dx)
   for(let j=0;j<n;j++){
    q.speed=(q.speed+.24*(target-q.angle)*h)*Math.pow(.53,h)
    q.angle+=q.speed*h
   }
   if(reset){q.angle=target;q.speed=0}
   // Rear quills need to pass horizontal to clear the wrist in a folded guard.
   const maxBend=2.8
   let theta=clamp(q.angle,0,maxBend)
   for(let j=0;j<10;j++){
    const r=q.reach*co(theta)+q.drop*si(theta),y=q.reach*si(theta)-q.drop*co(theta)
    let overlap=0
    for(let m=1;m<=5;m++){
     const t=m*.2
     for(let c=0;c<2;c++){
      const cap=caps[c],p=cap.p,d=cap.d
      const ax=a[0]+r*t*q.u-p.x,ay=a[1]+t*y-p.y,az=a[2]+r*t*q.v-p.z
      const f=clamp((ax*d.x+ay*d.y+az*d.z)*cap.inv,0,1)
      const dist=(ax-f*d.x)**2+(ay-f*d.y)**2+(az-f*d.z)**2
      const radius=c?.09-.018*f:.107-.019*f
      if(dist<radius*radius)overlap=Math.max(overlap,radius-Math.sqrt(dist))
     }
    }
    if(!overlap||theta>=maxBend)break
    theta=Math.min(maxBend,theta+Math.max(.055,overlap*4))
    q.speed=Math.max(0,q.speed)
   }
   q.angle=theta
   const sn=si(theta),cs=co(theta)-1,b=fabric.base,v=fabric.pos
   for(const {j,rho,fall} of q.verts){
    const shift=rho*cs+fall*sn
    v[j]=b[j]+shift*q.u;v[j+1]=b[j+1]+rho*sn-fall*cs;v[j+2]=b[j+2]+shift*q.v
   }
  }
  fabric.normals()
 }
 if(!g)return
 const rootBack=g.normal.set(0,0,-1).applyQuaternion(chest.quaternion)
 const rootUp=g.up.set(0,1,0).applyQuaternion(chest.quaternion)
 const gravity=g.gravity.set(0,-1,0)
 const {grid,edges,caps}=g
 const floor=-y+.055
 // Capsule proxies in the actor frame give the cape collision geometry even
 // while the player turns in the Armory or the fighter is facing left.
 let used=0
 function capsule(a,b,R){
  const slot=caps[used]||(caps[used]={a:new H.T.Vector3(),d:new H.T.Vector3()})
  used++;slot.a.copy(a);slot.d.copy(b).sub(a)
  slot.den=1/Math.max(slot.d.lengthSq(),.00001)
  slot.rad=R
 }
 capsule(waist.position,chest.position,.213)
 capsule(chest.position,g.pt.set(0,.426,0).applyQuaternion(chest.quaternion).add(chest.position),.194)
 for(const l of limbs){
  capsule(l.thigh.position,l.shin.position,.142)
  capsule(l.shin.position,l.foot.position,.12)
  capsule(l.arm.position,l.lower.position,.122)
  capsule(l.lower.position,l.hand.position,.097)
 }
 const drift=clamp(.098+dx*2.1+Math.abs(dy)*.35+.035*effort,.045,.305)
 const wind=.037*si(clock*1.437)+.02*co(clock*.814)
 for(let i=0;i<grid.length;i++){
  const a=grid[i]
  a.start.copy(a.rest).applyQuaternion(cape.quaternion).add(cape.position)
  // The top seam follows the shoulders exactly. Lower cloth drapes more
  // vertically than the animated shoulder frame during a sudden trunk turn.
  a.goal.copy(a.start)
  const f=a.f
  if(f){
   g.pt.set(a.rest.x,0,0).applyQuaternion(chest.quaternion).add(cape.position)
    .addScaledVector(gravity,-a.rest.y).addScaledVector(rootBack,.047+(.22+drift)*f)
   a.goal.lerp(g.pt,.25+.44*f)
   a.goal.x-=dx*f*f*1.28
   a.goal.z+=wind*f*f
   a.goal.y+=f*f*(.043*si(clock*1.54+f*3+a.u*1.65)+.027*Math.abs(dx)*12+.045*hurt)
  }
  if(reset){a.pos.copy(a.goal);a.old.copy(a.goal)}
 }
 const drag=Math.pow(g.fur?.864:.914,h)
 for(let step=0;step<n;step++){
  for(const a of grid){
   if(!a.f){a.old.copy(a.start);a.pos.copy(a.start);continue}
   const dx=a.pos.x,dy=a.pos.y,dz=a.pos.z
   const stiff=(g.fur?.063:.042)+.104*(1-a.f)**2
   const flutter=si(clock*3.018+a.u*3.51-4.32*a.f)
   a.pos.x+=(dx-a.old.x)*drag+h*h*(stiff*(a.goal.x-dx)-dvx*.54/n)
   a.pos.y+=(dy-a.old.y)*drag+h*h*(stiff*(a.goal.y-dy)-dvy*.43/n-.0027)
   a.pos.z+=(dz-a.old.z)*drag+h*h*(stiff*(a.goal.z-dz)+.00087*a.f*flutter)
   a.old.set(dx,dy,dz)
  }
  for(let pass=0;pass<4;pass++){
   for(let k=0;k<edges.length;k++){
    const e=edges[k],a=grid[e.a],b=grid[e.b]
    if(!a.f&&!b.f)continue
    const v=g.d.copy(a.pos).sub(b.pos)
    const dist=Math.sqrt(v.lengthSq()+1e-12)
    const delta=(dist-e.l)*e.stiff/dist
    if(a.f)a.pos.addScaledVector(v,-delta*(b.f?.5:1))
    if(b.f)b.pos.addScaledVector(v,delta*(a.f?.5:1))
   }
   for(let k=g.cols;k<grid.length;k++){
    const a=grid[k],v=a.pos
    for(let j=0;j<used;j++){
     const {a:q,d,den,rad}=caps[j]
     const n=g.d.copy(v).sub(q)
     const t=clamp(n.dot(d)*den,0,1)
     n.addScaledVector(d,-t)
     if(n.lengthSq()>=rad*rad)continue
     const length=Math.max(.0001,n.length())
     n.multiplyScalar(1/length)
     if(n.dot(rootBack)<.24&&j<2)n.copy(rootBack)
     v.addScaledVector(n,rad-length)
    }
    // An arm crossing the shoulder in a spin can trap fabric between the
    // two capsule projections. Keep the upper cloth on the back of the ribs.
    const axis=g.d.copy(v).sub(chest.position)
    const level=axis.dot(rootUp),depth=axis.dot(rootBack)
    const clearance=.191-.044*a.u*a.u-Math.max(0,level-.405)*.62+Math.min(0,level)*.71
    if(depth<clearance)v.addScaledVector(rootBack,clearance-depth)
    v.y=Math.max(floor,v.y)
   }
  }
 }
 g.inv.copy(cape.quaternion).invert()
 for(const a of grid)a.shift.copy(a.pos).sub(a.start).applyQuaternion(g.inv)
 const verts=c.pos,base=c.base
 for(let k=0;k<g.blends.length;k++){
  const b=g.blends[k],j=b.j
  verts[j]=base[j]+b.a.x*b.h+b.b.x*b.i+b.c.x*b.m+b.d.x*b.n
  verts[j+1]=base[j+1]+b.a.y*b.h+b.b.y*b.i+b.c.y*b.m+b.d.y*b.n
  verts[j+2]=base[j+2]+b.a.z*b.h+b.b.z*b.i+b.c.z*b.m+b.d.z*b.n
 }
 c.normals()
}
