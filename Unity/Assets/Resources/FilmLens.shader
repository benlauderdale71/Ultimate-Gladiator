Shader "Gladiators/FilmLens" {
 Properties { _MainTex("Frame",2D)="white"{} }
 SubShader { Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment grade
 #pragma target 4.0
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
 float4 _MainTex_TexelSize;
 float4 _Lens, _Grade;
 half4 grade(v2f_img i):SV_Target {
   float2 uv=i.uv,d=uv;
   #if UNITY_UV_STARTS_AT_TOP
   if(_MainTex_TexelSize.y<0)d.y=1-d.y;
   #endif
   float z=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,d));
   float radius=saturate((abs(z-_Lens.x)-_Lens.y)/max(z,.35))*_Lens.z;
   float farSide=smoothstep(5,12,z);
   float3 s=tex2D(_MainTex,uv).rgb*2;
   float2 delta=abs(_MainTex_TexelSize.xy)*radius;
   [unroll]for(int j=0;j<8;j++){
      float a=j*2.39996;
      s+=tex2D(_MainTex,uv+delta*float2(cos(a),sin(a))*sqrt((j+1)*.125)).rgb;
   }
   s*=.1;
   // Atmospheric separation past the combat plane. Reduce the effect on
   // open sky pixels whose depth is only the camera far plane.
   s=lerp(s,float3(.20,.22,.26),farSide*.079*(1-.73*step(18,z)));
   float l=dot(s,float3(.2126,.7152,.0722));
   s=lerp(l.xxx,s,.94)*lerp(float3(.93,1,1.06),float3(1.055,1.002,.96),smoothstep(.035,.6,l));
   float2 v=uv-.5;
   s*= _Grade.y;
   s=max(0,s-.003);
   s=(s*1.19+.002)/(1+.29*s);
   s*= _Grade.x;
   s*=1-.40*dot(v,v);
   s*=smoothstep(0,.007,min(uv.y,1-uv.y)-_Lens.w);
   return half4(s,1);
 }
 ENDCG
 }
 }
}
