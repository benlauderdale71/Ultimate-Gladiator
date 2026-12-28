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

      float3 shapeLight(float3 c,float3 baseColor,float3 smoothN,float3 fineN,float3 eyeRay,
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
          return lerp(max(0,diffuse),c,saturate(eyes)*.9);
      }
      #include "WindowsSurface.cginc"
