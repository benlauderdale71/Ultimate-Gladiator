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
    Pass {
      Tags {"LightMode"="ForwardBase"}
      Cull Off
      CGPROGRAM
      #pragma editor_sync_compilation
      #pragma target 4.6
      #pragma vertex controlPoint
      #pragma hull refine
      #pragma domain evaluateSurface
      #pragma fragment fragment10
      #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
      #include "WarriorPass.cginc"

      struct Corner {
        float4 p:INTERNALTESSPOS;
        float3 n:NORMAL;
        float2 uv:TEXCOORD0;
        float3 rest:TEXCOORD1;
        float3 bind:TEXCOORD2;
        float4 data:COLOR;
        float4 visibility:TEXCOORD3;
      };
      Corner controlPoint(appdata_full v){
        Corner o;
        o.p=v.vertex;o.n=v.normal;o.uv=v.texcoord.xy;
        o.rest=v.texcoord1.xyz;o.bind=v.texcoord2.xyz;o.data=v.color;o.visibility=v.texcoord3;
        return o;
      }
      struct Factors { float outer[3]:SV_TessFactor; float inner:SV_InsideTessFactor; };
      float splits(Corner a,Corner b){
        // Evaluate the shared edge in pixels independently of triangle order.
        float span=length(mul((float3x3)UNITY_MATRIX_MV,a.p.xyz-b.p.xyz).xy);
        float pixels=span*_ScreenParams.y/max(.01,unity_OrthoParams.y);
        float facial=1-smoothstep(.073,.16,abs(.5*(a.rest.y+b.rest.y)-.001*_Eyes.z));
        float spanLimit=lerp(_Preview>.5?6.0:10.0,_Preview>.5?2.8:5.5,facial);
        float y=(a.rest.y+b.rest.y)*.5;
        float joint=max(1-smoothstep(.10,.24,y),1-smoothstep(.05,.174,abs(y-.50)));
        spanLimit*=1-.28*joint;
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
        float3 p=w.x*a.p.xyz+w.y*b.p.xyz+w.z*c.p.xyz;
        float3 offset=w.x*projectCorner(p,a)+w.y*projectCorner(p,b)+w.z*projectCorner(p,c);
        // Bounded Phong projection leaves original control vertices fixed.
        v.vertex=float4(p+.74*offset,1);
        v.normal=w.x*a.n+w.y*b.n+w.z*c.n;
        v.color=w.x*a.data+w.y*b.data+w.z*c.data;
        v.texcoord.xy=w.x*a.uv+w.y*b.uv+w.z*c.uv;
        v.texcoord1.xyz=w.x*a.rest+w.y*b.rest+w.z*c.rest;
        // Use the same signed curvature as the material. Interpolate a
        // displacement vector per corner so shared edges agree at all LODs.
        float3 ridgeVector=w.x*a.n*(a.data.a-.502)*a.data.b+
                           w.y*b.n*(b.data.a-.502)*b.data.b+
                           w.z*c.n*(c.data.a-.502)*c.data.b;
        float millimetres=lerp(5.2,1.65,smoothstep(1.43,1.56,v.texcoord1.y));
        v.vertex.xyz+=ridgeVector*(millimetres*.001);
        if(v.texcoord1.y>1.36&&_ContactQuality>.5){
            float3 center=float3((_Eyes.x+_Eyes.y)*.5,_Eyes.z,(_Eyes.w+_OtherEye)*.5);
            float spacing=max(1,_Eyes.y-_Eyes.x);
            float3 face=(v.texcoord1.xyz*float3(1000,1000,-1000)-center)*(64/spacing);
            float move=faceRelief(face,_Fighter,_Blink,_Effort)*(.001*spacing/64);
            // Seam vertices have zero displacement even where normals differ.
            float3 direction=w.x*a.n*a.data.b+w.y*b.n*b.data.b+w.z*c.n*c.data.b;
            v.vertex.xyz+=direction*move;
        }
        v.texcoord3=w.x*a.visibility+w.y*b.visibility+w.z*c.visibility;
        // The wider relief field separates overlapping folds, embossing and
        // helmet ridges. Seam displacements are zero on both UV islands.
        float3 detail=w.x*a.n*a.data.b*a.visibility.w+
                      w.y*b.n*b.data.b*b.visibility.w+
                      w.z*c.n*c.data.b*c.visibility.w;
        float headBand=1-smoothstep(.07,.18,abs(v.texcoord1.y-.001*_Eyes.z));
        v.vertex.xyz+=detail*lerp(.0038,.00125,headBand);
        // Pull fine tooling from the original texture in the domain stage.
        // Fade the texture term completely along any split edge.
        if(_ContactQuality>.5 && v.color.b>.01){
            float3 dye=tex2Dlod(_MainTex,float4(v.texcoord.xy,0,1)).rgb;
            float3 mean=tex2Dlod(_MainTex,float4(v.texcoord.xy,0,3.5)).rgb;
            float height=dot((dye-mean)/(.10+mean),float3(.24,.65,.11));
            float mask=smoothstep(.02,.88,v.color.b);
            v.vertex.xyz+=v.normal*(clamp(height,-.7,.7)*mask*lerp(.00185,.00048,headBand));
        }
        v.texcoord2.xyz=w.x*a.bind+w.y*b.bind+w.z*c.bind;
        return vertex10(v);
      }
      ENDCG
    }
    UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
