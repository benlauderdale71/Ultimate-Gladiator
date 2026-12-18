Shader "Gladiators/Lamellar" {
 Properties { _Red ("Crimson lacquer",Float)=0 }
 SubShader {
    Tags { "RenderType"="Opaque" }
    Cull Off
    CGPROGRAM
    #pragma surface surf Standard fullforwardshadows vertex:vert addshadow
    #pragma target 3.0
    half _Red;
    struct Input {float2 cell;float band;};
    void vert(inout appdata_full v,out Input o){
        UNITY_INITIALIZE_OUTPUT(Input,o);
        o.cell=v.texcoord.xy;
        o.band=v.texcoord1.x;
    }
    float grain(float2 p){
        float3 a=frac(p.xyx*float3(.1093,.1458,.193));
        a+=dot(a,a.zyx+31.81);
        return frac((a.x+a.z)*a.y);
    }
    void surf(Input i,inout SurfaceOutputStandard o){
        float2 uv=i.cell;
        float guard=step(3.5,i.band);
        uv.x=lerp(uv.x,uv.x*4,guard);
        float2 q=(uv-.5)*float2(3,1);
        float2 edge=min(i.cell,1-i.cell)*float2(3+9*guard,1);
        float rim=min(edge.x,edge.y);
        float pixel=clamp(fwidth(q.x)+fwidth(q.y),.002,.065);
        float wear=grain(floor(q*float2(188,227)));
        float mottled=grain(floor(q*float2(63,86)));
        float finish=(wear-.5)*.16+(mottled-.5)*.08;
        float gold=1-smoothstep(.008,.014+pixel,abs(rim-.103));
        float2 dotPos=float2(frac(uv.x*10)-.5,(uv.y-.31)*3.1);
        float stud=1-smoothstep(.087,.098+pixel*2,length(dotPos));
        float2 cord=float2(frac(uv.x*8)-.5,(uv.y-.72)*2.55);
        float lace=(1-smoothstep(.057,.073+pixel,abs(abs(cord.x)-.36*abs(cord.y))))*(1-smoothstep(.34,.43,abs(cord.y)));
        float2 flower=float2(frac(uv.x*3)-.5,(uv.y-.5));
        float ring=length(flower);
        float petal=.118+.043*cos(5*atan2(flower.y,flower.x+.00001));
        float crest=(1-smoothstep(.005,.009+pixel,abs(ring-petal)))*(1-step(.5,i.band));
        float accent=saturate(max(max(gold,stud),crest)+.43*step(.92,wear)*(1-smoothstep(.02,.07,rim)));
        float3 lacquer=lerp(float3(.021,.025,.038),float3(.157,.009,.013),_Red);
        float3 braid=lerp(float3(.27,.018,.011),float3(.024,.012,.019),_Red);
        lacquer*=lerp(1,.65,guard);
        accent*=lerp(1,.68,guard);
        float3 color=lerp(lacquer,braid,lace*(.83+.17*sin(218*uv.y)));
        color*=.42+.58*smoothstep(.012,.081,rim);
        o.Albedo=lerp(color,float3(.413,.211,.073),accent)*(.87+finish+.057*sin(q.x*48+q.y*2));
        // Brass fasteners are domed, with contact shadows and a worn rim.
        float roll=1-smoothstep(.006,.034+pixel,abs(rim-.058));
        float socket=1-smoothstep(.094,.155+pixel,length(dotPos));
        float glint=1-smoothstep(.019,.069+pixel,length(dotPos+float2(.032,-.029)));
        o.Albedo*=1-.51*saturate(socket-stud);
        o.Albedo+=float3(.32,.19,.071)*glint+float3(.071,.057,.037)*roll;
        o.Metallic=.21+.56*accent+.13*roll;
        o.Smoothness=.34+.18*accent+.09*(1-lace)+finish;
        o.Occlusion=.61+.39*smoothstep(.014,.13,rim);
    }
    ENDCG
 }
 Fallback "Standard"
}