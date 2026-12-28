Shader "Gladiators/FilmStage" {
 Properties { _MainTex ("Location",2D)="white"{} _Kind("Kind",Float)=0 }
 SubShader {
 Tags {"RenderType"="Opaque" "Queue"="Geometry+40"}
 Pass {
 Tags {"LightMode"="ForwardBase"}
 Cull Off ZWrite On
 CGPROGRAM
 #pragma editor_sync_compilation
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 4.0
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #include "UnityCG.cginc"
 #include "AutoLight.cginc"
 #include "Lighting.cginc"
 sampler2D _Soil,_SoilNR,_SetFloor;
 float _ArenaTime;
 float4 _GroundProps; // metres per repeat, wetness, luminance compensation, natural scatter
 sampler2D _MainTex,_StudioNoon,_StudioHideGrain;
 float _Kind,_Venue;
 float4 _Step0,_Step1,_Step2,_Step3;
 struct Pixel {float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float4 col:COLOR; SHADOW_COORDS(3)};
 Pixel vert(appdata_full v){
   Pixel p;p.pos=UnityObjectToClipPos(v.vertex);p.world=mul(unity_ObjectToWorld,v.vertex).xyz;
   p.n=UnityObjectToWorldNormal(v.normal);p.uv=v.texcoord.xy;p.col=v.color;TRANSFER_SHADOW(p);return p;
 }
 float shade(float2 x,float4 foot){
   float2 d=(x-foot.xy)*float2(3.8,6.7);
   return (exp2(-dot(d,d)*.43)*.45+exp2(-dot(d,d)*3)*.49)*foot.z;
 }
 float hash(float2 p){float3 x=frac(p.xyx*.1031);x+=dot(x,x.yzx+33.33);return frac((x.x+x.y)*x.z);}
 half4 frag(Pixel p):SV_Target{
   float3 dir=normalize(p.world-_WorldSpaceCameraPos);
   float roman=step(2.5,_Venue)*(1-step(4.5,_Venue));
   [branch] if(_Kind<.5){
      // Distant cylindrical panorama anchored to the ring, independent of the dolly.
      float yaw=atan2(p.world.x,p.world.z);
      float2 loc=float2(1-abs(frac(.25+yaw*.31830989)*2-1),saturate(.255+p.world.y*.088));
      float3 color=tex2Dbias(_MainTex,float4(loc,0,.76)).rgb;
      [branch] if(roman>.5){
         float2 skyUV=float2(atan2(dir.x,dir.z)*.159155+.5,acos(clamp(dir.y,-1,1))*.31831);
         float3 sky=tex2D(_StudioNoon,skyUV).rgb;
         color=lerp(color,sky*sky,smoothstep(2.4,6.3,p.world.y)*.84);
      }
      return half4(color*.55+.006,1);
   }
   if(_Kind>1.5){
      float3 n=normalize(p.n);
      float3 light=tex2D(_StudioNoon,float2(.53,saturate(.5-.35*n.y))).rgb;
      float mm=length(fwidth(p.world));
      float grain=lerp(.5,hash(floor(p.world.xy*142+p.world.z*37)),1-smoothstep(.002,.009,mm));
      float3 stone=lerp(float3(.145,.092,.051),float3(.44,.314,.192),p.col.r);
      float sun=saturate(dot(n,normalize(_WorldSpaceLightPos0.xyz)));
      float depth=length(p.world.xz);
      float exposed=1-smoothstep(8.55,9.24,depth);
      float2 wall=float2(atan2(p.world.x,p.world.z)*8.6,p.world.y);
      float mottling=tex2D(_StudioHideGrain,wall*.41).r;
      float stains=tex2D(_MainTex,float2(frac(wall.x*.116),.018+.103*frac(wall.y*.32))).r;
      float age=.49+.46*mottling+.64*stains+.14*grain;
      float bounce=smoothstep(.0,.53,p.world.y);
      float trim=smoothstep(1.80,1.86,p.world.y);
      stone=lerp(stone,stone*float3(.55,.32,.22),trim);
      // Porphyry and ochre tesserae along the vaulted gallery. 320
      // periods close the entire ring without a split beside the stairs.
      float2 repeat=float2(frac(wall.x*(320.0/(6.283185*8.6))+.5)-.5,(p.world.y-1.98)*5.92);
      float rail=abs(repeat.y);
      float inlay=abs(abs(repeat.x)+rail-.277);
      float aa=.53*5.92*mm;
      float reveal=(1-smoothstep(.035,.069+aa,inlay))+(1-smoothstep(.023,.046+aa,abs(rail-.442)));
      stone=lerp(stone,float3(.42,.256,.099),saturate(reveal)*(1-smoothstep(.014,.052,mm))*.77);
      return half4(stone*(.08+.23*light+.52*sun)*age*(.23+.77*exposed)*(.43+.57*bounce)+.009,1);
   }
   float2 x=p.world.xz;
   float2 uv=x/_GroundProps.x;
   float2 rndUV=float2(.81*x.x+.59*x.y,.81*x.y-.59*x.x);
   float3 varied=tex2D(_Soil,.16*rndUV+.413).rgb;
   float3 color=tex2D(_Soil,uv).rgb;
   float3 map=tex2D(_SoilNR,uv).rgb;
   float scatter=_GroundProps.w;
   color=lerp(color,varied,.23*scatter);
   float2 tilt=map.rg*2-1;
   // The same tangent and cavity samples control dry ridges and dark
   // joints. Break up repeating peaks on sand, snow and the wild ground.
   float groove=saturate(dot(tilt,tilt)*.81+.53*(map.b-.47));
   color*=1-groove*(.157-.079*scatter);
   tilt*=lerp(.92,1.19,saturate(.72+varied.g-map.b));
   float3 normal=normalize(float3(tilt.x,1,tilt.y));
   float3 sun=normalize(_WorldSpaceLightPos0.xyz);
   float3 halfV=normalize(sun-dir);
   float rain=abs(_Venue-1)<.5||abs(_Venue-11)<.5?1:0;
   float slick=smoothstep(.18,.48,varied.r+.58*varied.g-.2*map.b);
   float wet=_GroundProps.y*lerp(smoothstep(.14,.84,.89-map.b+.37*varied.r),.52+.48*slick,rain);
   float spec=pow(saturate(dot(normal,halfV)),lerp(18,96,wet));
   float facing=pow(1-saturate(dot(-dir,normal)),4);
   float shadeSun=SHADOW_ATTENUATION(p);
   // Follow the skyline in world space and break reflections at stone edges.
   float3 reflected=reflect(dir,normalize(float3(tilt.x*.139,1,tilt.y*.139)));
   float3 skyPoint=p.world+reflected*10;
   float angle=atan2(skyPoint.x,skyPoint.z);
   float2 reflUV=float2(1-abs(frac(.25+angle*.31830989)*2-1),saturate(.255+.075*skyPoint.y));
   float3 env=tex2Dlod(_MainTex,float4(reflUV,0,3.7-slick)).rgb;
   float3 bounce=lerp(float3(.22,.24,.29),float3(.33,.25,.19),roman);
   float3 lightColor=bounce+_LightColor0.rgb*shadeSun*(.09+1.05*saturate(dot(normal,sun)));
   color*=_GroundProps.z*(1-.37*wet)*lightColor;
   color*=lerp(float3(1,1,1),float3(.27,.52,1.05),rain);
   color+=rain*wet*float3(.004,.009,.021);
   color+=(_LightColor0.rgb*spec*(.034+.23*wet)*shadeSun+env*(.07+.69*facing+.23*rain)*wet);
   // The physical set is static. Keep its occlusion and the warm pools
   // under each flame aligned to the floor when the camera orbits.
   float4 setLight=tex2D(_SetFloor,x*(1.0/26.0)+.5);
   float2 phase=2*setLight.ba-setLight.g;
   float lamp=.951*setLight.g+.067*dot(phase,float2(sin(11*_ArenaTime),cos(11*_ArenaTime)));
   color+=float3(1,.316,.064)*lamp*(.081+.19*color+.037*wet);
   color*=1-.51*setLight.r;
   float shadow=shade(x,_Step0)+shade(x,_Step1)+shade(x,_Step2)+shade(x,_Step3);
   // Penumbra falls away from the key. Keep foot contacts local,
   // and broaden the torso shadow at lower sun elevations.
   float2 cast=sun.xz/max(.46,sun.y);
   float2 a=x-(_Step0.xy+_Step1.xy)*.5+.31*cast;
   float2 b=x-(_Step2.xy+_Step3.xy)*.5+.31*cast;
   float2 stretch=.58*cast*rsqrt(.36+dot(cast,cast));
   float2 ac=a-stretch*dot(stretch,a),bc=b-stretch*dot(stretch,b);
   shadow+=.194*(exp2(-dot(ac,ac)*3.9)+exp2(-dot(bc,bc)*3.9));
   color*=1-.58*saturate(shadow);
   float edge=length(x);
   color*=1-.62*smoothstep(6.46,8.56,edge);
   float haze=smoothstep(2.5,11,edge);
   return half4(lerp(color,color*.66+float3(.015,.013,.012),haze),1);
 }
 ENDCG
 }
 UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
