let arenaIndex=1,goreLevel=2,showStats=false
const venues=['Valley of Ash','Jade Gate','Raven Fjord','Red Amphitheatre']
const venueLights=[[0,.811,.585],[-.48,.81,.44],[.74,.69,.35],[-.74,.84,.38]]
const venuePhoto=()=>arenaIndex?document.getElementById('view'+arenaIndex):art[20]
function roomKey(k){
 if(k==='h'){goreLevel=(goreLevel+2)%3;if(typeof saveOptions10==='function')saveOptions10()}
 if(k==='j'&&(mode==='select'||practice||pause))arenaIndex=(arenaIndex+1)%4
 if(k==='x'&&mode==='select'&&!modelView)showStats=!showStats
}
// Stage scenery is a perspective projection of the location onto a far
// backdrop and a horizontal walkable surface at different depths. Near
// objects and their reflections have independent parallax and lighting.
const arenaTextures=['bronze','rough','bump']
const imageOf=n=>document.getElementById(n)
const arenaImages=()=>[...arenaTextures,'view1','view2','view3'].map(imageOf)
function landscape8(f){
 const T=f.H.T,scene=new T.Scene(),V=T.Vector3
 scene.name='landscape8'
 const camera=new T.PerspectiveCamera(43,16/9,.15,80)
 const foc=360/Math.tan(43*Math.PI/360)
 const v=1.135,near=v*foc/360,far=17.8
 const photo=i=>{
   const tex=new T.Texture(i)
   tex.flipY=false
   if(i.complete&&i.naturalWidth!==0)tex.needsUpdate=true
   else i.addEventListener?.('load',()=>{tex.needsUpdate=true},{once:true})
   tex.minFilter=T.LinearMipmapLinearFilter
   tex.magFilter=T.LinearFilter
   return tex
 }
 const atlas=[art[20],...['view1','view2','view3'].map(imageOf)].map(photo)
 const u={grain9:{value:windField9(T)},low9:{value:false},plate:{value:atlas[1]},seconds:{value:0},place:{value:1},focal:{value:foc},planeY:{value:v}}
 const vs=`
 varying vec3 world;
 void main(){
   world=position;
   gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);
 }`
 const fs=`
 varying vec3 world;
 uniform sampler2D plate,grain9;
 uniform float place,seconds,focal,planeY;
 uniform bool low9;
 void main(){
   vec2 xy=world.xy*focal/(-world.z);
   vec2 uv=vec2(.5+xy.x/1348.,.5-xy.y/724.);
   bool court=place<1.5&&place>.5,north=place>1.5&&place<2.5;
   bool stone=place<.5,sand=place>2.5;
   float time=seconds;
   float edge=abs(uv.x-.5);
   float seam=court?.72:north?.718:.748;
   float ground=smoothstep(seam-.003,seam+.009,uv.y);
   vec2 slow=texture2D(grain9,vec2(uv.x*.49-.022*time,uv.y*.87+.007*time)).rg;
   vec2 air=texture2D(grain9,vec2(.68*uv.x-.035*time,uv.y*1.61+.019*time)+.094*slow).rg;
   vec3 detail=texture2D(grain9,world.xz*.73).rgb;
   if(north){
    float water=smoothstep(.578,.59,uv.y)*(1.-smoothstep(.701,.72,uv.y))*smoothstep(.25,.268,uv.x);
    uv.y+=water*(.0011*sin(uv.y*748.+time*2.5+uv.x*36.)+.00093*sin(uv.y*329.+uv.x*7.-time*1.77)+.0019*(air.g-.5));
   }
   if(court){
    uv.x+=ground*.00047*sin(time*2.3+uv.y*357.+sin(uv.x*36.));
    uv.y+=ground*.00145*(detail.g-.5)*sin(time*4.+uv.x*431.);
   }
   vec3 raw=texture2D(plate,uv).rgb;
   float center=1.-smoothstep(.09,.407,edge);
   float body=smoothstep(.146,.33,uv.y)*(1.-smoothstep(.62,.752,uv.y));
   float isolate=center*body;
   // Let detail fall off behind the fighters, keeping the paving crisp.
   if(isolate>.015&&!low9){
    vec2 step9=vec2(.0008,.00143)*isolate;
    vec3 blur=(texture2D(plate,uv+step9).rgb+texture2D(plate,uv-step9).rgb
              +texture2D(plate,uv+vec2(step9.x,-step9.y)).rgb+texture2D(plate,uv+vec2(-step9.x,step9.y)).rgb)*.25;
    raw=mix(raw,blur,.72*isolate);
   }
   float lum=dot(raw,vec3(.25,.61,.14));
   vec3 color=mix(vec3(lum),raw,1.06)*.936;
   color*=1.-.275*isolate;
   color+=vec3(.029,.046,.071)*body*(.86-lum*.64);
   float band=exp(-53.*(uv.y-.657)*(uv.y-.657));
   float mist=smoothstep(.19,.71,.62*air.r+.38*slow.r)*band*(1.-ground);
   if(court){
     float lamps=pow(smoothstep(.53,.94,raw.r),2.)*(1.-raw.b)*(.75+.18*sin(time*4.7+uv.x*20.)+.21*(slow.y-.5));
     color+=vec3(.38,.118,.021)*lamps;
     color+=vec3(.008,.022,.035)*ground;
     color=mix(color,vec3(.31,.50,.64),.125*mist);
     float bloom=exp(-217.*abs(uv.y-.46))*exp(-12.*abs(edge-.29));
     color+=vec3(.32,.16,.03)*bloom;
     vec3 wet=vec3(.12,.20,.29)+vec3(.72,.21,.023)*smoothstep(.18,.49,raw.r-raw.b*.42);
     color+=wet*ground*max(0.,(detail.z-.64)*.42)*(.65+slow.x);
   }else if(north){
     color=mix(color,vec3(.55,.70,.81),.084*body+.165*mist);
     float sunbeam=uv.x+.48*uv.y;
     float glint=exp(-5.3*abs(sunbeam-.79))*(.84+.16*sin(sunbeam*91.8+slow.r*2.4));
     color+=vec3(.19,.118,.064)*glint*(1.-ground*.63)*(.5+.72*air.r);
     color+=vec3(.45,.58,.66)*smoothstep(.947,1.,detail.z)*ground*lum*lum;
   }else if(sand){
     color*=mix(vec3(.87,.849,.84),vec3(1.08,1.01,.91),ground);
     float ray=uv.x-.54*uv.y;
     float beam=exp(-6.7*abs(ray+.062))*(.65+.35*slow.r);
     color+=vec3(.29,.196,.084)*beam*(1.-.58*ground);
     color=mix(color,vec3(.85,.62,.39),mist*.24);
     color*=1.+.159*(detail.g-.51)*ground;
   }else{
     float sunGlow=exp(-8.7*distance(vec2(1.63*uv.x,uv.y),vec2(.815,.347)));
     color+=vec3(.334,.165,.032)*sunGlow;
     color=mix(color,vec3(.92,.59,.36),mist*.194);
     color*=1.-.055*ground;
   }
   if(ground>0.){
     vec2 base=court?vec2(3.17,5.74):north?vec2(3.27,5.45):sand?vec2(3.32,5.46):vec2(3.46,5.7);
     vec2 delta=vec2(abs(world.x),-world.z)-base;
     float rad=court?.529:north?.143:sand?.21:.246;
     float contact=1.-smoothstep(rad*.24,rad*1.36,length(delta));
     vec2 direction=sand?vec2(.64*sign(world.x),.64):north?vec2(-.44*sign(world.x),-.17):vec2(.42*sign(world.x),.29);
     float projection=clamp(dot(delta,direction)/dot(direction,direction),0.,1.);
     float shadow9=1.-smoothstep(.1*rad,rad*1.73,length(delta-direction*projection));
     color*=1.-ground*max(.83*contact,.54*shadow9*(1.-.54*projection));
     if(court){
      float height=clamp(-delta.y*.74,0.,1.);
      float smear=length(vec2(delta.x+.75*height+.43*(detail.g-.5),delta.y*.44));
      color*=1.-.51*ground*(1.-smoothstep(.07,.74,smear));
     }
   }
   color*=1.-.24*smoothstep(.37,.65,distance(uv,vec2(.5,.51)));
   gl_FragColor=vec4(color,1.);
 }
`
 const paint=new T.ShaderMaterial({side:T.DoubleSide,uniforms:u,vertexShader:vs,fragmentShader:fs})
 const x=19,wall=new T.BufferGeometry()
 wall.setAttribute('position',new T.Float32BufferAttribute([-x,10,-far,x,10,-far,-x,-v,-far,x,-v,-far,-x,-v,-near+.25,x,-v,-near+.25],3))
 wall.setIndex([0,2,1,1,2,3,2,4,3,3,4,5])
 scene.add(new T.Mesh(wall,paint))
 const group=new T.Group()
 scene.add(group)
 if(typeof atob==='function'){
  const str=atob('LION_PACKED_BYTES'),data=new Uint8Array(str.length)
  for(let i=0;i<data.length;i++)data[i]=str.charCodeAt(i)
  const g=new T.BufferGeometry(),n=12848
  for(const [key,offset,count] of [['position',0,3],['normal',3,3],['uv',6,2]])g.setAttribute(key,new T.BufferAttribute(new Float32Array(data.buffer,4*n*offset,n*count),count))
  g.setIndex(new T.BufferAttribute(new Uint16Array(data.buffer,32*n),1))
  g.setAttribute('visibility8',new T.BufferAttribute(Uint8Array.from(atob('LION_VIS_BYTES'),v=>v.charCodeAt(0)),1,true))
  const [base,rough,bump]=arenaTextures.map(x=>photo(imageOf(x)))
  const statue=new T.ShaderMaterial({side:T.DoubleSide,uniforms:{bronze8:{value:base},rm8:{value:rough},bump8:{value:bump},seconds:u.seconds},
   vertexShader:`
   attribute float visibility8;
   varying float openness;
   varying vec3 p,n;
   varying vec2 st;
   void main(){vec4 pt=modelViewMatrix*vec4(position,1.); p=pt.xyz; n=normalMatrix*normal; st=uv; openness=visibility8; gl_Position=projectionMatrix*pt;}`,
   fragmentShader:`
   varying vec3 p,n;varying vec2 st;
   varying float openness;
   uniform sampler2D bronze8,rm8,bump8;
   uniform float seconds;
   void main(){
     if(p.y<-.69)discard;
     vec3 N=normalize(n),eye=normalize(-p);
     vec3 bu=texture2D(bump8,st).rgb*2.-1.;
     vec3 dp1=dFdx(p),dp2=dFdy(p);
     vec2 t1=dFdx(st),t2=dFdy(st);
     vec3 A=cross(dp2,N),B=cross(N,dp1);
     vec3 T=A*t1.x+B*t2.x,D=A*t1.y+B*t2.y;
     float H=inversesqrt(max(1.e-12,max(dot(T,T),dot(D,D))));
     N=normalize(N*max(.48,bu.z)+(T*bu.x+D*bu.y)*(1.75*H));
     vec3 pigment=pow(texture2D(bronze8,st).rgb,vec3(2.2));
     float aged=smoothstep(.35,.96,1.-openness);
     pigment*=mix(vec3(1.14,.98,.84),vec3(.46,1.05,1.12),aged);
     vec2 rm=texture2D(rm8,st).gb;
     vec3 lamp=normalize(vec3(-sign(p.x)*.87,.44,.05));
     vec3 sun=normalize(vec3(-.42,.74,.52));
     vec3 R=reflect(-eye,N);
     float crest=smoothstep(.01,.46,R.y);
     vec3 env=mix(vec3(.11,.075,.06),vec3(.29,.47,.68),crest);
     float fres=pow(max(0.,1.-abs(dot(N,eye))),4.);
     vec3 spec=mix(vec3(.045),1.14*pigment,rm.y);
     vec3 light=pigment*(.33+.25*N.y+vec3(.83,.96,1.33)*max(dot(N,sun),0.));
     float windows=exp(-27.*abs(R.y-.05))*(.7+.3*sin(23.*atan(R.x,R.z)));
     env+=vec3(3.4,1.23,.37)*windows;
     light+=spec*env*(1.84-rm.x)+vec3(.18,.26,.41)*fres;
     light+=vec3(1.,.448,.115)*(.93+.06*sin(seconds*3.))*(2.37*pigment*max(0.,dot(lamp,N))+4.4*spec*pow(max(dot(R,lamp),0.),mix(65.,11.,rm.x)));
     light+=vec3(.54,.75,.94)*pow(max(0.,dot(R,sun)),41.)*.5;
     light*=.045+.955*openness;
     gl_FragColor=vec4(pow(max(vec3(0.),1.38*light/(1.+light)),vec3(.455)),1.);
   }`})
  for(const side of [-1,1]){
   const lion=new T.Mesh(g,statue)
   lion.position.set(side*3.17,-v,-5.74);lion.rotation.y=-side*.83;lion.scale.setScalar(1.48)
   group.add(lion)
  }
 }
 const furnish=stageDressing9(T,scene,u,v),flame=braziers9(T,scene,u)
 return {scene,camera,group,u,atlas,furnish,flame}
}
function arena(){
 const pan=clamp((centerX-640)/500,-1,1),sec=(t+subframe)/60
 let drawn=false
 if(show3){
  const f=getStage3()
  if(f&&!f.noLand)try{
   const {canvas,renderer}=f,width=Math.min(stage.width,quality3)
   if(canvas.width!==width)renderer.setSize(width,width*9/16,false)
   const {scene,camera,group,u,atlas}=f.land||(f.land=landscape8(f))
   camera.position.x=.206*pan
   camera.updateMatrixWorld()
   u.plate.value=atlas[arenaIndex];u.place.value=arenaIndex;u.seconds.value=sec;u.low9.value=width<=1280
   group.visible=arenaIndex===1&&arenaTextures.every(k=>{const i=imageOf(k);return i&&i.complete!==false&&i.naturalWidth!==0})
   f.land.furnish(arenaIndex)
   f.land.flame.visible=arenaIndex===0
   renderer.render(scene,camera)
   c.drawImage(canvas,-12,-6,1304,733)
   drawn=true
  }catch(e){f.noLand=true;console.warn('Using still scenery',e)}
 }
 if(!drawn)c.drawImage(venuePhoto(),-16-12*pan,-6,1312,738)
 weather9(sec,pan,drawn)
}
// Copy the actual current skin/cloth silhouettes, independent of gameplay.
// A near-flat projection gives directional shadows, a rippled mirror adds
// wet reflections on slate and icy timber.
let shadeLayer8=null
function groundMirror(canvas){
 const k=arenaIndex,wet=k===1||k===2
 c.save()
 const ground=584
 if(wet){
  c.save();c.translate(0,ground);c.scale(1,-.44)
  for(let i=0;i<14;i++){
   const y=i*4.5,wave=sin(i*2.54+t*.05)+.64*sin(i*6.46+t*.13)
   c.globalAlpha=(k===1?.52:.27)*(1-i/14)*(.92+.067*wave)
   c.drawImage(canvas,0,(ground-y-4.5)*canvas.height/720,canvas.width,4.65*canvas.height/720,(.19+.13*i)*wave,-y-4.5,1280,4.75)
  }
  c.restore()
 }
 if(!shadeLayer8){shadeLayer8=document.createElement('canvas');shadeLayer8.width=640;shadeLayer8.height=360}
 const a=shadeLayer8.getContext('2d')
 a.clearRect(0,0,640,360);a.drawImage(canvas,0,0,640,360)
 const tone=gradient9(a,k)
 a.globalCompositeOperation='source-in';a.fillStyle=tone;a.fillRect(0,0,640,360);a.globalCompositeOperation='source-over'
 c.globalAlpha=k===3?.56:wet?.43:.51
 c.translate(0,ground)
 const skew=[-.08,-.316,.465,-.579][k]
 c.transform?.(1,0,skew,k===3?.144:.118,0,0)
 c.drawImage(shadeLayer8,0,-ground,1280,720)
 c.globalAlpha=.09
 c.drawImage(shadeLayer8,-2,-ground-4,1284,724)
 c.drawImage(shadeLayer8,2,-ground+6,1276,714)
 c.restore()
 if(k===1&&c.ellipse){
  c.save()
  for(const f of players){
   if(f.y<0||(!f.move&&!f.dash&&!f.landing))continue
   const x=sx(f.shown??f.x),dir=f.move||f.dir
   const q=f.landing?1-f.landing/5:((f.stepClock||0)/styles[f.id].stride*2)%1
   const at=x-dir*(39+q*26),y=583+f.dir*4
   c.strokeStyle='#c7ebff';c.lineWidth=.9;c.globalAlpha=(f.landing?.64:.45)*(1-q)
   c.beginPath();c.ellipse(at,y,9+q*42,1.8+4*q,0,0,Math.PI*2);c.stroke()
   for(let i=0;i<9;i++){
    const xx=at+sin(i*14.2)*(.3+q)*35,yy=y-q*(1-q)*(14+46*Math.abs(sin(7*i)))
    line(xx,yy,xx-1.4*dir,yy+2.2,'#d1efff',1.35)
   }
  }
  c.restore()
 }
}
const shadowInks9=[]
function gradient9(context,index){
 if(shadowInks9[index])return shadowInks9[index]
 const g=context.createLinearGradient(0,81,0,292)
 g.addColorStop(0,'#0c0e183c');g.addColorStop(.5,'#0b0d18a5')
 g.addColorStop(1,['#180d0a','#040b13','#0a131c','#22120e'][index])
 return shadowInks9[index]=g
}

// A seamless, deterministic vector noise field. Four octaves are baked
// once; their interpolated channels are reused by the floor, mist and fire.
function windField9(T){
 const N=256,bytes=new Uint8Array(4*N*N)
 let state=324129
 const rand=()=>((state=(Math.imul(state,1664525)+1013904223)>>>0)/4294967296)
 const random=Float32Array.from({length:N*N},rand)
 function sample(i,j,n){
  const x=i*n/N,y=j*n/N,X=Math.floor(x),Y=Math.floor(y)
  let a=x-X,b=y-Y;a*=a*(3.-2.*a);b*=b*(3.-2.*b)
  const u=Y*n,r=((Y+1)%n)*n,v=(X+1)%n
  return (1-b)*((1-a)*random[u+X]+a*random[u+v])+b*((1-a)*random[r+X]+a*random[r+v])
 }
 for(let j=0;j<N;j++)for(let i=0;i<N;i++){
  const at=4*(i+j*N)
  bytes[at]=255*(.53*sample(i,j,8)+.29*sample(i,j,16)+.125*sample(i,j,32)+.055*sample(i,j,64))
  bytes[at+1]=255*(.42*sample(j,i,24)+.28*sample(j,i,48)+.14*sample(j,i,96)+.16*rand())
  bytes[at+2]=rand()*255
  bytes[at+3]=255
 }
 const tex=new T.DataTexture(bytes,N,N,T.RGBAFormat)
 tex.wrapS=tex.wrapT=T.RepeatWrapping
 tex.magFilter=T.LinearFilter;tex.minFilter=T.LinearMipmapLinearFilter
 tex.generateMipmaps=true;tex.needsUpdate=true
 return tex
}
function braziers9(T,scene,u){
 const geom=new T.PlaneGeometry(1.04,1.1),vertices=[],uv=[],triangles=[]
 for(const side of [-1,1]){
  for(let j=0;j<4;j++){
   const src=geom.attributes.position,st=geom.attributes.uv
   vertices.push(src.getX(j)+side*3.46,src.getY(j)+.025,-5.668)
   uv.push(st.getX(j),st.getY(j))
  }
  for(const k of geom.index.array)triangles.push(k+(side>0?4:0))
 }
 geom.dispose()
 const fire=new T.BufferGeometry()
 fire.setAttribute('position',new T.Float32BufferAttribute(vertices,3));fire.setAttribute('uv',new T.Float32BufferAttribute(uv,2));fire.setIndex(triangles)
 const mat=new T.ShaderMaterial({
   uniforms:u,transparent:true,depthWrite:false,blending:T.AdditiveBlending,side:T.DoubleSide,
   vertexShader:`
   varying vec2 st; varying float offset9;
   void main(){st=uv;offset9=sign(position.x);gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}`,
   fragmentShader:`
   uniform sampler2D grain9; uniform float seconds;
   varying vec2 st; varying float offset9;
   void main(){
    float sec=seconds+2.45*offset9;
    vec2 p=(st-vec2(.5,.15))*vec2(1.2,.89);
    float drift=texture2D(grain9,vec2(p.x*.41,p.y*.41-sec*.37)).r-.5;
    vec2 noise=texture2D(grain9,p*vec2(.93,.56)+vec2(.31*drift,-.97*sec)).rg;
    float curl=p.x+drift*(.067+.35*p.y)+.075*(noise.g-.5);
    float body=(.52+noise.r*.77)-length(vec2(curl*3.7,p.y*1.88))-.23*noise.g;
    float shell=smoothstep(.0,.16,body)*smoothstep(-.04,.067,p.y);
    float core=smoothstep(.21,.57,body)*smoothstep(-.045,.081,p.y);
    float fireglow=exp(-16.*dot(p-vec2(0.,.1),p-vec2(0.,.1)));
    vec3 flame=(vec3(1.0,.235,.021)*shell+vec3(.9,.79,.29)*core)*(.56+.55*noise.g);
    flame+=vec3(.35,.124,.021)*fireglow*(.8+.45*drift);
    gl_FragColor=vec4(flame,smoothstep(.0,.104,st.y)*(1.-smoothstep(.79,1.,st.y)));
   }`
 })
 mat.forceSinglePass=true
 const mesh=new T.Mesh(fire,mat)
 mesh.frustumCulled=false;mesh.name='Firelight';scene.add(mesh)
 return mesh
}

// One indexed draw per arena. The pieces are built together in world metres.
// Wood, ironwork, carved stone, gold leaf and wool use the same sky light.
function stageDressing9(T,scene,u,level){
 const V=T.Vector3,TAU=2*Math.PI,live=[]
 const shell=new T.ShaderMaterial({
  uniforms:u,side:T.DoubleSide,
  vertexShader:`
  attribute vec4 finish9;
  varying vec4 tint9;
  varying vec3 pos9,nor9;
  uniform float seconds,place;
  void main(){
   vec3 p=position;
   nor9=normal; tint9=finish9;
   if(finish9.w<0.){
    float q=-finish9.w,phase=p.x*10.+p.y*7.+seconds*2.75;
    p.z+=q*(.041*sin(phase)+.017*sin(phase*1.7+seconds));
    p.y+=q*.008*cos(phase*2.);
    nor9=normalize(normal+vec3(-.33*q*cos(phase),-.14*q*cos(phase),0.));
   }
   pos9=p;
   gl_Position=projectionMatrix*viewMatrix*vec4(p,1.);
  }`,
  fragmentShader:`
  varying vec4 tint9;
  varying vec3 pos9,nor9;
  uniform float seconds,place;
  uniform sampler2D grain9;
  void main(){
   vec3 p=pos9;
   vec3 N=normalize(nor9),E=normalize(cameraPosition-p);
   if(dot(N,E)<0.)N=-N;
   bool ice=place>1.5&&place<2.5,desert=place>2.5;
   vec3 L=ice?normalize(vec3(.8,.72,-.6)):normalize(vec3(-.77,.82,.33));
   float m=clamp(tint9.w,0.,1.);
   vec2 st=(p.xy+vec2(.49,-.61)*p.z);
   vec3 grain=texture2D(grain9,st*.76).rgb;
   float scar=texture2D(grain9,st*2.4).g;
   float fiber=texture2D(grain9,st*vec2(2.8,.164)).r;
   float grainAmp=tint9.w<0.?.16:.35;
   vec3 pigment=tint9.rgb*(.98+grainAmp*(grain.g-.5)+.35*(scar-.5));
   if(tint9.w<0.&&p.y>-.13){
    vec2 cloth=vec2(abs(abs(p.x)-3.32),p.y-.29);
    float radius=length(cloth);
    float angle=atan(cloth.y,max(cloth.x,.00001));
    float ring=1.-smoothstep(.003,.008,abs(radius-.145));
    float fold=fract((angle+1.5)*4.14)-.5;
    float leaf=length(vec2((radius-.118-.019*fold)*58.,fold*2.06));
    float wreath=(1.-smoothstep(.69,1.,leaf))*smoothstep(.006,.028,cloth.x);
    float kite=abs(cloth.y)+cloth.x;
    float medallion=1.-smoothstep(.006,.011,abs(kite-.064));
    float frame=smoothstep(.198,.204,cloth.x)+smoothstep(.58,.589,p.y)+1.-smoothstep(-.093,-.083,p.y-.078*pow(cloth.x/.228,2.));
    float design=clamp(wreath+medallion+frame+ring,0.,1.);
    pigment=mix(pigment,vec3(.78,.492,.183)*(.83+.24*scar),design);
    m=.48*design;
   }
   if(tint9.w==0.)pigment*=.75+.54*fiber;
   if(m>.22)N=normalize(N+.085*(grain-.5)+.053*(scar-.5));
   float snow=ice?smoothstep(.48,.72,N.y+.35*grain.b-.18):0.;
   pigment=mix(pigment,vec3(.69,.83,.94)*(.77+.38*grain.g),snow);
   m*=1.-snow;
   float sun=max(0.,dot(L,N)),edge=pow(1.-clamp(dot(E,N),0.,1.),4.);
   float dirty=1.-smoothstep(-1.142,-1.013,p.y);
   vec3 base=desert?vec3(.78,.71,.64):ice?vec3(.64,.74,.88):vec3(.55,.61,.68);
   vec3 light=pigment*(base*(.78+.26*N.y)+vec3(.96,.71,.51)*sun*(desert?.96:.64));
   vec3 R=reflect(-E,N);
   vec3 spec=mix(vec3(.06),tint9.rgb,m);
   light+=spec*pow(max(0.,dot(R,L)),23.)*(.32+m);
   light+=spec*(.065+.78*m)*(.32+.68*smoothstep(-.12,.46,R.y))*vec3(.44,.68,.91);
   light+=edge*(.09+.15*m)*vec3(.73,.84,1.);
   if(place<1.5){
    vec3 source=place<.5?vec3(3.46,.84-1.135,-5.70):vec3(2.52,-.12,-5.36);
    vec3 toLamp=source-vec3(abs(p.x),p.yz);
    vec3 lamp=normalize(toLamp)*vec3(sign(p.x),1.,1.);
    float flicker=.86+.09*sin(10.*seconds+sign(p.x))+.05*sin(23.*seconds);
    light+=vec3(1.,.45,.135)*flicker*(pigment*(.53+max(dot(N,lamp),0.))+.66*spec*pow(max(dot(R,lamp),0.),15.))/(.57+6.7*dot(toLamp,toLamp));
    if(tint9.w>1.5)light=vec3(1.,.39,.05)*(.68+grain.g*.53)*flicker;
   }
   gl_FragColor=vec4(min(light,vec3(1.))*(1.-.5*dirty),1.);
  }`
 })
 function scenery(kind){
  const vertices=[],normals=[],colors=[],indices=[]
  const gold=[.65,.41,.166,.74],copper=[.41,.236,.111,.7],iron=[.132,.132,.14,.46],
   granite=[.285,.323,.353,.16],dark=[.098,.107,.124,.33],wood=[.31,.172,.079,0],
   hemp=[.49,.355,.222,.03],ember=[1,.28,.044,2],cloth=[.49,.059,.035,-.01]
  function add(geometry,col,origin,angles){
   if(angles)geometry.applyMatrix4(new T.Matrix4().makeRotationFromQuaternion(angles))
   if(origin)geometry.translate(...origin)
   const {position,normal}=geometry.attributes,offset=vertices.length/3
   for(let i=0;i<position.count;i++){
    vertices.push(position.getX(i),position.getY(i),position.getZ(i))
    normals.push(normal.getX(i),normal.getY(i),normal.getZ(i))
    const tint=typeof col==='function'?col(position.getX(i),position.getY(i),position.getZ(i)):col
    colors.push(...tint)
   }
   for(const k of geometry.index.array)indices.push(offset+k)
   geometry.dispose()
  }
  function staff(a,b,r,col,end=r,sides=11){
   const A=new V(...a),B=new V(...b),dir=B.clone().sub(A)
   const spin=new T.Quaternion().setFromUnitVectors(new V(0,1,0),dir.clone().normalize())
   add(new T.CylinderGeometry(end,r,dir.length(),sides),col,A.lerp(B,.5).toArray(),spin)
  }
  function tube(pts,r,col,count=18,k=6){
   add(new T.TubeGeometry(new T.CatmullRomCurve3(pts.map(p=>new V(...p))),count,r,k),col)
  }
  for(const side of [-1,1]){
   const x=side*[3.46,3.17,3.27,3.32][kind],z=-[5.70,5.74,5.45,5.46][kind]
   const p=(a,b,c=0)=>[x+a,b-level,z+c]
   function post(y,h,b,top,col,k=24,rot=0){
    add(new T.CylinderGeometry(top,b,h,k,1,false,rot),col,p(0,y+.5*h))
   }
   if(kind===0){
    // Chased bronze bowl and dark, fluted pedestal.
    post(0,.067,.232,.232,iron,8);post(.067,.026,.23,.202,gold,8)
    post(.093,.421,.186,.153,dark,16);post(.51,.035,.188,.19,copper,16)
    post(.545,.042,.177,.131,iron);post(.587,.072,.12,.207,copper)
    post(.659,.096,.207,.295,iron);post(.751,.036,.297,.299,gold)
    post(.786,.012,.274,.238,ember)
    for(let j=0;j<16;j++){
     const a=(j+.5)*TAU/16,pt=(rad,h)=>p(rad*Math.sin(a),h,rad*Math.cos(a))
     staff(pt(.181,.096),pt(.149,.506),.012,copper,.009,6)
     staff(pt(.208,.663),pt(.29,.751),.009,gold,.007,6)
     staff(pt(.163,.788),pt(.091,.81+.015*Math.sin(j*32)),.028,dark,.014,7)
    }
   }else if(kind===1){
    // The casting's open middle is filled with an eight-sided stone die.
    // The top edge sits under the paws, just below the original rim.
    const a=-side*.83
    post(.004,.045,.599,.586,granite,8,a)
    post(.049,.025,.586,.54,dark,8,a)
    post(.074,.016,.539,.525,gold,8,a)
    post(.090,.032,.523,.478,granite,8,a)
    post(.121,.259,.474,.474,granite,8,a)
    post(.378,.028,.484,.497,dark,8,a)
    post(.404,.019,.50,.506,copper,8,a)
    post(.421,.041,.522,.52,granite,8,a)
    for(let j=0;j<8;j++){
     const q=a+(j+.5)*TAU/8
     const pt=(s,h,r=.44)=>p(Math.sin(q)*r+Math.cos(q)*s,h,Math.cos(q)*r-Math.sin(q)*s)
     const profile=[[-.144,.143],[.144,.143],[.144,.352],[-.144,.352],[-.144,.143]]
     for(let n=1;n<profile.length;n++)staff(pt(...profile[n-1]),pt(...profile[n]),.005,copper,.005,5)
     const disk=(d,r,c)=>staff(pt(0,.25,.44+d),pt(0,.25,.453+d),r,c,r*.96,16)
     disk(0,.084,dark);disk(.012,.076,gold);disk(.023,.058,iron);disk(.034,.026,copper)
     for(let i=0;i<8;i++){
      const b=TAU*i/8
      staff(pt(Math.cos(b)*.027,.25+.027*Math.sin(b),.478),pt(Math.cos(b+.4)*.054,.25+.054*Math.sin(b+.4),.479),.006,gold,.004,4)
     }
    }
   }else if(kind===2){
    // Wet piles, iron collars and coils of three-strand mooring rope.
    const h=side<0?.47:.65
    post(.001,h,.128,.113,wood,15)
    for(const y of [.043,h-.108,h-.061])post(y,.028,.129,.128,iron,16)
    post(h,.018,.116,.108,granite,15)
    for(let i=0;i<7;i++){
     const a=TAU*i/7,at=(rad,y)=>p(rad*Math.sin(a),y,rad*Math.cos(a))
     staff(at(.119,h-.094),at(.137,h-.094),.009,dark,.009,6)
    }
    const turn=(n,d)=>Array.from({length:95},(_,j)=>{
      const a=j/94*TAU*4,b=n*TAU/3+4*a*(d||1),r=.132+.008*Math.cos(b)
      return p(r*Math.sin(a),h-.145-j*.00176+.008*Math.sin(b),r*Math.cos(a))
    })
    for(let n=0;n<3;n++)tube(turn(n,1),.012,hemp,144,5)
    for(let n=0;n<3;n++){
     const hem=Array.from({length:58},(_,j)=>{
      const a=j/57,b=a*TAU*23+TAU*n/3,end=side<0?.68:.48
      return p(side*a*2.1,h-.164+(end-h)*a-.243*Math.sin(Math.PI*a)+.009*Math.sin(b),.112+.009*Math.cos(b)+a*.52)
     })
     tube(hem,.013,hemp,115,5)
    }
    const ring=new T.TorusGeometry(.077,.014,7,24)
    ring.rotateY(-side*.6);add(ring,iron,p(-side*.081,.151,.133))
   }else{
    // A standing vexillum. The gold seam and medallion share the cloth wave.
    post(.001,.038,.189,.172,iron,8);post(.039,.051,.153,.119,copper,8)
    post(.09,.097,.097,.064,gold,8);post(.177,1.846,.032,.026,wood,12)
    for(const y of [.15,.23,.5,.541,.63,1.777,1.886,1.969])post(y,.032,.04,.041,y===.5?iron:gold,12)
    staff(p(-.304,1.79),p(.304,1.79),.023,copper)
    for(const dir of [-1,1]){
     staff(p(.276*dir,1.79),p(.333*dir,1.79),.041,gold,.012)
     tube([p(0,1.85),p(.098*dir,1.83),p(.231*dir,1.79)],.006,gold)
    }
    post(1.988,.054,.016,.086,gold,4);post(2.042,.155,.086,0,gold,4)
    const flag=new T.PlaneGeometry(.456,.769,36,56),pos=flag.attributes.position
    for(let i=0;i<pos.count;i++){
     const xx=pos.getX(i),yy=pos.getY(i),hang=(.385-yy)/.77
     pos.setXYZ(i,xx,yy+.079*hang**4*(Math.abs(xx)/.228)**2,.024*Math.sin(xx*51+.4*hang+side)*(.5+.5*hang)+.024*hang)
    }
    flag.computeVertexNormals()
    add(flag,(a,b,c)=>[...cloth.slice(0,3),-Math.max(.001,(1.774-b-level)/.769)],p(0,1.388,.072))
    for(let j=-6;j<=6;j++){
     const xx=j*.035,y=1.009+.078*(xx/.228)**2
     const zz=.096+.024*Math.sin(xx*51+.4+side);staff(p(xx,y,zz),p(xx,y-.043,zz+.008),.007,[...gold.slice(0,3),-1],.004,5)
    }
   }
  }
  const g=new T.BufferGeometry()
  g.setAttribute('position',new T.Float32BufferAttribute(vertices,3))
  g.setAttribute('normal',new T.Float32BufferAttribute(normals,3))
  g.setAttribute('finish9',new T.Float32BufferAttribute(colors,4))
  g.setIndex(indices)
  const node=new T.Mesh(g,shell)
  node.name=['Brazier','Plinth','Moorings','Standards'][kind]
  scene.add(node)
  return node
 }
 return function(place){
   if(!live[place])live[place]=scenery(place)
   for(let j=0;j<live.length;j++)if(live[j])live[j].visible=place===j
 }
}



// Weather behind the live fighter pass. Rain and spindrift have independent
// depth velocities, and particles in front of the distant lights pick up tint.
function weather9(sec,pan,drawn){
 if(!arenaIndex){
  if(!drawn){embers();return}
  c.save()
  c.globalCompositeOperation='lighter'
  for(const side of [-1,1]){
   const x=640+side*565-33.67*pan,y=411
   glow(x,y,97,103,'rgba(255,87,12,'+(.205+.032*sin(9.6*sec+side))+')')
   glow(x,y-30,39,55,'rgba(255,169,49,'+(.238+.071*sin(10.1*sec+side))+')')
   for(let i=1;i<=22;i++){
    const q=(i*.6180339+(1+.31*(i%4))*sec*.39+side+1)%1
    const X=x+13*sin(i*4.2)+q*(36+15*sin(q*15.5+i*1.3+sec*3.1))
    const Y=y-(85+95*(i%6)/6)*q
    c.globalAlpha=(1.-q)*.96
    line(X,Y,X-.77*sin(q*11+i),Y+1+i%4,'#ffb051',.9+i%3*.39)
   }
  }
  c.restore()
  return
 }
 c.save()
 const rain=arenaIndex===1,north=arenaIndex===2
 if(rain){
  for(let pass=0;pass<3;pass++){
   c.strokeStyle=['#b7daff32','#c1e4ff49','#c2e2ff67'][pass]
   c.lineWidth=.54+pass*.24;c.beginPath()
   for(let j=0;j<123-42*pass;j++){
    const y=((j*.379721+sec*(.7+pass*.43+.071*(j%5)))%1)*688-36
    const x=(j*301.8+pass*431+65+.162*y+8*sin(sec*.65+j*.54)-pan*(10+pass*14))%1350-35
    const size=8+pass*7+3*sin(j*31)
    c.moveTo(x,y);c.lineTo(x+.162*size,y+size)
   }
   c.stroke()
  }
  c.strokeStyle='#a2c7d2';c.lineWidth=.75
  if(c.ellipse)for(let j=0;j<34;j++){
   const phase=j*.691+sec*(1.12+.16*(j%3)),q=phase%1
   const x=(j*347+Math.floor(phase)*623)%1300-10-22*pan,y=529+(j*83.377)%83
   c.globalAlpha=.54*(1-q)**2
   c.beginPath();c.ellipse(x,y,1+13*q,.55+2.52*q,0,0,Math.PI*2);c.stroke()
   if(q<.24){
    c.beginPath();c.moveTo(x-2,y);c.lineTo(x-4,y-4);c.moveTo(x+2,y);c.lineTo(x+4,y-3);c.stroke()
   }
  }
  // Lantern halos follow the gate's far plane behind the bronze guardians.
  c.globalCompositeOperation='lighter'
  for(const x of [251,367,534,749,906,1025]){
   c.globalAlpha=.6+.13*sin(4.3*sec+x)
   glow(x-10.8*pan,336,47,63,'#ff7f2256')
  }
 }else{
  c.fillStyle=north?'#e0effd':'#ffd98f'
  for(let j=0;j<(north?152:79);j++){
   const d=(j*.389113)%1,size=.48+2.14*d*d
   const wind=sec+2.5*j
   const x=((j*257.37+sec*(north?29:8)*(1+d*2)+sin(wind)*(2+11*d)+64-pan*(11+17*d))%1398)-59
   const y=(j*317.923+sec*(north?35+54*d:5+9*d)+sin(wind*.7)*3+32)%644-14
   c.globalAlpha=(north?.69:.57)*(.66+.33*sin(wind*1.85))*(y<160?.56:1)
   c.fillRect(x,y,size,size*(north?1.32:.86))
  }
  c.globalCompositeOperation='lighter'
  c.globalAlpha=.7
  if(!north)glow(190-11*pan,170,393,356,'#ffe19737')
  else glow(957-10*pan,152,284,112,'#ffd5a52b')
 }
 c.restore()
}
