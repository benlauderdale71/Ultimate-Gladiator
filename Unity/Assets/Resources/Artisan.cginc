#ifndef GLADIATORS_ARTISAN_CGINC
#define GLADIATORS_ARTISAN_CGINC

// Distances are in metres. Blend undersampled detail into its ground dye
// before the last thread becomes a one-pixel moving highlight.
float ArtisanLine(float d,float radius,float pixel){
    float w=max(.00016,pixel*.62);
    return (1-smoothstep(max(0,radius-w),radius+w,abs(d)))*saturate(radius*2.5/w);
}

// Two interlaced cords. Their over-under order alternates at each crossing.
// The third channel is a recessed ground between the raised runs.
float3 ArtisanBraid(float along,float across,float pitch,float px){
    float phase=6.2831853*along/pitch;
    float wave=.0057*sin(phase);
    float a=ArtisanLine(across-wave,.00154,px);
    float b=ArtisanLine(across+wave,.00154,px);
    float over=.5+.5*cos(phase);
    float crossing=a*b;
    float wire=ArtisanLine(abs(across)-.0105,.00104,px);
    float band=1-smoothstep(.010,.013+px,abs(across));
    float fade=1-smoothstep(.0022,.007,px);
    return float3(saturate(a+b-crossing+.67*wire),
        (a-b)*sign(wave)+crossing*(2*over-1),band)*fade;
}

// Embossed bead between two incised rails, broken up by wear.
float3 ArtisanBead(float x,float y,float pitch,float px){
    float u=(frac(x/pitch+.5)-.5)*pitch;
    float r=length(float2(u,y));
    float sphere=1-smoothstep(.0007,.0041+px*.5,r);
    float recess=ArtisanLine(r-.0054,.0011,px);
    float rim=ArtisanLine(abs(y)-.0089,.00097,px);
    float fade=1-smoothstep(.0027,.0085,px);
    return float3(sphere+.75*rim,recess,clamp(y*246,-1,1)*sphere+rim*sign(y))*fade;
}

// Guard against false trim on bare skin, hands, faces and present-day kit.
// Clothed surface coordinates come from the unposed mesh so no pattern swims.
void ArtisanField(float3 p,float number,float fibre,float px,float cloth,float armor,float hide,
        float exposed,float face,inout float3 dye,inout float2 bump){
    float visible=1-smoothstep(.003,.011,px);
    float safe=(1-smoothstep(.03,.27,max(face,exposed)))*visible;
    float service=step(60.5,number)*step(number,100.5);
    float sport=step(48.5,number)*step(number,60.5);
    float torso=(1-smoothstep(.173,.25,abs(p.x)))*smoothstep(.064,.123,length(p.xz));
    float seed=frac(number*.6180339);
    float2 chart=p.xy+float2(.63,-.19)*p.z;
    float wrapped=atan2(p.x,p.z+.00001)*.15915494;
    float bandHeight=.823+.118*seed;
    float y=p.y-bandHeight+.011*cos(12*p.x+number)-.018*p.z;
    float2 grain=sin(chart*float2(893,1307)+sin(chart.yx*83+number));
    float weaveFade=1-smoothstep(.00082,.0025,px);
    float twill=sin(dot(chart,float2(416,-629)))*weaveFade;
    float clothArea=cloth*safe*smoothstep(.14,.24,p.y)*(1-smoothstep(1.45,1.55,p.y));
    // Cut crosswise ripstop on issued uniforms, natural diagonal weft elsewhere.
    float2 cell=abs(frac(chart*134+.4)-.5);
    float grid=1-smoothstep(.042,.09+px*50,min(cell.x,cell.y));
    dye*=1+clothArea*(.06*twill+.103*service*weaveFade*(grid-.27));
    bump+=clothArea*(.063*grain*weaveFade+.044*twill);
    float campaign=1-max(service,sport);
    float silk=step(4.5,fibre);
    float dress=clothArea*torso*campaign;
    float3 thread=ArtisanBraid(wrapped,y,.5/(10+floor(seed*5)),px);
    float3 flax=lerp(float3(.164,.112,.063),float3(.31,.205,.081),silk);
    float3 facing=lerp(dye*1.31+.014,flax,.42+.32*silk);
    dye*=1-.169*dress*thread.z;
    dye=lerp(dye,facing,dress*thread.x*.64);
    bump.y+=dress*.115*thread.y;
    float cuirass=armor*torso*safe*campaign*smoothstep(.88,1.03,p.y)*(1-smoothstep(1.41,1.48,p.y));
    float edging=p.y-(1.284+.032*seed)-.81*p.x*p.x;
    float3 bead=ArtisanBead(wrapped,edging,1/(52+floor(8*seed)),px);
    dye*=1+cuirass*(.165*bead.x-.42*bead.y);
    dye+=cuirass*bead.x*float3(.036,.024,.011);
    bump.y+=cuirass*.146*bead.z;
    // Saddler's grain and hand-burnished raised creases on leather.
    float leather=hide*safe*(1-armor);
    float wrinkle=sin(184*chart.y+3.7*sin(chart.x*69)+seed);
    dye*=1+leather*(.053*wrinkle+.092*grain.y*weaveFade);
    bump+=leather*(.088*grain*weaveFade+float2(0,.055*wrinkle));
}
#endif
