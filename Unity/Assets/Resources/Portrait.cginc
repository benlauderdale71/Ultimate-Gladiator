// Millimetre masks in each model's measured eye frame. Keep pigmentation,
// scars and irises in the source maps. Fade subpixel detail before it shimmers.
float2 _FocusOffset;
float4 _ExpressionPulse; // breath, exhalation, attention, impact
float3 _WearZones;

float falloff2(float2 p){return exp2(-dot(p,p));}

// Pigment is already supplied by the scan. Model the thin capillary layer
// between iris and lid and the changing shade cast by the descending lid.
// All distances are measured in the registered eye plane, in millimetres.
float3 lidTransmission(float2 p,float2 gaze,float top,float pixel,float visible){
    float radius=length(p-gaze);
    float outer=smoothstep(5.1,6.6,radius);
    float corner=smoothstep(7.4,14,abs(p.x))*outer;
    float gap=max(0,top-p.y);
    float cast=exp2(-gap*gap/(3.7+pixel*pixel));
    float thin=1-smoothstep(1.25,3.3,pixel);
    float2 q=p-gaze;
    float rim=exp2(-2.6*(radius-5.3)*(radius-5.3));
    float arc=atan2(q.y,q.x+.0001);
    // Filter radial detail by the projected arc length of a single spoke.
    float spokes=sin(arc*15.0+radius*2.2)*(1-smoothstep(.13,.48,2.39*pixel/max(radius,1)));
    float filaments=.79*spokes+.35*sin(arc*7.0-radius*.81)*(1-smoothstep(.16,.5,1.11*pixel/max(radius,1)));
    float iris=smoothstep(1.7,2.7,radius)*(1-smoothstep(4.6,5.4,radius));
    float sunlitIris=smoothstep(.4,4.9,-q.y)*iris;
    float pupil=1-smoothstep(1.42,2.57,radius);
    // Broken collarette inside the iris. Fade its fine lobes separately
    // from the larger limbal shadow so they do not pulse as the head turns.
    float ring=radius-3.42-.22*spokes;
    float collarette=exp2(-6.7*ring*ring)*(1-smoothstep(.22,.84,pixel));
    float film=exp2(-1.33*(abs(p.x)-9.1)*(abs(p.x)-9.1))*outer;
    float redness=film*(1-smoothstep(.57,1.54,pixel));
    // Along the curved edge of the cornea the iris darkens before the
    // sclera. Integrate over the pixel width so the edge does not crawl.
    float limbus=radius-5.18;
    float blur=1+pixel*pixel*1.12;
    float ringShade=exp2(-5.3*limbus*limbus/blur)*rsqrt(blur);
    // A wet lower iris receives reflected light from the cheek. Keep
    // this diffuse return separate from the moving window highlights.
    float lower=iris*smoothstep(.25,4.65,-q.y)*(1-cast);
    return 1+visible*(thin*(iris*filaments*.15-rim*.16)
          -.17*ringShade*thin+lower*float3(.051,.044,.031)
          +collarette*float3(.114,.086,.051)-redness*float3(.019,.11,.13)
          +sunlitIris*float3(.114,.095,.066)-.129*pupil
          -outer*float3(.061,.081,.09)-corner*float3(.061,.177,.154)
          -cast*float3(.263,.278,.291));
}

// Resolve the orbital shelf, malar fat pad, masseter and chin independently.
// Compression shifts the cheek up and changes the lower lid slope. Broad
// variation follows the head when it moves across the light. Mask away
// painted irises and hair before changing the facial planes.
void facialPlanes(Frame10 f,float3 mm,float seed,float tissue,float effort,float blink,
                  inout float3 albedo,inout float3 n,inout float rough){
    float w=tissue*(1-smoothstep(.0037,.0105,f.pixel));
    [branch] if(w<.006)return;
    float side=mm.x<0?-1:1;
    float x=abs(mm.x),y=mm.y;
    float tighten=saturate(.54*effort+.16*blink+.26*_ExpressionPulse.z+.19*_ExpressionPulse.y+.29*_ExpressionPulse.w);
    float asymmetry=.74*sin(7*seed+side*1.9);
    float malarY=y+24.5-2.3*tighten+asymmetry;
    float malarX=x-39.5-1.6*sin(13*seed);
    float cheek=falloff2(float2(malarX/20,malarY/15));
    float chin=falloff2(float2(x/19,(y+80)/12));
    float jaw=falloff2(float2((x-52)/13,(y+58)/23));
    float temple=falloff2(float2((x-58)/12,(y-7)/19));
    float arch=y-13+.009*(x-34)*(x-34)+2.7*tighten;
    float brow=falloff2(float2((x-29)/18,arch/6.1));
    float arc=y+7.2-.015*(x-32)*(x-32)-1.26*tighten;
    float orbital=falloff2(float2((x-32)/13,arc/3.25));
    float bridge=falloff2(float2(x/9,(y+15)/24));
    float plane=smoothstep(4.6,10,length(float2(.46*(x-32),y)));
    float2 xy=cheek*float2(.0052*malarX,.0074*malarY);
    xy+=float2(.0053*x*chin+.007*(x-52)*jaw*(.3+tighten)+.009*x*bridge,
               .0088*(y+80)*chin+.024*arch*brow+.034*orbital*arc);
    xy.x*=side;
    n=normalize(n+rotate10(f,float3(xy,0))*(w*plane));
    albedo*=1+w*plane*(cheek*float3(.039,-.009,-.02)*(1+.54*tighten)
        -.082*temple-.07*orbital+.029*brow);
    rough+=w*(.044*jaw+.025*temple-.031*cheek-.042*bridge);

    // The fold below the cheek runs from the alar wing towards the
    // corner of the mouth. Move the upper end slightly with exertion.
    // Derive opposing slopes for the raised and recessed edges so the
    // line changes value as the face turns through the light.
    float faceLOD=w*smoothstep(-49,-20,mm.z);
    float wing=13.7-.52*(y+34)+asymmetry+.9*tighten;
    float foldX=x-wing;
    float crease=falloff2(float2(foldX/3.35,(y+47)/14));
    float pad=falloff2(float2((foldX-6.8)/7.6,(y+49)/15));
    float philtrum=falloff2(float2(x/3.8,(y+43.8)/6));
    float lowerLip=falloff2(float2(x/15,(y+58.3+asymmetry)/3.5));
    float lipShadow=falloff2(float2(x/15,(y+65.5)/3.65));
    float upperSocket=falloff2(float2((x-32)/14.7,(y-5.8+.015*(x-32)*(x-32))/3.9));
    float chinPlane=falloff2(float2(x/26,(y+90-.004*x*x)/10));
    float slope=.016*pad*(foldX-6.8)-(.037+.02*tighten)*crease*foldX-.021*philtrum*x;
    float2 facialSlope=float2(side*slope,.42*slope+.032*(y+58.3)*lowerLip-.041*(y+65.5)*lipShadow);
    n=normalize(n+rotate10(f,float3(facialSlope,0))*faceLOD);
    albedo*=1+faceLOD*(.069*pad-.12*crease-.074*philtrum-.087*lipShadow-.142*upperSocket
             -.127*chinPlane+lowerLip*float3(.057,-.064,-.056));
    rough+=faceLOD*(.057*crease-.102*lowerLip-.022*pad+.041*chinPlane);
    // Thin vessels in the inner canthus, cheek pads and the wings of the
    // nose respond to exertion. Fade the tiny folds below their footprint.
    float lid=falloff2(float2((x-21.5)/4.7,(y+1.3)/2.6));
    float ala=falloff2(float2((x-13)/5.6,(y+33)/7.4));
    float flush=faceLOD*(.54*cheek+.38*ala+.26*lowerLip)*tighten;
    albedo*=1+flush*float3(.133,-.056,-.087)+faceLOD*lid*float3(.096,-.113,-.137);
    float creaseY=y-25.4+.005*x*x+1.7*sin(.14*x+seed*9)+2.8*tighten;
    float crows=y+1.2+.22*(x-48)*side;
    float lines=falloff2(float2(x/31,creaseY/1.15));
    float fine=falloff2(float2((x-51)/6.1,crows/1.08));
    float detail=faceLOD*(1-smoothstep(.00055,.0023,f.pixel))*(.34+.51*tighten);
    n=normalize(n+rotate10(f,float3(side*fine*crows*.061,-.112*lines*creaseY-.083*fine*crows,0))*detail);
    // Compression on the chewing side bunches the masseter and lifts the
    // corner of the mouth. Filter the narrow vermilion edge separately.
    float bite=tighten*(.77+.21*side*sin(seed*6.283185));
    float hinge=falloff2(float2((x-45.4)/13.8,(y+56.1-2.1*bite)/16.4));
    float commissure=falloff2(float2((x-20.3)/4.6,(y+56.6-1.7*bite)/3.5));
    float seamY=y+55.1-.0048*x*x+.81*sin(x*.38+seed*.34)-1.1*bite;
    float lipJoin=exp2(-.84*seamY*seamY)*(1-smoothstep(12,24,x));
    float furrow=falloff2(float2((x-6.7-.076*y)/1.73,(y-15)/9));
    float tissueFine=faceLOD*(1-smoothstep(.0009,.0034,f.pixel));
    // The upper lid, outside brow and lower lid move at different rates
    // in a wince. Resolve the broad compression even when the fine lines
    // have fallen below the sampling footprint. Keep the iris uncovered.
    float brace=saturate(.54*tighten+.52*_ExpressionPulse.w+.29*blink);
    float bagY=arc+5.2-1.46*brace+.47*asymmetry;
    float bag=falloff2(float2((x-36)/14.5,bagY/4.9));
    float tailY=y-4.7-.31*(x-49)+2.5*brace;
    float hoodFold=falloff2(float2((x-49)/8.8,tailY/3.9));
    float squint=faceLOD*plane*(.38+.62*brace);
    float2 eyeRidge=float2(.021*side*(x-36)*bag,.032*bagY*bag-.051*tailY*hoodFold);
    n=normalize(n+rotate10(f,float3(eyeRidge,0))*squint);
    albedo*=1-squint*(float3(.086,.113,.098)*bag+.145*hoodFold);
    rough+=squint*(.048*bag-.037*hoodFold);
    albedo*=1+faceLOD*(.051*bite*hinge-.17*commissure)-tissueFine*(.19*lipJoin+.124*bite*furrow);
    // Resolve the small ridge above the nostril and a softer opposing
    // plane along the jaw. Both remain attached to the actor's eye frame.
    float nasalWing=x-11.2+.4*(y+33)+.47*asymmetry-.84*bite;
    float noseFold=falloff2(float2(nasalWing/2.13,(y+33)/5.7));
    float chinDimple=falloff2(float2((x+asymmetry)/7.8,(y+70)/4.2));
    float exertion=tissueFine*(.49+.51*bite);
    albedo*=1-exertion*(.13*noseFold+.066*chinDimple);
    float2 cheekLoad=float2(side*.006*(x-45.4),.005*(y+56.1))*hinge*bite;
    float2 mouthLoad=float2(-.064*side*(x-6.7-.076*y)*furrow*bite,-.118*seamY*lipJoin);
    float2 lipBase=float2(-.08*side*nasalWing*noseFold,-.026*(y+70)*chinDimple);
    n=normalize(n+rotate10(f,float3(faceLOD*cheekLoad+tissueFine*mouthLoad+exertion*lipBase,0)));
    // Local movement in the registered eye frame. The far lid catches
    // the key while the near eyelid folds, before the cheeks release.
    float breath=_ExpressionPulse.x;
    float purse=_ExpressionPulse.y;
    float sidePull=side*sin(seed*6.283185+1.73);
    float lidY=y-5.1+.019*(x-32)*(x-32)+2.2*tighten+3.8*blink;
    float hood=falloff2(float2((x-32)/13.5,lidY/2.3));
    float nostrilY=y+34+.18*(x-10)+.51*breath;
    float cavity=falloff2(float2((x-9.3-.48*breath)/4.6,nostrilY/1.95));
    float sealY=seamY+.71*purse+.58*sidePull*tighten;
    float aperture=exp2(-sealY*sealY/(.89+1.42*purse))*(1-smoothstep(7,19,x));
    float lower=falloff2(float2(x/14,(sealY+3.7)/2.6));
    float2 planeShift=float2(side*.061*(x-9)*cavity,-.058*lidY*hood+.103*nostrilY*cavity-.056*sealY*aperture);
    n=normalize(n+rotate10(f,float3(planeShift,0))*tissueFine);
    albedo*=1-tissueFine*(.115*hood+.21*cavity+.24*purse*aperture);
    albedo*=1+faceLOD*lower*float3(.036,-.010,-.017);
    rough-=tissueFine*(lower*.049+hood*.022);
    // Model the plane break below the cheekbone, the side wall of
    // the nose and the lower orbit in the same metric head frame as
    // the eyes. The far cheek compresses as the mouth pulls sideways.
    float cheekY=y+38.0-.37*(x-36)-2.2*sidePull*tighten;
    float hollow=falloff2(float2((x-43)/16.5,cheekY/9.4));
    float wallX=x-7.4+.16*(y+18);
    float noseSide=falloff2(float2(wallX/4.8,(y+18)/14.5));
    float socketY=y+10.6+.21*(x-29)-1.9*tighten;
    float trough=falloff2(float2((x-26)/10.4,socketY/3.7));
    float2 relief=float2(side*(.114*noseSide+.0039*cheekY*hollow),
                       -.012*cheekY*hollow-.043*socketY*trough);
    n=normalize(n+rotate10(f,float3(relief,0))*faceLOD);
    albedo*=1-faceLOD*(hollow*float3(.108,.136,.134)+.089*noseSide+
                     trough*float3(.123,.158,.136));
    // The moist centre of the lower lip and nose stay distinct from
    // the rougher cheek hollow under a moving key. Keep this broad
    // enough to survive the transition to the medium camera.
    rough+=faceLOD*(.062*hollow+.038*trough-.058*lower-.033*noseSide);
    float film=faceLOD*(.36*bridge+.29*ala+.24*chin+.28*malarX*malarX*.002*cheek);
    rough=clamp(rough-.13*film*(.3+tighten)+.042*detail*(lines+fine),.24,.92);
}

// Scatter a little more red across the diffuse terminator than blue.
// The coarse surface supplies the broad lobe and its fine normal the oil
// highlight. Replacing stacked highlights avoids a waxy additive veil.
float3 skinReturn(float3 c,float3 baseN,float3 fineN,float3 lamp,float rough,
                  float weight,float ao,float shade,float effort,float thin){
    [branch] if(weight<.003)return 0;
    float diffuse=dot(baseN,lamp);
    float nv=saturate(dot(baseN,view10));
    float back=saturate(.19-diffuse);
    float edge=1-nv;
    float3 root=sqrt(max(.0001,c));
    float3 scatter=root*float3(.113,.042,.018)*exp2(-8.1*diffuse*diffuse);
    scatter+=root*float3(.106,.034,.015)*back*edge*thin;
    float3 halfRay=lamp+view10;
    halfRay*=rsqrt(max(.00001,dot(halfRay,halfRay)));
    float oily=saturate(.45+effort*.38+( .45-rough)*1.4);
    float nh=saturate(dot(fineN,halfRay));
    float shine=pow(nh,lerp(81,172,oily))*(.036+.049*oily);
    float soft=pow(saturate(dot(baseN,halfRay)),28)*.022;
    float3 film=(shine+soft)*float3(1,.94,.89)*smoothstep(-.04,.34,diffuse);
    // Scattered skylight varies slowly over a face. Lift deep tissue
    // shadows in proportion to pigment so the nose and mouth retain
    // their local contrast on darker complexions.
    float darkness=1-smoothstep(.038,.196,dot(c,float3(.213,.715,.072)));
    float upward=saturate(.5+.5*dot(baseN,worldAxis(float3(0,1,0))));
    float3 diffuseSky=lerp(float3(.038,.027,.024),float3(.096,.107,.146),upward);
    float3 fill=root*diffuseSky*darkness*(.43+.57*saturate(.51-diffuse));
    // Keep a cool diffuse sky return and a narrower warm terminator.
    // Thin tissue transmits more at grazing incidence. Reduce the white
    // second highlight on broader cheeks and forearms.
    float horizon=saturate(1-abs(diffuse)*1.56);
    float3 transmitted=root*float3(.061,.014,.008)*thin*horizon*edge;
    float3 bleeding=scatter*(.34+.58*shade)+fill+transmitted;
    // Broad tissue diffusion should follow the underlying body rather than
    // a pore's changing normal. Constrain the warm return to thin edges.
    float edgeBlood=saturate(thin)*edge*edge*smoothstep(-.16,.72,-diffuse);
    bleeding+=root*edgeBlood*float3(.081,.021,.011)*(.71+.29*saturate(effort));
    float fresnel=edge*edge;
    float broad=saturate(dot(baseN,halfRay));
    float ridge=broad*broad;
    ridge*=ridge;
    ridge*=ridge;
    float filmWidth=ridge*ridge*(1-ridge);
    film=film*(.60+.26*oily)+float3(.93,.95,1)*filmWidth*
         (.049+.063*oily+.084*fresnel)*saturate(diffuse+.17);
    return weight*(ao*film*shade+sqrt(saturate(ao))*bleeding);
}

// Approximate pixel integration of a millimetre-scale Gaussian eye highlight.
// The footprint is supplied by the caller before its material branches.
float corneaGlint(float2 position,float2 width,float2 dx,float2 dy){
    float2 variance=(dx*dx+dy*dy)/12;
    float2 broad=1+1.38629436*width*width*variance;
    float2 q=position*width;
    return exp2(-dot(q*q,1/broad))*rsqrt(broad.x*broad.y);
}

// A small rectangular source reflected on the curved cornea. The key
// travels over the iris with gaze and camera angle, the softer fill
// occupies the opposite quadrant of the visible eye.
float windowReflection(float2 p,float2 gaze,float2 dx,float2 dy){
    float3 light=key10();
    float3 halfRay=light+view10;
    halfRay*=rsqrt(max(.0001,dot(halfRay,halfRay)));
    float2 baseP=p-.54*gaze;
    float2 offset=baseP-halfRay.xy*5.7;
    float glint=corneaGlint(offset,float2(1.16,1.77),dx,dy);
    float span=corneaGlint(offset+float2(0,.43),float2(.54,1.39),dx,dy);
    // Avoid teleporting the reflected fill by 6.5 mm when the key
    // crosses the centre line in a camera move.
    float2 secondary=baseP+float2(3.25*clamp(4*light.x,-1,1),-1.16);
    float bounce=corneaGlint(secondary,float2(1.64,1.93),dx,dy);
    return .85*glint+.15*span+.22*bounce;
}

void cornea(float2 p,float2 st,float2 ds,float2 dt,float2 dxMM,float2 dyMM,
            float safe,float aperture,float density,inout float3 dye,inout float highlight){
    float visible=aperture*density*safe;
    float radius=length(p-_FocusOffset);
    float2 source=st-(ds*(dyMM.y*_FocusOffset.x-dyMM.x*_FocusOffset.y)
                      +dt*(dxMM.x*_FocusOffset.y-dxMM.y*_FocusOffset.x))
                      *sign(dxMM.x*dyMM.y-dxMM.y*dyMM.x)/max(.001,abs(dxMM.x*dyMM.y-dxMM.y*dyMM.x));
    // The gaze reprojection can leave the painted image near a UV border.
    // Use its actual gradient footprint to contain the sample and fade only
    // the displaced colour when that footprint would cross the atlas edge.
    float2 footprint=max(float2(.0005,.0005),abs(ds)+abs(dt));
    float2 margin=min(float2(.24,.24),.5*footprint);
    float2 edge=min(source-margin,1-margin-source)/footprint;
    float valid=smoothstep(0,1,min(edge.x,edge.y));
    float2 safeSource=clamp(source,margin,1-margin);
    float3 shifted=LinearToGammaSpace(tex2Dgrad(_MainTex,flipUV(safeSource),ds*float2(1,-1),dt*float2(1,-1)).rgb);
    float iris=1-smoothstep(4.4,7.0,radius);
    dye=lerp(dye,shifted,visible*valid*(1-smoothstep(5,10,radius)));
    float limbus=1-smoothstep(.2,1.12,abs(radius-5.25));
    float upper=smoothstep(.2,4.6,p.y);
    dye*=1-visible*(.14*limbus+.18*upper+.095*(1-iris));
    // Move the reflection with the key light, separately from the gaze.
    float reflection=windowReflection(p,_FocusOffset,dxMM,dyMM);
    // The tear-line bends in the eye frame; include its own local gradient.
    float2 tearDx=float2(dxMM.x,dxMM.y-.03*p.x*dxMM.x);
    float2 tearDy=float2(dyMM.x,dyMM.y-.03*p.x*dyMM.x);
    float meniscus=corneaGlint(float2(p.x,p.y+3.93-.015*p.x*p.x),float2(.096,2.64),tearDx,tearDy);
    highlight=lerp(highlight,aperture*density*(reflection*.87+meniscus*.24),safe);
}

void skinDetail(Frame10 frame,float3 local,float3 faceMM,float seed,float flesh,
                float skin,float exertion,inout float3 color,inout float3 n,inout float roughness){
    [branch] if(skin<.002)return;
    float nearDetail=1-smoothstep(.0011,.005,frame.pixel);
    float x=abs(faceMM.x),y=faceMM.y;
    float orbit=falloff2(float2((x-32)*.061,(y+10)*.165));
    float cheek=falloff2(float2((x-46)*.047,(y+28)*.053));
    float bridge=falloff2(float2(x*.086,(y+12)*.033));
    float forehead=falloff2(float2(x*.026,(y-26)*.059));
    float redness=cheek*.44+bridge*.17+orbit*.21;
    color*=1+flesh*(redness*float3(.088,-.082,-.067)-orbit*float3(.075,.098,.079));
    roughness+=flesh*(.049*orbit-.064*bridge-.041*forehead);
    // Medium shots must keep the broad circulation map after pores have
    // faded. The same material coordinates stay attached to the animated
    // skin rather than to the moving camera or a texture island.
    float midDetail=1-smoothstep(.004,.011,frame.pixel);
    [branch] if(midDetail<.002)return;
    float mottling=grain3(local*38.7+seed*17.2)-.5;
    float capillary=saturate(.54+cheek*.39+bridge*.24+forehead*.12);
    float variation=skin*midDetail*mottling;
    color*=1+variation*float3(.153,.223,.255)*capillary;
    roughness+=variation*.081;
    [branch] if(nearDetail<.002)return;
    // Complexion mottling and fine stipple have different cell sizes.
    // Average the unresolved band toward zero independently so broad
    // colour variation survives after the fine pore-sized noise retires.
    float footprint=length(frame.dx)+length(frame.dy);
    float blotchKeep=1-smoothstep(.5,1.35,footprint*143);
    float stippleKeep=1-smoothstep(.5,1.35,footprint*351);
    float blotch=0,stipple=0;
    [branch] if(blotchKeep>0)blotch=(grain3(local*143+seed*39)-.5)*blotchKeep;
    [branch] if(stippleKeep>0)stipple=(grain3(local*351+seed*61)-.5)*stippleKeep;
    float strength=nearDetail*skin;
    color*=1+strength*(blotch*float3(.107,.163,.157)+stipple*.083);
    roughness+=strength*(.092*stipple+.065*blotch);
    // Moisture gathers in discrete patches above the cheeks and along
    // the nose before moving into the forehead under exertion.
    float film=saturate(stipple*.84+blotch*.47+.26);
    float damp=nearDetail*flesh*exertion*film*(.58*cheek+.86*forehead+.75*bridge);
    // Break up the broad forehead highlight with the already filtered
    // local pore field. Keep shading stable as detail fades to zero.
    float sebaceous=flesh*(.56*bridge+.32*forehead);
    roughness+=sebaceous*nearDetail*(.056*stipple-.022*blotch-.013);
    color*=1-.079*damp;
    roughness-=.12*damp;
    // Creases follow the lower orbital arc and gather toward the brow in effort.
    float q=y+9.7-.014*(x-32)*(x-32)+1.68*blotch;
    float fold=exp2(-q*q*.51)*orbit;
    float tension=x-(6.1+.081*y+1.3*stipple);
    float brow=exp2(-tension*tension*.33)*falloff2(float2(x*.056,(y-14)*.074))*exertion;
    float micro=nearDetail*flesh;
    color*=1-micro*(.13*fold+.16*brow);
    n=normalize(n+rotate10(frame,float3(brow*tension*sign(faceMM.x),fold*q,0))*(.14*micro));
}

void garmentDetail(Frame10 frame,float3 local,float3 dxView,float3 dyView,
                   float cloth,float metal,float sheltered,inout float3 color,inout float roughness,inout float3 n){
    float lod=1-smoothstep(.002,.009,frame.pixel);
    [branch] if(lod<.002||cloth+metal<.03)return;
    // Compare projected and rest-space areas to pick out folds under load.
    float area=length(cross(dxView,dyView))/max(1e-10,length(cross(frame.dx,frame.dy)));
    float gathered=saturate((1-area)*2.2);
    float warp=grain3(local*float3(48,94,48))-.5;
    float fleck=grain3(local*float3(198,204,177))-.5;
    float fibre=cloth*lod;
    // Drape follows the bind direction of each sleeve or trouser leg. Resolve
    // broad compression at joints before the much finer individual threads.
    float arm=smoothstep(.215,.345,abs(local.x))*smoothstep(.93,1.19,local.y);
    float lane=lerp(local.y,abs(local.x),arm);
    float crosswise=lerp(local.x,local.y,arm)+.34*local.z;
    float joint=lerp(abs(local.y-.481),abs(abs(local.x)-.42),arm);
    float bunch=exp2(-79*joint*joint);
    float phase=lane*206+crosswise*33+1.7*sin(38*crosswise)+.87*warp;
    float seam=sin(phase);
    float crease=fibre*gathered*(.35+.65*bunch);
    // Distinguish taut cloth from slack cloth. A crease at a loaded joint
    // has a staggered shoulder and a narrower, darker side, which move in
    // and out as the measured projected area changes.
    float taut=fibre*saturate((area-1)*1.55);
    float widePhase=lane*92+crosswise*31+sin(27*crosswise)+.54*warp;
    float wave=sin(widePhase);
    float shoulder=wave*(1-.43*abs(wave));
    float pleat=crease*(.43+.57*bunch);
    color*=1+pleat*(.19*shoulder-.105*max(0,-wave))+.055*taut;
    roughness+=.048*pleat-.063*taut;
    float warpLOD=1-smoothstep(.00058,.0024,frame.pixel);
    float bias=sin(1459*lane+251*crosswise);
    float twill=sin(crosswise*1793+1.63*bias);
    float crimp=.42*bias+.58*twill;
    float3 along=float3(arm*sign(local.x),1-arm,.114);
    float3 thread=float3(twill,bias,-.35*crimp)*(.043*fibre*warpLOD);
    color*=1+fibre*(.11*warp+.061*fleck+.075*crimp*warpLOD)-.127*crease*seam*seam;
    n=normalize(n+rotate10(frame,along*(.159*crease*cos(phase)+.19*pleat*cos(widePhase))+thread));
    roughness+=.039*crease*(.32-seam)+.043*fibre*warpLOD*crimp;
    float polish=metal*lod*(1-sheltered);
    float burnish=sin(911*lane+39*crosswise+1.2*warp)*warpLOD;
    color*=1+polish*(.07*warp+.085*fleck+.045*burnish)-.104*metal*lod*saturate(sheltered);
    roughness=clamp(roughness+.052*fibre*warp+polish*(.091*fleck-.043-.032*burnish),.18,.96);
}
