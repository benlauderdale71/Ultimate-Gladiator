Shader "Gladiators/MotionFighter" {
 Properties {
    _Loom("Material scans",2DArray)="" {}
    _MainTex ("Albedo", 2D) = "white" {}
    _Detail ("Tangent normal", 2D) = "gray" {}
    _Metal ("Material response", 2D) = "white" {}
    _Impact ("Impact",Range(0,1)) = 0
 }
 SubShader {
    Tags { "RenderType"="Opaque" }
    Cull Off
    CGINCLUDE
      // The distant variants can skip the loom array. Its texture
      // gets stripped, leaving the shared sampler orphaned in Unity.
      // Bind the R8 lattice directly at distance, as FieldPortrait
      // does. Keep the shared sampler for sampler-limited close shots.
      #if defined(ARCADE_DISTANCE)
        #define GLADIATORS_FIELD_GRAIN 1
      #else
        #define SCULPT_LATTICE 1
      #endif
      #include "WarriorPass.cginc"
      // The combat mesh already carries a sampled relief field. Keep its
      // large folds and seam weights on the original vertices. The full
      // close camera still uses Sculpt's curved patches and microgeometry.
      StageVertex motionVertex(appdata_full v) {
        float headBand=1-smoothstep(.07,.18,abs(v.texcoord1.y-.001*_Eyes.z));
        float ridge=(v.color.a-.502)*lerp(.00635,.00188,smoothstep(1.43,1.56,v.texcoord1.y));
        float height=ridge+v.texcoord3.w*lerp(.00445,.00148,headBand);
        v.vertex.xyz+=v.normal*(v.color.b*height);
        return vertex10(v);
      }
      half4 motionDepth(StageVertex i):SV_Target {
        if(_ShoeCut>0)clip(i.rest.y-_ShoeCut);
        return 0;
      }
    ENDCG
    Pass {
      Tags {"LightMode"="Always"}
      ColorMask 0 ZWrite On ZTest LEqual
      CGPROGRAM
      #pragma target 4.6
      #pragma vertex motionVertex
      #pragma fragment motionDepth
      ENDCG
    }
    Pass {
      Tags {"LightMode"="ForwardBase"}
      ZWrite Off ZTest Equal
      CGPROGRAM
      #pragma target 4.6
      #pragma vertex motionVertex
      #pragma fragment motionShade
      #pragma multi_compile_local_fragment __ ARCADE_DISTANCE
      #pragma multi_compile_local_fragment __ SCULPT_MENPO SCULPT_NORSE SCULPT_OPERATOR
      #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
      #if defined(SHADER_API_D3D11)
      [earlydepthstencil]
      #endif
      half4 motionShade(StageVertex i):SV_Target { return fragment10(i); }
      ENDCG
    }
    UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}