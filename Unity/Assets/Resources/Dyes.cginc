// Bind in linear space. The dye is an accent on pigment, never a full-body
// tint. Preserve faces, hair, bone, ornament, and neutral cloth separately.
float4 _Pigment, _Alloy;

void dye12(float3 source,float3 blurred,float3 p,float face,float metal,float eye,
           float skin,float cloth,float exposed,float recess,float patina,
           inout float3 baseColor,inout float rough){
    float peak=max(source.r,max(source.g,source.b));
    float floorValue=min(source.r,min(source.g,source.b));
    float chroma=(peak-floorValue)/max(.02,peak);
    float3 gray=float3(.22,.69,.09);
    float y=dot(gray,baseColor);
    float clear=(1-skin)*(1-eye)*(1-face);
    float accent=smoothstep(.14,.52,chroma)*(1-smoothstep(.54,.92,floorValue));
    // The atlas has no skin ID. A warm neck, bare shoulder or beard must
    // stay out of the dye even where the original skin response fades.
    float redGreen=(source.r-source.g)/max(.04,peak);
    float greenBlue=(source.g-source.b)/max(.04,peak);
    float warm=smoothstep(.003,.095,redGreen)*smoothstep(-.09,.014,greenBlue);
    float complexion=warm*(1-smoothstep(.41,.64,redGreen));
    float bare=(_Fighter==0||_Fighter==6||_Fighter==7||_Fighter==10||
                _Fighter==11||_Fighter==17||_Fighter==19)?1:0;
    float eyeLine=p.y-_Eyes.z*.001;
    float torso=(1-smoothstep(-.08,.01,eyeLine))*smoothstep(.6,.87,p.y);
    float clean=1-max(complexion,warm*bare*torso);
    float usable=clear*(1-metal)*smoothstep(.07,.26,peak)*clean;
    // Match the local dye hue in an opponent colour plane. A tent of neutral
    // material between colour families prevents a red cloak from tinting skin.
    float3 hue=source-dot(gray,source);
    float3 target=_Pigment.rgb-dot(gray,_Pigment.rgb);
    float matchHue=dot(hue,target)*rsqrt(max(.00001,dot(hue,hue)*dot(target,target)));
    float family=smoothstep(.42,.91,matchHue)*accent;
    float3 dye=_Pigment.rgb/max(.05,dot(_Pigment.rgb,gray));
    float3 saturated=lerp(y.xxx,baseColor,1+.12*accent);
    float3 clothColor=lerp(max(.001,saturated),y*dye,family*_Pigment.a*.82);
    // Dye collects in the valleys. Abraded fibres scatter more neutral light.
    // Fade unresolved dye/nap cells to their neutral mean. This tint and
    // roughness layer is separate from the finer woven normal detail.
    float3 footprint=abs(ddx(p))+abs(upDerivative(p));
    float napKeep=1-smoothstep(.5,1.35,dot(footprint,float3(62,115,53)));
    float nap=(grain3(p*float3(62,115,53)+_Fighter*.43)-.5)*napKeep;
    float fade=exposed*(.43+.57*patina);
    clothColor*=1+.13*family+.19*nap-.13*recess;
    clothColor=lerp(clothColor,sqrt(max(.0,clothColor))*float3(.93,.84,.71),fade*.16*cloth);
    // Retain texture at the shoulder of the display curve.
    clothColor/=1+.47*max(0,max(clothColor.r,max(clothColor.g,clothColor.b))-.73);
    baseColor=lerp(baseColor,clothColor,usable);
    // Pick up the material's own engraved lines and stitching from the
    // difference between the current footprint and two coarser mip levels.
    float contrast=clamp(log2((dot(source,gray)+.08)/(dot(blurred,gray)+.08)),-.52,.52);
    baseColor*=exp2(contrast*(.32+.39*metal+.12*cloth)*(1-.62*skin)*(1-eye));
    float warmMetal=smoothstep(.015,.18,source.r-source.b);
    float3 alloy=lerp(_Alloy.rgb,float3(1.28,.97,.69),warmMetal);
    float3 oxidized=lerp(float3(.62,.68,.76),float3(.38,.74,.63),warmMetal);
    float pits=metal*recess*smoothstep(.29,.74,patina);
    baseColor*=lerp(1.0,alloy,metal*_Alloy.a);
    baseColor=lerp(baseColor,baseColor*oxidized,pits);
    rough=clamp(rough+.105*pits-.076*metal*(.62+.38*exposed)+cloth*nap*.13,.195,.96);
}

float3 relight12(float3 col,float3 albedo,float3 n,float3 lightDir,float3 viewDir,
                 float rough,float skin,float eye,float metal,float cloth,float ao,
                 float shade,float exposed,float3 reflected,float through){
    // Two wide sources and a low bounce separate dark clothing from dark stages.
    float3 cool=environment==2?float3(.52,.74,1):float3(.42,.66,1);
    float3 warm=environment==2?float3(.95,.79,.61):float3(1,.49,.22);
    float3 fill=lerp(cool,warm,.23+.19*armory);
    float flank=saturate(dot(n,normalize(float3(-sign(lightDir.x)*.89,.32,.31))));
    float under=saturate(.25-n.y);
    float facing=saturate(dot(n,viewDir));
    float glancing=(1-facing)*(1-facing);
    float terminator=1-smoothstep(-.47,.34,dot(n,lightDir));
    float3 root=sqrt(max(.0001,albedo));
    float3 bounce=(fill*(.105+.39*flank)+.16*warm*under);
    float3 diffuse=albedo*bounce*(.48+.78*terminator);
    col*=.89+.11*shade;
    col+=ao*diffuse*(1-.71*metal);
    col+=ao*root*(.004+.032*flank*flank+.018*under)*fill;
    // Broad skin diffusion and a tight sheen at grazing angles.
    float3 h=normalize(viewDir+lightDir);
    float ndh=saturate(dot(n,h));
    float highlight=pow(ndh,lerp(88,19,rough));
    float3 tissue=albedo*float3(.37,.118,.071)*(.12+.72*terminator+.48*through);
    col+=skin*ao*(tissue+.105*highlight*shade*float3(1,.94,.89));
    col+=cloth*ao*glancing*(.012+.06*albedo)*(.43+.57*flank);
    // Separate narrow polished edges from broad, rough forged faces.
    float lineA=reflected.y+.19*reflected.x-.61;
    float lineB=reflected.x+.33*reflected.y-.13;
    float sheen=exp2(-lineA*lineA/(.004+.054*rough*rough));
    float gold=exp2(-lineB*lineB/(.012+.092*rough*rough));
    col+=metal*ao*(.21+.79*shade)*(.58-.46*rough)*(.24+root)*
         (sheen*float3(.61,.8,1)+gold*warm*.53+exposed*.24);
    float luminance=dot(col,float3(.2126,.7152,.0722));
    float chroma=1.075-.085*skin-.052*metal-.07*eye;
    return max(.0001,lerp(luminance.xxx,col,chroma));
}
