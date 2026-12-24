Shader "Gladiators/Tailored equipment" {
 Properties {
 _Chasing("Detail maps",2DArray)=""{}
 _Loom("Material scans",2DArray)="" {} }
 SubShader {
 Tags {"RenderType"="Opaque"}
 Cull Off
 CGPROGRAM
 #pragma editor_sync_compilation
 UNITY_DECLARE_TEX2DARRAY(_Chasing);
 #pragma target 4.0
 #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
 #include "Artisan.cginc"
 UNITY_DECLARE_TEX2DARRAY(_Loom);
 float _Style,_Wear;
 struct Input {float2 st;float4 part;float3 dye;float facing:VFACE;};
 void vert(inout appdata_full v,out Input o){
    UNITY_INITIALIZE_OUTPUT(Input,o);
    o.dye=v.color.rgb;o.st=v.texcoord.xy;o.part=v.texcoord1;
    float3 around=cross(float3(0,1,0),v.normal);
    v.tangent=float4(normalize(around+float3(.00001,0,0)),1);
 }
 void surf(Input i,inout SurfaceOutputStandard o){
    float2 uv=i.st,p=i.part.xy;
    float kind=i.part.z,job=i.part.w;
    float2 dist=min(p,1-p);
    float2 mm=dist*max(.01,length(fwidth(uv)))/max(.0001,fwidth(p));
    float2 coord=uv*float2(1,1.08);
    float px=max(.0002,length(fwidth(coord)));
    float fine=1-smoothstep(.002,.006,px);
    float4 scan=UNITY_SAMPLE_TEX2DARRAY(_Loom,float3(coord*(kind==3?1.2:kind==2?2.9:2.05),kind));
    float4 coarse=UNITY_SAMPLE_TEX2DARRAY(_Loom,float3(coord*.81,kind));
    float4 mottling=UNITY_SAMPLE_TEX2DARRAY(_Loom,float3(coord*1.74+float2(.24,.16),3));
    float3 base=i.dye;
    float metal=abs(kind-3)<.3?.72:0;
    float scale=clamp(1+(scan.b-.5)*(metal>.5?.64:1.12),.61,1.31);
    float rough=clamp((metal>.5?.41:kind==2?.63:.78)+.34*(scan.a-.5),.29,.94);
    float2 slope=(scan.rg-.5)*(metal>.5?.41:.76);
    float2 edgeWidth=max(fwidth(p),.001);
    float edge=min(dist.x/edgeWidth.x,dist.y/edgeWidth.y);
    float seam=1-smoothstep(.001,.003+px,min(mm.x,mm.y));
    float ax=mm.x<mm.y?uv.y:uv.x;
    float stitch=fine*(1-smoothstep(.0006,.0015+px,abs(min(mm.x,mm.y)-.007)))*smoothstep(-.34,.41,sin(812*ax));
    float trim=0,brass=0;
    if(job>.5&&job<2.5){
        // Lapped plates have a shaded underside, rolled lip, tie slots
        // and paired fasteners. Leather tabs remain matte between studs.
        float pitch=_Style==7?.104:_Style==10?.039:.065;
        float2 stud=float2((frac(uv.x/pitch)-.5)*pitch,(p.y-.80)*px/max(.001,fwidth(p.y)));
        float radius=_Style==10?.003:.0049;
        float rivet=1-smoothstep(radius-px*.34,radius+px*.45,length(stud));
        brass=rivet;
        slope+=rivet*stud/radius;
        float horizontal=1-smoothstep(.001,.003+px,abs(mm.y-.006));
        trim=horizontal*.62;
        scale*=lerp(.58,1,smoothstep(.035,.31,p.y))*(1-.48*seam);
        if(_Style==2){
            float2 cords=float2(abs(frac(uv.x*22)-.5),p.y-.54);
            float tie=1-smoothstep(.031,.061+px*12,abs(cords.x-.15*abs(cords.y)-.076));
            base=lerp(base,float3(.256,.045,.021),tie*smoothstep(.065,.16,dist.y));
        }
        if(_Style==14)metal=0;
    }else if(abs(job-6)<.2){
        float2 ring=uv*float2(64,102);
        ring.x+=floor(ring.y)*.5;
        float2 d=frac(ring)-.5;
        float wire=1-smoothstep(.048,.11+px*27,abs(length(d)-.312));
        scale*=lerp(.62,.22+1.18*wire,fine);slope+=d*wire*fine;
    }else if(abs(job-7)<.2){
        float x=abs(frac(uv.x/1.18+.5)-.5);
        float crossMark=max((1-smoothstep(.029,.033,x))*smoothstep(.04,.08,p.y),
           (1-smoothstep(.078,.084,abs(p.y-.61)))*(1-smoothstep(.11,.117,x)));
        base=lerp(base,float3(.156,.016,.012),crossMark);
    }else if(abs(job-8)<.2){
        float rim=1-smoothstep(.055,.12,min(dist.x,dist.y));
        base=lerp(base*.31,base*1.32,rim);brass=rim*.7;
    }else if(abs(job-5)<.2){
        float2 check=abs(frac(uv*7.6)-.5);
        base=lerp(base,float3(.133,.033,.024),.54*(step(.29,check.x)+step(.29,check.y)));
        trim=step(min(check.x,check.y),.018)*.41;
    }else{
        float edgeBand=1-smoothstep(.018,.045+edgeWidth.y,abs(dist.y-.11));
        trim=edgeBand*(job>3.5?.91:.31);
        if(abs(job-4)<.2){
            float zig=abs(frac(uv.x*25)-.5);
            scale*=.74+.42*step(.19,abs(p.y-.5)+.42*zig);
        }
    }
    float scars=clamp(mottling.b-.5,-.3,.3);
    float fiber=clamp(scan.b+coarse.b-1,-.27,.27);
    float grain=sin(914*uv.x+13*coarse.r)*sin(1043*uv.y+6*scan.g);
    float abrasion=clamp(.45*scars+.43*fiber+.16*grain*fine,-.23,.23);
    float lightEdge=smoothstep(.006,.015,min(mm.x,mm.y));
    float bevel=(1-lightEdge)*smoothstep(.0,.004,min(mm.x,mm.y));
    float edgeY=1-smoothstep(.03,.105,dist.y);
    float edgeTrack=1-smoothstep(.014,.052,abs(dist.y-.107));
    float puncture=1-smoothstep(.035,.11,abs(dist.y-.18));
    float dab=smoothstep(-.41,.14,sin(uv.x*573+uv.y*158));
    if(abs(job-3)<.2||abs(job-10)<.2){
        // Saddle seams and burnished edges on narrow straps.
        float vertical=abs(job-10)<.2||fwidth(p.x)>fwidth(p.y);
        float seamDist=vertical?dist.x:dist.y;
        float thread=1-smoothstep(.006,.043,abs(seamDist-.155));
        stitch=max(stitch,thread*smoothstep(-.23,.21,sin((vertical?uv.y:uv.x)*512)));
        scale*=1-.32*edgeY-.35*edgeTrack-.22*thread;
        if(job>9)brass=max(brass,1-smoothstep(.003,.006,length((float2(p.x,dist.y)-float2(.5,.19))*float2(.023,.07))));
    }else if(job>.5&&job<2.5){
        scale*=1-.42*edgeY-.21*edgeTrack;
        if(_Style==14){
            float2 rivetPos=(frac(uv*float2(28,23))-.5)*float2(.036,.043);
            float r=length(rivetPos);
            brass=max(brass,(1-smoothstep(.0028,.0042,r))*.84);
            scale*=.65+.35*smoothstep(.003,.009,r);
        }
    }else if(job>8.5){
        trim=.76*edgeTrack+.5*puncture*dab;
    }else if(job<.5||abs(job-7)<.2){
        float fold=sin(uv.y*156+11*sin(uv.x*15)+1.3*sin(uv.x*45)+2*coarse.r);
        float puckering=1-smoothstep(.04,.33,min(dist.x,dist.y));
        scale*=1+.25*puckering*fold-.33*edgeY;
        slope.y+=fold*.17*puckering;
        stitch=max(stitch,.58*edgeTrack*dab);
    }
    if(abs(job-11)<.2){
        // The quilted lining stays in shadow between plates.
        scale*=.61;trim=0;stitch=0;
    }else if(abs(job-12)<.2){
        float linen=.5+.5*cos(uv.x*860+scan.r*2);
        scale*=.68+.28*sin(3.14159*p.y)+.085*linen;
        trim=0;stitch=.24*linen;slope.y+=.7*(p.y-.5);
    }
    if(abs(job-13)<.2){
        // Forearm guards. Separate stitched leather returns, laced steel
        // splints and wound cloth. Each layout closes around the wrist.
        float margin=1-smoothstep(.104,.136,dist.y);
        float rolled=1-smoothstep(.012,.026,abs(dist.y-.075));
        float t=abs(frac(p.x*8)-.5);
        float rib=1-smoothstep(.035,.072,t);
        float head=length(float2(t*.042,(dist.y-.169)*.108));
        float stud=1-smoothstep(.002,.004,head);
        float cutline=1-smoothstep(.02,.04,abs(dist.y-.13));
        float thread=smoothstep(-.42,.32,sin(uv.x*912))*cutline;
        scale*=1-.35*margin-.19*cutline;
        if(kind>2.5){
            float slats=(_Style==2||_Style==14)?1:.14;
            scale*=1-.45*rib*slats;
            slope.x+=slats*.26*sign(frac(p.x*8)-.5)*rib;
            brass=stud;trim=.42*rolled;stitch=0;
        }else if(kind>1.5){
            brass=stud*.45;trim=.16*rolled;stitch=thread*.82;
            scale*=1-.12*abs(sin(uv.x*81+coarse.r));
        }else{
            float strip=frac(p.y*5+p.x);
            float lap=1-smoothstep(.025,.145,strip);
            scale*=1-.37*lap;
            slope.y+=lap*.44;
            brass=0;trim=0;stitch=thread*.31;
        }
        seam=0;
    }
    if(abs(job-14)<.2){
        // Bias-cut skirt under the tassets, with a turned hem. Work in metres
        // so the distance between needle holes survives different panel sizes.
        float y=uv.y+.00065*(coarse.r-.5);
        float edgeBand=1-smoothstep(.048,.088,p.y);
        float hemStitch=1-smoothstep(.009,.017+edgeWidth.y,abs(p.y-.066));
        float napLine=sin(uv.x*1160+scan.g);
        scale*=.88-.14*edgeBand-.23*hemStitch-.35*smoothstep(.62,.96,p.y);
        slope.y+=.33*edgeBand-.22*hemStitch;
        stitch=.39*hemStitch*smoothstep(-.14,.19,napLine)*fine;
        brass=0;trim=0;seam=0;
        if(_Style==13){
            float2 wool=abs(frac(float2(uv.x,y)*7.2)-.5);
            float2 twill=1-smoothstep(.13,.16,wool);
            float2 pinstripe=1-smoothstep(.009,.018,abs(wool-.215));
            base=lerp(base,float3(.051,.016,.009),.38*(twill.x+twill.y));
            base=lerp(base,float3(.31,.24,.095),.51*max(pinstripe.x,pinstripe.y));
        }
    }
    // Broad dye variation remains visible after the fine grain is mipmapped.
    float nap=UNITY_SAMPLE_TEX2DARRAY(_Loom,float3(uv*.57+float2(.12,.71),kind)).b-.5;
    scale*=clamp(.98+nap*.49,.79,1.19);
    base*=scale*(1-.34*seam)*(1-.18*_Wear)*(1+abrasion+.61*scars+.33*bevel);
    rough+=.22*scars-.11*bevel;
    slope+=.28*(coarse.rg-.5)+.23*(mottling.rg-.5);
    slope.y+=.23*(edgeY-edgeTrack)*sign(p.y-.5);
    base=lerp(base,float3(.38,.243,.094),saturate(trim*.61+brass));
    base+=float3(.14,.093,.049)*stitch;
    float layer=metal>.5?0:kind==2?2:3;
    float4 detail=UNITY_SAMPLE_TEX2DARRAY(_Chasing,float3(uv*(metal>.5?1.43:2.3),layer))-.5;
    slope+=detail.rg*.75;
    rough+=.34*detail.a;
    base*=clamp(1+.76*detail.b,.73,1.36);
    if(_Style==1){
        if(abs(job-1)<.1){
            // Ember-dark recesses, burnished high points and embossed rims.
            float x=abs(cos(3.141593*p.x));
            float h=p.y;
            float pec=.523+.17*(x-.37)*(x-.37)+.027*exp2(-64*x*x);
            float crease=exp2(-1600*(h-pec)*(h-pec))*(1-smoothstep(.71,.94,x));
            float high=exp2(-42*(h-.72)*(h-.72)-7*(x-.44)*(x-.44));
            float grooveDist=min(abs(h-.142),abs(h-.956));
            float ring=1-smoothstep(.002,.005+edgeWidth.y,abs(grooveDist-.017));
            float band=1-smoothstep(.014,.019+edgeWidth.y,grooveDist);
            float scroll=abs(grooveDist-.021*(.5-abs(frac(p.x*40)-.5)));
            float tooth=(1-smoothstep(.001,.003+edgeWidth.y,scroll))*band*fine;
            float loss=saturate(.26+.74*detail.a+.4*(coarse.b-.5)+.55*crease+.36*smoothstep(.7,.95,x));
            float alloy=clamp(1+.35*detail.b+.5*(scan.b-.5)+.18*(coarse.b-.5),.67,1.29);
            float3 sheet=lerp(float3(.234,.121,.047),float3(.088,.042,.018),loss);
            base=lerp(base,sheet*alloy,.78)*(1-.27*crease-.24*ring+.12*high);
            base=lerp(base,float3(.397,.233,.096)*alloy,.62*band+.26*tooth);
            base*=1-.39*smoothstep(.92,.994,h)-.28*(1-smoothstep(.05,.13,h));
            slope=slope*.29+detail.rg*.23;
            slope.y+=.22*ring*sign(grooveDist-.017)+.12*tooth;
            rough=clamp(.455+.17*loss+.19*detail.a-.052*high-.082*band,.29,.66);
            float hammerMask=smoothstep(.47,.79,loss+.25*nap-.091*high);
            base=lerp(base,float3(.022,.047,.032)*alloy,.32*hammerMask);
            base*=1-.24*smoothstep(.844,.99,h);
            brass=band;metal=.81-.16*loss;
        }
        if(abs(job-8)<.1){
            float2 buckle=(p-.5)*float2(1.24,1);
            float r=length(buckle);
            float petal=cos(atan2(buckle.y,buckle.x)*12);
            float petalled=smoothstep(-.65,.6,petal)*(1-smoothstep(.045,.114,abs(r-.197)));
            float bead=1-smoothstep(.009,.022+edgeWidth.x,abs(r-.327));
            float gold=saturate(petalled+bead+(1-smoothstep(.045,.078,r))+brass);
            base=lerp(float3(.061,.024,.008),float3(.375,.212,.074),gold)*(1+.55*detail.b);
            brass=gold;rough=.445-.13*gold;
        }
        if(abs(job-13)<.1){
            // Paired rolled edges, brass pins and saddle stitching around
            // the leather cuff. Units along the forearm span 100 mm.
            float e=dist.y;
            float rim=1-smoothstep(.035,.041+edgeWidth.y,abs(e-.063));
            float channelMark=1-smoothstep(.004,.008+edgeWidth.y,abs(e-.111));
            float2 pin=float2((frac(p.x*12+.1)-.5)*.022,(e-.066)*.15);
            float pinDist=length(pin);
            float cap=1-smoothstep(.0018,.00235+px*.32,pinDist);
            float seamline=1-smoothstep(.003,.009+edgeWidth.y,abs(e-.153-.004*sin(276*p.x)));
            float stitchMark=seamline*smoothstep(-.3,.03,sin(276.46*p.x))*fine;
            float grainMask=saturate(.49+.68*detail.b+.45*nap+.18*scan.r-.11*_Wear);
            float3 hide=lerp(float3(.045,.014,.008),float3(.158,.064,.028),grainMask);
            float3 edgeMetal=float3(.277,.142,.053)*(1+.52*detail.b+.4*nap-.26*channelMark);
            float2 bindings=abs(p.y-float2(.29167,.70833)+float2(-.038,.035)*sin(6.283*p.x));
            float closest=min(bindings.x,bindings.y);
            float ties=1-smoothstep(.043,.052+edgeWidth.y,closest);
            float seam=1-smoothstep(.006,.012+edgeWidth.y,abs(closest-.041));
            float tooth=1-smoothstep(.13,.24+edgeWidth.x*23,abs(frac(p.x*24)-.5));
            float punched=tooth*(1-smoothstep(.008,.016+edgeWidth.y,closest))*fine;
            hide*=.51+.39*grainMask;
            hide=lerp(hide,float3(.132,.044,.021)*(.83+.32*scan.b+.46*detail.a),ties);
            hide*=1-.51*seam-.37*punched;
            base=lerp(hide,edgeMetal,rim)*(1-.48*channelMark-.29*seamline);
            base*=.34+.66*smoothstep(.01,.058,e);
            slope.y+=.25*seam-.19*punched;
            base=lerp(base,float3(.41,.241,.095),cap);
            base+=float3(.19,.106,.045)*stitchMark;
            brass=saturate(.66*rim+cap);
            rough=clamp(.65-.17*grainMask+.28*detail.a-.08*rim-.11*cap,.31,.76);
            slope=.51*slope+.36*detail.rg+pin*cap*255;
            slope.y+=sign(.5-p.y)*(.19*channelMark+.22*rim*sign(e-.063)+.12*stitchMark);
        }
        if(abs(job-2)<.1){
            float welt=1-smoothstep(.009,.03+edgeWidth.x,abs(dist.x-.089));
            float thread=smoothstep(-.19,.17,sin(uv.y*711+uv.x*26));
            float boss=length((p-float2(.5,.795))*float2(.065,.265));
            float head=1-smoothstep(.004,.0058+px*.35,boss);
            float flex=sin(p.y*24+sin(uv.x*17)*5+1.7*p.x);
            float rub=saturate(.52-.44*p.y+.38*(scan.b-.5)+.2*detail.a);
            base*=float3(1.2,.97,.81)*(.67+.29*smoothstep(.0,.11,dist.x)+.21*rub+.067*flex);
            float piping=1-smoothstep(.008,.024+edgeWidth.y,abs(p.y-.11));
            float gusset=1-smoothstep(.012,.044+edgeWidth.y,abs(p.y-.164-.044*abs(2*p.x-1)));
            base=lerp(base,float3(.14,.062,.026),.54*piping+.41*gusset);
            slope.y+=.1*flex+.2*piping;
            rough-=.105*rub;
            float sides=smoothstep(.012,.16,dist.x);
            float dents=saturate(.76+.68*detail.b+.16*nap);
            base*=float3(.62,.60,.58)*(.54+.46*sides)*(.68+.39*dents);
            base*=1-.39*smoothstep(.69,.957,p.y);
            base*=1-.41*smoothstep(.02,.11,p.y)*(1-smoothstep(.125,.25,p.y))*(1-sides);
            slope+=.17*detail.rg;
            rough+=.058;
            base+=float3(.108,.055,.019)*welt*thread*fine;
            base=lerp(base,float3(.315,.158,.047),head);
            slope.x+=.28*welt*sign(p.x-.5);
            brass=max(brass,head);
        }
        if(job>14.5&&job<15.5){
            float edgeDist=min(p.y,1-p.y);
            float ridge=1-smoothstep(.011,.026+edgeWidth.y,abs(edgeDist-.054));
            float spacing=job<15.5?18:12;
            float2 spot=float2((frac(p.x*spacing)-.5)*.026,(p.y-.865)*(job<15.5?.28:.14));
            float rivet=1-smoothstep(.0025,.0043+px*.25,length(spot));
            float cord=1-smoothstep(.007,.015+edgeWidth.y,abs(edgeDist-.111));
            float stitches=smoothstep(-.16,.15,sin(uv.x*753));
            base*=.82+.16*smoothstep(.01,.12,edgeDist);
            base=lerp(base,float3(.325,.196,.065),.63*ridge);
            base+=float3(.19,.12,.052)*cord*stitches*fine;
            slope.y+=ridge*sign(p.y-.5)*.32;
            slope+=rivet*spot*130;
            brass=saturate(rivet+.53*ridge);rough-=.08*ridge;
            base=lerp(base,float3(.333,.186,.051),rivet);
        }
        if(abs(job-16)<.1){
            float fold=sin(43.9823*p.x+1.67*p.y)+.51*sin(69.115*p.x+3*p.y)+.32*sin(100.531*p.x-1.02*p.y);
            float depth=saturate(.68+.36*fold);
            float3 wool=float3(.079,.003,.004)*clamp(.84+.76*detail.b+.83*(scan.b-.5)+.32*nap,.52,1.46);
            float seamDist=abs(p.y-.867);
            float hem=1-smoothstep(.035,.046+edgeWidth.y,seamDist);
            float edgeCord=1-smoothstep(.004,.008+edgeWidth.y,abs(seamDist-.04));
            float thread=smoothstep(-.28,.16,sin(uv.x*1024));
            float key=abs(frac(24*p.x)-.5-3.7*(p.y-.867));
            float braid=(1-smoothstep(.068,.13+edgeWidth.x*14,key))*hem;
            base=wool*(.47+.48*depth+.14*sin(17.3*p.y-3.22*sin(6.283*p.x)));
            base*=1-.36*hem-.62*smoothstep(.93,1,p.y);
            base+=float3(.183,.106,.038)*(edgeCord*(.45+.55*thread)+.55*braid)*fine;
            slope=.75*detail.rg+.58*(scan.rg-.5)+float2(.05*fold,.21*edgeCord);
            brass=0;metal=0;rough=.84+.14*detail.a;
        }
        if(abs(job-14)<.1)base*=float3(.93,.55,.48);
    }
    // The UV chart carries metres along each strip, independent of the
    // number of pieces in the suit. Decoration stops before the joint.
    float fresh=saturate(.89-.52*_Wear+.33*nap+.19*detail.a);
    float dull=1-smoothstep(.002,.009,px);
    float edgeRoom=smoothstep(.014,.077,dist.x);
    if(abs(job-1)<.25||abs(job-8)<.25||abs(job-13)<.25){
        // Twin engraved grooves with small bosses. Position them inboard of
        // the existing rolled lip, never across the lacing or return seam.
        float span=job>12?.163:job>7?.061:_Style==7?.078:_Style==10?.061:_Style==2?.082:.304;
        float axY=dist.y*span-min(.029,span*.264);
        float3 chasing=ArtisanBead(uv.x,axY,_Style==10?.0135:_Style==7?.022:.017,px);
        float engraved=saturate(metal+brass)*fresh*edgeRoom;
        float inlay=engraved*chasing.x;
        float canal=engraved*chasing.y;
        float3 wireTint=_Style==7||_Style==10?float3(.42,.271,.108):float3(.39,.309,.191);
        base=lerp(base,wireTint*(.79+.37*fresh),.68*inlay);
        base*=1-.49*canal;
        rough+=.12*canal-.146*inlay;
        slope.y+=engraved*.24*chasing.z*sign(.5-p.y);
        brass=max(brass,inlay);
    }else if(abs(job-3)<.2||abs(job-10)<.2||abs(job-2)<.2){
        // A deep pressed line in the leather carries the paired holes of
        // each sloped saddle stitch. Darken waxed, burnished edges.
        float side=job>9||abs(job-2)<.2;
        float across=side?dist.x:dist.y;
        float run=side?uv.y:uv.x;
        float edgeTooth=(across-.169)*(job<2.5?.061:.045);
        float cycle=(frac(run/.0085+.5)-.5)*.0085;
        float press=ArtisanLine(edgeTooth,.0028,px);
        float punch=ArtisanLine(length(float2(cycle,edgeTooth)),.0012,px);
        float cord=ArtisanLine(edgeTooth-.001*sign(cycle)+.21*cycle,.00076,px)*(1-punch);
        float burnish=1-smoothstep(.01,.132,across);
        float leatherTrim=(1-metal)*dull;
        base*=1-leatherTrim*(.26*press+.33*punch+.14*burnish);
        float3 wax=_Style==3?base*1.39:float3(.231,.148,.077);
        base=lerp(base,wax,cord*leatherTrim*.65);
        slope+=(side?float2(1,0):float2(0,1))*leatherTrim*(.139*cord-.095*press)*sign(edgeTooth);
        rough+=leatherTrim*(.104*punch-.118*burnish);
    }else if(_Style!=3&&_Style!=13&&(job<.5||abs(job-7)<.2||abs(job-14)<.2)){
        float offset=job>13?.240:.368;
        float distanceToHem=p.y*offset-(job>13?.034:.042);
        float3 knot=ArtisanBraid(uv.x,distanceToHem,_Style==9?.042:.033,px);
        float threadWeight=fresh*edgeRoom;
        float3 tint=_Style==6||_Style==16?float3(.251,.201,.142):float3(.34,.172,.064);
        base*=1-.23*threadWeight*knot.z;
        base=lerp(base,tint*(1+.31*knot.y),threadWeight*knot.x*.71);
        slope.y+=.187*knot.y*threadWeight;
        rough-=.098*threadWeight*knot.x;
    }
    o.Albedo=max(.002,base);
    o.Metallic=max(metal,.71*brass);
    o.Smoothness=saturate(1-rough+.14*brass);
    o.Occlusion=lerp(.74,1,smoothstep(.0,4,edge));
    o.Normal=normalize(float3(slope,i.facing<0?-1:1));
    o.Alpha=1;
 }
 ENDCG
 }
 Fallback "Diffuse"
}
