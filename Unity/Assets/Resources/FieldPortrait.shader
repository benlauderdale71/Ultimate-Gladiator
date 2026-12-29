Shader "Gladiators/FieldPortrait" {
 Properties {
    _Loom ("Cloth scans", 2DArray) = "" {}
    _Chasing ("Plate and hide scans", 2DArray) = "" {}
    _MainTex ("Photographic color", 2D) = "white" {}
    _Detail ("Normal", 2D) = "gray" {}
    _Metal ("Material response", 2D) = "white" {}
    _Impact ("Impact",Range(0,1)) = 0
    [HideInInspector] _StudioPhoto ("Registered complexion",2D)="white"{}
    [HideInInspector] _CastTile ("Face page",Vector)=(0,0,0,0)
    _Uniform ("Tailoring",Float)=0
    _Dress ("Clothing cut",Float)=0
    [HideInInspector] _ReviewLayer ("Material inspection",Float)=0
 }
 SubShader {
    Tags { "RenderType"="Opaque" }
    // Resolve double-sided shells and clothing against the same MSAA samples
    // before paying for the photographic skin, weave and contact lighting.
    Pass {
      Tags {"LightMode"="Always"}
      Cull Off ColorMask 0 ZWrite On ZTest LEqual
      CGPROGRAM
      #pragma editor_sync_compilation
      #pragma vertex cover
      #pragma fragment depthOnly
      #pragma target 4.5
      #include "UnityCG.cginc"
      float4 cover(float4 vertex:POSITION):SV_POSITION {return UnityObjectToClipPos(vertex);}
      float4 depthOnly():SV_Target {return 0;}
      ENDCG
    }
    Pass {
      Tags {"LightMode"="ForwardBase"}
      ZWrite Off ZTest Equal
      Cull Off
      CGPROGRAM
      #pragma editor_sync_compilation
      #pragma vertex vertex10
      #pragma fragment portrait
      #pragma target 4.5
      #pragma shader_feature_local_fragment _ GLADIATORS_REVIEW
      #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
      #define GLADIATORS_FIELD_GRAIN 1
      #include "WarriorPass.cginc"
      #include "Artisan.cginc"
      #include "StudioGroom.cginc"
      #include "FieldCostume.cginc"
      float4 _Skull,_Cut;
      float _Dress,_Uniform; sampler2D _StudioLinenN;
      UNITY_DECLARE_TEX2DARRAY(_Chasing);
      float4 _FieldKit,_FieldL,_FieldR;
      #if defined(GLADIATORS_REVIEW)
          float _ReviewLayer;
      #endif

      // Keep the sample frame in metres while the model skins and turns.
      // Each projected layer has its own physical repeat and mip footprint.
      float4 fieldScan(float3 p,float3 w,float layer,float pitch,float pixel,out float gloss){
          float level=clamp(log2(max(1,2048*pixel/pitch)),0,10);
          float3 q=p/pitch;
          float4 a=UNITY_SAMPLE_TEX2DARRAY_LOD(_Chasing,float3(q.zy,layer),level)-.5;
          float4 b=UNITY_SAMPLE_TEX2DARRAY_LOD(_Chasing,float3(q.xz,layer),level)-.5;
          float4 c=UNITY_SAMPLE_TEX2DARRAY_LOD(_Chasing,float3(q.xy,layer),level)-.5;
          gloss=dot(float3(a.a,b.a,c.a),w);
          return float4(b.r*w.y+c.r*w.z,a.g*w.x+c.g*w.z,a.r*w.x+b.g*w.y,
                        dot(float3(a.b,b.b,c.b),w));
      }
      void fieldDressing(Frame10 frame,float3 p,float3 bindN,float skin,float hide,float cloth,float metal,
                         float relief,float ridge,float worn,inout float3 color,inout float rough,inout float3 n){
          float detail=1-smoothstep(.004,.014,frame.pixel);
          if(detail<.002)return;
          float3 w=bindN*bindN;
          w*=w;w/=max(1e-6,dot(w,float3(1,1,1)));
          float4 map=0;
          float response=0,gloss=0;
          float3 local=p+frac(_Uniform*float3(.231,.643,.469));
          [branch] if(cloth>.01){
              float4 fibre=clothGrain(_FieldKit.x,local,w,_FieldKit.y,frame.pixel,gloss);
              map+=fibre*(1.13*cloth);
              response+=gloss*.42*cloth;
              // Raised grid on equipment cloth, herringbone on heavy jackets
              // and compressed stitch relief on thick, ribbed grappling gi.
              float tactical=step(2.5,_FieldKit.w);
              float gi=1-smoothstep(.1,.5,abs(_FieldKit.w-2));
              float2 st=(local.xy+local.z*float2(.37,-.21))*float2(124,117);
              float2 strand=cos(6.2831853*st);
              float2 shoulder=pow(saturate(.5+.5*strand),7);
              float projected=1-smoothstep(.0018,.0047,frame.pixel);
              float layer=projected*cloth*(max(shoulder.x,shoulder.y)-.29);
              // Garment-space webbing with a stitched edge, fading before subpixel aliasing.
              float strap=abs(frac((local.y+.08*abs(local.x))*18.0)-.5);
              float thread=1-smoothstep(.015,.051,abs(strap-.31));
              float stitch=thread*(.6+.4*cos(local.x*730+local.z*310));
              map.w+=projected*cloth*tactical*(.22*stitch-.053*smoothstep(.29,.39,strap));
              // A pair of vertical load straps and a separate stitched edge
              // on the chest and rear carrier. Gate the relief by garment and pixel footprint.
              float vest=cloth*tactical*projected*smoothstep(.91,1.09,p.y)*(1-smoothstep(1.37,1.53,p.y));
              float rail=abs(p.x)-(.112+.046*(p.y-1.15));
              float panel=1-smoothstep(.018,.026,abs(rail));
              float rim=1-smoothstep(.002,.006,abs(abs(rail)-.017));
              map.w+=vest*(.115*panel-.15*rim+.058*panel*thread);
              map.x+=vest*.098*sign(p.x*rail)*rim;
              // Bar tacks interrupt the horizontal rows of load-bearing tape.
              // Fade the thread and the wider tape at different distances.
              float webY=frac((p.y+.09*abs(p.x))*25)-.5;
              float webX=abs(frac(p.x*19)-.5);
              float web=vest*(1-smoothstep(.15,.20,abs(p.x)))*(1-smoothstep(.009,.019,frame.pixel));
              float hem=1-smoothstep(.028,.105,abs(abs(webY)-.29));
              float tack=smoothstep(.411,.472,webX)*(1-smoothstep(.31,.4,abs(webY)));
              map.w+=web*(.089-.14*hem+.132*tack-.106*smoothstep(.28,.36,abs(webY)));
              map.y+=web*.154*sign(webY)*hem;
              response+=web*(.041*tack-.025*hem);
              map.w+=layer*(.099*tactical+.141*gi);
              map.xy+=strand*(.044*tactical+.091*gi)*projected*cloth;
              response+=.063*cloth*relief-.038*cloth*max(0,ridge);
          }
          [branch] if(skin>.01){
              float4 tissue=materialGrain(_Dermis,p,w,.089,frame.pixel,gloss);
              map+=tissue*(1.16*skin);
              response+=gloss*.37*skin;
          }
          [branch] if(hide>.01){
              float4 grain=fieldScan(local,w,2,.247,frame.pixel,gloss);
              map+=grain*(1.22*hide);
              response+=gloss*.49*hide;
              // Raised folds glaze over with handling. Retain the dye in
              // the recessed grain, with a dry lighter compressed edge.
              float glaze=smoothstep(.013,.46,ridge)*(1-relief);
              float crack=smoothstep(.053,.31,relief)*smoothstep(-.23,.42,worn);
              color*=1+detail*hide*(.23*max(0,ridge)-.12*relief+.09*worn
                        +glaze*float3(.19,.092,.037)-crack*.23);
              response+=hide*(.13*crack-.119*glaze);
              map.xyz+=float3(grain.x,grain.y,grain.z)*hide*(.45*crack-.26*glaze);
          }
          [branch] if(metal>.01){
              float4 plate=fieldScan(local,w,0,.367,frame.pixel,gloss);
              float lip=smoothstep(.04,.49,ridge);
              float recess=saturate(relief+.22*worn)*(1-lip);
              float copper=1-smoothstep(.1,.5,abs(_FieldKit.z-1));
              float3 patina=lerp(float3(.29,.18,.11),float3(.276,.081,.069),copper);
              color*=1+detail*metal*(.24*lip-recess*patina);
              // Keep the Hussar visor's broad forged curvature. The rugged
              // mail scan has enough high frequencies to drown its engraved
              // edges when applied to polished plate at portrait distance.
              float smoothPlate=1-step(.5,abs(_Uniform-41));
              map+=plate*metal*(.82-.31*lip)*(1-.51*smoothPlate);
              response+=metal*(gloss*.345+.129*recess-.094*lip);
          }
          color*=clamp(1+map.w*detail*(1.45-.97*skin),.61,1.52);
          rough=clamp(rough+response*detail,.235,.94);
          n=normalize(n+rotate10(frame,map.xyz)*detail);
      }

      // Eye positions were fitted in the bind pose to the actual texture.
      // Keep each iris and eyelid pigment. Fade at oblique angles and tiny
      // screen footprints so a glint cannot float on a helmet or ear.
      void fieldEyes(float3 mm,float2 uv,float3 n,float2 dx,float2 dy,float face,
                     inout float3 color,out float wet,out float glint){
          float4 side=mm.x<.5*(_FieldL.x+_FieldR.x)?_FieldL:_FieldR;
          float s=max(.72,_FieldL.w);
          float3 p=(mm-side.xyz)/s;
          float2 a=ddx(mm.xy)/s,b=ddy(mm.xy)/s;
          // Derivatives must be evaluated across the quad before branching.
          // No glint, pigment reprojection or socket tint can affect non-face
          // pixels. This also avoids two atlas reads across the entire outfit.
          wet=0;glint=0;
          [branch] if(face<=0)return;
          float det=a.x*b.y-b.x*a.y;
          float d=max(length(a),length(b));
          float scale=smoothstep(.003,.16,abs(det))*(1-smoothstep(3.1,6,d));
          float align=scale*face*smoothstep(.11,.59,dot(n,view10))*
                      (1-smoothstep(6,17,abs(p.z)))*step(.1,_FieldR.w);
          float f=1-smoothstep(10.6,15.6,abs(p.x));
          float lower=-3.58*_FieldR.w+.014*p.x*p.x;
          float upper=4.55*_FieldR.w-.023*p.x*p.x;
          float lid=lerp(upper,lower-1.3,saturate(_Blink));
          float blur=clamp(d*.47,.59,2.6);
          float zone=f*align*smoothstep(-blur,blur,p.y-lower);
          wet=zone*smoothstep(-blur,blur,lid-p.y);
          // The eye opening, animated cover and the two socket masks
          // all end inside this envelope. Derivatives were gathered above.
          [branch] if(abs(p.x)>=17 || abs(p.z)>=17 || abs(p.y)>=10 || d>=8)return;
          float2 upUV=(dy*a.x-dx*b.x)*sign(det)/max(.001,abs(det));
          float2 margin=clamp(.5*(abs(dx)+abs(dy)),.0003,.21);
          [branch] if(_Blink>0 && zone>0){
          float2 sampleUV=uv+upUV*clamp(8.25-p.y,0,13);
          float2 bounded=clamp(sampleUV,margin,1-margin);
          float3 lidColor=tex2Dgrad(_MainTex,bounded,dx,dy).rgb;
          float valid=(1-smoothstep(.026,.067,length(sampleUV-uv)))*
                      (1-smoothstep(.55,1.1,abs(lidColor.r-color.r)))*
                      (1-smoothstep(.0001,.002,length(sampleUV-bounded)));
          float closing=zone*(1-smoothstep(-blur,blur, p.y-upper))*
                      smoothstep(-blur,blur,p.y-lid)*valid*saturate(_Blink*4);
          float lidSeam=exp2(-1.2*(p.y-lid)*(p.y-lid));
          color=lerp(color,lidColor*(.91-.22*lidSeam),closing);
          }
          [branch] if(wet<=0){
              eyeSocket(_Uniform,p.xy,abs(p.z),face*(1-smoothstep(4.1,8,d))*(1-saturate(_Blink)),color);
              return;
          }
          // Two supplied eye maps contain a blank or an off-centre iris.
          // Replace only the wet opening, leaving lashes and brows intact.
          float repair=max(1-step(.5,abs(_Uniform-62)),1-step(.5,abs(_Uniform-96)));
          // Reproject the existing iris in the measured eye plane. Only
          // the wet opening moves. UV seams retain the source pigment.
          float2 gaze=clamp(_FocusOffset/s,-1.55,1.55);
          float2 inverseX=(dx*b.y-dy*a.y)*sign(det)/max(.001,abs(det));
          float2 shift=inverseX*gaze.x+upUV*gaze.y;
          float2 pupilUV=clamp(uv-shift,margin,1-margin);
          float3 originalIris=tex2Dgrad(_MainTex,pupilUV,dx,dy).rgb;
          float follow=(1-smoothstep(.004,.018,length(shift)))*
                       (1-smoothstep(.00015,.001,length(pupilUV-uv+shift)));
          float radius=length(p.xy-gaze);
          color=lerp(color,originalIris,wet*follow*(1-smoothstep(5.8,9.6,radius)));
          float3 iris=lerp(float3(.036,.024,.013),float3(.139,.084,.042),smoothstep(1,4,radius));
          iris*=1-.69*(1-smoothstep(1.4,2.8,radius));
          float3 fixedEye=lerp(iris,float3(.43,.395,.355),smoothstep(5.05,6.2,radius));
          color=lerp(color,fixedEye,wet*repair);
          color*=lidTransmission(p.xy,gaze,lid,d,wet);
          color*=1-wet*(.07+.12*smoothstep(-1,4,p.y));
          float sclera=wet*smoothstep(4.9,7.8,radius);
          // Keep baked white highlights from competing with the live
          // reflection. The compression leaves source eye colour intact.
          color/=1+sclera*.97*max(0,dot(color,float3(.21,.71,.08))-.12);
          eyeSocket(_Uniform,p.xy,abs(p.z),face*(1-smoothstep(4.1,8,d))*(1-saturate(_Blink)),color);
          float lamp=windowReflection(p.xy,gaze,a,b);
          // Filter the wet margin along its curved tangent. Using the
          // horizontal derivatives unchanged allowed the outer corners to sparkle.
          float2 tearDx=float2(a.x,a.y-.028*p.x*a.x);
          float2 tearDy=float2(b.x,b.y-.028*p.x*b.x);
          float tear=corneaGlint(float2(p.x,p.y-lower-.25),float2(.094,2.41),tearDx,tearDy);
          glint=(lamp*.69+tear*.17)*wet*smoothstep(-.24,.53,dot(n,key10()));
          if(_Uniform==55)glint*=.69;
      }
      float grainField(float2 p){
          float3 v=frac(float3(p.xyx)*float3(.1031,.11369,.13787));
          v+=dot(v,v.yzx+19.19);
          return frac((v.x+v.y)*v.z);
      }
      float fibreField(float2 p){
          float2 c=floor(p),t=frac(p);
          t=t*t*(3-2*t);
          return lerp(lerp(grainField(c),grainField(c+float2(1,0)),t.x),
                      lerp(grainField(c+float2(0,1)),grainField(c+1),t.x),t.y)-.5;
      }
      #if defined(SHADER_API_D3D11)
      [earlydepthstencil]
      #endif
      float4 portrait(StageVertex v):SV_Target {
          view10=sightline(v.view);
          float3 n=normalize(v.normal);
          if(dot(view10,n)<0)n=-n;
          float3 a=tex2D(_MainTex,v.uv).rgb;
          float3 broadSource=tex2Dbias(_MainTex,float4(v.uv,0,1.85)).rgb;
          float3 mr=tex2D(_Metal,v.uv).rgb;
          float3 s=tex2D(_Detail,v.uv).xyz*2-1;
          // The UV gradient follows both elbows, including mirrored islands.
          float3 px=ddx(v.view),py=ddy(v.view);
          float2 dx=ddx(v.uv),dy=ddy(v.uv);
          float3 h=cross(py,n),j=cross(n,px);
          float3 u=h*dx.x+j*dy.x,b=h*dx.y+j*dy.y;
          // Preserve the orientation of the UV derivatives through render
          // texture flips and opposite-facing triangles on double-sided cloth.
          float k=sign(dot(px,h))*rsqrt(max(1e-15,max(dot(u,u),dot(b,b))));
          u*=k;b*=k;
          float3 bind=v.rest;
          // The three fields describe light access at two scales and signed
          // edge curvature, baked against the geometry of this exact body.
          float shelter=1-v.surface.r;
          float fold=1-v.surface.g;
          float ridge=2*v.surface.b-1;
          float relief=saturate(.94*fold+max(-ridge,0)*.46);
          if(abs(_Uniform-49)<.1){
              // The scan bakes both blue dye and its brown transition onto
              // the shoulder. Reconstruct that panel up to the collar,
              // preserving the relief and leaving the sash and hands alone.
              float restoreDye=saffronSleeve(bind,v.visibility);
              float value=saturate(dot(a,float3(.21,.71,.08))*2.7);
              float3 saffron=float3(.69,.228,.009)*(.867+.213*value+.075*ridge);
              a=lerp(a,saffron,restoreDye);
              s.xy*=1-.46*restoreDye;
              mr.gb=lerp(mr.gb,float2(.77,.0),restoreDye);
              float under=slateRepair(a,1-step(.5,v.surface.a),a);
              mr.gb=lerp(mr.gb,float2(.795,0),under);
              s.xy*=1-.32*under;
          }
          float bareLimbs=0,rikishiFabric=0,wrapWeight=0,wrapPhase=0,lapLine=0;
          if(abs(_Uniform-53)<.1){
              // The karate scan has flesh pigment extending over both loose
              // sleeves. Their flared cuffs end at x = +/- .60 m in bind
              // space. The wrist passes inside that rim on a separate shell.
              float reach=abs(bind.x);
              float radius=length(bind.yz-float2(1.324,.007-(.681-reach)*.244));
              float rimEnd=.575+.030*smoothstep(.034,.063,radius);
              float sleeve=smoothstep(.116,.174,reach)*smoothstep(1.10,1.21,bind.y)
                         *(1-smoothstep(rimEnd-.004,rimEnd+.004,reach));
              float density=.665+.066*saturate(a.r)+.041*ridge-.088*relief;
              float2 seamDist=abs(reach-float2(.553,.562));
              float needle=1-smoothstep(.00065,.0017+.6*fwidth(reach),min(seamDist.x,seamDist.y));
              float thread=needle*(1-smoothstep(.002,.006,fwidth(reach)));
              float cotton=sleeve*(1-saturate(v.visibility.x+v.visibility.y*.31));
              a=lerp(a,float3(.986,.994,1)*density*(1-.205*thread),cotton);
              s.xy*=1-.53*cotton;
              s.x+=.088*thread*cotton;
              mr.gb=lerp(mr.gb,float2(.784,0),cotton);
          }
          if(abs(_Uniform-51)<.1){
              // A fitted indigo training top and shorts beneath the wrap.
              // A narrow woven selvage follows the rest-pose leg and sleeve.
              float hem=.497+.027*cos(15*bind.x);
              // The widest part of the flank projects beyond the armpit.
              // Keep the sleeve opening outside the rib cage in bind space.
              float cuff=abs(bind.x)-.389+.086*(bind.y-1.17)-.076*(1-smoothstep(1.09,1.24,bind.y));
              float onArm=smoothstep(.68,.93,bind.y)*smoothstep(.19,.31,abs(bind.x));
              float cut=max(hem-bind.y,max(cuff-.65*(1-onArm),.099*(v.visibility.w-.58)-max(0,.91-bind.y)));
              float openSkin=smoothstep(-.003,.002,cut);
              float warm=smoothstep(.015,.093,a.r-a.b);
              // Use a gradual transition at the truncated sleeve and stocking
              // boundaries, where the scan jumps from indigo to bare skin.
              float seam=max(1-smoothstep(.012,.057,abs(bind.y-.108)),
                     smoothstep(.54,.68,abs(bind.x))*(1-smoothstep(.723,.806,abs(bind.x))));
              float zone=saturate(openSkin*(1-warm*(1-.82*seam)));
              float fabricLight=.89+.28*saturate(5*a.g)+.075*ridge;
              float tint=fibreField(bind.xy*239+bind.z*83);
              float3 limbPigment=float3(.307,.141,.088)*lerp(fabricLight,1,seam)*(1+.051*tint-.12*fold);
              a=lerp(a,limbPigment,zone);
              bareLimbs=openSkin;
              mr.gb=lerp(mr.gb,float2(.55,0),zone);
              float welt=(1-smoothstep(.001,.0035+fwidth(cut),abs(cut+.014)));
              welt+=.68*(1-smoothstep(.001,.003+fwidth(cut),abs(cut+.021)));
              float panel=smoothstep(.82,.89,bind.y)*(1-saturate(v.visibility.x+v.visibility.y))*(1-openSkin)*(1-warm);
              panel*=1-smoothstep(1.375,1.462,bind.y);
              a+=panel*float3(.014,.029,.068)*fabricLight*(1+.12*tint);
              a=lerp(a,float3(.45,.306,.155)*fabricLight,saturate(.78*welt)*(1-smoothstep(.57,.69,bind.y)));
              float seamWeight;
              float clothPixel=max(length(ddx(bind)),length(ddy(bind)));
              float cutSkin=rikishiBib(bind,v.visibility.w,tint,ridge,clothPixel,a,seamWeight);
              float across=smoothstep(.792,.855,bind.y)*(1-smoothstep(1.42,1.47,bind.y))*
                   (1-smoothstep(.393,.486,abs(bind.x)));
              bareLimbs=lerp(bareLimbs,cutSkin,across);
              rikishiFabric=across*(1-cutSkin);
              float chest=smoothstep(.817,.905,bind.y)*(1-smoothstep(1.401,1.447,bind.y));
              relief*=1-.37*chest;
              s.xy*=1-.58*chest;
              mr.gb=lerp(mr.gb,float2(lerp(.765,.49,cutSkin),0),chest);
              s.y+=.086*seamWeight;
              // Sashiko-like crossing threads on a wrapped indigo belt. Its
              // borders and the overlap stay attached to the fitted wrap.
              float edge=bind.y-.106*abs(bind.x)+.015*cos(10*bind.x);
              float band=smoothstep(.638,.649,edge)*(1-smoothstep(.783,.793,edge));
              float apron=(1-smoothstep(.058,.078,abs(bind.x)))*smoothstep(.53,.589,bind.y)*(1-smoothstep(.65,.74,edge))*smoothstep(.014,.084,bind.z);
              float wrap=max(band,apron);
              // The base layer sits under the outer waist turn. Limit the upper
              // edge to the existing lower abdominal crease.
              wrap*=1-smoothstep(.84,.885,bind.y);
              // Register the four lap turns with the relief in RikishiFold.
              // Keep a separate mask. The training top begins above the belt.
              wrapWeight=band*(1-smoothstep(.84,.885,bind.y));
              rikishiFabric=max(rikishiFabric,wrap);
              float strand=(edge-.65+.002*sin(11*bind.x))*29.4118;
              wrapPhase=frac(strand+.5)-.5;
              lapLine=edge-.714+.148*bind.x+.007*sin(15*bind.x);
              float row=.5-.5*cos(6.283185*strand);
              float rib=pow(row,6)*(1-smoothstep(.22,.56,fwidth(strand)));
              float weave=fibreField(bind.xy*329+bind.z*97);
              float trim=(1-smoothstep(.001,.004,abs(edge-.661)))+(1-smoothstep(.001,.004,abs(edge-.771)));
              float3 dyed=float3(.036,.051,.091)*(.94+.32*weave-.45*rib);
              float ridgeY=frac((bind.y+.012*sin(12*bind.x))*97)-.5;
              float tape=(1-smoothstep(.002,.006,clothPixel))*smoothstep(.29,.49,abs(ridgeY));
              dyed*=1.05-.18*tape;
              dyed=lerp(dyed,float3(.39,.26,.105),trim*.72);
              a=lerp(a,dyed,wrap*.95);
              s.xy=lerp(s.xy,float2(.05*weave,.09*row+.083*sign(ridgeY)*tape),wrap*.77);
              mr.gb=lerp(mr.gb,float2(.78,.0),wrap);
              relief*=1-.46*wrap;
              // Keep the material on the torso continuous across the old
              // atlas. It had a shadowed seam through the sternum and wrists.
              float limb=saturate(bareLimbs+smoothstep(.475,.589,abs(bind.x)));
              // Match the replacement pigment under the cuffs to the face.
              // The old strong blue sleeves were suppressed by erasing nearly
              // all of the underlying relief. Restore the broad volume and
              // keep circulation confined to the actual bends of the limbs.
              float x=abs(bind.x);
              float hingeY=bind.x>0?.483:.492;
              float elbow=gauss11(float2((x-.541)/.059,(bind.y-1.375)/.154));
              float knee=gauss11(float2((x-.244)/.129,(bind.y-hingeY)/.065));
              float ankle=gauss11(float2((x-.245)/.107,(bind.y-.121)/.053));
              float bends=saturate(elbow+knee+.66*ankle);
              float mottled=fibreField(float2(24*bind.x+11*bind.z,21*bind.y-15*bind.z));
              float pale=smoothstep(.17,.39,a.r);
              float circulation=limb*bareLimbs;
              a*=1+circulation*(float3(-.18,-.081,-.046)*pale+
                      float3(.14,.22,.26)*mottled+float3(.026,-.125,-.148)*bends);
              s.xy*=1-.87*limb;
              s.z=lerp(s.z,1,limb);
              relief*=1-.37*limb;
              shelter*=1-.12*limb;
              mr.gb=lerp(mr.gb,float2(.53,0),limb);
          }
          float cuff=0;
          if(abs(_Uniform-56)<.1){
              // Continuous, unprinted cotton below the split jacket. Preserve
              // the original dark belt, bare ankle and the trouser folds.
              float cotton=smoothstep(.18,.224,bind.y)*(1-smoothstep(.641,.826,bind.y));
              float tail=smoothstep(.141,.172,bind.z)*smoothstep(.484,.548,bind.y)*(1-smoothstep(.101,.129,abs(bind.x)));
              cotton*=1-tail*(1-smoothstep(.035,.153,a.g));
              cuff=(1-smoothstep(.049,.084,abs(bind.x)))*smoothstep(.18,.202,bind.y)*(1-smoothstep(.285,.362,bind.y));
              cotton=max(cotton,cuff);
              a=lerp(a,float3(.71,.703,.69),cuff);
              s.xy*=1-.94*cotton;
              relief*=1-.55*cotton;
              shelter*=1-.28*cotton;
              a=lerp(a,float3(.73,.719,.685)*(.83+.17*saturate(a.g)),cotton);
              mr.gb=lerp(mr.gb,float2(.82,0),cotton);
          }
          float4 anatomy=saturate(v.visibility);
          float3 skull=(bind-_Skull.xyz)/_Skull.w;
          float3 mm=(bind-_Skull.xyz)*1000;
          float face=anatomy.x;
          float3 eyesMid=.5*(_FieldL.xyz+_FieldR.xyz);
          float3 faceMM=(mm-eyesMid)/max(.72,_FieldL.w);
          float cover=1-smoothstep(11,42,abs(faceMM.z));
          float eye,reflection;
          fieldEyes(mm,v.uv,n,dx,dy,face,a,eye,reflection);
          float palm=anatomy.y;
          float foot=anatomy.z*_Cut.x;
          float exposed=max(max(face,palm),max(foot,anatomy.w*_Cut.y));
          exposed=max(exposed,bareLimbs);
          if(_Dress>.5){
              float cut=_Dress<1.5?smoothstep(.94,1.04,bind.y):smoothstep(.151,.22,abs(bind.x));
              exposed=max(exposed,max(cut,1-smoothstep(.45,.54,bind.y)));
          }
          // Material maps on several uniforms include baked highlight flecks.
          // Split dark hide and webbing from the high-metal armour islands.
          float warm=smoothstep(.071,.32,(a.r-a.b)/max(.018,a.r));
          float mid=smoothstep(.19,.52,a.g/max(.009,a.r));
          float chroma=warm*mid*smoothstep(.014,.087,a.r);
          // Darker complexions can sit below the luminance cutoff used to
          // distinguish brown kit from skin. On the sleeveless capoeira kit,
          // use the measured head, hands and arms with a relative red ratio
          // instead. This keeps cloth and hair bands off the brow and chest.
          if(abs(_Uniform-55)<.5){
              float shaved=smoothstep(.002,.009,a.r)*smoothstep(.06,.24,(a.r-a.b)/max(.004,a.r));
              float shoulder=smoothstep(1.17,1.29,bind.y)*(1-smoothstep(1.59,1.71,bind.y));
              float neck=smoothstep(1.22,1.345,bind.y)*(1-smoothstep(.097,.151,abs(bind.x)));
              float torsoSkin=max(shoulder*smoothstep(.164,.212,abs(bind.x)),neck);
              float uncovered=smoothstep(1.05,1.16,bind.y)*shaved;
              exposed=max(max(exposed,torsoSkin),uncovered);
              chroma=max(chroma,shaved);
          }
          float metal=smoothstep(.22,.83,mr.b);
          // Reinstate metal suppressed by flat packing on the original
          // cuirass maps. Keep dyed cloaks and waist bindings in their own
          // material instead of assigning the whole torso to the plate.
          float spread=max(a.r,max(a.g,a.b))-min(a.r,min(a.g,a.b));
          float grey=1-smoothstep(.12,.345,spread/max(.015,max(a.r,max(a.g,a.b))));
          float iron=step(1.5,_FieldKit.z)*grey*smoothstep(.017,.096,a.g);
          float breast=smoothstep(.806,.959,bind.y)*(1-smoothstep(1.29,1.52,bind.y))*
                       (1-smoothstep(.182,.274,abs(bind.x)));
          float helm=face*smoothstep(-.011,.027,faceMM.y*.001);
          float armorZone=max(helm,breast);
          if(abs(_Uniform-41)<.5)armorZone=1;
          if(abs(_Uniform-15)<.5)armorZone=max(helm,anatomy.w);
          if(abs(_Uniform-16)<.5)armorZone=max(helm,anatomy.w);
          float bronze=(1-step(.5,abs(_FieldKit.z-1)))*smoothstep(.042,.188,a.r)*
                       smoothstep(.28,.54,a.g/max(.018,a.r));
          float tissueZone=face*cover*(1-smoothstep(-8,14,faceMM.y));
          metal=max(metal,armorZone*max(.72*iron,.49*bronze)*(1-tissueZone));
          // Bare head and arms share no metal with the white singlet.
          if(abs(_Uniform-55)<.5)metal=0;
          float fatigueSleeve=step(60.5,_Uniform)*step(_Uniform,100.5);
          float bareForearm=smoothstep(.302,.43,abs(bind.x))*(1-smoothstep(.615,.721,abs(bind.x)));
          float rolled=smoothstep(.194,.31,abs(bind.x))*(1-smoothstep(.6,.743,abs(bind.x)));
          if(abs(_Uniform-90)<.5)bareForearm=rolled;
          exposed=max(exposed,fatigueSleeve*bareForearm*anatomy.w);
          // Reject warm armour, pigmented shirt fronts and the webbing
          // of the field uniforms. Both gloves have independent masks.
          exposed*=chroma*(1-metal)*(1-eye)*(1-.83*_Cut.z*palm);
          // Include low-chroma black hair above the brow on bare-headed
          // athletes. Protect dark complexions and the rim of any helmet.
          float bareHead=step(49.5,_Uniform)*step(_Uniform,60.5);
          float crown=bareHead*smoothstep(24,46,faceMM.y);
          float mane=face*(1-metal)*(1-exposed)*(1-eye)*
                    (1-smoothstep(.009,.077,a.g))*(1-grey*.87*(1-crown));
          if(abs(_Uniform-55)<.5)mane*=smoothstep(17,32,faceMM.y);
          if(abs(_Uniform-15)<.5){
              // The Templar's beard continues below the jaw joint.
              float beard=smoothstep(-181,-121,faceMM.y)*(1-smoothstep(-55,-34,faceMM.y))
                         *(1-smoothstep(49,81,abs(faceMM.x)))*smoothstep(-52,-3,faceMM.z);
              mane=max(mane,beard*(1-smoothstep(.026,.086,a.g))*(1-metal));
              exposed*=1-mane;
          }
          float hair=saturate(mane*(1-smoothstep(.005,.038,mr.b)));
          float whiskers=beardRegion(_Uniform,faceMM)*(1-metal);
          exposed*=1-whiskers;
          hair=max(hair,whiskers);
          if(abs(_Uniform-51)<.5){
              // The tied bun extends past the skull volume used for the
              // face. Do not run the jersey weave up through the hair.
              float topknot=smoothstep(15,37,faceMM.y)*(1-smoothstep(.092,.16,abs(bind.x)))
                           *(1-smoothstep(.013,.083,a.g))*(1-exposed);
              hair=max(hair,topknot);
              metal=0;
              hair*=1-saturate(rikishiFabric+bareLimbs);
              exposed=max(bareLimbs,exposed*(1-rikishiFabric))*(1-hair);
          }
          inkHair(_Uniform,hair,a);
          float hide=max(anatomy.z*(1-_Cut.x),palm*_Cut.z);
          hide=max(hide,.73*warm*(1-smoothstep(.054,.18,a.g))*(1-face));
          hide*=saturate(1-metal-exposed);
          hide*=1-hair;
          float fabric=saturate((1-exposed)*(1-metal)-hide-eye-hair);
          if(abs(_Uniform-55)<.5){
              // Specular patches on the temples must not pick up the textile
              // normal. Keep hair and brows separate from the lighter jersey.
              float skinOnly=max(face,smoothstep(1.10,1.21,bind.y)*chroma);
              float dermis=skinOnly*(1-hair)*(1-eye);
              fabric*=1-skinOnly;
              hide*=1-skinOnly;
              exposed=max(exposed,dermis);
              s.xy*=1-.65*dermis;
              mr.g=lerp(mr.g,.61,.69*dermis);
          }
          float3 bindN=v.bindNormal;
          float faceSkin=face*exposed*smoothstep(.05,.59,skull.z);
          float cheek=exp2(-dot((abs(skull.xy)-float2(.44,.25))*float2(3,2),
                               (abs(skull.xy)-float2(.44,.25))*float2(3,2)));
          float bridge=exp2(-dot(skull.xy*float2(5,1.45),skull.xy*float2(5,1.45)));
          a*=1+faceSkin*cheek*float3(.044,-.024,-.035);
          // Work in rest-space millimetres. The finish deforms with each
          // triangle and remains continuous when the animation is paused.
          float2 lane=bind.xy+bind.z*float2(.573,.726)+_Uniform*.107;
          float footprint=max(length(ddx(lane)),length(ddy(lane)));
          float visiblePores=1-smoothstep(.0006,.0027,footprint);
          float fineGrain=fibreField(lane*516)*visiblePores;
          float threadNoise=fibreField(lane*147)*(1-smoothstep(.002,.008,footprint));
          float wear=fibreField(lane*36);
          // The Raider portrait has a cropped moustache and short stubble.
          // Work in facial millimetres to retain the lip opening and avoid
          // painting a dark band onto the cap, neck or webbing.
          [branch] if(_Uniform==75 && faceSkin>0){
              float x=abs(faceMM.x),y=faceMM.y;
              float upper=-68+34*smoothstep(14,55,x);
              float beard=(1-smoothstep(upper-8,upper+7,y))*smoothstep(-113,-91,y);
              float moustache=smoothstep(-56,-50,y)*(1-smoothstep(-48,-42,y))*
                               (1-smoothstep(16,25,x))*smoothstep(.5,4,x);
              float lip=exp2(-.008*x*x-.058*(y+59)*(y+59));
              float shortCrop=faceSkin*cover*max(beard,moustache)*(1-lip)*(1-eye);
              a*=1-saturate(.23+.32*fineGrain+.12*threadNoise)*shortCrop*float3(.93,.83,.72);
          }
          float2 weave=lane*float2(580,632);
          float visible=1-smoothstep(.24,.52,max(fwidth(weave.x),fwidth(weave.y)));
          float2 fibre=sin(weave*6.28318)*visible*fabric;
          float2 pilePhase=lane*float2(710,933)+wear*2.9;
          float2 pile=sin(pilePhase)*(1-smoothstep(1.34,3.14,fwidth(pilePhase)))
                     *(1-smoothstep(.0018,.005,footprint));
          float2 bump=.94*s.xy+.084*fibre+.044*pile*fabric;
          bump+=float2(.125*fineGrain+.052*threadNoise,.082*threadNoise-.093*fineGrain)*(1-metal);
          // Film grain must vanish below its sampling footprint. Resolve
          // mid-scale seams from the actual cloth at the current mip.
          float2 tick=float2(clamp(max(length(dx),length(dy))*.84,.00034,.0038),0);
          float3 levels=float3(.213,.715,.072);
          float2 emboss=float2(dot(tex2D(_MainTex,v.uv-tick).rgb-tex2D(_MainTex,v.uv+tick).rgb,levels),
                               dot(tex2D(_MainTex,v.uv-tick.yx).rgb-tex2D(_MainTex,v.uv+tick.yx).rgb,levels));
          bump+=clamp(emboss/(.115+dot(a,levels)),-.38,.38)*(.103*fabric+.044*exposed);
          bump*=1+.19*fabric+.09*exposed;
          float fleck=fibreField(lane*87+float2(1,6))*(1-smoothstep(.003,.011,footprint));
          a*=1+(.125*fleck+.073*ridge)*fabric+(.046*fineGrain+.055*fleck)*exposed;
          float3 neighbors=.25*(tex2D(_MainTex,v.uv+tick).rgb+tex2D(_MainTex,v.uv-tick).rgb+
                                tex2D(_MainTex,v.uv+tick.yx).rgb+tex2D(_MainTex,v.uv-tick.yx).rgb);
          float clarity=clamp(1.38*dot(tex2D(_MainTex,v.uv).rgb-neighbors,float3(.22,.71,.07)),-.105,.105);
          a*=1+clarity+fabric*(.108*wear+.119*threadNoise+.052*pile.x)+metal*.069*wear;
          a*=1+exposed*((.093*wear+.065*threadNoise)*float3(1,.47,.31)+.064*fineGrain);
          // Restore edge contrast on very dark textiles without lifting the blacks.
          a+=fabric*float3(.012,.015,.021)*smoothstep(.002,.045,a.g)*(1-smoothstep(.045,.15,a.g));
          float2 microUV=bind.xy+bind.z*float2(.47,-.31);
          float2 microSkin=tex2D(_StudioPores,microUV*8.6).rg*2-1;
          float2 microWeft=tex2D(_StudioLinenN,microUV*3.1).rg*2-1;
          bump+=microSkin*(exposed*.31+hide*.44)+microWeft*fabric*.29;
          ArtisanField(bind,_Uniform,_FieldKit.x,footprint,fabric,metal,hide,exposed,face,a,bump);
          // Bound imported normals on dislocated UVs at cuffs and collars.
          bump*=rsqrt(1+.54*dot(bump,bump));
          float3 normal=normalize(n*max(.38,s.z)+bump.x*u+bump.y*b);
          if(abs(_Uniform-41)<.5){
              normal=normalize(lerp(normal,n,.28*metal*(1-relief)));
          }
          // Carry the high frequency band of the studio scans onto the
          // expansion heads. Register to the measured cranium, subtract the
          // broad mip so no donor face or painted expression is transferred.
          Frame10 headFrame=basis10(n,bind,v.view);
          float2 headUV=(faceMM.xy+float2(96,122))/192;
          float edgeUV=max(abs(headUV.x-.5),abs(headUV.y-.5));
          float headMip=clamp(log2(max(1,headFrame.pixel*2000)),0,6);
          float mask=faceSkin*(1-smoothstep(.38,.49,edgeUV))*(1-smoothstep(2.35,4.1,headMip));
          float2 tile=.5*float2(fmod(_Uniform,2),fmod(floor(_Uniform*.5),2));
          float2 patchUV=tile+.5*clamp(headUV,.043,.957);
          float4 scan=0;
          [branch] if(mask>0){
          float4 detail=tex2Dlod(_PortraitMap,float4(patchUV,0,headMip));
          float4 broad=tex2Dlod(_PortraitMap,float4(patchUV,0,max(3.35,headMip)));
          scan=clamp(detail-broad,-.147,.147);
          float2 pores=tex2Dlod(_ScanRelief,float4(saturate(headUV),0,headMip)).rg-.502;
          // The portrait atlas folds periodic scan lines into its RG normals.
          // Use it for pigmentation only. Recover slopes from the relief
          // map and retain the actor's own details around eyes and lips.
          float landmarks=smoothstep(4,14,length(float2((abs(faceMM.x)-32)*.49,faceMM.y)))
                          *smoothstep(4,15,length(float2(faceMM.x*.45,faceMM.y+66)));
          float2 slope=clamp(pores,-.136,.136)*(.97*landmarks);
          normal=normalize(normal+rotate10(headFrame,float3(slope,0))*mask);
          a*=1+mask*(scan.b*1.07+scan.a*float3(.16,-.09,-.13));
          }
          // Compensate baked studio light only on the bright end of skin.
          // Keep dark complexions and the uniform trim at their authored values.
          float over=smoothstep(.195,.58,dot(a,levels))*exposed;
          a*=1-over*float3(.18,.235,.25);
          float3 light;
          float shadow=SHADOW_ATTENUATION(v);
          // The directional kernel bottoms out at .36. An already darker
          // cast shadow wins the minimum without another twelve reads.
          [branch] if(shadow>.36)shadow=min(shadow,proximity11(v.screen,v.view,key10()));
          float rough=clamp(.71*mr.g+.29*lerp(lerp(.77,.42,metal),.48,exposed),.29,.92);
          rough=clamp(rough+(.096*threadNoise+.07*wear)*(1-metal)+.101*metal*wear,.24,.94);
          rough=lerp(rough,clamp(.49+.19*mr.g+.083*wear-.094*ridge,.36,.74),hide);
          rough=lerp(rough,.53-.117*bridge+.041*cheek-.25*mask*scan.b,.79*faceSkin);
          float ao=contact10(n,v.screen,v.view)*shelterFromOpponent(v.view,n);
          ao*=1-v.cover*(.35+.65*ao);
          float diffuseAccess=clamp(1-.39*shelter-.27*relief+.058*max(0,ridge),.47,1.04);
          ao*=lerp(diffuseAccess,sqrt(diffuseAccess),.46*exposed);
          rough=clamp(rough+.14*relief-.081*max(0,ridge)+.076*fleck*fabric,.26,.94);
          float3 dye=a*lerp(float3(.79,.76,.74),float3(.96,.95,.93),max(exposed,metal));
          dye+=.021*sqrt(a)*fabric*(1-smoothstep(.012,.102,dot(a,float3(.213,.715,.072))));
          float tissue=faceSkin*cover*(1-eye);
          skinDetail(headFrame,bind,faceMM,_Uniform*.132,tissue,exposed,_Effort,dye,normal,rough);
          facialPlanes(headFrame,faceMM,frac(_Uniform*.618034),tissue,_Effort,_Blink,dye,normal,rough);
          garmentDetail(headFrame,bind,px,py,fabric,metal,relief,dye,rough,normal);
          // Shape the orbital rim, upper eyelid, bridge and cheek with the
          // same facial relief as the founding cast, registered per eye.
          [branch] if(tissue>.018){
              float3 e=float3(.65,0,0);
              float gx=faceRelief(faceMM-e,_Fighter,_Blink,_Effort)-faceRelief(faceMM+e,_Fighter,_Blink,_Effort);
              float gy=faceRelief(faceMM-e.yxz,_Fighter,_Blink,_Effort)-faceRelief(faceMM+e.yxz,_Fighter,_Blink,_Effort);
              float fade=tissue*(1-smoothstep(.0026,.0082,headFrame.pixel));
              normal=normalize(normal+rotate10(headFrame,float3(gx,gy,0))*(.68*fade));
              float orbit=gauss11(float2((abs(faceMM.x)-32)/18,(faceMM.y-6.5)/7));
              float lip=gauss11(float2(faceMM.x/20,(faceMM.y+49)/6));
              dye*=1+fade*(lip*float3(.051,-.089,-.068)-.157*orbit);
              rough-=.07*lip*fade;
              // Soft tissue changes colour and gloss independently. Use eye
              // spacing as the scale so the highlights track a turning head.
              float ax=abs(faceMM.x);
              float malar=gauss11(float2((ax-39)/20,(faceMM.y+24)/14));
              float browOil=gauss11(float2(ax/44,(faceMM.y-26)/17));
              float hollows=gauss11(float2((ax-47)/17,(faceMM.y+42)/21));
              float jawRoll=gauss11(float2(ax/49,(faceMM.y+89)/12));
              float perfusion=fade*malar*(.54+.46*saturate(_Effort));
              dye*=1+perfusion*float3(.082,-.042,-.049)
                     -fade*(.116*hollows+.18*jawRoll);
              rough=clamp(rough+fade*(.053*hollows-.077*browOil-.043*malar
                    +.033*microSkin.y),.28,.91);
          }
          fieldDressing(headFrame,bind,bindN,exposed,hide,fabric,metal,relief,ridge,wear,dye,rough,normal);
          // Resolve the body of a fold at gameplay distance. Hem and ridge
          // highlights follow the baked signed curvature instead of mirroring
          // across the UV seams. Compress material contrast over bare skin.
          float textile=fabric*(1-saturate(exposed+face+hair+eye));
          float roll=saturate(ridge*1.65);
          float hollow=smoothstep(.016,.41,relief+.084*shelter);
          dye*=1+textile*(.16*roll-.114*hollow);
          rough+=textile*(.058*hollow-.072*roll);
          // Duffel and military kit need edge definition on dark folds too.
          float wornEdge=(.38+.62*saturate(wear+.5))*roll;
          dye+=sqrt(max(0,dye))*wornEdge*(.037*textile+.059*hide+.083*metal);
          surfaceUHD(bind,n,u,exposed,fabric,metal,dye,rough,normal);
          float2 stitchSlope;
          tailoredFinish(bind,headFrame.pixel,max(fabric,hide),metal,
                         max(max(exposed,palm),max(hair,face)),dye,rough,stitchSlope);
          portraitSurface(bind,faceMM,headFrame.pixel,exposed,eye,metal,fabric,hair,_Effort,dye,rough,stitchSlope,float3(_Blink,_FocusOffset));
          fieldCostume(_Uniform,bind,faceMM,headFrame.pixel,textile,hide,metal,exposed,hair,eye,
                       v.visibility,ridge,wear,threadNoise,dye,rough,stitchSlope);
          [branch] if(abs(_Uniform-51)<.5){
              // Wrap follows the hip in bind space. Stagger the overlapping
              // turns and feather the woven edges at distance.
              float band=wrapWeight;
              float tension=smoothstep(.06,.17,abs(bind.x));
              float turn=wrapPhase;
              float rib=1-smoothstep(.026,.165,abs(turn));
              float border=smoothstep(.046,.056,abs(lapLine-.148*bind.x));
              float detail=1-smoothstep(.004,.012,headFrame.pixel);
              float fold=smoothstep(.11,.16,abs(bind.x))*(1-smoothstep(.165,.19,abs(bind.x)));
              // A lap has a dark pocket immediately below the projecting
              // edge and a narrow highlight above. The height profile
              // stays continuous when a texel crosses a wrap repeat.
              float lip=exp2(-154*(turn-.092)*(turn-.092));
              float pocket=exp2(-89*(turn+.058)*(turn+.058));
              float grain=(.14*threadNoise+.21*fineGrain)*(1-.46*tension);
              float frontTurn=smoothstep(-.025,.093,bind.z);
              float tuck=exp2(-3200*(lapLine+.009)*(lapLine+.009));
              float welt=exp2(-5300*(lapLine-.012)*(lapLine-.012));
              float press=frontTurn*(.15*welt-.23*tuck);
              float bend=detail*(.22*lip-.31*pocket+grain);
              dye*=1+band*clamp(-.10+.12*border-.075*fold+press+bend,-.58,.39);
              stitchSlope.y+=band*(.78*press+detail*(.28*(lip-pocket)+.061*threadNoise));
              stitchSlope.x+=band*(.13*press+detail*sign(bind.x)*(.083*fold+.034*rib));
              // Shallow compression wrinkles terminate at the outer hip.
              // Filter both ridges as their wavelength approaches one pixel.
              float crease=abs(lapLine+.102*abs(bind.x)-.014-.003*threadNoise);
              float gatherFold=(exp2(-18600*crease*crease)-.43*exp2(-3100*crease*crease))
                              *smoothstep(.04,.126,abs(bind.x))*frontTurn*detail;
              dye*=1-.31*gatherFold*band;
              stitchSlope.y+=.19*band*gatherFold;
              rough=lerp(rough,.77,.62*band);
          }
          [branch] if(_Uniform==74){
              // vertex10 reverses local Z. Positive bind.z is the same
              // chest face as the carrier webbing in FieldCostume.
              float vestY=bind.y+.06*abs(bind.x);
              float front=smoothstep(.063,.144,bind.z)*(1-smoothstep(.15,.206,abs(bind.x)));
              float carrier=front*smoothstep(1.01,1.08,vestY)*(1-smoothstep(1.34,1.41,vestY))
                  *(1-saturate(exposed+metal+hair+palm))*(1-smoothstep(.004,.01,headFrame.pixel));
              float u=frac(vestY*24)-.5;
              float vStitch=smoothstep(.41,.49,abs(frac(bind.x*18)-.5));
              float edge=1-smoothstep(.028,.111,abs(abs(u)-.284));
              dye*=1+carrier*(.17*vStitch-.22*edge+.07-.27*smoothstep(.27,.4,abs(u)));
              stitchSlope.y+=carrier*sign(u)*.26*edge;
              float strap=abs(bind.x)-(.118+.082*(bind.y-1.21));
              float harness=front*smoothstep(1.08,1.15,bind.y)*(1-smoothstep(1.43,1.51,bind.y))
                  *(1-smoothstep(.026,.035,abs(strap)))*(1-saturate(exposed+metal+hair+palm));
              float seam=smoothstep(.018,.022,abs(strap));
              float welt=1-smoothstep(.003,.012,abs(abs(strap)-.018));
              dye*=1+harness*(-.32+.31*welt-.14*seam);
              stitchSlope.x+=harness*.22*sign(strap*bind.x)*seam;
              rough=lerp(rough,.76,harness*.45);
          }
          // The edge of the saffron robe folds back over itself. Keep the
          // stitch length in metres and fade the stitches before they alias.
          // Derive coverage from the finished cloth so the slate lining,
          // wrist, waist tie and sandal straps cannot pick up gold thread.
          if(abs(_Uniform-49)<.1){
              float linen=textile*smoothstep(.012,.065,dye.r-dye.b)*(1-saturate(exposed+hair+palm));
              float sleeve=smoothstep(.501,.557,abs(bind.x))*smoothstep(1.16,1.24,bind.y);
              float skirt=1-smoothstep(.51,.58,bind.y);
              float panel=linen*max(sleeve,skirt);
              float rimLine=lerp(bind.y-.427+.012*abs(bind.x),abs(bind.x)-.624+.061*(bind.y-1.39),sleeve);
              float acrossEdge=lerp(bind.x+.23*bind.z,bind.y+.57*bind.z,sleeve);
              float stitchSize=headFrame.pixel;
              float turned=tailorStroke(rimLine,.012,stitchSize);
              float welt=tailorStroke(abs(rimLine)-.009,.0016,stitchSize);
              float cotton=tailorStroke(abs(rimLine)-.006,.00082,stitchSize);
              float dash=.53+.47*sin(816*acrossEdge)*(1-smoothstep(.001,.0034,stitchSize));
              float seamShade=panel*(.093*turned+.24*welt-.32*cotton*dash);
              dye*=1-seamShade*float3(.84,1.08,1.16);
              rough+=panel*(.035*turned-.095*cotton*dash);
              stitchSlope+=panel*sign(rimLine)*float2(sleeve*sign(bind.x),skirt)*(.102*welt-.062*cotton);
          }
          // Character lighting must follow the same skin across the neck,
          // wrists and face even after the portrait and tailoring overrides.
          // Use curvature for the knuckles, not painted stripes on the hand.
          float bareSurface=saturate(exposed)*(1-saturate(hair+eye+metal+hide));
          float handRidge=palm*saturate(ridge*2.75+.24);
          float heat=saturate(_Effort)*bareSurface;
          // Vascular response is strongest across the cheek and nose.
          // Break the sweat film over dry high points on the brow and hands.
          float pressure=tissue*bareSurface*saturate(.77*cheek+.38*bridge);
          float blush=bareSurface*handRidge+.47*heat+pressure*(.56*heat+.91*_Impact);
          float moisture=saturate(.52+.21*wear+.33*microSkin.x+.16*threadNoise);
          float film=heat*moisture*saturate(.36+faceSkin*(.48+.42*bridge)-.41*handRidge);
          dye*=1+float3(.048,-.021,-.039)*blush;
          rough=lerp(rough,clamp(rough+.033*threadNoise-.034*handRidge-.029*heat-.091*film,.298,.78),bareSurface);
          normal=normalize(normal+rotate10(headFrame,float3(stitchSlope,0)));
          rough=lerp(rough,.54+.10*threadNoise,hair);
          rough=lerp(rough,.235,eye);
          // Silky bundles span several pixels at fight distance. Let single
          // strands resolve only in close-ups, along the combed direction.
          float crest=smoothstep(26,78,faceMM.y);
          float knot=step(.5,1-abs(_Uniform-51))*crest;
          // Both close cuts break up into flecks, without long parallel locks.
          float curl=step(abs(_Uniform-54.5),.6)*crest;
          float ribbon=bind.x*(1-.31*knot)+.016*sin(19*bind.y+_Uniform)+.24*bind.z;
          ribbon+=whiskers*(.165*bind.x*sin(16*bind.y)+.0041*threadNoise+.0013*fineGrain);
          [branch] if(_Uniform==51){
              float gather=atan2(bind.x+.0001,.123-bind.z);
              ribbon=lerp(ribbon,.075*gather+.002*sin(13*gather+16*bind.y)+.023*bind.y,knot);
          }
          float tuft=fibreField(float2(89*ribbon,17*bind.y+23*bind.z));
          float lockPhase=1120*ribbon+5*tuft;
          float locks=sin(lockPhase)*(1-smoothstep(1.1,3.12,fwidth(lockPhase)));
          float wisp=hair*(1-smoothstep(.0036,.008,headFrame.pixel));
          // Keep fwidth above this branch. The strand normals and anisotropic
          // lobes contribute exactly zero away from the hair mask.
          float3 hairLight=0;
          [branch] if(wisp>0 || (_Uniform==24 && whiskers>0)){
          float bundles=lerp(.62*tuft+.24*locks,1.17*fleck+.48*threadNoise,curl);
          bundles=lerp(bundles,.82*tuft+.29*threadNoise+.09*locks,knot);
          // The broad phase is useful on long head hair but repeated as
          // dark parallel bars on cropped beards. Break it up at two scales.
          bundles=lerp(bundles,.35*tuft+.07*locks+.41*threadNoise+.28*fineGrain-.04,whiskers);
          [branch] if(_Uniform==24){
              float combX=faceMM.x*(1-.002*faceMM.y)+3.7*sin(.09*faceMM.y+.037*faceMM.x);
              float groove=sin(.39*combX+.85*threadNoise)+.44*sin(.91*combX+.041*faceMM.y);
              float broad=sin(.15*combX+.6*groove);
              float visibility=whiskers*(1-smoothstep(.002,.005,headFrame.pixel));
              bundles+=visibility*(.29*groove+.21*broad);
              // Low-frequency locks remain readable at the distance
              // at which individual fibres converge into a pixel.
              dye*=1+whiskers*(-.25+.13*broad+.07*groove);
              // This is after the final stitch normal was applied. Push
              // these locks in their own tangent plane, not into a dead
              // slope accumulator.
              normal=normalize(normal+rotate10(headFrame,float3(.16,.025,0))*visibility*groove);
          }
          dye*=1+(.63*bundles-.06)*wisp;
          normal=normalize(normal+rotate10(headFrame,float3(.22,.057,-.064))*bundles*wisp);
          dye*=1-.32*knot*wisp;
          // Sweep the lobe along the surface. The tied fan turns over
          // the top of the head and bends toward the wrapped root.
          float turn=smoothstep(1.706,1.766,bind.y)*knot;
          float3 comb=rotate10(headFrame,float3(.16+.19*tuft-.81*turn,
              1-.76*turn,-.43*crest+.77*turn));
          comb-=normal*dot(comb,normal);
          float shear=dot(comb,key10()+view10)*rsqrt(.013+dot(comb,comb));
          float luster=(exp2(-9*(shear-.17)*(shear-.17))+.34*exp2(-17*(shear+.37)*(shear+.37)))
              *saturate(11*dot(comb,comb));
          float roots=saturate(.51-.34*bundles-.17*locks);
          float occluded=wisp*roots*saturate(.43+.38*fold+.24*shelter);
          dye*=1-.22*occluded;
          rough=lerp(rough,.64-.18*luster+.08*tuft+.069*roots,wisp);
          hairLight=wisp*(luster*(.75+.55*bundles)*(.009+.054*sqrt(max(0,dye)))+
                 (1-roots)*pow(saturate(-shear+.21),3)*float3(.014,.009,.005)*saturate(.53+.47*crest));
          }
          // Closely spaced inside and outside turns can self-shadow twice
          // along the hem. Preserve broad cast shadows and the diffuse fold.
          ao=lerp(ao,max(ao,.86),cuff);
          shadow=lerp(shadow,max(shadow,.71),cuff);
          float3 col=color10(dye,n,normal,u,rough,metal,exposed,fabric,hide*.37,shadow,ao,light);
          col+=ao*shadow*hairLight;
          // Recover diffuse return in the shadow folds of unbleached wool,
          // night gear and dark binding. Keep the return tied to skylight.
          float upLight=saturate(.45+.55*dot(n,worldAxis(float3(0,1,0))));
          float dark=1-smoothstep(.022,.135,dot(dye,levels));
          float3 bounce=lerp(float3(.047,.032,.022),float3(.076,.097,.125),upLight);
          col+=sqrt(max(0,dye))*ao*bounce*dark*(fabric+.61*hide)*(1-.57*fold);
          float rim=pow(1-saturate(dot(normal,view10)),3);
          float3 sky=environment>3.5?_FieldSun.rgb:float3(.85,.9,1);
          col+=ao*dye*lerp(float3(.098,.078,.056),float3(.082,.108,.14),upLight);
          col+=ao*rim*shadow*sky*(.046*sqrt(a)*fabric+.039*metal);
          float leatherSheen=pow(saturate(dot(normal,normalize(key10()+view10))),26);
          col+=hide*ao*shadow*(.017+.038*roll)*(leatherSheen+.51*rim)*sky;
          float edgeTissue=saturate(.31*palm+faceSkin*smoothstep(40,76,abs(faceMM.x)));
          col+=skinReturn(dye,n,normal,key10(),rough,exposed,ao,shadow,_Effort,edgeTissue);
          float velvet=pow(1-saturate(dot(normal,view10)),3)*fabric*shadow*ao;
          col+=velvet*sqrt(a)*(.032+.029*max(0,ridge))*sky;
          // Retain local contrast around eye sockets, folds and seams under
          // the brighter inspection key. Dampen broad specular wash on skin.
          float softSkin=exposed*(1-metal);
          // Broad blood perfusion and compressed fibre sheen share the same
          // shadow term as the mesh, including on the underarm and neck.
          float flushZone=smoothstep(.05,.39,shelter+.24*fold)*softSkin;
          col*=1+flushZone*float3(.037,-.045,-.058);
          col*=1-.086*fabric*fold;
          col+=ao*shadow*sqrt(max(0,dye))*fabric*pow(saturate(dot(normal,normalize(key10()+view10))),12)*(.033+.021*wear);
          float shading=saturate(.5+.5*dot(normal,key10()));
          float headShade=(1-smoothstep(-.67,.32,dot(normal,worldAxis(float3(0,1,0)))))*face*softSkin;
          col*=1-(.079+.104*shading)*softSkin-.157*headShade;
          // Separate the cool, upward-facing bounce from the direct key.
          // Broad arm and calf surfaces lose curvature under uniform fill.
          float formLight=saturate(.48+.52*dot(n,key10()));
          float broadSkin=bareSurface*(1-.77*face);
          float bodyFalloff=1-formLight;
          col*=1+(.19*formLight-.29*bodyFalloff-.055)*broadSkin;
          col*=1-.13*(1-upLight)*fabric*(1-.55*metal);
          float edgeBounce=saturate(dot(n,worldAxis(float3(-.48,.76,.44))));
          col+=ao*(.064*broadSkin+.041*fabric)*edgeBounce*rim*sky;
          col*=1-bodyFalloff*broadSkin*float3(.047,.018,.003);
          float cavities=saturate(.38*shelter+.55*relief);
          col*=1-cavities*(.21+.105*fabric)*(1-.86*cuff);
          // Source sharpening is valid only where that source still supplies
          // the base colour. On a recut garment it brings the old edges back.
          float preserve=abs(_Uniform-51)<.5?0:1;
          if(_Uniform==28)preserve*=1-face;
          if(_Uniform==82)preserve*=1-breast;
          float sourceEdge=clamp(dot(a-neighbors,levels)/(.039+dot(neighbors,levels)),-.36,.31);
          float sourcePlane=clamp(dot(a-broadSource,levels)/(.083+dot(a,levels)),-.37,.28);
          // Limit contrast on skin and at atlas discontinuities.
          float edgeGain=(.96+.15*fabric+.14*metal-.16*softSkin);
          float planeGain=(.46+.23*fabric+.09*metal-.10*softSkin);
          float edgeShade=clamp(sourceEdge*edgeGain+sourcePlane*planeGain,-.46,.43);
          col*=1+edgeShade*preserve*(1-eye);
          // Roll off the brightest skin and fabric highlights in linear space.
          float luminance=dot(col,levels);
          col/=1+max(luminance-.39,0)*(.32*softSkin+.125*fabric);
          col+=reflection*ao*shadow*float3(.86,.926,1);
          col=shapeLight(col,dye,n,normal,view10,bind,key10(),worldAxis(float3(0,1,0)),ao,shadow,softSkin,metal,fabric,eye);
          col+=saturate(_Impact)*dye*.17;
          #if defined(GLADIATORS_REVIEW)
              // The editor can isolate the source atlas, material masks and
              // lighting in one pose without touching live actor materials.
              if(_ReviewLayer<1.5)return float4(tex2D(_MainTex,v.uv).rgb,1);
              if(_ReviewLayer<2.5)return float4(dye,1);
              if(_ReviewLayer<3.5)return float4(exposed,fabric,metal,1);
              if(_ReviewLayer<4.5)return float4(.5+.5*normal,1);
              if(_ReviewLayer<5.5)return float4(shadow,ao,SHADOW_ATTENUATION(v),1);
              if(_ReviewLayer<6.5)return float4(v.surface.rgb,1);
              return float4(rough,rough,rough,1);
          #endif
          return float4(GammaToLinearSpace(film9(col)),1);
      }
      ENDCG
    }
    UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
