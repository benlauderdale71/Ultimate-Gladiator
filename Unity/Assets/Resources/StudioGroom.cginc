#ifndef GLADIATORS_STUDIO_GROOM
#define GLADIATORS_STUDIO_GROOM

// Coordinates are relative to the two measured eyes, in millimetres.
// Fair facial hair has skin-like RGB values, so its material needs a
// separate lower-jaw region. A notch keeps the lower lip visible.
float beardRegion(float id,float3 p){
    float mask=0;
    [branch] if(id==24){
        // The Billman's long jaw extends below the generic facial volume.
        // Fade into the sideburns and clear the lips and padded collar.
        float x=abs(p.x);
        float upper=-76+39*smoothstep(17,63,x);
        mask=(1-smoothstep(upper-14,upper+6,p.y))*smoothstep(-215,-170,p.y)
            *(1-smoothstep(88,122,x))*smoothstep(-52,-15,p.z);
    }
    [branch] if(id==9 || id==22){
        float x=abs(p.x);
        float y=p.y-22*smoothstep(12,38,x);
        float chin=(1-smoothstep(-69,-59,y))*smoothstep(id==9?-162:-194,-113,y);
        mask=chin*(1-smoothstep(46,67,x))*smoothstep(-42,-13,p.z);
    }
    return mask;
}

// Remove the cold wash from the black hair of the tied topknot. Hue
// correction is confined to the hair pigment, never the indigo uniform.
void inkHair(float id,float hair,inout float3 c){
    if(id==51){
        float tone=dot(c,float3(.23,.68,.09));
        c=lerp(c,tone*float3(.91,.816,.746),.87*hair);
    }
}

// Some baked sclera pigment extends up under the eyelid. Shade that
// residue in the eye plane, separately from the moving corneal reflection.
void eyeSocket(float id,float2 p,float depth,float fit,inout float3 c){
    [branch] if(id==55 || id==51){
        float white=smoothstep(.045,.23,dot(c,float3(.172,.666,.162)));
        float border=smoothstep(1.6,4.6,abs(p.y)+.014*p.x*p.x);
        float mask=(1-smoothstep(5,13,depth))*(1-smoothstep(10,17,abs(p.x)));
        mask*=1-smoothstep(4.7,7.8,abs(p.y));
        float ink=(id==55?.31:.103)+.39*border;
        c*=1-fit*mask*white*ink*float3(.88,.98,1);
    }
}
#endif
