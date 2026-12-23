Shader "Gladiators/Woven mantle" {
 Properties { _Role("Fighter",Float)=0 }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Cull Off
  CGPROGRAM
  #pragma target 3.0
  #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
  float _Role;
  struct Input { float2 st; float facing:VFACE; };
  void vert(inout appdata_full v,out Input o){
      UNITY_INITIALIZE_OUTPUT(Input,o);
      o.st=v.texcoord.xy;
  }
  // Analytic box coverage for a repeating thread or stripe. Large pixel footprints
  // converge to the thread's true area rather than flickering between on/off samples.
  float ThreadIntegral(float t,float halfWidth){
      return floor(t)*(2*halfWidth)+clamp(frac(t)-(.5-halfWidth),0,2*halfWidth);
  }
  float ThreadCoverage(float t,float halfWidth,float footprint){
      float w=max(.001,footprint);
      return saturate((ThreadIntegral(t+.5*w,halfWidth)-ThreadIntegral(t-.5*w,halfWidth))/w);
  }
  void surf(Input i,inout SurfaceOutputStandard o){
      float2 st=i.st;
      float2 q=st*float2(.61,1);
      float edge=min(.61*min(st.x,1-st.x),1-st.y);
      float width=max(.0005,fwidth(edge));
      float band=1-smoothstep(.009,.009+width,abs(edge-.034));
      float cord=1-smoothstep(.002,.002+width,abs(abs(edge-.035)-.019));
      // Evaluate both unwrapped axes first; blend their motifs at the hem corners.
      float2 pixel=fwidth(q);
      float sideEdge=.61*min(st.x,1-st.x);
      float hemMix=smoothstep(-width,width,sideEdge-(1-st.y));
      float hemThread=ThreadCoverage(q.x*24,.375,pixel.x*24);
      float sideThread=ThreadCoverage(q.y*24,.375,pixel.y*24);
      float embroidery=band*lerp(sideThread,hemThread,hemMix);
      float trim=saturate(.42*band+.58*embroidery+cord);
      float3 dye=float3(.34,.008,.012);
      float3 yarn=float3(.82,.44,.09);
      if(_Role==5){
          dye=float3(.16,.012,.015);
          yarn=float3(.73,.61,.42);
      }
      if(_Role==9)dye=float3(.054,.014,.16);
      if(_Role==12)dye=float3(.006,.104,.116);
      if(_Role==13){
          float2 sett=q*6.5;
          float2 broad=float2(1-ThreadCoverage(sett.x,.27,pixel.x*6.5),1-ThreadCoverage(sett.y,.27,pixel.y*6.5));
          float2 thin=float2(ThreadCoverage(sett.x,.022,pixel.x*6.5),ThreadCoverage(sett.y,.022,pixel.y*6.5));
          dye=lerp(float3(.012,.05,.055),float3(.185,.024,.012),.5*(broad.x+broad.y));
          trim=.57*(thin.x+thin.y-thin.x*thin.y)+.26*cord;
      }
      // Fade unresolved high frequencies before they become moving moire patterns.
      float fine=1-smoothstep(1.2,3.141593,dot(pixel,float2(1550,2721)));
      float medium=1-smoothstep(1.2,3.141593,dot(pixel,float2(171,310)));
      float weave=sin(q.x*1550+sin(q.y*711))*sin(q.y*2010);
      float nap=sin(q.x*171+sin(q.y*47))*sin(q.y*263)*medium;
      float gathered=sin(26*st.x+st.y*1.5);
      o.Albedo=lerp(dye,yarn,trim)*(.82+.18*gathered+.081*nap+.12*fine*weave)*lerp(.53,1,smoothstep(.05,.37,st.y));
      o.Normal=half3(0,0,i.facing>0?1:-1);
      o.Metallic=.23*trim;
      o.Smoothness=.24+.32*trim+.07*fine*weave;
      // Wool diffusely reflects light; only retain a faint fill for dark folds.
      o.Emission=o.Albedo*.04;
      o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
