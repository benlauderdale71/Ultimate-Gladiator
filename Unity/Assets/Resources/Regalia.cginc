#ifndef GLADIATORS_REGALIA
#define GLADIATORS_REGALIA
// The legacy scans pack the helmet, hair and torso into one chart. All
// cut lines live on the rest mesh. Measurements on the head are in mm
// at 64 mm pupil spacing and the garment layout below is in metres.
float stampLine(float d,float r,float px){
    float edge=max(.29,.65*px);
    return 1-smoothstep(r-edge,r+edge,abs(d));
}
void regaliaFinish(float rig,float3 b,float3 p,float span,float skin,float eyes,
    float cloth,float recess,float ridge,float weather,inout float3 baseColor,
    inout float rough,inout float metal,inout float ao,inout float2 slope){
    float3 c=baseColor;
    float lumo=dot(c,float3(.254,.665,.081));
    float x=abs(p.x),y=p.y,z=p.z;
    float px=max(.1,1000*span);
    float nearView=1-smoothstep(1.8,5.9,px);
    float fibre=1-smoothstep(.56,2.35,px);
    float warmth=(c.r-c.b)/max(.012,lumo);
    float stamp=saturate(.68+1.2*ridge-1.3*recess);
    float dyed=(1-skin)*(1-eyes)*(1-metal);
    float fabric=dyed*max(cloth,.65)*(1-smoothstep(-169,-108,y));
    float patina=.86+.21*weather+.18*ridge-.16*recess;

    // Keep the chin and neck in the same palette. The SEAL's camouflage
    // shader used to desaturate the exposed throat along with the equipment.
    // The Nubian scan has cyan reflections and a pale shoulder seam baked in.
    [branch] if(rig==17&&y< -85&&y> -395){
        float neck=smoothstep(89,113,-y)*(1-smoothstep(174,220,-y))*
                   (1-smoothstep(38,57,x))*smoothstep(-158,-99,z);
        float blueSpill=smoothstep(.004,.055,c.g-c.r)*smoothstep(.004,.047,c.b-c.r);
        float shoulder=smoothstep(120,155,-y)*(1-smoothstep(235,283,-y))*
                       smoothstep(111,152,x)*(1-smoothstep(278,339,x));
        float upperChest=smoothstep(167,189,-y)*(1-smoothstep(226,263,-y))*
                         (1-smoothstep(16,31,abs(p.x-.16*(y+192))))*smoothstep(-77,-38,z);
        float bleed=max(shoulder,upperChest)*smoothstep(.014,.072,lumo);
        float tissue=saturate(max(neck,.97*bleed)*(1-.38*metal));
        float3 brown=float3(.154,.062,.035)*clamp(.78+.73*lumo+.17*ridge-.21*recess,.61,1.19);
        c=lerp(c,brown,tissue);
        rough=lerp(rough,.53,tissue);
        c=lerp(c,float3(.21,.113,.053)*(.79+.81*lumo),blueSpill*smoothstep(96,146,-y));
    }
    // The dark, inside edges carry the weight of the folds. Keep metallic
    // fittings and shirt fronts independent of the body-wide dyes.
    [branch] if(fabric>.002){
        float3 yarn=float3(1,1,1);
        float red=smoothstep(.016,.074,c.r-max(c.g,c.b));
        float blue=smoothstep(.004,.049,c.b-c.r);
        if(rig==0)yarn=lerp(float3(.92,.84,.71),float3(.72,.48,.47),red);
        if(rig==1)yarn=lerp(float3(.67,.76,.88),float3(.87,.66,.54),red);
        if(rig==3)yarn=float3(.79,.755,.697);
        if(rig==4)yarn=float3(.79,.74,.67);
        if(rig==5)yarn=lerp(float3(.88,.83,.751),float3(.66,.45,.38),red);
        if(rig==6)yarn=lerp(float3(.9,.87,.85),float3(.692,.42,.401),red);
        if(rig==7)yarn=float3(.73,.65,.62);
        if(rig==8)yarn=float3(.72,.74,.86);
        if(rig==9)yarn=lerp(float3(.91,.81,.63),float3(.7,.63,.71),blue);
        if(rig==10)yarn=float3(.73,.62,.56);
        if(rig==11)yarn=float3(.83,.77,.7);
        if(rig==12)yarn=lerp(float3(.84,.73,.55),float3(.55,.76,.7),blue);
        if(rig==14)yarn=float3(.74,.51,.6);
        if(rig==15)yarn=float3(.71,.54,.43);
        if(rig==16)yarn=lerp(float3(.89,.77,.67),float3(.63,.60,.657),blue);
        if(rig==17)yarn=float3(.82,.789,.676);
        if(rig==18)yarn=lerp(float3(.76,.6,.67),float3(.72,.496,.61),red);
        if(rig==19)yarn=lerp(float3(.88,.78,.68),float3(.71,.695,.829),blue);
        c*=1+fabric*(yarn*patina-1);

        if(rig==13){
            float2 plaid=float2(b.x+.41*b.z+.208*b.y,b.y-.24*b.x-.31*b.z)*8.5;
            float2 crossStripe=abs(frac(plaid+.5)-.5);
            float2 check=1-smoothstep(.189,.224,crossStripe);
            float2 accent=1-smoothstep(.004,.022,abs(crossStripe-.281));
            float3 wool=lerp(float3(.018,.024,.036),float3(.027,.074,.061),.45*(check.x+check.y));
            wool=lerp(wool,float3(.188,.039,.018),max(accent.x,accent.y)*nearView);
            float sash=smoothstep(.66,.94,b.y)*(1-smoothstep(1.4,1.51,b.y))*(1-smoothstep(.16,.36,abs(b.x)));
            c=lerp(c,wool*clamp(.29+7*lumo,.47,2.1),sash*fabric*.81);
        }
        if(rig==9||rig==12||rig==14||rig==18){
            // Embossed overlap and paired laces across a scale or lamellar front.
            float rowHeight=rig==9?.033:rig==18?.027:.039;
            float phase=(b.y-.074*abs(b.x))/rowHeight;
            float2 grid=float2((b.x+.16*b.z)/.031+.5*floor(phase),phase);
            float2 plateUV=frac(grid);
            float camber=(rig==9?.72:.12)*(plateUV.x-.5)*(plateUV.x-.5);
            float margin=plateUV.y-camber;
            float dark=stampLine(32*margin-2,1.1,px);
            float glint=stampLine(32*margin-3.8,.77,px);
            float stud=stampLine(length((float2(abs(plateUV.x-.5),plateUV.y)-float2(.268,.69))*float2(31,35)),1.28,px);
            float apron=smoothstep(.797,.954,b.y)*(1-smoothstep(1.282,1.408,b.y))*
                (1-smoothstep(.13,.205,abs(b.x)))*smoothstep(.024,.137,b.z)*fabric*nearView;
            float3 tint=rig==9?float3(.226,.141,.059):rig==12?float3(.057,.049,.041):float3(.082,.027,.022);
            float3 scales=lerp(c,tint*clamp(.36+lumo*5,.42,1.56),rig==9?.72:.32);
            scales*=.95-.35*dark+.25*glint;
            scales=lerp(scales,float3(.354,.237,.092),stud*.81);
            c=lerp(c,scales,apron);
            slope.y+=apron*(.1*glint-.17*dark);
            rough=lerp(rough,.43-.13*stud,apron);
            metal=lerp(metal,rig==9?.59:.28,apron);
        }
    }
    [branch] if(rig==13&&y<177&&y> -425&&x<253&&z> -243){
        // Rest-space jaw edge. Preserve the lips and nasolabial folds, but
        // replace the scan's full beard with short dark follicles on skin.
        float depth=-y+.0051*x*x;
        float lips=(1-smoothstep(4,9,abs(y+58+.004*x*x)))*(1-smoothstep(19,29,x));
        float chin=smoothstep(54,71,depth)*(1-lips)*(1-smoothstep(67,90,x))*
                   smoothstep(-67,-26,z)*(1-smoothstep(94,108,depth))*(1-eyes);
        float grit=frac(52.982*frac(dot(floor(float2(p.x+.43*z,y-.35*z)*1.21),float2(.06711,.00584))));
        float stubble=smoothstep(.66,.96,grit)*fibre;
        float crease=1-.21*stampLine(y+69+.003*x*x,2,px)*(1-smoothstep(8,22,x));
        float chinPlane=exp2(-dot(float2(x/21,(y+79)/9),float2(x/21,(y+79)/9)));
        float3 jawTone=float3(.199,.087,.052)*clamp(.71+1.63*lumo,.76,1.23);
        jawTone*=crease*(1-.49*stubble-.084*(1-fibre))*(1+.14*chinPlane-.59*smoothstep(78,102,depth));
        c=lerp(c,jawTone,chin);
        rough=lerp(rough,.58+.11*stubble,chin);
        slope=lerp(slope,.038*float2(stubble,grit*fibre),chin);
        float scalp=smoothstep(14,31,y)*(1-smoothstep(.041,.156,lumo));
        float wave=sin(.52*p.x+.18*z+2*sin(.114*y+.021*z));
        c=lerp(c,float3(.043,.021,.011)*(.45+8*lumo)*(1+.27*wave*nearView),scalp);
        // Fold the retained chest surface into the shoulder plaid. The fold
        // runs under the beard's former tip, past the circular cloak pin.
        float seam=-y+.46*x;
        float collar=smoothstep(132,144,seam)*smoothstep(-421,-333,y)*
                     smoothstep(-92,-35,z)*(1-smoothstep(176,249,x))*(1-smoothstep(-116,-83,y));
        float throat=smoothstep(90,101,depth)*(1-smoothstep(83,107,x))*smoothstep(-91,-32,z)*
                     (1-smoothstep(143,157,seam));
        c=lerp(c,float3(.072,.033,.021)*(.67+1.28*lumo),throat);
        float fold=sin(.104*seam+.022*z);
        float2 sett=float2(p.x+.38*y+.37*z,y-.41*p.x-.32*z+4*fold)/101;
        float2 lineDist=abs(frac(sett+.5)-.5);
        float2 broad=1-smoothstep(.172,.208,lineDist);
        float2 redBand=1-smoothstep(.009,.029,abs(lineDist-.29));
        float3 wool=lerp(float3(.009,.013,.023),float3(.021,.067,.056),.5*(broad.x+broad.y));
        wool=lerp(wool,float3(.173,.033,.018),max(redBand.x,redBand.y)*.87);
        wool*=(.79+.32*fold+.15*ridge-.14*recess)*(.91+weather*.21);
        float2 pos=float2(p.x-46,y+223);
        float radius=length(pos);
        float pin=stampLine(radius,25,px);
        float key=stampLine(radius-21,1.6,px)+stampLine(radius-8,2,px);
        float crossMark=stampLine(abs(pos.x)-abs(pos.y),2.2,px);
        float3 brass=float3(.323,.185,.073)*(.39+.89*key+.67*crossMark+.21*weather);
        c=lerp(c,lerp(wool,brass,pin),collar);
        metal=lerp(metal,.72*pin,collar);
        rough=lerp(rough,.84-.49*pin,collar);
        slope=lerp(slope,lerp(float2(.074,.18)*cos(.104*seam+.022*z),.018*pos,pin),collar);
    }
    if(rig==2){
        // Dark ceramic plates, charcoal webbing and subdued pigment.
        float exposedFace=smoothstep(-54,-13,z)*(1-smoothstep(44,71,x))*
                          smoothstep(-106,-80,y)*(1-smoothstep(26,42,y));
        float neck=smoothstep(98,118,-y)*(1-smoothstep(146,177,-y))*
                   (1-smoothstep(56,84,x))*smoothstep(-149,-99,z);
        neck*=smoothstep(.012,.054,lumo)*(1-metal);
        float cover=(1-max(exposedFace,neck))*(1-eyes);
        float web=1-smoothstep(.002,.005,abs(frac(b.y/.044)*.044-.004));
        web*=smoothstep(.96,1.086,b.y)*(1-smoothstep(1.337,1.46,b.y))*nearView;
        c=lerp(c,(.53+.12*weather-.13*web)*lerp(c,lumo*float3(.96,1.002,1.061),.66),cover);
        rough=lerp(rough,.686+.071*web-.154*metal,cover*.8);
        // The reference operator uses a different skeleton from the
        // expansion uniforms. Limit the webbing to the front plate
        // carrier, with a curled upper lip and recessed bar tacks.
        [branch] if(b.z>.103 && abs(b.x)<.16 && b.y>1.036 && b.y<1.362){
            float carrier=smoothstep(.103,.145,b.z)*(1-smoothstep(.127,.16,abs(b.x)))*
                 smoothstep(1.036,1.074,b.y)*(1-smoothstep(1.337,1.362,b.y))*cover*(1-metal)*nearView;
            float row=(frac((b.y+.07*b.x*b.x)/.0508+.5)-.5)*50.8;
            float tack=(frac(b.x/.038+.5)-.5)*38;
            float band=stampLine(row,12.7,px);
            float sew=stampLine(tack,1.4,px)*band;
            float curl=stampLine(row-11,2.3,px)-stampLine(row+13,3,px);
            c*=1+carrier*(.105*band-.29*sew+.238*curl);
            slope.y+=.135*carrier*curl;
            rough=lerp(rough,.762+.065*weather,.59*carrier*band);
        }
        float tendon=stampLine(x-43-.27*(y+130),6,px);
        float3 throat=float3(.215,.097,.059)*clamp(.64+1.22*lumo+.12*tendon-.21*recess,.44,1.18);
        c=lerp(c,throat,neck);
        rough=lerp(rough,.536,neck);
    }
    if(rig==3||rig==9){
        float mane=smoothstep(53,96,-y)*(1-smoothstep(172,245,-y));
        mane*=smoothstep(48,76,x)*(1-smoothstep(210,262,x))*(1-metal);
        float scarf=rig==9?smoothstep(97,150,-y)*(1-smoothstep(210,278,-y)):0;
        float mantle=rig==9?max(mane,scarf):mane;
        float cool=smoothstep(.002,.028,c.b-c.r);
        float3 shade=rig==9?float3(.52,.631,.84):float3(1.39,.988,.693);
        c=lerp(c,shade*lumo*(.81+.39*stamp),mantle*(rig==9?.84*cool:.72));
    }
    // Shoulder, belt and weapon materials are finished above. Include
    // only the projected extent of the longer hanging Norse locks.
    [branch] if(y<(rig==3?-305:-225) || y>355 || x>235 || z< -314 || z>170){
        baseColor=max(.0013,c);return;
    }
    float warm=smoothstep(.24,.64,warmth);
    float cast=smoothstep(-48,-12,z)*(1-smoothstep(43,82,x));
    float cap=smoothstep(15,34,y);
    float ink=1-smoothstep(.026,.116,lumo);
    if(rig==0||rig==3||rig==4||rig==5||rig==6||rig==14){
        bool bronze=rig==0;
        float plate=cap;
        if(rig==0)plate=max(plate,smoothstep(9,19,x)*smoothstep(7,23,-y)*smoothstep(-115,-78,y));
        if(rig==3)plate=max(plate,(1-smoothstep(7,14,x))*smoothstep(-49,-36,y)*smoothstep(10,30,z));
        float stopAt=bronze?150:rig==6?108:rig==14?90:195;
        plate*=1-smoothstep(stopAt-21,stopAt,y);
        plate*=max(.34+.66*metal,smoothstep(.047,.13,lumo))*(1-eyes);
        // The chased rim has a pair of rolled edges, then an alternating
        // punched stud and leaf impression following the curved band.
        float along=p.x+.51*sign(p.x)*max(0,-z);
        float band=y-(bronze?20:rig==3?24:rig==6?28:29)-.077*x;
        float u=frac(along/23+.5)-.5;
        float edge=max(stampLine(band-2,1.22,px),stampLine(band-14,1.18,px));
        float groove=max(stampLine(band-4,.82,px),stampLine(band-16,.82,px));
        float boss=stampLine(length(float2(23*u,band-8)),2.05,px);
        float tooling=stampLine(band-8-3.45*abs(2*u),.81,px);
        float polish=saturate(edge+boss+.53*tooling)*nearView;
        float3 alloy=bronze?float3(1.49,1,.498):float3(.95,1.018,1.087);
        float3 castTone=alloy*clamp(.012+lumo*.81,.011,.43)*(.72+.42*stamp+.2*weather);
        c=lerp(c,castTone,plate*(bronze?.72:.59));
        c*=1+plate*(.12*ridge-.14*recess-.39*groove*nearView);
        c=lerp(c,float3(.351,.219,.072)*(.8+.5*stamp),polish*plate*(bronze?.75:.57));
        metal=lerp(metal,.835,plate*.84);
        rough=lerp(rough,.467-.138*polish+.067*recess,plate);
        slope+=float2(-.41*u*boss,.17*(edge-groove))*plate*nearView;
        float shade=cast*smoothstep(-27,-6,y)*(1-smoothstep(4,19,y));
        ao*=1-shade*(bronze?.56:.29);
        if(bronze)c*=1-.49*shade;
        if(rig==0||rig==6){
            float plume=smoothstep(stopAt-24,stopAt+15,y)*(1-metal);
            float tuft=sin(.55*p.x-.092*z+.65*sin(y*.124+1.9));
            c=lerp(c,c*(rig==0?float3(.79,.436,.384):float3(.554,.501,.473))*(1+.21*tuft*nearView),plume);
        }
    }
    if(rig==3||rig==5||rig==9||rig==12||rig==8){
        // Fold the fine loops back into their mean at distance. Long
        // chin locks continue below the original facial color projection.
        float root=-y+.28*x;
        float beard=smoothstep(48,69,root)*(1-smoothstep(63,98,x))*smoothstep(-30,4,z)
            *smoothstep(rig==3?-305:-184,rig==3?-181:-131,y)*(1-metal)*(1-eyes);
        if(rig==3)beard*=lerp(1,smoothstep(.163,.197,b.z),smoothstep(158,222,-y));
        float whisker=smoothstep(40,52,root)*(1-smoothstep(52,69,root))*(1-smoothstep(37,58,x));
        beard=max(beard,whisker*cast*(1-skin)*.84);
        [branch] if(beard>0){
        float group=p.x+.059*y+.55*sin(.062*y)+1.76*sin(.152*p.x+.026*y)+.173*z;
        float wave=sin(.487*group+.77*sin(.084*y+2.52*group));
        float lock=sin(.21*group+.68*cos(y*.028+.05*p.x));
        float strand=sin(2.23*group+.07*y)*sin(1.1*group-.027*y);
        float3 hair=rig==3?float3(.095,.038,.015):rig==5?float3(.291,.246,.204):
            float3(.015,.011,.01);
        float val=clamp(.385+(rig==5?2.37:rig==3?5.47:7.35)*lumo,.36,2.06);
        float clump=1+.168*lock+nearView*(.22*wave+.25*strand*fibre);
        [branch] if(rig==3 && beard>.002){
            float ends=smoothstep(99,214,-y);
            float trace=sin(.802*group+.063*y+.57*wave);
            // Break up broad dark strips without making new moving
            // highlights on top of the individually simulated fibres.
            val=lerp(val,clamp(.54+.69*val,.56,1.77),ends*.74);
            clump+=ends*nearView*(.114*trace-.103*lock);
            slope.x+=.055*ends*beard*nearView*trace;
        }
        c=lerp(c,hair*val*clump*patina,beard*(rig==3||rig==9?.82:.62));
        rough=lerp(rough,.66+.068*wave*nearView,beard);
        slope.x+=beard*nearView*(.094*wave+.061*strand*fibre);
        }
    }
    if(rig==8||rig==9||rig==12||rig==15||rig==16){
        float textile=cap*(1-metal);
        // Follow the diagonal wrap above both brows. At the temples the silk
        // drops behind the ears, so a horizontal cut would stain the forehead
        // and leave a band of the original dye along the hanging end.
        if(rig==8){
            float foldEdge=y+.79*x;
            float binding=max(smoothstep(55,73,foldEdge),smoothstep(63,91,x));
            float orange=smoothstep(.025,.122,c.r-c.b)*(1-smoothstep(.078,.195,c.b/max(.023,c.r)));
            // At the back the grey tie belongs to the fan, even where the
            // original surface assigned a reflective finish to its threads.
            float tie=smoothstep(100,148,y)*smoothstep(82,141,-z);
            textile=max(binding*orange*(1-metal),tie);
            metal*=1-tie;
            rough=lerp(rough,.69,textile);
        }
        float3 swatch=rig==8?float3(.79,.71,.66):rig==9?float3(.456,.35,.54):
            rig==12?float3(.953,.853,.72):rig==15?float3(.863,.734,.613):float3(.596,.565,.56);
        float pleat=sin(y*.285+p.x*(rig==8?.222:.066)-.041*z+weather);
        c*=1+textile*(swatch*(1+.117*pleat*nearView)-1);
        slope.y+=.059*pleat*nearView*textile;
        if(rig==8){
            // Saffron silk and a small chased brooch at the crossing fold.
            float silk=textile;
            float fold=sin(.263*(y-.72*p.x+.11*z)+.61*sin(y*.21+.19*p.x));
            float yarn=sin(1.62*(y-.81*p.x+.11*z)+.9*fold);
            float fan=smoothstep(276,364,y-.67*z-.44*p.x);
            float pleats=sin(22*atan2(y-148,83-p.x-.35*z)+.63*fold);
            float3 saffron=float3(1.61,.386,.048)*clamp(lumo,.028,.38)*
                            (.83+.16*fold+.089*yarn*fibre+.12*stamp+.135*pleats*fan*nearView);
            c=lerp(c,saffron,silk*.84);
            float2 delta=float2(p.x-7,y-105);
            float radius=length(delta);
            float petals=cos(8*atan2(delta.y,delta.x+.0001));
            float gem=stampLine(radius,5,px);
            float boss=stampLine(radius-11-2*petals,2,px);
            float pin=stampLine(radius,11+2*petals,px)*smoothstep(-46,-18,z);
            float3 alloy=lerp(float3(.49,.25,.082)*(.74+.88*boss),float3(.31,.135,.057),gem);
            c=lerp(c,alloy,pin);
            rough=lerp(rough,.313,pin);metal=lerp(metal,.78,pin);
            slope+=pin*delta*.02;
            slope.y+=silk*(.08*fold+.036*yarn*fibre+.091*pleats*fan*nearView);
        }
    }
    if(rig==10){
        float fan=smoothstep(-60,23,y)*smoothstep(68,104,x);
        c=lerp(c,c*float3(.79,.608,.42),fan);
        c*=1-.3*cast*smoothstep(-18,-3,y)*(1-smoothstep(3,11,y));
    }
    if(rig==1||rig==18){
        float vermilion=smoothstep(.048,.28,c.r-c.g)*warm*(1-skin)*(1-eyes);
        c*=1-vermilion*float3(.143,.274,.23);
        rough=lerp(rough,.299+.14*recess,vermilion*.65);
    }
    if(rig==1){
        // Matte indigo lining under the separate lacquer guard. Restrict
        // the gilding to the raised crescent, clear of the red crown braid.
        float liner=smoothstep(94,122,-y)*(1-smoothstep(168,204,-y))*
                    (1-smoothstep(49,87,x))*smoothstep(-129,-67,z);
        c=lerp(c,float3(.012,.016,.03)*clamp(.62+3*lumo,.72,1.93),liner*.93);
        float horn=smoothstep(88,131,y)*max(smoothstep(40,74,x),smoothstep(136,187,y));
        float3 gold=float3(1.38,.88,.373)*clamp(lumo,.031,.46)*(.82+.29*stamp);
        c=lerp(c,gold,horn*.86);
        metal=lerp(metal,.706,horn);
        rough=lerp(rough,.391+.135*recess,horn);
    }
    baseColor=max(.0013,c);rough=clamp(rough,.19,.924);
}
#endif
