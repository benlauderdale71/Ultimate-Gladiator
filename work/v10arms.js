// Continuous sleeve deformation in an anatomical arm frame. The bend uses
// a rounded, transported centerline so the inside of an elbow can compress
// without folding the outer edge of a bracer into the upper arm.
function upper10({T,r,geo,pt,no,ji,wt,src,joints,n,pivot}){
 const V=T.Vector3,Q=T.Quaternion,M=T.Matrix4
 const A=geo.attributes.position.array,B=geo.attributes.normal.array

 const active=new Uint8Array(n)
 for(const j of geo.index.array)active[j]=1
 const records=r.limbs.map((limb,j)=>{
  const s=j?'Left':'Right',sign=limb.sign,a=src[s+'Arm'],b=src[s+'ForeArm'],c=src[s+'Hand']
  const oldU=b.clone().sub(a),oldV=c.clone().sub(b),len0=oldU.length(),len1=oldV.length()
  oldU.normalize();oldV.normalize()
  const stretch=new Q().setFromUnitVectors(oldV,oldU)
  
  const pos=new V(),normal=new V(),upperWeights=joints.map(([name])=>name.startsWith(s)&&/Arm|Hand/.test(name)?1:0)
  const lut=[],halfBand=.085
  for(let i=0;i<n;i++){
   if(!active[i])continue
   const u=i*3
   pos.fromArray(pt,u)
   if(pos.x*sign<.116||Math.abs(pos.z-b.z)>.285||Math.abs(pos.y-b.y)>.265)continue
   let weight=0
   for(let k=4*i;k<4*i+4;k++)weight+=upperWeights[ji[k]]*wt[k]/255
   // Prevent torso and hip geometry being captured by a sleeve. Reassert
   // the anatomy in the outer 60% when painted weights fade too soon.
   weight=Math.max(weight,smooth5(.335,.434,sign*pos.x)*smooth5(.215,.135,abs(pos.y-b.y)))
   if(weight<.086)continue

   pos.sub(b);normal.fromArray(no,u)
   const s0=pos.dot(oldU),s1=pos.dot(oldV),mix=smooth5(-.07,.07,(s0+s1)*.5)
   const ss=mix5(s0,s1,mix)
   const axis=oldU.clone().lerp(oldV,mix).normalize()
   const hs=new Q().slerp(stretch,mix)
   const radialPos=pos.addScaledVector(axis,-ss).applyQuaternion(hs)
   normal.applyQuaternion(hs)
   const rad=radialPos.length(),at=clamp(ss/len1,0,1)
   const intensity=smooth5(-len0-.067,-len0+.124,ss)*smooth5(.087,.843,weight)
   if(intensity<=.002)continue
   const cuff=smooth5(.75,1,at)
   let end=ss
   if(at>.65){
    const ideal=clamp(.0385+(r.id===3||r.id===5?.004:0),.036,.045)
    // Avoid raw scan protrusions beyond the hand cut and bring the cross
    // section inside the grip cuff. The hand and its geometry stay rigid.
    radialPos.multiplyScalar(mix5(1,clamp(ideal/Math.max(rad,.001),.39,1.26),cuff*.89))
    end=Math.min(len1+.006,ss)
   }
   const region=clamp((ss/halfBand+1)*16,0,31.99997)
   const belly=smooth5(-len0*.9,-len0*.49,ss)*smooth5(-.008,-len0*.34,ss)
   const crease=Math.exp(-(ss*ss)/.0027),idx=region|0
   lut.push(u,intensity,idx*16,region-idx,end,...radialPos.toArray(),...normal.toArray(),belly,crease)
  }
  const data=Float32Array.from(lut),rotations=new Float32Array(33*16),matrix=new M(),turn=new Q()
  const muscle=[7,11,17,19,0].includes(r.id)?.093:.033
  const fromShoulder=new Q(),down=new V(),u=new V(),v=new V(),q1=new Q()
  const armDir=new V(),rest=new V(),wrist=new V(),target=new V()
  return function run10(base,elbow,grasp,chest){
    wrist.copy(grasp)
    const g=limb.hand.position
    wrist.copy(g).addScaledVector(target.copy(elbow).sub(g).normalize(),r.id===3||r.id===5?.039:.035)
    u.copy(elbow).sub(base);v.copy(wrist).sub(elbow)
    const D=u.length()/len0,E=v.length()/len1
    u.normalize();v.normalize()
    const dot=clamp(u.dot(v),-.998,.999)
    const flex=.5-.5*dot
    // Aim via a neutral downward pose. Its reference plane stays valid when
    // the wrist crosses the midline or the upper arm lies across the chest.
    rest.copy(oldU).applyQuaternion(chest)
    down.set(sign*.36,-.89,.32).normalize().applyQuaternion(chest)
    fromShoulder.setFromUnitVectors(rest,down).multiply(chest)
    fromShoulder.premultiply(turn.setFromUnitVectors(down,u))
    q1.setFromUnitVectors(u,v).multiply(fromShoulder)
    armDir.copy(v).sub(u)

    for(let j=0;j<=32;j++){
     const f=j/32,t=f*f*(3-2*f)
     turn.slerpQuaternions(fromShoulder,q1,t)
     matrix.makeRotationFromQuaternion(turn).toArray(rotations,16*j)
    }
    r.fitCuff10?.(j,data,elbow,v,q1,E)
    const M=rotations,p=data
    for(let j=0;j<p.length;j+=13){
     const i=p[j],w=p[j+1],k=p[j+2],l=p[j+3],s=p[j+4],belly=p[j+11],crease=p[j+12]
     const cx=p[j+5],cy=p[j+6],cz=p[j+7],nx=p[j+8],ny=p[j+9],nz=p[j+10]
     const edge=clamp(.5+.5*s/halfBand,0,1)
     const ti=s<0?D*s:E*s,axis=s<0?u:v
     const round=halfBand*.655*edge*(1-edge)
     const radialScale=1+belly*muscle*flex+.025*crease*flex
     for(let c=0;c<3;c++){
      const m=k+c
      const aa=M[m]+(M[m+16]-M[m])*l,bb=M[m+4]+(M[m+20]-M[m+4])*l,cc=M[m+8]+(M[m+24]-M[m+8])*l
      const center=elbow.getComponent(c)+ti*axis.getComponent(c)+round*armDir.getComponent(c)
      const goal=center+(cx*aa+cy*bb+cz*cc)*radialScale
      A[i+c]+=w*(goal-A[i+c])
      B[i+c]+=w*(nx*aa+ny*bb+nz*cc-B[i+c])
     }
    }
   }
 })
 return records
}
