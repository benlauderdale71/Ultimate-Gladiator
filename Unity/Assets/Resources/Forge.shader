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
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 4.0
        sampler2D _MainTex, _Detail, _Metal;
        half _Impact;
        float4 _Eyes;
        float _OtherEye,_Fighter,_Blink,_Integrity,_Blood,_Effort,_ArenaTime;
        sampler2D _WeaveMap, _ReliefMap, _ArenaMap, _SkinMap;
        struct Input { float2 uv_MainTex; float3 rest; float3 viewDir; };
        void vert(inout appdata_full v, out Input o) {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            o.rest=v.texcoord1.xyz*float3(1,1,-1);
        }
        void surf(Input IN, inout SurfaceOutputStandard o) {
            half3 col = tex2D(_MainTex, IN.uv_MainTex).rgb;
            half3 normal = tex2D(_Detail, IN.uv_MainTex).rgb * 2.0h - 1.0h;
            half3 orm = tex2D(_Metal, IN.uv_MainTex).rgb;
            float3 p=IN.rest;
            float3 mm=p*1000;
            bool second=mm.x>(_Eyes.x+_Eyes.y)*.5;
            float2 eye=mm.xy-float2(second?_Eyes.y:_Eyes.x,_Eyes.z);
            float mask=(1-smoothstep(7.5,10.5,length(eye*float2(.395,1))))*
                (1-smoothstep(9,17,abs(mm.z-(second?_OtherEye:_Eyes.w))))*step(.5,abs(_Fighter-10));
            float span=sqrt(saturate(1-eye.x*eye.x/301));
            float aperture=smoothstep(-1.25,.6,min(span*(6.3-8.5*_Blink)-.2-1.65*_Blink-eye.y,eye.y+5.25*span+.1-2.35*_Blink));
            float2 screen=float2(sin(_ArenaTime*2.2+_Fighter),cos(_ArenaTime*2.7))*.7;
            float iris=1-smoothstep(3.4,5.4,length(eye-screen));
            float glint=1-smoothstep(.25,1.15,length(eye-screen-float2(-1.5,1.5)));
            col=lerp(col,lerp(col*float3(.84,.76,.73),col*(1-iris*.47)+glint*.27,aperture),mask);
            float2 uv=p.xy+p.z*float2(.38,.58);
            float skin=saturate((col.r-col.b)*4)*(1-orm.b);
            float2 tile=lerp(float2(1,1),float2(0,0),step(.33,orm.b));
            half3 weave=tex2D(_WeaveMap,(tile+.018+.964*frac(uv*6))/3).rgb-.51;
            half3 relief=tex2D(_ReliefMap,frac(uv*7)*.499).rgb-.50;
            float detail=1-smoothstep(.002,.008,length(fwidth(p)));
            half3 pores=tex2D(_SkinMap,frac(uv*5)*.333).rgb-.5;
            normal.xy+=lerp(weave.xy,relief.xy+pores.xy*.24,skin)*detail*.34;
            col*=1+weave.z*detail*.21+skin*_Effort*float3(.07,-.015,-.025);
            float scars=sin(p.x*72+p.y*18+weave.r*3)+.57*sin(p.x*26-p.y*35)+.3*cos(p.z*123);
            float wound=smoothstep(1.38,1.74,scars+_Blood*.94)*saturate(_Blood*4)*smoothstep(.15,.72,p.y);
            col=lerp(col,half3(.112,.003,.001),wound*.88);
            col*=1-(1-_Integrity)*orm.b*.29*step(.05,weave.y);
            o.Albedo = col;
            o.Normal = normalize(half3(normal.x, -normal.y, max(normal.z, 0.2h)));
            o.Metallic = smoothstep(0.036h, 0.94h, orm.b);
            o.Smoothness = clamp(1.0h - orm.g, 0.07h, 0.87h);
            o.Occlusion = lerp(0.67h, 1.0h, orm.r);
            float3 view=normalize(IN.viewDir);
            float edge=pow(1-saturate(dot(view,o.Normal)),3);
            half3 reflected=tex2D(_ArenaMap,saturate(.5+reflect(-view,o.Normal).xy*.44)).rgb;
            o.Emission = col * (.048h+.36h*_Impact)+reflected*o.Metallic*(.10+edge*.33)+edge*float3(.055,.046,.037);
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
