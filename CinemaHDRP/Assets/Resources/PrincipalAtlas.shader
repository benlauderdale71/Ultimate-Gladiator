Shader "Hidden/Gladiators/PrincipalAtlas"
{
 Properties {
    _MainTex ("Original colour", 2D) = "white" {}
    _MR ("Metal roughness", 2D) = "black" {}
    _Tangent ("Scan normal", 2D) = "bump" {}
    _Body ("Bind position", 2D) = "black" {}
    _Relief ("Skin scan", 2D) = "gray" {}
    _Textile ("Dyes and cut", 2D) = "white" {}
    _Portrait ("Face contours",2D) = "gray" {}
    _Pores ("Skin normal",2D) = "bump" {}
    _Weave ("Textile scan",2D) = "gray" {}
    _WeaveNormal ("Textile relief",2D) = "bump" {}
    _Leather ("Hide",2D) = "gray" {}
    _LeatherN ("Hide grain",2D) = "bump" {}
    _Etching ("Surface tooling",2DArray) = "" {}
    _Loom ("Material scans",2DArray) = "" {}
    _Strands ("Hair samples",2D) = "white" {}
    _Gloss ("Fibre gloss",2D) = "gray" {}
 }
 SubShader {
    Tags { "RenderPipeline"="HDRenderPipeline" }
    Cull Off ZTest Always ZWrite Off
    // Rasterize the fitted bind surface onto the source model's UVs once.
    // Do not project a camera image onto an animated face.
    Pass {
      CGPROGRAM
      // Cyan compilation placeholders must never be baked into the atlas.
      #pragma editor_sync_compilation
      #pragma vertex project
      #pragma fragment chartFragment
      #pragma target 4.5
      #include "UnityCG.cginc"
      float _Field,_Identity;
      struct Chart { float4 pos:SV_POSITION; float4 mm:TEXCOORD0; float4 zones:TEXCOORD1; };
      Chart project(appdata_full v) {
         Chart o; float2 uv=v.texcoord.xy;
         #if UNITY_UV_STARTS_AT_TOP
           uv.y=1-uv.y;
         #endif
         o.pos=float4(uv*2-1,.5,1);
         // The field rigs store visibility and the original rigs store occlusion.
         float access=lerp(.999-.52*v.color.r,.48+.32*v.color.r+.2*v.color.g,_Field);
         o.mm=float4(v.texcoord1.xyz*float3(1,1,-1),access);
         o.zones=saturate(v.texcoord3)*_Field;
         if(_Identity==49)o.zones.w=.46*o.zones.w+.54*(1-v.color.a);
         return o;
      }
      void chartFragment(Chart c,out float4 bind:SV_Target0,out float4 region:SV_Target1){
         bind=c.mm;region=c.zones;
      }
      ENDCG
    }
    Pass {
      CGPROGRAM
      #pragma editor_sync_compilation
      #pragma vertex vert_img
      #pragma fragment paint
      #pragma target 4.5
      #include "UnityCG.cginc"
      #include "../Shared/Resources/CostumeFinish.cginc"
      #include "../Shared/Resources/StudioGroom.cginc"
      #include "../Shared/Resources/Regalia.cginc"
      #include "../Shared/Resources/FieldCostume.cginc"
      sampler2D _MainTex,_MR,_Body,_Tangent,_Relief,_Textile;
      sampler2D _Portrait,_Pores,_Weave,_WeaveNormal,_Leather,_LeatherN;
      sampler2D _Strands,_Gloss;
      UNITY_DECLARE_TEX2DARRAY(_Etching);
      UNITY_DECLARE_TEX2DARRAY(_Loom);
      float _Mode,_Part,_Rig,_OtherEye,_Honed,_Columns,_Identity,_WardrobeRig;
      float4 _Eyes,_Kit,_Cut,_EyeFit,_Tile,_Finish;
      float _Field,_Dress;
      float hash(float2 p){
        float3 v=frac(p.xyx*float3(.1031,.103,.0973));
        v+=dot(v,v.yzx+33.33);
        return frac((v.x+v.y)*v.z);
      }
      float grainNoise(float2 p) {
        float2 g=floor(p),r=frac(p);
        r=r*r*(3-2*r);
        return lerp(lerp(hash(g),hash(g+float2(1,0)),r.x),
                    lerp(hash(g+float2(0,1)),hash(g+1),r.x),r.y)-.5;
      }
      float4 paint(v2f_img i):SV_Target {
         float2 uv=i.uv;
         float3 pigment=tex2D(_MainTex,uv).rgb;
         float metal=0,smoothness=.34,occlusion=1,scatter=0;
         float2 slope=0;
         if(_Part<.5){
            float4 sampled=tex2D(_Body,uv);
            float4 zone=tex2D(_Textile,uv);
            float trouser=0;
            if(_Identity==49){
                trouser=step(.5,zone.w);
                zone.w=saturate((zone.w-.54*trouser)/.46);
            }
            float2 mr=tex2D(_MR,uv).gb;
            metal=smoothstep(.085,.92,mr.y);
            smoothness=clamp(.96-.89*mr.x,.13,.78);
            occlusion=sampled.w>.31?clamp(sampled.w,.61,1):1;
            float3 scanN=tex2D(_Tangent,uv).rgb*2-1;
            // The original charts store V downward, mesh UV0 points up.
            slope=scanN.xy*float2(.95,-.95)*smoothstep(.08,.48,scanN.z);
            float3 mm=1000*sampled.xyz;
            float3 p=(mm-float3((_Eyes.x+_Eyes.y)*.5,_Eyes.z,(_Eyes.w+_OtherEye)*.5))*(64/max(1,_Eyes.y-_Eyes.x));
            float face=(1-smoothstep(61,83,abs(p.x)))*(1-smoothstep(85,124,abs(p.y)))*smoothstep(-46,-14,p.z);
            float warm=(pigment.r-pigment.b)/max(.016,pigment.r);
            float3 rgb=pigment;
            float grey=1-smoothstep(.11,.31,(max(rgb.r,max(rgb.g,rgb.b))-min(rgb.r,min(rgb.g,rgb.b)))/max(.024,max(rgb.r,max(rgb.g,rgb.b))));
            float headgear=zone.x*smoothstep(1,33,p.y);
            float breast=smoothstep(.83,.96,sampled.y)*(1-smoothstep(1.29,1.51,sampled.y))*(1-smoothstep(.18,.27,abs(sampled.x)));
            float armour=max(breast,headgear);
            if(_Identity==15 || _Identity==16)armour=max(zone.w,headgear);
            if(_Identity==41)armour=1;
            float iron=step(1.5,_Kit.z)*grey*smoothstep(.018,.098,rgb.g);
            float bronze=step(.5,_Kit.z)*(1-step(1.5,_Kit.z))*smoothstep(.041,.184,rgb.r)*smoothstep(.31,.54,rgb.g/max(.019,rgb.r));
            metal=max(metal,armour*max(.68*iron,.56*bronze));
            float tissue=smoothstep(.2,.47,warm)*smoothstep(.017,.084,pigment.r)*(1-metal);
            float bare=max(max(zone.x,zone.y*(1-.86*_Cut.z)),max(zone.z*_Cut.x,zone.w*_Cut.y));
            if(_Dress>.5)bare=max(bare,max(_Dress<1.5?smoothstep(.94,1.04,sampled.y):smoothstep(.151,.22,abs(sampled.x)),1-smoothstep(.45,.54,sampled.y)));
            tissue*=lerp(max(face,.45*smoothstep(295,480,abs(mm.x))),bare,_Field);
            float whiskers=beardRegion(_Identity,p)*(1-metal);
            tissue*=1-whiskers;
            float2 pos=sampled.xy+sampled.z*float2(.613,-.413);
            float grain=grainNoise(pos*650);
            float broad=grainNoise(pos*112);
            float2 skinUV=(p.xy+float2(96,120))*(1.0/192);
            float3 pores=clamp(tex2Dlod(_Relief,float4(saturate(skinUV),0,0)).rgb-.502,-.14,.14);
            float2 tile=_Tile.xy;
            float4 relief=tex2Dlod(_Portrait,float4(.5*clamp(skinUV,.024,.976)+tile,0,0))-.502;
            float2 micro=tex2D(_Pores,pos*8.6).xy*2-1;
            // Compress the illumination baked into the painted cheek and
            // retain local colour variation on the brow and lower lip.
            float cheek=exp2(-dot((abs(p.xy)-float2(33,24))/24,(abs(p.xy)-float2(33,24))/24));
            float nose=exp2(-dot(p.xy/float2(13,33),p.xy/float2(13,33)));
            float skin=face*tissue;
            skin*=_Rig<2?smoothstep(-16,-7,p.y):_Rig<4?smoothstep(-56,-25,p.y):smoothstep(-95,-74,p.y);
            if(_Identity==41)skin=0;
            float lash=exp2(-dot(float2((abs(p.x)-30)/15,(p.y+5.5)/1.25),float2((abs(p.x)-30)/15,(p.y+5.5)/1.25)));
            // Expansion heads carry their own pigment and landmarks.
            relief*=1-_Field;
            float3 bloom=float3(.145,-.061,-.09)*relief.a;
            float3 diffuseMean=tex2Dlod(_MainTex,float4(uv,0,2.85)).rgb;
            pigment=lerp(pigment,clamp(diffuseMean,pigment*.69,pigment*1.28),skin*.32);
            pigment*=1+skin*(.84*clamp(relief.b,-.14,.17)+bloom-.13*lash);
            pigment*=1+tissue*(.095*grain+.104*broad)+skin*(pores.b+.06*cheek*float3(.65,-.79,-1));
            smoothness=lerp(smoothness,.41+.122*nose-.069*grain+.038*broad,skin);
            // Atlas RG contains scanner lines. Only its pigment channels are usable.
            slope+=.94*pores.xy*skin+(.21*micro+float2(grain,broad)*.072)*tissue;
            float right=step((_Eyes.x+_Eyes.y)*.5,mm.x);
            float2 eye=mm.xy-float2(lerp(_Eyes.x,_Eyes.y,right),_Eyes.z);
            eye.y-=lerp(_EyeFit.x,_EyeFit.y,right);
            eye/=max(.72,_EyeFit.z);
            float eyeZ=abs(mm.z-lerp(_Eyes.w,_OtherEye,right));
            float aperture=(1-smoothstep(.73,1.12,length(eye/float2(13.3,4.7*max(.2,_EyeFit.w)))))*(1-smoothstep(5,12,eyeZ));
            if(_Identity==41)aperture=0;
            float radius=length(eye);
            float spokes=sin(atan2(eye.y,eye.x+.0001)*37+radius*1.57);
            float rim=exp2(-2.18*(radius-5.05)*(radius-5.05));
            float inner=smoothstep(1.9,2.76,radius)*(1-smoothstep(4.12,5.21,radius));
            float3 iris=pigment*(1+.17*spokes);
            if(_Identity==62 || _Identity==96)iris=float3(.108,.066,.032)*(1+.14*spokes);
            float collarette=radius-3.42-.23*spokes;
            iris*=1+exp2(-6.7*collarette*collarette)*float3(.117,.092,.054);
            pigment=lerp(pigment,iris,aperture*inner);
            pigment*=1-aperture*(.23*rim+.18*(1-smoothstep(1.6,2.64,radius)));
            float lower=eye.y+3.7*_EyeFit.w-.014*eye.x*eye.x;
            float tear=exp2(-4.1*lower*lower)*aperture;
            // A narrow rim of vascular tissue surrounds the visible
            // sclera. Keep reflections in the specular map, off the paint.
            float canthus=smoothstep(6.3,12.7,abs(eye.x))*aperture;
            pigment*=1-canthus*float3(.056,.21,.19);
            eyeSocket(_Identity,eye,eyeZ,face,pigment);
            float cheekbone=exp2(-dot((abs(p.xy)-float2(41,28))/20,(abs(p.xy)-float2(41,28))/20));
            float pocket=p.y+9.3-.012*(abs(p.x)-32)*(abs(p.x)-32);
            float crease=exp2(-pocket*pocket*.47-.0054*(abs(p.x)-32)*(abs(p.x)-32));
            float foldX=abs(p.x)-14+.49*(p.y+34);
            float nasolabial=exp2(-.106*foldX*foldX-.0052*(p.y+47)*(p.y+47));
            float lip=exp2(-.0048*p.x*p.x-.091*(p.y+57.2)*(p.y+57.2));
            float openSkin=skin*(1-aperture);
            pigment*=1+openSkin*(cheekbone*float3(.048,-.015,-.038)-.15*crease-.098*nasolabial
                +lip*float3(.052,-.066,-.069));
            slope+=openSkin*float2(-.052*foldX*nasolabial*sign(p.x),-.11*pocket*crease);
            smoothness+=openSkin*(.093*lip+.041*cheekbone-.049*crease);
            float shelf=eye.y-4.8*_EyeFit.w+.021*eye.x*eye.x;
            float lashes=exp2(-.42*shelf*shelf)*skin*(1-smoothstep(11,16,abs(eye.x)));
            pigment*=1-.26*lashes-.16*aperture*smoothstep(0,4.1,eye.y);
            smoothness=lerp(smoothness,.865+.085*tear,aperture);
            // Suppress diffusion on the cornea, lashes, facial hair and
            // lacquered mask. Skin stays continuous at atlas boundaries.
            scatter=skin*(1-aperture)*(1-.52*lash)*(1-smoothstep(46,63,abs(p.x)));
            scatter*=smoothstep(-32,-11,p.z)*(1-smoothstep(22,36,p.y));
            slope=lerp(slope,clamp(eye*float2(.022,-.033),-.19,.19),aperture);
            float wear=metal*(.08*grain+.12*broad);
            smoothness+=wear;
            pigment*=1+wear;
            // Exposed steel needs reflected radiance while nonmetals retain dye.
            float3 alloy=lerp(float3(.225,.234,.25),float3(.312,.18,.084),bronze);
            pigment=lerp(pigment,max(pigment,alloy),metal*.67);
            // Worn ridges polish while recessed cuts retain tarnish and dye.
            float3 luma=float3(.213,.715,.072);
            float ridge=clamp(dot(rgb-diffuseMean,luma)/(.065+dot(diffuseMean,luma)),-.54,.58);
            float raised=max(0,ridge),recess=max(0,-ridge);
            float hair=zone.x*(1-metal)*(1-aperture)*(1-tissue)*(1-smoothstep(.014,.071,rgb.g));
            hair*=smoothstep(23,42,p.y)+.77*(1-smoothstep(-39,-16,p.y));
            if(_Identity==51){
                float topknot=smoothstep(15,37,p.y)*(1-smoothstep(.092,.16,abs(sampled.x)))
                    *(1-smoothstep(.013,.083,rgb.g))*(1-tissue);
                hair=max(hair,topknot);
                metal*=1-topknot;
            }
            hair=max(hair,whiskers);
            inkHair(_Identity,hair,pigment);
            float streamPhase=pos.x*1080+sampled.y*112+17*sin(pos.y*13+pos.x*17);
            pigment*=1+hair*(.067*cos(streamPhase)+.18*ridge);
            smoothness=lerp(smoothness,.325+.053*sin(streamPhase),hair);
            slope.x+=.067*hair*sin(streamPhase);
            float combPhase=streamPhase*.47+3.7*broad;
            float grouped=hair*(.7*sin(combPhase)+.3*cos(combPhase*1.78));
            pigment*=1+.108*grouped+whiskers*(.158*sin(streamPhase)-.086);
            smoothness+=.067*grouped;
            slope+=grouped*float2(.083,-.022);
            pigment*=1+metal*(.19*raised-.36*recess);
            smoothness+=metal*(.22*raised-.18*recess);
            occlusion*=1-.19*recess;
            if(_Rig<2){
               float cheekPlate=1.524+.17*abs(sampled.x)+.011*smoothstep(.014,.028,abs(sampled.x));
               float mask=(1-smoothstep(cheekPlate-.001,cheekPlate+.001,sampled.y))*smoothstep(.047,.079,sampled.z)*
                    smoothstep(.012,.033,abs(sampled.x))*smoothstep(1.486,1.508,sampled.y);
               float inlay=1-smoothstep(.00045,.0013,abs(sampled.y-cheekPlate+.0028));
               pigment=lerp(pigment,float3(.092,.009,.01)*(.85+.18*broad)+float3(.28,.124,.022)*inlay,mask);
               metal=lerp(metal,.08+.76*inlay,mask);
               smoothness=lerp(smoothness,.58,mask);
            }else if(_Rig<4){
               // The Viking's exposed elbow spans 0.40-0.55 m from the
               // centreline on the original chart. Continue the padded sleeve
               // under the live bracer and stop well before the glove.
               float arm=abs(sampled.x);
               float gusset=smoothstep(.342,.39,arm)*(1-smoothstep(.56,.61,arm));
               gusset*=smoothstep(1.18,1.225,sampled.y)*(1-smoothstep(1.416,1.46,sampled.y));
               float2 clothUV=float2(arm,sampled.y+.63*sampled.z)*7.5;
               float3 wool=tex2D(_Weave,clothUV).rgb;
               float2 woolN=tex2D(_WeaveNormal,clothUV).rg*2-1;
               float fold=sin(arm*322+sampled.z*32+4*grain);
               float tuck=1-smoothstep(.001,.003,abs(arm-.414));
               float3 patch=float3(.034,.026,.023)*(.59+wool*.72+.15*fold-.31*tuck);
               pigment=lerp(pigment,patch,gusset);
               slope=lerp(slope,.29*woolN+float2(.09*fold,.02*grain),gusset);
               smoothness=lerp(smoothness,.245+.064*grain,gusset);
               metal*=1-gusset;
               // Keep the moustache, lower lip and cheek, darken the baked
               // copper patches behind the hanging locks and under the jaw.
               float under=(1-smoothstep(1.491,1.544,sampled.y))*smoothstep(1.352,1.395,sampled.y);
               under*=smoothstep(.014,.082,sampled.z)*(1-smoothstep(.083,.123,arm));
               pigment=lerp(pigment,min(pigment,float3(.041,.023,.014))*(1+.14*grain),under);
               smoothness=lerp(smoothness,.264,under);
               metal*=1-under;
            }else{
               // Fit the weave in bind space so elbows and shoulders carry
               // it through the cut. Avoid triplanar streaks on grazing UVs.
               float2 yard=pos*6.35;
               float2 weave=tex2D(_WeaveNormal,yard).rg*2-1;
               float cloth=(1-metal)*(1-saturate(face+tissue+aperture+hair))*step(.32,sampled.w);
               if(_Identity==53){
                   // Flared cuffs and the wrists occupy separate shells at
                   // the same height. Resolve the cuff in the bent sleeve frame.
                   float reach=abs(sampled.x);
                   float radiusCuff=length(sampled.yz-float2(1.324,.007-(.681-reach)*.244));
                   float edgeCuff=.575+.030*smoothstep(.034,.063,radiusCuff);
                   float sleeve=smoothstep(.116,.174,reach)*smoothstep(1.10,1.21,sampled.y)
                              *(1-smoothstep(1.47,1.54,sampled.y))
                              *(1-smoothstep(edgeCuff-.004,edgeCuff+.004,reach));
                   float2 welt=abs(reach-float2(.553,.562));
                   float thread=1-smoothstep(.00055,.00165,min(welt.x,welt.y));
                   float cotton=(.65+.075*saturate(pigment.r)+.07*broad-.145*thread);
                   pigment=lerp(pigment,cotton*float3(.975,.987,1),sleeve);
                   slope=lerp(slope,.32*slope+float2(.067*thread,0),sleeve);
                   metal*=1-sleeve;cloth=max(cloth,sleeve);
               }
               if(_Identity==55){
                   float trunk=1-smoothstep(.165,.203,abs(sampled.x));
                   float vest=trunk*smoothstep(.896,.963,sampled.y)*(1-smoothstep(1.201,1.258,sampled.y));
                   float trim=1-smoothstep(.001,.003,abs(sampled.y-.981));
                   pigment=lerp(pigment,float3(.72,.71,.68)*(.92+.15*broad-.19*trim),vest);
                   cloth=max(cloth,vest);
                   float arm=smoothstep(.181,.249,abs(sampled.x))*smoothstep(1.06,1.21,sampled.y);
                   metal=0;smoothness=lerp(smoothness,.38+.062*grain,arm);
               }
               if(_Identity==49){
                   float robe=smoothstep(.85,.99,sampled.y)*(1-smoothstep(1.38,1.5,sampled.y))
                              *(1-smoothstep(.53,.63,abs(sampled.x)))*smoothstep(.05,.23,warm)*(1-saturate(zone.x+zone.y));
                   float shoulder=saffronSleeve(sampled.xyz,zone);
                   float value=saturate(dot(rgb,float3(.21,.71,.08))*2.7);
                   pigment=lerp(pigment,float3(.64,.19,.013)*(.867+.19*broad+.213*value),max(robe*.77,shoulder));
                   slope*=1-.46*shoulder;
                   robe=max(robe,shoulder);
                   cloth=max(cloth,robe);metal*=1-robe;
                   float under=slateRepair(rgb,trouser,pigment);
                   cloth=max(cloth,under);metal*=1-under;
                   smoothness=lerp(smoothness,.205,under);
                   scatter*=1-under;
               }
               float hide=cloth*max(max(zone.z*(1-_Cut.x),zone.y*_Cut.z),smoothstep(.2,.55,warm)*(1-smoothstep(.076,.23,rgb.g)));
               if(_Identity>=49&&_Identity<=60)hide=0;
               cloth=saturate(cloth-hide);
               float2 cutUV=pos/max(.1,_Kit.y);
               float4 yarn=UNITY_SAMPLE_TEX2DARRAY(_Loom,float3(cutUV,_Kit.x))-.5;
               float grid=step(2.5,_Kit.w);
               float gi=1-smoothstep(.05,.4,abs(_Kit.w-2));
               float2 twill=6.283185*pos*float2(122,118);
               float2 ribs=pow(saturate(.5+.5*cos(twill)),6);
               float stitched=max(ribs.x,ribs.y)-.32;
               float comb=sin(545*pos.y+8*abs(frac(pos.x*94)-.5));
               float herringbone=1-step(.1,abs(_Kit.x-1));
               float fibre=stitched*(.10*grid+.167*gi)+.061*comb*herringbone;
               pigment*=1+cloth*(.91*yarn.b+.18*ridge+fibre);
               slope+=cloth*(.87*yarn.xy+(.042*grid+.083*gi)*sin(twill));
               float grainL=tex2D(_Leather,yard*.73).r;
               pigment*=1+cloth*.16*(tex2D(_Weave,yard).rgb-.5)+hide*.21*(grainL-.42);
               slope+=.47*cloth*weave+.23*hide*(tex2D(_LeatherN,yard*.73).rg*2-1);
               pigment*=1+cloth*(.085*broad+.071*grain);
               smoothness=lerp(smoothness,.31+.12*hide-.041*broad,.73*cloth);
               smoothness+=cloth*(.088*raised-.11*recess-.21*yarn.a);
               smoothness=lerp(smoothness,.35+.14*raised-.195*recess+.063*grainL,hide);
               // Stagger the courses of rings only on fitted mail.
               float chain=step(2.5,_Kit.z)*metal*armour*(1-headgear)*grey;
               float2 links=pos*float2(92,142);
               links.x+=.5*fmod(abs(floor(links.y)),2);
               float2 ring=(frac(links)-.5)*float2(1,1.12);
               float r=length(ring);
               float wire=1-smoothstep(.044,.113,abs(r-.363));
               pigment*=1+chain*(.61*wire-.39);
               slope+=chain*wire*ring*.87;
               smoothness+=chain*(.216*wire-.11);
               if(_Identity==51){
                   // Match FieldPortrait's training cut and FitWrap's waist turn.
                   // Invalid texels outside the padded body keep the source pigment.
                   float validFit=smoothstep(.32,.48,sampled.w);
                   float x=abs(sampled.x),y=sampled.y;
                   float hem=.497+.027*cos(15*x);
                   float cuff=x-.389+.086*(y-1.17)-.076*(1-smoothstep(1.09,1.24,y));
                   float onArm=smoothstep(.68,.93,y)*smoothstep(.19,.31,x);
                   float cut=max(hem-y,max(cuff-.65*(1-onArm),.099*(zone.w-.58)-max(0,.91-y)));
                   float openLimb=smoothstep(-.003,.002,cut);
                   float seam=max(1-smoothstep(.012,.057,abs(y-.108)),
                       smoothstep(.54,.68,x)*(1-smoothstep(.723,.806,x)));
                   float skinZone=validFit*openLimb*(1-smoothstep(.015,.093,rgb.r-rgb.b)*(1-.82*seam));
                   float lightFit=.89+.28*saturate(5*rgb.g)+.075*ridge;
                   pigment=lerp(pigment,float3(.307,.141,.088)*lerp(lightFit,1,seam)*(1+.051*grain),skinZone);
                   float panel=validFit*(1-openLimb)*(1-saturate(zone.x+zone.y))*(1-smoothstep(1.375,1.462,y));
                   float3 indigo=lerp(float3(.011,.016,.036),float3(.026,.048,.101),smoothstep(.82,.89,y));
                   float welt=1-smoothstep(.001,.004,abs(cut+.014));
                   welt+=.68*(1-smoothstep(.001,.0035,abs(cut+.021)));
                   float3 kitDye=lerp(indigo,float3(.45,.306,.155),saturate(.78*welt)*(1-smoothstep(.57,.69,y)));
                   pigment=lerp(pigment,kitDye*lightFit*(1+.22*grain+.18*broad+.81*yarn.b),panel);
                   float border;
                   float3 bib=pigment;
                   float neckSkin=rikishiBib(sampled.xyz,zone.w,grain,ridge,.001,bib,border);
                   pigment=lerp(pigment,bib,validFit);
                   float limb=validFit*max(openLimb,neckSkin);
                   tissue=max(tissue,limb);
                   scatter=max(scatter,.72*limb);
                   slope=lerp(slope,.041*micro,limb*.94);
                   metal*=1-limb;
                   slope.y+=.086*border*validFit;
                   float edge=y-.106*x+.015*cos(10*x);
                   float band=smoothstep(.638,.649,edge)*(1-smoothstep(.783,.793,edge));
                   float apron=(1-smoothstep(.058,.078,x))*smoothstep(.53,.589,y)*
                               (1-smoothstep(.65,.74,edge))*smoothstep(.014,.084,sampled.z);
                   float wrap=validFit*max(band,apron)*(1-smoothstep(.84,.885,y));
                   float strand=edge*34+sampled.x*.7;
                   float row=.5+.5*sin(6.283185*strand);
                   float rib=pow(saturate(row),6)*(1-smoothstep(.22,.56,fwidth(strand)));
                   float trim=(1-smoothstep(.001,.004,abs(edge-.661)))+(1-smoothstep(.001,.004,abs(edge-.771)));
                   float3 dyed=float3(.036,.051,.091)*(.94+.32*grain-.45*rib+.7*yarn.b);
                   pigment=lerp(pigment,lerp(dyed,float3(.39,.26,.105),trim*.72),wrap*.95);
                   slope=lerp(slope,float2(.036*grain,.09*row)+.49*yarn.xy,wrap*.77);
                   float fabric=max(panel,wrap);
                   metal*=1-max(fabric,skinZone);
                   smoothness=lerp(smoothness,.27+.053*grain-.065*rib,fabric);
                   scatter*=1-fabric;
               }
            }
            float2 stitchSlope;
            float chartPixel=max(length(ddx(sampled.xyz)),length(ddy(sampled.xyz)));
            float protection=max(max(tissue,face),max(zone.x,zone.y));
            float fiberMask=(1-saturate(protection+hair+metal))*step(.32,sampled.w);
            float garmentRough=1-smoothness;
            tailoredFinish(sampled.xyz,chartPixel,fiberMask,metal,protection,pigment,garmentRough,stitchSlope);
            portraitSurface(sampled.xyz,p,chartPixel,tissue,aperture,metal,fiberMask,hair,0,pigment,garmentRough,stitchSlope,float3(0,0,0));
            // Use the published actor's kit, independently of the material
            // family that controls light response for a cinematic close-up.
            if(_Field>.5){
                fieldCostume(_Identity,sampled.xyz,p,chartPixel,fiberMask,0,metal,tissue,hair,
                             aperture,zone,ridge,broad,grain,pigment,garmentRough,stitchSlope);
            }else{
                regaliaFinish(_WardrobeRig,sampled.xyz,p,chartPixel,tissue,aperture,fiberMask,
                               recess,raised,broad,pigment,garmentRough,metal,occlusion,stitchSlope);
            }
            slope+=stitchSlope;
            smoothness=1-garmentRough;
         }else if(_Part<1.5){
            // Shoulder plates have their own charts. The hem, brass studs,
            // lower lip, rivet seat and paired cord recur on each real plate.
            float2 edge=min(uv,1-uv)*float2(3,1);
            float border=min(edge.x,edge.y);
            float trim=1-smoothstep(.012,.021,abs(border-.097));
            float2 centre=float2(frac(uv.x*10)-.5,(uv.y-.32)*3.1);
            float rivet=1-smoothstep(.077,.10,length(centre));
            float seat=1-smoothstep(.10,.16,length(centre));
            float2 cord=float2(frac(uv.x*8)-.5,(uv.y-.7)*2.6);
            float thread=(1-smoothstep(.055,.084,abs(abs(cord.x)-.37*abs(cord.y))))*(1-smoothstep(.34,.43,abs(cord.y)));
            float throat=length(abs(cord)-float2(.117,.301));
            float opening=1-smoothstep(.035,.076,throat);
            float rimLight=1-smoothstep(.008,.021,abs(throat-.083));
            float gold=max(trim,rivet);
            float patina=grainNoise(uv*float2(68,23))+.52*grainNoise(uv*float2(289,110));
            pigment=lerp(float3(.028,.035,.064),float3(.256,.015,.009),thread*(.84+.16*sin(412*uv.y)));
            pigment=lerp(pigment,float3(.58,.284,.076),gold);
            pigment*=.91+.23*patina-.43*opening+.168*rimLight;
            occlusion=(.53+.47*smoothstep(.012,.085,border))*(1-.41*(seat-rivet))*(1-.54*opening);
            smoothness=.51+.14*gold-.24*thread+.11*patina-.12*opening+.081*rimLight;
            metal=.04+.84*gold;
            slope=centre*rivet*6+float2(.061*patina,.11*sin(uv.y*412)*thread);
         }else if(_Part<2.5){
            // A unique chart is assigned to each cloth dye/cut combination.
            float4 textile=tex2Dlod(_Textile,float4(uv,0,0));
            float2 p=saturate((frac(uv*8)-.025)/.95);
            float2 e=min(p,1-p);
            float lip=min(e.x,e.y);
            float tag=round(textile.a*255);
            float kind=fmod(tag,8),job=floor(tag/8);
            float mail=job==6;
            float leather=kind==2;
            float plate=(kind==3)*(1-mail);
            float4 sampleCut=UNITY_SAMPLE_TEX2DARRAY_LOD(_Loom,float3(p*float2(1.2,.84),kind),1)-.5;
            float3 cloth=tex2D(_Weave,p*float2(2,1)).rgb;
            float2 fibres=tex2D(_WeaveNormal,p*float2(2,1)).rg*2-1;
            float grain=grainNoise(p*108)+.42*grainNoise(p*19);
            float2 row=p*float2(51,17);
            row.x+=.5*fmod(floor(row.y),2);
            float2 ring=(frac(row)-.5)*float2(1,1.21);
            float link=1-smoothstep(.044,.136,abs(length(ring)-.34));
            float stitch=(1-smoothstep(.004,.011,abs(lip-.049)))*smoothstep(-.25,.19,sin((e.x<e.y?p.y:p.x)*221));
            pigment=textile.rgb*(.97+.15*grain+.22*stitch+.86*sampleCut.z);
            pigment*=1+(cloth-.5)*.55*(1-leather)*(1-plate);
            float2 knot=float2(frac(p.x*6)-.5,(p.y-.69)*2.3);
            float lace=plate*(job==1||job==2||job==13)*(1-smoothstep(.068,.11,abs(abs(knot.x)-.38*abs(knot.y))))*(1-smoothstep(.42,.5,abs(knot.y)));
            float2 stud=float2(frac(p.x*5)-.5,p.y-.24);
            float boss=(plate+leather)*(1-smoothstep(.058,.082,length(stud*float2(1,2.8))));
            float rim=plate*(1-smoothstep(.008,.018,abs(lip-.068)));
            float brass=max(rim,boss);
            pigment=lerp(pigment,max(textile.rgb*1.62,float3(.061,.069,.093)),plate);
            pigment=lerp(pigment,float3(.246,.025,.011)*(.83+.17*sin(462*p.y)),lace);
            pigment=lerp(pigment,float3(.52,.253,.069),brass);
            pigment=lerp(pigment,float3(.043,.042,.039)+float3(.264,.249,.221)*link,mail);
            occlusion=.71+.29*smoothstep(.01,.046,lip);
            metal=max(mail*.82,max(plate*.48*(1-lace),brass*.88));
            smoothness=.26+.12*leather+.23*mail+.083*grain+.24*plate-.18*lace+.13*brass-.15*sampleCut.a;
            slope=lerp(.16*fibres*(1-plate)+.72*sampleCut.xy+.08*float2(grain,grain),.98*link*ring,mail);
            slope+=boss*stud*4;
         }else if(_Part<3.5){
            float3 dye=_Rig<2?float3(.027,.023,.022):float3(.077,.036,.018);
            float3 hide=tex2D(_Leather,uv).rgb;
            float2 crease=tex2D(_LeatherN,uv).rg*2-1;
            // The Viking boot uses its own UV islands. Other lasts store
            // heel-to-toe position in V and 5.6 units per metre in U.
            float last=(_Identity==13)?0:1;
            float across=(uv.x-.5)/5.6;
            float toe=(uv.y-.754)*.28+4*across*across;
            float heel=(uv.y-.24)*.28-.51*across*across;
            float seam=abs(toe)<abs(heel)?toe:heel;
            float groove=1-smoothstep(.00055,.00164,abs(seam));
            float stitch=(frac(across/.0078+.5)-.5)*.0078;
            float hole=1-smoothstep(.00065,.00142,length(float2(stitch,abs(seam)-.0043)));
            float cord=(1-smoothstep(.00035,.00089,abs(abs(seam)-.0043+stitch*.28)))*(1-hole);
            float flex=exp2(-5220*(toe+.035)*(toe+.035));
            float fold=sin(539*toe+1.71*sin(72*across))*flex;
            float cap=smoothstep(.001,.012,toe)+(1-smoothstep(-.011,0,heel));
            if(_Identity==71)dye=float3(.029,.031,.028);
            pigment=dye*(.42+hide)*(1+last*(.097*fold-.233*cap-.47*groove-.53*hole));
            pigment+=last*cord*float3(.059,.043,.026);
            smoothness=.36-.053*crease.y+last*(.067*cap+.059*fold-.117*hole);
            slope=.47*crease+last*float2(.078*cord,.12*fold+.18*sign(seam)*groove);
         }else if(_Part>7.5){
            float4 root=tex2Dlod(_Textile,float4(uv,0,0));
            float3 dye=tex2Dlod(_MainTex,float4(root.xy,0,1)).rgb;
            float along=frac(uv.y*_Columns);
            float2 card=float2(frac(root.x*4.59+root.z*.37),along);
            float4 sampleHair=tex2Dlod(_Strands,float4(card,0,1));
            float dull=tex2Dlod(_Gloss,float4(card,0,1)).r;
            float3 family=_Rig<2?float3(.014,.011,.01):float3(.074,.046,.027);
            if(root.w>1.5&&root.w<2.5)family*=.48;
            float guard=1-smoothstep(.23,.37,dye.r-dye.b);
            pigment=lerp(family,clamp(dye,family*.4,family*2.36),.52*guard);
            pigment*=clamp(root.z,.5,1.45)*(.65+.54*along)*(.78+sampleHair.a*.24+.11*sampleHair.r+.16*(1-dull));
         }else{
            float2 pos=uv-.5;
            float layer=(_Part==4||_Part==5)?1:(_Part==6?2:0);
            float4 tools=UNITY_SAMPLE_TEX2DARRAY(_Etching,float3(uv,layer))-.5;
            float grain=grainNoise(uv*147)+.5*grainNoise(uv*43);
            float stain=grainNoise(uv*11);
            pigment=lerp(pigment,1,.31)*(.95+.46*tools.z+.163*grain);
            smoothness=.36+.12*stain-.18*tools.w;
            slope=tools.xy*.56;
            if(_Part<5.5){
               float rings=sin(uv.x*211+7*stain+4*grain);
               pigment*=.86+.11*rings+.26*stain;
               slope.x+=.06*rings;
               if(_Part==5){
                  float radius=length(pos);
                  float angle=atan2(pos.y,pos.x+.00001);
                  float seam=frac(pos.x*9.6+.5)-.5;
                  float groove=1-smoothstep(.002,.016,abs(seam));
                  float scroll=abs(abs(radius-.383)-.015*sin(32*angle));
                  float border=min(abs(radius-.351),abs(radius-.417));
                  float braid=1-smoothstep(.001,.004,min(scroll,border));
                  float wear=smoothstep(.31,.57,grain*.59+stain+.14*groove+.08*smoothstep(.42,.48,radius));
                  pigment=lerp(pigment,float3(1,.74,.43),braid);
                  pigment*=1-.66*groove-.52*wear;
                  smoothness+=.28*braid-.17*wear;
                  slope.x+=.27*groove*sign(seam);
               }
            }else if(_Part<6.5){
               pigment*=.51+tex2D(_Leather,uv).rgb;
               slope+=.23*(tex2D(_LeatherN,uv).rg*2-1);
            }else{
               float filing=sin(uv.x*602+uv.y*61+stain*7);
               float nick=smoothstep(.317,.48,grainNoise(float2(uv.x*16,uv.y*244-uv.x*57)));
               float bristle=sin(uv.y*941+3.2*grain+.82*uv.x);
               float brokenEdge=nick*(.45+.55*smoothstep(-.19,.11,stain));
               smoothness=lerp(.58,.782,_Honed)+.12*grain+.09*stain-.17*brokenEdge+.06*_Honed*bristle;
               metal=.914-.106*nick;
               slope+=float2(.059*filing,.14*nick);
               pigment*=.93+.07*filing+.17*brokenEdge+.047*_Honed*bristle;
            }
            float hand=(_Finish.x==4 || _Finish.x==8)?1:0;
            float nail=_Finish.x==8?1:0;
            float modern=(_Finish.y==4 || _Finish.y==8)?1:0;
            float mineral=(_Finish.y==6 || _Finish.y==7)?1:0;
            float hard=saturate(hand+modern+mineral);
            float workshop=step(.5,_Finish.y);
            metal=lerp(metal,_Finish.z,max(hard,.68*workshop));
            smoothness=lerp(smoothness,_Finish.w+.045*grain-.042*stain,.76*workshop);
            slope*=1-.59*hard;
            if(hand>.5){
               float2 pores=tex2D(_Pores,uv*2.43).xy*2-1;
               slope=.12*pores*(1-nail);
               smoothness=.373+.106*nail+.022*grain;
               pigment=1+(.062*grain+.054*stain)*float3(1,.68,.56);
            }
         }
         if(_Mode>2.5)return float4(scatter,0,0,1);
         if(_Mode<.5)return float4(saturate(pigment),1);
         if(_Mode<1.5)return float4(saturate(metal),occlusion,0,saturate(smoothness));
         slope*=rsqrt(max(1,dot(slope,slope)*1.25));
         return float4(.5+.5*slope,.5+.5*sqrt(saturate(1-dot(slope,slope))),1);
      }
      ENDCG
    }
    // Extend only the unoccupied UV border before shading. Otherwise a
    // bilinear lookup mixes the rest position with (0,0,0) along every
    // island, creating a false garment edge or shadow on bare skin.
    Pass {
      CGPROGRAM
      #pragma editor_sync_compilation
      #pragma vertex vert_img
      #pragma fragment padChart
      #pragma target 4.5
      #include "UnityCG.cginc"
      sampler2D _MainTex,_Textile;
      float4 _MainTex_TexelSize;
      float _PadRegions;
      float4 padChart(v2f_img i):SV_Target{
          float2 uv=i.uv,delta=abs(_MainTex_TexelSize.xy);
          float4 here=tex2Dlod(_MainTex,float4(uv,0,0));
          if(here.w>.3)return _PadRegions>.5?tex2Dlod(_Textile,float4(uv,0,0)):here;
          const float2 offsets[8]={float2(1,0),float2(0,1),float2(-1,0),float2(0,-1),
              float2(1,1),float2(1,-1),float2(-1,1),float2(-1,-1)};
          [loop] for(int r=1;r<=5;r++){
              [unroll] for(int j=0;j<8;j++){
                  float2 at=clamp(uv+delta*r*offsets[j],delta*.5,1-delta*.5);
                  float4 donor=tex2Dlod(_MainTex,float4(at,0,0));
                  if(donor.w>.3)return _PadRegions>.5?tex2Dlod(_Textile,float4(at,0,0)):donor;
              }
          }
          return 0;
      }
      ENDCG
    }
 }
}
