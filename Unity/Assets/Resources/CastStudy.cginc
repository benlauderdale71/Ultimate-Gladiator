#ifndef GLADIATORS_CAST_STUDY
#define GLADIATORS_CAST_STUDY
#if SHADER_TARGET >= 40 || defined(SHADER_API_D3D11)
Texture2D<float4> _StudioPhoto;
// Origin at the top left of the assigned tile, edge in pixels, large study flag.
float4 _CastTile;
// Four loads provide both the bilinear sample and a local height derivative.
// No sampler state is needed even with the full wardrobe bound.
float3 castPigment(float2 uv,int level,out float2 relief){
    float2 pos=uv*exp2(-(float)level)-.5;
    int2 j=(int2)floor(pos);
    float2 f=frac(pos);
    float3 a=_StudioPhoto.Load(int3(j,level)).rgb;
    float3 b=_StudioPhoto.Load(int3(j+int2(1,0),level)).rgb;
    float3 c=_StudioPhoto.Load(int3(j+int2(0,1),level)).rgb;
    float3 d=_StudioPhoto.Load(int3(j+1,level)).rgb;
    float3 l=lerp(a,b,f.x),h=lerp(c,d,f.x);
    relief=float2(courtLuma(lerp(a-b,c-d,f.y)),courtLuma(l-h));
    return lerp(l,h,f.y);
}

// Extend the same skin across the colour cuts in the wrist and foot scans.
// Read two scales of the cheek to separate pigment from studio lighting.
void rikishiFinish(float3 b,float3 p,float px,inout float3 dye,inout float rough,inout float2 slopes){
    float x=abs(b.x);
    float arm=smoothstep(.284,.39,x)*smoothstep(1.115,1.242,b.y);
    float leg=1-smoothstep(.427,.487,b.y);
    float limb=max(arm,leg);
    float2 slope,spare;
    [branch] if(limb>.003){
        float3 q=b*1000;
        float2 uv=float2(q.x+.41*q.z+.3*q.y,q.y-.65*q.z-.28*q.x);
        uv+=float2(3.4,2.6)*sin(uv.yx*.075);
        float2 patchUV=float2(443,773)+float2(41,64)*(abs(4*frac(uv*float2(.017,.013))-2)-1);
        float2 sampleUV=float2(patchUV.x,1254-patchUV.y)*(.8165869);
        int level=(int)clamp(log2(max(1,px*1820)),0,3);
        float3 skin=castPigment(sampleUV,level,slope);
        float3 low=castPigment(sampleUV,4,spare);
        float variation=clamp((courtLuma(skin)-courtLuma(low))/(.026+courtLuma(low)),-.205,.195);
        // Decorrelate the pore pattern on broad stretches of arm without
        // repeating distinctive freckles from the outside of the cheek.
        float2 second=float2(812,474)+float2(45,65)*(abs(4*frac(uv.yx*float2(.017,-.015))-2)-1);
        float3 pores=castPigment(second*.8165869,level,spare);
        float3 mean=castPigment(second*.8165869,4,spare);
        variation=.63*variation+.54*clamp((courtLuma(pores)-courtLuma(mean))/(.026+courtLuma(mean)),-.18,.17);
        float crease=abs(q.x)-738+.52*(q.z-74)+2.6*sin(q.y*.09);
        float wrist=courtBell(float2(crease/4,0))+.59*courtBell(float2((crease+10)/2.7,0));
        float joint=courtBell(float2((abs(q.x)-528)/62,0))+courtBell(float2((q.y-315)/65,0));
        float sun=.53*sin(.031*q.x+.047*q.z)+.32*sin(.057*q.y-.094*q.z);
        float3 color=float3(.247,.118,.073)*(1+.063*sun+.96*variation-.142*wrist);
        color*=1+float3(.035,-.08,-.094)*joint;
        // Reintroduce skin folds and nail pigment only beyond the seam.
        float detail=smoothstep(.784,.87,x)+leg*(1-smoothstep(.082,.159,b.y));
        float blend=limb*(.964-.29*detail);
        dye=lerp(dye,color,blend);
        rough=lerp(rough,.522+.055*sun-.103*variation,limb);
        slopes+=limb*clamp(.61*slope,-.093,.093);
    }
    float2 earP=float2((p.z+92)+.23*p.y,p.y);
    float ear=smoothstep(65,76,abs(p.x))*(1-smoothstep(.73,1.17,length((earP+float2(0,2))/float2(13,19))));
    [branch] if(ear>.001){
        float2 photo=float2(242+earP.x*1.86,1254-657+earP.y*4.45);
        float3 pigment=castPigment(photo*.8165869,0,slope);
        dye=lerp(dye,max(.007,pigment)*.81,ear*.79);
        slopes+=ear*clamp(slope*.47,-.094,.094);
    }
    float tie=smoothstep(1.681,1.712,b.y)*(1-smoothstep(.077,.099,x));
    [branch] if(tie>.001){
        float yaw=atan2(b.x+.003,b.z-.067);
        float2 photo=float2(615+199*sin(yaw*.69),1167+clamp((b.y-1.739)*1970,-56,49));
        float3 braid=castPigment(photo*.8165869,0,slope);
        float glint=clamp(courtLuma(braid),.002,.088);
        dye=lerp(dye,float3(.92,.93,1.11)*(.0028+.67*glint),tie);
        rough=lerp(rough,.46-.86*glint,tie);
        slopes+=tie*clamp(slope,-.1,.1);
    }
}

// The projection is fixed to the undeformed skin. Rotation and compression
// therefore track the skull even as the camera crosses the centre line.
void castFace(float3 p,float footprint,float skin,float metal,float hair,float effort,
              float3 lids,inout float3 dye,inout float rough,inout float2 slopes){
    float heavy=_CastTile.w;
    float x=abs(p.x),y=p.y;
    float zMask=smoothstep(-47-22*heavy,-14-16*heavy,p.z)*(1-smoothstep(32,52,p.z));
    float cheeks=1-smoothstep(47+19*heavy,66+20*heavy,x);
    float forehead=1-smoothstep(34+29*heavy,59+23*heavy,y+.19*max(0,x-25));
    float jaw=smoothstep(-106-15*heavy,-80-17*heavy,y-.20*max(0,x-31));
    float weight=zMask*cheeks*forehead*jaw;
    // Preserve the actual helmet brim, chin strap, sideburns and fringe.
    float center=(1-smoothstep(16,32,y))*(1-smoothstep(45,57,x))*smoothstep(-89,-63,y);
    float skinArea=saturate(skin*1.7+hair*smoothstep(33,61,-y));
    weight*=lerp(max(center,skinArea)*(1-smoothstep(.09,.52,metal)),1,heavy);
    [branch] if(weight<.003)return;
    float2 offset=float2(x-(32+heavy),y);
    float openEye=courtBell(offset/float2(13.7,5.4));
    float2 q=p.xy;
    float aperture=1-smoothstep(10,18,abs(offset.x));
    float blink=saturate(lids.x)*aperture*(1-smoothstep(4,13,abs(y)));
    // Stretch the upper lid over the socket and hold a short dark lash
    // line at closure. The photo pupil follows the same tracked gaze.
    q.y+=blink*8.7;
    q-=clamp(lids.yz,-1.65,1.65)*openEye*(1-blink);
    q.y+=effort*(1.63*courtBell(float2((x-20)/13,(y-16)/6))
                  -.87*courtBell(float2((x-21)/8,(y+58)/6)));
    float2 plane=float2(.5,0)+float2(q.x,q.y-84)/192;
    if(heavy>.5){
        float row=-q.y;
        float2 photo=float2(645+q.x*(254.0/66)+5*saturate(row/58),
                           576+(271.0/58)*(row+.11*max(0,-row)+.12*max(0,row-58)));
        plane=photo*float2(1,-1)/1254;
    }
    float2 uv=_CastTile.xy+clamp(plane,float2(.06,-.94),float2(.94,-.06))*_CastTile.z;
    float lod=clamp(log2(max(1,footprint*lerp(1000,2520,heavy))),0,2+heavy);
    int level=(int)lod;
    float2 slope0,slope1;
    float3 base=castPigment(uv,level,slope0);
    float3 wider=castPigment(uv,level+1,slope1);
    float3 tone=lerp(base,wider,frac(lod));
    float detail=clamp((courtLuma(tone)-courtLuma(wider))/(.03+courtLuma(wider)),-.5,.5);
    float underLid=courtBell(float2(offset.x/14,(y+3.5)/1.29));
    float bridge=courtBell(float2(x/9,(y+20)/19));
    float beard=smoothstep(35,71,-y)*(1-smoothstep(.018,.092,courtLuma(tone)));
    tone*=lerp(.82,.92,heavy)*(1+.45*detail-.62*blink*underLid);
    tone*=1+.11*bridge;
    if(_CourtCloth.w==55 || _CourtCloth.w==37 || _CourtCloth.w==38 || _CourtCloth.w==101)
        tone*=float3(.68,.615,.585);
    if(_CourtCloth.w==77)tone*=float3(.98,.925,.871);
    if(_CourtCloth.w==29||_CourtCloth.w==30||_CourtCloth.w==32)tone*=float3(.67,.579,.52);
    if(_CourtCloth.w==6)tone*=float3(.86,.794,.75);
    float amount=weight*lerp(.975,.997,heavy);
    dye=lerp(dye,max(.0015,tone),amount);
    float finish=clamp(.514+.14*beard-.075*bridge-.042*detail-.05*effort-.17*openEye*(1-blink),.29,.71);
    rough=lerp(rough,finish,amount);
    slopes+=amount*(1-openEye)*clamp(lerp(slope0,slope1,frac(lod))*.56,-.074,.074);
}
#endif
#endif
