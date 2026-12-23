// The old tile ornament was baked over every garment. Cut the visible
// undersuit by region and sample the same six scans as the outer patterns.
UNITY_DECLARE_TEX2DARRAY(_Loom);
float3 _Yarn,_Facing;
float _ClothKind;
void costume21(float role,float3 p,float2 uv,float px,float fabric,
 float steel,float skin,float eye,float face,float ridge,float recess,
 float patina,float3 d,float3 mean,inout float3 base,inout float rough,inout float3 n){
    float y=p.y;
    float zone=smoothstep(.117,.24,y)*(1-smoothstep(1.42,1.545,y))*(1-eye)*(1-face);
    float body=1-smoothstep(.06,.48,skin);
    float bare=role==7||role==10||role==11||role==17||role==19||role==0;
    if(bare)body*=1-smoothstep(.04,.29,skin);
    float mask=zone*body*(1-smoothstep(.565,.672,abs(p.x)));
    float hide=smoothstep(.45,.57,abs(p.x))*(1-smoothstep(.68,.74,abs(p.x)));
    float armor=smoothstep(.34,.7,steel);
    float tile=armor>.5?3:hide>.6?2:_ClothKind;
    float2 coords=(p.xy+p.z*float2(.73,-.39))*float2(1.84,2.05);
    float4 grain=UNITY_SAMPLE_TEX2DARRAY(_Loom,float3(coords,tile));
    float luma=dot(d,float3(.27,.61,.12));
    float convex=saturate(.46+1.2*ridge-1.04*recess);
    float tone=saturate(.14+.54*luma+.31*convex);
    float3 clothDye=lerp(_Yarn,_Facing,.20*smoothstep(.06,.28,d.r-d.b));
    float3 hideDye=float3(.081,.044,.023)*(.48+.92*tone);
    float3 steelDye=lerp(float3(.128,.132,.135),float3(.212,.135,.061),smoothstep(.06,.28,d.r-d.b));
    float3 dye=lerp(lerp(clothDye,hideDye,hide),steelDye,armor);
    float depth=clamp(.84+(grain.b-.50)*1.06+.32*(patina-.5),.52,1.43);
    float3 replacement=dye*depth*(.29+1.38*tone);
    float retained=role==2?.77:role==10||role==11||role==13?.58:.34;
    retained+=.31*(1-smoothstep(.29,.55,y))+.16*smoothstep(.21,.46,abs(p.x));
    retained=saturate(retained);
    if(role==14||role==15||role==4||role==1){
        float lower=1-smoothstep(.38,.61,y);
        replacement=lerp(replacement,float3(.048,.032,.023)*(.58+tone),lower);
    }
    float3 neutral=dot(base,float3(.29,.58,.13)).xxx;
    base=lerp(base,lerp(replacement,lerp(neutral,base,.68),retained),mask);
    rough=lerp(rough,saturate(.72-.28*armor-.09*hide+.25*(grain.a-.5)),mask);
    base*=1-.15*mask*recess;
}
