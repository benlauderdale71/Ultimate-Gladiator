Shader "Gladiators/Guardian" {
 Properties { _MainTex("Bronze",2D)="white"{} _Bump("Relief",2D)="gray"{} _Rough("Roughness",2D)="gray"{} }
 SubShader {
  Cull Off
  CGPROGRAM
  #pragma editor_sync_compilation
  #pragma surface surf Standard fullforwardshadows addshadow
  #pragma target 4.0
  sampler2D _MainTex,_Bump,_Rough;
  float4 _Bump_TexelSize;
  struct Input {float2 uv_MainTex; float4 color:COLOR;};
  void surf(Input i,inout SurfaceOutputStandard o){
    float2 uv=i.uv_MainTex;
    float2 t=_Bump_TexelSize.xy;
    // Centered relief gradients avoid one-sided highlight bias across mirrored guardians.
    half dx=tex2D(_Bump,uv-float2(t.x,0)).r-tex2D(_Bump,uv+float2(t.x,0)).r;
    half dy=tex2D(_Bump,uv-float2(0,t.y)).r-tex2D(_Bump,uv+float2(0,t.y)).r;
    o.Normal=normalize(half3(dx*1.5h,dy*1.5h,1));
    // Keep the bronze's painted colour separate from the baked cast/shadow mask.
    // The old shader multiplied base colour by this mask and then applied it again as AO.
    half cast=saturate(i.color.r);
    half rough=saturate(tex2D(_Rough,uv).r);
    o.Albedo=tex2D(_MainTex,uv).rgb;
    o.Metallic=.72;
    // No perfectly polished patches from bright highlights in weathered bronze.
    o.Smoothness=lerp(.88h,.22h,rough);
    o.Occlusion=lerp(.18h,1.0h,cast);
    o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
