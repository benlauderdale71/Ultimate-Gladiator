#ifndef GLADIATORS_UHD_FINISH
#define GLADIATORS_UHD_FINISH
float _DetailUHD;
// The weave and pores live in the unposed mesh, in metres. Reduce detail
// independently in each direction before it falls below the pixel grid.
void surfaceUHD(float3 rest,float3 flatNormal,float3 tangent,float skin,float fabric,float steel,
                inout float3 pigment,inout float rough,inout float3 n){
    float3 ds=ddx(rest),dt=ddy(rest);
    float footprint=max(length(ds),length(dt));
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
    float2 slope=float2(0,0);
    slope+=skin*float2(.154*grain-.081*pores,.143*pores)*poreWeight;
    slope+=fabric*(.062*thread+.078*float2(grain,meso)*clothWeight);
    slope+=steel*float2(.019*meso,.104*polish+.054*brushing*clothWeight);
    float3 detail=pigment*(1+float3(1,.63,.41)*warm-.067*skin*pit
                 +fabric*(.083*meso+.058*warp+.087*grain*clothWeight)+.104*polish);
    pigment=lerp(pigment,max(detail,0),_DetailUHD);
    rough=clamp(rough+_DetailUHD*(.093*pit*skin+.055*meso+.09*polish+.021*warp*fabric
                    +min(.085,spread*.22)*steel),.18,.96);
    n=normalize(n+_DetailUHD*(tu*slope.x+tv*slope.y));
}
#endif
