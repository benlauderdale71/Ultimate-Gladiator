Shader "Gladiators/Sparks" {
 SubShader { Tags { "Queue"="Transparent+15" "RenderType"="Transparent" }
 Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 CGPROGRAM
 #pragma editor_sync_compilation
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct Out {float4 pos:SV_POSITION; float3 uv:TEXCOORD0; half4 tint:COLOR;};
 Out vert(appdata_full v){
    Out o; o.pos=UnityObjectToClipPos(v.vertex);o.tint=v.color;o.uv=v.texcoord.xyz;return o;
 }
 // Integral of a clamped linear edge ramp. Averaging over the pixel
 // footprint reduces hard-edged spark/particle shimmer without changing
 // their authored tint, softness, motion or quads.
 float EdgeIntegral(float x){
    float p=saturate(x);
    return .5*p*p+max(0,x-1);
 }
 half4 frag(Out i):SV_Target {
    float raw=1-dot(i.uv.xy,i.uv.xy);
    float r=saturate(raw);
    float span=clamp(6*fwidth(raw),.001,6);
    float a=6*raw;
    float sharp=saturate((EdgeIntegral(a+.5*span)-EdgeIntegral(a-.5*span))/span);
    half4 c=i.tint;c.a*=lerp(sharp,r*r,saturate(i.uv.z));return c;
 }
 ENDCG
 }
 }
}
