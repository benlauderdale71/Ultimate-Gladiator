Shader "Gladiators/Spartan hands" {
 Properties { _MainTex("Registered skin",2D)="gray"{} }
 SubShader {
 Tags {"RenderType"="Opaque"}
 CGPROGRAM
 #pragma target 4.0
 #pragma surface surf StandardSpecular fullforwardshadows addshadow vertex:deform
 sampler2D _MainTex;
 float4 _Pose,_Condition;
 struct Input {float3 localPos;float3 axis;float4 features;};
 float bell(float x){return exp2(-1.442695*x*x);}
 float3 bend(float3 p){
    float s=_Pose.x, c=_Pose.y;
    float w=smoothstep(.011,.086,-p.z);
    float2 yz=p.yz;
    // Palm width turns toward the carpus while the four finger pads
    // keep contact with the cylindrical grip at the same positions.
    float2 v=normalize(lerp(float2(0,1),float2(s,c),w));
    p.y=dot(yz,v.yx);
    p.z=yz.y*v.y-yz.x*v.x*.78;
    float d=length(p.xz);
    float bore=(.01765-.00079*_Pose.w)*(1-_Condition.x);
    p.xz*=max(bore,d)/max(.000001,d);
    float tuck=1-.031*_Pose.w*(1-w)-.009*_Pose.z*(1-w);
    p.xz*=tuck;
    // Taper the hidden wrist root under the leather cuff.
    float cover=smoothstep(.085,.103,-yz.y);
    p.x*=1-.17*cover;
    float along=dot(p.yz,float2(s,c));
    p.yz=lerp(p.yz,along*float2(s,c),.26*cover);
    return p;
 }
 void deform(inout appdata_full v,out Input o){
    UNITY_INITIALIZE_OUTPUT(Input,o);
    float open=_Condition.x;
    float3 held=v.vertex.xyz;
    float3 p=lerp(held,v.texcoord1.xyz,open);
    v.normal=normalize(lerp(v.normal,v.texcoord2.xyz,open));
    float3 t=normalize(cross(v.normal,abs(v.normal.y)>.92?float3(1,0,0):float3(0,1,0)));
    float3 b=cross(v.normal,t);
    float3 q=bend(p),du=bend(p+.00035*t)-q,dv=bend(p+.00035*b)-q;
    v.normal=normalize(cross(du,dv));
    v.tangent=float4(normalize(du),1);
    v.vertex.xyz=q;
    o.localPos=held*1000;o.axis=abs(v.normal);o.features=v.color;
 }
 void surf(Input i,inout SurfaceOutputStandardSpecular o){
    float3 p=i.localPos;float4 f=i.features;
    float3 w=pow(abs(i.axis),4);w/=max(.001,w.x+w.y+w.z);
    float3 k=p*.00191;
    float3 skin=tex2D(_MainTex,.757+k.yz).rgb*w.x+
        tex2D(_MainTex,.751+k.xz).rgb*w.y+tex2D(_MainTex,.716+k.xy).rgb*w.z-.502;
    float3 grain=tex2D(_MainTex,.73+(p.xy+.34*p.z)*.0051).rgb-.502;
    float joint=f.r,fold=f.g,nail=smoothstep(.08,.87,f.b);
    float web=1-smoothstep(.03,.9,f.a)*(1-_Condition.x);
    float redness=bell((p.z+66)/5);
    float3 base=float3(.263,.111,.061)*(1+.87*skin+.52*grain);
    base*=1-float3(.04,.19,.21)*joint-float3(.26,.36,.35)*fold;
    float cap=saturate(_Pose.z*joint);
    base=lerp(base,float3(.372,.189,.115),cap*.25);
    float ridges=sin(p.y*9+.86*sin(p.z*2)+.39*p.x);
    base=lerp(base,float3(.361,.197,.143)*(1+.035*ridges),nail);
    float cuff=smoothstep(74,100,-p.z);
    float palm=smoothstep(4,20,-p.x)*(1-smoothstep(-30,-11,p.z));
    float lifeline=bell((p.z+35+.017*(p.y-4)*(p.y-4))/1.01);
    float pleat=bell((p.z+54-.26*p.y+.003*p.y*p.y)/.82);
    base*=1-.18*palm*(lifeline+pleat)-float3(.01,.07,.07)*redness;
    base+=float3(.039,.016,.009)*palm;
    base=lerp(base,float3(.155,.018,.012),_Condition.w*.25);
    o.Albedo=base*(.67+.33*web)*(1-.24*cuff);
    o.Emission=_Condition.y*float3(.19,.038,.014);
    o.Occlusion=(.58+.42*web)*(1-.25*fold-.26*cuff);
    o.Specular=lerp(float3(.031,.024,.021),float3(.046,.037,.031),nail);
    o.Smoothness=clamp(.327+.13*nail-.065*fold+.091*joint+.15*skin.g,.24,.55);
    o.Normal=normalize(float3(grain.rg*.51+skin.xy*.21,1));
    o.Alpha=1;
 }
 ENDCG
 }
 Fallback "Standard"
}
