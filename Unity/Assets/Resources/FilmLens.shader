Shader "Gladiators/FilmLens" {
 Properties { _MainTex("Frame",2D)="white"{} }
 SubShader { Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma editor_sync_compilation
 #pragma vertex vert_img
 #pragma fragment grade
 #pragma target 4.0
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
 float4 _MainTex_TexelSize;
 float4 _Lens, _Grade;
 half4 grade(v2f_img i):SV_Target {
   float2 uv=i.uv,d=uv;
   // In live cinema the letterbox is fully opaque. Offline full-height
   // studies use zero matte, so all their source lines remain visible.
   float border=min(uv.y,1-uv.y)-_Lens.w;
   [branch] if(border<=0)return half4(0,0,0,1);
   #if UNITY_UV_STARTS_AT_TOP
   if(_MainTex_TexelSize.y<0)d.y=1-d.y;
   #endif
   float z=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,d));
   float radius=saturate((abs(z-_Lens.x)-_Lens.y)/max(z,.35))*_Lens.z;
   float farSide=smoothstep(5,12,z);
   // Size the aperture at 2160 lines. A close foreground weapon cannot
   // leak into a distant wall or bring an out-of-focus halo over the eyes.
   float3 s=tex2Dlod(_MainTex,float4(uv,0,0)).rgb;
   float pixels=radius*clamp(_MainTex_TexelSize.w/2160,.24,1.65);
   [branch] if(pixels>.36){
      float3 sum=s;
      float2 delta=abs(_MainTex_TexelSize.xy)*pixels;
      float2 depthStep=delta;
      #if UNITY_UV_STARTS_AT_TOP
      if(_MainTex_TexelSize.y<0)depthStep.y=-depthStep.y;
      #endif
      // A one-pixel circle spans four bilinear quadrants. Use their
      // centroids for the transition out of focus. Fade back to the
      // entire 12-point disc before distinct bokeh can resolve.
      [branch] if(pixels<1.45){
         float3 small=s*.45;
         float smallWeight=.45;
         [unroll]for(int q=0;q<4;q++){
            float2 dir=float2((q&1)?1:-1,(q&2)?1:-1)*.472;
            float other=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(d+depthStep*dir,0,0)));
            float keep=1-smoothstep(.054,.26,abs(z-other)/max(.23,min(z,other)));
            small+=keep*tex2Dlod(_MainTex,float4(uv+delta*dir,0,0)).rgb;
            smallWeight+=keep;
         }
         sum=small/smallWeight;
      }
      [branch] if(pixels>1.23){
        float3 disc=s*1.35;
        float discWeight=1.35;
        // The outside ring is only resolved at large apertures. The
        // remaining taps grow continuously out of the inner disc. Keep
        // full depth rejection at silhouettes in both cases.
        float outer=smoothstep(3.4,5.6,pixels);
        float scale=rsqrt(7+5*outer);
        [unroll]for(int j=0;j<12;j++){
         [branch] if(j>=7 && outer<=0)continue;
         float a=j*2.39996;
         float2 tap=float2(cos(a),sin(a))*(sqrt(j+.5)*scale);
         float neighbor=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(d+depthStep*tap,0,0)));
         float distance=abs(z-neighbor)/max(.23,min(z,neighbor));
         float keep=(1-smoothstep(.054,.26,distance))*(j<7?1:outer);
         disc+=keep*tex2Dlod(_MainTex,float4(uv+delta*tap,0,0)).rgb;
         discWeight+=keep;
        }
        sum=lerp(sum,disc/discWeight,smoothstep(1.23,1.45,pixels));
      }
      s=lerp(s,sum,smoothstep(.36,1.1,pixels));
   }
   // Atmospheric separation past the combat plane. Reduce the effect on
   // open sky pixels whose depth is only the camera far plane.
   s=lerp(s,float3(.20,.22,.26),farSide*.079*(1-.73*step(18,z)));
   float l=dot(s,float3(.2126,.7152,.0722));
   // Keep shadow colour in the floor and armour. Compress bright
   // highlights by luminance so reflected fire stays warm.
   float middle=smoothstep(.027,.46,l);
   s=lerp(l.xxx,s,.90+.06*middle)*lerp(float3(.921,.995,1.071),float3(1.052,1.006,.957),middle);
   s*=lerp(.928,1.049,middle);
   s/=1+.13*max(0,l-.49);
   float2 v=uv-.5;
   s*= _Grade.y;
   s=max(0,s-.0014);
   s=(s*1.19+.002)/(1+.29*s);
   s*= _Grade.x;
   s*=1-.40*dot(v,v);
   s*=smoothstep(0,.007,border);
   return half4(s,1);
 }
 ENDCG
 }
 }
}
