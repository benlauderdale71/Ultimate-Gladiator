Shader "Gladiators/FieldPortrait" {
 Properties {
    _MainTex ("Photographic color", 2D) = "white" {}
    _Detail ("Normal", 2D) = "gray" {}
    _Metal ("Material response", 2D) = "white" {}
    _Impact ("Impact",Range(0,1)) = 0
    _Uniform ("Tailoring",Float)=0
    _Dress ("Clothing cut",Float)=0
 }
 SubShader {
    Tags { "RenderType"="Opaque" }
    Pass {
      Tags {"LightMode"="ForwardBase"}
      Cull Off
      CGPROGRAM
      #pragma vertex vertex10
      #pragma fragment portrait
      #pragma target 4.0
      #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
      #include "WarriorPass.cginc"
      float4 _Skull,_Cut;
      float _Dress,_Uniform; sampler2D _StudioLinenN;
      float grainField(float2 p){
          float3 v=frac(float3(p.xyx)*float3(.1031,.11369,.13787));
          v+=dot(v,v.yzx+19.19);
          return frac((v.x+v.y)*v.z);
      }
      float fibreField(float2 p){
          float2 c=floor(p),t=frac(p);
          t=t*t*(3-2*t);
          return lerp(lerp(grainField(c),grainField(c+float2(1,0)),t.x),
                      lerp(grainField(c+float2(0,1)),grainField(c+1),t.x),t.y)-.5;
      }
      float4 portrait(StageVertex v):SV_Target {
          view10=sightline(v.view);
          float3 n=normalize(v.normal);
          if(dot(view10,n)<0)n=-n;
          float3 a=tex2D(_MainTex,v.uv).rgb;
          float3 mr=tex2D(_Metal,v.uv).rgb;
          float3 s=tex2D(_Detail,v.uv).xyz*2-1;
          // The UV gradient follows both elbows, including mirrored islands.
          float3 px=ddx(v.view),py=ddy(v.view);
          float2 dx=ddx(v.uv),dy=ddy(v.uv);
          float3 h=cross(py,n),j=cross(n,px);
          float3 u=h*dx.x+j*dy.x,b=h*dx.y+j*dy.y;
          // Preserve the orientation of the UV derivatives through render
          // texture flips and opposite-facing triangles on double-sided cloth.
          float k=sign(dot(px,h))*rsqrt(max(1e-15,max(dot(u,u),dot(b,b))));
          u*=k;b*=k;
          float3 bind=v.rest;
          // The three fields describe light access at two scales and signed
          // edge curvature, baked against the geometry of this exact body.
          float shelter=1-v.surface.r;
          float fold=1-v.surface.g;
          float ridge=2*v.surface.b-1;
          float relief=saturate(.94*fold+max(-ridge,0)*.46);
          if(abs(_Uniform-51)<.1){
              // Sashiko-like crossing threads on a wrapped indigo belt. Its
              // borders and the overlap stay attached to the fitted wrap.
              float edge=bind.y-.106*abs(bind.x)+.015*cos(10*bind.x);
              float band=smoothstep(.638,.649,edge)*(1-smoothstep(.783,.793,edge));
              float apron=(1-smoothstep(.058,.078,abs(bind.x)))*smoothstep(.53,.589,bind.y)*(1-smoothstep(.65,.74,edge))*smoothstep(.014,.084,bind.z);
              float wrap=max(band,apron);
              // The base layer sits under the outer waist turn. Limit the upper
              // edge to the existing lower abdominal crease.
              wrap*=1-smoothstep(.84,.885,bind.y);
              float strand=edge*34+bind.x*.7;
              float row=.5+.5*sin(6.283185*strand);
              float rib=pow(row,6)*(1-smoothstep(.22,.56,fwidth(strand)));
              float weave=fibreField(bind.xy*329+bind.z*97);
              float trim=(1-smoothstep(.001,.004,abs(edge-.661)))+(1-smoothstep(.001,.004,abs(edge-.771)));
              float3 dyed=float3(.036,.051,.091)*(.94+.32*weave-.45*rib);
              dyed=lerp(dyed,float3(.39,.26,.105),trim*.72);
              a=lerp(a,dyed,wrap*.95);
              s.xy=lerp(s.xy,float2(.036*weave,.09*row),wrap*.77);
              mr.gb=lerp(mr.gb,float2(.78,.0),wrap);
              relief*=1-.46*wrap;
          }
          float cuff=0;
          if(abs(_Uniform-56)<.1){
              // Continuous, unprinted cotton below the split jacket. Preserve
              // the original dark belt, bare ankle and the trouser folds.
              float cotton=smoothstep(.18,.224,bind.y)*(1-smoothstep(.641,.826,bind.y));
              float tail=smoothstep(.141,.172,bind.z)*smoothstep(.484,.548,bind.y)*(1-smoothstep(.101,.129,abs(bind.x)));
              cotton*=1-tail*(1-smoothstep(.035,.153,a.g));
              cuff=(1-smoothstep(.049,.084,abs(bind.x)))*smoothstep(.18,.202,bind.y)*(1-smoothstep(.285,.362,bind.y));
              cotton=max(cotton,cuff);
              a=lerp(a,float3(.71,.703,.69),cuff);
              s.xy*=1-.94*cotton;
              relief*=1-.55*cotton;
              shelter*=1-.28*cotton;
              a=lerp(a,float3(.73,.719,.685)*(.83+.17*saturate(a.g)),cotton);
              mr.gb=lerp(mr.gb,float2(.82,0),cotton);
          }
          float4 anatomy=saturate(v.visibility);
          float3 skull=(bind-_Skull.xyz)/_Skull.w;
          float face=anatomy.x;
          float palm=anatomy.y;
          float foot=anatomy.z*_Cut.x;
          float exposed=max(max(face,palm),max(foot,anatomy.w*_Cut.y));
          if(_Dress>.5){
              float cut=_Dress<1.5?smoothstep(.94,1.04,bind.y):smoothstep(.151,.22,abs(bind.x));
              exposed=max(exposed,max(cut,1-smoothstep(.45,.54,bind.y)));
          }
          // Material maps on several uniforms include baked highlight flecks.
          // Split dark hide and webbing from the high-metal armour islands.
          float warm=smoothstep(.071,.32,(a.r-a.b)/max(.018,a.r));
          float mid=smoothstep(.19,.52,a.g/max(.009,a.r));
          float chroma=warm*mid*smoothstep(.014,.087,a.r);
          float metal=smoothstep(.22,.83,mr.b);
          exposed*=chroma*(1-metal);
          float hide=max(anatomy.z*(1-_Cut.x),palm*_Cut.z);
          hide=max(hide,.73*warm*(1-smoothstep(.054,.18,a.g))*(1-face));
          hide*=saturate(1-metal-exposed);
          float fabric=saturate((1-exposed)*(1-metal)-hide);
          float faceSkin=face*exposed*smoothstep(.05,.59,skull.z);
          float cheek=exp2(-dot((abs(skull.xy)-float2(.44,.25))*float2(3,2),
                               (abs(skull.xy)-float2(.44,.25))*float2(3,2)));
          float bridge=exp2(-dot(skull.xy*float2(5,1.45),skull.xy*float2(5,1.45)));
          a*=1+faceSkin*cheek*float3(.044,-.024,-.035);
          // Work in rest-space millimetres. The finish deforms with each
          // triangle and remains continuous when the animation is paused.
          float2 lane=bind.xy+bind.z*float2(.573,.726)+_Uniform*.107;
          float footprint=max(length(ddx(lane)),length(ddy(lane)));
          float visiblePores=1-smoothstep(.0006,.0027,footprint);
          float fineGrain=fibreField(lane*516)*visiblePores;
          float threadNoise=fibreField(lane*147)*(1-smoothstep(.002,.008,footprint));
          float wear=fibreField(lane*36);
          float2 weave=lane*float2(580,632);
          float visible=1-smoothstep(.24,.52,max(fwidth(weave.x),fwidth(weave.y)));
          float2 fibre=sin(weave*6.28318)*visible*fabric;
          float2 pile=sin(lane*float2(710,933)+wear*2.9)*(1-smoothstep(.0018,.005,footprint));
          float2 bump=.94*s.xy+.084*fibre+.044*pile*fabric;
          bump+=float2(.125*fineGrain+.052*threadNoise,.082*threadNoise-.093*fineGrain)*(1-metal);
          // Film grain must vanish below its sampling footprint. Resolve
          // mid-scale seams from the actual cloth at the current mip.
          float2 tick=float2(clamp(max(length(dx),length(dy))*.84,.00034,.0038),0);
          float3 levels=float3(.213,.715,.072);
          float2 emboss=float2(dot(tex2D(_MainTex,v.uv-tick).rgb-tex2D(_MainTex,v.uv+tick).rgb,levels),
                               dot(tex2D(_MainTex,v.uv-tick.yx).rgb-tex2D(_MainTex,v.uv+tick.yx).rgb,levels));
          bump+=clamp(emboss/(.115+dot(a,levels)),-.38,.38)*(.103*fabric+.044*exposed);
          bump*=1+.19*fabric+.09*exposed;
          float fleck=fibreField(lane*87+float2(1,6))*(1-smoothstep(.003,.011,footprint));
          a*=1+(.125*fleck+.073*ridge)*fabric+(.046*fineGrain+.055*fleck)*exposed;
          float3 neighbors=.25*(tex2D(_MainTex,v.uv+tick).rgb+tex2D(_MainTex,v.uv-tick).rgb+
                                tex2D(_MainTex,v.uv+tick.yx).rgb+tex2D(_MainTex,v.uv-tick.yx).rgb);
          float clarity=clamp(1.38*dot(tex2D(_MainTex,v.uv).rgb-neighbors,float3(.22,.71,.07)),-.105,.105);
          a*=1+clarity+fabric*(.108*wear+.119*threadNoise+.052*pile.x)+metal*.069*wear;
          a*=1+exposed*((.093*wear+.065*threadNoise)*float3(1,.47,.31)+.064*fineGrain);
          // Restore edge contrast on very dark textiles without lifting the blacks.
          a+=fabric*float3(.012,.015,.021)*smoothstep(.002,.045,a.g)*(1-smoothstep(.045,.15,a.g));
          float2 microUV=bind.xy+bind.z*float2(.47,-.31);
          float2 microSkin=tex2D(_StudioPores,microUV*8.6).rg*2-1;
          float2 microWeft=tex2D(_StudioLinenN,microUV*3.1).rg*2-1;
          bump+=microSkin*(exposed*.31+hide*.44)+microWeft*fabric*.29;
          // Bound imported normals on dislocated UVs at cuffs and collars.
          bump*=rsqrt(1+.54*dot(bump,bump));
          float3 normal=normalize(n*max(.38,s.z)+bump.x*u+bump.y*b);
          // Carry the high frequency band of the studio scans onto the
          // expansion heads. Register to the measured cranium, subtract the
          // broad mip so no donor face or painted expression is transferred.
          Frame10 headFrame=basis10(n,bind,v.view);
          float2 headUV=(bind.xy-_Skull.xy+float2(.096,.063))/.192;
          float edgeUV=max(abs(headUV.x-.5),abs(headUV.y-.5));
          float headMip=clamp(log2(max(1,headFrame.pixel*2000)),0,6);
          float mask=faceSkin*(1-smoothstep(.38,.49,edgeUV))*(1-smoothstep(2.35,4.1,headMip));
          float2 tile=.5*float2(fmod(_Uniform,2),fmod(floor(_Uniform*.5),2));
          float2 patchUV=tile+.5*clamp(headUV,.043,.957);
          float4 detail=tex2Dlod(_PortraitMap,float4(patchUV,0,headMip));
          float4 broad=tex2Dlod(_PortraitMap,float4(patchUV,0,max(3.35,headMip)));
          float4 scan=clamp(detail-broad,-.147,.147);
          float2 pores=tex2Dlod(_ScanRelief,float4(saturate(headUV),0,headMip)).rg-.502;
          float2 slope=scan.rg+clamp(pores,-.136,.136)*.83;
          normal=normalize(normal+rotate10(headFrame,float3(slope,0))*mask);
          a*=1+mask*(scan.b*1.07+scan.a*float3(.16,-.09,-.13));
          // Compensate baked studio light only on the bright end of skin.
          // Keep dark complexions and the uniform trim at their authored values.
          float over=smoothstep(.195,.58,dot(a,levels))*exposed;
          a*=1-over*float3(.18,.235,.25);
          float3 light;
          float shadow=min(SHADOW_ATTENUATION(v),proximity11(v.screen,v.view,key10()));
          float rough=clamp(.71*mr.g+.29*lerp(lerp(.77,.42,metal),.48,exposed),.29,.92);
          rough=clamp(rough+(.096*threadNoise+.07*wear)*(1-metal)+.101*metal*wear,.24,.94);
          rough=lerp(rough,clamp(.49+.19*mr.g+.083*wear-.094*ridge,.36,.74),hide);
          rough=lerp(rough,.53-.117*bridge+.041*cheek-.25*mask*scan.b,.79*faceSkin);
          float ao=contact10(n,v.screen,v.view)*shelterFromOpponent(v.view,n);
          float diffuseAccess=clamp(1-.39*shelter-.27*relief+.058*max(0,ridge),.47,1.04);
          ao*=lerp(diffuseAccess,sqrt(diffuseAccess),.46*exposed);
          rough=clamp(rough+.14*relief-.081*max(0,ridge)+.076*fleck*fabric,.26,.94);
          float3 dye=a*lerp(float3(.79,.76,.74),float3(.96,.95,.93),max(exposed,metal));
          dye+=.021*sqrt(a)*fabric*(1-smoothstep(.012,.102,dot(a,float3(.213,.715,.072))));
          surfaceUHD(bind,n,u,exposed,fabric,metal,dye,rough,normal);
          // Closely spaced inside and outside turns can self-shadow twice
          // along the hem. Preserve broad cast shadows and the diffuse fold.
          ao=lerp(ao,max(ao,.86),cuff);
          shadow=lerp(shadow,max(shadow,.71),cuff);
          float3 col=color10(dye,n,normal,u,rough,metal,exposed,fabric,hide*.37,shadow,ao,light);
          // Recover diffuse return in the shadow folds of unbleached wool,
          // night gear and dark binding. Keep the return tied to skylight.
          float upLight=saturate(.45+.55*dot(n,worldAxis(float3(0,1,0))));
          float dark=1-smoothstep(.022,.135,dot(dye,levels));
          float3 bounce=lerp(float3(.047,.032,.022),float3(.076,.097,.125),upLight);
          col+=sqrt(max(0,dye))*ao*bounce*dark*(fabric+.61*hide)*(1-.57*fold);
          col+=faceSkin*ao*shadow*(.044+.075*bridge)*float3(1,.92,.82)*
               pow(saturate(dot(normal,normalize(key10()+view10))),88);
          float rim=pow(1-saturate(dot(normal,view10)),3);
          float3 sky=environment>3.5?_FieldSun.rgb:float3(.85,.9,1);
          col+=ao*dye*lerp(float3(.098,.078,.056),float3(.082,.108,.14),upLight);
          col+=ao*rim*shadow*sky*(.046*sqrt(a)*fabric+.039*metal);
          float terminator=1-smoothstep(.04,.54,abs(dot(normal,key10())));
          col+=ao*terminator*exposed*sqrt(a)*float3(.078,.028,.018);
          col+=exposed*ao*sqrt(a)*float3(.062,.026,.014)*saturate(1-dot(n,key10()));
          float velvet=pow(1-saturate(dot(normal,view10)),3)*fabric*shadow*ao;
          col+=velvet*sqrt(a)*(.032+.029*max(0,ridge))*sky;
          float shine=pow(saturate(dot(normal,normalize(key10()+view10))),49);
          col+=ao*exposed*shadow*shine*float3(.054,.041,.033);
          // Retain local contrast around eye sockets, folds and seams under
          // the brighter inspection key. Dampen broad specular wash on skin.
          float softSkin=exposed*(1-metal);
          // Broad blood perfusion and compressed fibre sheen share the same
          // shadow term as the mesh, including on the underarm and neck.
          float tissue=smoothstep(.05,.39,shelter+.24*fold)*softSkin;
          col*=1+tissue*float3(.037,-.045,-.058);
          col*=1-.086*fabric*fold;
          col+=ao*shadow*sqrt(max(0,dye))*fabric*pow(saturate(dot(normal,normalize(key10()+view10))),12)*(.033+.021*wear);
          float shading=saturate(.5+.5*dot(normal,key10()));
          float headShade=(1-smoothstep(-.67,.32,dot(normal,worldAxis(float3(0,1,0)))))*face*softSkin;
          col*=1-(.079+.104*shading)*softSkin-.157*headShade;
          float cavities=saturate(.38*shelter+.55*relief);
          col*=1-cavities*(.21+.105*fabric)*(1-.86*cuff);
          col*=1+clamp(dot(a-neighbors,levels)/(.039+dot(neighbors,levels)),-.36,.31)*(.34+.20*softSkin);
          // Roll off the brightest skin and fabric highlights in linear space.
          float luminance=dot(col,levels);
          col/=1+max(luminance-.39,0)*(.32*softSkin+.125*fabric);
          col+=saturate(_Impact)*dye*.17;
          return float4(GammaToLinearSpace(film9(col)),1);
      }
      ENDCG
    }
    UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
