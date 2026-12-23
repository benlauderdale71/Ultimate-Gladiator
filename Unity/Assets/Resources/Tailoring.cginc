// Signed-distance bands in bind metres. Keep the silhouette and material
// transitions stable across LODs, especially as the ankle and heel rotate.
float4 _RightSole,_LeftSole,_SoleOffset;
float piping(float d,float r,float px){
    return 1-smoothstep(max(0,r-px*.55),r+px*.66,abs(d));
}
void tailor(float id,float3 p,float3 bindNormal,float px,float fabric,float metal,
            float skin,float face,float eye,float ridge,float hollow,float patina,
            float3 detail,float3 meanColor,inout float3 color,inout float rough,inout float3 normal){
    float y=p.y;
    float nearView=1-smoothstep(.0011,.0048,px);
    float visible=1-smoothstep(.0045,.012,px);
    float guard=(1-eye)*(1-face);
    float cloth=fabric*guard;
    // Reinforce existing embroidery, engraved edges, buckles and folds
    // using two bands from the artist maps, not screen-space sharpening.
    float3 delta=clamp(detail-meanColor,-.115,.115);
    float relief=dot(delta,float3(.23,.64,.13));
    float etched=saturate(1-skin-eye)*saturate(.35+.7*metal+.56*cloth);
    color*=1+visible*etched*clamp(1.64*relief,-.16,.17);
    float polish=metal*guard*saturate(.78*ridge+1.38*relief);
    float3 alloy=lerp(float3(.76,.85,.97),float3(1,.75,.39),smoothstep(.045,.225,detail.r-detail.b));
    color=lerp(color,alloy*sqrt(max(.002,color)),.27*polish);
    color*=1-.17*hollow*etched;
    rough+=.074*hollow*etched-.116*polish;
    float wear=grain3(p*float3(97,64,106)+id);
    float fleck=grain3(p*float3(158,270,116)+.17*wear);
    float scuff=metal*visible*smoothstep(.58,.83,wear*.53+fleck*.47)*(.39+.61*ridge);
    color+=scuff*.088*alloy;
    rough+=scuff*.14;
    // A garment's pile changes direction along bends. Use the existing
    // normals for the folded shape and resolve individual yarns only up close.
    float2 uv=p.xy+float2(.61,-.31)*p.z;
    float linen=(id==4||id==5||id==6||id==15||id==17);
    float silk=(id==1||id==8||id==9||id==12||id==14||id==18);
    float wool=(id==3||id==11||id==13||id==16);
    float2 yarn=uv*float2(1280,1490)*(1+.28*silk-.25*wool);
    float grain=sin(yarn.x+.42*sin(yarn.y))*.54+cos(yarn.y+.58*sin(yarn.x))*.46;
    float warp=sin(dot(uv,float2(283,-411))+3.5*wear);
    float weave=cloth*(nearView*grain*.119+visible*warp*.031);
    color*=1+weave+cloth*((.13+.11*wool)*(wear-.5)+.07*linen*(fleck-.5));
    rough+=cloth*(.061*wool-.081*silk+.027*linen)-.43*weave;
    normal=normalize(normal+float3(.56,-.38,.19)*weave);
    // Warp and weft sit on different levels. Change weave direction
    // across curved panels, and fade microstructure before it aliases.
    float2 cutUV=float2(uv.x+.16*uv.y,uv.y-.11*uv.x);
    float twillPhase=dot(cutUV,float2(402+id*4,321))+.54*warp;
    float twill=sin(twillPhase)*(.55+.45*cos(193*cutUV.y));
    float basket=sin(491*cutUV.x)*sin(503*cutUV.y);
    float rib=lerp(basket,twill,saturate(wool+.63*silk+.18));
    float seamMask=cloth*visible*saturate(.95-skin)*smoothstep(.215,.58,y);
    float fibers=seamMask*(.074*nearView*grain+.056*rib+.11*(fleck-.5));
    color*=1+fibers;
    rough+=.044*seamMask*(wool-silk)-.46*fibers;
    normal=normalize(normal+float3(fibers,-fibers*.48,fibers*.23));
    float valley=saturate(hollow*1.33+max(0,-relief));
    color*=1-.085*seamMask*valley;
    // Friction at the shoulders, cuffs and moving knee folds.
    float zone=smoothstep(.18,.39,abs(p.x))*smoothstep(.87,1.12,y)+
        (1-smoothstep(.024,.119,abs(y-.49)))*smoothstep(.054,.14,abs(p.x));
    float nap=seamMask*zone*saturate(.48*ridge+.82*wear);
    color=lerp(color,color*1.14+float3(.012,.008,.004),nap*.73);
    rough-=nap*.085;
    // Gold braid, contrasting thread and bound hems. Keep metal plates,
    // arms, bare thighs and the inner drape out of the trim mask.
    if(id==4||id==5||id==6||id==8||id==9||id==12||id==15||id==16||id==18){
        float hem=id==4?.54:id==5?.48:id==6?.62:id==8?.68:id==9?.59:id==12?.63:id==15?.60:id==16?.65:.69;
        float t=y-hem-.019*cos(uv.x*15+id);
        float thread=cloth*visible*(1-smoothstep(.215,.31,abs(p.x)))*smoothstep(.06,.115,length(p.xz));
        float binding=piping(t,.004,px)+piping(t-.023,.0024,px);
        float braid=piping(t-.012+.005*sin(uv.x*174),.0025,px);
        float pattern=thread*saturate(binding+braid*.83);
        float3 trim=id==5||id==16?float3(.42,.47,.53):float3(.69,.403,.128);
        color=lerp(color,trim*(.45+.55*patina)*(.82+.18*warp),pattern*.7);
        rough-=pattern*.114;
    }
    // Exposure, ankle wraps and footwear. Coordinates run from heel to toe
    // independently for each side and follow that side through a kick.
    if(y<.56){
        float4 last=p.x<0?_RightSole:_LeftSole;
        float position=dot(p.xz,last.xy)-last.z;
        float toe=.5+position/max(.12,last.w);
        float greave=(id==0||id==12||id==14||id==15);
        float wrapped=(id==3||id==5||id==13||id==16);
        float sandal=(id==0||id==6||id==8||id==10||id==11||id==17||id==19);
        float hide=(1-sandal)*(id==7?0:1);
        float border=lerp(.026,.015,sandal);
        float weltHeight=border+.002*sin(toe*8);
        float tread=(1-smoothstep(weltHeight-.003,weltHeight+.002,y))*(id==7?0:1);
        float welt=piping(y-weltHeight,.003,px)*(id==7?0:1);
        float stitch=piping(y-weltHeight-.005,.0015,px)*smoothstep(-.31,.21,sin(position*681))*nearView*hide;
        float shoe=hide*(1-smoothstep(.124,.189,y));
        color=lerp(color,color*.32+float3(.012,.009,.007),tread*.89);
        color+=welt*(.039+.044*patina)*float3(1,.78,.56)+stitch*float3(.18,.15,.116);
        float band=y+.091*abs(p.x);
        float fold=wrapped*smoothstep(.12,.172,y)*(1-smoothstep(.33,.39,y));
        float seam=piping(frac(band*27.2)-.5,.078,px*27.2)*fold;
        float lip=hide*piping(y-.139,.006,px);
        color*=1+fold*(.118*cos(band*171)-.28*seam)-.22*lip;
        float crease=shoe*exp2(-1560*(y-.092)*(y-.092))*(.5+.5*sin(161*y+13*wear));
        color*=1-.19*crease;
        rough=lerp(rough,.57+.22*tread+.1*wear,shoe*.73);
        if(id==2){
            float across=dot(p.xz,float2(last.y,-last.x))-(p.x<0?_SoleOffset.x:_SoleOffset.y);
            float cuff=.212+.007*sin(position*61);
            float upper=1-smoothstep(cuff-.006,cuff+.009,y);
            float edge=piping(y-cuff+.011,.006,px)+piping(y-.045,.003,px);
            float cap=piping(toe-.752+.086*abs(across)*12,.011,px/max(.12,last.w));
            float rubber=1-smoothstep(.03,.04,y);
            float lug=smoothstep(.18,.71,sin(position*293+across*28));
            float tongue=smoothstep(.43,.56,toe)*(1-smoothstep(.67,.78,toe))*smoothstep(.052,.082,y);
            float row=(y-.75*position)*54;
            float lace=piping(frac(row+abs(across)*19)-.5,.087,px*54);
            float eyelet=piping(abs(across)-.026,.004,px)*piping(frac(row)-.5,.14,px*54);
            float3 suede=float3(.073,.057,.039)*(.62+.55*wear+.25*fleck);
            suede*=1-.34*cap-.29*edge-.41*tongue;
            suede=lerp(suede,float3(.012,.012,.011)*(.65+.75*lug),rubber);
            suede+=tongue*(lace*(1-smoothstep(.025,.033,abs(across)))*.091+eyelet*.154);
            color=lerp(color,suede+.028*color,upper*.94);
            rough=lerp(rough,.75-.16*cap-.25*tongue*eyelet,upper);
        }
        float grit=(1-smoothstep(.028,.181,y))*(.46*fleck+.54*wear);
        color=lerp(color,float3(.21,.155,.097),.18*grit*(1-skin));
        float armor=greave*visible*(1-skin)*smoothstep(.128,.21,y)*(1-smoothstep(.395,.466,y));
        float rim=piping(y-.393,.005,px)+piping(y-.377,.002,px)+piping(y-.202,.004,px);
        color+=armor*rim*float3(.151,.086,.029);
        rough-=armor*(.069+.088*rim);
    }
}
