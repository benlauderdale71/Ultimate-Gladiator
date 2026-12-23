Shader "Gladiators/BootLeather" {
 SubShader {
  Tags { "RenderType"="Opaque" }
  Cull Off
  CGPROGRAM
  #pragma surface surf Hide noforwardadd addshadow vertex:vert
  half4 LightingHide(SurfaceOutput s,half3 lightDir,half3 viewDir,half atten){
    half key=saturate(dot(s.Normal,lightDir)*.78+.22);
    half3 sky=half3(.31,.35,.40)*(.75+.25*s.Normal.y);
    half3 lamp=lerp(half3(.88,.86,.81),_LightColor0.rgb,.50);
    half glint=pow(saturate(dot(normalize(lightDir+viewDir),s.Normal)),25);
    return half4(s.Albedo*(sky+lamp*key*atten)+glint*s.Gloss*key*atten*lamp,1);
  }
  #pragma target 4.0
  sampler2D _StudioHide,_StudioHideGrain; float _Hedeby;
  struct Input { float2 hideUV; float4 tint:COLOR; float3 rest; float2 pattern; };
  void vert(inout appdata_full v,out Input o){
    UNITY_INITIALIZE_OUTPUT(Input,o);
    o.hideUV=v.texcoord2.xy;o.rest=v.texcoord1.xyz;o.pattern=v.texcoord.xy;o.tint=v.color;
  }
  float pore(float3 p){
    float3 a=frac(floor(p)*float3(.1031,.103,.0973));
    a+=dot(a,a.yzx+33.33);
    return frac((a.x+a.y)*a.z);
  }
  void surf(Input i,inout SurfaceOutput o){
    float3 p=i.rest;
    float px=length(fwidth(p));
    float fine=1-smoothstep(.001,.005,px);
    float type=i.tint.a*255;
    float grain=(pore(p*290)-.5)*fine+.5*(pore(p*110)-.5);
    float welt=saturate(1-abs(type-1));
    float seam=welt*smoothstep(-.28,.45,sin((p.z+abs(p.x)*.71)*740))*fine;
    float tread=1-smoothstep(.1,.7,type);
    float lug=tread*smoothstep(.25,.56,sin(346*p.z+92*abs(p.x)))*smoothstep(.002,.006,p.y);
    float crease=sin(245*p.y+12*sin(p.z*36)+grain)*smoothstep(.071,.126,p.y);
    o.Albedo=GammaToLinearSpace(i.tint.rgb)*(.84+.29*grain+.074*crease-.33*lug)+seam*float3(.16,.12,.071);
    float wear=smoothstep(.017,.039,p.y)*(1-smoothstep(.039,.068,p.y));
    o.Albedo*=.79+.22*smoothstep(.002,.046,p.y)+.22*wear;
    // The toe cap curves around the vamp. Saddle stitching follows the
    // cap and the heel counter instead of stretching with the rig.
    float across=abs(i.pattern.x),s=i.pattern.y;
    float toe=(s-.754)*.28+across*across*4.0;
    float heel=(s-.261)*.28+.28*(p.y-.054);
    float join=min(abs(toe),abs(heel));
    float w=max(.00068,px*.6);
    float panel=saturate(1-abs(type-2))*(1-smoothstep(.063,.101,p.y));
    float lip=1-smoothstep(.0003,w+.0011,join);
    float stitches=(1-smoothstep(.0003,.0007+w,abs(join-.0036)))*
       smoothstep(-.22,.18,sin((p.y+across)*850))*fine;
    float rubber=smoothstep(-.002,.002,toe)+1-smoothstep(-.002,.002,heel);
    float wrinkle=sin(411*toe+5*sin(across*62))*exp(-abs(toe+.027)*45)*fine;
    o.Albedo*=1+panel*(-.17*rubber-.41*lip+.2*wrinkle);
    o.Albedo+=float3(.088,.074,.053)*panel*stitches;
    o.Gloss=.025-.021*tread+.013*welt-.008*grain;
    if(_Hedeby>.5){
       float3 leather=tex2D(_StudioHide,i.hideUV).rgb;
       float2 creaseN=tex2D(_StudioHideGrain,i.hideUV).rg*2-1;
       // Oil-darkened leather. Keep the dye from the fitted shoe
       // instead of substituting the bright scan at the entire toe.
       float3 pigment=GammaToLinearSpace(leather);
       float value=dot(pigment,float3(.21,.72,.07));
       float3 hide=lerp(o.Albedo,pigment*float3(.39,.47,.53),.46);
       o.Albedo=lerp(o.Albedo*.76,hide*(.75+.18*grain+.26*value),panel);
       o.Albedo*=lerp(float3(.54,.51,.48),float3(.84,.92,.99),smoothstep(.01,.067,p.y));
       o.Albedo*=1+.22*creaseN.x-.11*creaseN.y;
       o.Gloss=.067-.039*tread+.029*creaseN.y;
    }
    o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
