Shader "Gladiators/Armaments" {
    Properties {
        _MainTex ("Grain", 2D) = "white" {}
        _Color ("Finish", Color) = (1,1,1,1)
        _Metallic ("Metal", Range(0,1)) = .6
        _Glossiness ("Polish", Range(0,1)) = .5
        _Surface ("Material", Float) = 0
        _Blood ("Staining", Float) = 0
    }
    SubShader {
        Tags {"RenderType"="Opaque"}
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 4.0
        sampler2D _MainTex,_WeaveMap,_ArenaMap,_Dermis,_Forging,_Hide;
        half4 _Color;
        float _Venue;
        half _Metallic,_Glossiness,_Surface,_Blood;
        struct Input {float2 uv_MainTex;float3 local;float3 viewDir;};
        void vert(inout appdata_full v,out Input o){
            UNITY_INITIALIZE_OUTPUT(Input,o);o.local=v.vertex.xyz;
        }
        float noiseAt(float2 p){
            float3 v=frac(p.xyx*float3(.1031,.103,.0973));
            v+=dot(v,v.yzx+33.33);
            return frac((v.x+v.y)*v.z);
        }
        float mottling(float2 p){
            float2 a=floor(p),t=frac(p);t=t*t*(3-2*t);
            return lerp(lerp(noiseAt(a),noiseAt(a+float2(1,0)),t.x),
                        lerp(noiseAt(a+float2(0,1)),noiseAt(a+1),t.x),t.y);
        }
        void surf(Input i,inout SurfaceOutputStandard o){
            float3 p=i.local;
            float2 q=p.xy+p.z*float2(.73,.33);
            float2 cell=(.018+.964*frac(q*6.9))/3;
            float3 tooling=tex2D(_WeaveMap,float2(cell.x,1-cell.y)).rgb-.5;
            float grain=tex2D(_MainTex,i.uv_MainTex).r-.84;
            float stain=mottling(q*17)*.53+mottling(q*54)*.31+mottling(q*132)*.16;
            float2 slope=tooling.xy*.33;
            float3 dye=_Color.rgb;
            float polished=_Glossiness;
            float width=max(.00001,length(fwidth(p)));
            float fine=1-smoothstep(.001,.006,width);
            if(_Surface==1||_Surface==2){
                float x=p.x+p.z*.45;
                float fibre=x*417+sin(p.y*17+x*24)*2.8+stain*7;
                float rings=sin(fibre)*.095+sin(fibre*2.76)*.081*fine;
                dye*=.89+rings+.74*(stain-.5);
                slope.x+=rings*.42;
                if(_Surface==2){
                    // Vertical plank seams, rubbed pigment and a braided ring beneath the rim.
                    float seam=abs(frac((p.x+.042)*11.9)-.5)/11.9;
                    float groove=1-smoothstep(.0005,.0015+width*.56,seam);
                    float r=length(p.xy),a=atan2(p.y,p.x);
                    float cord=abs(abs(r-.308)-.009*sin(32*a));
                    float edging=min(abs(r-.287),abs(r-.329));
                    float inlay=1-smoothstep(.0011,.0027+width*.38,min(cord,edging));
                    dye=lerp(dye,float3(.42,.252,.074),inlay*.81);
                    float chip=smoothstep(.661,.807,stain+grain*.57+.12*groove+.08*smoothstep(.34,.39,r));
                    dye=lerp(dye,float3(.225,.114,.049)*(1+rings),chip);
                    dye*=1-.69*groove;
                    slope.x+=.21*groove*sign(frac((p.x+.042)*11.9)-.5);
                    polished+=inlay*.21-.16*chip;
                }
            }
            if(_Surface==3){
                float hammer=mottling(q*87);
                float scratch=smoothstep(.79,.95,mottling(float2(q.x*530+q.y*129,q.y*19)))*fine;
                dye*=.85+.71*(stain-.5)+tooling.z*.66+.42*scratch;
                dye=lerp(dye,float3(.064,.029,.013),smoothstep(.59,.86,stain)*.58);
                slope+=float2(hammer-.5,grain)*.14;
                // Secondary draw filing and the occasional transverse nick.
                float2 file=p.xy+p.z*float2(.37,.81);
                float lines=sin(file.x*3960+file.y*81+hammer*4);
                float nick=smoothstep(.76,.94,mottling(float2(file.x*38,file.y*660-file.x*225)));
                float cut=(nick-.035)*fine;
                float honed=(1-smoothstep(.00048,.00185,width))*lines;
                dye*=1+.36*cut+.075*honed;
                slope+=float2(.058*honed,.2*cut);
                polished+=.14*cut+.035*honed;
                polished+=.16*scratch-.35*(stain-.41);
            }
            if(_Surface==3||_Surface==6){
                float3 steel=tex2D(_Forging,q/.207).rgb-.502;
                dye*=1+.81*steel.b;
                slope+=steel.xy*.72;
                polished+=steel.z*.33;
                if(_Surface==6)polished=.83+.13*steel.b;
            }
            if(_Surface==4){
                float3 skin=tex2D(_Dermis,q/.058).rgb-.502;
                // Occlusion along the finger webs falls off at the wrist.
                // Match the .0205 m spacing and .031 m first knuckle.
                float row=(p.y-.031)/.0205;
                float fingers=smoothstep(-.029,.004,-p.z)*(1-smoothstep(.031,.045,abs(p.y)));
                // Finger creases must resolve at the projected pixel scale. The mean
                // positive cos^3 and negative cos^6 coverage preserves skin tone as
                // individual knuckles become subpixel, instead of flashing dark bars.
                float phase=6.28318*row;
                float resolve=1-smoothstep(1.0,3.141593,fwidth(phase));
                float joint=lerp(.2122066,pow(saturate(cos(phase)),3),resolve)*fingers;
                float web=lerp(.15625,pow(saturate(-cos(phase)),6),resolve)*fingers;
                float furrow=abs(abs(p.x)-.021+sin(phase)*.0016*resolve);
                float fold=(1-smoothstep(.0003,.0013+width,furrow))*fine*fingers*resolve;
                float blotch=mottling(q*134)-.5;
                dye*=float3(.78,.75,.74)*(1+.83*skin.z+.24*(stain-.5)+.14*blotch);
                dye*=1+joint*float3(.094,-.037,-.034)-.32*web-.19*fold;
                slope=skin.xy*.74+float2(.12*fold,.09*web*sin(phase)*resolve);
                polished=.31+joint*.055-.13*web-.07*fold;
            }
            if(_Surface==5){
                float3 hide=tex2D(_Hide,q/.132).rgb-.502;
                dye*=1+hide.z+.52*(stain-.5);
                float2 panel=float2(p.z+.28*p.x,p.y-.23*p.x);
                // Hide and woven glove detail have different spatial frequencies.
                // Retire each band at its own projected pixel scale.
                float2 panelPixel=abs(ddx(panel))+abs(ddy(panel));
                float toothSpan=dot(panelPixel,float2(2560,2250));
                float toothKeep=1-smoothstep(1.2,3.141593,toothSpan);
                float tooth=sin(panel.x*2560)*sin(panel.y*2250)*toothKeep;
                float twillSpan=dot(panelPixel,float2(1200,1550))+min(2,toothSpan)*toothKeep;
                float twillKeep=1-smoothstep(1.2,3.141593,twillSpan);
                float twill=sin(dot(panel,float2(1200,1550))+tooth)*twillKeep;
                float woven=.075*tooth+.062*twill;
                dye*=1+woven;
                slope+=hide.xy+float2(woven,-woven*.58);
                polished+=hide.z*.28;
            }
            if(_Surface==7){
                float rub=mottling(q*186);
                float wear=smoothstep(.56,.87,rub+.43*(stain-.5));
                dye*=float3(.78,.88,.98)*(.84+.23*rub+.49*(stain-.5));
                dye+=float3(.065,.073,.084)*wear;
                polished=.34+.25*wear+.09*grain;
                slope+=float2(rub-.5,grain)*.18;
            }
            if(_Surface==8){
                // Fingernails are smooth keratin. Retain the authored nail-bed
                // tint without stamping leather tooling or metal glints on it.
                polished=.53;
                slope=float2(0,0);
            }
            float blood=smoothstep(.87,1.08,stain+_Blood*.68+grain*.88)*saturate(_Blood*6);
            o.Albedo=lerp(dye*(1+grain*(_Surface==8?.18:.89)),half3(.116,.002,.001),blood);
            o.Normal=normalize(half3(slope*fine,1));
            // Skin is a dielectric, including its highlights. Do not give hands the
            // emissive sky/metal streaks used by adjoining armour and weapon grips.
            o.Metallic=_Surface==4?0:_Metallic*(1-.94*blood);
            // Tanned hide and cloth gloves are dielectric, not polished metal.
            if(_Surface==5)o.Metallic=0;
            if(_Surface==8)o.Metallic=0;
            o.Smoothness=clamp(polished+grain*(_Surface==8?.10:.39),.12,.81);
            half3 view=normalize(i.viewDir),reflected=reflect(-view,o.Normal);
            half3 env=tex2D(_ArenaMap,.5+reflected.xy*.456).rgb;
            o.Emission=o.Metallic*(env*.34+dye*.063);
            float rim=pow(1-saturate(dot(view,o.Normal)),3);
            float glint=reflected.x-.38*reflected.y-.19;
            float strip=exp2(-glint*glint/(.006+.042*(1-o.Smoothness)));
            o.Emission+=o.Metallic*(.054+.43*strip+.17*rim)*half3(.72,.86,1)*(.3+sqrt(max(.001,dye)));
            // Bands of reflected sky along honed edges and bosses. The
            // broad warm reflection is from the ground and fire below.
            half3 sky=(_Venue==1||_Venue==2)?half3(.30,.60,1):half3(1,.67,.29);
            float horizon=reflected.y-.41*reflected.x+.35;
            float ribbon=exp2(-horizon*horizon/(.018+.071*(1-o.Smoothness)));
            o.Emission+=sky*ribbon*o.Metallic*(.073+.38*o.Smoothness)*(.52+.76*stain);
            if(_Surface==4)o.Emission+=o.Albedo*half3(.043,.019,.014);
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Standard"
}
