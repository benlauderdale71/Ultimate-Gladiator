#ifndef GLADIATORS_FIELD_COSTUME
#define GLADIATORS_FIELD_COSTUME

// Preserve the local shading and wear in the scanned albedo. Set the
// pigment independently of its value, so shadows stay under the buckles.
float3 fieldPigment(float3 dye,float3 pigment,float coverage){
    float value=courtLuma(dye);
    float3 shade=pigment*value/max(.004,courtLuma(pigment));
    return lerp(dye,shade,saturate(coverage));
}

// In the Eagle scan a black triangle was baked straight across the human
// nose and lips. Recover the albedo under that paint in the actor's eye
// frame. The mouth seam and nostrils follow the existing sculpt. The two
// cheek stripes stop before the white feathers, even in profile.
void eaglePaint(float3 mm,float head,float px,float wear,float thread,
                inout float skin,inout float3 dye,inout float rough,inout float2 slopes){
    float x=abs(mm.x),drop=-mm.y;
    float face=head*smoothstep(-46,-19,mm.z)*(1-smoothstep(32,51,mm.z))
              *(1-smoothstep(51,64,x))*(1-smoothstep(92,112,drop));
    float start=1+9*smoothstep(5,26,x);
    face*=smoothstep(start-4,start+4,drop);
    [branch] if(face>.002){
        float2 aperture=float2((x-10)/4.4,(drop-45-.12*x)/2.8);
        float nostril=courtBell(aperture);
        float lipLine=drop-(69+.059*x+1.12*cos(.37*x));
        float mouth=1-smoothstep(17,29,x);
        float lips=courtBell(float2(x/23,lipLine/7.3));
        float seam=tailorStroke(lipLine,1.15,px*1000)*mouth;
        float groove=courtBell(float2((x-14-.43*(drop-42))/4,(drop-56)/14));
        float cheek=courtBell(float2((x-38)/22,(drop-24)/17));
        float3 base=float3(.273,.105,.056)*clamp(1+.17*thread+.11*wear+.07*cheek-.24*groove,.53,1.37);
        base*=1-lips*float3(.15,.38,.30);
        base*=1-.82*nostril-.74*seam;
        float aa=clamp(px*730,.7,3.2);
        float track=x-37-3.8*sin(drop*.037)-.75*thread;
        float paint=(1-smoothstep(7-aa,7+aa,abs(track)))*smoothstep(11-aa,14+aa,drop);
        base=lerp(base,float3(.133,.008,.009)*(1+.21*wear+.16*thread),.92*paint);
        dye=lerp(dye,base,face);
        skin=lerp(skin,1-.73*paint,face);
        rough=lerp(rough,.535+.09*paint-.064*lips+.06*thread,face);
        slopes.xy+=face*float2(.09*groove*sign(mm.x),-.17*sign(lipLine)*seam);
    }
    // Deep brown mantle and a warm buff fringe. Keep the black beak and
    // the pale ends of the feathers separate from the feather shafts.
    float crown=head*smoothstep(68,102,mm.y)*(1-smoothstep(16,67,mm.z));
    float warm=smoothstep(.021,.12,dye.r-dye.b);
    dye*=1-crown*warm*float3(.52,.45,.28);
}

void fieldGroom(float id,float3 mm,float head,float fine,float thread,float wear,
                inout float3 dye,inout float rough,inout float2 slopes){
    float x=abs(mm.x),y=mm.y;
    float temple=smoothstep(41,71,x);
    float hairline=54-27*temple+.077*mm.x+2.3*sin(.13*mm.x);
    float zone=smoothstep(hairline-4,hairline+6,y);
    float3 tone=float3(.012,.009,.007);
    if(id==69){
        zone=smoothstep(69,86,x)*smoothstep(-150,-94,y)*(1-smoothstep(28,58,y))*
             (1-smoothstep(-62,-27,mm.z));
        tone=float3(.027,.012,.006);
    }else if(id==22){
        zone=smoothstep(46-26*temple,62-24*temple,y);
        tone=float3(.031,.016,.009);
    }else if(id==113){
        zone=max(smoothstep(40-13*temple,49-13*temple,y),smoothstep(45,70,-mm.z)*smoothstep(-5,39,y));
        tone=lerp(float3(.011,.008,.006),float3(.075,.064,.051),.73*temple);
    }else if(id==54){
        tone=lerp(float3(.014,.012,.010),float3(.060,.055,.050),.23+.56*temple);
    }else if(id==53||id==77){
        tone=lerp(tone,float3(.107,.089,.075),temple*(id==53?.56:.29));
    }else if(id==50){
        zone=smoothstep(56,65,y);
    }
    float mass=head*zone*(1-smoothstep(163,211,x));
    float flow=mm.x+.29*mm.z+.14*y+3.5*sin(.072*y+.039*mm.z);
    float lock=sin(.38*flow+3*wear)+.57*cos(.67*flow+.22*y);
    float comb=sin(1.41*flow+.45*lock+.12*y)*fine;
    float stipple=(id==6||id==54||id==55||id==113)?1:0;
    float hair=lerp(.23*lock+.29*comb+.34*thread,.73*thread+.52*wear,stipple);
    if(id==54)hair+=fine*1.7*smoothstep(.17,.42,thread+.21*wear);
    float3 strands=tone*clamp(.87+hair+min(.31,courtLuma(dye)*1.7),.28,2.11);
    dye=lerp(dye,strands,mass*(id==113||id==22?.982:.88));
    rough=lerp(rough,clamp(.59+.12*hair,.42,.75),mass);
    slopes+=mass*float2(.15*hair,.13*thread-.043*lock);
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
    [branch] if(id==8||id==10){
        // The long locks extend past the head weights onto the upper
        // chest. Keep the helmet, shoulder straps and lip opening clear.
        float u=faceMM.x,side=abs(u),drop=-y;
        float depth=faceMM.z;
        float root=90-36*smoothstep(12,56,side);
        if(id==8)root=max(root,98-24*smoothstep(5,44,side));
        float edge=id==8?255:242;
        float zone=smoothstep(root-12,root+4,drop)*(1-smoothstep(edge-29,edge+7,drop+.33*side));
        zone*=smoothstep(-95,-42,depth)*(1-smoothstep(85,113,side));
        zone*=1-smoothstep(.046,.17,dye.r-dye.b);
        // Scatter greys at hair scale. Coloring parallel clumps together
        // makes the whole beard read as a striped panel from a distance.
        float flow=u*(1+.0012*drop)+.12*depth+3*sin(.079*drop+.075*u)+3*wear;
        float fibre=.52*sin(1.81*flow+.17*drop+2.2*thread)+.48*sin(2.61*flow+.31*drop+wear);
        float ash=smoothstep(.31,1.2,.68*thread+.91*wear+.37*fibre*fine);
        float3 dark=id==8?float3(.024,.018,.013):float3(.009,.005,.003);
        float3 light=id==8?float3(.079,.067,.057):float3(.022,.014,.009);
        float3 strands=lerp(dark,light,lerp(.14,ash,mid))*
                       clamp(.9+.21*fibre*fine+.42*thread+.28*wear,.52,1.62);
        dye=lerp(dye,strands,.973*zone);
        rough=lerp(rough,.695+.07*thread,zone);
        slopes+=zone*float2(.091*fibre*fine,.095*thread);
    }
    if(id==16){
        float temple=smoothstep(43,53,abs(faceMM.x))*smoothstep(-86,-53,faceMM.z);
        float seam=temple*(1-smoothstep(2,19,abs(y-4)));
        float fade=smoothstep(-91,-45,faceMM.z);
        float3 base=lerp(float3(.033,.019,.014),float3(.336,.150,.087),fade);
        dye=lerp(dye,base*(1+.11*thread+.08*wear),seam*.73);
        rough=lerp(rough,.56+.04*thread,seam);
        slopes*=1-.9*seam;
    }
    if(id==9||id==12||id==15||id==22||id==24||id==29){
        float u=faceMM.x;
        float root=-y+.34*abs(u);
        float ends=id==22||id==9?-195:-153;
        float tuft=smoothstep(43,69,root)*smoothstep(ends-18,ends+32,y);
        tuft*=(1-smoothstep(49,83,abs(u)))*smoothstep(-51,-12,faceMM.z);
        tuft*=saturate(head*1.32)*(1-metal);
        float wave=u*(1-.00175*y)+2.05*sin(.092*y+.139*u)+.14*faceMM.z;
        float bristle=.32*sin(wave*.89)+.27*sin(wave*1.91+.37*y)+.44*thread;
        float copper=(id==9||id==22||id==24)?1:0;
        float3 whisker=copper>.5?float3(.088,.032,.012):float3(.013,.009,.007);
        float3 strand=whisker*clamp(.56+5.3*lum,.53,1.5)*(1+mid*(.56*bristle+.29*wear));
        dye=lerp(dye,strand,.77*tuft);
        rough=lerp(rough,.635+.12*bristle,tuft);
        slopes.x+=tuft*mid*.2*bristle;
    }
    [branch] if(id==28)eaglePaint(faceMM,head,px,wear,thread,skin,dye,rough,slopes);
    if(id==22){
        // Tie back the hair at the existing raised brow band, which has
        // a strip of forehead pigment baked through its centre.
        float seam=y-32-.0012*faceMM.x*faceMM.x;
        float tie=tailorStroke(seam,12,px*1000)*head;
        float dart=tailorStroke(abs(seam)-9,1.32,px*1000);
        dye=lerp(dye,float3(.045,.015,.006)*(.91+.19*thread+.22*wear+.59*dart),tie);
        rough=lerp(rough,.57+.08*thread,tie);
        skin*=1-tie;
    }
    [branch] if(id==6||id==22||id==50||id==52||id==53||id==54||id==55||id==56||
                id==57||id==60||id==69||id==77||id==111||id==112||id==113)
        fieldGroom(id,faceMM,head,fine,thread,wear,dye,rough,slopes);
    if(id==50){
        float band=head*tailorStroke(y-(46+.034*faceMM.x),9.2,px*1000)*(1-metal);
        float braid=sin(faceMM.x*1.36+faceMM.z*.53+sin(.8*y))*fine;
        float fleck=step(.64,sin(.19*faceMM.x-.087*faceMM.z))*step(.05,braid);
        float3 cord=lerp(float3(.085,.009,.008),float3(.354,.166,.055),fleck);
        dye=lerp(dye,cord*(1+.43*braid+.18*thread),band);
        slopes.y+=.145*band*braid;
    }
    [branch] if(id==45||id==46||id==47||id==48){
        // The source tricorn has a strip of scalp colour across the crown.
        // The front and back faces of both upturned edges share one dye.
        float hat=head*smoothstep(id==46?27:18,id==46?44:38,y);
        float3 felt=id==45?float3(.155,.073,.033):float3(.009,.012,.022);
        float brass=smoothstep(.017,.091,dye.r-dye.b)*smoothstep(.045,.144,lum);
        float coverage=hat*(id==46?.94:id==45?.77:.51*(1-brass));
        float nap=.13*thread+.19*wear+.34*ridge;
        dye=lerp(dye,felt*clamp(.85+nap+.22*saturate(7*lum),.37,1.48),coverage);
        rough=lerp(rough,.736+.09*thread,coverage);
        if(id==45){
            float shirt=fabric*smoothstep(1.03,1.19,p.y)*smoothstep(.044,.19,lum)*
                        smoothstep(.008,.049,dye.b-dye.r);
            dye=fieldPigment(dye,float3(.82,.81,.78),.82*shirt);
            dye*=1-shirt*(.51-.14*ridge);
        }
        if(id==47||id==48){
            float coat=fabric*smoothstep(.043,.21,dye.r-dye.g);
            dye*=1-coat*float3(.31,.36,.39);
        }
    }
    [branch] if(id==7||id==11||id==22){
        float body=smoothstep(.24,.49,p.y)*(1-smoothstep(1.36,1.51,p.y));
        float red=smoothstep(.017,.112,dye.r-dye.b);
        if(id==11){
            // The two sleeves were different colours on the same tunic.
            float cuff=smoothstep(.17,.245,x)*(1-smoothstep(.56,.65,x))*smoothstep(1.04,1.16,p.y);
            float ochre=cuff*red*smoothstep(.17,.29,dye.g/max(.003,dye.r))*(1-metal);
            dye=lerp(dye,float3(.126,.012,.008)*clamp(.41+3.87*lum,.43,1.8),ochre);
        }else{
            float cloak=body*red*(1-saturate(skin+metal+region.y));
            dye*=1-cloak*float3(.53,.49,.43);
        }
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
        // Preserve the coloured badges. The berets in the source albedo
        // range from light mint and turquoise to a striped field pattern.
        if(id==65||id==73||id==88||id==93||id==100||id==94){
            float wool=head*smoothstep(21,43,y)*(1-saturate(metal));
            float3 cloth=id==93||id==100?float3(.084,.009,.017):
                         id==94?float3(.013,.018,.027):float3(.011,.029,.022);
            float knit=clamp(.73+.19*wear+.14*thread+.23*ridge+.51*saturate(lum*5),.34,1.71);
            dye=lerp(dye,cloth*knit,wool*.88);
            rough=lerp(rough,.778+.11*thread,wool);
        }
        if(id==82){
            // Replace the baked, illegible lettering on the chest patch
            // with a blank woven panel between the shoulder straps.
            float panel=max(abs(p.y-1.354)-.023,x-.043-.29*(p.y-1.354));
            float tape=(1-smoothstep(-.002,.003,panel))*smoothstep(.113,.146,p.z);
            float piping=tailorStroke(panel+.005,.00125,px)*mid;
            float3 loop=float3(.026,.023,.014)*(.85+.36*thread+.14*wear+.37*piping);
            dye=lerp(dye,loop,tape);
            rough=lerp(rough,.83+.06*thread,tape);
            slopes.y+=tape*(.12*piping+.095*thread);
        }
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
        if(id==41){
            // Keep the actual rigid visor and dark eye slots. Oxidised
            // steel recesses and a narrow chased rim relieve the flat silver.
            float brow=y-24+.00065*faceMM.x*faceMM.x;
            float guard=head*plate*smoothstep(-148,-94,y)*(1-smoothstep(7,27,y));
            float trim=head*plate*tailorStroke(brow,2.65,px*1000);
            dye*=1-plate*(.27-.13*ridge)-guard*(.33-.17*wear);
            dye=lerp(dye,float3(.32,.152,.046)*(.81+.27*ridge+.16*wear),trim);
            rough=lerp(rough,.459+.118*wear-.13*ridge,guard);
            slopes.y+=.16*trim*sign(brow);
        }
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
        // Work in the registered chest frame so the two lapels meet at
        // their actual overlap. The taekwondo dobok has a black V collar.
        float drop=-faceMM.y;
        float centre=id==56?7:id==53?6:2;
        float tip=id==56?242:id==53?260:id==52?243:226;
        float taper=id==56?.53:id==54?.63:.43;
        float across=abs(faceMM.x-centre)+(drop-tip)*taper;
        float front=smoothstep(-.066,-.006,p.z)*smoothstep(72,108,drop)*(1-smoothstep(285,322,drop));
        float band=front*tailorStroke(across-18,19,1000*px);
        float seam=tailorStroke(across-33,1.2,1000*px)+tailorStroke(across-27,1.05,1000*px);
        float edge=tailorStroke(across-37,2.7,1000*px);
        if(id==56){
            float3 black=float3(.011,.011,.014)*(.94+.19*rib+.27*thread+.38*seam);
            dye=lerp(dye,black,.99*band);
            skin*=1-band;
        }else dye*=1+band*(.08-.24*seam-.33*edge);
        slopes.x+=band*sign(faceMM.x-centre)*(.17*edge-.051*seam);
        rough=lerp(rough,.794+.09*thread,band);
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
