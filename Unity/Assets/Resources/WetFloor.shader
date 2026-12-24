Shader "Gladiators/WetFloor" {
 Properties { _MainTex("Camera",2D)="white"{} }
 SubShader {
 Pass {
 ZTest Always ZWrite Off Cull Off
 CGPROGRAM
 #pragma editor_sync_compilation
 #pragma target 3.0
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _ArenaTime,_Venue,_Line;
 float4 _MainTex_TexelSize;
 float4 _Ground,_View;
 // A screen-space mirror has no information beyond the camera image.
 // Keep the taps a half texel inside the source, and fade the contribution
 // before approaching an unavailable edge rather than stretching edge pixels.
 float ReflectionFootprint(float2 p, float2 extent) {
    float2 safeDistance=min(p,1-p)-extent;
    return smoothstep(0,.045,min(safeDistance.x,safeDistance.y));
 }
 half3 MirrorSample(float2 p,float2 margin) {
    p=clamp(p,margin,1-margin);
    #if UNITY_UV_STARTS_AT_TOP
    if(_MainTex_TexelSize.y<0)p.y=1-p.y;
    #endif
    return tex2D(_MainTex,p).rgb;
 }
 half4 frag(v2f_img i):SV_Target {
    float2 uv=i.uv;
    half4 c=tex2D(_MainTex,uv);
    float y=uv.y;
    #if UNITY_UV_STARTS_AT_TOP
    if(_MainTex_TexelSize.y<0)y=1-y;
    #endif
    float h=_Line-y;
    if(h<=0)return c;
    float2 world=_View.xy+(float2(uv.x,y)-.5)*_View.zw;
    float ripple=sin(world.y*270+_ArenaTime*2)*sin(world.x*57+world.y*17+_ArenaTime*.8);
    // Rain rings spread on the boards in world units. Fade out at
    // cell boundaries and at the end of a drop's lifetime.
    float rain=(_Venue==1||_Venue==11)?1:0;
    float2 grid=world*float2(4.5,10.5);
    float2 seed=frac(sin(float2(dot(floor(grid),float2(18.3,63.7)),dot(floor(grid),float2(29.2,7.4))))*1571);
    float age=frac(_ArenaTime*1.47+seed.x);
    float2 offset=frac(grid)-.5-(seed.yx-.5)*.38;
    float wave=(length(offset)-.32*age)*23;
    float ring=rain*saturate(1-abs(wave))*age*(1-age)*4;
    // Surface effects fade into the contact line and are stable in world
    // units as the camera framing differs between landscape and portrait.
    float depth=h*_View.w;
    float contactFeather=smoothstep(0,.045,depth);
    float scatter=saturate(depth*3);
    float wet=abs(_Venue-1)<.5?.42:abs(_Venue-2)<.5?.265:_Venue<.5?.095:0;
    float falloff=1-smoothstep(.05,.815,depth);
    if(wet>0){
        float2 sampleUV=float2(uv.x+(.033*ripple*scatter+.017*ring)/_View.z,_Line+h*1.43+.015*ripple*scatter/_View.w);
        // Wet boards are relatively glossy; the icy/rain effects soften
        // reflected details progressively farther from the contact line.
        float roughness=abs(_Venue-2)<.5?1.32:abs(_Venue-1)<.5?1:.77;
        float2 margin=abs(_MainTex_TexelSize.xy)*.5;
        float2 blur=(.012+.06*scatter)*roughness/float2(_View.z,_View.w);
        blur=max(blur,2*margin);
        float safe=ReflectionFootprint(sampleUV,blur+margin);
        half3 reflection=.40*MirrorSample(sampleUV,margin);
        reflection+=.15*MirrorSample(sampleUV+float2(blur.x,0),margin);
        reflection+=.15*MirrorSample(sampleUV-float2(blur.x,0),margin);
        reflection+=.15*MirrorSample(sampleUV+float2(0,blur.y),margin);
        reflection+=.15*MirrorSample(sampleUV-float2(0,blur.y),margin);
        c.rgb=lerp(c.rgb,reflection,wet*falloff*contactFeather*safe*(.87+.13*ripple));
    }
    c.rgb+=ring*contactFeather*falloff*float3(.044,.062,.105);
    float2 delta=((uv.x-_Ground.xy)*_View.z+h*_View.w*1.1)/(.175+h*_View.w*.14);
    float2 projected=saturate(1-abs(delta))*_Ground.zw;
    c.rgb*=1-.52*contactFeather*falloff*max(projected.x,projected.y);
    return c;
 }
 ENDCG
 }
 }
}
