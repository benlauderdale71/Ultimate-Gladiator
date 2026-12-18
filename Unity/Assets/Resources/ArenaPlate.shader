Shader "Gladiators/ArenaPlate" {
    Properties {
        _MainTex ("Plate", 2D) = "white" {}
        _Tint ("Light", Color) = (1,1,1,1)
        _Sprite ("Illustration", Float) = 0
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
            float _Contact, _Sprite, _Venue, _ArenaTime;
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
                if(_Sprite>.5) return tex2D(_MainTex,i.uv)*_Tint;
                // Fixed world-space projection. Mirror the painted wings beyond
                // the main set so the foreground keeps its scale at the corners.
                float2 world=(i.uv-.5)*float2(48,24);
                float2 uv=world/float2(8.15,4.58)+float2(.5,.247);
                float fade=smoothstep(3.25,6.8,abs(world.x));
                radius=dot((uv-.5)*2,(uv-.5)*2);
                uv.x=1-abs(frac(uv.x*.5)*2-1);
                float extra=max(0,max(uv.y-1,-uv.y));
                uv.y=saturate(1-abs(frac(uv.y*.5)*2-1));
                float depth=saturate((.36-uv.y)*3.0);
                float rain=abs(_Venue-1)<.1?1:0;
                float w=sin(uv.x*140+_ArenaTime*5)*cos(uv.y*310+_ArenaTime*3.1);
                uv.y+=depth*rain*w*.0018;
                half3 c=tex2D(_MainTex,uv).rgb;
                c+=depth*rain*max(w,0)*.034;
                if(_Venue<.5)c.r*=1+.036*sin(_ArenaTime*7+uv.x*21);
                // Atmospheric falloff belongs to the backdrop, never a fighter.
                float wall=smoothstep(.24,.35,uv.y);
                float lum=dot(c,half3(.213,.715,.072));
                c=lerp(c,lum.xxx,.14*wall);
                c*=1-.20*wall*(1-smoothstep(.31,.68,lum));
                c+=wall*half3(.006,.009,.015)*smoothstep(.41,.82,uv.y);
                c*=exp2(-extra*6)*(1-.46*fade);
                return half4(c*_Tint.rgb*(1-.31*saturate(radius)),1);
            }
            ENDCG
        }
    }
}
