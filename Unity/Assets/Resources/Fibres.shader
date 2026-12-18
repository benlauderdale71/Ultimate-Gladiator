Shader "Gladiators/Fibres" {
    Properties { _MainTex ("Root dye", 2D) = "white" {} }
    SubShader {
        Tags {"RenderType"="TransparentCutout" "Queue"="AlphaTest"}
        Pass {
            Tags {"LightMode"="ForwardBase"}
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            sampler2D _MainTex;
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 hair:TEXCOORD1;float3 tangent:TEXCOORD2; };
            Out vert(appdata_full v){
                Out o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;o.hair=v.texcoord1.xyz;
                o.tangent=UnityObjectToWorldDir(v.texcoord2.xyz);return o;
            }
            half4 frag(Out i):SV_Target {
                half3 dye=LinearToGammaSpace(tex2D(_MainTex,i.uv).rgb);
                half lum=dot(dye,half3(.2,.64,.16));
                if(i.hair.z<.5&&((dye.r-dye.b>.22&&dye.r>.61)||lum<.05))discard;
                half3 tone=lerp(dye,lum.xxx,.17)*(.89+.35*i.hair.x)*i.hair.y;
                float3 tangent=normalize(i.tangent);
                float3 l=normalize(_WorldSpaceLightPos0.xyz);
                float3 h=normalize(l+UNITY_MATRIX_V[2].xyz);
                float nl=dot(tangent,l),th=dot(tangent,h);
                float diffuse=sqrt(saturate(1-nl*nl));
                float sheen=exp(-41*(th-.09)*(th-.09))+.34*exp(-18*(th+.21)*(th+.21));
                float fine=step(1.5,i.hair.z);
                float root=lerp(.53,1.05,smoothstep(.0,.81,i.hair.x));
                float grain=frac(i.hair.y*37.2);
                float secondary=exp(-85*(th+.22-.13*grain)*(th+.22-.13*grain));
                half3 fiber=GammaToLinearSpace(tone)*(.39+.66*diffuse)*root;
                fiber+=half3(.036,.042,.057)*secondary*(.25+.75*grain)*root;
                fiber+=half3(.064,.054,.043)*sheen*(.26+.74*i.hair.x)*diffuse;
                fiber*=1-.34*fine;
                if(i.hair.z>2.5)fiber=lerp(fiber,half3(.111,.069,.042)*(.54+.93*grain)*root,.81);
                return half4(fiber,1);
            }
            ENDCG
        }
    }
}
