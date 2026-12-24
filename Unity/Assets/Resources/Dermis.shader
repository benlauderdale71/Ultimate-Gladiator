Shader "Gladiators/Exposed skin" {
 Properties { _MainTex("Registered skin",2D)="gray"{} _Loom("Surfaces",2DArray)=""{} }
 SubShader {
 Tags {"RenderType"="Opaque"}
 CGPROGRAM
 #pragma editor_sync_compilation
 #pragma target 4.0
 #pragma surface surf StandardSpecular fullforwardshadows addshadow vertex:vert
 UNITY_DECLARE_TEX2DARRAY(_Loom);
 sampler2D _MainTex,_SkinMap;
 float _Hit,_Stain;
 struct Input {float2 st;float2 chart;float3 viewDir;};
 void vert(inout appdata_full v,out Input o){
    UNITY_INITIALIZE_OUTPUT(Input,o);
    o.st=v.texcoord.xy;o.chart=v.texcoord1.xy;
 }
 void surf(Input i,inout SurfaceOutputStandardSpecular o){
    float2 q=i.chart;
    float2 uv=i.st;
    float3 pigment=tex2D(_MainTex,uv).rgb-.502;
    float2 pixel=1./2048.;
    float2 slope=float2(tex2D(_MainTex,uv-pixel*float2(1,0)).g-tex2D(_MainTex,uv+pixel*float2(1,0)).g,0);
    slope.y=tex2D(_MainTex,uv-pixel*float2(0,1)).g-tex2D(_MainTex,uv+pixel*float2(0,1)).g;
    float4 pore=tex2Dgrad(_SkinMap,(.02+.96*frac(q*4))*float2(.25,.5),ddx(q)*float2(1,2),ddy(q)*float2(1,2));
    float4 mottled=tex2D(_MainTex,uv+float2(.002,.004));
    float flexion=exp2(-100*pow(abs(q.y-.63),2));
    float armEdge=1-smoothstep(.81,.91,q.y);
    float joint=exp2(-320*pow(abs(q.y-.5714),2))*armEdge;
    float shade=lerp(.72,1,smoothstep(.01,.17,q.y))*(1-.32*smoothstep(1.59,1.85,q.y));
    float3 melanin=lerp(float3(.32,.129,.068),float3(.44,.216,.126),saturate(.45+1.8*(mottled.b-.5)));
    float3 skin=melanin*(1+1.21*pigment+.41*(pore.b-.5));
    // Fine changes in blood supply over contracting muscle and tendons.
    float resolved=1-smoothstep(.002,.007,length(fwidth(q)));
    float freckle=smoothstep(.102,.203,-pigment.g+.12*(pore.b-.5))*resolved;
    float2 vessel=abs(frac(float2(3*q.x+.13*sin(8*q.y)+.043*sin(27*q.y),7*q.x-1.4*q.y+.061*sin(q.y*23)))-.5);
    float trace=(1-smoothstep(.004,.032+fwidth(q.x),vessel.x))*smoothstep(.22,.36,q.y)*(1-smoothstep(.61,.86,q.y));
    trace+=.58*(1-smoothstep(.001,.025+fwidth(q.x),vessel.y))*smoothstep(.58,.72,q.y)*(1-smoothstep(.75,.93,q.y));
    skin*=float3(.691,.727,.736)*(1-freckle*float3(.19,.28,.29)-trace*float3(.111,.027,.047));
    float3 spatter=UNITY_SAMPLE_TEX2DARRAY(_Loom,float3(q*float2(2.77,4.93),2)).rgb-.5;
    float follicle=smoothstep(.13,.237,spatter.b)*resolved;
    skin*=1+.22*spatter.b-.11*follicle;
    slope+=.17*spatter.rg;
    slope.x+=.065*trace;
    float lowerLeg=1-smoothstep(.07,.19,abs(q.y-1.18));
    skin*=1-lowerLeg*float3(.05,.15,.15);
    skin*=1-flexion*float3(.025,.115,.135);
    // Warm the elbow and darken the contact under the leather bindings.
    skin*=1-joint*float3(.035,.105,.12);
    shade*=1-.22*smoothstep(.72,.805,q.y)*armEdge;
    // Fine follicle groups break up broad highlights. The kneecap and
    // contracting elbow carry shallow, uneven compression folds.
    float patella=exp2(-190*pow(abs(q.y-1.18),2));
    float seams=sin(472*q.y+4.1*sin(11*q.x)+2.76*spatter.b+.88*sin(35*q.x));
    float fine=1-smoothstep(.002,.008,fwidth(q.y));
    float furrow=smoothstep(.34,.97,seams)*(.23*joint+.106*patella)*fine;
    float speck=smoothstep(.628,.842,pore.b+.17*spatter.g);
    skin*=1-.13*furrow-.083*speck+.16*(mottled.r-.5);
    slope+=float2(.046*speck,.13*furrow);
    float clot=smoothstep(.59,.73,mottled.b+.1*pore.b)*saturate(_Stain*4);
    o.Albedo=lerp(skin*shade,float3(.102,.005,.002),clot);
    o.Occlusion=.48+.52*shade;
    float2 direction=.93*slope+lerp(.04,.32,resolved)*(pore.rg-.5);
    float2 variation=fwidth(direction);
    float width=min(.112,.28*dot(variation,variation));
    o.Normal=normalize(float3(direction,1));
    o.Specular=lerp(half3(.026,.023,.021),half3(.035,.032,.03),saturate(.41*patella+.55*flexion+clot));
    o.Smoothness=saturate(.36+.046*flexion+.052*patella-.09*furrow+.21*clot+.16*(pore.a-.5)-.11*pigment.g-width);
    float scatter=pow(1-saturate(dot(o.Normal,normalize(i.viewDir))),2);
    o.Emission=skin*(float3(.098,.035,.019)*scatter+.017)+_Hit*float3(.23,.054,.018);
    o.Alpha=1;
 }
 ENDCG
 }
 Fallback "Standard"
}
