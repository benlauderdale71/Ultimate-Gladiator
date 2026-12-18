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
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 4.0
        sampler2D _MainTex, _Detail, _Metal;
        half _Impact;
        float4 _Eyes,_Complexion;
        float _OtherEye,_Fighter,_Blink,_Integrity,_Blood,_Effort,_ArenaTime;
        sampler2D _WeaveMap, _ReliefMap, _ArenaMap, _SkinMap;
        struct Input { float2 uv_MainTex; float3 rest; float3 viewDir; };
        void vert(inout appdata_full v, out Input o) {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            o.rest=v.texcoord1.xyz*float3(1,1,-1);
            v.normal=normalize(v.normal);
            float3 axis=v.tangent.xyz-v.normal*dot(v.normal,v.tangent.xyz);
            v.tangent.xyz=axis*rsqrt(max(dot(axis,axis),1e-8));
        }
        // Unity's decoded images have the opposite vertical UV origin to the source data.
        float2 atlasUV(float2 uv){return float2(uv.x,1-uv.y);}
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
            float upper=span*(6.3-8.5*_Blink)-.2-1.65*_Blink;
            float aperture=smoothstep(-1.25,.6,min(upper-eye.y,eye.y+(5.25-2.35*_Blink)*span+.1))*span;
            float2 dx=ddx(mm.xy),dy=ddy(mm.xy),ux=ddx(IN.uv_MainTex),uy=ddy(IN.uv_MainTex);
            float det=dx.x*dy.y-dx.y*dy.x;
            float2 lift=(uy*dx.x-ux*dy.x)*sign(det)/max(.001,abs(det));
            float safe=smoothstep(.018,.19,abs(det))*step(length(ux)+length(uy),.027);
            float cover=mask*safe*_Blink*(1-aperture)*(1-smoothstep(6.1,8.4,length(eye*float2(.395,1))));
            half3 lid=tex2Dgrad(_MainTex,IN.uv_MainTex+lift*clamp(9.35-eye.y,0,14),ux,uy).rgb;
            col=lerp(col,lid*half3(1,.94,.9)*(.62+.29*smoothstep(.18,1.48,abs(eye.y-upper))),cover);
            float2 gaze=float2(.41*sin(_ArenaTime*2.22+_Fighter),.33*sin(_ArenaTime*2.7+2.4*_Fighter));
            float iris=mask*aperture*(1-smoothstep(1.2,3.3,length(eye-gaze)));
            float glint=mask*aperture*(1-smoothstep(.25,1.12,length(eye-gaze-float2(1.45,1.96))));
            col*=1-.21*iris;

            float3 faceMM=(mm-float3((_Eyes.x+_Eyes.y)*.5,_Eyes.z,(_Eyes.w+_OtherEye)*.5))*(64/max(1,abs(_Eyes.y-_Eyes.x)));
            float h=p.y,w=abs(p.x),mx=abs(faceMM.x),my=faceMM.y;
            float face=smoothstep(-175,-92,my)*(1-smoothstep(97,149,mx))*smoothstep(-63,-16,faceMM.z)*(1-smoothstep(28,81,my));
            if(_Fighter==10)face=0;
            float torso=(_Fighter==7||_Fighter==11||_Fighter==17)?1:.08;
            float calves=(_Fighter==0||_Fighter==6||_Fighter==19)?.71:.09;
            float limb=smoothstep(.21,.39,w)*smoothstep(.48,.75,h)*(1-smoothstep(1.3,1.48,h));
            float body=lerp(calves,torso,smoothstep(.57,.81,h))*smoothstep(.21,.4,h)*(1-smoothstep(1.27,1.48,h));
            float metal=smoothstep(.036,.94,orm.b);
            float rough=clamp(.027+.915*orm.g,.235,.91);
            float3 dye=LinearToGammaSpace(col);
            float2 warm=(dye.rg-dye.gb)/max(.105,dye.r);
            float hue=smoothstep(.018,.138,warm.x)*(1-smoothstep(.45,.73,warm.x))*smoothstep(-.054,.084,warm.y)*(1-smoothstep(.274,.423,warm.y));
            float skin=max(face,max(body,.65*limb))*hue*(1-smoothstep(.015,.34,metal))*smoothstep(.084,.31,dye.r)*(1-mask*aperture);
            float2 uv=p.xy+p.z*float2(.38,.58);
            float pixel=length(fwidth(p));
            float detail=1-smoothstep(.001,.006,pixel);
            float3 weave=tex2D(_WeaveMap,atlasUV((float2(0,1)+.018+.964*frac(uv*13.89))/3)).rgb-.502;
            float3 brushed=tex2D(_WeaveMap,atlasUV((.018+.964*frac(uv*5.18))/3)).rgb-.502;
            float3 pores=tex2D(_ReliefMap,atlasUV(float2(.5,0)+frac(uv*11.49)*float2(.5,1))).rgb-.502;
            if(_Fighter==3){
                float beard=smoothstep(.114,.141,p.z)*smoothstep(1.465,1.49,h)*(1-smoothstep(1.532,1.544,h))*(1-smoothstep(.032,.061,w));
                col=lerp(col,max(col,half3(.084,.041,.022)*(.86+weave.r)),beard);
                skin*=1-.78*beard;
            }
            if(_Fighter==1){
                float border=1.524+.17*w+.011*smoothstep(.014,.028,w);
                float lacquer=(1-smoothstep(border-.001,border+.001,h))*smoothstep(.047,.079,p.z)*smoothstep(.012,.033,w)*smoothstep(1.486,1.508,h);
                float trim=1-smoothstep(.0004,.0015,abs(h-border+.0028));
                float3 plate=lerp(float3(.041,.0036,.0037),float3(.135,.012,.01),smoothstep(.037,.111,p.z));
                col=lerp(col,plate*(.71+.44*dye.r)+float3(.23,.093,.015)*trim,lacquer);
                skin*=1-lacquer;metal=lerp(metal,.22,lacquer);rough=lerp(rough,.337,lacquer);
            }
            float cloth=(1-metal)*(1-skin)*(1-mask)*(1-.93*face)*smoothstep(.49,.78,rough);
            float3 micro=(weave*.36*cloth+brushed*.44*metal+pores*.45*skin*_Complexion.z)*detail;
            float flesh=skin*face*(1-smoothstep(57,88,mx))*smoothstep(-106,-78,my);
            float2 skinUV=clamp(float2(.5,.3789)+faceMM.xy*float2(.0044556,-.004),.034,.966);
            float lod=clamp(log2(max(.99,pixel*146000/max(1,abs(_Eyes.y-_Eyes.x)))),0,4);
            float3 pigment=tex2Dlod(_SkinMap,float4(atlasUV((_Complexion.xy+skinUV)*float2(.25,.5)),0,lod)).rgb-.502;
            float3 fine=tex2Dlod(_ReliefMap,float4(atlasUV(skinUV*float2(.5,1)),0,lod)).rgb-.502;
            float keep=smoothstep(6,14,length(float2((mx-32)*.48,my)))*smoothstep(6,17,length(float2(mx*.53,my+71)));
            keep*=flesh*_Complexion.z*(1-smoothstep(2.35,4,lod));
            col*=1+clamp(pigment*1.89,-.24,.21)*flesh;
            normal.xy+=micro.xy+fine.xy*float2(.85,-.85)*keep;
            float wear=(1-_Integrity)*smoothstep(-.14,.08,brushed.g);
            float cheek=exp(-.00153*(mx-43)*(mx-43)-.0016*(my+28)*(my+28))*face;
            col*=clamp(1+.82*micro.z-.23*metal*wear,.73,1.27);
            col*=1+skin*float3(.077,-.079,-.053)*(.27+.47*cheek+.73*_Effort);
            float oil=skin*(.25+.40*_Effort+.26*face);
            rough=lerp(rough,.553-.188*oil-.28*micro.z-.18*fine.b*keep,.69*skin);
            float scars=sin(p.x*72+p.y*18+weave.r*3)+.57*sin(p.x*26-p.y*35)+.3*cos(p.z*123);
            float wound=smoothstep(1.38,1.74,scars+_Blood*.94)*saturate(_Blood*4)*smoothstep(.15,.72,p.y)*(1-mask);
            col=lerp(col,half3(.112,.003,.001),wound*.88);
            o.Albedo=col;
            o.Normal=normalize(half3(normal.x,-normal.y,max(normal.z,.2)));
            o.Metallic=metal;
            float3 nx=ddx(o.Normal),ny=ddy(o.Normal);
            float variance=clamp(.51*(1-length(normal))+.116*(dot(nx,nx)+dot(ny,ny)),0,.088);
            rough=clamp(rough+.165*metal*wear-.16*micro.z,.218,.93);
            o.Smoothness=1-sqrt(sqrt(rough*rough*rough*rough+variance));
            o.Occlusion=lerp(.56,1,orm.r);
            float3 view=normalize(IN.viewDir);
            float edge=pow(1-saturate(dot(view,o.Normal)),3);
            half3 reflected=tex2D(_ArenaMap,saturate(.5+reflect(-view,o.Normal).xy*.44)).rgb;
            o.Emission=col*(.022+.36*_Impact+skin*half3(.105,.047,.032)+mask*aperture*.23)
                +reflected*metal*(.12+edge*.29)+edge*float3(.009,.007,.006)+glint*.46;
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
