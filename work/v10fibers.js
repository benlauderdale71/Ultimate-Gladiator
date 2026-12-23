// Sparse, tapered guard hairs are rooted on the live surface. Each root
// stores a triangle and barycentric coordinates so that hair follows both
// the face and shoulder movement without putting motion into the color map.
function fibers10(T,r,mesh,pt,no,uv,mat){
 const id=r.id
 if(![3,5,8,9,12,13].includes(id))return ()=>{}
 const I=mesh.geometry.index.array,P=mesh.geometry.attributes.position.array,N=mesh.geometry.attributes.normal.array
 const roots=[],attr=[],tex=[],indices=[],eye=eyes10[id],center=(eye[0]+eye[1])*.0005,high=eye[2]*.001,front=eye[3]*.001
 let state=id*104729+582
 const rnd=()=>{state=(Math.imul(1664525,state)+1013904223)>>>0;return state/4294967296}
 const baseLength=({3:.023,5:.036,8:.019,9:.029,12:.018,13:.036})[id]
 for(let i=0;i<I.length;i+=3){
  const a=I[i],b=I[i+1],c=I[i+2],u=a*3,v=b*3,w=c*3
  const y=high-pt[u+1],z=pt[u+2]-front,x=abs(pt[u]-center)
  const fur=id===3&&y>.151&&y<.319&&x>.135&&x<.36&&pt[u+2]>.008
  if(!fur&&(y<.076||y>baseLength*5+.122||x>.116||z<-.039||z>.141||no[u+2]<.06||y<.095&&x<.028))continue
  const p=pt[v]-pt[u],q=pt[v+1]-pt[u+1],l=pt[v+2]-pt[u+2],d=pt[w]-pt[u],e=pt[w+1]-pt[u+1],f=pt[w+2]-pt[u+2]
  const area=.5*Math.hypot(q*f-l*e,l*d-p*f,p*e-q*d)
  const count=Math.floor(Math.min(21,area*(fur?15800:44700))+rnd())
  for(let j=0;j<count&&roots.length<13*2750;j++){
   const a1=Math.sqrt(rnd()),s=1-a1,t=a1*rnd(),h=a1-t,m=attr.length/3
   const y0=high-(pt[u+1]*s+pt[v+1]*t+pt[w+1]*h)
   const x0=pt[u]*s+pt[v]*t+pt[w]*h-center
   if(!fur&&(y0<.073||y0<.092&&abs(x0)<.027||y0>.236))continue
   const len=(fur?.018:baseLength)*(.39+.72*rnd())*smooth5(.056,.109,y0)
   const seed=rnd()*6.283,direction=(rnd()-.5)*.26+(fur?x0*.94:-x0*.79)
   roots.push(u,v,w,s,t,h,len,direction,seed,(.00024+.00046*rnd()),fur?1:0)
   const U=uv[2*a]*s+uv[2*b]*t+uv[2*c]*h,W=uv[2*a+1]*s+uv[2*b+1]*t+uv[2*c+1]*h
   const value=.58+.52*rnd()
   for(let j=0;j<5;j++){tex.push(U,W);attr.push(j<2?0:j<4?.58:1,value,fur?1:0)}
   indices.push(m,m+1,m+2,m+1,m+3,m+2,m+2,m+3,m+4)
  }
 }
 const root=Float32Array.from(roots),g=new T.BufferGeometry(),xyz=new T.BufferAttribute(new Float32Array(attr.length),3)
 xyz.setUsage(T.DynamicDrawUsage);g.setAttribute('position',xyz);g.setAttribute('arc10',new T.Float32BufferAttribute(attr,3));g.setAttribute('uv',new T.Float32BufferAttribute(tex,2));g.setIndex(indices)
 const shader=new T.ShaderMaterial({side:T.DoubleSide,uniforms:{dye9:mat.uniforms.dye9,studio:mat.uniforms.studio},
  vertexShader:`attribute vec3 arc10;
   varying vec3 hairV;
   varying vec2 lookup;
   void main(){lookup=uv;hairV=arc10;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}`,
  fragmentShader:`uniform sampler2D dye9;
   uniform float studio;
   varying vec3 hairV;
   varying vec2 lookup;
   void main(){
    vec3 dye=texture2D(dye9,lookup).rgb;
    float l=dot(dye,vec3(.2,.64,.16));
    if(hairV.z<.5&&((dye.r-dye.b>.22&&dye.r>.61)||l<.05))discard;
    vec3 tint=studio>1.5?vec3(1.23,.86,.68):vec3(1.03,1.02,1.04);
    vec3 tone=mix(dye,vec3(l),.17)*(.89+.35*hairV.x)*hairV.y;
    gl_FragColor=vec4(tint*(tone+vec3(.052,.044,.033)*hairV.x*hairV.x),1.);
   }`})
 const sh=new T.Mesh(g,shader)
 sh.frustumCulled=false;sh.visible=false;mesh.add(sh)
 const sideVec=new T.Vector3(),flow=new T.Vector3(),dst=xyz.array
 let then=-1,owner,previous=0
 const deflection=new Float32Array(48),speed=new Float32Array(48)
 return function comb(time){
  sh.visible=mat.uniforms.armory.value<.5||typeof modelZoom!=='undefined'&&modelZoom>0
  if(!sh.visible)return
  sideVec.set(1,0,0).applyQuaternion(r.head.quaternion)
  flow.set(0,-.94,.36).applyQuaternion(r.head.quaternion)
  const wind=.027*sin(.062*time+id)+(r.m?.hurt||0)*.23
  const dt=Math.min(2,Math.max(0,time-then)),speedX=r.head.position.x
  if(owner!==r.secondaryActor||then<0||time<then||time-then>4){
   deflection.fill(0);speed.fill(0);previous=speedX;owner=r.secondaryActor
  }
  if(dt>0)for(let b=0;b<speed.length;b++){
   const t=b/48
   const goal=wind+.048*sin(b*3.8+time*(.063+.024*t))
   speed[b]=(speed[b]+(goal-deflection[b])*(.11+.13*t)*dt-(speedX-previous)*(.42+.49*t))*Math.pow(.74,dt)
   deflection[b]=clamp(deflection[b]+dt*speed[b],-.38,.38)
  }
  previous=speedX;then=time
  for(let i=0,j=0;i<root.length;i+=11,j+=15){
   const a=root[i],b=root[i+1],c=root[i+2],s=root[i+3],t=root[i+4],h=root[i+5],length=root[i+6],phase=root[i+8],width=root[i+9],fur=root[i+10]
   const wave=sin(phase+time*.048),bend=root[i+7]+.029*wave+deflection[Math.abs(phase*13|0)%48]*(fur?.41:1)
   for(let k=0;k<3;k++){
    const pos=P[a+k]*s+P[b+k]*t+P[c+k]*h,nn=N[a+k]*s+N[b+k]*t+N[c+k]*h
    const dir=flow.getComponent(k),across=sideVec.getComponent(k)
    const span=width*across
    const mid=pos+length*((.52-.08*bend*bend)*dir+nn*(fur?.38:.21)+across*(.42*bend+.04*wave))
    dst[j+k]=pos-span-nn*.00041;dst[j+k+3]=pos+span-nn*.00041
    dst[j+k+6]=mid-.5*span;dst[j+k+9]=mid+.5*span
    dst[j+k+12]=pos+length*((1-.33*bend*bend)*dir+nn*(fur?.32:.16)+across*bend)
   }
  }
  xyz.needsUpdate=true
 }
}
