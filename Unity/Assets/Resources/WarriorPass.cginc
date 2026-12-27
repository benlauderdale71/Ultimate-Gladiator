      #include "UnityCG.cginc"
      #include "AutoLight.cginc"
      sampler2D _MainTex,_Detail,_Metal,_WeaveMap,_SkinMap,_ReliefMap,_ArenaMap,_ScanRelief,_PortraitMap,_BodyMap;
      UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
      float _Impact,_Fighter,_OtherEye,_ArenaTime,_Blink,_Blood,_Integrity,_Effort;
      float _Preview,_StudioLight,_Venue,_ContactQuality;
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
      };
      StageVertex vertex10(appdata_full v){
        StageVertex o;
        o.pos=UnityObjectToClipPos(v.vertex);
        o.uv=v.texcoord.xy;
        o.surface=v.color;o.visibility=v.texcoord3;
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
      #include "WindowsSurface.cginc"
