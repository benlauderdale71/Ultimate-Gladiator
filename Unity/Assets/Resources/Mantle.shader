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
  void surf(Input i,inout SurfaceOutputStandard o){
      float2 st=i.st;
      float2 q=st*float2(.61,1);
      float edge=min(.61*min(st.x,1-st.x),1-st.y);
      float width=max(.0005,fwidth(edge));
      float band=1-smoothstep(.009,.009+width,abs(edge-.034));
      float cord=1-smoothstep(.002,.002+width,abs(abs(edge-.035)-.019));
      float repeatAlong=(edge==1-st.y?q.x:q.y)*24;
      float embroidery=band*(1-smoothstep(.28,.47,abs(frac(repeatAlong)-.5)));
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
          float2 sett=abs(frac(q*6.5)-.5);
          dye=lerp(float3(.012,.05,.055),float3(.185,.024,.012),.5*(step(.27,sett.x)+step(.27,sett.y)));
          trim=.57*step(min(sett.x,sett.y),.022)+.26*cord;
      }
      float fine=1-smoothstep(.0008,.0035,length(fwidth(q)));
      float weave=sin(q.x*1550+sin(q.y*711))*sin(q.y*2010);
      float nap=sin(q.x*171+sin(q.y*47))*sin(q.y*263);
      float gathered=sin(26*st.x+st.y*1.5);
      o.Albedo=lerp(dye,yarn,trim)*(.82+.18*gathered+.081*nap+.12*fine*weave)*lerp(.53,1,smoothstep(.05,.37,st.y));
      o.Normal=half3(0,0,i.facing>0?1:-1);
      o.Metallic=.23*trim;
      o.Smoothness=.24+.32*trim+.07*fine*weave;
      o.Emission=o.Albedo*.12;
      o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
