Shader "Gladiators/Fibres" {
    Properties { _MainTex ("Root dye", 2D) = "white" {} }
    SubShader {
        Tags {"RenderType"="TransparentCutout" "Queue"="AlphaTest"}
        Pass {
            Tags {"LightMode"="ForwardBase"}
            Cull Off
            AlphaToMask On
            CGPROGRAM
            #pragma editor_sync_compilation
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Venue;
            #include "Lighting.cginc"
            sampler2D _MainTex,_StudioStrands,_StudioGloss;
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 hair:TEXCOORD1;float3 tangent:TEXCOORD2;float3 ray:TEXCOORD3; };
            Out vert(appdata_full v){
                Out o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;o.hair=v.texcoord1.xyz;
                o.tangent=UnityObjectToWorldDir(v.texcoord2.xyz);
                o.ray=lerp(WorldSpaceViewDir(v.vertex),UNITY_MATRIX_V[2].xyz,unity_OrthoParams.w);
                return o;
            }
            // Approximate pixel integration of a narrow anisotropic highlight.
            // Broaden the lobe by footprint variance while conserving its integral.
            float FibreLobe(float d,float sharpness,float span){
                float variance=min(.12,span*span/12);
                float broaden=1+2*sharpness*variance;
                return rsqrt(broaden)*exp(-sharpness*d*d/broaden);
            }
            half4 frag(Out i):SV_Target {
                half3 dye=LinearToGammaSpace(tex2D(_MainTex,i.uv).rgb);
                half lum=dot(dye,half3(.2,.64,.16));
                bool cutout=i.hair.z<.5&&((dye.r-dye.b>.22&&dye.r>.61)||lum<.05);
                half3 tone=lerp(dye,lum.xxx,.17)*(.89+.35*i.hair.x)*i.hair.y;
                float3 tangent=normalize(i.tangent);
                float3 l=normalize(_WorldSpaceLightPos0.xyz);
                // A perspective close-up sees a distinct half-vector on
                // each lock. Keep the parallel rays of the Arcade camera.
                float3 view=normalize(i.ray);
                float3 h=l+view;
                h*=rsqrt(max(.00001,dot(h,h)));
                float nl=dot(tangent,l),th=dot(tangent,h);
                float diffuse=sqrt(saturate(1-nl*nl));
                float thSpan=fwidth(th);
                float sheen=FibreLobe(th-.09,41,thSpan)+.34*FibreLobe(th+.21,18,thSpan);
                float fine=step(1.5,i.hair.z);
                float root=lerp(.53,1.05,smoothstep(.0,.81,i.hair.x));
                float grainPhase=i.hair.y*37.2;
                float clumpPhase=67.13*i.uv.x+21.71*i.uv.y;
                float grain=lerp(frac(grainPhase),.5,smoothstep(.5,1.5,fwidth(grainPhase)));
                float clump=lerp(frac(clumpPhase),.5,smoothstep(.5,1.5,fwidth(clumpPhase)));
                float secondary=FibreLobe(th+.22-.13*grain,85,thSpan+.13*min(1,fwidth(grainPhase)));
                float stripeSpan=thSpan+.16*min(1,fwidth(clumpPhase));
                // Use the unwrapped gradient for the two registered scans.
                // Otherwise crossing a card boundary picks a coarse mip and
                // flashes a pale stripe through a turning beard.
                float2 cardLocal=float2(i.uv.x*5+.14*i.hair.y,saturate(i.hair.x));
                float2 cardUV=float2(frac(cardLocal.x),cardLocal.y);
                float2 axisU=ddx(cardLocal),axisV=ddy(cardLocal);
                float familyPhase=i.uv.x*196+i.uv.y*45+2.2*i.hair.x;
                float family=.5+.5*sin(familyPhase)*(1-smoothstep(1.2,3.141593,fwidth(familyPhase)));
                float glint=th-.12+.24*family;
                float glintSpan=thSpan+.12*min(2,fwidth(familyPhase));
                // Complete screen derivatives on the whole quad first. Rejected
                // root cards need neither a second map nor transmission shading.
                if(cutout)discard;
                half3 fiber=GammaToLinearSpace(tone)*(.39+.66*diffuse)*root;
                fiber+=half3(.011,.013,.017)*secondary*(.25+.75*grain)*root;
                fiber+=half3(.034,.026,.016)*sheen*(.26+.74*i.hair.x)*diffuse;
                fiber*=1-.34*fine;
                [branch] if(i.hair.z>2.5&&i.hair.z<3.5){
                    float3 chestnut=lerp(float3(.048,.022,.009),float3(.174,.090,.042),.63*grain+.37*clump);
                    fiber=lerp(fiber,chestnut*(.54+.62*diffuse)*root,.76);
                    fiber+=float3(.089,.065,.046)*secondary*root*grain;
                }
                [branch] if(i.hair.z>3.5){
                    float3 pigment=GammaToLinearSpace(dye)*(.43+.63*grain);
                    float stripe=FibreLobe(th+.075-.16*clump,75.553,stripeSpan);
                    fiber=(pigment*(.45+.66*diffuse)+float3(.041,.048,.055)*stripe*(.31+.69*grain))*root;
                }
                fiber*=lerp(.68,1.26,.66*family+.34*grain);
                fiber+=half3(.054,.046,.038)*FibreLobe(glint,88.723,glintSpan)*root*grain;
                half3 back=(_Venue==1||_Venue==2)?half3(.38,.66,1):half3(1,.58,.26);
                float scatter=FibreLobe(glint+.39,24.953,glintSpan);
                fiber+=back*scatter*(.013+.037*family)*root*root;
                float medulla=smoothstep(.03,.74,i.hair.x);
                fiber*=lerp(.78,1.05,medulla)*(.89+.18*clump);
                float4 card=tex2Dgrad(_StudioStrands,cardUV,axisU,axisV);
                float grainLoss=tex2Dgrad(_StudioGloss,cardUV,axisU,axisV).r;
                fiber*=.87+.25*card.a+.17*card.r;
                fiber+=sheen*card.a*(1-grainLoss)*half3(.065,.045,.027);
                // Absorption along dense roots, warm transmission through
                // the thinner outer third of each clump.
                float density=saturate(.68*card.a+.32*clump);
                float tip=smoothstep(.48,.98,i.hair.x);
                fiber*=1-.22*density*(1-tip);
                fiber+=GammaToLinearSpace(tone)*scatter*tip*(.16+.27*density);
                // The warmer secondary lobe slides in the opposite direction
                // to the cuticle sheen. Keep the highlight off dense roots.
                float tilt=th+.17-.085*family-.054*tip;
                float bounce=FibreLobe(tilt,62.0,glintSpan)*(1-.67*density);
                float transmission=saturate(dot(l,-view)*.5+.5);
                fiber*=1-.09*(1-root)*density;
                fiber+=half3(.037,.022,.011)*bounce*root*(.31+.69*transmission);
                // Break up flat, triangular tips on the long chin locks.
                // Fixed per-strand phase keeps coverage stable in motion.
                float longLock=step(2.5,i.hair.z)*(1-step(3.5,i.hair.z));
                // Keep groups of beard fibres distinct down to the tip.
                // Vary the absorption by the scanned strand density instead
                // of adding a screen-space noise layer that crawls in motion.
                float strand=card.a-.5;
                float taper=longLock*smoothstep(.24,.86,i.hair.x);
                fiber*=1+longLock*(.19*strand+.085*(grain-.5))*(.44+.56*tip);
                fiber+=longLock*tip*card.a*sheen*half3(.025,.015,.009);
                // Shadow between groups is strongest at the tied roots.
                // Let light through the warm tips of the longest plaits.
                float groupDepth=saturate(.59*density+.41*clump)*(1-tip);
                fiber*=1-.34*groupDepth;
                fiber+=back*(.019*transmission*tip*(.61+.39*family))*scatter;
                float coverage=(1-.58*smoothstep(.64,1,i.hair.x))*
                    (1-taper*(.055+.30*(1-card.a)+.12*(1-grain)));
                return half4(fiber,coverage*lerp(.76,1,card.a));
            }
            ENDCG
        }
    }
}
