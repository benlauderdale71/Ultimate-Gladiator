Shader "Gladiators/Fibres" {
    Properties { _MainTex ("Root dye", 2D) = "white" {} }
    SubShader {
        Tags {"RenderType"="TransparentCutout" "Queue"="AlphaTest"}
        Pass {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 hair:TEXCOORD1; };
            Out vert(appdata_full v){
                Out o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;o.hair=v.texcoord1.xyz;return o;
            }
            half4 frag(Out i):SV_Target {
                half3 dye=LinearToGammaSpace(tex2D(_MainTex,i.uv).rgb);
                half l=dot(dye,half3(.2,.64,.16));
                if(i.hair.z<.5&&((dye.r-dye.b>.22&&dye.r>.61)||l<.05))discard;
                half3 tone=lerp(dye,l.xxx,.17)*(.89+.35*i.hair.x)*i.hair.y;
                return half4(GammaToLinearSpace(tone+half3(.12,.107,.09)*i.hair.x*i.hair.x),1);
            }
            ENDCG
        }
    }
}
