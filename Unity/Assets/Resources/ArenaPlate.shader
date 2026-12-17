Shader "Gladiators/ArenaPlate" {
    Properties {
        _MainTex ("Plate", 2D) = "white" {}
        _Tint ("Light", Color) = (1,1,1,1)
        _Contact ("Contact shadow", Float) = 0
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 _Tint;
            float _Contact;
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Out vert(appdata_base v) {
                Out o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                return o;
            }
            half4 frag(Out i):SV_Target {
                float2 p=i.uv*2-1;
                float radius=dot(p,p);
                if(_Contact > .5) return half4(_Tint.rgb,_Tint.a*pow(saturate(1-radius),2));
                half3 c=tex2D(_MainTex,i.uv).rgb;
                return half4(c*_Tint.rgb*(1-.31*saturate(radius)),1);
            }
            ENDCG
        }
    }
}
