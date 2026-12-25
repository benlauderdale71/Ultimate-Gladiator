Shader "Gladiators/Spartan portrait" {
 Properties {
    _Diffuse ("Scan",2D)="white"{}
    _Detail ("Skin relief",2D)="gray"{}
    _Chasing ("Work surfaces",2DArray)=""{}
    _Layer ("Surface",Float)=0
 }
 SubShader{
 Tags {"RenderType"="Opaque" "Queue"="Geometry"}
 Cull Off
 CGPROGRAM
 #pragma editor_sync_compilation
 #pragma surface surf StandardSpecular fullforwardshadows addshadow vertex:shape
 #pragma target 4.5
 UNITY_DECLARE_TEX2DARRAY(_Chasing);
 sampler2D _Diffuse,_Detail;
 float _Layer;
 float4 _Expression,_Sway,_Weather;
 struct Input { float2 st;float3 local;float4 pigment;float3 viewDir;float side:VFACE;};
 float bell(float x){return exp2(-1.4427*x*x);}
 float fleck(float2 x){
    float3 a=frac(x.xyx*float3(.146,.131,.117));
    a+=dot(a,a.zyx+23.71);
    return frac((a.x+a.y)*a.z);
 }
 void shape(inout appdata_full v,out Input o){
    UNITY_INITIALIZE_OUTPUT(Input,o);
    float3 p=v.vertex.xyz;
    o.local=float3(p.xy,-p.z)*1000;
    o.st=v.texcoord.xy;o.pigment=v.color;
    float3 q=o.local;
    if(_Layer<.5||(_Layer>2.5&&_Layer<3.5)){
        // Relax the jaw on exhalation. Move the moustache with its roots.
        float jaw=smoothstep(45,85,-q.y)*smoothstep(25,79,q.z);
        v.vertex.y-=jaw*(.00086+.00072*sin(3.9*_Sway.w)+.0039*_Expression.w);
        float brow=bell((q.y-11)/9)*bell((abs(q.x)-23)/18)*smoothstep(64,84,q.z);
        v.vertex.y-=brow*(.0017*_Expression.w+.0005*sin(2.51*_Sway.w));
        // Contract the cheeks and the masseter with the jaw. Leave the
        // eye opening, beard roots and helmet fittings in their own frames.
        float cheekPad=bell((abs(q.x)-39)/18)*bell((q.y+25)/12)*smoothstep(54,80,q.z);
        float clench=bell((abs(q.x)-56)/11)*bell((q.y+52)/17)*smoothstep(24,60,q.z);
        float flex=saturate(_Expression.w);
        v.vertex.x+=sign(q.x)*.00115*clench*flex;
        v.vertex.y+=.00105*cheekPad*flex;
        v.vertex.z-=.00081*cheekPad*flex;
    }
    if(_Layer>.5&&_Layer<1.5&&v.color.r>.001){
        float region=v.color.r*255;
        float u=(abs(q.x)-30)/13.2;
        float arch=pow(saturate(1-u*u),.72);
        float lower=1-smoothstep(.12,.5,abs(region-2));
        float blink=arch*(lower?.71*_Expression.x:-5.72*_Expression.x-.65*_Expression.w);
        v.vertex.y+=.001*blink;
        v.vertex.z+=.000064*blink*(2*q.y+blink);
    }
    if(_Layer>2.5&&_Layer<4.5){
        float s=v.color.b;
        v.vertex.xyz+=_Sway.xyz*s*s;
        v.vertex.x+=s*s*.0024*sin(65*p.z+7*_Sway.w);
    }
 }
 void surf(Input i,inout SurfaceOutputStandardSpecular o){
    float3 p=i.local;
    float2 uv=i.st;
    float shade=i.pigment.a;
    float tint=i.pigment.g*2.125;
    float region=i.pigment.r*255;
    float3 rgb=.1,light=0,spec=.029;
    float2 slope=0;
    float rough=.64,occ=1;
    float area=saturate(.99-.17*length(fwidth(p)));
    if(_Layer<.5){
        float3 c=tex2D(_Diffuse,uv).rgb;
        float4 relief=tex2D(_Detail,uv);
        float X=abs(p.x)-30;
        float side=sign(p.x);
        float Y=p.y-.115*X;
        float2 eye=float2(X/13.2,Y);
        float arch=pow(saturate(1-eye.x*eye.x),.72);
        float top=arch*(2.71+.79*eye.x-.65*_Expression.w-_Expression.x*5.72);
        float base=arch*(-2.93+.71*_Expression.x);
        float edge=max(max(Y-top,base-Y),abs(X)-13.2);
        if(p.z>56)clip(edge);
        float orbital=bell(X/19)*bell(Y/10)*smoothstep(56,75,p.z);
        float cheek=bell((p.y+15)/13)*bell((abs(p.x)-39)/22);
        float rim=bell((edge-.7)/.78)*orbital;
        // Mirror within the chart instead of clamping the tiled detail
        // sample to a single texel along the edge of the scan.
        float2 poreUV=.15+.70*abs(2*frac(uv*3.54)-1);
        float3 poresample=tex2D(_Detail,poreUV).rgb;
        float noise=(fleck(floor(uv*1780))-.5)*(1-smoothstep(.32,.86,length(fwidth(uv))*1780));
        float pores=(poresample.b-.93)*.31+noise*.094*area;
        rgb=c*float3(.77,.594,.496)*(1+pores);
        rgb*=1-cheek*float3(.015,.126,.117)-orbital*float3(.09,.22,.21);
        float crease=bell((top+2.13-Y)/.61)*orbital;
        float socket=orbital*smoothstep(-6.2,3.4,Y);
        float lashes=bell((Y-top-.15)/.58)*orbital*(1-smoothstep(11.6,13.2,abs(X)));
        float bag=bell((Y+5.9-.014*X*X)/.59)*bell(X/12);
        float puff=bell((Y+6.9-.013*X*X)/1.66)*bell(X/14);
        float fold=bell((Y-7.1+.008*X*X)/1.04)*bell(X/13.2);
        float flush=.43+.34*cheek+.15*sin(.15*p.x+.28*p.y+.46*relief.z);
        rgb*=1-.38*socket-.21*crease-.18*bag+.063*puff-.18*fold*_Expression.w;
        rgb*=1+float3(.063,-.013,-.028)*flush;
        rgb*=1-.22*smoothstep(5,11,Y)*orbital;
        rgb*=1-.19*orbital;
        rgb*=1-.27*bell((abs(p.x)-61)/17)*bell((p.y+16)/15);
        rgb=lerp(rgb,float3(.078,.021,.012),.68*rim);
        rgb*=1-.85*lashes;
        // Subtle sun exposure and narrow creases at the corners of the eyes.
        float lines=sin(Y*2.96-.64*X+sin(X*.22))*bell((X-17)/6.7)*bell((Y+3.1)/4.8);
        float scar=(1-smoothstep(.3,1.13+fwidth(p.x),abs(p.x+43+.27*(p.y+14)+.28*sin(p.y*.6))))*bell((p.y+15)/10)*smoothstep(55,77,p.z);
        rgb=lerp(rgb,rgb*float3(1.31,1.13,1.07),scar);
        slope=(relief.xy-.5)*1.09+.26*(poresample.rg-.5)+float2(.12*scar,.16*lines);
        slope+=float2(-rim*.065*side,sign(Y)*rim*.25);
        occ=.99-.38*orbital-.11*rim;
        float stubble=smoothstep(52,74,-p.y+13*smoothstep(4,13,abs(p.x)))*smoothstep(28,64,p.z);
        stubble=max(stubble,bell((p.y+43)/5.9)*bell(p.x/19)*smoothstep(76,86,p.z));
        rgb*=1-.71*stubble;
        rough=.54+.10*orbital+.11*stubble-.11*bell(p.x/16)*bell((p.y+15)/22);
        float tissue=smoothstep(52,76,p.z)*(1-stubble)*(1-orbital);
        float muscle=bell((abs(p.x)-39)/21)*bell((p.y+26)/15)*tissue;
        float coat=bell(p.x/23)*bell((p.y-23)/16)*tissue;
        float shine=saturate(.34*muscle+.57*coat)*saturate(.29+.71*_Expression.w);
        rough=clamp(rough-.081*shine+.022*crease,.33,.77);
        rgb*=1+muscle*_Expression.w*float3(.044,-.026,-.039);
        spec=lerp(float3(.026,.023,.021),float3(.034,.032,.03),shine);
        // The deep-set cheek pieces shade both the eye opening and the
        // centre gap. Limit the glint on skin behind the polished rim.
        float shelter=smoothstep(41,84,p.z)*(1-smoothstep(51,75,abs(p.x)));
        rgb*=1-.66*shelter;
        occ*=1-.42*shelter;
        spec*=1-.54*shelter;
        light=rgb*float3(.039,.013,.006)*pow(1-saturate(i.viewDir.z),2);
        float stain=smoothstep(.54,.62,_Weather.x*.5+.18*noise+.45*cheek);
        rgb=lerp(rgb,float3(.09,.004,.002),stain*.64);
    } else if(_Layer<1.5){
        float2 q=float2(p.x-sign(p.x)*30,p.y);
        q-=float2(_Expression.y*.87,_Expression.z*.7);
        q.y-=1.04;
        float radius=length(q);
        float az=atan2(q.y,q.x+.0001);
        float f=max(.12,fwidth(radius));
        // Each band retires at its own angular sampling limit.
        float angular=f/max(.5,radius);
        float spokes=sin(az*37+radius*1.3)*.13*(1-smoothstep(.035,.09,angular))
                    +.19*sin(az*79-2*radius)*(1-smoothstep(.018,.044,angular));
        float3 iris=lerp(float3(.134,.064,.019),float3(.043,.028,.017),smoothstep(2,5.1,radius))*(.89+spokes);
        float fibre=.63*sin(139*az+sin(57*az)+radius*1.65)+.37*cos(83*az-radius*3.2);
        iris*=1+.24*fibre*(1-smoothstep(.013,.029,angular))+.18*bell((radius-3.43)/.66);
        iris*=1-.72*bell((radius-5.27)/.62);
        iris=lerp(float3(.0016,.001,.0009),iris,smoothstep(1.9-f,1.98+f,radius));
        rgb=lerp(iris,float3(.175,.141,.114),smoothstep(5.58-f,5.64+f,radius));
        occ=.31+.34*bell((p.y+.75)/2.76);
        rgb*=.25+.41*bell((p.y+.9)/3.9);
        float localX=abs(p.x)-30;
        float corner=pow(saturate(abs(localX)/13.0),3);
        float wet=bell((p.y-.115*localX+2.51-.011*localX*localX)/.32);
        rgb*=1-float3(.17,.47,.52)*corner;
        float collarette=bell((radius-3.2-.16*spokes)/.38)*(1-smoothstep(.2,.79,f));
        rgb*=1+collarette*float3(.16,.11,.07);
        rgb*=1-.16*wet*float3(.16,.72,.78);
        // Reflection now comes from the real key on the curved cornea.
        // The moving upper lid casts a soft shadow. The cornea emits no light.
        float lid=2.79-.014*localX*localX-_Expression.x*5.72-.65*_Expression.w;
        float shadow=bell(max(0,lid-p.y)/(1.39+.3*f));
        rgb*=1-.31*shadow;
        spec=(.035+.02*wet)*(1-.43*shadow);
        rough=.179-.042*wet+.067*saturate(f*.71);
        light=0;
        if(region>.5){
            float lash=step(2.5,region);
            float film=bell((uv.y-.38)/.21);
            float lower=1-smoothstep(.12,.5,abs(region-2));
            rgb=lerp(float3(.088,.035,.023),float3(.174,.053,.036),lower)*(.67+.24*film);
            rgb=lerp(rgb,float3(.018,.007,.004),lash);
            spec=lerp(.036+.018*film,.011,lash);rough=lerp(.47-.23*film,.69,lash);
            occ=.69;
        }
    } else if(_Layer<2.5){
        float2 st=p.xy+p.z*float2(.71,.26);
        float4 a=UNITY_SAMPLE_TEX2DARRAY(_Chasing,float3(st*.0044,0))-.5;
        float4 b=UNITY_SAMPLE_TEX2DARRAY(_Chasing,float3((st.yx+.13*st)*.013,0))-.5;
        float patina=smoothstep(.042,.18,-a.b-.61*b.b+.017*sin(p.z*.91));
        float lip=1-smoothstep(.25,.45,abs(region-1));
        float faceplate=1-smoothstep(.1,.48,abs(region-2));
        float s=uv.x*48,t=uv.y*64;
        float crest=bell((t-9.85-.61*cos(s*3.14159))/1.39)*(1-smoothstep(.1,.48,region));
        float etch=abs(frac(s+.42*uv.y)-.5);
        float chase=(1-smoothstep(.017,.05+fwidth(s),etch))*crest;
        float rim=bell((uv.y-.13)/.018)*faceplate;
        float burnish=saturate(lip+.59*crest+rim*.68);
        float3 alloy=lerp(float3(.39,.188,.069),float3(.69,.443,.18),burnish);
        if(region>3.5)alloy=float3(.047,.021,.012);
        alloy=lerp(alloy,float3(.074,.083,.049),patina*.68);
        // Incised leaf frieze follows the rolled edge. Limit its
        // contrast at distance so a moving helmet does not shimmer.
        float stripe=uv.y-.121;
        float arc=uv.x*36;
        float teeth=abs(frac(arc)-.5);
        float groove=abs(stripe-.065*(.5-2*teeth));
        float cut=1-smoothstep(.004,.011+fwidth(stripe)+.10*fwidth(arc),groove);
        float border=1-smoothstep(.004,.012+fwidth(stripe),abs(abs(stripe)-.053));
        float leaf=(cut+.69*border)*faceplate*area;
        float2 plane=p.xy+float2(p.z*.47,p.z*.12);
        float scar1=plane.x+plane.y*.54-10+.53*sin(plane.y*.73);
        float scar2=plane.x+plane.y*.62-12+.31*sin(plane.y*.64);
        float gash=(bell(scar1/(.64+fwidth(scar1)))+.42*bell(scar2/.53))*bell((p.y-47)/21);
        float pits=smoothstep(.76,.96,fleck(floor(st*1.81)))*patina*area;
        float3 pat=alloy*tint*(.82+.94*a.b+.54*b.b-.36*chase-.23*leaf-.32*gash-.21*pits);
        // Beads along the cheek guard remain beneath its narrow rolled edge.
        float2 punch=float2(frac(uv.x*39)-.5,(uv.y-.206)*14);
        float punchPx=length(fwidth(punch));
        float radius=length(punch);
        float punchKeep=faceplate*area*(1-smoothstep(.18,.55,punchPx));
        float dome=punchKeep*(1-smoothstep(.045,.135,radius));
        float lipCut=punchKeep*bell((radius-.176)/.038);
        // Hammer blows interrupt the broad reflections across the bowl.
        // Run paired cuts and stamped lozenges along the brow rail.
        float2 hammer=float2(st.x+.21*st.y,st.y-.14*st.x)*.107;
        float2 cell=frac(hammer)-.5;
        float strike=bell(length(cell)*3.1)*(.28+.72*fleck(floor(hammer)));
        float rail=(1-smoothstep(.12,.48,region))*area;
        float2 lozenge=float2(frac(uv.x*32)-.5,(uv.y-.155)*12);
        float cutline=abs(abs(lozenge.x)+abs(lozenge.y)-.405);
        float stamp=rail*(1-smoothstep(.016,.067+.14*fwidth(s),cutline));
        float trim=rail*bell((abs(uv.y-.155)-.038)/.0028);
        float fluting=faceplate*area*bell((uv.x-.5)/.32)*sin(uv.x*70+.82*sin(11*uv.y));
        float aged=saturate(.64+.71*b.b+.41*a.b-.47*patina+.23*strike);
        pat*=lerp(float3(.329,.295,.279),float3(.827,.862,.9),aged);
        pat*=1+.23*dome-.49*lipCut-.46*stamp+.36*trim+.087*fluting;
        pat=lerp(pat,float3(.48,.289,.114)*(.75+1.6*b.b),.6*burnish);
        rgb=pat*.29;
        spec=.52*pat+.011;
        slope=.83*a.rg+.35*b.rg+float2(.15*chase+.32*sign(scar1)*gash,.26*rim+.19*leaf);
        slope+=punch*1.86*dome+.235*strike*cell+float2(.105*fluting,.115*trim-.17*stamp);
        rough=clamp(.425+.26*a.a+.19*patina-.124*burnish-.066*dome+.052*lipCut,.23,.79);
        rough=clamp(rough+.055*strike+.122*stamp-.057*trim,.24,.79);
        light=pat*.021;
        occ=.86+.14*shade;
    } else if(_Layer>4.5){
        float wool=smoothstep(6.5,7,region);
        float strap=1-smoothstep(.2,.8,min(abs(region-1),abs(region-5)));
        float nail=1-smoothstep(.2,.6,abs(region-3));
        float calf=smoothstep(3.5,4,region);
        float2 tc=uv*lerp(float2(.72,.18),float2(1.62,.47),wool);
        float4 grain=UNITY_SAMPLE_TEX2DARRAY(_Chasing,float3(tc,strap>.5?2:3))-.5;
        float thread=1-smoothstep(.028,.071,abs(min(uv.y,1-uv.y)-.104));
        float welt=sin(uv.x*205)*.5+.5;
        float3 leather=float3(.087,.036,.016)*(1+grain.b*.86);
        leather+=float3(.28,.17,.076)*thread*welt;
        float3 foot=lerp(float3(.292,.127,.071),float3(.325,.141,.078),calf);
        foot*=.92+.65*grain.b+.12*grain.a;
        foot*=1-.18*smoothstep(.42,.7,uv.y)*calf;
        foot=lerp(foot,float3(.424,.211,.125),nail);
        foot*=1-.13*calf*bell((uv.y-.51)/.097);
        float twill=sin(uv.x*1210+sin(uv.y*421))*sin(uv.y*721)*area;
        float4 woolGrain=UNITY_SAMPLE_TEX2DARRAY(_Chasing,float3(uv*float2(1.02,.24)+float2(.31,.13),3))-.5;
        float3 cloth=float3(.101,.0025,.005)*(.86+.99*grain.b+.23*twill+1.24*woolGrain.b);
        float pick=smoothstep(.36,.73,sin(uv.x*621+1.3*sin(uv.y*103)));
        float stitch=bell((uv.y-.864)/.008)*pick;
        cloth+=float3(.126,.074,.023)*stitch;
        grain.rg+=wool*(.54*woolGrain.rg+float2(.08*twill,.19*stitch));
        float litFold=sin(6.283*(2.64*uv.y+.12*sin(18.85*uv.x+uv.y)+.062*sin(37.7*uv.x-2*uv.y)));
        cloth*=.72+.24*bell((uv.y-.79)/.28)+.26*litFold;
        float border=bell((uv.y-.913)/.018);
        cloth+=float3(.133,.058,.019)*border*(.52+.45*welt);
        rgb=lerp(lerp(foot,leather,strap),cloth,wool);
        rgb*=.79+.21*smoothstep(0,.23,uv.y);
        if(region>5.5&&region<6.5){
            float4 detail=UNITY_SAMPLE_TEX2DARRAY(_Chasing,float3(uv*float2(1.71,.77),3))-.5;
            rgb*=.64+.29*detail.b;
            rgb*=1-.46*smoothstep(.67,.88,uv.y);
            grain.rg+=detail.rg;
        }
        slope=grain.rg*(.28+.52*strap+.61*wool);
        rough=.59+.24*wool+.09*strap+grain.a*.15;
        spec=.022;
        if(region>7.5){
            float ornament=.76+.16*cos(uv.x*100)*bell((uv.y-.39)/.18)+.21*grain.b;
            rgb=float3(.14,.059,.012)*ornament;
            spec=float3(.49,.297,.104)*ornament;
            rough=.39+grain.a*.18;
            slope=grain.rg*.53;
        }
    } else {
        float ends=saturate(uv.y);
        float3 hair=_Layer>3.5?float3(.185,.008,.005):float3(.029,.013,.006);
        if(region<1.5)hair=lerp(hair,float3(.112,.071,.042),smoothstep(1.31,1.72,tint));
        float clump=sin(p.x*.46+.18*p.z+2.3*sin(.04*p.y));
        float strandTone=1+area*(.24*clump+.13*fleck(floor(p.xy)));
        if(_Layer>3.5)hair*=float3(.87,.56,.54);
        else hair*=.46;
        rgb=hair*tint*strandTone*lerp(.32,1.19,ends);
        spec=lerp(.006,.015,ends);
        rough=.64-.13*ends;
        occ=.57+.43*ends;
        light=rgb*.065;
    }
    o.Albedo=max(.0005,rgb);o.Occlusion=occ;
    o.Normal=normalize(float3(slope,i.side>0?1:-1));
    o.Specular=spec;o.Smoothness=1-rough;
    o.Emission=light+_Weather.z*float3(.18,.03,.012);
    o.Alpha=1;
 }
 ENDCG
 }
 Fallback "Standard"
}
