Shader "Gladiators/Sparks" {
 SubShader { Tags { "Queue"="Transparent+15" "RenderType"="Transparent" }
 Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct Out {float4 pos:SV_POSITION; float3 uv:TEXCOORD0; half4 tint:COLOR;};
 Out vert(appdata_full v){
    Out o; o.pos=UnityObjectToClipPos(v.vertex);o.tint=v.color;o.uv=v.texcoord.xyz;return o;
 }
 half4 frag(Out i):SV_Target {
    half r=saturate(1-dot(i.uv.xy,i.uv.xy));
    half4 c=i.tint;c.a*=lerp(saturate(r*6),r*r,i.uv.z);return c;
 }
 ENDCG
 }
 }
}
