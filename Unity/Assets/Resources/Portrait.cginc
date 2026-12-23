// Millimetre masks in each model's measured eye frame. Keep pigmentation,
// scars and irises in the source maps. Fade subpixel detail before it shimmers.
float2 _FocusOffset;
float3 _WearZones;

float falloff2(float2 p){return exp2(-dot(p,p));}

// Approximate pixel integration of a millimetre-scale Gaussian eye highlight.
// The footprint is supplied by the caller before its material branches.
float corneaGlint(float2 position,float2 width,float2 dx,float2 dy){
    float2 variance=(dx*dx+dy*dy)/12;
    float2 broad=1+1.38629436*width*width*variance;
    float2 q=position*width;
    return exp2(-dot(q*q,1/broad))*rsqrt(broad.x*broad.y);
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
    float2 offset=p-.54*_FocusOffset-key10().xy*3.45;
    float reflection=corneaGlint(offset,float2(1.15,1.8),dxMM,dyMM);
    // The tear-line bends in the eye frame; include its own local gradient.
    float2 tearDx=float2(dxMM.x,dxMM.y-.03*p.x*dxMM.x);
    float2 tearDy=float2(dyMM.x,dyMM.y-.03*p.x*dyMM.x);
    float meniscus=corneaGlint(float2(p.x,p.y+3.93-.015*p.x*p.x),float2(.096,2.64),tearDx,tearDy);
    highlight=lerp(highlight,aperture*density*(reflection*.87+meniscus*.24),safe);
}

void skinDetail(Frame10 frame,float3 local,float3 faceMM,float seed,float flesh,
                float skin,float exertion,inout float3 color,inout float3 n,inout float roughness){
    if(skin<.002)return;
    float nearDetail=1-smoothstep(.0011,.005,frame.pixel);
    float x=abs(faceMM.x),y=faceMM.y;
    float orbit=falloff2(float2((x-32)*.061,(y+10)*.165));
    float cheek=falloff2(float2((x-46)*.047,(y+28)*.053));
    float bridge=falloff2(float2(x*.086,(y+12)*.033));
    float forehead=falloff2(float2(x*.026,(y-26)*.059));
    float redness=cheek*.44+bridge*.17+orbit*.21;
    color*=1+flesh*(redness*float3(.088,-.082,-.067)-orbit*float3(.075,.098,.079));
    roughness+=flesh*(.049*orbit-.064*bridge-.041*forehead);
    if(nearDetail<.002)return;
    // Complexion mottling and fine stipple have different cell sizes.
    // Average the unresolved band toward zero independently so broad
    // colour variation survives after the fine pore-sized noise retires.
    float footprint=length(frame.dx)+length(frame.dy);
    float blotchKeep=1-smoothstep(.5,1.35,footprint*143);
    float stippleKeep=1-smoothstep(.5,1.35,footprint*351);
    float blotch=(grain3(local*143+seed*39)-.5)*blotchKeep;
    float stipple=(grain3(local*351+seed*61)-.5)*stippleKeep;
    float strength=nearDetail*skin;
    color*=1+strength*(blotch*float3(.107,.163,.157)+stipple*.083);
    roughness+=strength*(.092*stipple+.065*blotch);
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
    if(lod<.002||cloth+metal<.03)return;
    // Compare projected and rest-space areas to pick out folds under load.
    float area=length(cross(dxView,dyView))/max(1e-10,length(cross(frame.dx,frame.dy)));
    float gathered=saturate((1-area)*2.2);
    float warp=grain3(local*float3(48,94,48))-.5;
    float fleck=grain3(local*float3(198,204,177))-.5;
    float fibre=cloth*lod;
    float seam=sin(360*local.y+60*local.x+warp*5);
    float crease=fibre*gathered;
    color*=1+fibre*(.126*warp+.083*fleck)-.091*crease*seam*seam;
    n=normalize(n+rotate10(frame,float3(.13,seam,.11))*(.13*crease));
    float polish=metal*lod*(1-sheltered);
    color*=1+polish*(.07*warp+.085*fleck);
    roughness+=.052*fibre*warp+polish*(.091*fleck-.023);
}
