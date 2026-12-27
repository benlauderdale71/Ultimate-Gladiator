// Rigged textile and plate models. Their own UVs are preserved across the
// retarget. Rest-space microstructure supplements their large baked normals.
const heritage9=/* HERITAGE9 */
// Keep the native hand articulation, held weapons, shields and ranged kit.
// Each matrix maps model-space bind positions directly into fighter space.
const originals9=new Set()
function makeHero9(T,r,data,images){
 const {joints,n}=data
 const arr=Uint8Array.fromBase64?Uint8Array.fromBase64(data.data):Uint8Array.from(atob(data.data),v=>v.charCodeAt(0))
 let b=arr.buffer,pt=new Float32Array(b,0,n*3),no=new Float32Array(b,12*n,n*3),uv=new Float32Array(b,24*n,n*2),ji=new Uint8Array(b,32*n,n*4),wt=new Uint8Array(b,36*n,n*4)
 let geo=new T.BufferGeometry(),att=(name,data,size)=>geo.setAttribute(name,new T.BufferAttribute(data,size))
 att('restPoint',pt,3);att('restNormal',no,3);att('uv',uv,2)
 att('position',pt.slice(),3);att('normal',no.slice(),3)
 geo.setIndex(new T.BufferAttribute(new Uint16Array(b,40*n),1))
 const skull=joints.findIndex(k=>k[0]==='Head')
 // Keep the lower lip, nasal guard, beard and helmet on the same rigid
 // frame as the forehead. The nape retains the neck's original blend.
 for(let i=0;i<n;i++){
   const x=Math.abs(pt[i*3]),y=pt[i*3+1],z=pt[i*3+2]
   let top=joints[skull][2]
   const helm=(y>top+.011&&x<.159)||y>Math.max(top+.085,1.57)&&x<.225
   const jaw=y>top-.048&&x<.108&&z>.056
   const whiskers=[3,5,9,12,13].includes(r.id)&&z>eyes10[r.id][3]*.001-.023&&y>top-.18&&x<.117
   if(helm||jaw||whiskers){
    ji[i*4]=skull;wt[i*4]=255;wt.fill(0,i*4+1,i*4+4)
   }
   if(r.id===1){
    // Lift the front of the kabuto above the sight line.
    const brim=smooth5(.105,.133,z)*smooth5(1.54,1.57,y)*smooth5(1.702,1.609,y)*smooth5(.126,.071,x)
    pt[i*3+1]+=.020*brim
   }
 }
 const pos=geo.attributes.position,norm=geo.attributes.normal
 pos.setUsage(T.DynamicDrawUsage);norm.setUsage(T.DynamicDrawUsage)
 const mat=fabric9(T,r,images),mesh=new T.Mesh(geo,mat)
 mesh.frustumCulled=false;r.root.add(mesh)
 const suit=typeof dress10==='function'?dress10(T,r,mesh,pos.array,n):null
 const kit=r.navalKit?.()
 if(kit)mesh.add(kit.helm,kit.vest,kit.belt)
 const V=T.Vector3,Q=T.Quaternion,M=T.Matrix4
 const src={},start={},mats=new Float32Array(16*joints.length)
 joints.forEach(([name,x,y,z],i)=>{src[name]=new V(x,y,z);start[name]=i*16})
 const pivot=src.Hips.clone();pivot.y=(src.LeftArm.y+src.RightArm.y)*.5-.461
 pivot.y=clamp(pivot.y,.865,.968)
 const headBase=src.Head.clone()
 headBase.y=clamp(headBase.y,pivot.y+.563,pivot.y+.624)
 const tmp=new M(),one=new V(1,1,1),den=new V()
 function place(name,a,p,q,s=one){
   tmp.compose(p,q,s)
   const o=den.copy(a).applyMatrix4(tmp)
   tmp.elements[12]+=p.x-o.x;tmp.elements[13]+=p.y-o.y;tmp.elements[14]+=p.z-o.z
   tmp.toArray(mats,start[name])
 }
 const axis=new V(0,1,0),quarter=new Q().setFromAxisAngle(axis,Math.PI*.5)
 function aim(name,end,p,q){
   const a=src[name],u=src[end].clone().sub(a),v=q.clone().sub(p),stretch=clamp(v.length()/u.length(),.61,1.76)
   u.normalize();v.normalize()
   const turn=new Q().setFromUnitVectors(u,v)
   const k=stretch-1,x=u.x,y=u.y,z=u.z
   const s=new M().set(1+k*x*x,k*x*y,k*x*z,0,k*x*y,1+k*y*y,k*y*z,0,k*x*z,k*y*z,1+k*z*z,0,0,0,0,1)
   tmp.makeRotationFromQuaternion(turn).multiply(s)
   tmp.setPosition(den.copy(a).applyMatrix4(tmp).negate().add(p)).toArray(mats,start[name])
 }
 const movable=[r.chest,r.waist,r.head,r.cape,...r.shoulders,...r.limbs.flatMap(L=>[L.thigh,L.shin,L.foot,L.arm,L.lower])]
 const deferred=joints.map(([k])=>[start[k],start[k.startsWith('Left')?'LeftForeArm':k.startsWith('Right')?'RightForeArm':'Head']]).filter(([i])=>/Hand|headfront|HeadTop/.test(joints[i/16][0]))
 const parts={T,r,mesh,geo,pt,no,ji,wt,src,joints,n,pivot}
 const comb=fibers10(T,r,mesh,pt,no,uv,mat)
 const arms=upper10(parts),fixLegs10=legs10(parts),settle=strain10(parts),live=lifelike10(T,r,mat)
 const sleeves=[null,null]
 let last=-1,pawn=null
 function fit(p){
  const now=t+(p?.phaseOffset||0)
  const dt=pawn!==r.secondaryActor?1:clamp(now-last,0,4)
  last=now;pawn=r.secondaryActor
  const hip=r.waist.position,turn=r.chest.quaternion
  const neck=new V(0,-.117,-.024).applyQuaternion(r.head.quaternion).add(r.head.position)
  place('Hips',pivot,hip,r.waist.quaternion)
  for(let name of ['Spine','Spine1','Spine2','LeftShoulder','RightShoulder']){
   place(name,pivot,hip,name==='Spine'?r.waist.quaternion.clone().slerp(turn,.53):turn)
  }
  place('Neck',headBase,neck,turn.clone().slerp(r.head.quaternion,.45))
  place('Head',headBase,neck,r.head.quaternion)
  if(kit){
   kit.helm.matrix.fromArray(mats,start.Head)
   kit.vest.matrix.fromArray(mats,start.Spine2)
   kit.belt.matrix.fromArray(mats,start.Hips)
   kit.follow(dt,r.secondaryActor)
   kit.helm.matrixWorldNeedsUpdate=kit.vest.matrixWorldNeedsUpdate=kit.belt.matrixWorldNeedsUpdate=true
  }
  for(let L of r.limbs){
   const s=L.sign===1?'Left':'Right',arm=s+'Arm',fore=s+'ForeArm',thigh=s+'UpLeg',leg=s+'Leg',feet=s+'Foot'
   const base=L.arm.position.clone().lerp(src[arm].clone().sub(pivot).applyQuaternion(turn).add(hip),.45)
   const elbow=L.lower.position
   const wrist=L.hand.position.clone().lerp(elbow,.115)
   aim(arm,fore,base,elbow);aim(fore,s+'Hand',elbow,wrist)
   sleeves[L.sign>0?1:0]=[base,elbow,wrist,turn]
   const upper=src[thigh].clone().sub(pivot).applyQuaternion(r.waist.quaternion).add(hip)
   upper.lerp(L.thigh.position,.44)
   const ankle=L.foot.position.clone()
   const q=L.foot.quaternion.clone().multiply(quarter)
   const footScale=clamp(.093/src[feet].y,.76,1.08)
   ankle.add(new V(0,src[feet].y*footScale-.091,-.018).applyQuaternion(q))
   aim(thigh,leg,upper,L.shin.position);aim(leg,feet,L.shin.position,ankle)
   const size=new V(.96,footScale,.97)
   for(let name of [feet,s+'ToeBase',s+'Toe_End'])place(name,src[feet],ankle,q,size)
  }
  for(const [i,j] of deferred)mats.copyWithin(i,j,j+16)
  const A=pos.array,B=norm.array,m=mats
  for(let j=0,i=0;i<n*3;i+=3,j+=4){
   let xx=0,yy=0,zz=0,nx=0,ny=0,nz=0
   const x=pt[i],y=pt[i+1],z=pt[i+2],dx=no[i],dy=no[i+1],dz=no[i+2]
   for(let t=j;t<j+4;t++){
    if(!wt[t])continue
    const a=ji[t]*16,w=wt[t]/255
    xx+=w*(m[a]*x+m[a+4]*y+m[a+8]*z+m[a+12])
    yy+=w*(m[a+1]*x+m[a+5]*y+m[a+9]*z+m[a+13])
    zz+=w*(m[a+2]*x+m[a+6]*y+m[a+10]*z+m[a+14])
    nx+=w*(m[a]*dx+m[a+4]*dy+m[a+8]*dz)
    ny+=w*(m[a+1]*dx+m[a+5]*dy+m[a+9]*dz)
    nz+=w*(m[a+2]*dx+m[a+6]*dy+m[a+10]*dz)
   }
   A[i]=xx;A[i+1]=yy;A[i+2]=zz;B[i]=nx;B[i+1]=ny;B[i+2]=nz
  }
  arms[0](...sleeves[0]);arms[1](...sleeves[1])
  if(kit&&!r.throwing){
   // Use the same wrist centre and roll for the weapon and glove.
   const arm=r.limbs.find(l=>l.sign<0),hand=arm.hand
   const fore=hand.position.clone().sub(arm.lower.position).normalize()
   const shaft=axis.clone().applyQuaternion(r.weapon.quaternion)
   const across=shaft.clone().projectOnPlane(fore),upright=axis.clone().projectOnPlane(fore)
   if(upright.lengthSq()<.01)upright.set(1,0,0).projectOnPlane(fore)
   const weight=smooth5(.15,.73,across.length())*(p?.atk?1:.54)
   const dir=upright.normalize().lerp(across.normalize(),weight).normalize()
      .addScaledVector(fore,clamp(shaft.dot(fore),-.24,p?.atk ? .73 : .35)).normalize()
   const lateral=dir.clone().cross(fore).normalize()
   if(lateral.lengthSq()>.9){
    hand.quaternion.setFromRotationMatrix(tmp.makeBasis(lateral,dir,lateral.clone().cross(dir)))
    r.weapon.quaternion.copy(hand.quaternion)
   }
  }
  fixLegs10(true)
  settle(now,dt,p)
  live(now,dt,p)
  comb(now)
  suit?.fit()
  pos.needsUpdate=norm.needsUpdate=true
 }
 function dispose(){suit?.dispose();fixLegs10.dispose?.();for(const child of mesh.children)child.material?.dispose();for(const k of ['dye9','bump9','metal9'])mat.uniforms[k].value.dispose();mat.dispose()}
 return {mesh,movable,fit,dispose}
}
// Only materialize the selected fighters' large maps. Inactive characters
// stay compressed in the standalone file, which also works over file://.
const imageShelf9=new Map()
/* FIGHTER_PACKS */
function heroMaps9(id){
 if(!heritage9[id]&&typeof requestFighter10==='function')requestFighter10(id)
 if(!heritage9[id]||typeof document==='undefined')return null
 if(imageShelf9.has(id)){
  const item=imageShelf9.get(id);imageShelf9.delete(id);imageShelf9.set(id,item);return item
 }
 if(typeof desktopAssets10!=='undefined'&&desktopAssets10){
  const images=['a.jpg','n.webp','r.png'].map(name=>{
   const img=new Image()
   img.decoding='async'
   img.src='assets/'+id+name
   if(img.decode)img.decode().catch(()=>{})
   return img
  })
  imageShelf9.set(id,images)
  if(imageShelf9.size>3)imageShelf9.delete(imageShelf9.keys().next().value)
  return images
 }
 const packed=typeof packMaps10!=='undefined'&&packMaps10[id]
 const tag=packed||document.getElementById('asset9-'+id+'a')
 if(!tag)return ['a','n','r'].map(k=>document.getElementById('hero'+id+k))
 const maps=['a','n','r'].map((k,i)=>{
  const img=new Image(),src=packed?packed[i]:(i?document.getElementById('asset9-'+id+k):tag).textContent
  img.decoding='async'
  if(Uint8Array.fromBase64){
    const url=URL.createObjectURL(new Blob([Uint8Array.fromBase64(src)],{type:'image/webp'}))
    img.onload=img.onerror=()=>URL.revokeObjectURL(url)
    img.src=url
  }else img.src='data:image/webp;base64,'+src
  if(img.decode)img.decode().catch(()=>{})
  return img
 })
 imageShelf9.set(id,maps)
 if(imageShelf9.size>3)imageShelf9.delete(imageShelf9.keys().next().value)
 return maps
}
let warm9='',warmTick9=0
function warmPair9(){
 if(typeof warmIllustrations10==='function')warmIllustrations10()
 // The folder edition loads its optional packs only on entering a 3D view.
 if(typeof requestFighter10==='function'||!show3||!available3||modelView||mode!=='select')return
 const pair=pick+'/'+rival
 // A short dwell keeps quick roster navigation from decoding abandoned
 // selections. Enter and the Armory still request their own models at once.
 if(warm9!==pair){warm9=pair;warmTick9=t+15;return}
 if(t<warmTick9)return
 warmTick9=Infinity
 try{heroMaps9(pick);heroMaps9(rival)}catch(e){console.warn('Preload deferred',e)}
}
function updateHero9(H,r,p){
 r.visibleRig=true
 const src=heritage9[r.id]
 if(r.skipHero9)return
 if(!src&&!r.hero9){
   if(typeof requestFighter10==='function')requestFighter10(r.id)
   return
 }
 try{
  if(!r.hero9){
   const imgs=heroMaps9(r.id)
   if(!imgs.every(i=>i&&i.complete&&i.naturalWidth))return
   r.hero9=makeHero9(H.T,r,src,imgs)
   r.hero9.frameJoints=src.joints
  }
  const {mesh,movable,fit}=r.hero9,enabled=!originals9.has(r.id)
  if(enabled)fit(p)
  if(enabled||mesh.visible)for(const bone of movable)bone.visible=!enabled
  mesh.visible=enabled
 }catch(e){if(r.hero9){r.hero9.mesh.visible=false;for(const bone of r.hero9.movable)bone.visible=true}
  r.skipHero9=true;console.warn('Fitted model unavailable',r.id,e)}
}
