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
            Stitch[] seams,diagonals;
            float[] mobility;
            Seam[] splits;
            float[] drapeMask;
            int[] folds;
            Vector3[] sum;
            // Resolve adjacent bone pairs once in bind space. Limiting the
            // solve to pairs keeps rigid armor, fingers and loose panels free.
            struct Hinge {
                internal int vertex,parent,child;
                internal float ratio,weight,limit;
            }
            Hinge[] hinges;
            struct Patch {internal int a,b,c;}
            Patch[] patches;
            int[] shaded;
            void IndexHinges(int[] triangles,int[] welded){
                var entries=new List<Hinge>();
                var affected=new bool[source.Length];
                var faces=new List<Patch>();
                var vertices=new List<int>();
                void Pair(int i,int parent,int child,float radius,float limit){
                    float a=0,b=0;
                    for(int k=i*4;k<i*4+4;k++){
                        if(joints[k]==parent)a+=weights[k];
                        else if(joints[k]==child)b+=weights[k];
                    }
                    if(a<3||b<3)return;
                    float d=Vector3.Distance(source[i],bind[child]);
                    float strength=Ramp(radius,radius*.59f,d)*Ramp(122,244,a+b);
                    if(strength<.001f)return;
                    entries.Add(new Hinge{vertex=i,parent=parent,child=child,
                        ratio=b/(a+b),weight=strength*(a+b)/255f,limit=limit});
                    affected[welded[i]]=true;
                }
                for(int i=0;i<source.Length;i++){
                    int s=source[i].x<0?0:1;
                    // Restore shoulder and ankle volume at the margins of a sleeve or boot too.
                    Pair(i,chest,arm[s],.158f,.010f);
                    Pair(i,leg[s]+1,leg[s]+2,.096f,.008f);
                    Pair(i,arm[s],arm[s]+1,.153f,.016f);
                    Pair(i,arm[s]+1,arm[s]+2,.092f,.008f);
                    Pair(i,leg[s],leg[s]+1,.174f,.017f);
                    Pair(i,hips,leg[s],.206f,.012f);
                    if(drapeMask[i]>.02f)affected[welded[i]]=true;
                }
                for(int j=0;j<triangles.Length;j+=3){
                    int a=welded[triangles[j]],b=welded[triangles[j+1]],c=welded[triangles[j+2]];
                    if(!affected[a]&&!affected[b]&&!affected[c])continue;
                    faces.Add(new Patch{a=a,b=b,c=c});
                }
                for(int i=0;i<affected.Length;i++)if(affected[i])vertices.Add(i);
                hinges=entries.ToArray();patches=faces.ToArray();shaded=vertices.ToArray();
            }
            void RestoreHinges(){
                foreach(var h in hinges){
                    // A linear blend shortens the radius from the hinge.
                    // Recover that loss while retaining each bone's actual
                    // longitudinal scale. Bound the lift near a tight fold.
                    var r=source[h.vertex]-bind[h.child];
                    var a=transform[h.parent].MultiplyVector(r);
                    var b=transform[h.child].MultiplyVector(r);
                    var chord=Vector3.LerpUnclamped(a,b,h.ratio);
                    float target=Mathf.LerpUnclamped(a.magnitude,b.magnitude,h.ratio);
                    float length=chord.magnitude;
                    float gain=Mathf.Min(h.limit,.79f*(target-length));
                    world[h.vertex]+=chord*(h.weight*gain/Mathf.Max(.017f,length));
                }
            }
            void FoldNormals(){
                foreach(int i in shaded)sum[i]=Vector3.zero;
                foreach(var t in patches){
                    var n=Vector3.Cross(world[t.b]-world[t.a],world[t.c]-world[t.a]);
                    sum[t.a]+=n;sum[t.b]+=n;sum[t.c]+=n;
                }
                foreach(int i in shaded){
                    var n=sum[i];
                    if(n.sqrMagnitude<1e-13f)continue;
                    n/=Mathf.Sqrt(n.sqrMagnitude);
                    if(Vector3.Dot(n,direction[i])<0)n=-n;
                    direction[i]=Vector3.Lerp(direction[i],n,.46f).normalized;
                }
            }
            void Tailor(int[] triangles){
                var shared=new Dictionary<Vector3,int>();
                var joins=new List<Seam>();
                var edges=new List<Stitch>();
                var seen=new Dictionary<long,int>();
                var spans=new List<Stitch>();
                var degree=new int[source.Length];
                mobility=new float[source.Length];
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
                    int tip=index[triangles[i+(j+2)%3]];
                    if(seen.TryGetValue(key,out int previous)){
                        // One bend constraint across each connected pair of
                        // panels. Never sew together nearby unrelated layers.
                        float span=(source[previous]-source[tip]).magnitude;
                        if(span>.006f&&span<.085f&&drapeMask[previous]*drapeMask[tip]>.06f&&
                           Vector3.Dot(normal[previous],normal[tip])>.33f)
                            spans.Add(new Stitch{a=previous,b=tip,rest=span});
                        continue;
                    }
                    seen.Add(key,tip);
                    degree[a]++;degree[b]++;
                    float rest=(source[a]-source[b]).magnitude;
                    if(rest>.0001f&&rest<.13f)edges.Add(new Stitch{a=a,b=b,rest=rest});
                }
                seams=edges.ToArray();splits=joins.ToArray();folds=indices.ToArray();
                diagonals=spans.ToArray();
                for(int j=0;j<source.Length;j++)mobility[j]=drapeMask[j]*.86f/Mathf.Max(4,degree[j]);
                IndexHinges(triangles,index);
            }
            void SettleFolds(Matrix4x4 pelvis){
                // Soft strain limits act only on compressed or stretched strips. A
                // weak bending constraint rounds collapsed folds instead of ironing
                // every sculpted crease flat. Both sides see the same input pose.
                foreach(int i in folds)sum[i]=Vector3.zero;
                bool wrap=identity==51;
                if(wrap){
                    foreach(int i in folds){
                        var p=source[i];
                        float band=Ramp(.24f,.098f,Mathf.Abs(p.x))*Ramp(.53f,.632f,p.y);
                        if(band>.001f)world[i]=Vector3.Lerp(world[i],pelvis.MultiplyPoint3x4(p),band*.82f);
                    }
                }
                int passes=wrap||identity==56||identity==49?4:2;
                for(int pass=0;pass<passes;pass++){
                    foreach(var s in seams){
                        Vector3 d=world[s.b]-world[s.a];
                        float l2=d.sqrMagnitude,rest2=s.rest*s.rest;
                        if(l2>rest2*.7225f&&l2<rest2*1.2321f)continue;
                        float l=Mathf.Sqrt(l2);
                        float limit=s.rest*(l2<rest2?.85f:1.11f);
                        Vector3 correction=d*(1-limit/Mathf.Max(.00015f,l));
                        sum[s.a]+=correction;sum[s.b]-=correction;
                    }
                    if(pass==0)foreach(var span in diagonals){
                        var d=world[span.b]-world[span.a];
                        float r=d.sqrMagnitude,base2=span.rest*span.rest;
                        if(r>base2*.46f&&r<base2*1.44f)continue;
                        float q=span.rest*(r<base2?.68f:1.2f);
                        var bend=d*(.24f*(1-q/Mathf.Max(.0005f,Mathf.Sqrt(r))));
                        sum[span.a]+=bend;sum[span.b]-=bend;
                    }
                    foreach(int i in folds){
                        var delta=Vector3.ClampMagnitude(sum[i]*mobility[i],.0075f);
                        world[i]+=delta;sum[i]=Vector3.zero;
                    }
                }
                FoldNormals();
                foreach(var pair in splits){
                    world[pair.b]=world[pair.a];
                    if(Vector3.Dot(direction[pair.a],direction[pair.b])>.7f)direction[pair.b]=direction[pair.a];
                }
            }
        }
    }
}
