// Diffuse visibility from the other performer's moving silhouette. The
// ordinary depth buffer loses this information when a hand, shoulder or
// the far side of a shield leaves the frame during an over-shoulder cut.
float4 _CastVolumes[7*2];
float shadeVolume(float3 p,float3 n,float4 volume){
    float3 delta=volume.xyz-p;
    float inv=rsqrt(max(.0001,dot(delta,delta)));
    float angle=saturate(volume.w*inv);
    return angle*angle*saturate(.78*dot(n,delta)*inv+.22*angle);
}
float shelterFromOpponent(float3 vp,float3 normal){
    if(unity_OrthoParams.w>.5||_CastVolumes[0].w<=0)return 1;
    float3 root=unity_ObjectToWorld._m03_m13_m23;
    float3 a=root-_CastVolumes[0].xyz,b=root-_CastVolumes[7].xyz;
    int other=dot(a,a)<dot(b,b)?7:0;
    float3 p=mul(UNITY_MATRIX_I_V,float4(vp,1)).xyz;
    float3 n=mul((float3x3)UNITY_MATRIX_I_V,normal);
    float torso=max(shadeVolume(p,n,_CastVolumes[other+1]),
                    shadeVolume(p,n,_CastVolumes[other+2]));
    float cover=shadeVolume(p,n,_CastVolumes[other+3]);
    cover+=.76*(shadeVolume(p,n,_CastVolumes[other+4])+shadeVolume(p,n,_CastVolumes[other+5]));
    return max(.52,1-.39*torso-.29*cover-.33*shadeVolume(p,n,_CastVolumes[other+6]));
}
