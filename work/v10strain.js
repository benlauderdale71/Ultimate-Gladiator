// Skin-space strain limiting. Use the physical position as the key rather
// than an atlas coordinate. Both sides of a UV island travel together.
function strain10({T,r,geo,pt,no,ji,wt,src,joints,n,pivot}){
 const p=geo.attributes.position.array,N=geo.attributes.normal.array,index=geo.index.array
 const remap=new Uint16Array(n),seen=new Map(),mated=[],edges=[],rows=[]
 const used=new Uint8Array(n),movable=new Float32Array(n)
 for(const i of index)used[i]=1
 const [l,r0,line,d0,d1]=eyes10[r.id],eye=line*.001,depth=(d0+d1)*.0005
 const [ridge,zygoma,bridge,mandible,chinTip,skew,orbit]=[[2.7,1.8,1.9,2.8,2,0.7,1.2],[1.5,1.1,0.8,0.8,0.4,-0.5,0.3],[2.5,1.4,2.6,4.2,2.8,-1.2,1.4],[3.1,2.4,1.2,4,2.3,0.9,1.8],[1.7,3.6,-1.8,2.7,0.6,-0.6,0.6],[2.9,-0.9,3.3,1.8,2.5,1.1,2.2],[1.6,2.2,2.9,3.5,1.6,-0.8,0.5],[2.3,3.1,-0.8,3.2,2.4,1.3,1],[2,2.8,3.7,-1.7,1.9,-1.1,1.2],[3.3,2.1,3.1,2.2,2,0.9,1.6],[1.8,1.3,0,0,0,-0.4,0.6],[3.6,2.3,0.5,4.4,2.1,-1.4,1.7],[2.5,1.1,2,2.4,2.2,0.7,1.1],[2.9,-0.4,2.5,3.2,3.5,1.4,2.1],[1.1,3.2,1.7,-1.1,0.9,-1.2,1.5],[1.7,1.7,3.7,3.2,1.3,1.4,1.8],[1.6,2.4,3.2,-2,2,-1.1,1.4],[1.8,3.4,-0.5,-1.6,0.5,0.9,0.6],[0.4,2.6,-1.5,-3.7,-0.8,-0.6,0.4],[1,3.8,-0.9,1.3,1.4,0.8,0.9]][r.id]
 const morph=[],delta=new T.Vector3()
 const mass=[1,1.35,.63,1.48,1.2,1.43,.92,.55,1,.87,.88,.91,1.34,1.38,1.2,.97,1.25,.69,1.14,.72][r.id]
 const chin=[1,10].includes(r.id)?0:[3,5,8,9,12,13,14].includes(r.id)?.63:1
 
 for(let i=0;i<n;i++){
   if(!used[i])continue
   const k=i*3,x=pt[k],y=pt[k+1],z=pt[k+2],w=Math.abs(x),side=x>=0?1:-1
   if(y>eye-.16&&y<eye+.057&&z>depth-.095&&w<.122){
    const dx=(1000*x-(l+r0)*.5)*64/(r0-l),dy=(y-eye)*1000,ax=Math.abs(dx)
    const mask=smooth5(depth-.094,depth-.016,z)*smooth5(121,76,ax)*smooth5(-158,-98,dy)
    const patch=(u,v,a,b)=>Math.exp(-(((ax-u)/a)**2+((dy-v)/b)**2))*mask
    const brow=patch(29,16,25,12),socket=patch(32,0,15,9)
    const cheek=patch(49,-25,22,25),jaw=patch(53,-76,27,33)
    const nose=patch(0,-24,12,29),tip=patch(0,-100,31,19)
    const bare=r.id===10?0:1
    morph.push(k,.001*bare*(Math.tanh(dx*.06)*(zygoma*cheek+mandible*jaw)+skew*nose),
     .001*bare*(skew*side*brow-.45*chinTip*tip),
     .001*(bare*(ridge*brow+.66*zygoma*cheek+bridge*nose+chinTip*tip)-orbit*socket))
   }
   const key=Math.round(x*50000)*137438953472+Math.round(y*50000)*65536+Math.round(z*50000)
   let base=seen.get(key)
   if(base===undefined){remap[i]=i;seen.set(key,i)}
   else{remap[i]=base;mated.push(k,base*3)}
   const mouth=chin*smooth5(.09,.039,w)*smooth5(.035,.07,eye-y)*smooth5(.184,.116,eye-y)*smooth5(depth-.044,depth-.003,z)
   const brow=(r.id!==10&&r.id!==1&&r.id!==0?1:0)*smooth5(.005,.014,y-eye)*smooth5(.052,.026,y-eye)*smooth5(.094,.043,w)*smooth5(depth-.036,depth,z)
   const sternum=smooth5(.18,.104,w)*smooth5(.09,.225,y-pivot.y)*smooth5(.49,.364,y-pivot.y)*smooth5(.043,.117,z)
   const hem=smooth5(.35,.51,y)*smooth5(.932,.684,y)*smooth5(.117,.198,Math.hypot(x,z))*smooth5(.049,.123,abs(z))
   const hair=[3,5,8,9,12,13].includes(r.id)?smooth5(.065,.145,eye-y)*smooth5(.379,.235,eye-y)*smooth5(.13,.069,w)*smooth5(depth-.025,depth+.026,z):0
   if(base===undefined&&(hair+brow+mouth+sternum+hem>.001))rows.push(k,mouth,brow,sternum,hem,hair,side)
   movable[i]=y<.135||y>eye+.047?.015:compliance(y,w)
 }
 function compliance(y,w){return .4+.48*smooth5(.105,.365,w)+.11*smooth5(1.18,.96,y)}
 // Restrict costs to the moving parts of the garment, shoulders, elbow
 // creases and hips. Keep sharp creases and intentionally separate pieces.
 const pairs=new Set()
 function add(i,j){
  let u=remap[i],v=remap[j]
  if(u===v||!movable[u]||!movable[v])return
  const tag=Math.min(u,v)*65536+Math.max(u,v)
  if(pairs.has(tag))return
  const a=u*3,b=v*3
  const x=pt[a]-pt[b],y=pt[a+1]-pt[b+1],z=pt[a+2]-pt[b+2],len=Math.sqrt(x*x+y*y+z*z)
  if(len<.00012||pt[a+1]<.142||pt[a+1]>eye+.024)return
  pairs.add(tag)
  const sleeve=abs(pt[a])>.30&&pt[a+1]>1.08
  const limit=sleeve?1.74:pt[a+1]<.92?1.5:1.36
  const cap=limit*len+.0024
  edges.push(a,b,cap*cap,cap,movable[u]/(movable[u]+movable[v]))
 }
 for(let i=0;i<index.length;i+=3){
  let a=index[i],b=index[i+1],c=index[i+2];add(a,b);add(b,c);add(c,a)
 }
 const join=Uint32Array.from(mated),E=Float32Array.from(edges),face=Float32Array.from(rows)
 
 const T0=new T.Vector3(),T1=new T.Vector3(),T2=new T.Vector3()
 const drape=gaitStyles10[r.id].cloth
 let clock=-1,flow=0,lastStep=0,lag=0,oldActor=null,vertical=0,drop=0,oldV=0
 return (now,dt,pawn)=>{
  const jaw=r.head.quaternion
  const throb=.15+.85*r.effort,hit=r.m?.hurt||0
  const bite=clamp(hit*.81+throb*.51+.08*Math.sin(now*.106+r.id),0,1)
  T0.set(0,-.0041*bite,.001*bite).applyQuaternion(jaw)
  T1.set(0,-.0025*throb+.0016*hit,.001).applyQuaternion(jaw)
  const breath=(.0035+.001*r.effort)*sin(now*(.062+r.id*.0003)+r.id*.87)
  T2.set(0,breath*.54,breath).applyQuaternion(r.chest.quaternion)
  if(oldActor!==r.secondaryActor){flow=lag=lastStep=drop=vertical=oldV=0;oldActor=r.secondaryActor}
  if(now!==clock){
   const speed=clamp((pawn?.vx||0)*.16,-1,1)
   const dd=Math.min(dt,2.5)
   lag+=(speed-lastStep)*.34
   lastStep=speed
   lag=(lag-flow*(.18/mass)*dd)*Math.pow(.665,dd/Math.sqrt(mass))
   flow=clamp(flow+lag*dd,-1.5,1.5)
   const v=clamp((pawn?.v||0)/16,-1,1)
   drop+=(v-oldV)*.49
   oldV=v
   drop=(drop-.21*vertical*dd/mass)*Math.pow(.678,dd/Math.sqrt(mass))
   vertical=clamp(vertical+drop*dd,-1,1)
   clock=now
  }
  for(let i=0;i<face.length;i+=7){
   const k=face[i],mouth=face[i+1],brow=face[i+2],chest=face[i+3],hem=face[i+4],hair=face[i+5],side=face[i+6]
   const wave=sin(6.283185*(r.phase||0)-5*(.94-pt[k+1]))*(r.m?.step||0)
   const pull=drape*(flow*(.015*hem+.009*hair)+hem*side*wave*.009)
   const flutter=drape*(vertical*(hem*.017+hair*.009)+hem*side*.004*wave)
   p[k]+=mouth*T0.x+brow*T1.x+chest*T2.x-pull
   p[k+1]+=mouth*T0.y+brow*T1.y+chest*T2.y+Math.abs(pull)*.32+flutter
   p[k+2]+=mouth*T0.z+brow*T1.z+chest*T2.z+pull*side*.32
  }
  for(let j=0;j<morph.length;j+=4){
   const k=morph[j]
   delta.fromArray(morph,j+1).applyQuaternion(jaw)
   p[k]+=delta.x;p[k+1]+=delta.y;p[k+2]+=delta.z
  }
  // Distance constraints with compliance. Correct only the excess
  // stretch; neutral lengths, folds, and moving garment hems stay intact.
  for(let pass=0;pass<2;pass++)for(let i=0;i<E.length;i+=5){
   const a=E[i],b=E[i+1],x=p[b]-p[a],y=p[b+1]-p[a+1],z=p[b+2]-p[a+2],l=x*x+y*y+z*z
   if(l<=E[i+2])continue
   const d=(1-E[i+3]/Math.sqrt(l))*(pass?.75:.87),s=E[i+4]*d,t=d-s
   p[a]+=s*x;p[a+1]+=s*y;p[a+2]+=s*z;p[b]-=t*x;p[b+1]-=t*y;p[b+2]-=t*z
  }
  for(let i=0;i<join.length;i+=2){
   const a=join[i],b=join[i+1];p[a]=p[b];p[a+1]=p[b+1];p[a+2]=p[b+2]
  }
 }
}
