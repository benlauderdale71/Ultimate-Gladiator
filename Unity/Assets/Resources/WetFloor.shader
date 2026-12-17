Shader "Gladiators/WetFloor" {
 Properties { _MainTex("Camera",2D)="white"{} }
 SubShader {
 Pass {
 ZTest Always ZWrite Off Cull Off
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _ArenaTime,_Venue,_Line;
 float4 _MainTex_TexelSize;
 float4 _Ground;
 half4 frag(v2f_img i):SV_Target {
    float2 uv=i.uv;
    half4 c=tex2D(_MainTex,uv);
    float y=uv.y;
    #if UNITY_UV_STARTS_AT_TOP
    if(_MainTex_TexelSize.y<0)y=1-y;
    #endif
    float h=_Line-y;
    if(h<=0)return c;
    float ripple=sin(y*906+_ArenaTime*2)*sin(uv.x*339+y*57+_ArenaTime*.8);
    float2 sampleUV=float2(uv.x+.009*ripple,_Line+h*1.8+.006*ripple);
    #if UNITY_UV_STARTS_AT_TOP
    if(_MainTex_TexelSize.y<0)sampleUV.y=1-sampleUV.y;
    #endif
    half3 reflection=tex2D(_MainTex,sampleUV).rgb;
    reflection+=tex2D(_MainTex,sampleUV+float2(.003,.008)).rgb;
    reflection+=tex2D(_MainTex,sampleUV-float2(.003,.008)).rgb;
    float wet=abs(_Venue-1)<.5?.32:abs(_Venue-2)<.5?.17:_Venue<.5?.095:0;
    float falloff=1-smoothstep(.015,.245,h);
    c.rgb=lerp(c.rgb,reflection/3,wet*falloff*(.87+.13*ripple));
    float2 delta=(uv.x-_Ground.xy+h*.63)/(.031+h*.076);
    float2 projected=saturate(1-abs(delta))*_Ground.zw;
    c.rgb*=1-.52*falloff*max(projected.x,projected.y);
    return c;
 }
 ENDCG
 }
 }
}
