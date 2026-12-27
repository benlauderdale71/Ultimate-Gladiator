// Visibility.xyz stores the weighted first direction of blocked light,
// in unposed coordinates. Project the tangent component through the same
// deformation frame as the original surface normals.
float hairRegion(float3 face,float3 dye,float metal,float skin){
    float band=_Fighter==7?68:(_Fighter==17?79:36);
    float cap=smoothstep(band,band+12,face.y);
    float side=(_Fighter==18||_Fighter==13||_Fighter==19||_Fighter==11)?
        smoothstep(46,64,abs(face.x))*smoothstep(-64,2,face.y):0;
    float reach=smoothstep(-239,-189,face.z)*(1-smoothstep(91,113,abs(face.x)));
    float lum=dot(dye,float3(.26,.62,.12));
    return max(cap,side)*reach*(1-metal)*(1-skin)*(1-smoothstep(.049,.175,lum));
}
float material13(float4 field, Frame10 frame,float3 bind,float3 key,float3 face,
                 float3 local,float skin,float flesh,float cloth,float metal,float eye,
                 inout float3 dye,inout float3 n,inout float rough,inout float ao,inout float shade){
    float coverage=saturate(length(field.xyz));
    float3 axis=field.xyz/max(.001,coverage);
    float3 tilt=axis-bind*dot(bind,axis);
    float towards=saturate(.53+dot(key,rotate10(frame,tilt))+.33*dot(n,key)*dot(bind,axis));
    float blocked=smoothstep(.014,.71,coverage)*(.62+.38*towards);
    // Reduce skylight under overlapping cloth and below the cheek guards.
    // Keep separate direct and ambient terms, with more fill in the eyes.
    float shadow=blocked*(1-.53*eye);
    ao*=1-.62*shadow;
    shade*=1-.47*towards*shadow;
    float ridge=saturate(field.w),valley=saturate(-field.w);
    float enamel=metal*ridge;
    float strength=1-.64*skin-.26*eye;
    dye*=max(.41,1+strength*(ridge*.14-valley*.25)-.115*shadow);
    rough+=strength*(.12*valley-.094*enamel+.049*shadow);
    // Comb visible hair in a scalp-relative frame. Keep the fibres on
    // dark hair, clear of the headband, facial markings and exposed skin.
    if(_Fighter==7||_Fighter==11||_Fighter==13||_Fighter==17||_Fighter==18||_Fighter==19){
        float hair=hairRegion(face,dye,metal,skin);
        float detail=1-smoothstep(.00058,.0036,frame.pixel);
        [branch] if(hair*detail>.001){
            float3 p=face*.001;
            float knot=smoothstep(.092,.147,p.y);
            float part=p.x-.015+.009*sin(p.y*22+_Fighter);
            float strand=part*(1.0+.76*smoothstep(.035,.16,p.y))+.12*p.z;
            float ribbon=lerp(strand,p.y+.42*p.z+3*p.x*p.x,knot);
            float breakup=grain3(float3(192*ribbon,32*p.y,29*p.z))-.5;
            float wave;
            [branch] if(_Fighter==7||_Fighter==11||_Fighter==19)
                wave=detail*(1.9*(grain3(p*396)-.5)+.91*(grain3(p*141)-.5));
            else {
                float fibre=grain3(float3(516*ribbon,16*p.y+breakup,43*p.z))-.5;
                wave=(.37*sin(ribbon*1250+5*breakup)+1.19*fibre+.54*breakup)*detail;
            }
            float3 tangent=normalize(float3(-part*3,1,-.42)+knot*float3(1,-.76,.5));
            float3 along=rotate10(frame,tangent);
            float pDot=dot(along,normalize(key+view10));
            float shine=exp2(-31*(pDot+.09+wave*.12)*(pDot+.09+wave*.12));
            float3 slope=lerp(float3(1,.23,.12),float3(.18,1,.42),knot);
            n=normalize(n+rotate10(frame,slope)*wave*hair*.25);
            dye=lerp(dye,dye*(.81+.43*breakup+.57*wave)+float3(.012,.014,.018)*shine*(1+wave),hair*detail);
            rough=lerp(rough,.65+.13*breakup+.13*wave,hair*detail);
        }
    }
    [branch] if(_Fighter==3 && local.z>.157 && local.y>1.32 && local.y<1.538 && abs(local.x)<.084){
        // The crest of the braid lies under several layers of swept hair.
        // Shade the undercoat in rest space, leaving the lips and collar clear.
        float lock=smoothstep(.157,.195,local.z)*smoothstep(1.32,1.416,local.y)
                  *(1-smoothstep(1.502,1.538,local.y))*(1-smoothstep(.043,.084,abs(local.x)));
        // Follow the two chin plaits. Groups cross at centimetre scale,
        // while the much finer grooves fade over the pixel footprint.
        float2 arc=float2(abs(local.x),1.53-local.y);
        float turn=arc.y*206+1.3*sin(41*arc.x);
        float path=arc.x+.0049*sin(turn)+.018*arc.y;
        float group=sin(path*538+1.55*cos(turn));
        float fine=1-smoothstep(.0006,.0029,frame.pixel);
        float strand=lerp(.5,grain3(float3(path*524,local.y*39,local.z*335)),fine);
        float relief=group*(1-smoothstep(.002,.006,frame.pixel));
        float3 stroke=rotate10(frame,float3(.115*sign(local.x),-.041,0));
        n=normalize(n+lock*stroke*relief);
        dye=lerp(dye,float3(.109,.063,.035)*(.38+.97*strand+.143*relief),lock*.91);
        rough=lerp(rough,.705-.089*relief,lock);
        shade*=1-.43*lock;
    }
    float span=1-smoothstep(.002,.008,frame.pixel);
    // Lift the relief normal from the same sculpt field as the domain pass.
    float du=ddx(field.w),dv=upDerivative(field.w);
    float3 slope=.0017*(du*frame.ux+dv*frame.uy);
    slope*=rsqrt(max(1,3.8*dot(slope,slope)));
    n=normalize(n-.73*strength*slope*span);
    [branch] if(span<.002 || (skin==0 && metal==0 && cloth==0))return shadow;
    float grain=grain3(local*float3(386,394,301)+_Fighter*1.41)-.5;
    float mottled=grain3(local*float3(51,31,47)+_Fighter*.62)-.5;
    float threads=0;
    [branch] if(metal!=0 || cloth!=0)threads=grain3(local*float3(65,354,137)+.055*grain)-.5;
    // Separate broad oxidation from brushed ridges and darkened seams.
    float temper=metal*span;
    float oxide=smoothstep(.09,.40,mottled)*(.25+.75*valley);
    dye*=1+temper*(float3(.11,-.13,-.21)*oxide+.29*threads+.16*grain);
    rough+=temper*(.14*grain+.17*oxide+.13*threads);
    float nap=cloth*span*(1-skin);
    dye*=1+nap*(.19*threads+.17*mottled);
    rough+=nap*.11*threads;
    // Broken-up pigmentation at a larger scale than pores. Avoid applying a
    // painted stripe to a helmet or the eyes through the anatomical mask.
    float dermis=span*skin*(1-eye);
    [branch] if(dermis==0)return shadow;
    float capillary=grain3(local*119+_Fighter*.167)-.5;
    dye*=1+dermis*(float3(.15,.32,.35)*mottled+float3(.095,-.05,-.13)*capillary+.11*grain);
    float x=abs(face.x),y=face.y,q=x-32;
    float crease=gauss11(float2((x-22+.38*(y+39)+mottled*3)/2.9,(y+54)/14));
    float lid=gauss11(float2(q/13,(y+6.4-.012*q*q+grain)/1.7));
    float temple=gauss11(float2((x-51)/10,(y+4)/10));
    float lines=.5+.5*sin(1.12*y+.49*abs(q)+3*mottled);
    float cheeks=gauss11(float2((x-42)/20,(y+25)/18));
    float spot=smoothstep(.21,.34,grain+.31*mottled)*cheeks;
    float detail=flesh*span*(1-eye);
    dye*=1-detail*(.27*lid+.16*crease+.11*temple*lines+.21*spot*float3(.65,.88,1));
    rough+=dermis*(.12*grain+.09*capillary)+detail*(.08*spot-.047*cheeks);
    return shadow;
}

float3 finish13(float3 color,float3 n,float3 light,float3 face,float3 dye,float skin,float flesh,
                float eye,float metal,float cloth,float ao,float shadow,float shade,float rough){
    float ndl=dot(n,light);
    float wrap=saturate(.5-.84*abs(ndl));
    float3 halfVector=normalize(light+view10);
    float lobe=pow(saturate(dot(n,halfVector)),lerp(142,29,rough));
    float fresnel=pow(1-saturate(dot(n,view10)),3);
    // A thin cool film over a warm diffuse layer. A smaller specular lobe
    // on the bridge and lip follows head rotation through the light.
    float tZone=gauss11(float2(face.x/12,(face.y+16)/24))+
                gauss11(float2(face.x/18,(face.y+57)/4));
    color+=ao*skin*(1-eye)*(float3(.29,.069,.032)*sqrt(dye)*wrap+
           lobe*shade*(.038+.13*tZone*flesh)*float3(1,.94,.87));
    color+=ao*(1-shadow)*fresnel*(.013*skin+.021*cloth+.044*metal)*float3(.67,.81,1);
    color*=1-shadow*lerp(float3(.29,.31,.33),float3(.135,.224,.26),skin);
    // A gentle toe holds deep blacks while preserving the hue of metal.
    float value=dot(color,float3(.2126,.7152,.0722));
    color*=lerp(.79,1.11,smoothstep(.016,.32,value));
    // Absorb the broad rim under dark fibres instead of lighting a
    // second, glossy scalp under them.
    if(_Fighter==7||_Fighter==11||_Fighter==13||_Fighter==17||_Fighter==18||_Fighter==19){
        float hair=hairRegion(face,dye,metal,skin);
        [branch] if(hair!=0){
            float curl=grain3(face*float3(.37,.31,.28))-.5;
            float group=grain3(face*float3(.129,.034,.076))-.5;
            color*=lerp(1,.42+.31*curl+.27*group,hair);
        }
    }
    return max(.0001,color);
}
