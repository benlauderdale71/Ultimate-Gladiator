// Millimetre measurements on the twenty separate neutral face meshes, in
// unposed space. X of the two pupils, eye line, then depth of each cornea.
const eyes10=[
 [-32,31,1495,107,109],[-32,32,1566,91,92],[-35,35,1667,122,122],[-37.5,37.5,1644,134,132],[-37,35,1615,101,102],
 [-34,35,1632,125,125],[-32,31,1569,106,106],[-32,31,1624,140,139],[-30,30,1576,59,59],[-32,31,1586,87,86],
 [-46,49,1520,95,94],[-33,31,1655,111,111],[-35,35,1657,109,109],[-30,29,1678,101,101],[-36,35,1575,98,98],
 [-33,24,1576,95,94],[-47,15,1522,86,84],[-36,36,1659,100,100],[-34,33,1615,77,78],[-40,25,1603,73,75]
]
function lifelike10(T,r,mat){
 const eye=eyes10[r.id],id=r.id
 if(!mat.fragmentShader?.includes('#define LIDS10')||id===10)return ()=>{}
 const lids=new T.Vector4(),face=new T.Vector4(eye[0],eye[1],eye[2],eye[3])
 mat.uniforms.lids10={value:lids};mat.uniforms.measure10={value:face}
 mat.fragmentShader='uniform vec4 lids10,measure10;\n'+mat.fragmentShader.replace('#define LIDS10',`
 {
    // Invert the UV Jacobian so closing lids follow this fighter's own
    // brow skin. Atlas seams and silhouettes fade out of the displacement.
    vec3 mmL=vLocal*1000.;
    bool secondL=mmL.x>.5*(measure10.x+measure10.y);
    vec2 eL=mmL.xy-vec2(secondL?measure10.y:measure10.x,measure10.z);
    float zL=mmL.z-(secondL?lids10.w:measure10.w);
    vec2 sxL=dFdx(mmL.xy),syL=dFdy(mmL.xy);
    vec2 tuL=dFdx(mapped),tvL=dFdy(mapped);
    float detL=sxL.x*syL.y-sxL.y*syL.x;
    float radiusL=length(eL*vec2(.395,1.));
    float densityL=(1.-smoothstep(7.5,10.5,radiusL))*(1.-smoothstep(9.,17.,abs(zL)));
    if(densityL>.002){
      float halfL=sqrt(max(0.,1.-eL.x*eL.x/301.));
      float upperL=halfL*6.3-.2-(8.5*halfL+1.65)*lids10.x;
      float lowerL=-5.25*halfL-.1+2.35*halfL*lids10.x;
      float apertureL=smoothstep(-1.25,.6,min(eL.y-lowerL,upperL-eL.y))*halfL;
      float safeL=smoothstep(.018,.19,abs(detL))*float(length(tuL)+length(tvL)<.027);
      vec2 screenYL=vec2(-syL.x,sxL.x)*sign(detL)/max(.001,abs(detL));
      vec2 upUVL=tuL*screenYL.x+tvL*screenYL.y;
      float deltaL=clamp(9.35-eL.y,0.,14.);
      vec2 lookupL=mapped+upUVL*deltaL;
      vec3 lidL=textureGrad(dye9,lookupL,tuL,tvL).rgb;
      float softnessL=abs(dot(lidL-d,vec3(.24,.64,.12)));
      float bandL=1.-smoothstep(.18,1.48,abs(eL.y-upperL));
      float coverL=lids10.x*(1.-smoothstep(6.1,8.4,radiusL))*densityL*safeL*(1.-apertureL);
      lidL*=vec3(1.,.97,.951)*(.93-.28*bandL+.025*eL.y);
      d=mix(d,lidL,coverL*(1.-.23*smoothstep(.32,.72,softnessL)));
      eye=max(eye,apertureL*densityL);
      rough=mix(rough,.21,eye);
      float irisL=length(eL-vec2(lids10.y,lids10.z));
      vec2 lightL=eL-vec2(lids10.y+1.45,lids10.z+1.96);
      glint=max(glint,eye*(exp(-.83*dot(lightL,lightL))+.23*exp(-.28*dot(eL+vec2(2.15,1.15),eL+vec2(2.15,1.15)))));
      d*=1.-.102*eye*(1.-smoothstep(1.2,3.3,irisL));
    }
 }
`)
 let amount=0
 return (t,dt,p)=>{
   const interval=173+(id*23)%96,phase=(t+73*id+53)%interval
   const close=smooth5(0,3.8,phase)*(1-smooth5(4.3,10.4,phase))
   const reacting=p?.hp<=0?1:Math.max(.85*(r.m?.hurt||0),p?.flash?.65:0)
   amount=mix5(amount,reacting,1-Math.pow(.52,dt))
   const blink=Math.min(1,Math.max(close,amount)+.17*(r.m?.guard||0))
   lids.set(blink,.41*Math.sin(t*.037+id),.33*Math.sin(t*.045+2.4*id),eye[4])
 }
}
