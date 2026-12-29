#ifndef GLADIATORS_UHD_FINISH
#define GLADIATORS_UHD_FINISH
float _DetailUHD;
// The weave and pores live in the unposed mesh, in metres. Reduce detail
// independently in each direction before it falls below the pixel grid.
void surfaceUHD(float3 rest,float3 flatNormal,float3 tangent,float skin,float fabric,float steel,
                inout float3 pigment,inout float rough,inout float3 n){
    float3 ds=ddx(rest),dt=ddy(rest);
    float footprint=max(length(ds),length(dt));
    // Bind-space accents, continuous across UV seams and mirrored panels.
    // Use separate scales for thread pairs, cloth slubs and larger creases.
    float2 twillUV=rest.xy+rest.z*float2(-.46,.821);
    float2 picks=float2(dot(twillUV,float2(361,278)),dot(twillUV,float2(-236,303)));
    float2 pickFade=1-smoothstep(.16,.46,fwidth(picks));
    float coarseFade=1-smoothstep(.0021,.009,footprint);
    float poreWeight=1-smoothstep(.00062,.00235,footprint);
    float clothWeight=1-smoothstep(.0013,.0044,footprint);
    float3 tu=tangent-flatNormal*dot(tangent,flatNormal);
    tu*=rsqrt(max(1e-6,dot(tu,tu)));
    float3 tv=cross(flatNormal,tu);
    float2 plane=rest.xy+rest.z*float2(.673,-.42);
    float2 wave=mul(float2x2(.842,.539,-.539,.842),plane)*float2(218,275);
    float2 fade=1-smoothstep(.21,.49,fwidth(wave));
    float spread=dot(ddx(n),ddx(n))+dot(ddy(n),ddy(n));
    [branch] if(_DetailUHD<.01)return;
    float meso=grain3(rest*float3(128,87,90))-.5;
    // Derivatives above remain unconditional. Skip a noise octave only when
    // every coefficient that uses it is zero on this particular surface.
    float pores=0,grain=0;
    [branch] if(skin*poreWeight!=0)pores=grain3(rest*473.5+float3(3,19,71))-.5;
    [branch] if(fabric*clothWeight!=0 || skin*poreWeight!=0)
        grain=grain3(rest*float3(590,454,664))-.5;
    // A diagonal rib shifts with the weft. Attenuate the cross term
    // before it can generate beat patterns in moving camera shots.
    float2 ribs=sin(picks*6.283185+float2(2.7,-2.1)*meso)*pickFade;
    float slub=(.63*ribs.x-.37*ribs.y)*clothWeight;
    float2 thread=sin(wave*6.283185+meso*1.75)*fade;
    float warp=(thread.x+.38*thread.y)*(1-.34*thread.y);
    float pit=smoothstep(.097,.346,pores)*poreWeight;
    float warm=skin*(.083*meso+.074*poreWeight*grain);
    // Tool lines follow the direction of the brushed metal. Vary the
    // lengths of broken threads and pores at a second physical scale.
    float polish=0,brushing=0,oxidation=0;
    [branch] if(steel!=0){
        oxidation=grain3(rest*float3(42,38,31))-.5;
        [branch] if(clothWeight!=0){
            polish=steel*clothWeight*(grain3(rest*float3(73,394,216))-.5);
            brushing=grain3(rest*float3(21,338,83)+4.7)-.5;
        }
    }
    float fleck=smoothstep(.24,.46,brushing+.31*meso)*steel*clothWeight;
    float tint=0;
    [branch] if(fabric!=0 || skin!=0)tint=grain3(rest*float3(23,26,30)+.631)-.5;
    pigment*=1+_DetailUHD*(skin*tint*float3(.087,.044,.034)
        +fabric*(.084*tint+.064*meso*thread.x)+steel*oxidation*float3(.11,.069,.028)-.095*fleck);
    rough+=_DetailUHD*(.091*fleck+.062*steel*oxidation-.041*tint*skin);
    // Dirt lodges at rough cuffs and the lower boot. Limit the response
    // to recesses in the material so a clean raised toe can still shine.
    float foot=1-smoothstep(.06,.34,rest.y);
    float lower=1-smoothstep(.15,.84,rest.y);
    float top=smoothstep(1.32,1.64,rest.y);
    float darkPit=smoothstep(.04,.35,-meso);
    float dry=saturate(fabric+.46*steel)*(1-skin);
    float grit=(.36*lower+.64*foot)*dry*(.34+.66*darkPit);
    float grainBand=meso*coarseFade;
    float nap=saturate(fabric)*(1-steel)*(1-skin);
    float lead=steel*(1-skin);
    float scuff=(.21*meso+.37*brushing)*clothWeight;
    float lap=lead*smoothstep(.06,.34,scuff);
    float3 stain=lerp(float3(.068,.044,.026),float3(.147,.099,.058),.5+tint);
    pigment=lerp(pigment,stain,grit*.23*_DetailUHD);
    // Uncorrelated melanin and blood variation, with fewer large
    // variations on the face. Preserve the underlying complexion.
    float3 variation=skin*(float3(.137,.077,.054)*tint+
                     float3(.129,.038,.016)*grainBand*(1-.39*top));
    variation+=nap*(.144*grainBand+.091*slub+.082*warp+.13*tint);
    variation+=lead*(.26*scuff+oxidation*float3(.185,.092,.041));
    pigment*=1+_DetailUHD*variation;
    pigment+=_DetailUHD*lap*float3(.074,.067,.055);
    rough+=_DetailUHD*(.067*grit-.116*lap+.038*slub*nap+.064*skin*pit);
    float2 slope=float2(0,0);
    slope+=skin*float2(.154*grain-.081*pores,.143*pores)*poreWeight;
    slope+=fabric*(.062*thread+.078*float2(grain,meso)*clothWeight);
    slope+=steel*float2(.019*meso,.104*polish+.054*brushing*clothWeight);
    // Increase the resolved slope in the fine bands without sharpening
    // the silhouette. Mask subpixel features independently at distance.
    slope+=skin*float2(.11*grain-.062*pores,.104*pores)*poreWeight;
    slope+=nap*(.054*thread+.056*ribs*clothWeight+.039*float2(-grainBand,grainBand));
    slope+=lead*float2(.038*grainBand,.082*polish+.048*brushing*clothWeight);
    // Folds, compressed stitching and rolled metal are visible farther
    // out than individual fibres. Filter the lobes in object space so
    // camera motion cannot pull a thread through the material.
    float2 ridgePhase=float2(dot(twillUV,float2(67,-82)),dot(twillUV,float2(137,61)));
    float2 ridgeWeight=1-smoothstep(.17,.47,fwidth(ridgePhase));
    float2 threads=sin(6.283185*ridgePhase+float2(3.6,-4.2)*meso+2.1*tint)*ridgeWeight;
    float rib=threads.x*threads.y;
    float fuzz=nap*coarseFade;
    float groove=saturate(.5-.5*threads.x)*saturate(.55-meso);
    float wearLine=smoothstep(.22,.48,brushing+.26*threads.y)*lead*coarseFade;
    float abrasion=saturate(.25+.62*lower+.38*foot);
    float microPit=pit*smoothstep(-.29,.22,grain);
    float surfaceWarm=skin*coarseFade*clamp(tint+.36*meso,-.44,.44);
    // Melanin and local blood flow affect colour differently. Avoid
    // greying the shadows of highly pigmented skin.
    float3 circulation=float3(.146,-.048,-.071)*surfaceWarm;
    circulation+=skin*poreWeight*float3(.045,.016,-.007)*(grain-.9*microPit);
    float threadTone=fuzz*(.105*rib+.064*threads.y-.078*groove+.047);
    pigment*=max(.6,1+_DetailUHD*(circulation+threadTone+
        lead*coarseFade*(.109*threads.y+.12*grainBand)-wearLine*.11));
    slope+=fuzz*float2(.082*threads.x+.036*slub,.071*threads.y-.046*rib);
    slope+=skin*poreWeight*float2(.091*grain-.092*microPit,.107*pores+.044*grain);
    slope+=lead*coarseFade*float2(.042*threads.x,.067*threads.y-.1*wearLine);
    rough+=_DetailUHD*(fuzz*(.095*groove-.052*rib)-wearLine*.087+
        abrasion*grit*.06+skin*poreWeight*(.074*microPit-.032*grain));
    float3 detail=pigment*(1+float3(1,.63,.41)*warm-.067*skin*pit
                 +fabric*(.083*meso+.058*warp+.087*grain*clothWeight)+.104*polish);
    pigment=lerp(pigment,max(detail,0),_DetailUHD);
    rough=clamp(rough+_DetailUHD*(.093*pit*skin+.055*meso+.09*polish+.021*warp*fabric
                    +min(.085,spread*.22)*steel),.18,.96);
    n=normalize(n+_DetailUHD*(tu*slope.x+tv*slope.y));
}
#endif
