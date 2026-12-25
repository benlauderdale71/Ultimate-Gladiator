Shader "Gladiators/Woven mantle" {
 Properties {
 _Chasing("Detail maps",2DArray)=""{}

    _Loom("Material scans",2DArray)="" {}
 _Role("Fighter",Float)=0 }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Cull Off
  CGPROGRAM
  #pragma editor_sync_compilation
 UNITY_DECLARE_TEX2DARRAY(_Chasing);
  #pragma target 4.0
  UNITY_DECLARE_TEX2DARRAY(_Loom);
  #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
  #include "Artisan.cginc"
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
  sampler2D _StudioTwillN,_StudioTwill,_StudioLinen;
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
      float repeatAlong=(sideEdge>1-st.y?q.x:q.y)*24;
      float hemThread=ThreadCoverage(q.x*24,.375,pixel.x*24);
      float sideThread=ThreadCoverage(q.y*24,.375,pixel.y*24);
      float embroidery=band*lerp(sideThread,hemThread,hemMix);
      float trim=saturate(.42*band+.58*embroidery+cord);
      float3 dye=float3(.153,.016,.014);
      float3 yarn=float3(.82,.44,.09);
      if(_Role==0){
          // Continuous woven key with a second narrow running stitch.
          float2 key=float2(frac(repeatAlong*.93),saturate((edge-.024)/.020));
          float fuzz=.03+min(.25,width*36);
          float rail=1-smoothstep(.065,.065+fuzz,min(min(abs(key.y-.85),abs(key.y-.15)),abs(key.x-.11)));
          float turn=(1-smoothstep(.066,.066+fuzz,abs(key.x-.79)))*smoothstep(.38,.54,key.y);
          float arm=(1-smoothstep(.057,.057+fuzz,abs(key.y-.485)))*smoothstep(.30,.43,key.x)*(1-smoothstep(.77,.87,key.x));
          trim=saturate(band*(.11+.77*max(rail,max(turn,arm)))+.83*cord);
          dye=float3(.181,.008,.012);
          yarn=float3(.494,.265,.074);
      }
      if(_Role==5){
          dye=float3(.16,.012,.015);
          yarn=float3(.73,.61,.42);
      }
      if(_Role==9)dye=float3(.035,.049,.078);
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
      float twill=fine*sin(dot(q,float2(1260,-975))+.7*weave);
      float braid=trim*sin(repeatAlong*25)*saturate(1-width*211);
      o.Albedo*=1+.10*twill+.18*braid;
      o.Normal=normalize(half3(.095*twill+.17*braid,.068*nap-.097*braid,i.facing>0?1:-1));
      o.Metallic=.23*trim;
      o.Smoothness=.24+.32*trim+.07*fine*weave;
      o.Emission=o.Albedo*.024;
      float4 cloth=UNITY_SAMPLE_TEX2DARRAY(_Loom,float3(q*float2(1.87,2.04),_Role==9||_Role==12?5:1));
      float4 napMap=UNITY_SAMPLE_TEX2DARRAY(_Loom,float3(q*.77,0));
      o.Albedo*=.78+1.35*(cloth.b-.5)+.52*(napMap.b-.5);
      o.Normal=normalize(o.Normal+float3(.83*(cloth.rg-.5)+.32*(napMap.rg-.5),0));
      o.Smoothness=lerp(.24+.21*(.5-cloth.a),.38,trim);
      float4 wool=UNITY_SAMPLE_TEX2DARRAY(_Chasing,float3(q*1.63,3))-.5;
      float seam=1-smoothstep(.00065,.00155+width,abs(edge-.006));
      float pick=smoothstep(-.35,.2,sin(repeatAlong*57));
      o.Albedo*=clamp(1+wool.b*.95,.71,1.2);
      o.Albedo=lerp(o.Albedo,yarn,.32*seam*pick*fine);
      if(_Role==0){
          float roll=sin(q.x*114-6*q.y+3*sin(7*q.y+4*q.x)+2*napMap.b);
          float tension=sin(124*q.y+16*sin(q.x*10+q.y*4)+13*q.x);
          float wear=smoothstep(.79,.99,st.y)*saturate(.38+napMap.b-.8*cloth.a);
          o.Albedo*=1+.075*roll+.046*tension+.042*nap;
          o.Albedo=lerp(o.Albedo,float3(.107,.052,.022),wear*.58);
          o.Normal=normalize(o.Normal+float3(.105*roll,.051*tension+.11*trim,0));
      }
      o.Normal=normalize(o.Normal+float3(.64*wool.rg,0));
      o.Smoothness=saturate(o.Smoothness-.31*wool.a);
      float2 fibreN=tex2D(_StudioTwillN,q*2.9).rg*2-1;
      float3 fabricColor=lerp(tex2D(_StudioTwill,q*2.9).rgb,tex2D(_StudioLinen,q*3.6).rgb,trim);
      o.Albedo*=.77+.45*fabricColor;
      o.Normal=normalize(o.Normal+float3(.36*fibreN,0));
      // Unfold the hem and side bands separately. A loom border can turn
      // a corner without mirroring in screen space as the cape billows.
      float3 sideLace=ArtisanBraid(q.y,sideEdge-.071,.037,max(pixel.y,width));
      float3 footLace=ArtisanBraid(q.x,(1-st.y)-.071,.037,max(pixel.x,width));
      float3 knot=lerp(sideLace,footLace,hemMix);
      float brocade=_Role==9||_Role==12?1:_Role==13?.12:.55;
      float ingrained=brocade*smoothstep(.084,.175,st.y)*saturate(.85+.37*wool.a);
      float3 tinted=lerp(dye*1.34,yarn,.73)*(.92+.12*knot.y+.18*nap);
      o.Albedo=lerp(o.Albedo*(1-.24*knot.z*ingrained),tinted,knot.x*ingrained);
      float2 direction=lerp(float2(sign(.5-st.x),0),float2(0,-1),hemMix);
      o.Normal=normalize(o.Normal+float3(direction*(.18*knot.y*ingrained),0));
      o.Smoothness=saturate(o.Smoothness+.128*ingrained*knot.x);
      o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
