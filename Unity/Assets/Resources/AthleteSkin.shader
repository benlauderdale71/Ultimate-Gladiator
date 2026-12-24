Shader "Gladiators/Athlete" {
 Properties { _MainTex("Skin",2D)="white"{} _Loom("Surfaces",2DArray)=""{} }
 SubShader {
 Tags {"RenderType"="Opaque"}
 CGPROGRAM
 #pragma editor_sync_compilation
 #pragma target 4.0
 #pragma surface surf StandardSpecular fullforwardshadows addshadow vertex:vert
 UNITY_DECLARE_TEX2DARRAY(_Loom);
 sampler2D _MainTex,_SkinMap;
 float4 _MainTex_TexelSize;
 float _Hit,_Stain;
 struct Input {float2 uv_MainTex; float4 color:COLOR;float4 sculpt;};
 void vert(inout appdata_full v,out Input o){
    UNITY_INITIALIZE_OUTPUT(Input,o);
    o.sculpt=v.texcoord2;
 }
 void surf(Input i,inout SurfaceOutputStandardSpecular o){
    float2 uv=i.uv_MainTex;
    float2 dx=float2(_MainTex_TexelSize.x,0),dy=dx.yx;
    float3 albedo=tex2D(_MainTex,uv).rgb;
    float2 slopes=float2(tex2D(_MainTex,uv-dx).g-tex2D(_MainTex,uv+dx).g,
        tex2D(_MainTex,uv-dy).g-tex2D(_MainTex,uv+dy).g);
    float2 grain=uv*float2(5,10);
    float4 pore=tex2Dgrad(_SkinMap,(.02+.96*frac(grain*float2(4,2)))*float2(.25,.5),ddx(grain),ddy(grain));
    float3 breakup=UNITY_SAMPLE_TEX2DARRAY(_Loom,float3(uv*13,2)).rgb-.5;
    float3 skin=albedo*float3(.515,.400,.335)*(1+.32*(pore.b-.5)+.235*breakup.b);
    // Separate low-frequency sun exposure from epidermal detail.
    float4 tone=UNITY_SAMPLE_TEX2DARRAY(_Loom,float3(uv*3.7+float2(.12,.24),2))-.5;
    float resolution=1-smoothstep(.0008,.0038,length(fwidth(i.sculpt.xyz)));
    float fleck=smoothstep(.19,.33,breakup.b+.38*tone.a)*resolution;
    skin*=1+tone.b*float3(.32,.43,.49)-fleck*float3(.107,.153,.146);
    // Local coordinates run down the upper arm in metres. The two
    // arms carry different surface markings, independent of the UV seam.
    float3 p=i.sculpt.xyz;
    float pixel=max(.0001,length(fwidth(p)));
    float surface=smoothstep(.017,.042,p.x)*smoothstep(.071,.103,p.z)*(1-smoothstep(.187,.21,p.z));
    float strand=p.y-.024+.008*sin(p.z*34+i.sculpt.w)+.0017*sin(105*p.z)+.00045*tone.b;
    float vein=surface*(1-smoothstep(.0004,.0026+pixel,abs(strand)));
    skin*=1-vein*float3(.13,.044,.047);
    float span=saturate(1-abs((p.y+.013)/.034));
    float scarOffset=p.z-.114+.64*p.y+.0013*sin(196*p.y)+.0018*breakup.b;
    float ridge=surface*saturate(i.sculpt.w)*smoothstep(0,.34,span)
               *(1-smoothstep(.0002,.0005+.0013*span+pixel,abs(scarOffset)));
    skin*=1+ridge*float3(.16,.22,.26);
    slopes.x+=.056*ridge*sign(scarOffset)+.038*sign(strand)*vein;
    float stain=saturate(_Stain*1.4)*smoothstep(.1,.36,breakup.g);
    skin*=lerp(float3(1,1,1),float3(1.02,.85,.79),i.color.g);
    skin*=lerp(.21,1,i.color.r);
    float nail=smoothstep(.16,.76,i.color.b);
    float fold=4*i.color.b*(1-i.color.b);
    skin=lerp(skin,skin*float3(1.13,1.21,1.26),nail)*(1-.22*fold);
    o.Albedo=lerp(skin,skin*float3(.41,.072,.037),stain)*(1+_Hit);
    float2 detail=(pore.rg-.5)*.35+.083*breakup.rg;
    float2 slope=1.24*slopes+detail*lerp(.12,1,resolution);
    // Transfer unresolved relief into the microfacet width as the hand
    // moves away from the camera. Keep the nail plate separate from skin.
    float2 spread=fwidth(slope);
    float variance=min(.106,.34*dot(spread,spread));
    o.Normal=normalize(float3(slope,1));
    o.Specular=lerp(half3(.026,.023,.021),half3(.041,.038,.035),nail);
    o.Smoothness=saturate(.33+.12*pore.b+.07*breakup.b+.14*stain+.17*nail-.036*fold-variance);
    o.Occlusion=i.color.r*(.93+.07*pore.b);o.Alpha=1;
 }
 ENDCG
 }
 FallBack "Standard (Specular setup)"
}
