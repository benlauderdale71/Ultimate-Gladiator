Shader "Gladiators/Fighter" {
 Properties {
    _MainTex ("Albedo", 2D) = "white" {}
    _Detail ("Tangent normal", 2D) = "gray" {}
    _Metal ("Material response", 2D) = "white" {}
    _Impact ("Impact",Range(0,1)) = 0
 }
 SubShader {
    Tags { "RenderType"="Opaque" }
    Pass {
      Tags {"LightMode"="ForwardBase"}
      Cull Off
      CGPROGRAM
      #pragma vertex vertex10
      #pragma fragment fragment10
      #pragma target 4.0
      #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
      #include "UnityCG.cginc"
      #include "AutoLight.cginc"
      sampler2D _MainTex,_Detail,_Metal,_WeaveMap,_SkinMap,_ReliefMap,_ArenaMap;
      UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
      float _Impact,_Fighter,_OtherEye,_ArenaTime,_Blink,_Blood,_Integrity,_Effort;
      float _Preview,_StudioLight,_Venue,_ContactQuality;
      float4 _Eyes,_Complexion;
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
      };
      StageVertex vertex10(appdata_full v){
        StageVertex o;
        o.pos=UnityObjectToClipPos(v.vertex);
        o.uv=v.texcoord.xy;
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
        float2 ray=float2(.801,.598);
        float occ=0;
        [unroll]for(int j=0;j<12;j++){
            float2 delta=(.89+j*1.02)*ray/197;
            float2 tap=baseUV+delta/unity_OrthoParams.xy;
            float z=SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(tap,0,0));
            #if defined(UNITY_REVERSED_Z)
              z=1-z;
            #endif
            float dz=-viewPos.z-lerp(_ProjectionParams.y,_ProjectionParams.z,z);
            float3 dir=float3(delta,dz)*197;
            float radius=max(.01,length(dir));
            occ+=max(0,(dot(dir,n)-.115)/radius-.119)*(1-smoothstep(7,42,radius));
            ray=mul(float2x2(-.73737,-.67549,.67549,-.73737),ray);
        }
        return max(.436,1-occ*.128);
      }
      #include "WindowsSurface.cginc"
      ENDCG
    }
    UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
