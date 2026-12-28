'use strict'
// Keep the Windows material functions as the master. Only adapt shader
// language, UV orientation, colour space and the Unity camera/depth interface.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict')
const read=name=>fs.readFileSync(path.join(__dirname,'..',name),'utf8').replace(/\r/g,'')
const forge=read('v10forge.js'),surface=read('v10surface.js'),life=read('v10life.js')
function section(source,a,b){
 const x=source.indexOf(a),y=source.indexOf(b,x+a.length)
 assert(x>=0&&y>x,a)
 return source.slice(x,y)
}
let glsl=read('v10material.glsl').replace(/^(?: +)?(?:uniform|varying) .*$/gm,'')
 +section(forge,'   float hash(vec3','   // Cubic B-spline')
 +section(forge,'   vec3 wounds10','   // The face island')
let body=section(surface,'    vec3 geomN=normalize(N);','    gl_FragColor=')
 .replace('#define LIDS10','if(role9!=10.)'+section(life,' {\n    // Invert the UV','\n`)'))
 .replace('d*=1.-.102*eye','cornea(eL,mapped,tuL,tvL,sxL,syL,safeL,apertureL,densityL,d,glint);\nd*=1.-.102*eye')
 .replace('col=mix(col,vec3(1.,.69,.32),spark*.54);','col+=spark*(.085*sqrt(albedo)+vec3(.039,.019,.009))*(.67+.33*shade);')
 .replace('basis10(geomN)','basis10(geomN,vLocal,vPosition)')
 .replaceAll('relief9(frame,','relief9(restN,frame,')
 .replace('wounds10(col,','wounds10(vLocal,stains,col,')
 .replace('contact(geomN)','contact10(geomN,IN.screen,vPosition)')
 .replace('    float ao=contact10(geomN,IN.screen,vPosition);','$&\n    ao*=1-IN.cover*(.35+.65*ao);')
 .replace('    skin*=1.-eye;',`
    // Filter the orbital shadow in the same physical coordinate space as
    // the eyelid. Preserve eye colour and suppress the painted white glare.
    vec2 orbitalMM=vec2(abs(faceMM.x)-32.,faceMM.y);
    float socketShade=exp(-dot(orbitalMM*vec2(.047,.092),orbitalMM*vec2(.047,.092)));
    d*=1.-face*socketShade*(.077+.087*eye);
    skin*=1.-eye;`)
 .replace('albedo*.55),eye)+glint','albedo*.35),eye)+.57*glint')
 .replace('float oil=skin',`
    // Local visibility complements dynamic contact shadows. Combine them
    // conservatively to avoid blackening recesses that both passes see.
    float cavity=clamp(IN.surface.r,0.,1.);
    float through=IN.surface.g*skin;
    float ridge=1.-smoothstep(.045,.32,cavity);
    float sheltered=smoothstep(.075,.72,cavity);
    ao=min(ao,1.-sheltered*(.42-.12*skin))*(1.-.083*sheltered);
    rough+=metal*(.092*sheltered-.047*ridge)+.036*cloth*sheltered;
    albedo*=1.-sheltered*(.085*cloth+.106*metal);
    skinDetail(frame,vLocal,faceMM,complexion.w,flesh,skin,flush,albedo,n,rough);
    garmentDetail(frame,vLocal,dx,dy,cloth,metal,sheltered,albedo,rough,n);
    float oil=skin`)
 .replace('    col=mix(col,max(col,albedo*.55)',`
    // Forward scatter through thin tissue and a softer, grazing textile lobe.
    float scatter=through*pow(max(0.,dot(-l,geomN)+.39),2.)*ao;
    col+=scatter*sqrt(max(albedo,vec3(.0)))*vec3(.34,.091,.041);
    float grazing=1.-clamp(dot(n,view10),0.,1.);
    col+=cloth*ao*sqrt(albedo)*(.072+.12*rough)*grazing*grazing*(.36+.64*shade);
    col*=1.-.093*face*skin-.062*face*eye;
    float moist=skin*face*oil*(1.-sheltered)*(.5+.5*flush);
    float sheen=pow(max(0.,dot(n,normalize(l+view10))),87.);
    col+=moist*sheen*shade*vec3(.14,.126,.119);
    col=mix(col,max(col,albedo*.55)`)
 .replace(/float shade=shadow.*?;/,'float shade=SHADOW_ATTENUATION(IN);')
glsl=glsl.replace('ambient+=.035*armory+ndf*fillTint;', 'ambient*=vec3(.84,.82,.81);ambient+=.016*armory+.70*ndf*fillTint;')
 .replace('root*(rim*cloth*.32','root*(rim*cloth*.18')
 .replace('(.103+.13*ndf)','(.057+.083*ndf)')
 .replace('const vec3 view10','static const vec3 view10')
 .replace('basis10(vec3 n)','basis10(vec3 n,vec3 vLocal,vec3 vPosition)')
 .replace('return Frame10(dx,dy,u*invArea,v*invArea,max(length(dx),length(dy)));','Frame10 data={dx,dy,u*invArea,v*invArea,max(length(dx),length(dy))};return data;')
 .replace('relief9(Frame10','relief9(vec3 restN,Frame10')
 .replace('wounds10(vec3 color','wounds10(vec3 vLocal,vec4 stains,vec3 color')
 .replace('textureLod(courtyard,uv,2.2+rough*3.7).rgb','LinearToGammaSpace(textureLod(_ArenaMap,uv,2.2+rough*3.7).rgb)')
function hlsl(code){
 return code.replace(/\bvec([234])\(/g,'float$1(').replace(/\bvec([234])\b/g,'float$1')
 .replace(/\bfloat([23])\(([^(),\n]+)\)/g,'((float$1)($2))')
 .replace('float3(dot(geomN,l))','((float3)dot(geomN,l))').replace('float3(max(0.,ndl*.958+.042))','((float3)max(0.,ndl*.958+.042))')
 .replace(/\bline\b/g,'inlay').replace(/\bmix\(/g,'lerp(').replace(/\bfract\(/g,'frac(')
 .replace(/\bmod\(/g,'fmod(').replace(/\binversesqrt\(/g,'rsqrt(')
 .replace(/\bdFdx\(/g,'ddx(').replace(/\bdFdy\(/g,'upDerivative(')
 .replace('texture2D(dye9,mapped).rgb','LinearToGammaSpace(tex2D(_MainTex,flipUV(mapped)).rgb)')
 .replace('textureGrad(dye9,lookupL,tuL,tvL).rgb','LinearToGammaSpace(tex2Dgrad(_MainTex,flipUV(lookupL),tuL*float2(1,-1),tvL*float2(1,-1)).rgb)')
 .replace('texture2D(bump9,mapped)','tex2D(_Detail,flipUV(mapped))')
 .replace('texture2D(metal9,mapped)','tex2D(_Metal,flipUV(mapped))')
 .replace(/\btextureLod\(/g,'pageLod(')
 .replace(/\bworkmanship\b/g,'_WeaveMap').replace(/\brelief\b/g,'_ReliefMap').replace(/\bepidermis\b/g,'_SkinMap')
 .replace(/\bhash\(/g,'grainHash(')
 .replace(/\b1\.e-/g,'1e-').replace(/\b(\d+)\.(?=[^0-9])/g,'$1.0')
}
const result='// Generated by work/unity/BakeSurface.cjs from the Windows fighter renderer.\n'+hlsl(glsl)+`
#include "Portrait.cginc"
float4 fragment10(StageVertex IN):SV_Target {
    float3 vPosition=IN.view, vLocal=IN.rest, restN=IN.bindNormal, N=IN.normal;
    float2 mapped=flipUV(IN.uv);
    float4 measure10=_Eyes;
    float4 complexion=float4(_Complexion.x+4*_Complexion.y,0,_Complexion.z,frac(_Fighter*.618033989));
    float4 skinFit10=float4((_Eyes.x+_Eyes.y)*.5,_Eyes.z,(_Eyes.w+_OtherEye)*.5,max(1,_Eyes.y-_Eyes.x));
    float4 lids10=float4(_Blink,.41*sin(_ArenaTime*2.22+_Fighter),.33*sin(_ArenaTime*2.7+2.4*_Fighter),_OtherEye);
    float3 strikeWear=lerp(_WearZones,float3(_WearZones.z,_WearZones.z,_WearZones.z),1-smoothstep(.61,.97,vLocal.y));
    float4 stains=float4(min(float3(1,1,1),.23*_Blood+strikeWear),complexion.w);
    float role9=_Fighter,integrity=_Integrity,flush=_Effort,spark=_Impact;
`+hlsl(body)+`    return float4(GammaToLinearSpace(film9(col)),1);
}
`
const file=path.resolve(__dirname,'../../Unity/Assets/Resources/WindowsSurface.cginc')
const translated=result
 .replace('float2 lookupL=mapped+upUVL*deltaL;',`float2 lookupL=mapped+upUVL*deltaL;
      // Bound the brow-skin reprojection footprint just like gaze colour.
      // Fade only the displaced pigment, not the eyelid geometry or aperture.
      float2 lidFoot=max(float2(.0005,.0005),abs(tuL)+abs(tvL));
      float2 lidMargin=min(float2(.24,.24),.5*lidFoot);
      float2 lidEdge=min(lookupL-lidMargin,1-lidMargin-lookupL)/lidFoot;
      float lidValid=smoothstep(0,1,min(lidEdge.x,lidEdge.y));
      lookupL=clamp(lookupL,lidMargin,1-lidMargin);`)
 .replace('coverL*(1.0-.23*smoothstep(.32,.72,softnessL))','coverL*lidValid*(1.0-.23*smoothstep(.32,.72,softnessL))')
 .replace('role9==7.0||role9==11.0||role9==17.0','role9==7.0||role9==10.0||role9==11.0||role9==17.0')
 .replace('    float oil=skin',`
    // Millimetre-scale skin from HSR0042 in bind space. Mirror inside
    // the uninterrupted patch to exclude markings at the outer edges.
    float bodySkin=skin*(1-head)*smoothstep(.29,.52,h);
    if(materialMaps>.5&&bodySkin>.02){
      float lod=clamp(log2(max(.99,frame.pixel*2000)),0.0,5.0);
      float weight=bodySkin*(1-smoothstep(2.5,4.0,lod));
      if(weight>.001){
        // Blend bind-space skin projections continuously instead of
        // switching texture planes abruptly at a dominant-normal boundary.
        float3 blend=abs(restN);
        blend*=blend;blend*=blend;blend+=1e-6;
        blend/=blend.x+blend.y+blend.z;
        float2 shift=role9*float2(.371,.187),scale=float2(2.95,-2.6);
        float2 posX=frac(vLocal.zy*scale+shift)*2-1;
        float2 posY=frac(vLocal.xz*scale+shift)*2-1;
        float2 posZ=frac(vLocal.xy*scale+shift)*2-1;
        float2 tile0=float2(.18,.12),tileSpan=float2(.64,.76);
        float mip=max(0,lod-.35);
        float4 skinX=tex2Dlod(_BodyMap,float4(tile0+abs(posX)*tileSpan,0,mip))-.502;
        float4 skinY=tex2Dlod(_BodyMap,float4(tile0+abs(posY)*tileSpan,0,mip))-.502;
        float4 skinZ=tex2Dlod(_BodyMap,float4(tile0+abs(posZ)*tileSpan,0,mip))-.502;
        float4 patchSkin=skinX*blend.x+skinY*blend.y+skinZ*blend.z;
        // Bring each projected slope into the matching bind axes. At the
        // mirror cusps let the affected component approach zero continuously.
        float2 edgeX=smoothstep(0,.04,abs(posX))*(1-smoothstep(.96,1,abs(posX)));
        float2 edgeY=smoothstep(0,.04,abs(posY))*(1-smoothstep(.96,1,abs(posY)));
        float2 edgeZ=smoothstep(0,.04,abs(posZ))*(1-smoothstep(.96,1,abs(posZ)));
        float2 poreX=clamp(skinX.rg,-.117,.117)*sign(posX)*edgeX;
        float2 poreY=clamp(skinY.rg,-.117,.117)*sign(posY)*edgeY;
        float2 poreZ=clamp(skinZ.rg,-.117,.117)*sign(posZ)*edgeZ;
        float3 poreSlope=blend.x*float3(0,poreX.y,poreX.x)+
                         blend.y*float3(poreY.x,0,poreY.y)+
                         blend.z*float3(poreZ.x,poreZ.y,0);
        n=normalize(n+rotate10(frame,poreSlope)*(1.13*weight));
        albedo*=1+weight*(clamp(patchSkin.b,-.168,.168)*.88+float3(.22,-.13,-.14)*patchSkin.a);
        pore+=weight*clamp(patchSkin.b,-.17,.17)*.42;
      }
    }
    float oil=skin`)
 .replace('    float3 normalSample=', '    float3 blurred=LinearToGammaSpace(tex2Dbias(_MainTex,float4(flipUV(mapped),0,1.85)).rgb);\n    float3 normalSample=')
 .replace('#include "Portrait.cginc"','#include "Portrait.cginc"\n#include "Relief.cginc"\n#include "Dyes.cginc"\n#include "CharacterLight.cginc"')
 .replace('float shade=SHADOW_ATTENUATION(IN);','float shade=min(SHADOW_ATTENUATION(IN),proximity11(IN.screen,vPosition,l));')
 .replace('float3(-.31,.57,.83)','float3(-.73,.54,.53)')
 .replace('float3(.61,.63,.68)','float3(.76,.56,.58)')
 .replace('ambient*=float3(.84,.82,.81);ambient+=.016*armory+.70*ndf*fillTint;',
           'ambient*=float3(.51,.54,.58);ambient+=.008*armory+.38*ndf*fillTint;')
 .replace('light=ambient+direct*key*','light=ambient+direct*key*(1.32+.16*armory)*')
 .replace('float mappedResponse=quality','float mappedResponse=1.25*quality')
 .replace('    float3 albedo=pow',`    // Recover local color under the broad light baked into the original
    // scans. Keep dark stitching and the fighter's own markings.
    float3 diffuseMean=LinearToGammaSpace(tex2Dbias(_MainTex,float4(flipUV(mapped),0,3.45)).rgb);
    float broadLum=dot(diffuseMean,float3(.24,.64,.12));
    float neutral=smoothstep(.2,.44,broadLum)*(1-eye);
    float3 broadDiff=d-diffuseMean;
    d+=neutral*clamp(broadDiff,-.09,.09)*(.15+.24*metal+.18*cloth);
    d*=1-neutral*(.091*skin+.043*cloth+.104*metal);
    float3 albedo=pow`)
 .replace('    rough=sqrt(sqrt(',`    finish11(frame,vLocal,restN,faceMM,flesh,skin,cloth,metal,eye,sheltered,albedo,n,rough);
    dye12(d,blurred,vLocal,face,metal,eye,skin,cloth,exposed,recess,patina,albedo,rough);
    // Feather compression marks in the thin nasal wings without
    // blurring eyelids, jewellery, war paint or the nostril openings.
    if(role9==18.0||role9==19.0){
        float nose=gauss11(float2(mx/18,(my+36)/15))*face;
        float blemish=smoothstep(.024,.14,dot(blurred-d,float3(.26,.62,.12)));
        albedo=lerp(albedo,GammaToLinearSpace(blurred),nose*.74*blemish);
        n=normalize(lerp(n,geomN,nose*.37));
    }
    // Dampen painted-in highlights and discontinuities under the eyes.
    // Preserve markings, the limbus, brows, lip line and beard boundary.
    float saneSkin=flesh*(1-eye)*smoothstep(8,15,length(float2(mx-32,my)));
    float cheekPlane=gauss11(float2((mx-34)/24,(my+25)/20));
    float browPlane=gauss11(float2((mx-25)/27,(my-29)/10));
    float bridge=gauss11(float2(mx/10,(my+16)/14));
    float planeWeight=saneSkin*saturate(cheekPlane+browPlane+bridge);
    if(role9==11||role9==10||role9==1)planeWeight*=.09;
    float mark=smoothstep(.028,.16,abs(dot(blurred-d,float3(.25,.63,.12))));
    float3 softBase=GammaToLinearSpace(clamp(blurred,d-.125,d+.125));
    albedo=lerp(albedo,softBase,planeWeight*(.13+.44*mark));
    float tearLine=gauss11(float2((mx-29)/14,(my+6.1-.012*(mx-30)*(mx-30))/1.2));
    float lowerLid=gauss11(float2((mx-33)/13,(my+9.9)/2.1));
    float smileLine=gauss11(float2((mx-16+.44*(my+40))/2.2,(my+51)/13));
    albedo*=1+flesh*(.066*lowerLid-.081*smileLine-.13*tearLine);
    rough=lerp(rough,.29,tearLine*flesh);
    float shelter=material13(IN.visibility,frame,restN,l,faceMM,vLocal,skin,flesh,cloth,metal,eye,albedo,n,rough,ao,shade);
    if(role9==18.0){
        // The baked nostril shadows touch the UV seam on this scan.
        // Reconstruct the alar folds in the same metric frame as the lids.
        float wing=gauss11(float2((mx-7.3)/3.8,(my+38.6-.19*mx)/1.65));
        float philtrum=gauss11(float2(mx/2.6,(my+46)/6.1));
        float nasal=(1-smoothstep(9,20,mx))*smoothstep(-54,-42,my)*(1-smoothstep(-32,-14,my))*face;
        float3 pigment=lerp(float3(.83,.65,.55),clamp(diffuseMean,float3(.69,.49,.4),float3(.91,.74,.65)),.64);
        albedo=lerp(albedo,GammaToLinearSpace(pigment)*(.97-.69*wing-.12*philtrum),nasal*.94);
        n=normalize(lerp(n,geomN,.87*nasal));rough=lerp(rough,.49,nasal);
        ao=lerp(ao,max(ao,.84),nasal);shade=lerp(shade,max(.77,shade),nasal);
        shelter*=1-.86*nasal;
    }
    if(role9==19.0) {
        // Break up the baked band of white light above the left brow
        // and around the nose. Preserve the live key and iris highlights.
        float forehead=gauss11(float2((mx-31)/19,(my-27)/14));
        float nose=gauss11(float2(mx/18,(my+30)/16));
        float plane=face*saturate(forehead+nose+.52*cheek)*(1-eye);
        float pale=smoothstep(.41,.68,dot(d,float3(.24,.64,.12)));
        float3 pigment=clamp(diffuseMean,float3(.29,.15,.10),float3(.56,.345,.238));
        albedo=lerp(albedo,GammaToLinearSpace(pigment),plane*pale*.84);
        rough=lerp(rough,.52,plane*.81);
        n=normalize(lerp(n,geomN,.46*plane));
    }
    rough=clamp(rough,.19,.95);
    rough=sqrt(sqrt(`)
 .replace('    float oil=skin',`    // Surface response from the signed, welded neighbourhood of this mesh.
    float signedCurve=IN.surface.a*2.0-1.004;
    float recess=smoothstep(.09,.84,-signedCurve);
    float exposed=smoothstep(.17,.94,signedCurve);
    float edgeMetal=metal*exposed*(1.0-sheltered);
    float polishEdge=edgeMetal*(.36+.64*smoothstep(.28,.69,patina));
    float protection=1.0-.84*skin-.92*eye;
    float depthCut=recess*max(.08,protection);
    ao*=1.0-depthCut*(.17+.19*sheltered);
    albedo*=1.0+cloth*(.095*exposed-.18*recess)+.24*polishEdge;
    albedo=lerp(albedo,sqrt(albedo)*float3(.83,.82,.79),polishEdge*.29);
    rough+=.093*depthCut-.17*polishEdge;
    // Stable garment coordinates in metres. Derivatives retire the weave
    // before a thread becomes subpixel, retaining broad nap and oxide.
    float2 bolt19=vLocal.xy+vLocal.z*float2(.52,-.71);
    float footprint19=max(length(ddx(bolt19)),length(ddy(bolt19)));
    float2 pixel19=abs(ddx(bolt19))+abs(ddy(bolt19));
    float noiseSpan19=fwidth(patina);
    float cotton19=cloth*saturate(1-metal-skin-eye);
    float2 twill19=bolt19*float2(2050,2630);
    // Each weave/brush band is filtered by its own projected phase span.
    // Do not alias fine metal or thread patterns into broad flickering bands,
    // and retain coarse nap and oxide when only fine detail is unresolved.
    float crossVis19=1-smoothstep(1.2,3.141593,dot(pixel19,float2(2050,2630)));
    float diagonalVis19=1-smoothstep(1.2,3.141593,dot(pixel19,float2(1025,2630)));
    float thread19=sin(twill19.x)*sin(twill19.y)*crossVis19+.4*sin(.5*twill19.x+twill19.y)*diagonalVis19;
    float napVis19=1-smoothstep(1.2,3.141593,dot(pixel19,float2(194,216))+6*noiseSpan19);
    float nap19=sin(bolt19.y*216+2*sin(bolt19.x*97)+patina*6)*napVis19;
    float brushVis19=1-smoothstep(1.2,3.141593,dot(pixel19,float2(2740,203))+19*noiseSpan19);
    float brushed19=sin(2740*bolt19.x+203*bolt19.y+patina*19)*brushVis19;
    float weave19=cotton19*(.123*thread19+.043*nap19);
    float alloy19=metal*(1-eye)*(.085*brushed19+.15*(patina-.5));
    albedo*=1+weave19+alloy19;
    albedo=lerp(albedo,albedo*float3(.78,.87,.93),saturate(metal*recess*1.4));
    rough+=.093*cotton19*recess-.48*alloy19-.36*weave19;
    n=normalize(n+float3(weave19+alloy19,-weave19,.43*alloy19));
    // Keep cheek colour in shadow and a cooler, narrower oily highlight.
    float temple=flesh*(1.0-socketShade)*smoothstep(21.0,44.0,mx);
    albedo*=1.0+temple*float3(.075,-.038,-.062);
    float oil=skin`)
 .replace('    col=wounds10',`    // Dark roots and strands hold their color in backlight. Reduce the
    // diffuse contribution on steel to restore reflected contrast.
    float3 energy=lerp(float3(.58,.60,.67),float3(.97,.94,.91),smoothstep(-.30,.79,dot(geomN,l)));
    col*=lerp(1,energy,(1-eye)*(.62+.24*cloth+.12*skin));
    col*=1-.29*metal*(1-.65*exposed);
    float sheen=saturate(1-rough);
    float glintLine=exp2(-abs(reflected.x-.57*reflected.y+.28)*lerp(12,56,sheen));
    col+=metal*glintLine*ao*shade*(.26+.85*sheen)*float3(.88,.94,1);
    float rush=flush*skin*ao;
    col+=rush*pow(saturate(dot(n,normalize(view10+l))),105)*float3(.073,.058,.044);
    // Suppress baked highlights on the chin's underside. Locate
    // the jaw in bind space so the repair follows a turning head.
    if(role9==18.0||role9==11.0||role9==17.0||role9==19.0){
        float under=smoothstep(76,95,-my+.006*mx*mx)*(1-smoothstep(105,134,-my));
        float lower=under*(1-smoothstep(48,74,mx))*smoothstep(-94,-53,faceMM.z);
        float3 jaw=role9==18.0?float3(.274,.153,.091):role9==11.0?float3(.122,.060,.035):float3(.095,.041,.023);
        float3 bounce=jaw*(.38+.48*max(0,dot(geomN,l))+.27*shade);
        col=lerp(col,min(col,bounce+col*.09),lower);
        if(role9==18.0){
            // Blend both sides of the jaw's texture boundary into the
            // same soft submental shadow. Retain changes in venue light.
            float band=smoothstep(85,97,-my+.006*mx*mx)*(1-smoothstep(106,121,-my+.006*mx*mx));
            float fill=band*(1-smoothstep(33,56,mx))*smoothstep(-64,-28,faceMM.z);
            float3 indirectJaw=jaw*(.47+.16*shade+.14*saturate((my+112)/23));
            col=lerp(col,indirectJaw,.82*fill);
        }
    }
    col=wounds10`)
 .replace('    col=lerp(col,max(col,albedo*.35),eye)',`    // Separate the fighters from the scenery with a broad side key,
    // grazing reflections on bevels and warm light through thin tissue.
    float3 edgeLight=normalize(float3(-.81*sign(l.x),.51,-.33));
    float grazed=saturate(dot(n,edgeLight));
    float skySide=saturate(dot(n,normalize(float3(.39,.79,.48))));
    float coolStage=(_Venue==1.0||_Venue==2.0)?1.0:0.0;
    float3 border=lerp(float3(.46,.68,1.0),float3(1.0,.50,.21),coolStage);
    // Preserve material colour in shade while reducing fill on occluded planes.
    float sideLight=smoothstep(-.29,.77,dot(geomN,l));
    col*=lerp(.58,1.09,sideLight)+.039*skySide;
    col*=lerp(.69,1.0,shade)*lerp(1.0,ao,.42);
    col+=sqrt(albedo)*float3(.098,.033,.016)*skin*(1.0-shade)*ao;
    col+=border*grazed*grazed*ao*(.033+.33*sqrt(albedo)+.37*metal+.069*cloth);
    float3 reflected=reflect(-view10,n);
    float ribbon=reflected.y-.26+.37*reflected.x;
    float bandLight=exp2(-ribbon*ribbon/(.005+.08*rough*rough));
    float softbox=exp2(-pow(abs(reflected.x+.32*reflected.y+.44),2.0)/(.004+.056*rough*rough));
    col+=float3(.85,.92,1.0)*bandLight*(.105+.34*edgeMetal)*metal*ao;
    col+=float3(1,.82,.56)*softbox*metal*ao*(.55-.49*rough)*(.44+albedo);
    col*=1-.36*metal*smoothstep(.13,.43,abs(reflected.y+.15))*(1-shade*.66);
    col+=float3(.46,.096,.041)*through*(.19+.81*grazed)*(1.0-saturate(dot(geomN,l)));
    col+=float3(.027,.032,.038)*oil*pow(saturate(dot(n,normalize(l+view10))),37.0);
    // Absorb light below overhangs, leave a warm grazing response at the terminator.
    float wrappedShadow=1.0-smoothstep(-.25,.53,dot(n,l));
    col*=1-.29*wrappedShadow*(1-.33*skin);
    col*=1-sheltered*(.21+.26*cloth+.21*metal);
    col=relight12(col,albedo,n,l,view10,rough,skin,eye,metal,cloth,ao,shade,exposed,reflected,through);
    col=finish13(col,n,l,faceMM,albedo,skin,flesh,eye,metal,cloth,ao,shelter,shade,rough);
    col=lerp(col,max(col,albedo*.35),eye)`)
 .replace('      facialShine=keep*fine.b;',`      float2 scanUV=(faceMM.xy+float2(96,120))/192;
      float4 imprint=tex2Dlod(_ScanRelief,float4(scanUV,0,lod));
      float4 portrait=tex2Dlod(_PortraitMap,float4(.5*clamp(scanUV,.024,.976)+_PortraitTile.xy,0,lod));
      float exposed=keep*(1-smoothstep(53,68,mx))*smoothstep(-98,-80,my);
      if(role9==1)exposed*=smoothstep(-16,-7,my);
      float mouthProtect=smoothstep(3,12,length(float2(mx*.36,my+66)));
      float portraitMask=exposed*mouthProtect*(1-smoothstep(28,51,my));
      if(role9==3||role9==4||role9==5||role9==7||role9==8||role9==9||role9==12||role9==13||role9==16)
        portraitMask*=smoothstep(-49,-28,my);
      if(role9==3)portraitMask*=smoothstep(8,19,mx);
      float2 relief=clamp(imprint.rg-.502,-.18,.18);
      n=normalize(n+rotate10(frame,float3(clamp(portrait.rg-.502,-.145,.145),0))*(1.18*portraitMask));
      float variation=clamp(portrait.b-.502,-.2,.18);
      albedo*=1+portraitMask*(.88*variation+float3(.16,-.082,-.125)*(portrait.a-.502));
      rough=clamp(rough-.17*variation*portraitMask,.07,1);
      n=normalize(n+rotate10(frame,float3(relief.x,relief.y,0))*(1.38*exposed));
      float tone=clamp(imprint.b-.502,-.24,.24);
      albedo*=1+exposed*(.64*tone+float3(.08,-.053,-.066)*(imprint.a-.49));
      // Use band-limited scan color on flat areas where UV marks
      // were suppressed. Keep each character's skin hue.
      albedo*=1+portraitMask*(.44*variation+.18*tone);
      facialShine=keep*fine.b+.45*tone*exposed;`)
 .replace('    rough=clamp(rough,.19,.95);',`    costume21(role9,vLocal,bolt19,footprint19,cotton19,metal,skin,eye,face,exposed,recess,patina,d,diffuseMean,albedo,rough,n);
    rough=clamp(rough,.19,.95);`)
 .replace('    rough=sqrt(sqrt(rough*rough*rough*rough+variance));',`    // The earlier variance measured the base normal map before the skin,
    // cloth and metal detail layers. Retain that floor and account for
    // final normal variation without counting the same cone twice.
    float3 finishDx=ddx(n),finishDy=upDerivative(n);
    float finalVariance=clamp(.116*(dot(finishDx,finishDx)+dot(finishDy,finishDy)),0.0,.088);
    variance+=max(0.0,finalVariance-variance)*(1.0-saturate(eye));
    rough=sqrt(sqrt(rough*rough*rough*rough+variance));`)
 .replace('    col=wounds10',`    // Separate the moonlit and sunlit sides, grazing the cloth pile,
    // metal edge and the ears with the colour of the current set.
    float3 sun21=lerp(float3(1,.47,.16),float3(.27,.63,1),coolStage);
    float3 rim21=normalize(float3(_Venue==0?-1:1,.58,-.19));
    float edge21=pow(saturate(dot(n,rim21)),3)*ao*(1-eye);
    col+=edge21*sun21*(.095+.27*metal+.15*skin+.35*sqrt(albedo));
    col+=ao*shade*skin*pow(saturate(dot(n,normalize(l+view10))),36)*float3(.099,.071,.057);
    col+=saturate(dot(n,normalize(float3(-.46,.72,.48))))*ao*sqrt(albedo)*(.049+.066*cloth);
    col=wounds10`)
 .replace(/[ \t]+$/gm,'').replace(/\n{3,}/g,'\n\n')
// The authored Unity lighting and film camera work diverged from the
// browser conversion. Keep those changes in a reviewable unified diff.
// Verify every original line in each hunk before touching the live shader.
// This is deliberately strict: rebase the patch after source reordering.
function applyLighting(source){
 const lines=source.split('\n'),out=[]
 const patch=read('unity/WindowsSurface.patch').trimEnd().split('\n')
 assert.equal(patch[0],'--- a/WindowsSurface.cginc')
 assert.equal(patch[1],'+++ b/WindowsSurface.cginc')
 let cursor=0,i=2
 while(i<patch.length){
  const header=/^@@ -(\d+),(\d+) \+(\d+),(\d+) @@/.exec(patch[i++])
  assert(header,'Invalid Windows lighting patch header')
  const [,a,count,b,size]=header.map(Number)
  assert(a>cursor && a<=lines.length,'Overlapping lighting patch')
  out.push(...lines.slice(cursor,a-1))
  assert.equal(out.length,b-1)
  cursor=a-1
  while(i<patch.length&&!patch[i].startsWith('@@ ')){
   const row=patch[i++],op=row[0]||' ',code=row.slice(1)
   assert(' +-'.includes(op),'Invalid Windows lighting patch operation')
   if(op!=='+')assert.equal(lines[cursor++],code,'Rebase WindowsSurface.patch at source line '+cursor)
   if(op!=='-')out.push(code)
  }
  assert.equal(cursor,a+count-1)
  assert.equal(out.length,b+size-1)
 }
 return out.concat(lines.slice(cursor)).join('\n')
}
const output=applyLighting(translated)
if(process.argv.includes('--check'))assert.equal(fs.readFileSync(file,'utf8').replace(/\r/g,''),output)
else fs.writeFileSync(file,output)
