Shader "Gladiators/Fibres" {
    Properties { _MainTex ("Root dye", 2D) = "white" {} }
    SubShader {
        Tags {"RenderType"="TransparentCutout" "Queue"="AlphaTest"}
        Pass {
            Tags {"LightMode"="ForwardBase"}
            Cull Off
            AlphaToMask On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Venue;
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
                float clump=frac(67.13*i.uv.x+21.71*i.uv.y);
                float secondary=exp(-85*(th+.22-.13*grain)*(th+.22-.13*grain));
                half3 fiber=GammaToLinearSpace(tone)*(.39+.66*diffuse)*root;
                fiber+=half3(.011,.013,.017)*secondary*(.25+.75*grain)*root;
                fiber+=half3(.034,.026,.016)*sheen*(.26+.74*i.hair.x)*diffuse;
                fiber*=1-.34*fine;
                if(i.hair.z>2.5&&i.hair.z<3.5){
                    float3 chestnut=lerp(float3(.048,.022,.009),float3(.174,.090,.042),.63*grain+.37*clump);
                    fiber=lerp(fiber,chestnut*(.54+.62*diffuse)*root,.76);
                    fiber+=float3(.089,.065,.046)*secondary*root*grain;
                }
                if(i.hair.z>3.5){
                    float3 pigment=GammaToLinearSpace(dye)*(.43+.63*grain);
                    float stripe=exp2(-109*(th+.075-.16*clump)*(th+.075-.16*clump));
                    fiber=(pigment*(.45+.66*diffuse)+float3(.041,.048,.055)*stripe*(.31+.69*grain))*root;
                }
                float family=.5+.5*sin(i.uv.x*196+i.uv.y*45+2.2*i.hair.x);
                float glint=th-.12+.24*family;
                fiber*=lerp(.68,1.26,.66*family+.34*grain);
                fiber+=half3(.054,.046,.038)*exp2(-128*glint*glint)*root*grain;
                half3 back=(_Venue==1||_Venue==2)?half3(.38,.66,1):half3(1,.58,.26);
                float scatter=exp2(-36*(glint+.39)*(glint+.39));
                fiber+=back*scatter*(.013+.037*family)*root*root;
                float medulla=smoothstep(.03,.74,i.hair.x);
                fiber*=lerp(.78,1.05,medulla)*(.89+.18*clump);
                float coverage=1-.58*smoothstep(.64,1,i.hair.x);
                return half4(fiber,coverage);
            }
            ENDCG
        }
    }
}
