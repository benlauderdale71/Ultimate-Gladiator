Shader "Gladiators/Chased Metal" {
 Properties { _Stage("Scenery",Float)=0 _Blood("Stain",Float)=0 _Effort("Effort",Float)=0 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  Cull Off
  CGPROGRAM
  #pragma editor_sync_compilation
  #pragma target 4.0
  #pragma surface surf Standard fullforwardshadows vertex:vert addshadow
  float _Stage,_Blood,_Effort;
  float _ArenaTime;
  struct Input { float4 tint; float3 finish; float3 local; float facing:VFACE; };
  void vert(inout appdata_full v,out Input o){
   UNITY_INITIALIZE_OUTPUT(Input,o);
   o.tint=v.color; o.finish=v.texcoord.xyz; o.local=v.vertex.xyz;
   float3 p=v.vertex.xyz;
   float phase=p.x*10+p.y*7+_ArenaTime*2.75;
   if(_Stage>.5 && abs(o.finish.y-1)<.1){
    float strength=o.finish.z;
    float phase2=phase*1.7+_ArenaTime;
    v.vertex.z-=strength*(.041*sin(phase)+.017*sin(phase2));
    v.vertex.y+=strength*.008*cos(phase*2);
    // Follow the same wave when lighting moving stage cloth. The old
    // normal stayed fixed while the banner bent. Use the local deformation
    // inverse transpose, treating the vertex's authored amplitude as local.
    float slopeY=-strength*.016*sin(phase*2);
    float slopeZ=-strength*(.041*cos(phase)+.0289*cos(phase2));
    float3 n=v.normal;
    float ny=(n.y-7*slopeZ*n.z)/(1+7*slopeY);
    float nx=n.x-10*slopeY*ny-10*slopeZ*n.z;
    v.normal=normalize(float3(nx,ny,n.z));
   }
   if(_Stage<.5){
    v.vertex.x+=sin(phase*1.43)*.008*o.finish.z;
    v.vertex.xyz+=v.normal*.0015*_Effort*(1-o.tint.a);
   }
  }
  void surf(Input i,inout SurfaceOutputStandard o){
   float3 c=i.tint.rgb*i.tint.rgb;
   float3 p=i.local;
   float phaseX=p.x*265+p.y*37;
   float phaseZ=p.z*244+p.y*179;
   float wave=sin(phaseX)*sin(phaseZ);
   // Screen footprint controls decorative grain on stage scenery only.
   // At distance the original unresolved pattern shimmered between values.
   if(_Stage>.5)
    wave*=1-smoothstep(1.2,3.141593,fwidth(phaseX)+fwidth(phaseZ));
   float stain=(_Stage<.5)?smoothstep(.47,.77,_Blood+.21*wave+.28*sin(p.x*32+p.y*51)):0;
   o.Albedo=lerp(c*(1+.06*wave),half3(.16,.004,.002),stain);
   o.Normal=half3(0,0,1);
   o.Metallic=i.tint.a*(1-stain);
   o.Smoothness=saturate(1-i.finish.x+wave*.05);
   // The animated-stage flag class is cloth, not exposed metal or a light source.
   // Keep authored metallic and smoothness on rigid props and classic fighters.
   if(_Stage>.5 && abs(i.finish.y-1)<.1){
    // The stage banner is double-sided. Its visible back must reflect
    // light from its own outward side, including the animated fold normal.
    o.Normal=half3(0,0,i.facing>0?1:-1);
    o.Metallic=0;
    o.Smoothness=clamp(o.Smoothness,.14,.48);
   }
   o.Emission=c*(_Stage>.5&&i.finish.y<=1.5?.025:.055);
   if(_Stage>.5 && i.finish.y>1.5)o.Emission+=c*(2+.7*sin(_ArenaTime*8+p.x*13));
   o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
