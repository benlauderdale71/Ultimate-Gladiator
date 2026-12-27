Shader "Gladiators/CinemaScenery" {
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry+20" }
  Pass {
   Cull Off ZWrite On
   CGPROGRAM
   #pragma editor_sync_compilation
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 4.0
   #include "UnityCG.cginc"

   sampler2D _ArenaMap, _StudioNoon, _StudioHideGrain, _StudioTwill, _Forging;
   float _ArenaTime, _Venue;
   float4 _FieldKey, _Inlay;
   struct Pixel {
       float4 position:SV_POSITION;
       float3 world:TEXCOORD0;
       float3 normal:TEXCOORD1;
       float4 style:TEXCOORD2;
       float4 source:TEXCOORD3;
       float3 bind:TEXCOORD4;
       float4 col:COLOR;
   };

   Pixel vert(appdata_full v) {
       Pixel p;
       float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
       p.bind=v.vertex.xyz;
       float t=_ArenaTime;
       float kind=v.texcoord.x, weight=v.texcoord.w;
       float wave=dot(w,float3(.71,2.13,.46));
       if (kind==3 || kind==4) {
           float gust=sin(t*1.74-wave)+.44*sin(t*3.34-2.8*wave);
           float3 radial=normalize(float3(w.x,0,w.z));
           float3 tangent=float3(radial.z,0,-radial.x);
           float billow=sin(9.7*v.texcoord.y-4.4*v.texcoord.z+wave-t*2.9);
           float flag=kind==3?1:0;
           // The tabs remain fixed. Let the lower corners lift and fall
           // at slightly different times as a wave crosses the standard.
           float drag=flag*(.067*billow+.022*gust);
           w+=weight*(float3(.078,.008,-.033)*gust+tangent*drag
               -radial*(.09+.049*sin(t*4.21+wave*6)+drag));
           w.y+=weight*flag*(.019*billow+.018*gust*gust);
       }
       if (kind==5) {
           float flicker=wave*17+t*11;
           w+=weight*float3(.031*sin(flicker),.072*sin(flicker+1.7),.028*cos(2*flicker));
       }
       p.position=UnityWorldToClipPos(w);
       p.world=w;
       p.normal=UnityObjectToWorldNormal(v.normal);
       p.style=v.texcoord;
       p.col=v.color;
       float3 lamp=mul(unity_ObjectToWorld,float4(v.texcoord1.xyz,1)).xyz;
       p.source=float4(lamp,distance(w,lamp));
       return p;
   }

   float strand(float d,float radius,float px){
       float w=max(.00055,.54*px);
       return (1-smoothstep(max(0,radius-w),radius+w,abs(d)))*saturate(1.7*radius/w);
   }

   // A section through the same carving shades the incised groove, its
   // light-facing lip and the raised dye. The profile index is uniform
   // across the entire set and the coordinates travel with the fitted rail.
   float fret(float2 uv) {
       float2 p=abs(float2(frac(uv.x)-.5,uv.y-.5));
       float field=p.y-.196;
       [branch] if(_Inlay.w>.5){
           if(_Inlay.w<1.5){
               float2 turn=abs(p-float2(.241,.126));
               field=min(max(turn.x,p.y-.126),max(turn.y,p.x-.241));
           }else if(_Inlay.w<2.5){
               field=p.y-.203*abs(sin(6.283185*p.x));
           }else if(_Inlay.w<3.5){
               field=min(length(float2(1.19*p.x,uv.y-.541))-.232,
                         abs(p.x-.402)+.46*p.y-.082);
           }else if(_Inlay.w<4.5){
               field=abs(p.y+.66*p.x-.231)-.064;
           }else if(_Inlay.w<5.5){
               float square=max(p.x,p.y);
               field=min(square,.707107*(p.x+p.y))-.205;
           }else{
               field=max(p.y-.241,min(max(p.x-.148,p.y-.144),max(p.x-.362,p.y-.062)));
           }
       }
       return field;
   }

   // Original woven motifs in cloth coordinates, anchored to the pole.
   float bullion(float2 uv,float px) {
       float2 q=(uv-float2(.5,.415))*float2(1,1.54);
       float r=length(q);
       float angle=atan2(q.y,q.x+.00001);
       float crest=strand(r-.24,.009,px);
       if(abs(_Venue-3)<.5 || abs(_Venue-4)<.5){
           float around=acos(clamp(-q.y/max(.0001,r),-1,1));
           float crossing=frac(around*3.15)-.5;
           float leaf=length(float2((r-.203-.076*crossing)*19,crossing*2.3));
           float wreath=(1-smoothstep(.81,1.03,leaf))*(1-smoothstep(2.47,2.66,around));
           float ray=.101+.041*cos((_Venue<3.5?8:12)*angle);
           crest=max(wreath,max(strand(r-ray,.012,px),1-smoothstep(.042,.055,r)));
       }else if(abs(_Venue-9)<.5){
           float lozenge=abs(q.x)+abs(q.y)*.83;
           float horn=length(float2(abs(q.x)-.105,q.y));
           crest=max(strand(lozenge-.259,.012,px),strand(horn-.064,.013,px));
           crest=max(crest,strand(lozenge-.14,.009,px));
       }else if(abs(_Venue-11)<.5){
           float chevron=abs(frac((q.y-.75*abs(q.x))/.126)-.5);
           crest=max(crest,(1-smoothstep(.136,.19,chevron))*(1-smoothstep(.208,.228,r)));
       }else if(_Venue<.5){
           float peak=max(abs(q.x)-.18,abs(q.y-.81*abs(q.x)+.112));
           crest=max(crest,strand(peak,.017,px));
           crest=max(crest,1-smoothstep(.05,.06,length(q+float2(0,.154))));
       }else{
           float petals=.143+.046*cos((_Venue<7?5:12)*angle);
           crest=max(crest,max(strand(r-petals,.013,px),strand(r-.057,.017,px)));
       }
       float2 edge=min(uv,1-uv)*float2(1,1.54);
       float hem=min(edge.x,edge.y);
       float lengthwise=edge.x<edge.y?uv.y*1.54:uv.x;
       float braid=.057+.013*cos(90*lengthwise);
       float threads=max(strand(hem-braid,.005,px),strand(hem-.114+braid,.005,px));
       float rails=max(strand(hem-.028,.004,px),strand(hem-.086,.005,px));
       return saturate(max(crest,max(threads,rails)));
   }

   half4 frag(Pixel p):SV_Target {
       float3 w=p.world;
       float3 view=normalize(_WorldSpaceCameraPos-w);
       float3 n=normalize(p.normal);
       n*=dot(n,view)<0 ? -1 : 1;
       float3 key=normalize(_FieldKey.xyz*float3(1,1,-1));
       float kind=p.style.x;
       float2 uv=p.style.yz;
       float yaw=atan2(p.bind.x,p.bind.z);
       // Local tangent projection keeps the texture locked during camera moves.
       float2 wall=float2(yaw*8.62,p.bind.y);
       float2 plane=lerp(wall,p.bind.xz,smoothstep(.53,.89,abs(n.y)));
       float px=max(.00005,length(fwidth(p.bind)));
       float uvPx=max(.00005,length(fwidth(uv)));
       float fine=1-smoothstep(.003,.018,px);
       float3 facet=cross(ddx(w),ddy(w));
       facet*=rsqrt(max(1e-19,dot(facet,facet)));
       facet*=dot(facet,n)<0?-1:1;
       if(abs(kind-3)<.5 || abs(kind-4)<.5)n=normalize(n+.66*facet);
       float mottling=tex2D(_StudioHideGrain,plane*.454).r;
       float grain=tex2D(_StudioHideGrain,plane*2.57).r;
       float forge=tex2D(_Forging,plane*.89).r;
       float streak=tex2D(_StudioHideGrain,plane*float2(3.28,.218)).r;
       float weave=tex2D(_StudioTwill,uv*float2(3,5)).r;
       float3 sky=tex2D(_StudioNoon,float2(.53,saturate(.5-.35*n.y))).rgb;
       float2 loc=float2(1-abs(frac(.25+yaw*.26)*2-1),.249+.067*saturate(w.y*.426));
       float3 ambient=tex2Dbias(_ArenaMap,float4(loc,0,4.5)).rgb;
       float3 base=p.col.rgb*p.col.rgb*p.col.a*1.275;
       float metal=0;
       float patina=.61+.38*mottling+.25*grain+.12*streak;
       if(kind<.5){
           // Mineral lines follow the masonry rather than the camera.
           float seams=sin(plane.y*81+plane.x*4.6+8.1*mottling);
           float bed=strand(seams,.071,px*81);
           patina*=1+fine*(.045*seams-.124*bed);
           float moss=(1-smoothstep(.013,.236,w.y))*smoothstep(.44,.79,mottling);
           if(abs(_Venue-16)<.5 || abs(_Venue-12)<.5 || abs(_Venue-11)<.5)
               base=lerp(base,base*float3(.43,.78,.42),moss);
       }
       if (abs(kind-1)<.5){
           float fibre=sin(plane.x*245+21*streak+7*mottling);
           patina=(.43+.92*streak+.24*grain)*(1+fine*.11*fibre);
       }
       if (abs(kind-2)<.5) {
           metal=1;patina=.62+.42*forge+.17*grain;
           float bronze=smoothstep(.024,.19,base.r-base.b);
           float tarnish=smoothstep(.48,.86,forge*.65+.35*grain)*bronze;
           base=lerp(base,base*float3(.47,.68,.72),tarnish);
           metal-=.42*tarnish;
       }
       [branch] if(kind<2.5 && abs(p.style.w)>.5 && uvPx<.24){
           float field,rail;
           if(p.style.w>0){
               field=fret(uv);
               rail=abs(uv.y-.5)-.392;
           }else{
               float collar=min(uv.y,uv.x-uv.y);
               field=(collar-.111)*3.9;
               rail=(collar-.058)*3.9;
               uvPx*=3.9;
           }
           float visible=1-smoothstep(.063,.24,uvPx);
           float groove=max(strand(field,.085,uvPx),strand(rail,.051,uvPx))*visible;
           float fill=max(strand(field,.036,uvPx),strand(rail,.021,uvPx))*visible;
           float lip=groove*saturate(.54+field*6.6);
           float gild=step(.5,_Inlay.w);
           patina*=1-.46*groove+.41*lip;
           base=lerp(base,_Inlay.rgb*(.76+.42*grain),fill*(.25+.49*gild));
           metal=max(metal,.49*gild*fill);
       }
       if (abs(kind-3)<.5) {
           float embroidery=bullion(uv,uvPx);
           metal=.53*embroidery;
           float cord=sin(287*uv.x+211*uv.y)*(1-smoothstep(.004,.015,uvPx));
           base=lerp(base,float3(.69,.42,.129)*(1+.13*cord),metal*1.68);
           patina=.68+.31*weave+.193*sin(19*uv.x+.67*uv.y);
       }
       float leaf=1-step(.5,abs(kind-4));
       if(leaf>.5){
           float vein=strand(uv.x-.5,.036,uvPx);
           float lateral=frac(uv.y*6.0-.81*abs(uv.x-.5))-.5;
           float blade=strand(lateral,.041,uvPx*6)*(1-smoothstep(.022,.09,uvPx));
           float tip=smoothstep(.71,.98,uv.y);
           base*=(.83+.26*p.style.w+.19*vein+.13*blade)*lerp(float3(.85,.94,.79),float3(1.13,1,.91),tip);
       }
       float up=saturate(n.y*.5+.5);
       float sun=saturate(dot(n,key));
       sun=lerp(sun,.51+.33*abs(dot(n,key)),leaf);
       float bounce=.39+.61*smoothstep(-.08,.641,w.y);
       float occlusion=bounce*(.51+.49*up)*(1-.31*smoothstep(8.2,10.7,length(w.xz)));
       // Separate the underside of roofs and projecting caps from sky-lit
       // upright surfaces. Ground bounce is warmer under low overhangs.
       float shelter=smoothstep(.08,.84,-n.y)*smoothstep(.12,.67,w.y);
       float3 lighting=(.101+.229*sky+.21*ambient+.535*sun)*occlusion;
       lighting*=1-shelter*float3(.11,.19,.26);
       lighting*=lerp(float3(.82,.932,1.06),float3(1.09,.97,.81),sun);
       float damp=step(abs(_Venue-1),.5)+step(abs(_Venue-11),.5);
       float shine=pow(saturate(dot(n,normalize(view+key))),lerp(16,55,metal));
       float3 colour=base*lighting*patina;
       colour+=shine*(.018+.29*metal+.096*damp)*occlusion;
       colour+=pow(1-saturate(dot(view,n)),4)*(.009+.083*metal)*sky;

       // Bound the light radius at seams between adjacent sources.
       float3 toLight=p.source.xyz-w;
       float d=max(length(toLight),.61*p.source.w);
       float pulse=.951+.067*sin(11*_ArenaTime+p.source.x*21)+.041*sin(17*_ArenaTime+p.source.z*9);
       float lit=saturate(dot(n,toLight)/max(.01,d));
       colour+=float3(1,.316,.064)*(.096+base)*(.31+.92*lit)*pulse/(.68+4.3*d*d);
       if (abs(kind-5)<.5) colour=lerp(float3(2.15,.74,.111),float3(1.27,.17,.014),p.style.w)*pulse;
       if (abs(kind-6)<.5){
           float hoop=strand(frac(p.bind.y*33)-.5,.086,px*33)*(1-smoothstep(.006,.022,px));
           // Project paper thickness and the internal source from the
           // fixture itself, so the bright center stays fixed as we orbit.
           float falloff=exp2(-48*toLight.y*toLight.y);
           float limb=smoothstep(.05,.78,dot(n,view));
           float paper=.83+.13*grain+.13*mottling-.29*hoop;
           float3 ember=lerp(float3(.51,.175,.044),float3(1.34,.94,.53),falloff);
           colour=(base*ember+float3(.33,.126,.037)*falloff)*paper*(.62+.38*limb)*pulse;
       }
       if (kind>6.5) colour=base*(.46+.47*up+.141*sin(3.3*_ArenaTime+w.y*4))+.156*sky;
       float haze=.038+.135*smoothstep(5,16,distance(w,_WorldSpaceCameraPos));
       return half4(lerp(colour+.008,ambient*.55+.037,haze),1);
   }
   ENDCG
  }
 }
}
