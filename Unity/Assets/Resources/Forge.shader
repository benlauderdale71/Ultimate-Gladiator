Shader "Gladiators/Fighter" {
    Properties {
        _MainTex ("Albedo", 2D) = "white" {}
        _Detail ("Linear tangent-space normal", 2D) = "gray" {}
        _Metal ("Occlusion, roughness, metal", 2D) = "white" {}
        _Impact ("Hit response", Range(0,1)) = 0
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        LOD 300
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex, _Detail, _Metal;
        half _Impact;
        struct Input { float2 uv_MainTex; };
        void surf(Input IN, inout SurfaceOutputStandard o) {
            half3 col = tex2D(_MainTex, IN.uv_MainTex).rgb;
            half3 normal = tex2D(_Detail, IN.uv_MainTex).rgb * 2.0h - 1.0h;
            half3 orm = tex2D(_Metal, IN.uv_MainTex).rgb;
            o.Albedo = col;
            o.Normal = normalize(half3(normal.x, -normal.y, max(normal.z, 0.2h)));
            o.Metallic = smoothstep(0.036h, 0.94h, orm.b);
            o.Smoothness = clamp(1.0h - orm.g, 0.07h, 0.87h);
            o.Occlusion = lerp(0.67h, 1.0h, orm.r);
            o.Emission = col * (0.05h + 0.36h * _Impact);
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
