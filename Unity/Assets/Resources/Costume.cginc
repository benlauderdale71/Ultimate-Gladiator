// Garment-scale relief in bind space. Filter the ornament separately from
// the fine weave so the pattern survives at the normal fighting distance.
void costume21(float role,float3 p,float2 clothUV,float texel,float fabric,
    float steel,float skin,float eye,float face,float ridge,float recess,
    float patina,float3 d,float3 mean,inout float3 base,inout float rough,inout float3 n){
    float coverage=(1-smoothstep(1.44,1.57,p.y))*smoothstep(.16,.27,p.y);
    float visibility=1-smoothstep(.004,.011,texel);
    float2 st=clothUV*float2(83,109);
    float crossWarp=cos(st.x+.55*sin(st.y*.31))+cos(st.y);
    float silk=role==1||role==4||role==8||role==9||role==12||role==14||role==15||role==18;
    float trim=1-smoothstep(.13,.45,abs(crossWarp));
    float ornament=lerp(.29*sin(st.y+.5*sin(st.x)),trim-.27,silk);
    float brocade=fabric*visibility*coverage*(role==2?0:1);
    float highlight=brocade*ornament;
    float damask=brocade*silk*trim;
    float3 threadTint=lerp(float3(1,.63,.28),float3(.51,.81,1),step(d.r,d.b));
    base*=1+highlight*.53;
    base+=damask*threadTint*(.025+.093*base);
    rough-=.18*highlight;
    n=normalize(n+float3(sin(st.x),cos(st.y),0)*highlight*.12);
    // Recover lit relief from the source pigment across scales, retaining
    // a softer response on skin and keeping eye whites out of the filter.
    float relief=clamp(dot(d-mean,float3(.23,.68,.09)),-.16,.16);
    base*=1+(1-eye)*(1-.74*face)*(1-.43*skin)*relief*2.34;
    float inlay=steel*(1-eye)*smoothstep(.05,.53,ridge);
    float warm=smoothstep(.02,.22,d.r-d.b);
    base+=inlay*lerp(float3(.14,.18,.22),float3(.24,.14,.043),warm);
    base*=1+steel*(.36*(patina-.5)-.23*recess);
    rough+=steel*(.11*recess-.057)-.14*inlay;
    float value=dot(base,float3(.23,.68,.09));
    base=max(.0001,lerp(value.xxx,base,1+.20*(1-skin)*(1-eye)));
    base*=1+skin*float3(.065,.021,.002);
}
