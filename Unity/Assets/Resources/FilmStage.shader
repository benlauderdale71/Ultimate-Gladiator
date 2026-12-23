Shader "Gladiators/FilmStage" {
 Properties { _MainTex ("Location",2D)="white"{} _Kind("Kind",Float)=0 }
 SubShader {
 Tags {"RenderType"="Opaque" "Queue"="Geometry+40"}
 Pass {
 Cull Off ZWrite On
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 4.0
 #include "UnityCG.cginc"
 sampler2D _MainTex,_StudioNoon,_StudioHideGrain;
 float _Kind,_Venue;
 float4 _Step0,_Step1,_Step2,_Step3;
 struct Pixel {float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float4 col:COLOR;};
 Pixel vert(appdata_full v){
   Pixel p;p.pos=UnityObjectToClipPos(v.vertex);p.world=mul(unity_ObjectToWorld,v.vertex).xyz;
   p.n=UnityObjectToWorldNormal(v.normal);p.uv=v.texcoord.xy;p.col=v.color;return p;
 }
 float shade(float2 x,float4 foot){
   float2 d=(x-foot.xy)*float2(3.8,6.7);
   return (exp2(-dot(d,d)*.43)*.45+exp2(-dot(d,d)*3)*.49)*foot.z;
 }
 float hash(float2 p){float3 x=frac(p.xyx*.1031);x+=dot(x,x.yzx+33.33);return frac((x.x+x.y)*x.z);}
 half4 frag(Pixel p):SV_Target{
   float3 dir=normalize(p.world-_WorldSpaceCameraPos);
   float2 skyUV=float2(atan2(dir.x,dir.z)*.159155+.5,acos(clamp(dir.y,-1,1))*.31831);
   float roman=step(2.5,_Venue)*(1-step(4.5,_Venue));
   if(_Kind<.5){
      // Distant cylindrical panorama anchored to the ring, independent of the dolly.
      float yaw=atan2(p.world.x,p.world.z);
      float2 loc=float2(1-abs(frac(.25+yaw*.26)*2-1),saturate(.154+p.world.y*.094));
      float3 color=tex2Dbias(_MainTex,float4(loc,0,1.3)).rgb;
      float3 sky=tex2D(_StudioNoon,skyUV).rgb;
      color=lerp(color,sky*sky,roman*smoothstep(2.4,6.3,p.world.y)*.84);
      return half4(color*.75+.009,1);
   }
   if(_Kind>1.5){
      float3 n=normalize(p.n);
      float3 light=tex2D(_StudioNoon,float2(.53,saturate(.5-.35*n.y))).rgb;
      float grain=hash(floor(p.world.xy*142+p.world.z*37));
      float3 stone=lerp(float3(.145,.092,.051),float3(.44,.314,.192),p.col.r);
      float sun=saturate(dot(n,normalize(float3(.57,.79,-.42))));
      float depth=length(p.world.xz);
      float exposed=1-smoothstep(8.55,9.24,depth);
      float2 wall=float2(atan2(p.world.x,p.world.z)*8.6,p.world.y);
      float mottling=tex2D(_StudioHideGrain,wall*.41).r;
      float stains=tex2D(_MainTex,float2(frac(wall.x*.116),.018+.103*frac(wall.y*.32))).r;
      float age=.49+.46*mottling+.64*stains+.14*grain;
      float bounce=smoothstep(.0,.53,p.world.y);
      float trim=smoothstep(1.80,1.86,p.world.y);
      stone=lerp(stone,stone*float3(.55,.32,.22),trim);
      return half4(stone*(.08+.23*light+.52*sun)*age*(.23+.77*exposed)*(.43+.57*bounce)+.009,1);
   }
   float2 x=p.world.xz;
   float2 uv=float2(1-abs(frac(x.x*.087+.25)*2-1),.021+.123*(1-abs(frac(x.y*.36)*2-1)));
   float3 color=tex2D(_MainTex,uv).rgb;
   float2 tile=x*float2(1.15,1.83);tile.x+=.5*fmod(floor(tile.y),2);
   float2 edge=abs(frac(tile)-.5);
   float seam=smoothstep(.48,.50,max(edge.x,edge.y));
   float grain=(hash(floor(x*380))-.5)*saturate(1-110*length(fwidth(x)));
   color*=.89+.19*hash(floor(tile))-.21*seam+.28*grain;
   float shadow=shade(x,_Step0)+shade(x,_Step1)+shade(x,_Step2)+shade(x,_Step3);
   float2 a=x-(_Step0.xy+_Step1.xy)*.5+float2(.33,-.21);
   float2 b=x-(_Step2.xy+_Step3.xy)*.5+float2(.33,-.21);
   shadow+=.57*(exp2(-dot(a,a)*3.4)+exp2(-dot(b,b)*3.4));
   color*=1-.94*saturate(shadow);
   color*=1-.64*roman*smoothstep(6.87,8.55,length(x));
   float wet=abs(_Venue-1)<.5?.18:.035;
   color+=wet*(1-saturate(shadow))*tex2D(_MainTex,float2(uv.x,.21+.45*abs(dir.y))).rgb;
   float fade=smoothstep(2.8,9,length(x));
   return half4(lerp(color,color*.48+float3(.026,.023,.023),fade),1);
 }
 ENDCG
 }
 }
}
