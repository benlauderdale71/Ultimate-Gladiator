Shader "Gladiators/Chased Metal" {
 Properties { _Stage("Scenery",Float)=0 _Blood("Stain",Float)=0 _Effort("Effort",Float)=0 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  Cull Off
  CGPROGRAM
  #pragma target 4.0
  #pragma surface surf Standard fullforwardshadows vertex:vert addshadow
  float _Stage,_Blood,_Effort;
  float _ArenaTime;
  struct Input { float4 tint; float3 finish; float3 local; };
  void vert(inout appdata_full v,out Input o){
   UNITY_INITIALIZE_OUTPUT(Input,o);
   o.tint=v.color; o.finish=v.texcoord.xyz; o.local=v.vertex.xyz;
   float3 p=v.vertex.xyz;
   float phase=p.x*10+p.y*7+_ArenaTime*2.75;
   if(_Stage>.5 && abs(o.finish.y-1)<.1){
    v.vertex.z-=o.finish.z*(.041*sin(phase)+.017*sin(phase*1.7+_ArenaTime));
    v.vertex.y+=o.finish.z*.008*cos(phase*2);
   }
   if(_Stage<.5){
    v.vertex.x+=sin(phase*1.43)*.008*o.finish.z;
    v.vertex.xyz+=v.normal*.0015*_Effort*(1-o.tint.a);
   }
  }
  void surf(Input i,inout SurfaceOutputStandard o){
   float3 c=i.tint.rgb*i.tint.rgb;
   float3 p=i.local;
   float wave=sin(p.x*265+p.y*37)*sin(p.z*244+p.y*179);
   float stain=(_Stage<.5)?smoothstep(.47,.77,_Blood+.21*wave+.28*sin(p.x*32+p.y*51)):0;
   o.Albedo=lerp(c*(1+.06*wave),half3(.16,.004,.002),stain);
   o.Metallic=i.tint.a*(1-stain);
   o.Smoothness=saturate(1-i.finish.x+wave*.05);
   o.Emission=c*.055;
   if(_Stage>.5 && i.finish.y>1.5)o.Emission+=c*(2+.7*sin(_ArenaTime*8+p.x*13));
   o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
