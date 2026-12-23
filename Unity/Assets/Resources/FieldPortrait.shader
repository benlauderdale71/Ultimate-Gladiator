Shader "Gladiators/FieldPortrait" {
 Properties {
    _Loom ("Cloth scans", 2DArray) = "" {}
    _Chasing ("Plate and hide scans", 2DArray) = "" {}
    _MainTex ("Photographic color", 2D) = "white" {}
    _Detail ("Normal", 2D) = "gray" {}
    _Metal ("Material response", 2D) = "white" {}
    _Impact ("Impact",Range(0,1)) = 0
    _Uniform ("Tailoring",Float)=0
    _Dress ("Clothing cut",Float)=0
 }
 SubShader {
    Tags { "RenderType"="Opaque" }
    Pass {
      Tags {"LightMode"="ForwardBase"}
      Cull Off
      CGPROGRAM
      #pragma vertex vertex10
      #pragma fragment portrait
      #pragma target 4.0
      #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
      #include "WarriorPass.cginc"
      #include "Artisan.cginc"
      float4 _Skull,_Cut;
      float _Dress,_Uniform; sampler2D _StudioLinenN;
      UNITY_DECLARE_TEX2DARRAY(_Chasing);
      float4 _FieldKit,_FieldL,_FieldR;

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
          if(cloth>.01){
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
              map.w+=layer*(.086*tactical+.141*gi);
              map.xy+=strand*(.044*tactical+.091*gi)*projected*cloth;
              response+=.063*cloth*relief-.038*cloth*max(0,ridge);
          }
          if(skin>.01){
              float4 tissue=materialGrain(_Dermis,p,w,.089,frame.pixel,gloss);
              map+=tissue*(1.07*skin);
              response+=gloss*.37*skin;
          }
          if(hide>.01){
              float4 grain=fieldScan(local,w,2,.247,frame.pixel,gloss);
              map+=grain*(1.22*hide);
              response+=gloss*.49*hide;
              color*=1+detail*hide*(.18*max(0,ridge)-.12*relief+.09*worn);
          }
          if(metal>.01){
              float4 plate=fieldScan(local,w,0,.367,frame.pixel,gloss);
              float lip=smoothstep(.04,.49,ridge);
              float recess=saturate(relief+.22*worn)*(1-lip);
              float copper=1-smoothstep(.1,.5,abs(_FieldKit.z-1));
              float3 patina=lerp(float3(.29,.18,.11),float3(.276,.081,.069),copper);
              color*=1+detail*metal*(.24*lip-recess*patina);
              map+=plate*metal*(.82-.31*lip);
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
          float2 upUV=(dy*a.x-dx*b.x)*sign(det)/max(.001,abs(det));
          float2 sampleUV=uv+upUV*clamp(8.25-p.y,0,13);
          float2 margin=clamp(.5*(abs(dx)+abs(dy)),.0003,.21);
          float2 bounded=clamp(sampleUV,margin,1-margin);
          float3 lidColor=tex2Dgrad(_MainTex,bounded,dx,dy).rgb;
          float valid=(1-smoothstep(.026,.067,length(sampleUV-uv)))*
                      (1-smoothstep(.55,1.1,abs(lidColor.r-color.r)))*
                      (1-smoothstep(.0001,.002,length(sampleUV-bounded)));
          float closing=zone*(1-smoothstep(-blur,blur, p.y-upper))*
                      smoothstep(-blur,blur,p.y-lid)*valid*saturate(_Blink*4);
          float lidSeam=exp2(-1.2*(p.y-lid)*(p.y-lid));
          color=lerp(color,lidColor*(.91-.22*lidSeam),closing);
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
          float2 light=p.xy-.54*gaze-key10().xy*3.18;
          float lamp=corneaGlint(light,float2(1,1.55),a,b);
          float tear=corneaGlint(float2(p.x,p.y-lower-.25),float2(.094,2.41),a,b);
          glint=(lamp*.54+tear*.16)*wet*smoothstep(-.24,.53,dot(n,key10()));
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
      float4 portrait(StageVertex v):SV_Target {
          view10=sightline(v.view);
          float3 n=normalize(v.normal);
          if(dot(view10,n)<0)n=-n;
          float3 a=tex2D(_MainTex,v.uv).rgb;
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
              // The blue-grey trouser dye bled onto the scanned shoulder.
              // Restrict the repair to the upper robe, away from skin and sash.
              float shoulder=smoothstep(1.016,1.166,bind.y)*smoothstep(.067,.138,abs(bind.x));
              float blue=smoothstep(.59,.94,a.b/max(.006,a.r));
              float restoreDye=shoulder*blue*(1-saturate(v.visibility.x+v.visibility.y));
              float value=saturate(dot(a,float3(.21,.71,.08))*2.4);
              float3 saffron=float3(.69,.228,.009)*(.64+.92*value+.075*ridge);
              a=lerp(a,saffron,restoreDye);
              mr.gb=lerp(mr.gb,float2(.77,.0),restoreDye);
          }
          float bareLimbs=0;
          if(abs(_Uniform-51)<.1){
              // A fitted indigo training top and shorts beneath the wrap.
              // A narrow woven selvage follows the rest-pose leg and sleeve.
              float hem=.497+.027*cos(15*bind.x);
              // The widest part of the flank projects beyond the armpit.
              // Keep the sleeve opening outside the rib cage in bind space.
              float cuff=abs(bind.x)-.389+.086*(bind.y-1.17)-.076*(1-smoothstep(1.09,1.24,bind.y));
              float onArm=smoothstep(.68,.93,bind.y)*smoothstep(.19,.31,abs(bind.x));
              float cut=max(hem-bind.y,cuff-.65*(1-onArm));
              float openSkin=smoothstep(-.003,.002,cut);
              float warm=smoothstep(.015,.093,a.r-a.b);
              float zone=saturate(openSkin*(1-warm));
              float fabricLight=.89+.28*saturate(5*a.g)+.075*ridge;
              float tint=fibreField(bind.xy*239+bind.z*83);
              float3 limb=float3(.487,.253,.166)*fabricLight*(1+.051*tint-.12*fold);
              a=lerp(a,limb,zone);
              bareLimbs=openSkin;
              mr.gb=lerp(mr.gb,float2(.55,0),zone);
              float welt=(1-smoothstep(.001,.0035+fwidth(cut),abs(cut+.014)));
              welt+=.68*(1-smoothstep(.001,.003+fwidth(cut),abs(cut+.021)));
              float panel=smoothstep(.82,.89,bind.y)*(1-saturate(v.visibility.x+v.visibility.y))*(1-openSkin)*(1-warm);
              a+=panel*float3(.014,.029,.068)*fabricLight*(1+.12*tint);
              a=lerp(a,float3(.45,.306,.155)*fabricLight,saturate(.78*welt));
              // Sashiko-like crossing threads on a wrapped indigo belt. Its
              // borders and the overlap stay attached to the fitted wrap.
              float edge=bind.y-.106*abs(bind.x)+.015*cos(10*bind.x);
              float band=smoothstep(.638,.649,edge)*(1-smoothstep(.783,.793,edge));
              float apron=(1-smoothstep(.058,.078,abs(bind.x)))*smoothstep(.53,.589,bind.y)*(1-smoothstep(.65,.74,edge))*smoothstep(.014,.084,bind.z);
              float wrap=max(band,apron);
              // The base layer sits under the outer waist turn. Limit the upper
              // edge to the existing lower abdominal crease.
              wrap*=1-smoothstep(.84,.885,bind.y);
              float strand=edge*34+bind.x*.7;
              float row=.5+.5*sin(6.283185*strand);
              float rib=pow(row,6)*(1-smoothstep(.22,.56,fwidth(strand)));
              float weave=fibreField(bind.xy*329+bind.z*97);
              float trim=(1-smoothstep(.001,.004,abs(edge-.661)))+(1-smoothstep(.001,.004,abs(edge-.771)));
              float3 dyed=float3(.036,.051,.091)*(.94+.32*weave-.45*rib);
              dyed=lerp(dyed,float3(.39,.26,.105),trim*.72);
              a=lerp(a,dyed,wrap*.95);
              s.xy=lerp(s.xy,float2(.036*weave,.09*row),wrap*.77);
              mr.gb=lerp(mr.gb,float2(.78,.0),wrap);
              relief*=1-.46*wrap;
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
          float fatigueSleeve=step(60.5,_Uniform)*step(_Uniform,100.5);
          float bareForearm=smoothstep(.302,.43,abs(bind.x))*(1-smoothstep(.615,.721,abs(bind.x)));
          float rolled=smoothstep(.194,.31,abs(bind.x))*(1-smoothstep(.6,.743,abs(bind.x)));
          if(abs(_Uniform-90)<.5)bareForearm=rolled;
          exposed=max(exposed,fatigueSleeve*bareForearm*anatomy.w);
          // Reject warm armour, pigmented shirt fronts and the webbing
          // of the field uniforms. Both gloves have independent masks.
          exposed*=chroma*(1-metal)*(1-eye)*(1-.83*_Cut.z*palm);
          float mane=face*(1-metal)*(1-exposed)*(1-eye)*
                    (1-smoothstep(.009,.077,a.g))*(1-grey*.87);
          float hair=saturate(mane*(1-smoothstep(.005,.038,mr.b)));
          float hide=max(anatomy.z*(1-_Cut.x),palm*_Cut.z);
          hide=max(hide,.73*warm*(1-smoothstep(.054,.18,a.g))*(1-face));
          hide*=saturate(1-metal-exposed);
          hide*=1-hair;
          float fabric=saturate((1-exposed)*(1-metal)-hide-eye-hair);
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
          float2 weave=lane*float2(580,632);
          float visible=1-smoothstep(.24,.52,max(fwidth(weave.x),fwidth(weave.y)));
          float2 fibre=sin(weave*6.28318)*visible*fabric;
          float2 pile=sin(lane*float2(710,933)+wear*2.9)*(1-smoothstep(.0018,.005,footprint));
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
          float4 detail=tex2Dlod(_PortraitMap,float4(patchUV,0,headMip));
          float4 broad=tex2Dlod(_PortraitMap,float4(patchUV,0,max(3.35,headMip)));
          float4 scan=clamp(detail-broad,-.147,.147);
          float2 pores=tex2Dlod(_ScanRelief,float4(saturate(headUV),0,headMip)).rg-.502;
          float2 slope=scan.rg+clamp(pores,-.136,.136)*.83;
          normal=normalize(normal+rotate10(headFrame,float3(slope,0))*mask);
          a*=1+mask*(scan.b*1.07+scan.a*float3(.16,-.09,-.13));
          // Compensate baked studio light only on the bright end of skin.
          // Keep dark complexions and the uniform trim at their authored values.
          float over=smoothstep(.195,.58,dot(a,levels))*exposed;
          a*=1-over*float3(.18,.235,.25);
          float3 light;
          float shadow=min(SHADOW_ATTENUATION(v),proximity11(v.screen,v.view,key10()));
          float rough=clamp(.71*mr.g+.29*lerp(lerp(.77,.42,metal),.48,exposed),.29,.92);
          rough=clamp(rough+(.096*threadNoise+.07*wear)*(1-metal)+.101*metal*wear,.24,.94);
          rough=lerp(rough,clamp(.49+.19*mr.g+.083*wear-.094*ridge,.36,.74),hide);
          rough=lerp(rough,.53-.117*bridge+.041*cheek-.25*mask*scan.b,.79*faceSkin);
          float ao=contact10(n,v.screen,v.view)*shelterFromOpponent(v.view,n);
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
          if(tissue>.018){
              float3 e=float3(.65,0,0);
              float gx=faceRelief(faceMM-e,_Fighter,_Blink,_Effort)-faceRelief(faceMM+e,_Fighter,_Blink,_Effort);
              float gy=faceRelief(faceMM-e.yxz,_Fighter,_Blink,_Effort)-faceRelief(faceMM+e.yxz,_Fighter,_Blink,_Effort);
              float fade=tissue*(1-smoothstep(.0026,.0082,headFrame.pixel));
              normal=normalize(normal+rotate10(headFrame,float3(gx,gy,0))*(.68*fade));
              float orbit=gauss11(float2((abs(faceMM.x)-32)/18,(faceMM.y-6.5)/7));
              float lip=gauss11(float2(faceMM.x/20,(faceMM.y+49)/6));
              dye*=1+fade*(lip*float3(.051,-.089,-.068)-.157*orbit);
              rough-=.07*lip*fade;
          }
          fieldDressing(headFrame,bind,bindN,exposed,hide,fabric,metal,relief,ridge,wear,dye,rough,normal);
          surfaceUHD(bind,n,u,exposed,fabric,metal,dye,rough,normal);
          rough=lerp(rough,.54+.10*threadNoise,hair);
          rough=lerp(rough,.235,eye);
          float locks=sin(742*bind.x+11*wear+214*bind.z);
          float wisp=hair*(1-smoothstep(.0015,.005,headFrame.pixel));
          dye*=1+.19*locks*wisp;
          normal=normalize(normal+rotate10(headFrame,float3(locks*.11,0,-locks*.04))*wisp);
          // Closely spaced inside and outside turns can self-shadow twice
          // along the hem. Preserve broad cast shadows and the diffuse fold.
          ao=lerp(ao,max(ao,.86),cuff);
          shadow=lerp(shadow,max(shadow,.71),cuff);
          float3 col=color10(dye,n,normal,u,rough,metal,exposed,fabric,hide*.37,shadow,ao,light);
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
          float cavities=saturate(.38*shelter+.55*relief);
          col*=1-cavities*(.21+.105*fabric)*(1-.86*cuff);
          col*=1+clamp(dot(a-neighbors,levels)/(.039+dot(neighbors,levels)),-.36,.31)*(.34+.20*softSkin);
          // Roll off the brightest skin and fabric highlights in linear space.
          float luminance=dot(col,levels);
          col/=1+max(luminance-.39,0)*(.32*softSkin+.125*fabric);
          col+=reflection*ao*shadow*float3(.86,.926,1);
          col+=saturate(_Impact)*dye*.17;
          return float4(GammaToLinearSpace(film9(col)),1);
      }
      ENDCG
    }
    UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
