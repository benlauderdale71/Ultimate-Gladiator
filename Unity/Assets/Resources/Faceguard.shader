Shader "Gladiators/Faceguard" {
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Pass {
   Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   struct LensPixel { float4 p:SV_POSITION; float2 uv:TEXCOORD0; float3 n:TEXCOORD1; float3 v:TEXCOORD2; };
   LensPixel vert(appdata_base a){
       LensPixel o;
       o.p=UnityObjectToClipPos(a.vertex);o.uv=a.texcoord.xy;
       o.n=UnityObjectToWorldNormal(a.normal);
       o.v=UnityWorldSpaceViewDir(mul(unity_ObjectToWorld,a.vertex).xyz);
       return o;
   }
   half4 frag(LensPixel i):SV_Target {
       float3 n=normalize(i.n);
       float3 v=unity_OrthoParams.w>.5?UNITY_MATRIX_V[2].xyz:normalize(i.v);
       float3 ref=reflect(-v,n);
       float side=saturate(1-abs(dot(n,v)));
       float glaze=side*side*side;
       float2 d=min(i.uv,1-i.uv)*float2(222,154);
       float edge=min(d.x,d.y);
       float pixel=clamp(fwidth(edge),.11,2.5);
       float trim=1-smoothstep(3.8-pixel,3.8+pixel,edge);
       float polish=exp2(-2*(edge-2.1)*(edge-2.1))*(1-smoothstep(.7,3,pixel));
       float sky=smoothstep(.04,.48,ref.y);
       float strip=exp2(-126*pow(abs(ref.y+.29*ref.x-.38),2));
       float3 color=lerp(float3(.023,.029,.038),float3(.107,.132,.172),sky);
       color+=float3(.23,.26,.31)*strip*(.24+.72*glaze);
       color=lerp(color,float3(.019,.022,.027)+(.039+.14*polish)*(.37+sky),trim);
       return half4(color,lerp(.178+.43*glaze+.17*strip,.91,trim));
   }
   ENDCG
  }
 }
}
