using System.Collections.Generic;
using UnityEngine;
namespace Gladiators {
    internal sealed partial class FighterView {
#if UNITY_EDITOR
        // Roster review only. Both readings share the same pose and exact
        // welded edge set, excluding miniature scan edges shorter than 3 mm.
        internal static bool inspectFabric;
        internal void MeasureFabric(out int edges,out float previousPeak,out float finalPeak,
                                    out float previousExcess,out float finalExcess){
            edges=0;previousPeak=finalPeak=previousExcess=finalExcess=0;
            if(!inspectFabric||fieldBody==null)return;
            edges=fieldBody.edgeCount;
            previousPeak=fieldBody.priorRatio;finalPeak=fieldBody.afterRatio;
            previousExcess=fieldBody.priorExcess;finalExcess=fieldBody.afterExcess;
        }
#endif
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
            // Rest-space back vents on the two knights' surcoats. Their
            // inner trousers are separate meshes, including under the split.
            struct Vent {internal int vertex;internal float amount;}
            Vent[] vents=System.Array.Empty<Vent>();
            // The Varangian's boots, trousers and coat are joined above the
            // belt. Flood-fill below it so a boot cannot drag a gold hem.
            // On the Templar use the same cut to find the suspended scabbard.
            int[] underCoat=System.Array.Empty<int>(),freeHem=System.Array.Empty<int>();
            int[] sheath=System.Array.Empty<int>();
            void MapPanels(int[] triangles,int[] weld){
                if(identity!=22&&identity!=15)return;
                float cut=identity==22?.776f:.73f;
                var root=(int[])weld.Clone();
                int Find(int i){
                    while(root[i]!=i){root[i]=root[root[i]];i=root[i];}
                    return i;
                }
                for(int i=0;i<triangles.Length;i+=3)for(int k=0;k<3;k++){
                    int a=triangles[i+k],b=triangles[i+(k+1)%3];
                    if(source[a].y<cut&&source[b].y<cut)root[Find(a)]=Find(b);
                }
                var low=new float[source.Length];
                for(int j=0;j<low.Length;j++)low[j]=1;
                for(int j=0;j<source.Length;j++){
                    int k=Find(j);
                    low[k]=Mathf.Min(low[k],identity==15?source[j].x:source[j].y);
                }
                var legs=new List<int>();var fabric=new List<int>();var prop=new List<int>();
                foreach(int j in folds){
                    if(source[j].y>=cut)continue;
                    float bottom=low[Find(j)];
                    if(identity==15){if(bottom<-.32f)prop.Add(j);}
                    else if(bottom<.10f)legs.Add(j);
                    else if(bottom>.24f&&bottom<.36f)fabric.Add(j);
                }
                underCoat=legs.ToArray();freeHem=fabric.ToArray();sheath=prop.ToArray();
            }
            void DressGuard(Matrix4x4 pelvis,Matrix4x4 support,float kick){
                foreach(int i in underCoat){
                    var p=source[i];
                    int thigh=leg[p.x<0?0:1];
                    float joint=bind[thigh+1].y;
                    // The baked knee guard inherited up to a third of the
                    // pelvis motion. Let it follow the actual hinge instead.
                    var a=transform[thigh].MultiplyPoint3x4(p);
                    var b=transform[thigh+1].MultiplyPoint3x4(p);
                    var boot=Vector3.Lerp(a,b,Ramp(joint+.081f,joint-.068f,p.y));
                    float amount=Ramp(.214f,.305f,p.y)*Ramp(.776f,.627f,p.y);
                    world[i]=Vector3.Lerp(world[i],boot,amount*kick);
                }
                foreach(int i in freeHem){
                    var p=source[i];
                    float drop=Ramp(.774f,.412f,p.y);
                    // Lay the rear edge on the supporting thigh, with its
                    // original longitudinal trim and a loose lower corner.
                    var hang=Vector3.Lerp(pelvis.MultiplyPoint3x4(p),support.MultiplyPoint3x4(p),.53f*drop);
                    world[i]=Vector3.Lerp(world[i],hang+trailing[0]*hems[i],drop*kick);
                }
            }
            void SwingSheath(float kick){
                // Rigid turn about the hanger. The sheath should follow
                // gravity instead of projecting along the trailing thigh.
                var thigh=transform[leg[0]];
                var hinge=thigh.MultiplyPoint3x4(new Vector3(-.231f,.725f,-.029f));
                var tip=thigh.MultiplyPoint3x4(new Vector3(-.371f,.533f,.256f));
                var tilt=Quaternion.RotateTowards(Quaternion.identity,
                    Quaternion.FromToRotation(tip-hinge,Vector3.down),33f*kick);
                foreach(int i in sheath){
                    var p=source[i];
                    var target=hinge+tilt*(thigh.MultiplyPoint3x4(p)-hinge);
                    world[i]=Vector3.Lerp(world[i],target,Ramp(.728f,.675f,p.y)*Ramp(0,.24f,kick));
                }
            }
            void MapVents(int[] triangles,int[] weld){
                if(identity!=15&&identity!=16)return;
                var parent=new int[source.Length];
                for(int i=0;i<parent.Length;i++)parent[i]=weld[i];
                int Find(int i){
                    while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}
                    return i;
                }
                for(int i=0;i<triangles.Length;i+=3){
                    int a=Find(triangles[i]);
                    parent[Find(triangles[i+1])]=a;parent[Find(triangles[i+2])]=a;
                }
                var bounds=new Bounds[source.Length];
                var counts=new int[source.Length];
                for(int i=0;i<source.Length;i++){
                    int k=Find(i);
                    if(counts[k]++==0)bounds[k]=new Bounds(source[i],Vector3.zero);
                    else bounds[k].Encapsulate(source[i]);
                }
                var points=new List<Vent>();
                foreach(int i in folds){
                    var box=bounds[Find(i)];
                    if(box.min.y<.22f||box.min.y>.54f||box.max.y<.94f)continue;
                    var p=source[i];
                    float back=identity==16&&box.min.z>=0?1:Ramp(-.05f,.192f,p.z-bind[hips].z);
                    float amount=back*Ramp(bind[hips].y+.014f,bind[hips].y-.23f,p.y);
                    if(amount>.001f)points.Add(new Vent{vertex=i,amount=amount});
                }
                vents=points.ToArray();
            }
            float ReleaseVent(Matrix4x4 pelvis){
                // A front kick should pull the front of a coat. The free
                // back panel can hang against the trailing thigh instead.
                var up=pelvis.MultiplyVector(Vector3.up).normalized;
                float Lift(int side){
                    int thigh=leg[side];
                    var down=transform[thigh].MultiplyVector(bind[thigh+1]-bind[thigh]);
                    return Vector3.Dot(down.normalized,up);
                }
                float r=Lift(0),l=Lift(1);
                float load=Ramp(-.89f,-.23f,Mathf.Max(r,l));
                float kick=load*Ramp(.19f,.80f,Mathf.Abs(r-l));
                if(kick<.001f)return load;
                var support=transform[leg[r>l?1:0]];
                if(identity==22)DressGuard(pelvis,support,kick);
                foreach(var vent in vents){
                    int i=vent.vertex;
                    var p=source[i];
                    var hang=Vector3.Lerp(pelvis.MultiplyPoint3x4(p),support.MultiplyPoint3x4(p),.56f);
                    world[i]=Vector3.Lerp(world[i],hang+trailing[0]*hems[i],vent.amount*kick*.52f);
                }
                if(identity==15)SwingSheath(kick);
                return load;
            }
#if UNITY_EDITOR
            internal int edgeCount;
            internal float priorRatio,afterRatio,priorExcess,afterExcess;
            void ReadStretch(out float ratio,out float excess){
                edgeCount=0;ratio=0;excess=0;
                foreach(var s in seams){
                    if(s.rest<.003f)continue;
                    float span=(world[s.b]-world[s.a]).magnitude;
                    ratio=Mathf.Max(ratio,span/s.rest);
                    excess+=Mathf.Max(0,span-s.rest*1.2f);
                    edgeCount++;
                }
            }
#endif
            void LimitStretch(float load){
                // Project taut edges directly, alternating the order to avoid
                // a one-sided fabric bias. Unlike averaging every incident
                // edge, a single taut stitch has leverage even at a busy seam.
                // Pin the fade into the belt and boots. Compression is left
                // to the bend pass, so the cloth can still fold.
                // Spend extra passes only during deep hip flexion. Feather
                // the last pass to keep corrections continuous on the return.
                float budget=4+5*load;
                for(int pass=0;pass<budget;pass++){
                    float strength=.98f*Mathf.Min(1,budget-pass);
                    bool reverse=(pass&1)!=0;
                    int end=reverse?-1:seams.Length;
                    int step=reverse?-1:1;
                    for(int i=reverse?seams.Length-1:0;i!=end;i+=step){
                        ref var s=ref seams[i];
                        var d=world[s.b]-world[s.a];
                        float len2=d.sqrMagnitude,limit=1.079f*s.rest;
                        if(len2<=limit*limit)continue;
                        float a=drapeMask[s.a],b=drapeMask[s.b];
                        float len=Mathf.Sqrt(len2);
                        float correction=Mathf.Min(.019f,len-limit)*strength;
                        d*=correction/(len*Mathf.Max(1,a+b));
                        world[s.a]+=d*a;
                        world[s.b]-=d*b;
                    }
                }
            }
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
                MapVents(triangles,index);
                MapPanels(triangles,index);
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
#if UNITY_EDITOR
                if(inspectFabric)ReadStretch(out priorRatio,out priorExcess);
#endif
                LimitStretch(ReleaseVent(pelvis));
#if UNITY_EDITOR
                if(inspectFabric)ReadStretch(out afterRatio,out afterExcess);
#endif
                FoldNormals();
                foreach(var pair in splits){
                    world[pair.b]=world[pair.a];
                    if(Vector3.Dot(direction[pair.a],direction[pair.b])>.7f)direction[pair.b]=direction[pair.a];
                }
            }
        }
    }
}
