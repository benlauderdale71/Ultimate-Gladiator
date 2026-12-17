Shader "Gladiators/Guardian" {
 Properties { _MainTex("Bronze",2D)="white"{} _Bump("Relief",2D)="gray"{} _Rough("Roughness",2D)="gray"{} }
 SubShader {
  Cull Off
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows addshadow
  #pragma target 4.0
  sampler2D _MainTex,_Bump,_Rough;
  float4 _Bump_TexelSize;
  struct Input {float2 uv_MainTex; float4 color:COLOR;};
  void surf(Input i,inout SurfaceOutputStandard o){
    float2 uv=i.uv_MainTex;
    float2 t=_Bump_TexelSize.xy;
    half h=tex2D(_Bump,uv).r;
    o.Normal=normalize(half3((h-tex2D(_Bump,uv+float2(t.x,0)).r)*3,(h-tex2D(_Bump,uv+float2(0,t.y)).r)*3,1));
    o.Albedo=tex2D(_MainTex,uv).rgb*lerp(.32,1,i.color.r);
    o.Metallic=.72;
    o.Smoothness=1-.78*tex2D(_Rough,uv).r;
    o.Occlusion=i.color.r;
    o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
