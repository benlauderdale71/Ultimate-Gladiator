#ifndef GLADIATORS_COSTUME_FINISH
#define GLADIATORS_COSTUME_FINISH

// Both pipelines work in metres on the same undeformed mesh. The
// angular chart closes after an integer number of repeats. Widths are
// integrated against the footprint as the camera moves away.
float4 _TrimDye, _TrimFit;
float tailorStroke(float offset, float radius, float px){
    float aa=max(.00017,px*.63);
    return (1-smoothstep(max(0,radius-aa),radius+aa,abs(offset)))*saturate(1.92*radius/aa);
}

#include "PortraitFit.cginc"

// Return the dye, channel and relief coverage of one repeat. All
// palettes, registration heights and stitch counts are chosen per suit.
float3 tailorRepeat(float family,float x,float y,float px){
    float ax=abs(x), ay=abs(y);
    float twin=tailorStroke(ay-.012,.0012,px);
    float ink=0, channel=0, crown=0;
    if(family<.5){
        float tooth=abs(frac(4*x/.032+.5)-.5);
        ink=tailorStroke(y,.0011,px)*(1-smoothstep(.26,.49,tooth));
        channel=tailorStroke(y,.0023,px);
    }else if(family<1.5){
        // Squared returns alternate above and below the running key.
        float elbow=abs(abs(x+.008)-.004);
        float bend=abs(y-.006*sign(x));
        float turn=min(max(elbow,ay-.006),max(bend,abs(x)-.008));
        float hook=min(turn,max(abs(ax-.012),ay-.006));
        ink=tailorStroke(hook,.00155,px);
        channel=tailorStroke(hook,.0023,px);
    }else if(family<2.5){
        float radial=length(float2(x,y));
        ink=1-smoothstep(.0029,.0046+px*.34,radial);
        channel=tailorStroke(radial-.0054,.0012,px);
        crown=ink*(y*130);
    }else if(family<3.5){
        float radial=length(float2(x,y));
        float blossom=radial-.0071-.0028*cos(6*atan2(y,x+.000001));
        ink=max(tailorStroke(blossom,.0013,px),tailorStroke(radial,.002,px));
        channel=tailorStroke(blossom,.0025,px);
        crown=sign(blossom)*channel;
    }else if(family<4.5){
        float diamond=ax+ay-.011;
        ink=tailorStroke(diamond,.0019,px)+.68*tailorStroke(diamond+.006,.0014,px);
        channel=tailorStroke(diamond-.002,.0018,px);
    }else if(family<5.5){
        float h=.0073*sin(x*196.34954);
        float a=tailorStroke(y-h,.0024,px);
        float b=tailorStroke(y+h,.0024,px);
        ink=max(a,b);
        channel=tailorStroke(ay-abs(h),.0039,px);
        crown=(a-b)*cos(x*196.34954);
    }else if(family<6.5){
        float crossLace=abs(ay-.92*abs(ax-.008));
        float hole=length(float2(ax-.008,ay-.008));
        ink=tailorStroke(crossLace,.00172,px);
        channel=tailorStroke(hole,.00269,px);
        crown=(ink-.4)*sign(x);
    }else if(family<7.5){
        float run=(frac(3*x/.032+.5)-.5)*.011;
        float hole=length(float2(abs(run)-.0045,ay-.0033));
        float tack=ay-.0033+.33*run;
        channel=tailorStroke(hole,.00167,px);
        ink=tailorStroke(tack,.00105,px)*(1-channel);
        crown=ink*sign(tack);
    }else if(family<8.5){
        float strand=.0022*sin(589*x);
        ink=tailorStroke(ay-.005-strand,.00191,px);
        channel=tailorStroke(ay-.005-strand,.0037,px);
    }else if(family<9.5){
        // Nested straight seams on belts, sportswear and training jackets.
        float run=frac(4*x/.032);
        ink=tailorStroke(ay-.005,.00087,px)*(1-smoothstep(.62,.87,run));
        channel=tailorStroke(ay-.005,.00168,px);
        twin*=.39;
    }else if(family<10.5){
        // Twill folds back at each change in weft direction.
        float yarn=frac((ay+.7*ax)*323);
        ink=tailorStroke(y,.0012,px)*(.42+.58*yarn);
        channel=tailorStroke(y,.0034,px);
        twin*=.27;
    }else{
        // Webbing resistance stitches and box reinforcements on load gear.
        float stop=tailorStroke(ax-.014,.0011,px);
        float crossing=tailorStroke(ay-.76*ax,.00091,px);
        ink=max(stop,crossing);
        channel=tailorStroke(ax-.015,.00225,px);
        crown=stop*sign(x);
        twin*=.66;
    }
    return float3(saturate(ink+.66*twin),saturate(channel+.32*twin),crown+.65*twin*sign(y));
}

// Work on cloth, leather and metal only. Torso and training-kit seams
// stop at the actual edges, bare limbs, faces, hands and uncovered hair.
void tailoredFinish(float3 p,float px,float cloth,float metal,float tissue,
                    inout float3 dye,inout float rough,out float2 slope){
    slope=0;
    float mask=max(cloth,metal)*(1-smoothstep(.022,.196,tissue))*_TrimFit.w;
    float visible=1-smoothstep(.0025,.009,px);
    float height=p.y-_TrimFit.x+.009*cos(11*p.x)-.029*p.z;
    if(_TrimFit.z>.3)height=p.y-_TrimFit.x-.106*abs(p.x)+.015*cos(10*p.x);
    float edge=abs(height);
    float extent=max(.243,_TrimFit.z);
    float waist=(1-smoothstep(extent-.068,extent,abs(p.x)))*smoothstep(.051,.106,length(p.xz));
    float zone=mask*visible*waist*(1-smoothstep(.014,.019+px,edge));
    [branch] if(zone>.003){
        float phase=atan2(p.x,p.z+.000001)*.15915494;
        float across=(frac(phase*_TrimFit.y+.5)-.5)*.032;
        float3 relief=tailorRepeat(_TrimDye.w,across,height,px);
        float plain=step(8.5,_TrimDye.w);
        float polished=saturate(metal+.64*step(1.5,_TrimDye.w)*step(_TrimDye.w,3.5));
        float seat=zone*(.107+.36*relief.y)*(1-.38*plain);
        float embroidery=zone*relief.x;
        float3 tint=lerp(_TrimDye.rgb,.37*_TrimDye.rgb+.73*dye,plain);
        float fleck=1+.14*relief.z+.26*polished;
        dye=lerp(dye*(1-seat),tint*fleck,embroidery*(.72-.18*plain));
        rough=clamp(rough+.147*seat-embroidery*(.039+.138*polished),.21,.92);
        slope=zone*float2(.066*relief.x*sign(across),.17*relief.z-.11*relief.y*sign(height));
    }
}

// Compensate for the navy material patch in the monk's source shoulder.
// Restrict the repair to the arm socket and upper sleeve, with an exact
// exclusion for the neck, hands and waist sash. The seam follows the cloth.
float saffronSleeve(float3 p,float4 regions){
    float x=abs(p.x);
    float onArm=smoothstep(.083,.118,x)*(1-smoothstep(.493,.595,x));
    float y=p.y+.067*smoothstep(.196,.46,x);
    float coverage=smoothstep(1.03,1.128,y)*(1-smoothstep(1.458,1.543,y));
    float clearNeck=1-smoothstep(.058,.38,regions.x);
    return onArm*coverage*clearNeck*(1-smoothstep(.32,.82,regions.y));
}

// On the monk's separate trouser shell, remove the robe colour baked
// through the apron. Match the sampled slate (sRGB 50,58,67).
float slateRepair(float3 source,float shell,inout float3 dye){
    float spill=shell*smoothstep(.82,1.18,source.r/max(.004,source.b));
    float value=clamp(.69+source.g*2.41,.73,1.18);
    dye=lerp(dye,float3(.032,.042,.056)*value,spill);
    return spill;
}
#endif
