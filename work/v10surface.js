// The imported meshes retain their authored UVs, packed roughness and
// metalness. Rest space is used only for the submillimetre surface response.
function fabric9(T,r,images){
 const fit=typeof eyes10!=='undefined'&&eyes10[r.id]
 const skinFit=fit
  ?new T.Vector4((fit[0]+fit[1])*.5,fit[2],(fit[3]+fit[4])*.5,fit[1]-fit[0])
  :new T.Vector4(0,1590,108,64)
 const uniforms={...r.material.uniforms,role9:{value:r.id},skinFit10:{value:skinFit}}
 for(let i=0;i<3;i++){
  const map=new T.Texture(images[i])
  map.flipY=false
  map.anisotropy=4
  map.minFilter=T.LinearMipmapLinearFilter
  map.magFilter=T.LinearFilter
  map.needsUpdate=true
  uniforms[['dye9','bump9','metal9'][i]]={value:map}
 }
 const base=r.material.fragmentShader
 const slice=(start,end)=>base.slice(base.indexOf(start),end?base.indexOf(end,base.indexOf(start)):undefined)
 const vert=`
   attribute vec3 restPoint,restNormal;
   varying vec2 mapped,screenUV;
   varying vec3 N,vLocal,vPosition,shadowCoord,restN;
   uniform mat4 sun;
   void main(){
    vec4 v=modelViewMatrix*vec4(position,1.);
    gl_Position=projectionMatrix*v;
    screenUV=gl_Position.xy*.5+.5;
    vPosition=v.xyz;
    shadowCoord=(sun*modelMatrix*vec4(position,1.)).xyz*.5+.5;
    N=normalMatrix*normal;
    restN=restNormal;vLocal=restPoint;mapped=uv;
   }`
 const frag=slice('varying vec3 N','void main()').replace('N,vColor,','N,')+`
   uniform sampler2D dye9,bump9,metal9;
   uniform float role9;
   uniform vec4 skinFit10;
   varying vec2 mapped;
   void main(){
    vec3 geomN=normalize(N);
    if(geomN.z<0.)geomN=-geomN;
    Frame10 frame=basis10(geomN);
    vec3 dx=dFdx(vPosition),dy=dFdy(vPosition);
    vec2 u=dFdx(mapped),v=dFdy(mapped);
    vec3 normalSample=texture2D(bump9,mapped).xyz*2.-1.;
    vec3 packedMR=texture2D(metal9,mapped).rgb;
    vec3 d=texture2D(dye9,mapped).rgb;
    // An orthonormal frame avoids shrinking the normal perturbation along
    // the longer texture axis. Restore handedness on mirrored UV islands.
    vec3 cx=cross(dy,geomN),cy=cross(geomN,dx);
    vec3 tu=cx*u.x+cy*v.x,tv=cx*u.y+cy*v.y;
    float lengths=dot(tu,tu)*dot(tv,tv);
    float det=dot(cross(tu,tv),geomN);
    float quality=smoothstep(.0005,.042,det*det/max(1.e-28,lengths));
    tu*=inversesqrt(max(1.e-16,dot(tu,tu)));
    tv=cross(geomN,tu)*sign(det);
    float mappedResponse=quality*smoothstep(.10,.49,normalSample.z);
    vec3 n=normalize(geomN*max(.45,normalSample.z)+mappedResponse*(tu*normalSample.x+tv*normalSample.y));
    // Filter the specular lobe by the unresolved normal cone. Do not bias
    // texture LOD toward sharper mips. The source maps are already large.
    vec3 sx=dFdx(n),sy=dFdy(n);
    float variance=clamp(.51*(1.-length(normalSample))+.116*(dot(sx,sx)+dot(sy,sy)),0.,.088);
    float h=vLocal.y,w=abs(vLocal.x),z=vLocal.z;
    bool sandal=role9==0.||role9==6.||role9==8.||role9==9.||role9==10.||role9==11.||role9==17.||role9==19.;
    if(role9!=7.&&h<(sandal?.009:.111))discard;
    float metal=smoothstep(.036,.94,packedMR.b);
    float rough=clamp(.027+.915*packedMR.g,.235,.91);
    vec3 faceMM=(vLocal*1000.-skinFit10.xyz)*(64./skinFit10.w);
    float head=smoothstep(-175.,-92.,faceMM.y)*(1.-smoothstep(97.,149.,abs(faceMM.x)));
    float face=head*smoothstep(-63.,-16.,faceMM.z)*(1.-smoothstep(28.,81.,faceMM.y));
    if(role9==10.)face=0.;
    // Broad skin probabilities avoid color cutouts on beard stubble,
    // lips, warm leather, shadows and sunlit brass.
    float torso=(role9==7.||role9==11.||role9==17.)?1.:.08;
    float calves=(role9==0.||role9==6.||role9==19.)?.71:.09;
    float limb=smoothstep(.21,.39,w)*smoothstep(.48,.75,h)*(1.-smoothstep(1.3,1.48,h));
    float body=mix(calves,torso,smoothstep(.57,.81,h))*smoothstep(.21,.4,h)*(1.-smoothstep(1.27,1.48,h));
    vec2 warm=vec2(d.r-d.g,d.g-d.b)/max(.105,d.r);
    float hue=smoothstep(.018,.138,warm.x)*(1.-smoothstep(.45,.73,warm.x));
    hue*=smoothstep(-.054,.084,warm.y)*(1.-smoothstep(.274,.423,warm.y));
    float skin=max(face,max(body,.65*limb))*hue*(1.-smoothstep(.015,.34,metal))*smoothstep(.084,.31,d.r);
    // Soften the joins under the moustache and retain dark fibre
    // detail inside the recess between the lower lip and the chin.
    if(role9==3.){
      float beard=smoothstep(.114,.141,z)*smoothstep(1.465,1.49,h)*(1.-smoothstep(1.532,1.544,h))*(1.-smoothstep(.032,.061,w));
      float root=grain3(vLocal*vec3(530.,66.,345.));
      vec3 strand=vec3(.33,.237,.166)*(.48+.96*root);
      d=mix(d,max(d,strand),beard);
      skin*=1.-.78*beard;
    }
    // Lacquered cheek plates tuck below the eyes and overlap the menpo.
    if(role9==1.){
      float edge=1.524+.17*w+.011*smoothstep(.014,.028,w);
      float coating=(1.-smoothstep(edge-.001,edge+.001,h))*smoothstep(.047,.079,z)*smoothstep(.012,.033,w)*smoothstep(1.486,1.508,h);
      float line=1.-smoothstep(.0004,.0015,abs(h-edge+.0028));
      vec3 plate=mix(vec3(.225,.045,.046),vec3(.403,.112,.102),smoothstep(.037,.111,z));
      d=mix(d,plate*(.71+.44*d.r)+vec3(.32,.23,.096)*line,coating);
      skin*=1.-coating;
      metal=mix(metal,.22,coating);rough=mix(rough,.337,coating);
    }
    float eye=0.,glint=0.;
    #define LIDS10
    skin*=1.-eye;
    float ao=contact(geomN);
    vec3 l=key10();
    float shade=shadow(dot(geomN,armory>.5||environment>.5?l:vec3(0.,.811,.585)));
    float patina=grain3(vLocal*vec3(37.,48.,37.)+complexion.w);
    float wear=(1.-integrity)*smoothstep(.28,.81,patina);
    float pore=0.,weave=0.,grind=0.;
    float cloth=(1.-metal)*(1.-skin)*(1.-eye)*(1.-.93*face)*smoothstep(.49,.78,rough);
    // Keep armour decoration, scales, hair and fabric motifs entirely in
    // the real PBR maps. Add only fine tool marks and thread-scale relief.
    if(haveWork>.5){
      n=relief9(frame,vLocal,n,0.,.193,metal*(.35+.18*wear),grind);
      n=relief9(frame,vLocal,n,3.,.072,.24*cloth,weave);
    }
    if(materialMaps>.5)n=relief9(frame,vLocal+.12*complexion.w,n,-1.,.087,.44*skin*complexion.z,pore);
    vec3 albedo=pow(max(vec3(0.),(d+.055)/1.055),vec3(2.4));
    albedo=mix(d/12.92,albedo,step(vec3(.04045),d));
    albedo=max(vec3(.002),albedo)*(1.05+.12*armory);
    albedo*=clamp(1.+.69*weave+.86*grind+.63*pore-.23*metal*wear,.73,1.27);
    // Align only the existing atlas' pigment residual and microrelief to
    // each pair of pupil markers. The eyes, lips and nose remain native.
    float mx=abs(faceMM.x),my=faceMM.y;
    float cheek=exp(-.00153*(mx-43.)*(mx-43.)-.0016*(my+28.)*(my+28.))*face;
    float flesh=skin*face*(1.-smoothstep(57.,88.,mx))*smoothstep(-106.,-78.,my);
    float facialShine=0.;
    if(materialMaps>.5&&flesh>.001){
      vec2 uv=vec2(.5,.3789)+faceMM.xy*vec2(.0044556,-.004);
      float lod=clamp(log2(max(.99,frame.pixel*146000./skinFit10.w)),0.,4.);
      uv=clamp(uv,.034,.966);
      vec2 atlas=vec2(mod(complexion.x,4.),floor(complexion.x*.25));
      vec3 varied=textureLod(epidermis,(atlas+uv)*vec2(.25,.5),lod).rgb-.502;
      vec3 fine=textureLod(relief,uv*vec2(.5,1.),lod).rgb-.502;
      vec3 residual=clamp(varied*1.89,vec3(-.24),vec3(.21));
      albedo*=1.+residual*flesh;
      float orbital=length(vec2((mx-32.)*.48,my));
      float keep=smoothstep(6.,14.,orbital)*smoothstep(6.,17.,length(vec2(mx*.53,my+71.)));
      keep*=flesh*complexion.z*(1.-smoothstep(2.35,4.,lod));
      n=normalize(n+rotate10(frame,vec3(fine.r,-fine.g,0.))*(.85*keep));
      facialShine=keep*fine.b;
    }
    float oil=skin*(.25+.40*flush+.26*face+.22*patina);
    albedo*=1.+skin*((patina-.5)*.092+vec3(.077,-.079,-.053)*(.27+.47*cheek+.73*flush));
    rough=mix(rough,.553-.188*oil-.28*pore-.18*facialShine,.69*skin);
    rough=clamp(rough+metal*(.165*wear-.21*grind)-.135*weave,.218,.93);
    rough=sqrt(sqrt(rough*rough*rough*rough+variance));
    vec3 light;
    vec3 thread=rotate10(frame,vec3(0.,1.,0.));
    if(role9==2.0){
      // Quantize the print in bind space, keeping seams aligned across UV islands.
      vec3 grid=floor(vLocal*vec3(79.,106.,86.));
      float field=.56*grain3(grid*.103)+.30*grain3(grid*.29)+.14*grain3(grid*.67);
      vec3 printColor=mix(vec3(.018,.027,.036),vec3(.063,.097,.108),smoothstep(.36,.39,field));
      printColor=mix(printColor,vec3(.145,.19,.185),smoothstep(.50,.54,field));
      printColor=mix(printColor,vec3(.032,.051,.066),smoothstep(.62,.66,field));
      float vest=smoothstep(.96,1.06,h)*(1.-smoothstep(1.43,1.52,h))*(1.-smoothstep(.166,.211,w));
      float pads=1.-smoothstep(.072,.112,abs(h-.48));
      float textile=smoothstep(.16,.24,h)*(1.-max(vest,pads));
      float value=dot(albedo,vec3(.23,.68,.09));
      float exposedFace=smoothstep(1.47,1.525,h)*(1.-smoothstep(1.665,1.692,h))*(1.-smoothstep(.072,.106,w))*smoothstep(.045,.09,z);
      float exposedNeck=smoothstep(1.42,1.515,h)*(1.-smoothstep(1.54,1.59,h))*(1.-smoothstep(.072,.107,w));
      float cover=1.-max(exposedFace,exposedNeck);
      vec3 gearColor=mix(vec3(.034,.046,.053),printColor,textile);
      albedo=mix(albedo,gearColor*clamp(.24+value*6.5,.29,2.15),cover);
      rough=mix(rough,.73+.10*textile,cover);
    }
    float nearHD=1.-smoothstep(.0011,.0048,frame.pixel);
    float spanHD=1.-smoothstep(.0045,.012,frame.pixel);
    vec2 cutHD=vLocal.xy+vec2(.61,-.31)*z;
    float grainHD=grain3(vLocal*vec3(97.,64.,106.)+role9);
    float loom=fract(.381966*role9+.173);
    vec2 yarn=cutHD*vec2(1140.+310.*loom,1580.-285.*loom);
    float overs=sin(.5*(yarn.x+yarn.y)+grainHD);
    float napHD=mix(sin(yarn.x+.42*sin(yarn.y)),cos(yarn.y+.58*sin(yarn.x)),.46+.35*overs);
    nearHD*=1.-smoothstep(1.45,3.1,max(fwidth(yarn.x),fwidth(yarn.y)));
    float twillHD=cloth*(.119*nearHD*napHD+.031*spanHD*sin(dot(cutHD,vec2(283.,-411.))+3.5*grainHD));
    albedo*=1.+twillHD+.13*cloth*(grainHD-.5);
    n=normalize(n+rotate10(frame,vec3(twillHD*.56,twillHD*-.38,0.)));
    float polishHD=metal*spanHD*smoothstep(.57,.83,grainHD+.17*grind);
    albedo+=polishHD*vec3(.04,.034,.026);
    rough=clamp(rough+.09*polishHD-.4*twillHD,.21,.94);
    if(h<.42&&role9!=7.){
      bool openHD=role9==0.||role9==6.||role9==8.||role9==10.||role9==11.||role9==17.||role9==19.;
      float seamHD=(openHD?.015:.026)+.002*sin(z*32.);
      float soleHD=1.-smoothstep(seamHD-.003,seamHD+.002,h);
      if(role9==2.){
        float topHD=1.-smoothstep(.201,.219,h+.005*sin(z*61.));
        vec3 suedeHD=vec3(.073,.057,.039)*(.7+.62*grainHD);
        float capHD=1.-smoothstep(.002,.006,abs(h-.045));
        albedo=mix(albedo,suedeHD*(1.-.31*capHD)+.025*albedo,topHD*.96);
        rough=mix(rough,.75,topHD);
      }
      albedo=mix(albedo,albedo*.32+vec3(.012,.009,.007),soleHD*.89);
      albedo+=vec3(.068,.053,.035)*(1.-smoothstep(.001,.005,abs(h-seamHD)));
      if(role9==3.||role9==5.||role9==13.||role9==16.){
        float wrapHD=smoothstep(.12,.172,h)*(1.-smoothstep(.33,.39,h));
        albedo*=1.+.142*wrapHD*cos((h+.091*w)*171.);
      }
    }
    vec3 col=color10(albedo,geomN,n,thread,rough,metal,skin,cloth,oil,shade,ao,light);
    col*=mix(vec3(.70,.73,.78),vec3(1.,.97,.95),smoothstep(-.30,.79,dot(geomN,light)));
    col+=skin*(1.-eye)*ao*sqrt(max(albedo,vec3(.0001)))*vec3(.065,.027,.014)*(1.-abs(dot(n,light)));
    col=mix(col,max(col,albedo*.55),eye)+glint*vec3(.92,.95,1.)*(.38+.62*shade);
    col=wounds10(col,light,n,frame,mix(stains.y,stains.x,head)*(1.-eye),face,shade);
    col=mix(col,vec3(1.,.69,.32),spark*.54);
    gl_FragColor=vec4(film9(col),1.);
   }`
 return new T.ShaderMaterial({uniforms,side:T.DoubleSide,vertexShader:vert,fragmentShader:frag})
}
