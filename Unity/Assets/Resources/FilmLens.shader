Shader "Gladiators/FilmLens" {
 Properties { _MainTex("Frame",2D)="white"{} }
 SubShader { Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma editor_sync_compilation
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
   // Size the aperture at 2160 lines. A close foreground weapon cannot
   // leak into a distant wall or bring an out-of-focus halo over the eyes.
   float3 s=tex2D(_MainTex,uv).rgb;
   float pixels=radius*clamp(_MainTex_TexelSize.w/2160,.24,1.65);
   [branch] if(pixels>.36){
      float3 sum=s*1.35;
      float weight=1.35;
      float2 delta=abs(_MainTex_TexelSize.xy)*pixels;
      float2 depthStep=delta;
      #if UNITY_UV_STARTS_AT_TOP
      if(_MainTex_TexelSize.y<0)depthStep.y=-depthStep.y;
      #endif
      [unroll]for(int j=0;j<12;j++){
         float a=j*2.39996;
         float2 tap=float2(cos(a),sin(a))*sqrt((j+.5)/12);
         float neighbor=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(d+depthStep*tap,0,0)));
         float distance=abs(z-neighbor)/max(.23,min(z,neighbor));
         float keep=1-smoothstep(.054,.26,distance);
         sum+=keep*tex2Dlod(_MainTex,float4(uv+delta*tap,0,0)).rgb;
         weight+=keep;
      }
      s=lerp(s,sum/weight,smoothstep(.36,1.1,pixels));
   }
   // Atmospheric separation past the combat plane. Reduce the effect on
   // open sky pixels whose depth is only the camera far plane.
   s=lerp(s,float3(.20,.22,.26),farSide*.079*(1-.73*step(18,z)));
   float l=dot(s,float3(.2126,.7152,.0722));
   s=lerp(l.xxx,s,.94)*lerp(float3(.93,1,1.06),float3(1.055,1.002,.96),smoothstep(.035,.6,l));
   float2 v=uv-.5;
   s*= _Grade.y;
   s=max(0,s-.0014);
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
