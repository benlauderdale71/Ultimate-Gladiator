Shader "Gladiators/Sculpt" {
 Properties {
    _Loom("Material scans",2DArray)="" {}

    _MainTex ("Albedo", 2D) = "white" {}
    _Detail ("Tangent normal", 2D) = "gray" {}
    _Metal ("Material response", 2D) = "white" {}
    _Impact ("Impact",Range(0,1)) = 0
 }
 SubShader {
    Tags { "RenderType"="Opaque" }
    Cull Off
    CGINCLUDE
      #if defined(SHADER_API_D3D11)
        #define SCULPT_LATTICE 1
      #endif
      #include "WarriorPass.cginc"

      struct Corner {
        float4 p:INTERNALTESSPOS;
        float3 n:NORMAL;
        float2 uv:TEXCOORD0;
        float3 rest:TEXCOORD1;
        float3 bind:TEXCOORD2;
        float4 data:COLOR;
        float4 visibility:TEXCOORD3;
        float2 projected:TEXCOORD4;
      };
      Corner controlPoint(appdata_full v){
        Corner o;
        o.p=v.vertex;o.n=v.normal;o.uv=v.texcoord.xy;
        // Project each control point once. Adjacent patches share its position.
        float4 clipPos=UnityObjectToClipPos(v.vertex);
        o.projected=clipPos.xy/max(clipPos.w,.001);
        o.rest=v.texcoord1.xyz;o.bind=v.texcoord2.xyz;o.data=v.color;o.visibility=v.texcoord3;
        return o;
      }
      struct Factors { float outer[3]:SV_TessFactor; float inner:SV_InsideTessFactor; };
      float splits(Corner a,Corner b){
        // These endpoints are pinned on both UV islands. Every displacement
        // on that edge is multiplied by a zero mask, so it stays straight.
        if(a.data.b==0 && b.data.b==0)return 1;
        // Evaluate the shared edge in pixels independently of triangle order.
        // A perspective lens has no orthographic height. Measure the
        // projected edge, so a distant subpixel seam isn't subdivided as
        // heavily as the silhouette of a face in close-up.
        float2 uv=a.projected-b.projected;
        float pixels=length(uv*(.5*_ScreenParams.xy));
        float facial=1-smoothstep(.073,.16,abs(.5*(a.rest.y+b.rest.y)-.001*_Eyes.z));
        float spanLimit=lerp(_Preview>.5?4.5:8.6,_Preview>.5?2.05:4.1,facial);
        // Fractional odd tessellation jumps from one to three divisions.
        // In the motion preset avoid subdividing flat, distant triangles
        // for subpixel relief. Use a symmetric test in both depth passes.
        if(_MotionSurface>.5 && unity_OrthoParams.w>.5){
            float angle=saturate(.5-.5*dot(a.n,b.n));
            float bend=pixels*sqrt(angle)*.125;
            float threshold=lerp(1.38,.37,facial);
            if(bend<threshold && pixels<lerp(68,18,facial))return 1;
            return clamp(max(bend/threshold,pixels/lerp(68,18,facial)),1,3);
        }
        float y=(a.rest.y+b.rest.y)*.5;
        float joint=max(1-smoothstep(.10,.24,y),1-smoothstep(.05,.174,abs(y-.50)));
        spanLimit*=1-.28*joint;
        // The interior adjustment can only increase the allowed span.
        // Reject unsplit edges before projecting and normalizing an eye ray.
        [branch] if(pixels<=spanLimit)return 1;
        // Fractional-odd jumps straight from one edge to three. A long
        // flat edge on the interior of the coat used to pay that price
        // even when the extra samples project onto the same plane. Use
        // both endpoints so adjacent patches agree on the tessellation.
        // Retain full splits on faces, joints, silhouettes and close views.
        if(_Preview<.5 && (unity_OrthoParams.w<.5 || _ScreenParams.y>=2060)){
            // Orthographic Arcade rays are parallel. A vector to the camera
            // origin would change the silhouette test across the stage.
            float3 cameraRay=unity_OrthoParams.w>.5
                ? normalize(mul((float3x3)unity_WorldToObject, UNITY_MATRIX_V[2].xyz))
                : normalize(ObjSpaceViewDir(float4((a.p.xyz+b.p.xyz)*.5,1)));
            float sideA=dot(a.n,cameraRay),sideB=dot(b.n,cameraRay);
            // Never coarsen an edge whose endpoint normals straddle a
            // silhouette. Protect the facial features rather than the
            // entire horizontal band through the shoulders and helmet.
            float interior=smoothstep(.0,.085,sideA*sideB);
            float planar=smoothstep(.45,.94,dot(a.n,b.n))*interior;
            float midView=1-smoothstep(32,60,pixels);
            float eyeDistance=abs(y-.001*_Eyes.z);
            float preserve=1-smoothstep(.072,.126,eyeDistance);
            float flexibility=1-smoothstep(.09,.38,joint);
            // At native UHD a long crease can be one pixel high even
            // when it spans dozens of pixels along the surface. Prefer
            // subdivision where the actual normals turn. Identical edges
            // always see identical factors, including across camera cuts.
            float uhd=smoothstep(1320,2060,_ScreenParams.y);
            float flat=smoothstep(.75,.975,dot(a.n,b.n))*interior;
            float flatLimit=lerp(2.15*planar*midView,
                2.15*planar*midView+3.85*flat*(1-smoothstep(48,90,pixels)),uhd);
            spanLimit*=1+flatLimit*(1-preserve)*flexibility;
        }
        return clamp(pixels/spanLimit,1.0,_Preview>.5?7.0:3.0+2.0*joint);
      }
      Factors detailLevel(InputPatch<Corner,3> patch){
        Factors f;
        f.outer[0]=splits(patch[1],patch[2]);
        f.outer[1]=splits(patch[2],patch[0]);
        f.outer[2]=splits(patch[0],patch[1]);
        f.inner=max(f.outer[0],max(f.outer[1],f.outer[2]));
        return f;
      }
      [domain("tri")]
      [partitioning("fractional_odd")]
      [outputtopology("triangle_cw")]
      [outputcontrolpoints(3)]
      [patchconstantfunc("detailLevel")]
      [maxtessfactor(7.0)]
      Corner refine(InputPatch<Corner,3> patch,uint i:SV_OutputControlPointID){return patch[i];}
      float3 projectCorner(float3 p,Corner c){
        float3 v=c.p.xyz-p;
        return c.n*clamp(dot(v,c.n),-.004,.004)*c.data.b;
      }
      [domain("tri")]
      StageVertex evaluateSurface(Factors factors,const OutputPatch<Corner,3> patch,float3 w:SV_DomainLocation){
        Corner a=patch[0],b=patch[1],c=patch[2];
        appdata_full v;
        UNITY_INITIALIZE_OUTPUT(appdata_full,v);
        // The overwhelmingly common non-subdivided patch emits only the
        // original vertices. Their projection term is exactly zero.
        float3 p=w.x*a.p.xyz+w.y*b.p.xyz+w.z*c.p.xyz;
        float3 offset=0;
        [branch] if(max(w.x,max(w.y,w.z))<1)
            offset=w.x*projectCorner(p,a)+w.y*projectCorner(p,b)+w.z*projectCorner(p,c);
        // Bounded Phong projection leaves original control vertices fixed.
        v.vertex=float4(p+.89*offset,1);
        v.normal=w.x*a.n+w.y*b.n+w.z*c.n;
        v.color=w.x*a.data+w.y*b.data+w.z*c.data;
        v.texcoord.xy=w.x*a.uv+w.y*b.uv+w.z*c.uv;
        v.texcoord1.xyz=w.x*a.rest+w.y*b.rest+w.z*c.rest;
        v.texcoord2.xyz=w.x*a.bind+w.y*b.bind+w.z*c.bind;
        v.texcoord3=w.x*a.visibility+w.y*b.visibility+w.z*c.visibility;
        [branch] if(v.color.b==0)return vertex10(v);
        // Use the same signed curvature as the material. Interpolate a
        // displacement vector per corner so shared edges agree at all LODs.
        float3 ridgeVector=w.x*a.n*(a.data.a-.502)*a.data.b+
                           w.y*b.n*(b.data.a-.502)*b.data.b+
                           w.z*c.n*(c.data.a-.502)*c.data.b;
        float millimetres=lerp(6.35,1.88,smoothstep(1.43,1.56,v.texcoord1.y));
        v.vertex.xyz+=ridgeVector*(millimetres*.001);
        [branch] if(v.texcoord1.y>1.36&&_ContactQuality>.5){
            float3 center=float3((_Eyes.x+_Eyes.y)*.5,_Eyes.z,(_Eyes.w+_OtherEye)*.5);
            float spacing=max(1,_Eyes.y-_Eyes.x);
            float3 face=(v.texcoord1.xyz*float3(1000,1000,-1000)-center)*(64/spacing);
            float move=faceRelief(face,_Fighter,_Blink,_Effort)*(.001*spacing/64);
            // Seam vertices have zero displacement even where normals differ.
            float3 direction=w.x*a.n*a.data.b+w.y*b.n*b.data.b+w.z*c.n*c.data.b;
            v.vertex.xyz+=direction*move;
        }

        // The wider relief field separates overlapping folds, embossing and
        // helmet ridges. Seam displacements are zero on both UV islands.
        float3 detail=w.x*a.n*a.data.b*a.visibility.w+
                      w.y*b.n*b.data.b*b.visibility.w+
                      w.z*c.n*c.data.b*c.visibility.w;
        float headBand=1-smoothstep(.07,.18,abs(v.texcoord1.y-.001*_Eyes.z));
        v.vertex.xyz+=detail*lerp(.00445,.00148,headBand);
        // Pull fine tooling from the original texture in the domain stage.
        // Fade the texture term completely along any split edge.
        // The smoothstep below gives exactly zero up to .02.
        [branch] if(_ContactQuality>.5 && v.color.b>.02){
            float3 dye=tex2Dlod(_MainTex,float4(v.texcoord.xy,0,1)).rgb;
            float3 mean=tex2Dlod(_MainTex,float4(v.texcoord.xy,0,3.5)).rgb;
            float height=dot((dye-mean)/(.10+mean),float3(.24,.65,.11));
            float mask=smoothstep(.02,.88,v.color.b);
            v.vertex.xyz+=v.normal*(clamp(height,-.7,.7)*mask*lerp(.00245,.00064,headBand));
        }

        return vertex10(v);
      }
      // Keep the shoe cutout in the depth pass. The identical displaced
      // geometry then rejects hidden fabric, hair and armour before shading.
      half4 coverage(StageVertex IN) : SV_Target {
        if(_ShoeCut>0)clip(IN.rest.y-_ShoeCut);
        return 0;
      }
    ENDCG
    Pass {
      Tags {"LightMode"="Always"}
      ColorMask 0 ZWrite On ZTest LEqual
      CGPROGRAM
      #pragma editor_sync_compilation
      #pragma target 4.6
      #pragma vertex controlPoint
      #pragma hull refine
      #pragma domain evaluateSurface
      #pragma fragment coverage
      ENDCG
    }
    Pass {
      Tags {"LightMode"="ForwardBase"}
      ZWrite Off ZTest Equal
      CGPROGRAM
      #pragma editor_sync_compilation
      #pragma target 4.6
      #pragma vertex controlPoint
      #pragma hull refine
      #pragma domain evaluateSurface
      #pragma fragment shadeVisible
      #pragma multi_compile_local_fragment __ SCULPT_MENPO SCULPT_NORSE SCULPT_OPERATOR
      #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
      // A late depth test would run the full material under other layers.
      // No depth/stencil writes in this pass, so the shoe clip is safe.
      #if defined(SHADER_API_D3D11)
      [earlydepthstencil]
      #endif
      float4 shadeVisible(StageVertex IN):SV_Target {return fragment10(IN);}
      ENDCG
    }
    UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
