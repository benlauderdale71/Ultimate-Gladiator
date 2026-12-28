// Object-space geometry is created just once per chosen pair. Material channels and
// tangent-independent coloring are packed into one indexed mesh per rigid bone.
function makeForge(T){
 const pendingMaps=typeof requestSurfaces10==='function'?requestSurfaces10():null
 const geos=new Map(),materials=new Map(),V=T.Vector3
 // Shared, unlit material data. Never duplicate the two atlases per skeleton.
 function texture(name){
  if(typeof document==='undefined'||!document?.getElementById)return null
  const source=document.getElementById(name)
  if(!source)return null
  const m=new T.Texture(source)
  m.flipY=false
  m.minFilter=T.LinearMipMapLinearFilter||T.LinearMipmapLinearFilter
  m.magFilter=T.LinearFilter
  if(source.complete&&source.naturalWidth)m.needsUpdate=true
  else source.addEventListener('load',()=>{m.needsUpdate=true},{once:true})
  return m
 }
 const skinAtlas=texture('skinAtlas'),reliefAtlas=texture('reliefAtlas'),workMap=texture('material9')
 function dress(m,id){
  const u=m.uniforms
  u.epidermis.value=skinAtlas;u.relief.value=reliefAtlas
  u.workmanship.value=workMap
  const loaded=m=>m&&m.image&&m.image.complete!==false&&m.image.naturalWidth!==0
  function syncMaps(){
   u.haveWork.value=loaded(workMap)?1:0
   u.materialMaps.value=loaded(skinAtlas)&&loaded(reliefAtlas)?1:0
  }
  syncMaps()
  // Resolve once even when a file is absent. Leaving permanent image
  // listeners here would retain every evicted fighter in a damaged folder.
  if(pendingMaps)pendingMaps.then(syncMaps)
  else for(const m of [skinAtlas,reliefAtlas,workMap]){
   if(m?.image&&!loaded(m))m.image.addEventListener?.('load',syncMaps,{once:true})
  }
  // Skin variation, secondary blend, weathering, and phase of microrelief.
  const profiles=[
   [0,3,.97],[6,0,.73],[1,0,.8],[3,1,1.22],[6,2,1],
   [0,1,1.12],[0,7,.86],[2,7,.71],[7,2,.91],[0,2,1.17],
   [7,0,.84],[2,0,1.02],[0,6,.91],[1,3,1.14],[6,7,.89],
   [0,1,.98],[1,6,.82],[2,4,.59],[5,4,.53],[4,7,.68]
  ]
  const [a,b,w]=profiles[id]
  u.complexion.value.set(a,b,w,(id*.618033989)%1)
 }
 const surfaces=new Map()
 function setPalette(P){
  surfaces.clear()
  for(const [key,kind] of [['skin',1],['hair',2],['leather',4],['cloth',5],['trim',5]]){
   if(P[key])surfaces.set(new T.Color(P[key]).getHex(),kind)
  }
 }
 function cached(k,build){if(!geos.has(k))geos.set(k,build());return geos.get(k)}
 function mat(col,m=0,r=.7){
  const key=col+'/'+m+'/'+r
  if(!materials.has(key))materials.set(key,new T.MeshStandardMaterial({color:col,metalness:m,roughness:r,side:T.DoubleSide}))
  return materials.get(key)
 }
 function group(p,x=0,y=0,z=0){let g=new T.Group();g.position.set(x,y,z);if(p)p.add(g);return g}
 function mesh(p,geo,m,x=0,y=0,z=0){
  const b=new T.Mesh(geo,m?.isMaterial?m:mat(m));b.position.set(x,y,z);p.add(b);return b
 }
 function ball(p,m,x,y,z,a,b,d,n=14){
  const e=mesh(p,cached('s'+n,()=>new T.SphereGeometry(1,n,Math.max(5,n>>1))),m,x,y,z)
  e.scale.set(a,b,d);return e
 }
 function box(p,m,x,y,z,a,b,d){
  const e=mesh(p,cached('b',()=>new T.BoxGeometry(1,1,1)),m,x,y,z)
  e.scale.set(a,b,d);return e
 }
 function cyl(p,m,x,y,z,a,b,h,n=16){return mesh(p,cached('c'+[a,b,h,n],()=>new T.CylinderGeometry(a,b,h,n)),m,x,y,z)}
 const up=new V(0,1,0)
 function rod(p,m,a,b,r1,r2=r1,n=10){
  const d=new V(...b).sub(new V(...a)),k=d.length()
  const e=cyl(p,m,(a[0]+b[0])*.5,(a[1]+b[1])*.5,(a[2]+b[2])*.5,r2,r1,k,n)
  e.quaternion.setFromUnitVectors(up,d.normalize());return e
 }
 function ring(p,m,x,y,z,r,w,n=26){return mesh(p,cached('r'+[r,w,n],()=>new T.TorusGeometry(r,w,6,n)),m,x,y,z)}
 function form(p,m,rows,n=20){
  const a=[],ix=[]
  for(let j=0;j<rows.length;j++){
    let [y,w,d,x=0,z=0]=rows[j]
    for(let i=0;i<n;i++){
      const u=2*Math.PI*i/n
      a.push(x+w*Math.sin(u),y,z+d*Math.cos(u))
      if(j){
        const k=(j-1)*n+i,l=(j-1)*n+(i+1)%n
        ix.push(k,l,k+n,k+n,l,l+n)
      }
    }
  }
  for(const top of [0,1]){
    const index=top?rows.length-1:0,off=a.length/3
    for(let i=0;i<n;i++){
     const k=(index*n+i)*3;a.push(a[k],a[k+1],a[k+2])
     if(i>=2)ix.push(off,off+i-top,off+i-1+top)
    }
  }
  const geo=new T.BufferGeometry()
  geo.setAttribute('position',new T.Float32BufferAttribute(a,3));geo.setIndex(ix);geo.computeVertexNormals()
  return mesh(p,geo,m)
 }
 function strip(p,m,points,r,n=6){
  if(points.length===2)return rod(p,m,...points,r,r,n)
  const geo=new T.TubeGeometry(new T.CatmullRomCurve3(points.map(a=>new V(...a))),Math.max(6,(points.length-1)*3),r,n,false)
  return mesh(p,geo,m)
 }
 function batch(g){
  let count=0,countI=0
  const list=[]
  g.updateWorldMatrix(true,true)
  const inv=g.matrixWorld.clone().invert()
  g.traverseVisible(q=>{
   if(!q.isMesh)return
   const a=q.geometry.attributes
   if(!a.normal)q.geometry.computeVertexNormals()
   count+=a.position.count;countI+=q.geometry.index?.count||a.position.count
   list.push(q)
  })
  if(!count)return
  const verts=new Float32Array(count*3),norms=new Int16Array(count*3),col=new Uint8Array(count*3),params=new Uint8Array(count*2)
  const tags=['face','muscle','cloth']
  const channel=tags.map(name=>new Float32Array(count))
  const kind=new Uint8Array(count),vectors=new Int8Array(count*3)
  let k=0,t=0
  const ix=count>65534?new Uint32Array(countI):new Uint16Array(countI),v=new V()
  for(const q of list){
   const o=inv.clone().multiply(q.matrixWorld),nm=new T.Matrix3().getNormalMatrix(o),a=q.geometry.attributes,m=q.material
   const indices=q.geometry.index
   const mx=m.color||new T.Color(1,1,1)
   const code=q.userData.surfaceKind??m.userData.surfaceKind??(m.metalness>.2?0:surfaces.get(mx.getHex())||0)
   for(let j=0;j<3;j++){
    const name=tags[j],attr=a[name]
    if(attr){for(let i=0;i<a.position.count;i++)channel[j][k+i]=attr.getX(i)}
    else if(q.userData[name])channel[j].fill(q.userData[name],k,k+a.position.count)
   }
   for(let j=0;j<(indices?.count||a.position.count);j++)ix[t++]=k+(indices?indices.getX(j):j)
   for(let j=0;j<a.position.count;j++,k++){
    v.fromBufferAttribute(a.position,j).applyMatrix4(o).toArray(verts,k*3)
    v.fromBufferAttribute(a.normal,j).applyMatrix3(nm).normalize()
    norms[3*k]=v.x*32767;norms[k*3+1]=v.y*32767;norms[k*3+2]=v.z*32767
    if(a.fiber){
     v.fromBufferAttribute(a.fiber,j).transformDirection(o)
     vectors[3*k]=v.x*127;vectors[3*k+1]=v.y*127;vectors[3*k+2]=v.z*127
    }
    const C=a.color
    col[k*3]=255*Math.sqrt(Math.min(1,mx.r*(C?C.getX(j):1)))
    col[k*3+1]=255*Math.sqrt(Math.min(1,mx.g*(C?C.getY(j):1)))
    col[k*3+2]=255*Math.sqrt(Math.min(1,mx.b*(C?C.getZ(j):1)))
    params[k*2]=(m.metalness||0)*255;params[k*2+1]=(m.roughness??.68)*255
    kind[k]=code
   }
  }
  g.clear()
  const geo=new T.BufferGeometry()
  geo.setAttribute('position',new T.BufferAttribute(verts,3))
  geo.setAttribute('normal',new T.BufferAttribute(norms,3,true))
  geo.setAttribute('restNormal',new T.BufferAttribute(norms.slice(),3,true))
  geo.setAttribute('pigment',new T.BufferAttribute(col,3,true))
  geo.setAttribute('surface',new T.BufferAttribute(params,2,true))
  geo.setAttribute('surfaceKind',new T.BufferAttribute(kind,1))
  geo.setAttribute('fiber',new T.BufferAttribute(vectors,3,true))
  // Permanent metric coordinates pin pores and color variation to deforming skin.
  geo.setAttribute('restPoint',new T.BufferAttribute(verts.slice(),3))
  for(let j=0;j<3;j++)geo.setAttribute(tags[j],new T.BufferAttribute(channel[j],1))
  geo.setIndex(new T.BufferAttribute(ix,1));geo.computeBoundingSphere()
  const skin=mesh(g,geo,shader)
  return skin
 }
 // Warm rim from the valley sun, cool bounce off the sky and a broad
 // specular strip on the metal. Normals and highlights follow each bone.
 const shader=new T.ShaderMaterial({
   side:T.DoubleSide,uniforms:{workmanship:{value:null},haveWork:{value:0},spark:{value:0},tone:{value:1},sunMap:{value:null},sun:{value:new T.Matrix4()},useShade:{value:0},
    contactMap:{value:null},useContact:{value:0},zoom:{value:1},armory:{value:0},flush:{value:0},courtyard:{value:null},reflectivity:{value:0},
    complexion:{value:new T.Vector4()},epidermis:{value:null},relief:{value:null},materialMaps:{value:0},studio:{value:0},stains:{value:new T.Vector4()},environment:{value:0},integrity:{value:1}},
   vertexShader:`
   attribute vec3 pigment;
   attribute vec2 surface;
   attribute float surfaceKind;
   attribute vec3 restPoint,fiber;
   attribute vec3 restNormal;
   varying vec3 restN;
   varying vec3 tangentV;
   varying float surf;
   varying vec2 screenUV;
   varying vec3 N,vColor,vLocal,vPosition,shadowCoord;
   uniform mat4 sun;
   varying vec2 mr;
   void main(){
    vec4 v=modelViewMatrix*vec4(position,1.);
    gl_Position=projectionMatrix*v;
    screenUV=gl_Position.xy*.5+.5;
    surf=surfaceKind;
    restN=restNormal;
    vPosition=v.xyz;
    shadowCoord=(sun*modelMatrix*vec4(position,1.)).xyz*.5+.5;
    bool hair=surfaceKind>1.5&&surfaceKind<2.5;
    vec3 direction=hair?(dot(fiber,fiber)>.001?fiber:vec3(.045,-.99,-.03)):vec3(1.,0.,0.);
    tangentV=normalize(normalMatrix*direction);
    N=normalMatrix*normal; vColor=pigment*pigment; mr=surface; vLocal=restPoint;
   }`,
   fragmentShader:`
   varying vec3 N,vColor,vLocal,vPosition,shadowCoord;
   varying vec2 mr;
   uniform float spark,tone,useShade,zoom,armory,flush,useContact;
   uniform sampler2D sunMap,contactMap;
   uniform sampler2D epidermis,relief;
   uniform vec4 complexion;
   uniform float materialMaps,studio,environment,integrity;
   uniform vec4 stains;
   uniform sampler2D courtyard;
   uniform float reflectivity;
   /* MATERIAL_DETAIL_9 */
   varying vec3 tangentV;
   varying float surf;
   varying vec2 screenUV;
   float hash(vec3 p){
     p=fract(p*.1031);
     p+=dot(p,p.zyx+31.32);
     return fract((p.x+p.y)*p.z);
   }
   float grain3(vec3 p){
     vec3 k=floor(p),f=fract(p); f=f*f*(3.-2.*f);
     return mix(mix(mix(hash(k),hash(k+vec3(1,0,0)),f.x),mix(hash(k+vec3(0,1,0)),hash(k+vec3(1,1,0)),f.x),f.y),
                mix(mix(hash(k+vec3(0,0,1)),hash(k+vec3(1,0,1)),f.x),mix(hash(k+vec3(0,1,1)),hash(k+vec3(1,1,1)),f.x),f.y),f.z);
   }
   // Cubic B-spline weights reconstruct the depth comparisons across
   // subtexel camera motion. Use the normal before pore and tool detail.
   vec4 taps10(float u){
     float a=1.-u;
     return vec4(a*a*a,4.-6.*u*u+3.*u*u*u,4.-6.*a*a+3.*a*a*a,u*u*u)/6.;
   }
   float shadow(float cosine){
     if(useShade<.5||any(lessThan(shadowCoord,vec3(.001)))||any(greaterThan(shadowCoord,vec3(.999))))return 1.;
     ivec2 size=textureSize(sunMap,0);
     vec2 sampleAt=shadowCoord.xy*vec2(size)-.5;
     ivec2 origin=ivec2(floor(sampleAt))-1;
     vec4 wx=taps10(fract(sampleAt.x)),wy=taps10(fract(sampleAt.y));
     float inv=1./(armory>.5?clamp(.9*zoom,1.,4.5):1.);
     float bias=.000058+(.00035+.00099*(1.-max(.0,cosine)))*inv;
     float blur=.000064+.00046*inv;
     float visible=0.;
     for(int x=0;x<4;x++)for(int y=0;y<4;y++){
       ivec2 coord=clamp(origin+ivec2(x,y),ivec2(0),size-1);
       float dep=texelFetch(sunMap,coord,0).r;
       visible+=wx[x]*wy[y]*smoothstep(-blur,blur,dep-shadowCoord.z+bias);
     }
     return visible;
   }
   // Sample a fixed spiral in camera units. Reconstruct the actual depth
   // texel's centre so subpixel hand movements do not darken flat faces.
   float contact(vec3 n){
     if(useContact<.5)return 1.;
     vec2 ray=vec2(.801,.598);
     ivec2 size=textureSize(contactMap,0);
     vec2 base=screenUV*vec2(size);
     float occ=0.;
     for(int i=0;i<12;i++){
       float stepSize=.89+float(i)*1.02;
       vec2 tap=base+stepSize*ray*zoom;
       ivec2 addr=clamp(ivec2(tap),ivec2(0),size-1);
       float dep=texelFetch(contactMap,addr,0).r;
       float dz=-vPosition.z-20.-dep*2980.;
       vec3 dir=vec3((vec2(addr)+.5-base)/max(.01,zoom),dz);
       float radius=max(.01,length(dir));
       float horizon=max(.0,(dot(dir,n)-.115)/radius-.119);
       occ+=horizon*(1.-smoothstep(7.,42.,radius));
       ray=mat2(-.73737,.67549,-.67549,-.73737)*ray;
     }
     return max(.436,1.-occ*.128);
   }
   // Stain coordinates stay attached to the skin and to the weapon even
   // while the camera or the cloth moves. Fade tiny droplets at distance.
   vec3 wounds10(vec3 color,vec3 light,vec3 n,Frame10 f,float amount,float face,float shade){
     if(amount<.001)return color;
     vec3 uvw=vLocal*(1.+.51*face)+vec3(13.7,2.8,.41)*stains.w;
     float tilt=.18*(stains.w-.5);
     uvw.x+=tilt*uvw.y;
     float scatter=grain3(uvw*vec3(49.,64.,38.));
     float smear=grain3(uvw*vec3(116.,22.,102.));
     float fleck=mix(.5,grain3(uvw*157.),1.-smoothstep(.0022,.0068,f.pixel));
     float val=.45*scatter+.41*smear+.14*fleck;
     float threshold=.796-.216*amount;
     float aa=.018+min(.067,12.*f.pixel);
     float mask=smoothstep(threshold-aa,threshold+aa,val);
     mask=max(mask,smoothstep(.91-.13*amount,.98-.13*amount,fleck)*.84);
     vec3 glaze=mix(vec3(.063,.0015,.003),vec3(.37,.008,.012),fleck)*(.36+.68*light);
     vec3 h=normalize(key10()+view10);
     glaze+=vec3(.26,.217,.182)*pow(max(0.,dot(n,h)),51.)*shade;
     return mix(color,glaze,mask*min(1.,amount*4.8));
   }
   // The face island is laid out in anatomical space. The shell, wet lip
   // rim, lashes, eyelids, corneas and brows have separate material channels.
   vec2 facial(vec3 p){
     float ax=abs(p.x),t=smoothstep(.045,.077,ax);
     float xx=p.x*(4.48+1.36*t);
     float yy=.277-3.99*p.y-.015*exp(-pow(abs(p.y+.064)*61.,2.));
     return clamp(vec2(.5+xx,yy),.019,.981);
   }
   vec3 skinLayer(float tile,vec2 uv){
    return texture2D(epidermis,(uv+vec2(mod(tile,4.),floor(tile*.25)))*vec2(.25,.5)).rgb-.502;
   }
   float sheen(vec3 n,vec3 l,float r){
     vec3 h=normalize(l+vec3(0.,0.,1.));
     float nl=max(0.,dot(n,l)),nv=max(.001,n.z),nh=max(0.,dot(n,h));
     float al=r*r,a2=al*al;
     float d=1.+nh*nh*(a2-1.);
     float dist=a2/(3.14159*d*d);
     float mask=.5/max(.004,mix(2.*nl*nv,nl+nv,al));
     float f=.029+.971*pow(1.-h.z,5.);
     return min(.45,dist*f*mask*nl);
   }
   void main(){
     vec3 n=normalize(N), v=vec3(0.,0.,1.);
     if(n.z<0.)n=-n;
     float occlusion=contact(n);
     bool face=surf>8.5&&surf<9.5;
     bool lip=surf>9.5&&surf<10.5;
     bool skin=(surf>.5&&surf<1.5)||face||lip;
     bool hair=surf>1.5&&surf<2.5;
     bool eye=(surf>2.5&&surf<3.5)||(surf>10.5&&surf<11.5);
     bool leather=surf>3.5&&surf<4.5;
     bool textile=surf>4.5&&surf<5.5;
     bool mail=surf>5.5&&surf<7.5;
     bool fur=surf>7.5&&surf<8.5;
     float metal=mr.x, rough=mr.y;
     float side=tone;
     Frame10 frame=basis10(n);
     vec3 baseN=n;
     vec3 l=key10();
     bool gate=environment>.5&&environment<1.5;
     bool snow=environment>1.5&&environment<2.5;
     bool sand=environment>2.5;
     bool wood=surf>11.5&&surf<12.5;
     bool steel=surf>12.5&&surf<14.5;
     bool engraved=surf>13.5&&surf<14.5;
     bool lacquer=surf>14.5&&surf<15.5;
     float shade=shadow(dot(n,armory>.5||environment>.5?l:vec3(0.,.811,.585)));
     // Bare hands, leather grips, nail plates and all held equipment share
     // the imported fighters' light response and metric microstructure.
     if(!face&&!lip&&!eye&&!hair){
       vec3 dye=vColor;
       float oil=0.,fuzz=0.,subsurface=0.;
       float spot=grain3(vLocal*vec3(52.,67.,45.)+complexion.w);
       float wear=(1.-integrity)*smoothstep(.24,.88,spot);
       if(skin){
         float nail=1.-smoothstep(.42,.54,rough);
         float pore=0.;
         if(materialMaps>.5)n=relief9(frame,vLocal+.12*complexion.w,n,-1.,.087,.44*complexion.z*(1.-nail),pore);
         float knuckle=smoothstep(-.012,.018,vLocal.z)*(1.-nail);
         float pressure=knuckle*(.39+spot*.48)+.44*flush;
         dye*=1.+(spot-.5)*.136+.7*pore+vec3(.083,-.079,-.067)*pressure;
         oil=.24+.23*spot+.28*flush+.17*knuckle;
         rough=mix(.557-.18*oil-.28*pore,.358,nail);
         subsurface=1.-nail*.54;
         metal=0.;
       }else{
         bool decorated=textile&&vColor.r>1.27*vColor.b&&vColor.r>.13;
         float tile=engraved?1.:mail?4.:fur?5.:wood?6.:lacquer?8.:leather?2.:textile?(decorated?7.:3.):0.;
         float period=engraved?.21:mail?.127:fur?.20:wood?.23:leather?.18:textile?(decorated?.22:.105):lacquer?.24:.262;
         float strength=engraved?.94:mail?1.07:fur?.94:wood?.81:leather?.74:textile?.77:lacquer?.61:steel?.65:.32*metal;
         float detail=0.;
         if(haveWork>.5)n=relief9(frame,vLocal,n,tile,period,strength,detail);
         if(steel||metal>.2){
           if(steel){
             metal=max(.72,metal);
             float visible=1.-smoothstep(.0011,.004,frame.pixel);
             float stria=grain3(vLocal*vec3(392.,12.,336.)+complexion.w);
             float score=smoothstep(.67,.91,stria)*visible;
             float temper=smoothstep(.59,.78,spot)*wear;
             rough+=.12*score+.08*temper;
             dye*=vec3(1.,.98,.96)-vec3(.07,.16,.23)*temper-.14*score;
           }
           rough+=.145*(spot-.5)+.216*wear;
           dye*=mix(vec3(.905,.954,1.04),vec3(1.10,1.043,.987),spot)*(1.-.34*wear);
         }
         if(lacquer){metal=.36;rough=.276;}
         if(wood)rough=.53+.19*spot;
         if(mail){metal=.74;rough=.534;}
         if(leather)rough=.49+.17*spot;
         if(textile||fur)rough=.864;
         dye*=clamp(1.+detail*(mail?2.26:engraved?1.9:1.55)+.127*(spot-.5),.21,1.88);
         rough=clamp(rough-.27*detail,.21,.94);
         fuzz=fur?1.18:textile?.89:leather?.26:0.;
       }
       vec3 outLight;
       vec3 outColor=color10(dye,baseN,n,tangentV,rough,metal,subsurface,fuzz,oil,shade,occlusion,outLight);
       float stain=steel?stains.z:metal>.45?max(.72*stains.y,.42*stains.z):stains.y;
       outColor=wounds10(outColor,outLight,n,frame,stain,0.,shade);
       gl_FragColor=vec4(film9(mix(outColor,vec3(1.,.69,.32),spark*.54)),1.);
       return;
     }
     vec3 keyTint=gate?vec3(1.04,1.21,1.51):snow?vec3(1.78,1.38,.98):sand?vec3(1.84,1.42,1.08):vec3(1.39,1.05,.74);
     vec3 fillTint=gate?vec3(.62,.31,.147):snow?vec3(.29,.51,.83):sand?vec3(.56,.36,.21):vec3(.28,.41,.6);
     float fill=max(0.,dot(n,vec3(-.73*sign(l.x),.48,.42)));
     float dif=max(0.,dot(n,l)*.94+.06);
     vec3 light=vec3(.121,.136,.17)+max(0.,n.y)*vec3(.11,.158,.21)+dif*keyTint*(.19+.81*shade)+fill*fillTint;
     if(studio>.5)light=vec3(.19,.2,.235)+dif*(studio>1.5?vec3(1.72,.85,.38):vec3(1.31,1.28,1.24))*(.26+.74*shade)+fill*vec3(.26,.42,.66);
     float grain=grain3(vLocal*vec3(83.,17.,71.));
     vec3 albedo=vColor;
     vec3 color=albedo*light*(1.-.64*metal);

     float edge=pow(1.-clamp(n.z,0.,1.),3.);
     float sunset=max(0.,dot(n,vec3(.8*side,.44,-.39)));
     float gloss=pow(max(0.,dot(n,normalize(l+v))),mix(95.,8.,rough));
     vec3 spec=mix(vec3(.025),albedo*.96+.06,metal);
     if(skin){
       vec3 p=vLocal;
       float close=smoothstep(.9,4.,zoom),front=face?smoothstep(.009,.065,p.z):0.;
       float seed=complexion.w,wear=complexion.z;
       float pigment=grain3(p*vec3(98.,114.,84.)+seed*42.);
       float spot=smoothstep(.74,.92,grain3(p*261.+seed*27.));
       vec2 uv=facial(p);

       vec3 toneVar=vec3(0.),micro=vec3(.5);
       if(materialMaps>.5){
        if(face){
         vec3 primary=skinLayer(complexion.x,uv);
         vec3 second=skinLayer(complexion.y,vec2(1.-uv.x,uv.y));
         toneVar=mix(primary,second,.23+.28*seed)*front;
         micro=textureLod(relief,uv*vec2(.5,1.),clamp(log2(max(1.,frame.pixel*2220.)),0.,4.)).rgb;
        }
       }
       float facialPore=0.;
       if(materialMaps>.5)n=relief9(frame,p+seed*.12,n,-1.,.087,.44*wear,facialPore);
       vec3 T=normalize(tangentV+.0001);
       vec3 axis=T-n*dot(T,n);
       T=axis*inversesqrt(max(.001,dot(axis,axis)));
       vec3 B=cross(n,T);
       vec2 slope=vec2(0.);
       slope+=(micro.rg-.502)*front*(.51+.58*close)*wear;
       float wet=0.,furrow=0.,foldShadow=0.,fatigue=0.,stubble=0.,flecks=0.;
       if(face && zoom>1.05){
         // The glabellar creases follow the two brow muscles as they contract.
         vec2 mm=p.xy*1000.;
         float crease=abs(mm.x)-5.4-.19*mm.y-.56*sin(.52*mm.y+seed*6.);
         float tension=front*close*(.16+.84*flush)*wear;
         furrow=tension*exp(-.39*crease*crease-.009*(mm.y+2.)*(mm.y+2.));
         slope.x-=furrow*sign(mm.x)*crease*.27;
         // A lower eyelid has a bright roll, a shallow tear trough and a
         // subtle cooler hue. Keep these in the original skin coordinates.
         float ax=abs(mm.x),dx=ax-31.,signX=sign(mm.x);
         float offset=(seed-.5)*signX+.47*(pigment-.5);
         float trough=mm.y+36.-.019*dx*dx+.18*dx+offset;
         float bag=front*close*exp(-.0038*dx*dx)*(.4+.53*wear);
         fatigue=bag*exp(-.031*(trough-1.7)*(trough-1.7));
         float fold=bag*exp(-.61*trough*trough);
         slope.y-=.23*trough*fold;
         foldShadow=.25*fold-.068*bag*exp(-.44*(trough-2.)*(trough-2.));
         // Nasolabial fold and the short crease at the mouth corner.
         float naso=ax-17.6+(mm.y+65.)*.44-.94*exp(-.0204*(mm.y+78.)*(mm.y+78.))+offset;
         float line=front*close*exp(-.135*naso*naso-.0037*(mm.y+81.)*(mm.y+81.))*wear;
         slope.x-=signX*naso*line*.101;
         slope.y+=.048*naso*line;
         foldShadow+=.203*line+.28*front*close*exp(-.18*(ax-24.7)*(ax-24.7)-.075*(mm.y+95.)*(mm.y+95.));
         // Isolated sun spots on the top of the cheek and irregular beard
         // shadow below it. Dial out the smallest features at match scale.
         flecks=exp(-.0017*(ax-39.)*(ax-39.)-.004*(mm.y+48.)*(mm.y+48.))*front*close*wear*smoothstep(.75,.93,grain3(p*574.+seed));
         float jawZone=(1.-smoothstep(-7.,7.,mm.y+89.-.53*ax))*smoothstep(20.,43.,ax);
         float jawTint=step(.7,wear)*front*close*jawZone;
         float root=grain3(p*vec3(1230.,880.,1260.)+seed);
         stubble=jawTint*(.1+.5*smoothstep(.67,.92,root));
         slope.x+=jawTint*(root-.5)*.36;
         // Sweat is bound to the skin's rest space, growing slightly as the
         // fighter exerts effort. Only the exposed forehead and cheek light up.
         vec2 grid=(mm+vec2(28.,61.)*seed)*.142;
         vec2 cell=floor(grid);
         vec2 drop=fract(grid)-.5+.62*(vec2(hash(vec3(cell,4.)),hash(vec3(cell,7.)))-.5);
         drop.y*=.86;
         float zone=max(smoothstep(-.004,.012,p.y),smoothstep(.028,.042,abs(p.x))*(1.-smoothstep(.006,.03,abs(p.y+.045))));
         wet=front*close*zone*smoothstep(.84-.24*flush,.99,hash(vec3(cell,11.)))*exp(-dot(drop,drop)*(140.-56.*flush));
         slope+=wet*vec2(drop.x,-drop.y)*14.;
       }
       vec3 detailN=normalize(n+T*slope.x-B*slope.y);
       float pore=facialPore;
       float underEye=1.-smoothstep(.0,.012,abs(p.y+.034)+.31*abs(abs(p.x)-.034));
       float cheeks=front*(1.-smoothstep(.0,.032,length(vec2(abs(p.x)-.043,p.y+.054))));
       float nose=front*(1.-smoothstep(.0,.025,length(vec2(p.x,p.y+.057))));
       float tZone=front*max(nose,(1.-smoothstep(.012,.049,abs(p.x)))*smoothstep(-.089,-.025,p.y));
       float blood=(.43*cheeks+.31*nose+.24*front*underEye)+flush*(.56+.21*cheeks);
       vec3 chroma=vec3(1.+.093*blood,.987-.146*blood,.983-.106*blood);
       albedo=vColor*chroma*(1.-.16*spot*wear+.196*(pigment-.5)+pore*.49-.29*furrow-.13*wet);
       albedo*=clamp(1.+toneVar*3.24,.34,1.68);
       albedo*=max(vec3(.22),vec3(1.-foldShadow)-fatigue*vec3(.19,.25,.119)-stubble*vec3(1.13,.96,.8)-flecks*vec3(.3,.43,.54));
       if(lip)albedo*=.84+.23*grain3(p*vec3(926.,95.,126.));
       // Approximate shallow scattering using distinct RGB diffusion widths,
       // retaining shorter-wavelength surface detail and a neutral oil layer.
       float soft=dot(n,l),hard=dot(detailN,l);
       vec3 wrapWidth=vec3(.39,.255,.212);
       vec3 irr=clamp((mix(vec3(soft),vec3(hard),vec3(.27,.61,.78))+wrapWidth)/(1.+wrapWidth),0.,1.);
       vec3 bounce=vec3(.135,.147,.177)+vec3(.21,.305,.406)*fill+max(n.y,0.)*vec3(.08,.115,.155);
       vec3 lamp=studio>.5?(studio>1.5?vec3(1.64,1.06,.69):vec3(1.3,1.28,1.25)):vec3(1.37,1.19,1.045);
       if(environment>.5){lamp=mix(lamp,keyTint,.86);bounce+=.65*fill*(fillTint-vec3(.24,.36,.53));}
       vec3 sss=mix(vec3(.40,.275,.235),vec3(1.),shade);
       color=albedo*(bounce+irr*lamp*sss+.045*armory);
       float rimScatter=pow(max(.0,1.-abs(soft)),3.)*(1.-shade*.61);
       color+=albedo*vec3(.109,.019,.007)*rimScatter;
       float wetness=clamp(.36*tZone+.14*cheeks+.265*flush+.36*max(0.,pigment-.47)+(lip?.48:0.)+wet*1.64,.0,1.);
       float skinRough=clamp(.52-.224*wetness-.28*pore+.11*(.5-micro.b)*front,.291,.62);
       float lobes=.67*sheen(detailN,l,skinRough)+.33*sheen(n,l,.64);
       color+=lobes*(.29+.71*shade)*lamp*(.98+wetness*1.26);
       vec3 softBox=normalize(vec3(-sign(l.x)*.52,.30,.81));
       color+=sheen(detailN,softBox,skinRough+.032)*vec3(.31,.41,.54)*(.32+.58*wetness);
       color+=wet*(.09+.6*shade)*lamp*max(0.,dot(detailN,l));
       color+=vec3(.112,.034,.017)*edge*max(0.,.51+soft);
       spec=vec3(.004);gloss=0.;rough=.64;
       sunset*=.41;
     }else if(hair){
       vec3 tangent=normalize(tangentV+vec3(.0001));
       vec3 halfV=normalize(l+v);
       float fiberN=dot(tangent,halfV);
       float tilt=dot(n,halfV);
       float primary=exp(-66.*pow(abs(fiberN+.137*tilt),2.));
       float second=exp(-21.*pow(abs(fiberN-.285*tilt),2.));
       float lock=grain3(vLocal*vec3(599.,36.,523.));
       float breakup=.36+.69*lock+.29*grain;
       float diffuse=sqrt(max(.0,1.-pow(abs(dot(tangent,l)),2.)));
       color=albedo*(.55+.73*lock)*(.10+.15*diffuse+light*.71);
       color+=(vec3(.059,.046,.037)*primary+(.21*albedo+vec3(.038,.026,.021))*second)*breakup*(.14+.86*shade)*(.26+.84*dif);
       spec*=.26;sunset*=.64;
     }else if(eye){
       color=vColor*mix(vec3(.54,.55,.61),vec3(1.,.97,.94),clamp(.27+.73*dot(n,l),0.,1.));
       float upperLid=smoothstep(-.027,-.020,vLocal.y);
       color*=.96-.5*upperLid;
       float socket=clamp((abs(abs(vLocal.x)-.031)-.007)*124.,0.,1.);
       color*=1.-socket*vec3(.17,.33,.31);
       if(surf>10.5){
         vec2 p=vec2(abs(vLocal.x)-.031,vLocal.y+.025);
         float angle=atan(p.y,p.x);
         color*=.98+.18*sin(41.*angle)+.12*sin(147.*angle+length(p)*1690.);
         color*=1.-.36*smoothstep(.0047,.0068,length(p));
         color+=vec3(.019,.034,.046)*smoothstep(.002,.005,-p.y)*(.4+.6*shade);
       }
       gloss=pow(max(0.,dot(n,normalize(l+v))),124.);
       if(surf<3.5 && vColor.r>.56)color+=vec3(1.,.94,.86)*1.3;
       spec=vec3(.096,.10,.116);
     }
     color+=spec*gloss*keyTint*(.37+1.27*shade);
     if(!eye)color=wounds10(color,light,n,frame,(face||lip)?stains.x:stains.y,face?1.:0.,shade);
     color*=eye?vec3(.84+.16*occlusion):skin?mix(vec3(.19,.10,.09),vec3(1.),occlusion):vec3(occlusion);
     color+=(gate?vec3(1.,.44,.13):snow?vec3(.64,.78,1.):vec3(1.,.58,.25))*sunset*sunset*(.14+1.37*edge);
     color+=edge*vec3(.13,.22,.37)*(.13+fill)*.65;
     vec3 rim9=normalize(vec3(-sign(l.x)*.77,.6,-.24));
     float kicker=pow(max(0.,dot(n,rim9)),2.6);
     vec3 fire9=gate?vec3(1.,.368,.104):snow?vec3(.46,.714,1.):vec3(1.,.608,.253);
     if(armory>.5)fire9=studio>1.5?vec3(.43,.62,.98):vec3(.51,.74,1.);
     color+=fire9*kicker*(.032+.49*sqrt(albedo)+.24*metal+.14*edge);
     color*=mix(skin?.90:.74,1.,shade);
     color=mix(color,vec3(1.,.69,.32),spark*.54);
     gl_FragColor=vec4(film9(color),1.);
   }`
 })
 return {T,group,mesh,ball,box,cyl,rod,ring,form,strip,mat,batch,shader,geos,setPalette,dress}
}

function warriorTheme(i){
 const [skin,hair,cloth,trim,metal,leather]=[
 ['b77348','321b13','981b19','f3ddbb','bf803d','613222'],['c9875c','130f10','192337','981a1c','434459','4a221c'],
 ['a66e4b','271812','43565d','718184','435057','222d35'],['d79869','8d4423','233448','c48a40','818794','503326'],
 ['bd8057','201512','74272a','2d6c68','9b7050','61412a'],['cd8c5f','573327','ded5b6','b01c22','95969c','673727'],
 ['bf8055','34231a','961a13','ead9b3','a49a86','59311f'],['6e3723','171116','8c5332','e8d9ae','836643','472619'],
 ['ac6135','261a12','d7811d','2a3558','93633a','633422'],['ad6946','211317','4b2252','288888','bd8d43','462637'],
 ['a66339','21150f','d09037','148579','b07435','582918'],['9f5937','1a1313','453129','9e3225','a97543','522b20'],
 ['ab6a45','1a1414','0e5258','e2cc9d','867c60','492a21'],['dba37b','73432a','1f463d','8b3327','737575','59301e'],
 ['d48d5e','1a1312','ae241d','21212a','51464c','552221'],['bf7c54','302018','92242b','ecd4a4','795544','612821'],
 ['cf8c62','4c2b1d','1e467a','f5e4bc','959894','59341f'],['713c24','1d1212','e8d4ad','168384','996b31','52301e'],
 ['e2a580','1d161a','282442','d6667a','615066','3a2231'],['6a3222','221718','212943','ca3822','996139','522a1d']
 ][i].map(x=>'#'+x)
 return {skin,hair,cloth,trim,metal,leather,gold:'#dfa849',steel:'#bfc8ce',dark:'#17151b'}
}
