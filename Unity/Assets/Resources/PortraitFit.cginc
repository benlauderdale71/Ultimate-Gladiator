#ifndef GLADIATORS_PORTRAIT_FIT
#define GLADIATORS_PORTRAIT_FIT
float4 _CourtMarks, _CourtJaw, _CourtSkin, _CourtCloth;
#if SHADER_TARGET >= 40 || defined(SHADER_API_D3D11)
// Use Load to stay inside the sixteen-sampler limit with all of the
// surface maps active. The court photo is shared by all of the actors.
Texture2D<float4> _CourtImage;
float3 courtLayer(float2 texel,int level){
    float2 at=texel*exp2(-(float)level)-.5;
    int2 p=(int2)floor(at);
    float2 t=frac(at);
    return lerp(lerp(_CourtImage.Load(int3(p,level)).rgb,
                     _CourtImage.Load(int3(p+int2(1,0),level)).rgb,t.x),
                lerp(_CourtImage.Load(int3(p+int2(0,1),level)).rgb,
                     _CourtImage.Load(int3(p+int2(1,1),level)).rgb,t.x),t.y);
}
#endif
float courtBell(float2 p){return exp2(-dot(p,p));}
float courtLuma(float3 c){return dot(c,float3(.237,.683,.080));}
#include "CastStudy.cginc"
// Bring the registered complexion, brow and beard break-up into each
// rest-space head. Eyes, teeth and mouth articulation stay on the rig.
void portraitSurface(float3 bind,float3 p,float footprint,float skin,float eye,
    float metal,float cloth,float hair,float exert,inout float3 dye,inout float rough,inout float2 slopes,float3 lids){
    float id=_CourtCloth.w;
    if(id<.5)return;
    float lum=courtLuma(dye);
    float kitMask=cloth*(1-metal)*(1-skin)*smoothstep(.13,.48,bind.y)*(1-smoothstep(1.34,1.53,bind.y));
    float3 kit=_CourtCloth.rgb;
    float kitLum=courtLuma(kit);
    float3 tint=clamp((kit+.018)/(kitLum+.018),.43,1.77);
    float neutral=1-smoothstep(.072,.23,lum);
    dye*=1+kitMask*(.46*neutral*(tint-1)-.153+.041*saturate(kitLum*6));
    rough=lerp(rough,clamp(.76+.13*(kitLum-lum),.55,.84),kitMask*.26);
    // Darken the recessed threads and polish only light-catching edges.
    float patina=saturate(metal*(1-eye)*(1-skin));
    float edge=smoothstep(.12,.34,lum);
    float3 oxide=lerp(float3(.82,.805,.792),float3(1.035,1.02,1.014),edge);
    dye*=lerp(1,oxide,patina);
    float x=abs(p.x),y=p.y;
    float expose=skin*(1-metal)*(1-eye);
    float3 cheek=_CourtSkin.rgb;
    float sampleLum=courtLuma(cheek);
    // Retain the source scan's variation and the range of complexions.
    float3 flesh=clamp((cheek+.018)/(sampleLum+.018),.37,1.95);
    float3 skinColor=flesh*lum*clamp((sampleLum*1.37+.025)/(.025+lum),.58,1.27);
    float faceMask=(1-smoothstep(55,84,x))*smoothstep(-66,-16,p.z)*(1-smoothstep(37,72,p.z))
                 *smoothstep(-128,-88,y)*(1-smoothstep(42,73,y));
    float age=_CourtJaw.z,look=_CourtJaw.w;
    float bare=expose*(1-hair);
    dye=lerp(dye,skinColor,(id==51?.79:.37)*bare*smoothstep(.012,.074,lum));
    // Rim polish and fibre roughness remain separate, even on mixed maps.
    rough=lerp(rough,clamp(.375+.154*(1-lum),.31,.56),metal*.15);
    if(id==77&&y>8&&y<142&&p.z<38&&p.z> -171&&x<85)dye*=1-.71*smoothstep(9,37,y)*(1-metal);
    if(id==51){
        // The head and hands use one complexion even in different lighting.
        float3 hue=float3(.272,.132,.082);
        float painted=saturate(.75*bare*smoothstep(.018,.084,lum));
        dye=lerp(dye,hue*clamp(.6+1.92*lum,.62,1.21),painted);
        rough=lerp(rough,.526-.084*exert,painted);
#if SHADER_TARGET >= 40 || defined(SHADER_API_D3D11)
        if(_CastTile.w>.5){
            float3 finish=dye;float gloss=rough;float2 grain=slopes;
            rikishiFinish(bind,p,footprint,finish,gloss,grain);
            // A sleeve and an upper arm share the same X range. Keep
            // forearm pigmentation out of the chest and shoulder fabric.
            float coverage=max(bare,smoothstep(1.52,1.59,bind.y));
            dye=lerp(dye,finish,coverage);
            rough=lerp(rough,gloss,coverage);
            slopes=lerp(slopes,grain,coverage);
        }
#endif
    }
    if(look==8||x>116||y>166||y< -204||p.z< -219||p.z>98)return;
    // The fitted singlet is wider than the face. Shade the neck under
    // the chin even outside the face patch.
    if(id==51){
        float neck=courtBell(float2(bind.x/.151,(bind.y-1.356)/.071));
        float roll=courtBell(float2((abs(bind.x)-.098)/.075,(bind.y-1.367+abs(bind.x)*.14)/.006));
        dye*=1-bare*(.38*neck+.24*roll+.105);
    }
#if SHADER_TARGET >= 40 || defined(SHADER_API_D3D11)
    [branch] if(_CastTile.z>0){
        castFace(p,footprint,skin,metal,hair,exert,lids,dye,rough,slopes);
        return;
    }
#endif
    float opening=courtBell(float2((x-32)/17,y/6.5));
    float brow=courtBell(float2((x-31)/19,(y-13-.059*(x-32))/4.5));
    float beard=0;
    if(look>=1 && look<=6){
        float moustache=courtBell(float2(x/26,(y+48+.38*x)/5.4));
        float jawLine=smoothstep(47,65,-y+.31*x)*(1-smoothstep(58,73,x))*smoothstep(-155,-98,y);
        float stache=(look==3?0:look==2?1-smoothstep(13,36,x):1);
        beard=saturate(moustache+jawLine*stache)*smoothstep(-44,-8,p.z)*(1-smoothstep(28,64,p.z));
        beard*=1-courtBell(float2(x/19,(y+61)/5));
        if(look==1)beard*=.28;
    }
    float face=faceMask*bare;
    float lit=faceMask*(1-metal)*(1-eye)*(1-opening);
    float dx=x-31;
    float furrow=courtBell(float2((x-6.8-.16*(y-16))/2.5,(y-18)/10));
    float orbit=courtBell(float2(dx/19,(y+8-.014*dx*dx)/3.7));
    float crease=courtBell(float2((x-18+.38*(y+36))/3.2,(y+53)/14));
    float lid=courtBell(float2(dx/17,(y-6+.018*dx*dx)/1.85));
    float ink=age*(.30*orbit+.27*crease+.38*furrow+.2*lid);
    float2 q=float2(x-51,y+1);
    float fan=sin((q.y-.04*q.x)*1.73+.21*q.x);
    ink+=saturate(fan)*.13*age*courtBell(q/float2(8,6));
    float blade=1-smoothstep(.0018,.006,footprint);
    float energy=1+.35*exert;
    float high=0;
#if SHADER_TARGET >= 40 || defined(SHADER_API_D3D11)
    [branch] if(lit>.01 && footprint<.006 && _CourtSkin.w>.015){
        // Match the two eyes and lip seam independently. Restrict the
        // filter to high frequencies to keep the original studio shadows
        // and background out of the new lighting.
        float2 r=_CourtMarks.zw-_CourtMarks.xy;
        float2 mid=(_CourtMarks.zw+_CourtMarks.xy)*.5;
        float2 atlas=mid+r*(p.x/64)+(_CourtJaw.xy-mid)*(-p.y/60);
        float2 cell=float2(fmod(id-1,19),floor((id-1)/19))*352;
        float2 uv=cell+clamp(atlas,14,338);
        uv.y=2112-uv.y;
        float3 macro=courtLayer(uv,3);
        float mip=clamp((footprint-.0011)*550,0,1);
        float3 sampleTone=lerp(courtLayer(uv,0),courtLayer(uv,1),mip);
        float signedContrast=clamp((courtLuma(sampleTone)-courtLuma(macro))/(.036+courtLuma(macro)),-.66,.52);
        float safe=(1-courtBell(float2(x/22,(y+60)/6)))*(1-opening);
        safe*=smoothstep(0,9,atlas.y)*(1-smoothstep(42,58,x));
        if(id==51)safe*=1-courtBell(float2((x-29)/25,(y-10)/7));
        high=lit*_CourtSkin.w*blade*signedContrast*safe;
        dye*=1+high*(.53+.24*age+.21*brow);
        rough=clamp(rough+.045*high,.195,.94);
    }
#endif
    // Compression above and below the eye is visible even when the
    // source tile has a small face. Interrupt the furrows at the temples.
    float k=id==51?1.45:1;
    float level=y-.056*x+.81*sin(.145*p.x+.04*id)+.86*exert;
    float forehead=(courtBell(float2(x/34,(level-28)/1.23))
        +.76*courtBell(float2(x/29,(level-34)/1.3))
        +.57*courtBell(float2((x-13)/27,(level-40)/1.06)));
    float pocket=courtBell(float2(dx/17,(y+12-.012*dx*dx)/1.51));
    float noseGroove=courtBell(float2((x-15+.405*(y+34))/1.66,(y+50)/12));
    float shade=courtBell(float2(dx/22,(y-4)/9));
    float chin=courtBell(float2(x/15,(y+69+.056*x)/3.32));
    ink+=age*(.32*forehead+.32*pocket+.28*noseGroove+.19*chin);
    float folds=min(.78,ink*k*energy*face*(.44+.56*blade));
    dye*=1-(.135+.185*age)*k*shade*lit;
    slopes.y+=face*age*blade*(.082*pocket+.099*forehead-.071*chin);
    if(id==51){
        // Keep the eyebrows in the source mesh. A second drawn arch would
        // separate from the hairs when the inner brow compresses.
        float hairRoot=courtBell(float2((x-26)/16,(y-18-.084*(x-26))/4.6));
        dye*=1-.31*lit*hairRoot;
        float jawShade=courtBell(float2((x-20)/27,(y+79)/13));
        dye*=1-face*(.31*jawShade+.21*orbit+.17*crease);
        float pores=sin(7.4*p.x+2*sin(p.y*2.48))*sin(5.31*p.y+1.27*p.x);
        slopes+=float2(.058*pores,.064*sin(5.6*p.x+2.13*y))*face*blade;
        dye*=1+.088*pores*blade*face;
    }
    dye*=1-folds*float3(.89,1,1.05);
    dye*=1-(.16+.19*age)*brow*lit;
    float3 whiskerTone=look==6?float3(.19,.164,.141):look==5?float3(.058,.048,.04):
                   (id==9||id==13||id==22||id==24)?float3(.065,.027,.012):float3(.016,.010,.007);
    float grain=sin(p.x*2.02+sin(y*.42)+y*sign(p.x)*.49)*sin(p.x*.73-y*.27);
    float groom=beard*(1-metal)*(1-eye);
    float density=(look==1?.47:.59)*smoothstep(.008,.10,lum);
    if(id==13||id==77||id==22){
        float sweep=smoothstep(34,61,-y+.19*x)*(1-smoothstep(49,83,x))*smoothstep(-79,-26,p.z);
        float beardMask=max(groom,sweep*(1-metal)*(1-eye));
        dye=lerp(dye,whiskerTone*(.69+min(2.4,4.24*lum)),beardMask*.39);
        if(id==77)dye*=1-.68*hair;
    }
    dye=lerp(dye,whiskerTone*clamp(.66+3.6*lum,.55,1.8),density*groom);
    dye*=1+(groom*.24+hair*.13)*grain*blade;
    rough=lerp(rough,.58+.083*grain*blade,.45*groom);
    slopes+=blade*float2(sign(p.x)*(.09*crease-.095*furrow)*age*face+.05*grain*groom,
                      face*age*(.075*orbit-.08*lid)+.037*high);
}

// The singlet sits under the jaw and outside the neck. Mark the opening
// and its ribbed facing in bind space so a bent shoulder cannot swim through it.
float rikishiBib(float3 b,float armWeight,float grain,float ridge,float px,inout float3 color,out float edging){
    float x=abs(b.x),y=b.y;
    float front=smoothstep(-.028,.128,b.z);
    // Lay the back yoke continuously up to the nape. The front neckline
    // clears the compressed fold between the chest and abdomen in guard.
    float depth=lerp(1.477,1.268,front);
    float scoop=y-depth-.14*(x/.15)*(x/.15);
    float opening=.264+.074*(1-smoothstep(1.15,1.41,y))+.105*(1-smoothstep(1.16,1.33,y));
    // Separate the underarm from the flank even when the bent arm
    // shares the same horizontal slice of the bind pose as the torso.
    // Arm weights jump at the armpit on the original scan. Use the upper
    // arm's smooth contour for the visible hem and the weights only inside.
    float hollow=1-smoothstep(1.238,1.319,y);
    float arm=max(x-opening,.099*(armWeight-.58)-.145*(1-hollow));
    float cut=max(arm,scoop/(1+10*x));
    float aa=clamp(.56*px,.0007,.0045);
    float skin=smoothstep(-aa,aa,cut);
    float chest=smoothstep(.779,.824,y)*(1-smoothstep(1.49,1.529,y));
    float support=max(1-smoothstep(1.402,1.447,y),smoothstep(.128,.186,x));
    float panel=chest*support*(1-smoothstep(.456,.523,x));
    float edge=tailorStroke(cut+.010,.009,px);
    float seam=tailorStroke(cut+.015,.00092,px)+tailorStroke(cut+.003,.00091,px);
    float rib=sin(1550*cut)*saturate(1-420*px);
    float tension=sin(y*37-9*x+1.25*sin(x*19)+6*b.z);
    float nap=.922+.064*tension+.25*grain+.086*ridge;
    float drape=y-1.085+.23*x+.039*sin(10*x-4*b.z)+.012*sin(29*b.x);
    float tuck=exp2(-pow(abs(drape)*64,2))+.65*exp2(-pow(abs(drape+.056)*81,2));
    float crest=exp2(-pow(abs(drape-.019)*48,2));
    float pull=smoothstep(.07,.27,x)*smoothstep(.94,1.064,y);
    float needle=sin(900*x+222*y)*saturate(1-360*px);
    nap*=1+pull*(.26*crest-.48*tuck)+.11*needle-.11*tailorStroke(arm+.032,.004,px);
    float back=1-smoothstep(-.104,.041,b.z);
    float gathering=y-1.022+.31*(x-.2)+.021*sin(b.x*16+1);
    float flap=y-1.132-.105*x-.021*sin(b.x*8+.44);
    float foldShade=courtBell(float2((gathering-.022)/.012,0))+
                     .73*courtBell(float2((flap+.028)/.015,0));
    float lift=courtBell(float2(gathering/.017,0))+.62*courtBell(float2(flap/.023,0));
    float pleat=(.26*lift-.37*foldShade)*smoothstep(.065,.264,x)*(1-.74*back);
    float thread=sin(1291*b.x+803*b.z+2.1*sin(71*y)+12*lift)*saturate(1-367*px);
    float axillaPull=y-1.191+.45*(.26-x)+.007*sin(24*b.x+3*b.z);
    float tensionZone=courtBell(float2((x-.208)/.103,(y-1.146)/.12));
    float draw=courtBell(float2((axillaPull-.012)/.012,0))-
               1.41*courtBell(float2(axillaPull/.007,0));
    // Register the welt and its occluded underside with RikishiFold's
    // diagonal, in the same undeformed coordinates on both sides of a seam.
    float drag=y-.986-.127*b.x-.013*sin(11*b.x+2.7);
    float bias=courtBell(float2(drag/.025,0))-
               1.43*courtBell(float2((drag+.037)/.018,0));
    nap*=1+pleat+.11*thread+.29*draw*tensionZone+.22*bias*front;
    float3 navy=float3(.0132,.0149,.025)*nap;
    navy*=1+edge*(.21+.19*rib)+.29*seam-.36*tailorStroke(cut+.021,.0025,px);
    float pit=courtBell(float2((x-.32)/.048,(y-1.22)/.105));
    float collar=courtBell(float2(x/.085,(y-1.30)/.032));
    float3 chestColor=float3(.299,.133,.082)*(1-.41*pit-.13*collar+.073*grain+.086*ridge);
    chestColor*=1-.18*tailorStroke(cut-.003,.004,px);
    float lapel=tailorStroke(cut+.012,.011,px);
    navy*=1-.28*tailorStroke(cut+.023,.0037,px)+.18*lapel;
    color=lerp(color,lerp(navy,chestColor,skin),panel);
    edging=(edge+.43*seam)*panel;
    return skin*panel;
}
#endif
