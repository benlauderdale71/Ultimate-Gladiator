using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        sealed partial class FieldBody {
            // Keep the authored skeleton and cloth connectivity. Subdivide the
            // rendered head only, using the same splits on both sides of a seam.
            struct Span {
                internal int a,b;
                internal Vector3 lift;
            }
            struct Expression {
                internal int i;
                internal Vector3 rest, strain, breath;
            }
            Span[] spans;
            Expression[] expression;
            Vector3[] portrait,shading;

            void RefineHead(int[] triangles,Vector2[] uv,Color32[] shade) {
                Vector3 left=material.GetVector("_FieldL"),right=material.GetVector("_FieldR");
                float unit=Mathf.Clamp((right.x-left.x)/64f,.81f,1.48f);
                Vector3 origin=bind[head]+Vector3.Scale((left+right)*.0005f,new Vector3(1,1,-1));
                var inHead=new bool[source.Length];
                var edges=new Dictionary<(int,int),int>();
                var bent=new List<Span>();
                var output=new List<int>(triangles.Length+6000);
                var motion=new List<Expression>();
                var region=new List<Vector4>();
                mesh.GetUVs(3,region);
                // Position averaged normals make the added midpoint identical
                // on coincident UV edges even when tangents disagree.
                var sums=new Dictionary<Vector3,Vector3>();
                for(int i=0;i<source.Length;i++){
                    var p=source[i]-origin;
                    if(Mathf.Abs(p.x)>.122f*unit || Mathf.Abs(p.y)>.155f*unit ||
                       p.z>.155f*unit || p.z<-.082f*unit)continue;
                    inHead[i]=true;
                    sums.TryGetValue(source[i],out var old);
                    sums[source[i]]=old+normal[i];
                }
                int Edge(int a,int b){
                    if(!inHead[a]||!inHead[b])return -1;
                    if(a>b)(a,b)=(b,a);
                    if(edges.TryGetValue((a,b),out int index))return index;
                    var ab=source[b]-source[a];
                    if(ab.sqrMagnitude<.000003f||ab.sqrMagnitude>.0016f)return -1;
                    Vector3 na=sums[source[a]].normalized,nb=sums[source[b]].normalized;
                    float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.51f,.88f,Vector3.Dot(na,nb)));
                    // Cubic point-normal patch along a boundary at t=0.5.
                    var lift=(nb*Vector3.Dot(ab,nb)-na*Vector3.Dot(ab,na))*(.125f*blend);
                    index=source.Length+bent.Count;
                    edges.Add((a,b),index);
                    bent.Add(new Span{a=a,b=b,lift=Vector3.ClampMagnitude(lift,.0018f)});
                    return index;
                }
                void Tri(int a,int b,int c){output.Add(a);output.Add(b);output.Add(c);}
                void Split(int a,int b,int c,int x,int y){
                    Tri(a,x,c);
                    if(y<0)Tri(x,b,c);
                    else{Tri(x,b,y);Tri(x,y,c);}
                }
                int full=0;
                for(int i=0;i<triangles.Length;i+=3){
                    int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                    int x=Edge(a,b),y=Edge(b,c),z=Edge(c,a);
                    if(x>=0&&y>=0&&z>=0){
                        Tri(a,x,z);Tri(x,b,y);Tri(z,y,c);Tri(x,y,z);full++;
                    }else if(x>=0&&z<0)Split(a,b,c,x,y);
                    else if(y>=0&&x<0)Split(b,c,a,y,z);
                    else if(z>=0&&y<0)Split(c,a,b,z,x);
                    else Tri(a,b,c);
                }
                spans=bent.ToArray();
                int count=source.Length+spans.Length;
                portrait=new Vector3[count];shading=new Vector3[count];
                Array.Copy(source,portrait,source.Length);Array.Copy(normal,shading,normal.Length);
                Array.Resize(ref uv,count);Array.Resize(ref shade,count);
                for(int k=0;k<spans.Length;k++){
                    var span=spans[k];int a=span.a,b=span.b,i=source.Length+k;
                    portrait[i]=(source[a]+source[b])*.5f+span.lift;
                    shading[i]=(normal[a]+normal[b]).normalized;
                    uv[i]=(uv[a]+uv[b])*.5f;
                    shade[i]=Color32.Lerp(shade[a],shade[b],.5f);
                    region.Add((region[a]+region[b])*.5f);
                }
                // These faces have exposed mouths and known eye landmarks.
                // Keep masks, face plates, bands and hanging beards rigid.
                bool open=(identity>=49&&identity<=57)||identity==60||identity==91||
                    identity==3||identity==6||identity==23||identity==30||
                    (identity>=31&&identity<=38)||identity==44||identity==47||
                    identity==59||(identity>=61&&identity<=67)||identity>=101;
                if(open)for(int i=0;i<count;i++){
                    var p=(portrait[i]-origin)*(1000f/unit);
                    float x=Mathf.Abs(p.x),y=p.y;
                    if(x>69 || y>37 || y< -98 || Mathf.Abs(p.z)>46)continue;
                    float Patch(float u,float v,float w,float h){
                        float a=(x-u)/w,b=(y-v)/h;
                        return Mathf.Exp(-a*a-b*b);
                    }
                    float fade=Mathf.SmoothStep(1,0,Mathf.InverseLerp(22,46,Mathf.Abs(p.z)))*
                        Mathf.SmoothStep(1,0,Mathf.InverseLerp(56,69,x));
                    float brow=Patch(27,13,18,7),malar=Patch(39,-27,17,14);
                    float jaw=Patch(19,-77,29,16),wing=Patch(13,-36,7,7);
                    float socket=Patch(32,-2,15,7),lip=Patch(13,-60,13,5);
                    float s=Mathf.Sign(p.x),side=.9f+.1f*Mathf.Sin(identity*7+p.x*.055f);
                    float scale=fade*unit*.001f;
                    if(scale<.00001f)continue;
                    // Raise the cheeks around the eye and set the inner brow.
                    // These offsets follow the face, in eye-normalized millimetres.
                    float inner=Patch(13,14,11,9);
                    float corner=Patch(21,-60,8,6);
                    float pinch=(identity==51?1.25f:.18f+.29f*side);
                    float tilt=identity==51?2.4f:.45f;
                    motion.Add(new Expression {i=i,
                        rest=new Vector3(s*(.85f*malar+.37f*wing-1.6f*pinch*inner),.4f*brow-pinch*(3.1f*inner+1.12f*brow-.85f*malar)-tilt*corner,
                            1.45f*socket-1.12f*brow-1.06f*malar-.66f*lip-pinch*(1.2f*inner+1.14f*brow))*scale,
                        strain=new Vector3(s*(.9f*wing+.52f*jaw-.76f*brow),
                            side*(1.8f*malar-2.26f*brow)+1.24f*jaw-.66f*inner-.84f*corner,
                            -.65f*malar-.98f*jaw+.58f*lip)*scale,
                        breath=new Vector3(s*.36f*wing,-1.21f*jaw,.46f*jaw-.32f*wing)*scale});
                }
                expression=motion.ToArray();
                if(identity==51){
                    CutSinglet(output,ref uv,ref shade,region);
                    count=portrait.Length;
                }
                mesh.Clear();
                if(count>=65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices=portrait;mesh.normals=shading;mesh.uv=uv;
                mesh.SetUVs(1,portrait);mesh.SetUVs(2,shading);mesh.SetUVs(3,region);
                mesh.colors32=shade;mesh.SetTriangles(output,0,false);
                if(identity==51)FitProportions(triangles);
                mesh.bounds=new Bounds(Vector3.up,new Vector3(5,5,5));
#if UNITY_EDITOR
                Debug.Log($"Head fit {identity} patches={full} added={spans.Length} expressions={expression.Length}");
#endif
            }
            void UploadPortrait(FighterView v) {
                var face=transform[head];
                Array.Copy(world,portrait,world.Length);
                Array.Copy(direction,shading,direction.Length);
                for(int k=0;k<spans.Length;k++){
                    var span=spans[k];int i=source.Length+k;
                    portrait[i]=(world[span.a]+world[span.b])*.5f+face.MultiplyVector(span.lift);
                    var sum=direction[span.a]+direction[span.b];
                    shading[i]=sum.sqrMagnitude>.0001f?sum.normalized:direction[span.a];
                }
                float inhale=Mathf.Sin(v.time*(3.14f+v.effort*.94f)+identity*.874f);
                foreach(var e in expression)
                    portrait[e.i]+=face.MultiplyVector(e.rest+e.strain*v.effort+e.breath*inhale);
                // Bounds are fixed at binding and include all possible falls.
                if(identity==51)DrapeRikishi(v);
                mesh.SetVertices(portrait,0,portrait.Length,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
                mesh.SetNormals(shading);
            }
        }
    }
}
