// The chart is exported from the Unity tailor in original vertex order.
// Coordinate Z and triangle winding change when imported into Three.
function dress10(T,r,mesh,xyz,n){
 if(typeof suitData10==='undefined'||!suitData10[r.id]||!T.DataArrayTexture)return null
 const decode=x=>Uint8Array.fromBase64?Uint8Array.fromBase64(x):Uint8Array.from(atob(x),c=>c.charCodeAt(0))
 const bytes=decode(suitData10[r.id]),file=new DataView(bytes.buffer)
 const count=file.getUint32(0,true),indexCount=file.getUint32(4,true)
 if(file.getUint32(8,true)!==n)throw Error('Garment bind order '+r.id)
 const C=48,rows=17,size=rows*C,offset=12+24*size
 const pins=new Uint16Array(bytes.buffer,12,12*size)
 const positions=new Float32Array(3*count),uv=new Float32Array(count*2),pieces=new Float32Array(count*4)
 const data=new Float32Array(count*6),colors=new Float32Array(count*3)
 const next=i=>i%C===C-1?i-C+1:i+1
 for(let k=0;k<count;k++){
  const j=offset+k*18,i=file.getUint16(j,true)
  data.set([i,next(i),bytes[j+2]/255,bytes[j+3]/255,file.getInt16(j+4,true)/1e4,bytes[j+6]/255],6*k)
  for(let q=0;q<3;q++)colors[k*3+q]=Math.pow(bytes[j+7+q]/255,2.2)
  uv.set([file.getInt16(j+10,true)/1e4,file.getInt16(j+12,true)/1e4],k*2)
  pieces.set([bytes[j+14]/255,bytes[j+15]/255,bytes[j+16],bytes[j+17]],k*4)
 }
 const geo=new T.BufferGeometry()
 const set=(k,v,w)=>geo.setAttribute(k,new T.BufferAttribute(v,w))
 set('position',positions,3);set('uv',uv,2);set('panel',pieces,4);set('tint',colors,3)
 geo.setIndex(new T.BufferAttribute(new Uint16Array(bytes.buffer,offset+count*18,indexCount),1))
 // The body retains its original vertex order for skinning. Hide triangles
 // completely beneath the closed backing. Older garment exports have no mask.
 const cutAt=offset+count*18+indexCount*2
 if(bytes.length>cutAt){
  const size=file.getUint32(cutAt,true)
  if(size%3||size>mesh.geometry.index.count||cutAt+4+2*size!==bytes.length)throw Error('Invalid lining indices')
  mesh.geometry.setIndex(new T.BufferAttribute(new Uint16Array(bytes.buffer,cutAt+4,size),1))
 }
 const texture=new T.DataArrayTexture(decode(loomData10),256,256,6)
 texture.wrapS=texture.wrapT=T.RepeatWrapping;texture.magFilter=T.LinearFilter
 texture.minFilter=T.LinearMipmapLinearFilter;texture.generateMipmaps=true;texture.needsUpdate=true
 const mat=new T.ShaderMaterial({side:T.DoubleSide,uniforms:{loom:{value:texture},styleId:{value:patterns10[r.id].cut}},
 vertexShader:`attribute vec3 tint;attribute vec4 panel;varying vec3 shade,N;varying vec4 part;varying vec2 st;
 void main(){N=normalMatrix*normal;st=uv;part=panel;shade=tint;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}`,
 fragmentShader:`uniform highp sampler2DArray loom;uniform float styleId;varying vec3 shade,N;varying vec4 part;varying vec2 st;
 void main(){
  vec2 edge=min(part.xy,1.-part.xy);
  float m=part.z,j=part.w,plate=1.-step(.3,abs(m-3.));
  vec4 field=texture(loom,vec3(st*mix(2.19,1.3,plate),m));
  float wear=texture(loom,vec3(st*1.73,3.)).b-.5;
  vec3 n=normalize(N+.56*vec3(field.rg-.5,0.));if(n.z<0.)n=-n;
  vec3 dye=shade;
  if(abs(j-7.)<.2&&(abs(st.x)<.036||(abs(st.x)<.127&&abs(part.y-.6)<.08)))dye=vec3(.18,.022,.012);
  if(abs(j-5.)<.2){vec2 d=abs(fract(st*7.6)-.5);dye=mix(dye,vec3(.12,.031,.019),.46*(step(.28,d.x)+step(.28,d.y)));}
  float trim=1.-smoothstep(.027,.066,abs(edge.y-.088));
  float pin=1.-smoothstep(.003,.005,length(vec2((fract(st.x*16.)-.5)/16.,(part.y-.76)*.082)));
  if(j>0.5&&j<2.5)dye=mix(dye,vec3(.34,.19,.055),pin);
  if(abs(j-8.)<.2)dye*=mix(1.43,.48,step(.15,min(edge.x,edge.y)));
  if(abs(j-11.)<.2)dye*=.61;
  if(abs(j-12.)<.2)dye*=.68+.28*sin(part.y*3.14159);
  if(abs(j-13.)<.2){
   float d=abs(fract(part.x*8.)-.5);
   float stud=1.-smoothstep(.002,.0045,length(vec2(d*.042,(edge.y-.17)*.108)));
   dye*=1.-.29*(1.-smoothstep(.10,.14,edge.y));
   if(m>1.5)dye=mix(dye,vec3(.31,.16,.045),stud);
   else dye*=.72+.28*smoothstep(.01,.15,fract(part.y*5.+part.x));
  }
  float grit=clamp(.95+1.18*(field.b-.5)+.68*wear,.45,1.45);
  float rim=.64+.36*smoothstep(.01,.12,edge.y);
  vec3 l=normalize(vec3(-.43,.86,.64)),h=normalize(l+vec3(0.,0.,1.));
  vec3 col=dye*grit*rim*(.38+1.13*max(dot(l,n),0.));
  col+=vec3(.13,.082,.043)*trim*.37+mix(.036,.24,plate)*pow(max(.0,dot(h,n)),mix(41.,17.,field.a));
  gl_FragColor=vec4(col,1.);
  #include <colorspace_fragment>
 }`})
 const item=new T.Mesh(geo,mat);item.frustumCulled=false;mesh.add(item)
 const [first,last,material,hex]=patterns10[r.id].arm
 const bands=25,facets=24,verts=bands*facets*2,indices=[]
 const cuffPos=new Float32Array(3*verts),tints=new Float32Array(3*verts)
 const panels=new Float32Array(4*verts),st=new Float32Array(2*verts)
 const dye=new T.Color('#'+hex),cuffGeo=new T.BufferGeometry(),sections=[]
 for(let k=0;k<verts;k++){
  const j=k%facets,row=(k/facets|0)%bands
  panels.set([j/facets,row/(bands-1),material,13],4*k)
  st.set([.36*j/facets,.16*row/(bands-1)],k*2)
  dye.toArray(tints,3*k)
  const b=j===facets-1?k-j:k+1
  if(row)indices.push(k-facets,k,b-facets,b-facets,k,b)
 }
 for(const [attr,array,dim] of [['position',cuffPos,3],['tint',tints,3],['panel',panels,4],['uv',st,2]])
  cuffGeo.setAttribute(attr,new T.BufferAttribute(array,dim))
 cuffGeo.setIndex(indices)
 const guards=new T.Mesh(cuffGeo,mat);guards.frustumCulled=false;item.add(guards)
 const up=new T.Vector3(),across=up.clone(),center=up.clone(),point=up.clone()
 r.fitCuff10=(side,source,elbow,axis,turn,stretch)=>{
  if(!sections[side]){
   let end=0
   for(let j=0;j<source.length;j+=13)if(source[j+1]>.8)end=Math.max(end,source[j+4])
   const start=first
   const rings=sections[side]=[]
   for(let row=0;row<bands;row++){
    const s=end*(start+(last-start)*row/(bands-1))*.01,rad=[]
    for(let j=0;j<source.length;j+=13)if(source[j+1]>.67&&Math.abs(source[j+4]-s)<.023)
     rad.push(Math.hypot(source[j+5],source[j+6],source[j+7]))
    rad.sort((a,b)=>a-b)
    rings.push([s,Math.max(.038,Math.min(r.id===3?.095:.084,rad[rad.length*.83|0]||.052))+.004])
   }
   for(let pass=0;pass<4;pass++)for(let j=1;j<bands-1;j++)
    rings[j][1]=.5*rings[j][1]+.25*(rings[j-1][1]+rings[j+1][1])
  }
  up.set(0,1,0).applyQuaternion(turn).projectOnPlane(axis).normalize()
  across.crossVectors(axis,up)
  for(let row=0;row<bands;row++){
   const [s,rad]=sections[side][row]
   center.copy(elbow).addScaledVector(axis,s*stretch)
   const radius=rad+(row===0||row===bands-1?-.004:row===2||row===bands-3?.003:0)
   for(let j=0;j<facets;j++){
    const theta=2*Math.PI*j/facets
    point.copy(center).addScaledVector(up,radius*Math.cos(theta)).addScaledVector(across,.93*radius*Math.sin(theta))
    point.toArray(cuffPos,((side*bands+row)*facets+j)*3)
   }
  }
 }
 let grid=new Float32Array(size*3),tmp=new Float32Array(size*3)
 const dirs=new Float32Array(size*3)
 function fit(){
  guards.visible=!!sections[0]&&!!sections[1]&&!(r.id===2&&r.throwing)
  cuffGeo.attributes.position.needsUpdate=true;cuffGeo.computeVertexNormals()
  for(let k=0;k<size;k++){
   let x=0,y=0,z=0
   for(let p=12*k;p<12*k+12;p+=2){
    const i=pins[p]*3,w=pins[p+1]/65535
    x+=xyz[i]*w;y+=xyz[i+1]*w;z+=xyz[i+2]*w
   }
   grid[k*3]=x;grid[k*3+1]=y;grid[k*3+2]=z
  }
  for(let pass=0;pass<3;pass++){
   for(let k=0;k<size;k++){
    const a=(k%C?k-1:k+C-1)*3,b=next(k)*3,up=(k<C?k:k-C)*3,down=(k>=size-C?k:k+C)*3
    for(let c=0;c<3;c++)tmp[k*3+c]=.46*grid[k*3+c]+.19*(grid[a+c]+grid[b+c])+.08*(grid[up+c]+grid[down+c])
   }
   let swap=tmp;tmp=grid;grid=swap
  }
  for(let start=0;start<grid.length;start+=3*C){
   let x=0,y=0,z=0
   for(let i=start;i<start+3*C;i+=3){x+=grid[i];y+=grid[i+1];z+=grid[i+2]}
   for(let i=start;i<start+3*C;i+=3){
    const a=grid[i]-x/C,b=grid[i+1]-y/C,c=grid[i+2]-z/C
    const d=1/Math.sqrt(a*a+b*b+c*c+.000001)
    dirs[i]=a*d;dirs[i+1]=b*d;dirs[i+2]=c*d
   }
  }
  for(let k=0;k<count;k++){
   const q=k*6,u=data[q+2],v=data[q+3],h=data[q+4]+.008*data[q+5]*(r.m?.air||0)
   for(let c=0;c<3;c++){
    const a=data[q]*3+c,b=data[q+1]*3+c,e=a+3*C,f=b+3*C
    positions[k*3+c]=(1-v)*((1-u)*(grid[a]+h*dirs[a])+u*(grid[b]+h*dirs[b]))+
     v*((1-u)*(grid[e]+h*dirs[e])+u*(grid[f]+h*dirs[f]))
   }
  }
  geo.attributes.position.needsUpdate=true;geo.computeVertexNormals()
 }
 return {fit,dispose(){delete r.fitCuff10;cuffGeo.dispose();texture.dispose();geo.dispose();mat.dispose();mesh.remove(item)}}
}
