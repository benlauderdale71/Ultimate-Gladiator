Shader "Gladiators/Menpo" {
    Properties {
        _MainTex ("Pigment", 2D) = "white" {}
        _MaskMap ("Metal, occlusion, detail, gloss", 2D) = "white" {}
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma editor_sync_compilation
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex, _MaskMap;
        struct Input { float2 uv_MainTex; };
        void surf(Input i, inout SurfaceOutputStandard o) {
            half4 finish=tex2D(_MaskMap,i.uv_MainTex);
            o.Albedo=tex2D(_MainTex,i.uv_MainTex).rgb;
            o.Occlusion=finish.g;
            o.Metallic=finish.r;
            o.Smoothness=finish.a;
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Standard"
}
