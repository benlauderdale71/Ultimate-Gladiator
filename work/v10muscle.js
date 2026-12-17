// Each dynamic surface keeps its original rest vertices. All deformations
// run before the depth and color passes so silhouettes and shadows agree.
function setupMuscle(H,r){
 const T=H.T
 function moving(bone,tag,n){
  const g=bone.children[0]?.geometry,attr=g?.attributes,code=attr?.muscle?.array
  if(!code)return null
  const lo=code.indexOf(tag)
  if(lo<0)return null
  const end=code.lastIndexOf(tag)+1
  attr.position.setUsage(T.DynamicDrawUsage);attr.normal.setUsage(T.DynamicDrawUsage)
  const base=attr.position.array.slice(3*lo,3*end)
  const rows=[]
  for(let i=0;i<end-lo;i+=n){
   const d=-base[3*i+1],upper=tag===1||tag===3,arm=tag<3
   const length=tag===1?.309:tag===3?.43:0
   const t=Math.min(1,Math.abs(d-length)/(arm?.088:.113))
   const hinge=1-t*t*(3-2*t)
   const shape=tag>4?0:Math.exp(-Math.pow((d-[0,.168,.127,.254,.134][tag])/[1,.064,.064,.092,.078][tag],2))
   rows.push({from:i*3,to:(i+n)*3,d,hinge,shape,upper,arm})
  }
  const fabric=attr.surfaceKind.array[lo]===5,mail=attr.surfaceKind.array[lo]===7
  // A ridge runs around the limb obliquely. Elastic compression increases
  // in the crook and releases across the stretched side of a bent joint.
  const pleats=new Float32Array(base.length/3)
  if(fabric||mail)for(let k=0;k<base.length;k+=3){
   const a=Math.atan2(base[k],base[k+2]),d=-base[k+1],upper=tag===1||tag===3
   const t=upper?((tag===1?.309:.43)-d):d
   const w=t/(tag<=2?.112:.143)
   const band=Math.sin(12.71*w+3.3*Math.sin(a+tag)+1.7*Math.cos(a*2+w))
   const ridge=.5*Math.sin(24.33*w-2.4*Math.cos(a))+.54*band-.22*band*band
   const falloff=Math.max(0,Math.min(1,w*5,1.16-w))
   pleats[k/3]=ridge*falloff*(mail?.061:.119)
  }
  return {bone,attr,base,rows,offset:3*lo,width:n*3,tag,fabric,mail,pleats}
 }
 r.anatomy={
  arms:r.limbs.map(b=>[moving(b.arm,1,20),moving(b.lower,2,20)]),
  legs:r.limbs.map(b=>[moving(b.thigh,3,20),moving(b.shin,4,20)]),
  torso:moving(r.chest,5,52),neck:moving(r.chest,6,24)
 }
 // The tunic tucks inside the belt even as the ribcage twists away from
 // the pelvis. Each row has one blend weight, preserving its circumference.
 const attr=r.chest.children[0].geometry.attributes,src=attr.position.array
 const shell=r.anatomy.shell={attr,src:src.slice(),norm:attr.normal.array.slice(),rows:[]}
 const end=r.id===2?.173:.318
 for(let k=0;k<src.length;k+=3){
  const y=src[k+1],tag=attr.muscle.array[k/3]
  if(y>=end||tag===-1)continue
  const amount=smooth5(end,r.id===2?.114:.136,y)
  const fit=smooth5(.168,.127,y)
  const tuck=1-fit*Math.max(0,1-1/Math.max(1,Math.hypot(src[k]/.162,src[k+2]/.123)))
  shell.rows.push({k,amount,tuck,live:tag===5})
 }
}
function tickMuscle(H,r,p,dt,clock,effort=0,hurt=0){
 const {T}=H,a=r.anatomy;if(!a)return
 const V=T.Vector3,Q=T.Quaternion,down=new V(0,-1,0)
 const chestInv=r.chest.quaternion.clone().invert()
 // Recompute only the moved rings, including their tilting joint normals.
 function updateSurface(s){
  const {position,normal}=s.attr,src=position.array,dst=normal.array,w=s.width
  const start=s.offset,last=start+s.base.length
  const range=normal.normalized?32767:1
  for(let row=start;row<last;row+=w){
   const low=row>start?w:0,high=row+w<last?w:0
   for(let i=row;i<row+w;i+=3){
    const left=i===row?i+w-3:i-3,right=i+3===row+w?row:i+3
    const x=src[right]-src[left],y=src[right+1]-src[left+1],z=src[right+2]-src[left+2]
    const u=src[i+high]-src[i-low],v=src[i+high+1]-src[i-low+1],k=src[i+high+2]-src[i-low+2]
    const nx=y*k-z*v,ny=z*u-x*k,nz=x*v-y*u
    const inv=range/Math.sqrt(1e-20+nx*nx+ny*ny+nz*nz)
    dst[i]=nx*inv;dst[i+1]=ny*inv;dst[i+2]=nz*inv
   }
  }
  position.needsUpdate=true;normal.needsUpdate=true
 }
 function flex(pair,j){
   const [u,v]=pair
   if(!u||!v)return
   const A=down.clone().applyQuaternion(u.bone.quaternion),B=down.clone().applyQuaternion(v.bone.quaternion)
   const dot=Math.min(1,Math.max(-1,A.dot(B))),angle=Math.acos(dot)
   const arm=u.tag===1
   const effortNow=effort*(j?.87:1)+hurt*.17
   const load=arm?Math.min(1,.21+.41*effortNow+.45*(1-dot)) : Math.min(1,.25+.47*effortNow+.35*(1-dot)+(p.landing?.27:0))
   // Front of the biceps points toward the folded forearm. Quadriceps are
   // opposite the knee fold. A slight crease remains on the inside of the hinge.
   for(const surface of pair){
    const {base,offset,attr,rows,bone,fabric,mail,pleats}=surface
    const creaseEffort=Math.min(1,angle*.61),target=surface===u?-1:1
    const pos=attr.position.array,upper=surface===u
    const dir=(upper?B.clone():A.clone()).applyQuaternion(bone.quaternion.clone().invert())
    const scale=(upper?1:-1)/Math.max(.11,Math.sqrt(dir.x*dir.x+dir.z*dir.z))
    const xDir=dir.x*scale,zDir=dir.z*scale
    for(const row of rows){
     const h=row.hinge,angleAtVertex=angle*.5*h
     const rCos=Math.cos(angleAtVertex),rSin=Math.sin(angleAtVertex)
     const lift=(upper?1:-1)/bone.scale.y
     const contract=load*row.shape*(1-h)
     for(let i=row.from;i<row.to;i+=3){
      let x=base[i],y=base[i+1],z=base[i+2]
      const side=xDir*x+zDir*z
      const forward=Math.max(0,Math.min(1,side/(arm?.061:.083)))
      if(upper){
       const gain=arm?(.055+.127*forward*forward)*contract:(.064-.049*forward)*contract
       x=x*(1+gain)+xDir*contract*(arm?.0033:-.0031)
       z=z*(1+gain)+zDir*contract*(arm?.0033:-.0031)
       y+=(arm?.104:.084)*contract*(row.d-(arm?.158:.234))
      }else{
       const pump=contract*(arm?.031:.041)
       x+=x*pump;z+=z*pump
      }
      if(fabric||mail){
       const drape=pleats[i/3]*creaseEffort*(.38+forward)
       x*=1+drape;z*=1+drape
       y+=drape*target*(arm?.017:.023)
      }
      if(h>0){
       const dent=1-.23*forward*h*(1-dot)*.5+.042*h*(1-forward)*creaseEffort
       const correction=side*(rCos*dent-1)
       x+=xDir*correction;z+=zDir*correction
       y+=lift*(side*rSin*dent-h*.0011)
      }
      const k=offset+i;pos[k]=x;pos[k+1]=y;pos[k+2]=z
     }
    }
    updateSurface(surface)
    // Restore a shared radial normal at the bent joint. Posed sides meet
    // along the bisector even when the upper and lower bones have twist.
    const nor=attr.normal.array,range=attr.normal.normalized?32767:1
    for(const row of rows){
     const t=row.hinge
     if(t<.62)continue
     const w=(t-.62)*2.43
     for(let i=row.from;i<row.to;i+=3){
      const k=offset+i,x=pos[k],z=pos[k+2]
      let y=pos[k+1]+(upper?(arm?.309:.43):0)
      const norm=w*range/Math.max(.01,Math.hypot(x,y,z))
      nor[k]=nor[k]*(1-w)+x*norm
      nor[k+1]=nor[k+1]*(1-w)+y*norm
      nor[k+2]=nor[k+2]*(1-w)+z*norm
     }
    }
   }
 }
 for(let j=0;j<2;j++){
  const joint=r.limbs[j].arm,plate=r.shoulders[j]
  if(plate){
    const sign=j?1:-1
    const local=down.clone().applyQuaternion(joint.quaternion).applyQuaternion(chestInv)
    const outward=local.x*sign
    const tilt=Math.min(1,Math.max(0,1+local.y))
    const highGuard=[1,9,14,15,16,18].includes(r.id)
    const capped=new V(sign*Math.max(-.17,outward),Math.min(highGuard?.74:.14,local.y),local.z)
    if(capped.lengthSq()<.01)capped.copy(down)
    const turn=new Q().setFromUnitVectors(down,capped.normalize())
    const travel=highGuard?.975:[7,10].includes(r.id)?.57:.87
    turn.slerp(new Q(),1-travel)
    const push=Math.max(0,-outward-.17)*.05
    plate.position.set(sign*(.009+.008*tilt+push),.008+.018*tilt,local.z*.013)
     .applyQuaternion(r.chest.quaternion).add(joint.position)
    plate.quaternion.copy(r.chest.quaternion).multiply(turn)
    // Nested lames and cloth shoulder guards slide up the shoulder as the
    // wrist folds toward it. The clearance follows the actual IK elbow angle.
    if([4,6,14,15,16,18].includes(r.id)){
     const upper=down.clone().applyQuaternion(joint.quaternion)
     const lower=down.clone().applyQuaternion(r.limbs[j].lower.quaternion)
     const fold=Math.max(0,Math.min(1,(-upper.dot(lower)-.1)*1.65))
     plate.position.addScaledVector(down.clone().applyQuaternion(plate.quaternion),-.018*fold)
     plate.scale.y=1-.13*fold
     if(r.id===4&&j===0){
       // The longer leather corner can swing back into the bicep on a
       // counter. Keep the rim outside the upper arm's cylindrical clearance.
       const corner=new V(-.101,-.127*plate.scale.y,.095).applyQuaternion(plate.quaternion)
        .add(plate.position).sub(joint.position).applyQuaternion(joint.quaternion.clone().invert())
       const radius=Math.hypot(corner.x,corner.z)
       if(radius<.064&&radius>.001&&corner.y<0&&corner.y>-.304){
        corner.y=0
        plate.position.addScaledVector(corner.applyQuaternion(joint.quaternion),Math.min(.023,.064-radius)/radius)
       }
     }
     // A wide leading lame has to slide over the collar at full reach.
     // Track its inside corner in the chest frame at every render sample.
     if(r.id===14&&j===0){
       const tip=new V(-.022,-.087*plate.scale.y,.139).applyQuaternion(plate.quaternion)
        .add(plate.position).sub(r.chest.position).applyQuaternion(chestInv)
       const lift=Math.max(0,Math.min(.039,(.525-tip.y)*.83,(.141+tip.x)*.71,(.09-Math.abs(tip.z))*.78))
       plate.position.add(new V(-.52*lift,lift,0).applyQuaternion(r.chest.quaternion))
     }
    }
  }
  flex(a.arms[j],j);flex(a.legs[j],j)
 }
 const breath=Math.sin(clock)*(.0038+.0021*effort)
 if(a.torso){
   const {base,attr,offset}=a.torso,pos=attr.position.array
   for(let i=0;i<base.length;i+=3){
    const x=base[i],y=base[i+1],z=base[i+2],k=i+offset
    const weight=Math.max(0,1-Math.abs((y-.367)/.153))
    const ripple=weight*(breath+effort*.007-hurt*.007)
    const press=Math.max(0,1-Math.abs((y-.222)/.10))*(.003*effort-.0018*Math.sin(clock))
    pos[k]=x*(1+2.2*ripple)
    pos[k+1]=y+ripple*.36
    pos[k+2]=z+(ripple+press)*z*6.8
   }
   updateSurface(a.torso)
 }
 if(a.neck){
   const {base,attr,offset}=a.neck,pos=attr.position.array
   const turn=r.head.quaternion.clone().premultiply(chestInv)
   const top=new V(0,-.087,-.015).applyQuaternion(turn)
   const delta=new V(top.x,.725+top.y-.638,.027+top.z-.007)
   for(const row of a.neck.rows){
    const u=Math.max(0,Math.min(1,(-row.d-.52)/.139))
    const q=new Q().slerp(turn,u*.69)
    const scale=1+u*(1-u)*.14*(effort+hurt)
    const v=new V()
    for(let i=row.from;i<row.to;i+=3){
     v.set(base[i]*scale,0,base[i+2]*scale).applyQuaternion(q)
     const k=offset+i
     pos[k]=v.x+delta.x*u;pos[k+1]=base[i+1]+v.y+delta.y*u;pos[k+2]=v.z+delta.z*u
    }
   }
   updateSurface(a.neck)
 }
 const {attr,src,norm,rows}=a.shell,verts=attr.position.array,nor=attr.normal.array
 const turn=chestInv.multiply(r.waist.quaternion),v=new V(),q=new Q()
 if(turn.w<0)turn.set(-turn.x,-turn.y,-turn.z,-turn.w)
 for(const {k,amount,tuck,live} of rows){
  q.set(turn.x*amount,turn.y*amount,turn.z*amount,1+(turn.w-1)*amount).normalize()
  v.fromArray(live?verts:src,k)
  v.x*=tuck;v.z*=tuck
  v.applyQuaternion(q).toArray(verts,k)
  v.fromArray(live?nor:norm,k).applyQuaternion(q)
  nor[k]=clamp(v.x,-32767,32767);nor[k+1]=clamp(v.y,-32767,32767);nor[k+2]=clamp(v.z,-32767,32767)
 }
 attr.position.needsUpdate=attr.normal.needsUpdate=true
}
