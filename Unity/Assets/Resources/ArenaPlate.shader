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
            #pragma editor_sync_compilation
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 _Tint;
            float4 _StageSize,_MainTex_TexelSize;
            float _DetailUHD;
            // Bound the interpolation to nearby source colours. Single-pixel
            // edges benefit most when the plate is magnified at UHD.
            half3 resolvePlate(float2 uv,half3 baseSample,float surface,float2 dx,float2 dy){
                float2 d=abs(_MainTex_TexelSize.xy);
                float footprint=max(length(dx/d),length(dy/d));
                float weight=_DetailUHD*(1-smoothstep(.72,1.16,footprint));
                // Minified stages need no reconstruction. Use the same
                // unfolded gradients for each tap at the mirrored wings.
                half3 resolved=baseSample;
                [branch] if(weight>=.001){
                    half3 a=tex2Dgrad(_MainTex,uv-float2(d.x,0),dx,dy).rgb;
                    half3 b=tex2Dgrad(_MainTex,uv+float2(d.x,0),dx,dy).rgb;
                    half3 c=tex2Dgrad(_MainTex,uv-float2(0,d.y),dx,dy).rgb;
                    half3 e=tex2Dgrad(_MainTex,uv+float2(0,d.y),dx,dy).rgb;
                    half3 low=min(min(a,b),min(c,e)),high=max(max(a,b),max(c,e));
                    half3 delta=baseSample-(a+b+c+e)*.25;
                    float3 edge=clamp(delta,-.06,.06)*(.15+.29*surface);
                    // A broad key grazes the original relief in the stone and
                    // carvings. Suppress it on silhouettes and distant surfaces.
                    half3 luma=half3(.213,.715,.072);
                    float slope=dot(.54*(a-b)+.84*(c-e),luma);
                    float relief=(1-smoothstep(.12,.35,dot(high-low,luma)))*surface;
                    float recess=saturate(-12*dot(delta,luma));
                    float gild=smoothstep(.026,.196,baseSample.r-baseSample.b);
                    half3 key=lerp(half3(.74,.89,1),half3(1.18,.98,.62),gild);
                    edge+=baseSample*(key*clamp(slope,-.10,.10)*.71-.138*recess)*relief;
                    resolved=max(0,baseSample+weight*clamp(edge,min(0,low-baseSample-.008),max(0,high-baseSample+.008)));
                }
                return resolved;
            }
            float _Contact, _Sprite, _Venue, _ArenaTime;
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Out vert(appdata_base v) {
                Out o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                return o;
            }
            float dustHash(float2 p){
                float3 x=frac(float3(p.xyx)*float3(.1031,.11369,.13787));
                x+=dot(x,x.yzx+19.19);
                return frac((x.x+x.y)*x.z);
            }
            float rolling(float2 p){
                float2 id=floor(p),q=frac(p);
                q=q*q*(3-2*q);
                return lerp(lerp(dustHash(id),dustHash(id+float2(1,0)),q.x),
                            lerp(dustHash(id+float2(0,1)),dustHash(id+1),q.x),q.y);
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
                float2 plateUV=uv;
                // Measure the footprint before the mirrored fold. Implicit derivatives
                // can cancel across a seam, choosing a sharper mip and creating shimmer.
                float2 rawDx=ddx(uv),rawDy=ddy(uv);
                float2 mirrorSlope=1-2*step(.5,frac(uv*.5));
                float fade=1-smoothstep(.50,.76,abs(uv.x-.5));
                uv.x=1-abs(frac(uv.x*.5)*2-1);
                float extra=max(0,max(uv.y-1,-uv.y));
                uv.y=1-abs(frac(uv.y*.5)*2-1);
                float wet=(_Venue==1||_Venue==2||_Venue==6||_Venue==7||_Venue==11||_Venue==15)?1:0;
                float water=wet*(1-smoothstep(.12,.30,uv.y));
                float time=_ArenaTime;
                // Suppress ripples whose projected frequency is above the pixel scale.
                float2 footprint=abs(rawDx)+abs(rawDy);
                float wakePhaseSpan=dot(footprint,float2(134,384));
                float wakeFilter=1-smoothstep(1.2,3.141593,wakePhaseSpan);
                float wake=sin(uv.x*134+time*4.3)*cos(uv.y*384+time*3.1)*wakeFilter;
                // Fade displacement into the texture edge instead of pinning to its last row.
                float edge=smoothstep(0,.016,uv.y)*(1-smoothstep(.984,1,uv.y));
                uv.y=saturate(uv.y+water*wake*.0018*edge);
                float wall=smoothstep(.26,.38,uv.y);
                float middle=1-smoothstep(.16,.40,abs(uv.x-.5));
                // Preserve the original background softening while supplying the uncollapsed
                // texture footprint at folds. Mirror the gradient signs for anisotropic filtering.
                float lodScale=exp2(wall*lerp(.26+.89*middle,.07+.69*middle,_DetailUHD));
                half3 c=tex2Dgrad(_MainTex,uv,rawDx*mirrorSlope*lodScale,rawDy*mirrorSlope*lodScale).rgb;
                // Resolve the local grain of the floor and the outer scenery,
                // while letting atmospheric haze carry the distant centre.
                c=resolvePlate(uv,c,1-.67*wall*middle,rawDx*mirrorSlope,rawDy*mirrorSlope);
                half3 broad=tex2Dgrad(_MainTex,uv,rawDx*mirrorSlope*5.278,rawDy*mirrorSlope*5.278).rgb;
                c=max(0,c+clamp(c-broad,-.046,.046)*(.41-.34*wall*middle));
                // Derive worn edges from the original floor values so the
                // grooves remain attached to each venue's paving or terrain.
                float facet=dot(c-broad,half3(.213,.715,.072));
                // Scale the relief of the nearer carvings and eaves at
                // playback resolutions too. The skyline remains hazy.
                float trim=wall*(1-middle*.71)*(1-smoothstep(.63,.85,uv.y))*_DetailUHD;
                c*=1+trim*clamp(facet*1.64,-.116,.083);
                float fleck=clamp(facet,-.075,.075)*(1-wall)*_DetailUHD;
                c*=1+fleck*lerp(.38,.19,wet);
                c+=water*max(0,fleck)*float3(.09,.14,.21);
                c+=wall*middle*float3(.003,.004,.006);
                float lum=dot(c,half3(.213,.715,.072));
                c=lerp(c,half3(.088,.098,.125),.13*middle*wall*(1-smoothstep(.53,.8,uv.y)));
                float fire=sin(time*6.1+uv.x*13)+.53*sin(time*13.2-uv.x*17);
                c+=water*max(wake,0)*.038;
                if(abs(_Venue-2)<.1){
                    float ripple=sin(23*uv.x+5*uv.y+time*.74+sin(17*uv.x-time*.53));
                    c+=float3(.17,1,.64)*max(0,c.g-c.r)*(.25+.45*ripple)*smoothstep(.68,.93,uv.y);
                }
                if(_Venue<2.5)c+=max(0,c.r-c.b*1.6)*smoothstep(.2,.42,abs(uv.x-.5))*fire*float3(.129,.061,.018);
                if(_Venue==11)c*=1+.44*pow(max(0,cos(time*.79)),180);
                if(_Venue==7||_Venue==10||_Venue==15)c+=max(0,c.r-c.b*1.8)*fire*float3(.071,.024,.005);
                if(_Venue==8||_Venue==12||_Venue==14){
                    float mist=.5+.27*sin(uv.y*41+time*.41+uv.x*8)+.19*cos(uv.y*63-time*.69+uv.x*14);
                    float alt=1-smoothstep(.018,.25,abs(uv.y-.4-.025*sin(uv.x*13+time)));
                    c=lerp(c,_Venue==8?float3(.91,.59,.31):float3(.59,.67,.74),mist*alt*(_Venue==8?.21:.13));
                }
                if(_Venue==16){
                    float fall=smoothstep(.78,.84,uv.x)*(1-smoothstep(.89,.95,uv.x))*smoothstep(.31,.4,uv.y)*(1-smoothstep(.9,.97,uv.y));
                    c+=.067*fall*saturate(c.b*1.55)*sin(uv.y*111+time*11+sin(uv.x*175));
                }
                if(_Venue==17)c+=float3(.14,.077,.024)*(.62+.38*sin(time*2))*max(0,c.r-c.b)*2;
                if(_Venue==3)c+=float3(.045,.031,.014)*smoothstep(.29,.6,uv.y)*saturate(1-abs(uv.x-.52-.4*uv.y)*9);
                // Separate wind speeds for backlit mist and near-ground haze.
                // The skyline and the footing never travel with the camera.
                float height=1-smoothstep(.012,.205,abs(uv.y-.361));
                half3 vapour=lerp(half3(.47,.54,.67),half3(.83,.62,.41),saturate(.41+(c.r-c.b)*2.3-.27*wet));
                // At UHD most fragments belong to the sky and architecture.
                // Exclude empty masks before evaluating procedural noise.
                [branch] if(height>0){
                    float2 seed=uv*float2(7.6,13.1)+_Venue;
                    float slow=rolling(seed+float2(time*.059,.016*time));
                    float fast=rolling(2.68*seed+float2(time*.175,slow));
                    float banks=smoothstep(.24,.79,slow*.71+fast*.29);
                    c=lerp(c,vapour,height*banks*(.027+.044*middle)*(.71+.29*_DetailUHD));
                }
                float2 ground=world*float2(117,243);
                float grainWeight=1-smoothstep(.39,1.5,max(fwidth(ground.x),fwidth(ground.y)));
                [branch] if(wall<1){
                    float micro=rolling(ground)-.5;
                    float scatter=(.14*micro*grainWeight+.045*(rolling(ground*.29)-.5))*_DetailUHD;
                    c*=1+scatter*(1-wall);
                }
                [branch] if(water>0){
                    float drops=rolling(world*float2(13,44)+float2(0,time*.47));
                    c+=water*(.023*smoothstep(.68,.91,drops))*vapour;
                }
                // The vignette belongs to the fixed stage projection, not to
                // the mirrored texture tiles. Re-evaluating it on every fold
                // made the wings brighten again after crossing an image edge.
                radius=dot((plateUV-.5)*2,(plateUV-.5)*2);
                // Subtractive animated colour can reach a negative channel
                // in very dark painted areas; avoid invalid light values.
                c=max(c,half3(0,0,0));
                return half4(c*_Tint.rgb*(1-.156*saturate(radius))*exp2(-extra*6)*(.4+.6*fade),1);
            }
            ENDCG
        }
    }
}
