// Anatomical landmarks in a 64 mm interocular frame. Displace the live
// tessellated mesh and use the same profile for finer fragment normals.
float gauss11(float2 a){return exp2(-dot(a,a));}
float faceRelief(float3 f,float id,float blink,float effort){
    if(id==10||abs(f.x)>84||f.y>49||f.y< -100||f.z< -48)return 0;
    float x=abs(f.x),y=f.y,q=x-32;
    float contour=1-smoothstep(58,84,x);
    float mask=contour*smoothstep(-48,-17,f.z)*(1-smoothstep(31,49,y))*smoothstep(-100,-78,y);
    if(id==0||id==1||id==3||id==6||id==12)
        mask*=smoothstep(-27,-9,y)*(1-smoothstep(13,22,y));
    if(id==3)mask*=smoothstep(9,19,x);
    // Masks on helmeted and bearded fighters often exclude the whole
    // cheek or the brow. None of the Gaussian terms survive a zero mask.
    [branch] if(mask<=0)return 0;
    float ridge=13+.145*q-.009*q*q-2.5*effort;
    float plane=gauss11(float2(q/21,(y-ridge)/6.8));
    float socket=gauss11(float2(q/17,(y-1)/9.5));
    float orbit=gauss11(float2((q-7)/18,(y+24)/13));
    float lidY=5.2-.016*q*q-6.4*blink;
    float lid=gauss11(float2(q/11,(y-lidY)/2.2));
    float bridge=gauss11(float2(x/7.6,(y+17)/21));
    float cheek=gauss11(float2((x-47)/14,(y+48)/21));
    float crease=gauss11(float2((x-21+.38*(y+39))/3.9,(y+53)/16));
    float mass=(id==18||id==17)?.69:(id==5||id==13||id==11?1.12:.93);
    return mask*(mass*((1.73+.59*effort)*plane-1.34*socket+1.52*orbit-.96*cheek)
        +(.60+.31*blink)*lid+.82*bridge-(.54+.23*effort)*crease);
}

sampler2D _Dermis;
float4 clothGrain(float layer,float3 p,float3 w,float pitch,float pixel,out float finish){
    float lod=max(0,log2(max(.25,1024*pixel/pitch)));
    float3 q=p/pitch;
    float4 a=UNITY_SAMPLE_TEX2DARRAY_LOD(_Loom,float3(q.zy,layer),lod)-.5;
    float4 b=UNITY_SAMPLE_TEX2DARRAY_LOD(_Loom,float3(q.xz,layer),lod)-.5;
    float4 c=UNITY_SAMPLE_TEX2DARRAY_LOD(_Loom,float3(q.xy,layer),lod)-.5;
    finish=dot(w,float3(a.a,b.a,c.a));
    return float4(b.r*w.y+c.r*w.z,a.g*w.x+c.g*w.z,a.r*w.x+b.g*w.y,
                  dot(w,float3(a.b,b.b,c.b)));
}
// Project signed slopes in metric rest space, so creases follow the rig.
// Hardware repeat keeps every mip continuous across the tile boundary.
float4 materialGrain(sampler2D map,float3 p,float3 w,float pitch,float pixel,out float finish){
    float level=max(0,log2(max(.25,768*pixel/pitch)));
    float3 q=p/pitch;
    float4 a=tex2Dlod(map,float4(q.zy,0,level))-.50196;
    float4 b=tex2Dlod(map,float4(q.xz,0,level))-.50196;
    float4 c=tex2Dlod(map,float4(q.xy,0,level))-.50196;
    finish=dot(w,float3(a.a,b.a,c.a));
    return float4(b.r*w.y+c.r*w.z,a.g*w.x+c.g*w.z,a.r*w.x+b.g*w.y,
                  dot(w,float3(a.b,b.b,c.b)));
}
void finish11(Frame10 frame,float3 p,float3 bindN,float3 f,float flesh,float skin,
              float cloth,float metal,float eye,float cavity,inout float3 baseColor,
              inout float3 n,inout float rough){
    float fade=1-smoothstep(.0037,.012,frame.pixel);
    [branch] if(fade<=0||_ContactQuality<.5)return;
    float3 w=bindN*bindN;w*=w;w/=max(1e-5,w.x+w.y+w.z);
    float warm=smoothstep(.008,.13,baseColor.r-baseColor.b);
    float hide=warm*(1-smoothstep(.36,.63,baseColor.r))*smoothstep(.18,.57,rough)
              *(1-metal)*(1-skin)*(1-eye)*smoothstep(.3,.86,baseColor.g/max(.002,baseColor.r));
    float fabric=cloth*(1-hide);
    float4 detail=0;
    // Each finish has independent dye and gloss. Keep the weave finer
    // on silk garments, coarser on wool and on the archer's bindings.
    float gloss=0,textureRough=0;
    p+=frac(_Fighter*float3(.327,.742,.171));
    [branch] if(skin>.015){
        float faceZone=saturate(flesh);
        float4 field=materialGrain(_Dermis,p,w,.073,frame.pixel,gloss);
        detail+=field*skin*(1-eye)*lerp(.83,1.26,faceZone);
        textureRough+=gloss*.46*skin;
        baseColor*=1+fade*skin*field.w*float3(.05,.25,.39);
    }
    [branch] if(metal>.015){
        float4 field=clothGrain(3,p,w,.268,frame.pixel,gloss);
        detail+=field*metal*(.78+.46*rough);
        textureRough+=gloss*.69*metal;
        float stain=metal*smoothstep(.035,.31,gloss)*(.37+.63*cavity)*fade;
        baseColor*=lerp(1,float3(.81,.64,.51),stain);
    }
    [branch] if(fabric>.015){
        float pitch=(_Fighter==1||_Fighter==8||_Fighter==14||_Fighter==18)?.094:
                     (_Fighter==3||_Fighter==13||_Fighter==17)?.165:.123;
        detail+=clothGrain(_ClothKind,p,w,.39,frame.pixel,gloss)*fabric*1.23;
        textureRough+=gloss*.53*fabric;
    }
    [branch] if(hide>.015){
        detail+=clothGrain(2,p,w,.138,frame.pixel,gloss)*hide;
        textureRough+=gloss*.73*hide;
    }
    detail*=fade;
    float3 normalShift=detail.xyz*1.51;
    baseColor*=clamp(1+detail.w*(1.32+.51*cloth+.46*metal),.51,1.56);
    rough+=textureRough*fade;
    [branch] if(flesh>.005){
        float3 e=float3(.72,0,0);
        float sx=faceRelief(f-e,_Fighter,_Blink,_Effort)-faceRelief(f+e,_Fighter,_Blink,_Effort);
        float sy=faceRelief(f-e.yxz,_Fighter,_Blink,_Effort)-faceRelief(f+e.yxz,_Fighter,_Blink,_Effort);
        normalShift.xy+=float2(sx,sy)*(.68*flesh*fade);
        float d=abs(f.x)-32;
        float lower=gauss11(float2(d/16,(f.y+7-.011*d*d)/3.2));
        float upper=gauss11(float2(d/18,(f.y-5+.011*d*d)/4.9));
        float cheek=gauss11(float2((d-9)/14,(f.y+27)/14));
        float mottling=grain3(p*78+_Fighter)-.5;
        // This colour layer must retire with the relief normal/roughness
        // contribution, not disappear suddenly when the detail path exits.
        baseColor*=1+fade*flesh*(float3(.13,-.049,-.052)*cheek
                 +mottling*float3(.14,.23,.26)-.26*upper-.15*lower);
    }
    n=normalize(n+rotate10(frame,normalShift));
    // Retain brown oxidation and cool reflected steel in different zones.
    baseColor*=1+fade*metal*cavity*float3(.026,-.12,-.21);
}

// March toward the actual key in orthographic view space. Reject remote
// silhouettes and keep the darkest contact near the occluding surface.
float proximity11(float4 screen,float3 pos,float3 light){
    if(_ContactQuality<.5)return 1;
    float2 start=screen.xy/screen.w;
    float2 screenSize=max(float2(1,1),_ScreenParams.xy);
    float2 margin=.5/screenSize;
    float occ=0;
    // In film shots the buffer stores perspective depth. Project the
    // offset on the light ray, including its motion toward the lens.
    // For X projected as .5 + f*x/z the offset is
    // (f*Lx + (start.x-.5)*Lz)*r/(z-Lz*r), likewise for Y.
    [branch] if(unity_OrthoParams.w<.5){
        float2 focal=.5*float2(UNITY_MATRIX_P._m00,abs(UNITY_MATRIX_P._m11));
        float2 slope=light.xy*focal+(start-.5)*light.z;
        float center=-pos.z;
        float pitch=center/(focal.y*screenSize.y);
        float2 reach=abs(slope)*.061/max(.001,center-.061*abs(light.z));
        bool safe=all(min(start,1-start)>reach+2.5/screenSize);
        // Project all twelve interior taps together. Do not serialize
        // texture fetches behind a separate edge test per depth sample.
        // The longest tap is .06042 m, within the .061 m bound above.
        // Pair adjacent depth samples in motion mode only. Reproject
        // each midpoint with perspective division, preserving border taps.
        [branch] if(safe && _MotionSurface>.5){
            [unroll]for(int b=0;b<6;b++){
                float k=b*2+.5;
                float r=.003+.0039*k+.00012*k*k;
                float expected=center-light.z*r;
                float2 uv=start+slope*(r/max(.001,expected));
                float raw=SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(uv,0,0));
                float gap=expected-LinearEyeDepth(raw);
                float bias=.002+.95*pitch+.035*r;
                occ+=smoothstep(0,.005+.13*r,gap-bias)*(1-smoothstep(.038,.119,gap))*(1-smoothstep(.025,.061,r));
            }
            return 1-.64*smoothstep(.1,6.1,2*occ);
        }
        [branch] if(safe){
            [unroll]for(int j=0;j<12;j++){
                float r=.003+.0039*j+.00012*j*j;
                float expected=center-light.z*r;
                float2 tap=start+slope*(r/max(.001,expected));
                float raw=SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(tap,0,0));
                float gap=expected-LinearEyeDepth(raw);
                float bias=.002+.95*pitch+.035*r;
                // The width of the smoothstep is constant per unrolled tap.
                float overlap=smoothstep(0,.005+.13*r,gap-bias)*(1-smoothstep(.038,.119,gap));
                occ+=overlap*(1-smoothstep(.025,.061,r));
            }
            return 1-.64*smoothstep(.1,6.1,occ);
        }
        // A narrow band at the border needs the full validity test.
        // Its loop body stays out of the unrolled interior path.
        [loop]for(int k=0;k<12;k++){
            float range=.003+.0039*k+.00012*k*k;
            float expected=center-light.z*range;
            float2 tap=start+slope*(range/max(.001,expected));
            float2 edge=min(tap-margin,1-margin-tap)*screenSize;
            float weight=smoothstep(0,2,min(edge.x,edge.y));
            tap=clamp(tap,margin,1-margin);
            float raw=SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(tap,0,0));
            float gap=expected-LinearEyeDepth(raw);
            float bias=.002+.95*pitch+.035*range;
            float overlap=smoothstep(bias,bias+.005+.13*range,gap)*(1-smoothstep(.038,.119,gap));
            occ+=weight*overlap*(1-smoothstep(.025,.061,range));
        }
        return 1-.64*smoothstep(.1,6.1,occ);
    }
    float pixelSpan=unity_OrthoParams.y/_ScreenParams.y;
    // For the full-body view, combine neighboring light-ray taps at the
    // weighted centre of each interval. Never sample across the image edge.
    float2 slopeWide=light.xy/unity_OrthoParams.xy;
    [branch] if(_MotionSurface>.5 && all(min(start,1-start)>.061*abs(slopeWide)+2.5/screenSize)){
        [unroll]for(int n=0;n<5;n++){
            float i=n*2+.5;
            float range=.003+.0039*i+.00012*i*i;
            float2 uv=start+slopeWide*range;
            float raw=SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(uv,0,0));
            #if defined(UNITY_REVERSED_Z)
                raw=1-raw;
            #endif
            float gap=-pos.z-light.z*range-lerp(_ProjectionParams.y,_ProjectionParams.z,raw);
            float bias=.002+.95*pixelSpan+.035*range;
            occ+=smoothstep(0,.005+.13*range,gap-bias)*(1-smoothstep(.038,.119,gap))*(1-smoothstep(.025,.061,range));
        }
        return 1-.64*smoothstep(.1,6.1,2*occ);
    }
    [unroll]for(int k=0;k<12;k++){
        float range=.003+.0039*k+.00012*k*k;
        float2 uv=start+light.xy*range/unity_OrthoParams.xy;
        // Directional proximity shadows need their own image-boundary guard;
        // the contact-AO pass cannot prevent these separate depth rays from
        // repeating a clamped outside edge over the fighter.
        float2 edge=min(uv-margin,1-margin-uv)*screenSize;
        float valid=smoothstep(0,2,min(edge.x,edge.y));
        float2 safeUV=clamp(uv,margin,1-margin);
        float z=SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(safeUV,0,0));
        #if defined(UNITY_REVERSED_Z)
          z=1-z;
        #endif
        float gap=-pos.z-light.z*range-lerp(_ProjectionParams.y,_ProjectionParams.z,z);
        float bias=.002+.95*pixelSpan+.035*range;
        float overlap=smoothstep(bias,bias+.005+.13*range,gap)*(1-smoothstep(.038,.119,gap));
        occ+=valid*overlap*(1-smoothstep(.025,.061,range));
    }
    return 1-.64*smoothstep(.1,6.1,occ);
}
