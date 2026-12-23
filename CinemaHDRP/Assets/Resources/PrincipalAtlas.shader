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
      #pragma vertex project
      #pragma fragment chartFragment
      #pragma target 4.5
      #include "UnityCG.cginc"
      struct Chart { float4 pos:SV_POSITION; float4 mm:TEXCOORD0; };
      Chart project(appdata_full v) {
         Chart o; float2 uv=v.texcoord.xy;
         #if UNITY_UV_STARTS_AT_TOP
           uv.y=1-uv.y;
         #endif
         o.pos=float4(uv*2-1,.5,1);
         o.mm=float4(v.texcoord1.xyz*float3(1,1,-1),.999-.52*v.color.r);
         return o;
      }
      float4 chartFragment(Chart c):SV_Target {return c.mm;}
      ENDCG
    }
    Pass {
      CGPROGRAM
      #pragma vertex vert_img
      #pragma fragment paint
      #pragma target 4.5
      #include "UnityCG.cginc"
      sampler2D _MainTex,_MR,_Body,_Tangent,_Relief,_Textile;
      sampler2D _Portrait,_Pores,_Weave,_WeaveNormal,_Leather,_LeatherN;
      sampler2D _Strands,_Gloss;
      UNITY_DECLARE_TEX2DARRAY(_Etching);
      UNITY_DECLARE_TEX2DARRAY(_Loom);
      float _Mode,_Part,_Rig,_OtherEye,_Honed,_Columns,_Identity;
      float4 _Eyes;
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
            float tissue=smoothstep(.2,.47,warm)*smoothstep(.017,.084,pigment.r)*(1-metal);
            tissue*=max(face,.45*smoothstep(295,480,abs(mm.x)));
            float2 pos=sampled.xy+sampled.z*float2(.613,-.413);
            float grain=grainNoise(pos*650);
            float broad=grainNoise(pos*112);
            float2 skinUV=(p.xy+float2(96,120))*(1.0/192);
            float3 pores=clamp(tex2Dlod(_Relief,float4(saturate(skinUV),0,0)).rgb-.502,-.14,.14);
            float2 tile=float2(_Rig<2?.5:0,0);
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
            float eyeZ=abs(mm.z-lerp(_Eyes.w,_OtherEye,right));
            float aperture=(1-smoothstep(.73,1.12,length(eye/float2(13.3,4.7))))*(1-smoothstep(5,12,eyeZ));
            if(_Identity==41)aperture=0;
            float radius=length(eye);
            float spokes=sin(atan2(eye.y,eye.x+.0001)*37+radius*1.57);
            float rim=exp2(-2.18*(radius-5.05)*(radius-5.05));
            float inner=smoothstep(1.9,2.76,radius)*(1-smoothstep(4.12,5.21,radius));
            float3 iris=(_Rig<2?float3(.089,.042,.018):float3(.053,.092,.11))*(1+.14*spokes);
            pigment=lerp(pigment,iris,aperture*inner*.38);
            pigment*=1-aperture*(.23*rim+.18*(1-smoothstep(1.6,2.64,radius)));
            smoothness=lerp(smoothness,.845,aperture);
            // Suppress diffusion on the cornea, lashes, facial hair and
            // lacquered mask. Skin stays continuous at atlas boundaries.
            scatter=skin*(1-aperture)*(1-.52*lash)*(1-smoothstep(46,63,abs(p.x)));
            scatter*=smoothstep(-32,-11,p.z)*(1-smoothstep(22,36,p.y));
            slope=lerp(slope,float2(0,0),aperture);
            float wear=metal*(.08*grain+.12*broad);
            smoothness+=wear;
            pigment*=1+wear;
            // Exposed steel needs reflected radiance while nonmetals retain dye.
            pigment=lerp(pigment,max(pigment,float3(.225,.234,.25)),metal*.67);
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
               float cloth=(1-metal)*(1-saturate(face+tissue+aperture))*step(.32,sampled.w);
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
                              *(1-smoothstep(.53,.63,abs(sampled.x)))*smoothstep(.05,.23,warm);
                   pigment=lerp(pigment,float3(.64,.19,.013)*(.81+.19*broad+.25*pigment.r),robe*.77);
                   cloth=max(cloth,robe);metal*=1-robe;
               }
               float hide=cloth*smoothstep(.2,.55,warm);
               if(_Identity>=49&&_Identity<=60)hide=0;
               float grainL=tex2D(_Leather,yard*.73).r;
               pigment*=1+cloth*.16*(tex2D(_Weave,yard).rgb-.5)+hide*.21*(grainL-.42);
               slope+=.47*cloth*weave+.23*hide*(tex2D(_LeatherN,yard*.73).rg*2-1);
               pigment*=1+cloth*(.085*broad+.071*grain);
               smoothness=lerp(smoothness,.31+.12*hide-.041*broad,.73*cloth);
               if(_Identity==51){
                   float hem=1-smoothstep(.477,.517,sampled.y);
                   float arm=smoothstep(.38,.41,abs(sampled.x));
                   float skinZone=max(hem,arm)*(1-smoothstep(1.42,1.57,sampled.y));
                   pigment=lerp(pigment,float3(.49,.25,.16)*(1+.13*broad),skinZone*(1-tissue));
                   metal*=1-skinZone;
               }
            }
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
            float gold=max(trim,rivet);
            float patina=grainNoise(uv*float2(68,23))+.52*grainNoise(uv*float2(289,110));
            pigment=lerp(float3(.028,.035,.064),float3(.256,.015,.009),thread*(.84+.16*sin(412*uv.y)));
            pigment=lerp(pigment,float3(.58,.284,.076),gold);
            pigment*=.91+.23*patina;
            occlusion=(.53+.47*smoothstep(.012,.085,border))*(1-.41*(seat-rivet));
            smoothness=.51+.14*gold-.24*thread+.11*patina;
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
            float seam=abs(uv.y-.754+.42*(uv.x-.5)*(uv.x-.5));
            float cord=(1-smoothstep(.002,.006,abs(seam-.013)))*smoothstep(-.11,.24,sin(uv.x*198));
            float edge=1-smoothstep(.002,.009,seam);
            float last=_Rig<2?1:0;
            pigment=dye*(.42+hide)*(1-.4*last*edge)+last*cord*float3(.086,.053,.023);
            smoothness=.36-.053*crease.y+.08*last*edge;
            slope=.47*crease;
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
               smoothness=lerp(.58,.782,_Honed)+.12*grain+.09*stain-.12*nick;
               metal=.914-.106*nick;
               slope+=float2(.059*filing,.14*nick);
               pigment*=.93+.07*filing+.17*nick;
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
 }
}
