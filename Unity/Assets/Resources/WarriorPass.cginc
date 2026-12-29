      #include "UnityCG.cginc"
      #include "AutoLight.cginc"
      sampler2D _MainTex,_Detail,_Metal,_WeaveMap,_SkinMap,_ReliefMap,_ArenaMap,_ScanRelief,_PortraitMap,_BodyMap;
      UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
      float _Impact,_Fighter,_OtherEye,_ArenaTime,_Blink,_Blood,_Integrity,_Effort;
      float _Preview,_StudioLight,_Venue,_ContactQuality,_MotionSurface;
      float4 _Eyes,_Complexion,_PortraitTile;
      // Preserve the same material equations. Folding the rig index at
      // compile time removes the unused garment and face branches on
      // the two heaviest principal actors. Other rigs use the uniform.
      #if defined(SCULPT_MENPO)
        #define _Fighter 1.0
      #elif defined(SCULPT_OPERATOR)
        #define _Fighter 2.0
      #elif defined(SCULPT_NORSE)
        #define _Fighter 3.0
      #endif
      #define armory _Preview
      #define studio _StudioLight
      #define environment (_Preview>.5?0.0:_Venue)
      #define reflectivity (1.0-_Preview)
      static const float tone=1,haveWork=1,materialMaps=1;
      float2 flipUV(float2 uv){return float2(uv.x,1-uv.y);}
      #define pageLod(tex,st,mip) tex2Dlod(tex,float4(flipUV(st),0,mip))
      #if UNITY_UV_STARTS_AT_TOP
        #define upDerivative(x) (-ddy(x))
      #else
        #define upDerivative(x) ddy(x)
      #endif
      // Project the posed body into the normal hemisphere in mesh space.
      // A convex surface cannot occlude itself. Opposed surfaces still
      // exchange shadow when the arm covers the camera's view of the chest.
      // Do this at vertices, once per pose, not in each UHD fragment.
      float4 _BodyShelter[9];
      float bodyCover(float3 p,float3 n){
        float loss=0;
        [unroll]for(int i=0;i<9;i++){
            float4 ball=_BodyShelter[i];
            float3 delta=ball.xyz-p;
            float inv=rsqrt(max(.0004,dot(delta,delta)));
            float angular=saturate(ball.w*inv);
            float forward=dot(n,delta)*inv;
            loss+=angular*angular*saturate(.86*forward+.14*angular);
        }
        // Overlapping blockers share part of the same hemisphere.
        return .54*loss/(.84+loss);
      }
      struct StageVertex {
        float4 pos:SV_POSITION;
        float2 uv:TEXCOORD0;
        float3 view:TEXCOORD1;
        float3 normal:TEXCOORD2;
        float3 rest:TEXCOORD3;
        float3 bindNormal:TEXCOORD4;
        float4 screen:TEXCOORD5;
        SHADOW_COORDS(6)
        float4 surface:TEXCOORD7;
        float4 visibility:TEXCOORD8;
        float cover:TEXCOORD9;
      };
      StageVertex vertex10(appdata_full v){
        StageVertex o;
        o.pos=UnityObjectToClipPos(v.vertex);
        o.uv=v.texcoord.xy;
        o.surface=v.color;o.visibility=v.texcoord3;
        o.cover=bodyCover(v.vertex.xyz,v.normal);
        o.normal=mul((float3x3)UNITY_MATRIX_V,UnityObjectToWorldNormal(v.normal));
        o.view=UnityObjectToViewPos(v.vertex.xyz);
        o.rest=v.texcoord1.xyz*float3(1,1,-1);
        o.bindNormal=v.texcoord2.xyz*float3(1,1,-1);
        o.screen=ComputeScreenPos(o.pos);
        TRANSFER_SHADOW(o);
        return o;
      }
      // Match the metric contact radius on the orthographic depth buffer.
      float contact10(float3 n,float4 screen,float3 viewPos){
        if(_ContactQuality<.5)return 1;
        float2 baseUV=screen.xy/screen.w;
        // A depth sample is meaningful only inside the camera's image. Fade
        // the final two pixels and clamp sampling to texel centers rather than
        // letting off-screen rays repeat a depth edge over the fighter.
        float2 screenSize=max(float2(1,1),_ScreenParams.xy);
        float2 margin=.5/screenSize;
        float2 ray=float2(.801,.598);
        float occ=0;
        float2 metric=unity_OrthoParams.xy;
        if(unity_OrthoParams.w<.5)metric=-2*viewPos.z/float2(UNITY_MATRIX_P._m00,abs(UNITY_MATRIX_P._m11));
        float2 invMetric=rcp(max(metric,.001));
        float2 freeSpace=min(baseUV,1-baseUV)-margin-2/screenSize;
        bool interior=all(freeSpace>=.062*invMetric);
        // In the motion preset integrate six radial intervals of the
        // original contact kernel. Keep the silhouette and border path exact.
        [branch] if(_MotionSurface>.5 && interior){
            [unroll]for(int i=0;i<6;i++){
                float2 offset=(1.40+2.04*i)*ray;
                float2 uv=baseUV+offset*(invMetric/197);
                float raw=SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(uv,0,0));
                #if defined(UNITY_REVERSED_Z)
                    float orthoZ=1-raw;
                #else
                    float orthoZ=raw;
                #endif
                float eyeZ=unity_OrthoParams.w>.5?lerp(_ProjectionParams.y,_ProjectionParams.z,orthoZ):LinearEyeDepth(raw);
                float3 v=float3(offset,197*(-viewPos.z-eyeZ));
                float r2=dot(v,v);
                float inv=rsqrt(max(.0001,r2));
                occ+=max(0,(dot(v,n)-.115)*inv-.119)*(1-smoothstep(7,42,r2*inv));
                ray=mul(float2x2(-.73737,-.67549,.67549,-.73737),ray);
            }
            return max(.436,1-occ*.256);
        }
        // Most pixels have a full sampling disc. Separate the two loops
        // so the driver can schedule all twelve dependent reads together.
        [branch] if(interior){
        [unroll]for(int j=0;j<12;j++){
            float2 delta=(.89+j*1.02)*ray/197;
            float2 tap=baseUV+delta*invMetric;
            float valid=1;
            float2 safeTap=tap;

            float z=SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(safeTap,0,0));
            #if defined(UNITY_REVERSED_Z)
              z=1-z;
            #endif
            float depth10=lerp(_ProjectionParams.y,_ProjectionParams.z,z);
            if(unity_OrthoParams.w<.5)depth10=_ProjectionParams.y*_ProjectionParams.z/max(.0001,lerp(_ProjectionParams.z,_ProjectionParams.y,z));
            float dz=-viewPos.z-depth10;
            float3 dir=float3(delta,dz)*197;
            float radius=max(.01,length(dir));
            occ+=valid*max(0,(dot(dir,n)-.115)/radius-.119)*(1-smoothstep(7,42,radius));
            ray=mul(float2x2(-.73737,-.67549,.67549,-.73737),ray);
        }
        }else{
        // Only edge pixels use the guarded walk. Retain every sample
        // while keeping the seldom-used clamp path compact.
        [loop]for(int j=0;j<12;j++){
            float2 delta=(.89+j*1.02)*ray/197;
            float2 tap=baseUV+delta*invMetric;
            float valid=1;
            float2 safeTap=tap;
            [branch] if(!interior){
                float2 edge=min(tap-margin,1-margin-tap)*screenSize;
                valid=smoothstep(0,2,min(edge.x,edge.y));
                safeTap=clamp(tap,margin,1-margin);
            }
            float z=SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(safeTap,0,0));
            #if defined(UNITY_REVERSED_Z)
              z=1-z;
            #endif
            float depth10=lerp(_ProjectionParams.y,_ProjectionParams.z,z);
            if(unity_OrthoParams.w<.5)depth10=_ProjectionParams.y*_ProjectionParams.z/max(.0001,lerp(_ProjectionParams.z,_ProjectionParams.y,z));
            float dz=-viewPos.z-depth10;
            float3 dir=float3(delta,dz)*197;
            float radius=max(.01,length(dir));
            occ+=valid*max(0,(dot(dir,n)-.115)/radius-.119)*(1-smoothstep(7,42,radius));
            ray=mul(float2x2(-.73737,-.67549,.67549,-.73737),ray);
        }
        }
        return max(.436,1-occ*.128);
      }
      #include "Costume.cginc"
      #include "CostumeFinish.cginc"
      // A broad side key describes the form at fighting distance. Use the
      // smooth normal for the shadow / light split so animated microdetail
      // never shifts the terminator across the cheeks or elbows.

      float grain3(float3 p);
      float3 shapeLight(float3 c,float3 baseColor,float3 smoothN,float3 fineN,float3 eyeRay,float3 restPoint,
                        float3 key,float3 up,float ao,float vis,float skin,float metal,float fabric,float eyes){
          float3 across=normalize(cross(up,eyeRay)+float3(.00001,0,0));
          float side=dot(key,across)<0?-1:1;
          float3 source=.78*side*across+.51*up+.34*eyeRay;
          float light=smoothstep(-.37,.83,dot(smoothN,source));
          float lit=saturate(.76*light+.24*saturate(dot(fineN,source)));
          float horizon=saturate(.55+.45*dot(smoothN,up));
          float exposed=saturate(ao)*saturate(vis);
          float3 cool=float3(.76,.863,1.035), warm=float3(1.12,1.019,.897);
          // Weight indirect light by surface orientation and venue. Separate
          // cool wet paving, dry earth and torch-lit sand from studio fill.
          float cold=(_Venue==2||_Venue==7||_Venue==10||_Venue==11||_Venue==15)?1:0;
          float amber=(_Venue==6||_Venue==8||_Venue==12||_Venue==17)?1:0;
          float3 ground=float3(.98,.83,.76);
          if(_Preview<.5){
              ground=lerp(ground,float3(.72,.83,.99),cold);
              ground=lerp(ground,float3(1.11,.78,.57),amber);
              warm+=cold*float3(-.074,-.016,.071)+amber*float3(.051,-.017,-.058);
          }
          float3 bounce=lerp(ground,cool,horizon);
          float3 tint=lerp(bounce,warm,lit)*(.68+.57*lit);
          float3 diffuse=c*lerp(1,tint,.73+.19*fabric-.20*metal);
          // Soft secondary reflection from above and behind. Avoid bright
          // outlines on recessed edges or regions under a helmet.
          float3 back=-.79*side*across+.55*up-.24*eyeRay;
          float glint=saturate(dot(lerp(smoothN,fineN,.43),back));
          float edge=1-saturate(dot(smoothN,eyeRay));
          float separation=glint*glint*(.12+.88*edge*edge)*exposed;
          diffuse+=separation*float3(.57,.77,1)*(.07+.19*metal+.21*sqrt(saturate(baseColor)));
          float3 halfRay=normalize(eyeRay+source);
          float shine=saturate(dot(fineN,halfRay));
          shine*=shine;shine*=shine;shine*=shine;shine*=shine;
          diffuse+=exposed*shine*shine*(.043*skin+.097*metal)*warm;
          // Broad softbox response broken up by actual surface relief.
          // Suppress the lobe on occluded cloth and bare skin under armour.
          float micro=saturate(14*(1-dot(fineN,smoothN)));
          float grazing=edge*edge*(.4+.6*edge);
          float fibre=exposed*fabric*grazing*(.12+.22*micro);
          diffuse+=fibre*sqrt(saturate(baseColor))*cool;
          float soft=saturate(dot(smoothN,halfRay));
          soft*=soft;soft*=soft;soft*=soft;
          diffuse+=skin*exposed*soft*soft*(.019+.022*micro)*warm;
          diffuse*=1-saturate(skin+fabric)*(.076*micro+.085*(1-lit))*(1-.63*metal);
          // A small amount of red scatter on the transition into shadow.
          diffuse+=skin*baseColor*ao*lit*(1-lit)*float3(.31,.043,.012);
          // Construct a restrained contrast curve in linear light.
          // Scale all channels together before restoring fabric chroma.
          // Deep colour survives under helmets and speculars stay neutral.
          float3 weights=float3(.2126,.7152,.0722);
          float value=max(.0001,dot(diffuse,weights));
          float anatomy=saturate(skin);
          float clothMask=saturate(fabric)*(1-anatomy)*(1-metal);
          float rolloff=1-smoothstep(.32,1.06,value);
          float form=(lit-.42)*(.26+.14*clothMask)+.17*(horizon-.48);
          float curve=(value-.105)/(.18+value);
          float gain=1+rolloff*(form+.23*curve)+.072*exposed*metal;
          float3 grey=float3(value,value,value);
          float saturation=.092*anatomy+.21*clothMask+.085*metal;
          float3 graded=diffuse+(diffuse-grey)*saturation*rolloff;
          float3 floorColor=diffuse*.63;
          graded=max(floorColor,graded)*gain;
          // A broad reflected lobe belongs on upward-facing metal,
          // never on the flesh below a plate or on bare eye whites.
          float facing=saturate(dot(fineN,up));
          float topBand=facing*facing*exposed*metal;
          graded+=topBand*cool*(.024+.12*sqrt(saturate(baseColor)));
          // Broad studio reflection on curved plates with a cool upper
          // strip and warm return from the floor. Let the micro-normal
          // break up the strip without turning every pore into a glint.
          float3 r=reflect(-eyeRay,normalize(lerp(smoothN,fineN,.68)));
          float highStrip=saturate(1-abs(dot(r,up)-.44)*3.75);
          float rimBand=saturate(1-abs(dot(r,across)+.57*side)*5.4);
          float panel=highStrip*highStrip*(.19+.81*rimBand)+.21*rimBand*rimBand;
          float3 returnLight=lerp(ground,cool,horizon)*(.10+.26*sqrt(saturate(baseColor)));
          graded+=returnLight*panel*metal*exposed*(1-.66*anatomy);
          float viewGrazing=1-saturate(dot(smoothN,eyeRay));
          float fuzzEdge=viewGrazing*viewGrazing*clothMask*exposed;
          graded+=fuzzEdge*(.022+.13*sqrt(saturate(baseColor)))*bounce;
          float microKey=clamp(dot(fineN-smoothN,source),-.42,.42);
          float shadeRelief=microKey*(.36*anatomy+.59*clothMask+.4*metal);
          float3 lowWarm=float3(.091,.032,.018)*anatomy*(1-lit)*exposed;
          graded=graded*(1+shadeRelief)+lowWarm*sqrt(saturate(baseColor));
          // Preserve neutral highlights. Keep colours separated in the
          // diffuse band of dyed fabric, lacquer and tarnished metals.
          float panelTone=max(0,dot(graded,weights));
          float chromaMask=rolloff*(.17*clothMask+.07*anatomy+.085*metal);
          graded=max(.69*graded,graded+(graded-panelTone)*chromaMask);
          // Material variation follows the bind surface even when an arm
          // crosses the screen. Attenuate every spatial band independently
          // before the projected sample size reaches a single pixel.
          float footprint=max(length(ddx(restPoint)),length(ddy(restPoint)));
          float3 site=restPoint+float3(.13,-.085,.27);
          float coarse=(grain3(site*float3(38,49,38))-.5)*(1-smoothstep(.006,.019,footprint));
          float nap=(grain3(site*float3(173,94,153))-.5)*(1-smoothstep(.002,.0057,footprint));
          float pore=(grain3(site*float3(527,631,569))-.5)*(1-smoothstep(.00054,.0017,footprint));
          float leather=saturate(1-anatomy-clothMask-metal);
          float edgeLight=saturate(dot(fineN,source)*.65+.35);
          float recess=saturate(-microKey*2.4+coarse*.35);
          float catchLight=saturate(microKey*2.7+nap*.62+.13)*edgeLight;
          float surface=clothMask*(.28*coarse+.42*nap+.22*pore)+
                        leather*(.17*coarse+.27*nap+.23*pore)+metal*(.12*coarse+.2*nap);
          float friction=saturate(.5-.48*restPoint.y+.38*abs(restPoint.x));
          float3 variation=anatomy*(float3(.19,.086,.05)*coarse+float3(.11,.144,.152)*nap+.19*pore);
          variation+=surface+microKey*(.54*clothMask+.37*metal+.28*anatomy+.29*leather);
          graded*=clamp(1+variation-.15*recess,.62,1.45);
          float3 reflection=lerp(warm,cool,saturate(.33+.64*facing));
          float polished=metal*saturate(.43+.53*panel+.26*friction+nap*.32);
          float3 sheen=reflection*(.18*polished+.027*leather+.017*anatomy+.018*clothMask);
          graded+=exposed*sheen*catchLight*catchLight;
          // Preserve the diffuse hue as brightness changes. Bring out
          // coloured cloth in shade without clipping the bright metal lobes.
          float luminance=dot(graded,weights);
          float dye=(.205*clothMask+.086*leather+.052*metal+.022*anatomy)*rolloff;
          graded=max(.78*graded,graded+dye*(graded-luminance));
          graded*=1+rolloff*(.15*(lit-.48)+.072*(horizon-.43));
          // Estimate curvature in camera space, normalized by the bind
          // footprint. Suppress silhouettes, sharp discontinuities and
          // unresolved patches before using it to shade folds and bevels.
          float3 nx=ddx(smoothN),ny=upDerivative(smoothN);
          float reliable=smoothstep(.12,.42,dot(smoothN,eyeRay))*
                         (1-smoothstep(.034,.17,dot(nx,nx)+dot(ny,ny)))*
                         (1-smoothstep(.0024,.0064,footprint));
          float bend=(nx.x+ny.y)*(.019/max(.00032,footprint));
          float ridge=reliable*saturate(bend);
          float groove=reliable*saturate(-bend);
          float relief=1-.53*anatomy;
          graded*=1-groove*relief*(.15+.09*(1-lit));
          graded+=ridge*exposed*reflection*(.008+.074*metal+.015*leather)*relief;
          // Lift dark areas proportionally to the resolved material.
          // Adding a flat fill here compresses small luminance differences
          // in shaded cloth, especially on the full-body camera.
          float shadeGain=rolloff*(.065+.105*clothMask+.05*leather)*(1-lit)*ao;
          graded*=1+bounce*shadeGain;
          // Resolve the side of a weave or bevel that faces the key.
          // Opposing planes get a cooler secondary response in shadow.
          float microRim=clamp(dot(fineN-smoothN,back),-.36,.36);
          float sideSlope=microKey*(.57+.43*edgeLight)+.36*(1-lit)*microRim;
          float amplitude=.87*clothMask+.63*leather+.38*anatomy+.72*metal;
          float reliefBand=sideSlope*amplitude+(.29*nap+.22*pore)*relief;
          graded*=clamp(1+reliefBand*(.64+.36*rolloff),.69,1.36);
          return lerp(max(0,graded),c,saturate(eyes)*.9);
      }
      #include "WindowsSurface.cginc"
