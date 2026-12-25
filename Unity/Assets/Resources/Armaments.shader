Shader "Gladiators/Armaments" {
    Properties {
 _Chasing("Detail maps",2DArray)=""{}

        _MainTex ("Grain", 2D) = "white" {}
        _Color ("Finish", Color) = (1,1,1,1)
        _Metallic ("Metal", Range(0,1)) = .6
        _Glossiness ("Polish", Range(0,1)) = .5
        _Fighter ("Fighter", Float) = 0
        _Aspis ("Bronze finish",Float)=0
        _Surface ("Material", Float) = 0
        _Workshop ("Finish / grain offset / aging / modern", Vector) = (0,0,0,0)
        [PerRendererData] _Craft ("Prop / treatment / shield radius / publication", Vector) = (0,0,0,0)
        _Blood ("Staining", Float) = 0
        [PerRendererData] _GripShade ("Contact",Vector)=(0,0,0,0)
    }
    SubShader {
        Tags {"RenderType"="Opaque"}
        CGPROGRAM
        #pragma editor_sync_compilation
 UNITY_DECLARE_TEX2DARRAY(_Chasing);
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 4.0
        sampler2D _MainTex,_WeaveMap,_ArenaMap,_Dermis,_Forging,_Hide;
        half4 _Color;
        float4 _GripShade,_Workshop,_Craft;
        float _Venue,_Fighter,_Aspis,_DetailUHD;
        half _Metallic,_Glossiness,_Surface,_Blood;
        struct Input {float2 uv_MainTex;float3 local;float3 viewDir;float3 worldRefl;float3 profile;INTERNAL_DATA };
        void vert(inout appdata_full v,out Input o){
            UNITY_INITIALIZE_OUTPUT(Input,o);o.local=v.vertex.xyz;
            o.profile=v.color.rgb;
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
        // Filter by the projected width of the cut. The integrated taper
        // stops a narrow line from becoming a flat stripe in a wide shot.
        float scribed(float distanceToCut,float halfWidth,float pixel){
            float aa=max(.00001,pixel*.57);
            return (1-smoothstep(max(0,halfWidth-aa),halfWidth+aa,abs(distanceToCut)))*
                   saturate(1.65*halfWidth/aa);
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
                if(_Surface==1&&_Fighter==0){
                    float wood=sin(4.1*fibre+sin(10*p.y)*3+6*stain);
                    float fibreLine=1-smoothstep(.04,.35,abs(wood));
                    dye*=float3(.72,.59,.49)*(.94+.26*(stain-.46)-.17*fine*fibreLine);
                    slope.x+=.066*fine*wood;
                }
                if(_Surface==2){
                    // Vertical plank seams, rubbed pigment and a braided ring beneath the rim.
                    float seam=abs(frac((p.x+.042)*11.9)-.5)/11.9;
                    float groove=1-smoothstep(.0005,.0015+width*.56,seam);
                    float r=length(p.xy),a=atan2(p.y,p.x);
                    if(_Craft.x==2 && p.z<0){
                        // Paint stays in the board's local plane. Each set of
                        // loops meets its own fasteners as the shield turns.
                        float count=_Craft.w==9?3:_Craft.w==22?8:4;
                        float repeatAngle=frac(a*count/6.2831853)*6.2831853-3.14159265;
                        float field=smoothstep(.111,.126,r)*(1-smoothstep(.216,.231,r));
                        float stripe;
                        if(_Craft.w==9){
                            dye*=float3(.61,.88,.63);
                            dye+=float3(.014,.048,.026);
                            float root=repeatAngle+13.4*(r-.166);
                            stripe=abs(r-.171-.038*sin(root))-.012;
                        }else if(_Craft.w==22){
                            dye=lerp(dye,float3(.238,.019,.025),.54);
                            stripe=abs(abs(r-.168)-.041*(.5+.5*cos(repeatAngle)))-.004;
                        }else{
                            float twist=(r-.118)*10.2;
                            stripe=abs(r-.163-.032*cos(repeatAngle+twist))-.008;
                        }
                        float recess=scribed(stripe,.0042,width)*field;
                        float gold=scribed(stripe,.0018,width)*field;
                        float basePaint=1-smoothstep(-.001,.001+width,stripe);
                        dye*=1-.54*recess;
                        dye=lerp(dye,float3(.38,.207,.058),.5*field*basePaint);
                        dye=lerp(dye,float3(.65,.445,.151),gold*.91);
                        slope+=.087*recess*p.xy/max(.001,r)*sign(stripe);
                        polished+=.11*gold;
                    }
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
                float heads=smoothstep(-.023,-.004,p.z)*(1-smoothstep(.008,.023,p.z));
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
                float knuckle=heads*smoothstep(.014,.031,abs(p.x));
                dye*=1+knuckle*(joint*float3(.052,-.09,-.105)-.20*web);
                polished=.31+joint*.055-.13*web-.07*fold;
                if(_Fighter==0){
                    float wrinkle=sin(1587*p.z+2.8*sin(180*p.x+26*row)+1.72*skin.x);
                    float ridge=smoothstep(.33,.94,wrinkle)*heads*joint*fine;
                    float tendons=sin(298*p.y+35*p.z)*smoothstep(.017,.038,p.z);
                    dye*=float3(.87,.89,.92)*(1-.24*ridge-.12*web+.073*tendons+.17*skin.g);
                    slope+=float2(.079*ridge+.05*tendons,.087*ridge);
                    polished+=.05*joint-.077*ridge;
                }
            }
            if(_Surface==9){
                // Stretched hide. Vary the surface with the curvature and a
                // broad, uneven oil stain rather than painting an emblem.
                float2 hideUV=q*float2(3.14,4.3)+.019*stain;
                float3 hide=tex2D(_Hide,hideUV).rgb-.502;
                float broad=mottling(q*9.4+_Color.gb*31);
                float scratches=mottling(float2(q.x*38+q.y*13,q.y*282+q.x*85));
                float wax=smoothstep(.32,.76,broad+.31*(stain-.46));
                dye*=clamp(.98+.55*hide.b+.71*(stain-.5)+.29*(broad-.5),.62,1.44);
                dye*=lerp(float3(1.1,1.05,.98),float3(.88,.86,.86),wax);
                dye+=.036*smoothstep(.66,.89,scratches)*fine;
                slope+=hide.xy*.68+float2(broad-.5,scratches-.5)*.095;
                polished=.205+.135*wax+.072*hide.b;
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
                dye+=float3(.015,.017,.019)*wear;
                polished=.27+.13*wear+.09*grain;
                slope+=float2(rub-.5,grain)*.18;
            }
            // Long honing marks and interrupted cross scratches in weapon space.
            float brushed=sin(dot(q,float2(137,1820))+3.6*stain);
            float scratch=smoothstep(.925,.998,sin(dot(q,float2(503,711))+5*stain));
            float abrasion=scratch*smoothstep(.53,.72,mottling(q*42));
            float exposedMetal=_Metallic*fine;
            dye+=float3(.095,.091,.082)*abrasion*exposedMetal;
            slope.y+=exposedMetal*(.043*brushed-.12*abrasion);
            polished+=exposedMetal*(.047*brushed-.18*abrasion);
            // Retain broad directional material response once individual
            // scratches become subpixel. Each object uses its own local axis.
            float band=1-smoothstep(.002,.011,width);
            float id=_Fighter;
            float2 fibreAxis=float2(p.z+.33*p.x,p.y);
            float oil=mottling(fibreAxis*float2(245,11)+id*2.3);
            float gripWear=1-smoothstep(.038,.19,abs(p.y));
            if(_Surface==3){
                float ripple=sin(p.y*78+sin(p.y*193)*.49+id);
                float tempered=(id==1||id==18)?1:0;
                float temperLine=1-smoothstep(.0007,.0023+width,abs(p.z-.009-.0028*ripple));
                float polishBand=tempered*temperLine*smoothstep(.088,.155,p.y);
                float oxide=(id==0||id==6||id==9||id==12)?.34:.16;
                float pit=smoothstep(.54,.76,stain-.07*grain)*oxide;
                dye*=1+band*(.32*(oil-.5)+.24*polishBand)-pit;
                dye+=float3(.006,.022,.021)*pit;
                polished+=band*(.17*polishBand+.18*(oil-.5))-.35*pit;
                slope.x+=.092*band*(oil-.5);
            }
            if(_Surface==1||_Surface==5||_Surface==7){
                float wax=gripWear*(.49+.46*oil);
                dye*=1+band*(.22*(oil-.5)-.20*wax);
                polished+=.135*wax;
                if(_Surface==7){
                    float ribs=sin(955*p.y+sin(370*p.z))*.5+.5;
                    dye*=1+.09*band*(ribs-.5);
                    slope.y+=.08*band*(ribs-.5);
                }
            }
            // Broad wear follows the tool. The grain runs along the
            // shaft and the hammer marks turn around the shield dome.
            if(_Surface==1||_Surface==3||_Surface==5||_Aspis==2){
                float layer=_Surface==1?1:(_Surface==5?2:0);
                float2 flow=_Surface==1?float2(p.y*.84,(p.x+.75*p.z)*2.6):
                    _Surface==5?q*2.6:mul(float2x2(.77,.29,-.29,.77),q)+.035*stain;
                float4 relief=UNITY_SAMPLE_TEX2DARRAY(_Chasing,float3(flow,layer))-.5;
                slope+=relief.rg*(_Surface==1?.54:.97);
                dye*=clamp(1+relief.b*(_Surface==1?1.54:.79),.65,1.27);
                polished-=.43*relief.a;
            }
            if(_Aspis>0){
                float radius=length(p.xy);
                float2 radial=p.xy/max(.0001,radius);
                float2 uv=p.xy*2.34;
                float4 hammer=UNITY_SAMPLE_TEX2DARRAY(_Chasing,float3(uv+.13*radial,0))-.5;
                float oxide=smoothstep(.615,.856,stain+.14*hammer.b+.111*smoothstep(.25,.365,radius));
                float wheel=sin(1290*radius+hammer.r*6+1.62*stain)*fine;
                float pits=smoothstep(.64,.85,mottling(uv*68)+.18*hammer.b);
                if(_Aspis==2){
                    // Ragged edge of the lacquer exposes burnished bronze.
                    float chips=mottling(uv*178);
                    float loss=smoothstep(.716,.865,.8*stain+.19*hammer.b+.109*pits+.17*chips);
                    dye=lerp(float3(.16,.008,.006)*(.81+.27*chips),float3(.215,.094,.027),loss);
                    polished=.27+.21*loss+.04*wheel;
                }else{
                    float rim=smoothstep(.301,.382,radius);
                    // Use the same low-value alloy as the helmet. Keep broad
                    // impact marks subordinate to the tooling at the lip.
                    float3 sheet=lerp(float3(.154,.068,.023),float3(.29,.17,.062),rim);
                    if(_Aspis==1){
                        dye=sheet*(.79+.24*stain+.19*hammer.b);
                        slope*=.52;
                        oxide*=.59;
                    }
                    float planish=mottling(uv*28+hammer.rg*.28)-.5;
                    float graticule=sin(radius*3122+3.77*planish+hammer.b)*fine;
                    float fillet=1-smoothstep(.0008,.002+width,abs(abs(radius-.334)-.026));
                    dye*=.78+.052*wheel+.12*rim-.093*pits+.131*planish+.041*graticule+.19*fillet;
                    slope+=radial*(.033*graticule+.048*planish)+.041*hammer.gb;
                    dye=lerp(dye,float3(.019,.047,.036),oxide*.49);
                    polished=clamp(.43-.22*oxide+.13*rim+.044*wheel-.11*pits-.21*hammer.a,.22,.64);
                    slope+=radial*.054*wheel+hammer.rg*(_Aspis==1?.415:.79);
                    if(_Aspis==1){
                        float ringDist=abs(radius-.263);
                        float inset=1-smoothstep(.0007,.0015+width,abs(ringDist-.01));
                        float bead=1-smoothstep(.0015,.0026+width,abs(ringDist-.005));
                        float patina=smoothstep(.54,.83,stain+.21*oxide-.08*rim);
                        dye=lerp(dye,float3(.052,.052,.031),.42*patina);
                        dye*=1-.41*inset+.27*bead;
                        slope+=radial*sign(radius-.263)*(.22*bead-.24*inset);
                        polished+=.043+.05*bead-.025*patina;
                    }
                }
            }
            float blood=smoothstep(.87,1.08,stain+_Blood*.68+grain*.88)*saturate(_Blood*6);
            if(_Aspis==1)grain*=.47;
            // Broken grinding lines stay local to the blade and wash out
            // at fight distance. Preserve the broader forging marks there.
            float brush=mottling(float2(q.x*415,q.y*16)+stain*.64)-.5;
            if(_DetailUHD>.01){
                float touch=mottling(p.xy*float2(91,123)+p.z*64)-.5;
                float grooves=mottling(q*float2(234,626)+.52*stain)-.5;
                float leather=(_Surface==5||_Surface==9)?1:0;
                float steelWork=(_Surface==3||_Surface==7)?1:0;
                float polish=exp2(-abs(p.y)*17)*leather;
                float smudge=touch*.19+fine*grooves*.16;
                dye*=1+_DetailUHD*(smudge*(.78*leather+.28*steelWork+.31)+.048*polish);
                polished+=_DetailUHD*(.051*polish+smudge*.54);
                slope+=_DetailUHD*float2(grooves,touch)*fine*(.092*leather+.056*steelWork);
            }
            float worn=smoothstep(.12,.77,_Metallic);
            float hairline=(sin(q.x*2270+stain*11)+.65*sin(q.x*1370+q.y*31))*.043*fine*worn;
            slope.x+=hairline+.13*brush*worn;
            polished=clamp(polished+(.088*brush+.047*(stain-.5))*worn,.12,.82);
            dye*=1+worn*(hairline+.18*brush);
            if(_Surface==8){
                polished=.53;
                slope=float2(0,0);
            }
            // Expansion equipment uses the same mipmapped 2K detail library
            // as the original hoplite. Material space stays attached to the
            // part while a blade turns or a hand rolls behind the shield.
            float stock=_Workshop.x;
            float fade=fine,metalFactor=1;
            if(stock>0){
                float phase=_Workshop.y;
                float weather=_Workshop.z;
                float2 shift=float2(phase,frac(phase*7.73));
                float2 axisUV=float2(p.z+.71*p.x,p.y+.14*p.x);
                float broad=mottling(axisUV*float2(19,9)+shift);
                float mid=1-smoothstep(.005,.018,width);
                float wear=smoothstep(.57,.84,.56*broad+.44*stain+.14*weather);
                float patch=(broad-.5)*weather;
                fade=max(fine,.48*mid);
                if(stock<=5){
                    float4 detail=UNITY_SAMPLE_TEX2DARRAY(_Chasing,float3(axisUV*float2(5.8,2.4)+shift,0))-.5;
                    float across=i.profile.x;
                    float along=i.profile.y;
                    // Only ground strips carry a half-blue marker. Other
                    // geometry can share the steel material with the blade.
                    float blade=1-step(.02,abs(i.profile.z-.502));
                    float flute=blade*(1-smoothstep(.01,.09,abs(across-.5)));
                    float shoulder=blade*(1-smoothstep(.025,.092,along));
                    float bevel=(stock==1?1:0)*blade;
                    float etch=sin(18.85*across+7*along+1.9*detail.r)*blade*mid;
                    float grind=sin(axisUV.x*1440+axisUV.y*68+detail.b*7)*fine;
                    float patina=weather*smoothstep(.46,.84,.54*stain+.3*broad+.28*detail.b+.16*flute+.17*shoulder);
                    float3 oxide=stock==3?float3(.034,.088,.064):float3(.062,.044,.028);
                    dye*=clamp(1+.24*patch+.31*detail.b+.036*grind-.19*flute+.049*etch,.61,1.26);
                    dye=lerp(dye,oxide,patina*(1-bevel)*.57);
                    dye=lerp(dye,_Color.rgb*(.94+.14*detail.b),bevel*.72);
                    slope+=detail.rg*.46+float2(.041*grind+.067*etch,.10*patch);
                    polished+=.075*bevel-.124*flute-.085*shoulder-.21*patina-.18*detail.a;
                    metalFactor=1-.59*patina;
                    if(stock==4){
                        // Anodized hardware shows small patches of bright
                        // metal through the matte finish where it is worn.
                        float rub=wear*smoothstep(-.08,.20,detail.b)*mid;
                        dye+=float3(.12,.11,.1)*rub;
                        polished+=.16*rub;
                    }
                }else if(stock==6){
                    float chip=mottling(axisUV*float2(97,163)+shift);
                    dye*=float3(.79,.91,1)*(.91+.26*chip);
                    slope+=float2(chip-.5,patch)*.18;
                    polished=clamp(.82-.32*wear+.04*chip,.42,.8);
                }else if(stock==7){
                    dye=lerp(float3(.008,.035,.039),float3(.025,.112,.124),broad);
                    slope*=.04;
                    polished=.81;
                }else if(stock==8){
                    float4 stipple=UNITY_SAMPLE_TEX2DARRAY(_Chasing,float3(axisUV*8+shift,2))-.5;
                    float crossGrain=sin(dot(axisUV,float2(1204,706)))*sin(dot(axisUV,float2(750,-1191)))*fine;
                    dye*=1+.43*stipple.b+.34*patch+.12*crossGrain;
                    slope+=.57*stipple.rg+float2(.09,-.07)*crossGrain;
                    polished=.245+.13*wear-.09*stipple.a+.038*crossGrain;
                }else if(stock==9){
                    // Long, slightly wandering fibres on the haft, darkened
                    // where the wrapping and ferrules meet the wood.
                    float2 woodUV=float2(axisUV.y*.78,axisUV.x*4+.044*broad)+shift;
                    float4 wood=UNITY_SAMPLE_TEX2DARRAY(_Chasing,float3(woodUV,1))-.5;
                    float ring=sin(woodUV.y*194+wood.b*7+3.1*stain)*mid;
                    dye*=float3(1.04,.99,.93)*clamp(1+.68*wood.b+.30*patch+.083*ring,.68,1.27);
                    polished+=.07*ring+.11*wear-.17*wood.a;
                    slope+=.46*wood.rg+float2(.044*ring,0);
                }else{
                    float2 hideUV=q*2.15+shift;
                    float4 fleck=UNITY_SAMPLE_TEX2DARRAY(_Chasing,float3(hideUV,2))-.5;
                    float finishLoss=smoothstep(.52,.79,.32*stain+.63*broad+.36*fleck.b);
                    dye*=clamp(1+.42*fleck.b+.32*patch,.72,1.27);
                    slope+=fleck.rg*.59;
                    polished+=.07*patch+.12*wear-.17*fleck.a;
                    if(stock==11){
                        float rimWear=finishLoss*.44*smoothstep(.12,.36,length(p.xy));
                        dye=lerp(dye,float3(.185,.083,.032),rimWear);
                        polished-=.13*rimWear;
                    }
                }
            }
            // Relief is evaluated in part space. A guard, leather glove and
            // board may share the same finish without sharing a decorative UV.
            float role=_Craft.x,tradition=_Craft.y;
            float inlay=0,channel=0;
            float3 wireColour=tradition==3?float3(.56,.49,.35):float3(.57,.312,.078);
            float midKeep=1-smoothstep(.004,.014,width);
            float seed=frac(.618034*_Craft.w);
            float bladePixel=max(.001,fwidth(i.profile.x));
            float alongPixel=max(.001,fwidth(i.profile.y));
            if(role==1 && abs(i.profile.z-.502)<.015){
                // Two-sided curves carry a normalized rail coordinate even at
                // a hooked point. Keep the narrow edge clear of ornament.
                float across=i.profile.x,along=i.profile.y;
                float lengthMask=smoothstep(.018,.067,along)*(1-smoothstep(.57,.89,along));
                float distanceFromFlute=abs(across-.5);
                // Reflect a narrower honed land at a blade's cutting edge.
                // Keep the shoulder dull and the scuff on the cutting side.
                float sideFace=tradition==2?across:2*distanceFromFlute;
                float runout=smoothstep(.048,.135,along)*(1-smoothstep(.96,.998,along));
                float landWidth=.055+.013*sin(21*along+seed*3);
                float burnished=smoothstep(1-landWidth-bladePixel,1-landWidth+bladePixel,sideFace);
                float bevelKeep=runout*(1-smoothstep(.062,.21,bladePixel));
                float brightEdge=burnished*bevelKeep;
                float lineKeep=1-smoothstep(.0013,.0054,alongPixel);
                float stria=sin(711*along+5.7*across+4*stain)*lineKeep;
                float turn=scribed(sideFace-1+landWidth,.011,bladePixel)*bevelKeep;
                dye*=1+brightEdge*(.16+.109*stria)-.14*turn;
                slope.x+=.137*turn*sign(across-.5);
                polished+=.107*brightEdge+.054*brightEdge*stria;
                if(tradition==2){
                    // Clouded temper boundary running parallel to the cutting edge.
                    float tide=.765+.032*sin(34*along+seed*4)+.014*sin(93*along+1.3*stain);
                    float hazy=scribed(across-tide,.031,bladePixel);
                    float hard=smoothstep(tide-.08,tide+.065,across);
                    dye=lerp(dye,dye*float3(1.05,1.10,1.13)+.042*hazy,hard*midKeep);
                    polished+=midKeep*(.13*hazy-.06*hard);
                    slope+=float2(.079*hazy,0);
                }else if(tradition>2){
                    // Short paired scrolls and punctures on a blade shoulder,
                    // clear of the bevel. Straight flutes for spear points.
                    float chord=along*(tradition==4?5:8)+.23*seed;
                    float pulse=sin(chord*6.283185);
                    float bloom=smoothstep(.059,.14,along)*(1-smoothstep(.32,.426,along));
                    float curve=.193+(tradition==4?.014:.063)*pulse*bloom;
                    float cut=distanceFromFlute-curve;
                    float border=scribed(cut,.039,bladePixel);
                    float filigree=scribed(cut,.016,bladePixel);
                    float mark=length(float2(distanceFromFlute-.19,(frac(chord)-.5)*.34));
                    float lozenge=scribed(mark-.032,.012,bladePixel+alongPixel);
                    float visibility=lengthMask*(1-smoothstep(.13,.33,bladePixel));
                    channel=border*visibility;
                    inlay=max(filigree,lozenge*bloom)*visibility;
                    slope.x+=.108*channel*sign(cut)*sign(across-.5);
                    if(tradition==6)wireColour=float3(.48,.412,.289);
                }else{
                    // A subdued satin land next to the ground channel on
                    // working blades. No decorative stamp on service steel.
                    float land=scribed(distanceFromFlute-.145,.038,bladePixel)*lengthMask;
                    dye*=1+.13*land;
                    polished+=.12*land;
                    if(tradition==0)polished-=.103*(1-smoothstep(.31,.43,distanceFromFlute));
                }
            }
            if(role==1&&tradition>0&&(_Surface==1||_Surface==5||_Surface==3)&&
               length(p.xz)<.035&&abs(i.profile.z-.502)>.015){
                // Cylindrical grip coordinates keep diagonal cuts in register
                // around the back of the shaft. Repeats span whole turns.
                float angle=atan2(p.z,p.x+.0000001);
                float station=abs(p.y);
                float broad=smoothstep(.044,.068,station)*(1-smoothstep(.134,.185,station));
                float pitch=tradition==1?.021:tradition==2?.027:.018;
                float seam=abs(frac(station/pitch+.5)-.5)*pitch;
                float diamond=abs(seam-(.004+.0027*cos(6*angle+6.283185*seed)));
                float mark=scribed(diamond,.00087,width)*broad;
                if(tradition>1){
                    channel=max(channel,scribed(diamond,.0016,width)*broad);
                    inlay=max(inlay,mark*.86);
                }else{
                    // Unstamped leather and club wood carry compressed bands.
                    float edge=scribed(seam-.003,.0012,width)*broad;
                    dye*=1-.21*edge;
                    slope.y+=.10*edge*sign(seam-.003);
                    polished+=.07*edge;
                }
            }
            if(role==2&&_Craft.z>.1&&p.z<0){
                // Recessed border between the central device and the physical
                // rim. Each repeat closes exactly as the angle wraps at pi.
                float r=length(p.xy),a=atan2(p.y,p.x+.0000001);
                float phase=a*(tradition==4?36:tradition==3?18:24)+6.283185*seed;
                float centre=_Craft.z*(_Fighter==0?.592:_Fighter==3?.642:_Fighter==8?.624:.682);
                float d=r-centre;
                float outer=abs(d);
                float spacing=tradition==4?.010:.018;
                float rimCut=scribed(outer-spacing,.002,width);
                float border=scribed(outer-spacing,.00096,width);
                float wave=spacing*.62*sin(phase);
                float scroll=abs(d-wave);
                if(tradition==3||tradition==5){
                    float under=abs(d+wave);
                    float gap=1-smoothstep(.0023,.0054,min(scroll,under));
                    float overlap=cos(phase)>.0?under:scroll;
                    scroll=lerp(min(scroll,under),overlap,gap);
                }else if(tradition==4){
                    float x=abs(frac(phase/6.283185)-.5);
                    scroll=abs(outer+spacing*(3*x-.68));
                }
                float face=_Fighter==0?(_Aspis==1?1:0):(_Surface==3?0:1);
                float visibleBand=face*midKeep;
                if(tradition==1){
                    channel=.61*rimCut*visibleBand;
                    inlay=0;
                }else{
                    channel=visibleBand*max(rimCut,scribed(scroll,.00335,width));
                    inlay=visibleBand*max(border,scribed(scroll,.00176,width));
                }
                slope+=p.xy/max(r,.0001)*(.17*channel*sign(d));
            }
            if(role>0){
                float intact=1-.39*smoothstep(.60,.86,stain+grain*.35);
                dye*=1-.54*channel;
                dye=lerp(dye,wireColour*(.79+.29*stain),inlay*intact);
                polished+=.26*inlay-.12*channel;
            }
            o.Albedo=lerp(dye*(1+grain*(_Surface==8?.18:.89)),half3(.116,.002,.001),blood);
            o.Normal=normalize(half3(slope*fade,1));
            // Skin is a dielectric, including its highlights. Do not give hands the
            // emissive sky/metal streaks used by adjoining armour and weapon grips.
            o.Metallic=_Surface==4?0:_Metallic*metalFactor*(1-.94*blood);
            // Tanned hide and cloth gloves are dielectric, not polished metal.
            if(_Surface==5)o.Metallic=0;
            if(_Surface==9)o.Metallic=0;
            if(_Surface==8)o.Metallic=0;
            o.Metallic=lerp(o.Metallic,.72,inlay*(1-blood));
            o.Smoothness=clamp(polished+grain*(_Surface==8?.10:.39),.12,.81);
            half3 view=normalize(i.viewDir);
            // Transform the normal from the local tangent frame before looking
            // up the set. Adjacent UV islands must share the same horizon.
            half3 reflected=normalize(WorldReflectionVector(i,o.Normal));
            half3 env=tex2D(_ArenaMap,.5+reflected.xy*.456).rgb;
            o.Emission=o.Metallic*(env*.19+dye*.035);
            float rim=pow(1-saturate(dot(view,o.Normal)),3);
            float glint=reflected.x-.38*reflected.y-.19;
            float strip=exp2(-glint*glint/(.006+.042*(1-o.Smoothness)));
            o.Emission+=o.Metallic*(.012+.175*strip+.023*rim)*half3(.72,.86,1)*(.3+sqrt(max(.001,dye)));
            // Bands of reflected sky along honed edges and bosses. The
            // broad warm reflection is from the ground and fire below.
            half3 sky=(_Venue==1||_Venue==2||_Venue==7||_Venue==11||_Venue==12||_Venue==14||_Venue==16)?half3(.30,.60,1):half3(1,.67,.29);
            float horizon=reflected.y-.41*reflected.x+.35;
            float ribbon=exp2(-horizon*horizon/(.018+.071*(1-o.Smoothness)));
            o.Emission+=sky*ribbon*o.Metallic*(.051+.25*o.Smoothness)*(.52+.76*stain);
            if(stock==7)o.Emission+=env*(.045+.48*rim)+half3(.06,.13,.17)*strip;
            if(_Aspis>0){
                o.Emission*=.17;
                float edge=_Aspis==3?1:.23;
                float3 skyBounce=lerp(float3(.11,.054,.017),float3(.24,.24,.25),saturate(reflected.y*1.3+.43));
                o.Emission+=skyBounce*edge*o.Smoothness*.165;
                o.Albedo*=float3(.69,.73,.79);
                o.Smoothness*=.938;
            }
            if(_Surface==4)o.Emission+=o.Albedo*half3(.043,.019,.014);
            // Diffuse bounce fades inside the closed palm, with a softer
            // shadow at either end of the binding where it emerges into light.
            float rho=length(p.xz);
            float end=1-smoothstep(_GripShade.z-.009,_GripShade.z+.019,abs(p.y));
            float inner=step(.001,_GripShade.y)*(1-smoothstep(_GripShade.y+.001,_GripShade.y+.016,rho));
            float core=_GripShade.x*(1-smoothstep(.026,.052,rho));
            float shelter=end*(inner*.39+core*.34);
            o.Albedo*=1-shelter;
            o.Emission*=1-.73*shelter;
            o.Occlusion=1-shelter;
            o.Smoothness*=1-.29*shelter;
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Standard"
}
