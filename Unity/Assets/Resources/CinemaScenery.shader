Shader "Gladiators/CinemaScenery" {
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry+20" }
  Pass {
   Cull Off ZWrite On
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 4.0
   #include "UnityCG.cginc"

   sampler2D _ArenaMap, _StudioNoon, _StudioHideGrain, _StudioTwill, _Forging;
   float _ArenaTime, _Venue;
   float4 _FieldKey;
   struct Pixel {
       float4 position:SV_POSITION;
       float3 world:TEXCOORD0;
       float3 normal:TEXCOORD1;
       float4 style:TEXCOORD2;
       float4 source:TEXCOORD3;
       float4 col:COLOR;
   };

   Pixel vert(appdata_full v) {
       Pixel p;
       float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
       float t=_ArenaTime;
       float kind=v.texcoord.x, weight=v.texcoord.w;
       float wave=dot(w,float3(.71,2.13,.46));
       if (kind==3 || kind==4) {
           float gust=sin(t*1.74-wave)+.44*sin(t*3.34-2.8*wave);
           float3 radial=normalize(float3(w.x,0,w.z));
           w+=weight*(float3(.078,.008,-.033)*gust
               -radial*(.09+.049*sin(t*4.21+wave*6)));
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
       p.source=float4(v.texcoord1.xyz,distance(w,v.texcoord1.xyz));
       return p;
   }

   // Each standard has a woven border, and a crest keyed by its host court.
   float bullion(float2 uv) {
       float2 q=(uv-float2(.5,.415))*float2(1,1.54);
       float r=length(q);
       float angle=atan2(q.y,q.x);
       float petals=.132+.033*cos((6+fmod(_Venue,4))*angle);
       float symbol=max(1-smoothstep(.002,.016,abs(r-.237)),step(r,petals));
       float edge=min(min(uv.x,1-uv.x),min(uv.y,1-uv.y));
       return max(symbol,1-smoothstep(.004,.012,abs(edge-.047)));
   }

   half4 frag(Pixel p):SV_Target {
       float3 w=p.world;
       float3 view=normalize(_WorldSpaceCameraPos-w);
       float3 n=normalize(p.normal);
       n*=dot(n,view)<0 ? -1 : 1;
       float3 key=normalize(_FieldKey.xyz*float3(1,1,-1));
       float kind=p.style.x;
       float2 uv=p.style.yz;
       float yaw=atan2(w.x,w.z);
       // Local tangent projection keeps the texture locked during camera moves.
       float2 wall=float2(yaw*8.62,w.y);
       float2 plane=lerp(wall,w.xz,smoothstep(.53,.89,abs(n.y)));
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
       if (abs(kind-1)<.5) patina=.43+.92*streak+.24*grain;
       if (abs(kind-2)<.5) {metal=1;patina=.62+.42*forge+.17*grain;}
       if (abs(kind-3)<.5) {
           metal=.53*bullion(uv);
           base=lerp(base,float3(.69,.42,.129),metal*1.68);
           patina=.68+.31*weave+.193*sin(19*uv.x+.67*uv.y);
       }
       float leaf=1-step(.5,abs(kind-4));
       float up=saturate(n.y*.5+.5);
       float sun=saturate(dot(n,key));
       sun=lerp(sun,.51+.33*abs(dot(n,key)),leaf);
       float bounce=.39+.61*smoothstep(-.08,.641,w.y);
       float occlusion=bounce*(.51+.49*up)*(1-.31*smoothstep(8.2,10.7,length(w.xz)));
       float3 lighting=(.101+.229*sky+.21*ambient+.535*sun)*occlusion;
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
       if (abs(kind-6)<.5) colour=base*(1.23+.24*up)*pulse+float3(.32,.108,.012);
       if (kind>6.5) colour=base*(.46+.47*up+.141*sin(3.3*_ArenaTime+w.y*4))+.156*sky;
       float haze=.038+.135*smoothstep(5,16,distance(w,_WorldSpaceCameraPos));
       return half4(lerp(colour+.008,ambient*.55+.037,haze),1);
   }
   ENDCG
  }
 }
}
