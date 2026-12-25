Shader "Gladiators/Fighter" {
 Properties {
    _Loom("Material scans",2DArray)="" {}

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
      #pragma editor_sync_compilation
      #pragma vertex vertex10
      #pragma fragment fragment10
      #pragma target 4.0
      #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
      #include "WarriorPass.cginc"
      ENDCG
    }
    UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
