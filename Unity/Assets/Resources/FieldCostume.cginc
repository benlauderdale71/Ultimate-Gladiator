#ifndef GLADIATORS_FIELD_COSTUME
#define GLADIATORS_FIELD_COSTUME

// Preserve the local shading and wear in the scanned albedo. Set the
// pigment independently of its value, so shadows stay under the buckles.
float3 fieldPigment(float3 dye,float3 pigment,float coverage){
    float value=courtLuma(dye);
    float3 shade=pigment*value/max(.004,courtLuma(pigment));
    return lerp(dye,shade,saturate(coverage));
}

// Front height, half breadth, centre height and minimum Z, in millimetres.
// These dimensions follow the individual plate bags in the rest meshes.
// No straps are added over the field shirts, jump harness or the snow smock.
float4 fieldCarrier(float id){
    if(id==72)return float4(212,134,1229,196);
    if(id==74)return float4(151,124,1222,116);
    if(id==75)return float4(141,127,1193,118);
    if(id==77)return float4(195,129,1230,147);
    if(id==78)return float4(192,123,1206,123);
    if(id==80)return float4(218,133,1214,123);
    if(id==81)return float4(182,128,1218,106);
    if(id==82)return float4(174,124,1228,146);
    if(id==84)return float4(149,121,1207,116);
    if(id==85)return float4(158,133,1209,168);
    if(id==86)return float4(147,120,1228,164);
    if(id==89)return float4(224,142,1212,105);
    if(id==90)return float4(182,126,1215,111);
    if(id==91)return float4(152,131,1193,109);
    if(id==94)return float4(178,131,1226,122);
    if(id==97)return float4(142,125,1189,121);
    if(id==100)return float4(148,136,1185,163);
    return 0;
}

void fieldCostume(float id,float3 p,float3 faceMM,float px,float textile,float hide,
                  float metal,inout float skin,float hair,float eye,float4 region,float ridge,
                  float wear,float thread,inout float3 dye,inout float rough,inout float2 slopes){
    if(id==51)return;
    float fine=1-smoothstep(.0015,.0065,px);
    float mid=1-smoothstep(.005,.016,px);
    float fabric=saturate(textile+.59*hide)*(1-saturate(max(skin,hair)+max(region.x,region.y)));
    float x=abs(p.x);
    float head=saturate(region.x)*(1-eye);
    float y=faceMM.y;
    float lum=courtLuma(dye);

    // Shoulder-length beards carry locks that extend well below the
    // short facial projection. Bind each lock to the jaw in millimetres.
    if(id==8||id==9||id==10||id==12||id==15||id==22||id==24||id==29){
        float u=faceMM.x;
        float root=-y+.34*abs(u);
        float ends=id==22||id==10||id==9?-195:-153;
        float tuft=smoothstep(43,69,root)*smoothstep(ends-18,ends+32,y);
        tuft*=(1-smoothstep(49,83,abs(u)))*smoothstep(-51,-12,faceMM.z);
        tuft*=saturate(head*1.32)*(1-metal);
        float wave=u*(1-.00175*y)+2.05*sin(.092*y+.139*u)+.14*faceMM.z;
        float bristle=.32*sin(wave*.89)+.27*sin(wave*1.91+.37*y)+.44*thread;
        float copper=(id==9||id==22||id==24)?1:0;
        float3 whisker=copper>.5?float3(.088,.032,.012):float3(.013,.009,.007);
        if(id==8)whisker=float3(.048,.041,.034);
        float3 strand=whisker*clamp(.56+5.3*lum,.53,1.5)*(1+mid*(.56*bristle+.29*wear));
        dye=lerp(dye,strand,.77*tuft);
        rough=lerp(rough,.635+.12*bristle,tuft);
        slopes.x+=tuft*mid*.2*bristle;
    }
    if(id==53||id==54||id==57||id==69){
        float temple=smoothstep(34,66,abs(faceMM.x));
        float fringe=smoothstep(47-20*temple,62-24*temple,y);
        float coverage=head*(1-metal)*max(hair,fringe);
        float silver=id==53?temple*.53:id==54?.54:0;
        float grain=.42*thread+.23*sin(1.1*faceMM.x+.096*y+.44*faceMM.z)*fine;
        float3 color=lerp(float3(.012,.009,.008),float3(.125,.115,.103),silver);
        color*=clamp(.79+lum*1.7+grain,.31,1.87);
        if(id==69)coverage=head*(1-metal)*smoothstep(57,81,abs(faceMM.x))*(1-smoothstep(25,44,y));
        dye=lerp(dye,color,.84*coverage);
        slopes.x+=coverage*.14*grain;
    }
    if(id==50){
        float band=head*tailorStroke(y-(46+.034*faceMM.x),9.2,px*1000)*(1-metal);
        float braid=sin(faceMM.x*1.36+faceMM.z*.53+sin(.8*y))*fine;
        float fleck=step(.64,sin(.19*faceMM.x-.087*faceMM.z))*step(.05,braid);
        float3 cord=lerp(float3(.085,.009,.008),float3(.354,.166,.055),fleck);
        dye=lerp(dye,cord*(1+.43*braid+.18*thread),band);
        slopes.y+=.145*band*braid;
    }
    [branch] if(id>=61 && id<=100){
        // The original field gear has a blue ambient cast baked into
        // the dye. Separate black nylon, drab twill and sand-coloured duck.
        bool night=id==77||id==80||id==81||id==89||id==90||id==94;
        bool sand=id==62||id==63||id==65||id==68||id==70||id==72||id==83||id==92||id==98||id==100;
        bool drab=id==64||id==66||id==67||id==73||id==74||id==76||id==82||id==84||
                  id==85||id==86||id==88||id==91||id==93||id==95||id==97;
        float3 ink=night?float3(.76,.81,.92):sand?float3(1,.746,.465):float3(.85,.83,.61);
        float neutral=1-smoothstep(.18,.65,(max(dye.r,dye.b)-dye.g)/(.009+lum));
        float cotton=fabric*smoothstep(.155,.33,p.y)*(1-smoothstep(1.41,1.55,p.y));
        float dyeMask=cotton*(night?.79:sand?.53:drab?.56:.18)*neutral;
        if(id==69||id==75||id==78||id==87||id==94||id==99)dyeMask*=.18;
        dye=fieldPigment(dye,ink,dyeMask);
        dye*=1-cotton*(night?.42:id==96?.09:.235);
        float helmet=(id<=64||id==66||id==67||id==72||id==74||id==76||id==80||id==81||
                      id==82||id==84||id==85||id==86||id==89||id==90||id==91||id==96||id==97)?1:0;
        float shell=head*helmet*smoothstep(13,32,y)*(1-saturate(skin*.86));
        float3 finish=id==67?float3(.86,.845,.805):id==72||id==64?float3(1,.755,.515):
                      night||id==85||id==96?float3(.81,.812,.86):float3(.795,.802,.60);
        dye=fieldPigment(dye,finish,.83*shell);
        dye*=1-shell*(.33+.22*smoothstep(.06,.18,lum)-.25*ridge-.32*wear);
        rough=lerp(rough,clamp(.603+.16*wear-.21*ridge,.34,.83),shell);
        // Distinct pattern scales for the helmet covers, winter outer layer
        // and woodland combat dress. Filter each band as it leaves the screen.
        bool covered=id==64||id==72||id==82||id==86||id==91||id==97;
        bool printed=id==82||id==86||id==91||id==92||id==93||id==96||id==97;
        float printMask=(covered?shell:0)+(printed?cotton:0);
        [branch] if(printMask>.005){
            float2 chart=p.xy+float2(.8,-.47)*p.z;
            float edge=sin(dot(chart,float2(51.9,34.7))+2*sin(chart.x*81))+
                       .74*cos(dot(chart,float2(-57,74))+sin(chart.y*48));
            float pools=.22*edge+wear+.45*thread;
            float aa=.046+px*23;
            float patches=smoothstep(.22-aa,.22+aa,pools)-smoothstep(.258-aa,.258+aa,-pools);
            float strength=(id==96?.22:id==64?.66:.42)*mid*saturate(printMask);
            dye*=1+strength*patches*float3(1.13,.99,.84);
        }
        [branch] if(id>=72 && cotton>.02 && p.y>1.04 && p.y<1.37 && x<.15 && p.z>.09){
            float4 box=fieldCarrier(id)*.001;
            float centre=p.y-box.z+.17*p.x*p.x-.025*p.x;
            float edge=max(abs(centre)-.5*box.x,x-box.y);
            float bag=cotton*(1-smoothstep(-.014,.002,edge))*smoothstep(box.w,box.w+.032,p.z)*mid;
            // 25 mm webbing, 38 mm between bartacks. Curl the upper
            // lip and darken the lower return into the pouch fabric.
            float2 tile=(frac(float2(p.x/.038,centre/.0508)+.5)-.5)*float2(.038,.0508);
            float tape=tailorStroke(tile.y,.0127,px);
            float seam=tailorStroke(abs(tile.y)-.0101,.00094,px);
            float tack=tailorStroke(tile.x,.00155,px)*tape;
            float edgeLight=tailorStroke(tile.y-.012,.0023,px);
            float shadow=tailorStroke(tile.y+.014,.0033,px);
            dye*=1+bag*(.118*tape+.36*edgeLight-.46*shadow-.39*tack+.31*seam+.17*thread*tape);
            rough=lerp(rough,.75+.14*thread,tape*bag*.67);
            slopes+=bag*float2(.135*tack*sign(tile.x),.216*(edgeLight-shadow)+.07*seam*sign(tile.y));
        }
    }else if(id==4||id==41||id==2||id==7||id==8||id==11||id==15||id==16){
        // Reduce the blue-grey wash on bronze bowls and gilded edges,
        // leave the coloured plumes and cloak outside the metal mask.
        float bronze=(id==2||id==4||id==7||id==8)?1:0;
        float plate=metal*(1-saturate(skin+hair+eye));
        float3 tone=lerp(float3(.86,.81,.765),float3(.96,.673,.39),bronze);
        dye=fieldPigment(dye,tone,plate*(.43+.34*bronze));
        dye*=1+plate*(.36*ridge+.32*wear-.205);
        rough=lerp(rough,clamp(.443-.166*ridge+.235*wear+.086*thread,.25,.73),plate*.72);
    }else if(id==58||id==60){
        // Hand tape crosses the wrist at a shallow angle. The boxer keeps
        // his knuckles clear, Lethwei keeps the existing cloth on the palm.
        float aa=clamp(.6*px,.0005,.004);
        float start=id==58?.599:.642;
        float stop=id==58?.697:.783;
        float along=x+.096*(p.y-1.38)-.06*(p.z+.05);
        float wrap=smoothstep(start-aa,start+aa,along)*(1-smoothstep(stop-aa,stop+aa,along))
                  *smoothstep(1.25,1.31,p.y);
        if(id==60)wrap*=smoothstep(.034,.16,lum)*(1-saturate(skin));
        float strip=(frac((along+.009*sin(57*p.z+14*p.y))/.021)-.5)*.021;
        float lip=tailorStroke(strip-.002,.0015,px);
        float seam=tailorStroke(strip+.001,.0018,px);
        float3 linen=id==58?float3(.336,.247,.155):float3(.495,.439,.325);
        linen*=clamp(.89+.27*wear+.20*thread+.15*ridge+.19*lip-.42*seam,.32,1.44);
        dye=lerp(dye,linen,wrap*(id==58?.974:.49));
        rough=lerp(rough,.819+.091*thread,wrap);
        skin*=1-wrap;
        slopes.x+=wrap*sign(p.x)*.13*(lip-seam);
    }else if(id==50){
        // Separate the alternating cords of the mongkhon from the hair.
        float band=head*smoothstep(15,23,y)*(1-smoothstep(34,43,y))*smoothstep(.009,.052,dye.r-dye.g);
        float strand=sin(.66*faceMM.x+.479*faceMM.z+2.5*sin(y*.62))*fine;
        dye*=1+band*(.41*strand+.22*wear-.17);
        slopes.y+=.14*band*strand;
    }else if(id==52||id==53||id==54||id==56){
        // Double-lapped cotton. Keep the belt, dark lapels and emblems.
        float gi=fabric*(id==54?smoothstep(.008,.055,dye.b-dye.r):smoothstep(.24,.49,lum));
        if(id==54)dye*=1-gi*float3(.32,.53,.57);
        else dye*=1-gi*float3(.085,.117,.14);
        float rib=sin(852*p.y+223*p.x-413*p.z)*fine;
        dye*=1+.096*gi*rib;
        rough=lerp(rough,.781+.112*thread,gi*.65);
        slopes.y+=.11*gi*rib;
    }else if(id==9||id==22||id==24){
        float copper=head*hair*(1-metal)*smoothstep(-81,-14,faceMM.z);
        dye=fieldPigment(dye,id==24?float3(.62,.29,.141):float3(.91,.314,.126),.74*copper);
        dye*=1+copper*(.19*thread+.23*wear-.21);
    }else if(id==42||id==44||id==47||id==49||id==105||id==109||id==111){
        // The red, saffron and indigo garments have bleached outer folds.
        // Deepen the coloured cloth, leaving the white facings untouched.
        float pigment=fabric*smoothstep(.13,.54,abs(dye.r-dye.b)/(.021+lum));
        dye*=1-pigment*(.31+.16*wear-.12*ridge);
    }
}
#endif
