using System.Collections.Generic;
using UnityEngine;
namespace Gladiators {
    internal sealed partial class FighterView {
        sealed partial class FieldBody {
            // Identify separate shells after welding exact UV splits. The raw
            // asset, index numbering and baked illumination remain untouched.
            int[] CleanShells(int[] triangles){
                var parent=new int[source.Length];
                var unique=new Dictionary<Vector3,int>();
                int Root(int a){
                    while(a!=parent[a]){parent[a]=parent[parent[a]];a=parent[a];}
                    return a;
                }
                for(int i=0;i<source.Length;i++){
                    if(!unique.TryGetValue(source[i],out int first)){
                        first=i;unique.Add(source[i],i);
                    }
                    parent[i]=first;
                }
                for(int i=0;i<triangles.Length;i+=3){
                    int a=Root(triangles[i]);
                    parent[Root(triangles[i+1])]=a;parent[Root(triangles[i+2])]=a;
                }
                var counts=new int[source.Length];
                var bounds=new Bounds[source.Length];
                for(int i=0;i<source.Length;i++){
                    int k=Root(i);
                    if(counts[k]++==0)bounds[k]=new Bounds(source[i],Vector3.zero);
                    else bounds[k].Encapsulate(source[i]);
                }
                var intact=new List<int>(triangles.Length);
                for(int i=0;i<triangles.Length;i+=3){
                    var k=Root(triangles[i]);
                    var box=bounds[k];
                    // A second hanging shell spans both legs over a complete base.
                    if(identity==51 && box.size.x>.6f && box.min.y>.3f && box.max.y<1.08f)continue;
                    // Floating scan islands on the medial knee and ankle.
                    if(identity==56 && counts[k]<28 && box.max.y<.62f && Mathf.Abs(box.center.x)<.075f)continue;
                    intact.Add(triangles[i]);intact.Add(triangles[i+1]);intact.Add(triangles[i+2]);
                }
                return intact.ToArray();
            }
            // The dobok's inner cuffs are double-sided. Both layers had been
            // pinched together along the medial scan cut, creating a narrow
            // run of reversed triangles. Set their crease on one rounded last.
            void ShapeCuffs(){
                for(int i=0;i<source.Length;i++){
                    ref var p=ref source[i];
                    float x=Mathf.Abs(p.x);
                    float blend=Ramp(.18f,.201f,p.y)*Ramp(.345f,.267f,p.y)*Ramp(.076f,.047f,x);
                    if(blend<=0)continue;
                    float z=p.z-.036f;
                    float sign=p.x>0?1:-1;
                    float w=blend*Ramp(.094f,.046f,Mathf.Abs(z));
                    float radius=.085f;
                    float d=Mathf.Sqrt(Mathf.Max(.0003f,radius*radius-z*z));
                    p.x=Mathf.Lerp(p.x,sign*(.120f-d),w*.85f);
                    var smooth=new Vector3(-sign*d,-.006f,z).normalized;
                    normal[i]=Vector3.Lerp(normal[i],smooth,w).normalized;
                }
            }
            void FitWrap(){
                for(int i=0;i<source.Length;i++){
                    ref Vector3 p=ref source[i];
                    if(p.y<.145f){
                        p.x=Mathf.Lerp(p.x,bind[leg[p.x<0?0:1]+2].x,.12f*Ramp(.145f,.07f,p.y));continue;
                    }
                    float x=Mathf.Abs(p.x);
                    if(x>.425f||p.y<.32f||p.y>1.04f)continue;
                    float center=Ramp(.176f,.062f,x);
                    float band=p.y-.106f*x+.015f*Mathf.Cos(10*p.x);
                    float height=Ramp(.61f,.654f,band)*Ramp(.812f,.776f,band);
                    // Form the belt on the contiguous body surface. Offsets
                    // follow the girth, including under a forward lean.
                    var radial=new Vector3(p.x*.87f,0,p.z-.048f).normalized;
                    p+=radial*(.014f*height);
                    float tie=center*Ramp(.42f,.59f,p.y);
                    float waistband=Ramp(.578f,.785f,p.y);
                    float support=Mathf.Max(tie,waistband);
                    if(support<.002f)continue;
                    int off=4*i;
                    // Pin the centre to the pelvis, feather out into the ipsilateral
                    // thigh. Preserve the native lateral weighting below the wrap.
                    float old=0;
                    for(int j=off;j<off+4;j++)
                        if(joints[j]<=chest)old+=weights[j]*(1f/255);
                    int pin=Mathf.RoundToInt(255*Mathf.Lerp(old,1,support));
                    joints[off]=(byte)hips;weights[off]=(byte)pin;
                    joints[off+1]=(byte)leg[p.x<0?0:1];weights[off+1]=(byte)(255-pin);
                    weights[off+2]=weights[off+3]=0;
                }
            }
            // Rest-space seam welds include UV splits. All data is local to a body,
            // built once at load; the solve never advances a second physics clock.
            struct Stitch {internal int a,b;internal float rest;}
            struct Seam {internal int a,b;}
            Stitch[] seams;
            Seam[] splits;
            float[] drapeMask;
            int[] folds;
            Vector3[] sum;
            void Tailor(int[] triangles){
                var shared=new Dictionary<Vector3,int>();
                var joins=new List<Seam>();
                var edges=new List<Stitch>();
                var seen=new HashSet<long>();
                var indices=new List<int>();
                drapeMask=new float[source.Length];
                var index=new int[source.Length];
                sum=new Vector3[source.Length];
                for(int i=0;i<source.Length;i++){
                    var p=source[i];index[i]=i;
                    float mask=Ramp(.21f,.376f,p.y)*Ramp(1.04f,.854f,p.y)*Ramp(.424f,.344f,Mathf.Abs(p.x));
                    if(mask<.001f)continue;
                    if(shared.TryGetValue(p,out int id)){
                        index[i]=id;joins.Add(new Seam{a=id,b=i});continue;
                    }
                    shared.Add(p,i);
                    drapeMask[i]=mask;
                    indices.Add(i);
                }
                for(int i=0;i<triangles.Length;i+=3)for(int j=0;j<3;j++){
                    int a=index[triangles[i+j]],b=index[triangles[i+(j+1)%3]];
                    if((drapeMask[a]+drapeMask[b])<.001f||a==b)continue;
                    long key=((long)Mathf.Min(a,b)<<32)+(uint)Mathf.Max(a,b);
                    if(!seen.Add(key))continue;
                    float rest=(source[a]-source[b]).magnitude;
                    if(rest>.0001f&&rest<.13f)edges.Add(new Stitch{a=a,b=b,rest=rest});
                }
                seams=edges.ToArray();splits=joins.ToArray();folds=indices.ToArray();
            }
            void SettleFolds(Matrix4x4 pelvis){
                // Soft strain limits act only on compressed or stretched strips. A
                // weak bending constraint rounds collapsed folds instead of ironing
                // every sculpted crease flat. Both sides see the same input pose.
                foreach(int i in folds)sum[i]=Vector3.zero;
                bool wrap=identity==51;
                int passes=wrap||identity==56?3:1;
                for(int pass=0;pass<passes;pass++){
                    foreach(var s in seams){
                        Vector3 d=world[s.b]-world[s.a];
                        float l2=d.sqrMagnitude,rest2=s.rest*s.rest;
                        if(l2>rest2*.73f&&l2<rest2*1.34f)continue;
                        float l=Mathf.Sqrt(l2);
                        float limit=s.rest*(l2<rest2?.864f:1.149f);
                        Vector3 correction=d*(1-limit/Mathf.Max(.00015f,l));
                        sum[s.a]+=correction;sum[s.b]-=correction;
                    }
                    foreach(int i in folds){
                        var delta=Vector3.ClampMagnitude(sum[i]*.112f,.009f);
                        world[i]+=delta*drapeMask[i];sum[i]=Vector3.zero;
                    }
                }
                if(wrap){
                    foreach(int i in folds){
                        var p=source[i];
                        float band=Ramp(.24f,.098f,Mathf.Abs(p.x))*Ramp(.53f,.632f,p.y);
                        if(band>.001f)world[i]=Vector3.Lerp(world[i],pelvis.MultiplyPoint3x4(p),band*.82f);
                    }
                }
                foreach(var pair in splits)world[pair.b]=world[pair.a];
            }
        }
    }
}
