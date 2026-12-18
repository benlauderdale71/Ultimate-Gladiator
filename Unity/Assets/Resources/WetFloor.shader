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
 float4 _Ground,_View;
 half4 frag(v2f_img i):SV_Target {
    float2 uv=i.uv;
    half4 c=tex2D(_MainTex,uv);
    float y=uv.y;
    #if UNITY_UV_STARTS_AT_TOP
    if(_MainTex_TexelSize.y<0)y=1-y;
    #endif
    float h=_Line-y;
    if(h<=0)return c;
    float2 world=_View.xy+(float2(uv.x,y)-.5)*_View.zw;
    float ripple=sin(world.y*270+_ArenaTime*2)*sin(world.x*57+world.y*17+_ArenaTime*.8);
    float2 sampleUV=float2(uv.x+.046*ripple/_View.z,_Line+h*1.8+.019*ripple/_View.w);
    #if UNITY_UV_STARTS_AT_TOP
    if(_MainTex_TexelSize.y<0)sampleUV.y=1-sampleUV.y;
    #endif
    half3 reflection=tex2D(_MainTex,sampleUV).rgb;
    reflection+=tex2D(_MainTex,sampleUV+float2(.003,.008)).rgb;
    reflection+=tex2D(_MainTex,sampleUV-float2(.003,.008)).rgb;
    float wet=abs(_Venue-1)<.5?.32:abs(_Venue-2)<.5?.17:_Venue<.5?.095:0;
    float falloff=1-smoothstep(.05,.815,h*_View.w);
    c.rgb=lerp(c.rgb,reflection/3,wet*falloff*(.87+.13*ripple));
    float2 delta=((uv.x-_Ground.xy)*_View.z+h*_View.w*1.1)/(.175+h*_View.w*.14);
    float2 projected=saturate(1-abs(delta))*_Ground.zw;
    c.rgb*=1-.52*falloff*max(projected.x,projected.y);
    return c;
 }
 ENDCG
 }
 }
}
