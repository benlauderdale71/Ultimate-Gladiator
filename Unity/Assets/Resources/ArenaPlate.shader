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
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 _Tint;
            float4 _StageSize;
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
                float2 uv=world/_StageSize.xy+float2(.5,_StageSize.z);
                float fade=1-smoothstep(.50,.76,abs(uv.x-.5));
                uv.x=1-abs(frac(uv.x*.5)*2-1);
                float extra=max(0,max(uv.y-1,-uv.y));
                uv.y=1-abs(frac(uv.y*.5)*2-1);
                float wet=step(.5,_Venue)*step(_Venue,2.5);
                float water=wet*(1-smoothstep(.12,.30,uv.y));
                float time=_ArenaTime;
                float wake=sin(uv.x*134+time*4.3)*cos(uv.y*384+time*3.1);
                uv.y+=water*wake*.0018;
                float wall=smoothstep(.26,.38,uv.y);
                float middle=1-smoothstep(.16,.40,abs(uv.x-.5));
                half3 c=tex2Dbias(_MainTex,float4(uv,0,wall*(.26+.89*middle))).rgb;
                float lum=dot(c,half3(.213,.715,.072));
                c=lerp(c,half3(.088,.098,.125),.13*middle*wall*(1-smoothstep(.53,.8,uv.y)));
                float fire=sin(time*6.1+uv.x*13)+.53*sin(time*13.2-uv.x*17);
                c+=water*max(wake,0)*.038;
                if(abs(_Venue-2)<.1){
                    float ripple=sin(23*uv.x+5*uv.y+time*.74+sin(17*uv.x-time*.53));
                    c+=float3(.17,1,.64)*max(0,c.g-c.r)*(.25+.45*ripple)*smoothstep(.68,.93,uv.y);
                }
                if(_Venue<2.5)c+=max(0,c.r-c.b*1.6)*smoothstep(.2,.42,abs(uv.x-.5))*fire*float3(.129,.061,.018);
                if(_Venue>2.5)c+=float3(.045,.031,.014)*smoothstep(.29,.6,uv.y)*saturate(1-abs(uv.x-.52-.4*uv.y)*9);
                radius=dot((uv-.5)*2,(uv-.5)*2);
                return half4(c*_Tint.rgb*(1-.156*saturate(radius))*exp2(-extra*6)*(.4+.6*fade),1);
            }
            ENDCG
        }
    }
}
