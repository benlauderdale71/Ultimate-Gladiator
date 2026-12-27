using System.Collections.Generic;
using System.Runtime.CompilerServices;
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
                    // The lower trim is carried by the hips. Give it the
                    // same curved binding as the rendered garment so a raised
                    // thigh cannot drag a narrow strip into the groin.
                    float wrapBand=p.y-.106f*x+.015f*Mathf.Cos(10*p.x);
                    if(x<=.425f&&p.y>=.32f&&p.y<=1.04f){
                        float height=Ramp(.61f,.654f,wrapBand)*Ramp(.812f,.776f,wrapBand);
                        var radial=new Vector3(p.x*.87f,0,p.z-.048f).normalized;
                        p+=radial*(.014f*height);
                    }
                    if(p.y>.79f&&p.y<1.32f&&x<.435f&&spine>=0&&spine1>=0){
                        // The scan's thigh weights reached into both ribs,
                        // some as high as the armpit. Transfer that influence
                        // continuously through the torso, preserving any arm
                        // or clavicle shares near the sleeve.
                        int at=i*4;
                        int lo=p.y<bind[spine].y?hips:p.y<bind[spine1].y?spine:spine1;
                        int hi=lo==hips?spine:lo==spine?spine1:chest;
                        int retained=0,count=0;
                        for(int j=at;j<at+4;j++){
                            int link=joints[j];
                            if(link<=chest||link>=Mathf.Min(leg[0],leg[1])||weights[j]==0)continue;
                            joints[at+count]=joints[j];weights[at+count]=weights[j];
                            retained+=weights[j];count++;
                        }
                        int available=Mathf.Max(0,255-retained);
                        if(count<4){
                            int next=count<3?Mathf.RoundToInt(available*Ramp(bind[lo].y,bind[hi].y,p.y)):0;
                            joints[at+count]=(byte)lo;weights[at+count++]=(byte)(available-next);
                            if(count<4){joints[at+count]=(byte)hi;weights[at+count++]=(byte)next;}
                        }
                        while(count<4)weights[at+count++]=0;
                        continue;
                    }
                    if(x>.425f||p.y<.32f||p.y>1.04f)continue;
                    float center=Ramp(.176f,.062f,x);
                    float tie=center*Ramp(.42f,.59f,p.y);
                    float waistband=Mathf.Max(Ramp(.578f,.785f,p.y),.95f*Ramp(.52f,.667f,wrapBand));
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
            // Tensile links only span chains of actual sewn edges. A long
            // link carries the arclength of its path, leaving enough slack
            // for bent cloth even if its endpoints nearly touch at rest.
            struct Tension {
                internal int a,b;
                internal float maxSpan,shareA,shareB;
                // Each pass inspects thousands of slack stitches. Read only
                // their endpoints, and write back only a taut correction.
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                internal float Length2(Vector3[] points){
                    ref var p=ref points[a];ref var q=ref points[b];
                    float x=q.x-p.x,y=q.y-p.y,z=q.z-p.z;
                    return x*x+y*y+z*z;
                }
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                internal void Correct(Vector3[] points,float force){
                    ref var p=ref points[a];ref var q=ref points[b];
                    float x=(q.x-p.x)*force,y=(q.y-p.y)*force,z=(q.z-p.z)*force;
                    p.x+=x*shareA;p.y+=y*shareA;p.z+=z*shareA;
                    q.x-=x*shareB;q.y-=y*shareB;q.z-=z*shareB;
                }
            }
            Tension[] longLinks,nearLinks;
            int[] strained;
            int[] fanStart,fanEdges;
            bool[] pending;
            float[] mobility;
            Seam[] splits;
            float[] drapeMask;
            int[] folds;
            Vector3[] sum;
            // Use a continuous ring of suspensions at the belt. Each has a
            // short upper section and a slower, free hem. A pivot can lift
            // one side while the other side is still swinging back.
            const int Panels=12;
            struct Swing {
                internal Vector3 anchor,velocity,offset,rate;
                internal void Set(Vector3 point){
                    anchor=point;velocity=offset=rate=Vector3.zero;
                }
                internal void Drive(Vector3 point,float dt,float response){
                    var next=Vector3.Lerp(velocity,Vector3.ClampMagnitude((point-anchor)/dt,4),
                        1-Mathf.Exp(-dt*29));
                    rate-=Vector3.ClampMagnitude(next-velocity,1.65f)*response;
                    velocity=next;anchor=point;
                }
                internal void Advance(float h,Vector3 force,float drag,float stop){
                    rate=(rate+force*h)*Mathf.Exp(-h*drag);
                    offset+=rate*h;
                    if(offset.sqrMagnitude>stop*stop){
                        var n=offset.normalized;
                        rate-=n*Mathf.Max(0,Vector3.Dot(rate,n));
                        offset=stop*n;
                    }
                }
            }
            // One-way contact. An advancing thigh must lift the textile
            // immediately, but on withdrawal the free end settles under its
            // own weight. Integrate a critically damped pendulum in degrees
            // with a bounded release, independent for the two open vents.
            struct ApronRelease {
                float angle,speed;
                internal float Follow(float support,float dt,bool snap){
                    // A second sample in the same tick may correct the
                    // support pose. Constrain its arc without adding energy.
                    if(!snap&&dt<=0)return Mathf.Clamp(angle-support,0,9);
                    if(snap||dt>.18f||support>=angle){
                        angle=support;speed=0;
                    }else{
                        const float omega=24;
                        float gap=Mathf.Min(angle-support,9),rate=speed+omega*gap;
                        float decay=Mathf.Exp(-omega*dt);
                        gap=(gap+rate*dt)*decay;
                        speed=(speed-omega*rate*dt)*decay;
                        angle=support+Mathf.Clamp(gap,0,9);
                        if(gap<=0)speed=0;
                    }
                    return angle-support;
                }
            }
            ApronRelease frontVent,backVent;
            float drapeStep;
            bool drapeReady,snapVents;
            struct Flare {
                internal int vertex,a,b;
                internal float mix,fall,weight;
            }
            readonly Swing[] upperSkirt=new Swing[Panels],lowerSkirt=new Swing[Panels];
            readonly Vector3[] hangers=new Vector3[Panels],upperForces=new Vector3[Panels],lowerForces=new Vector3[Panels];
            Flare[] panels=System.Array.Empty<Flare>();
            internal void ResetDrape(){
                falling=false;fallSeconds=0;
                drapeReady=false;snapVents=true;drapeStep=0;
                frontVent=backVent=default;
                for(int k=0;k<Panels;k++)upperSkirt[k]=lowerSkirt[k]=default;
                for(int k=0;k<trailing.Length;k++)
                    trailing[k]=previous[k]=filtered[k]=speed[k]=Vector3.zero;
            }
            void CutPanels(){
                bool wrap=identity==51;
                if(!tunic&&!wrap)return;
                var pieces=new List<Flare>();
                for(int i=0;i<Panels;i++){
                    float theta=i*(2*Mathf.PI/Panels);
                    hangers[i]=bind[hips]+new Vector3(.164f*Mathf.Cos(theta),.018f,.123f*Mathf.Sin(theta));
                }
                foreach(int i in folds){
                    float weight=hems[i];
                    if(wrap){
                        // Track the woven lower lip and doubled apron. The
                        // upper binding stays on the pelvis. Match the curved
                        // cut of the material in RikishiFit.
                        var p=source[i];float x=Mathf.Abs(p.x);
                        float band=p.y-.106f*x+.015f*Mathf.Cos(10*p.x);
                        float apron=Ramp(.097f,.058f,x)*Ramp(.031f,-.082f,p.z)
                            *Ramp(.588f,.626f,p.y)*Ramp(.718f,.655f,band);
                        float lip=Ramp(.604f,.648f,band)*Ramp(.76f,.664f,band);
                        weight=Mathf.Max(.11f*lip,.19f*apron)*Ramp(.434f,.372f,x);
                    }
                    if(weight<.001f)continue;
                    var d=source[i]-bind[hips];
                    float angle=Mathf.Atan2(d.z*.164f,d.x*.123f)*(Panels/(2*Mathf.PI))+Panels;
                    int a=Mathf.FloorToInt(angle);
                    pieces.Add(new Flare{vertex=i,a=a%Panels,b=(a+1)%Panels,mix=angle-a,
                        fall=Ramp(.016f,.36f,-d.y),weight=weight*drapeMask[i]});
                }
                panels=pieces.ToArray();
            }
            void StepDrape(FighterView v,float dt){
                drapeStep=dt;
                snapVents=!drapeReady||!warm||dt>.18f;
                if(panels.Length==0||dt<=.00001f)return;
                float mass=Mathf.Lerp(.84f,1.38f,Mathf.Clamp01(v.fighter.stats.armor*.01f));
                var pelvis=transform[hips];
                // Local joint transforms omit the translation of the arena
                // root. Include it so a shove or jump loads the suspensions
                // even when the fighter holds a fixed pose.
                var root=v.ClothRoot;
                if((root+pelvis.MultiplyPoint3x4(hangers[0])-upperSkirt[0].anchor).sqrMagnitude>.14f)snapVents=true;
                bool restart=snapVents;
                drapeReady=true;
                for(int k=0;k<Panels;k++){
                    var p=root+pelvis.MultiplyPoint3x4(hangers[k]);
                    if(restart||(p-upperSkirt[k].anchor).sqrMagnitude>.14f){
                        upperSkirt[k].Set(p);lowerSkirt[k].Set(p);
                    }else{
                        upperSkirt[k].Drive(p,dt,.22f/mass);
                        lowerSkirt[k].Drive(p,dt,.42f/mass);
                    }
                }
                if(restart)return;
                int steps=Mathf.CeilToInt(dt*120);
                float h=dt/steps;
                Vector3 air=new Vector3(-v.velocity*.83f,v.landingPulse*.95f,v.turnLag*.6f);
                air-=v.clothRate*(.58f/mass);
                for(int j=0;j<steps;j++){
                    // Each neighbour is sampled at the same instant.
                    for(int k=0;k<Panels;k++){
                        int before=(k+Panels-1)%Panels,after=(k+1)%Panels;
                        var u=upperSkirt[k].offset;
                        var d=lowerSkirt[k].offset;
                        var seam=upperSkirt[before].offset+upperSkirt[after].offset-2*u;
                        var hem=lowerSkirt[before].offset+lowerSkirt[after].offset-2*d;
                        // Skirt panels rotate about the belt. The loose edge
                        // catches cross-flow, the upper seam follows the hip.
                        var radial=hangers[k]-hangers[(k+Panels/2)%Panels];
                        radial.y=0;
                        var side=Vector3.ClampMagnitude(radial*3.5f,1);
                        var wind=air+side*(.64f*Vector3.Dot(side,air));
                        upperForces[k]=seam*136-u*(264*mass)+(d-u)*56+wind*.23f;
                        lowerForces[k]=hem*76-d*(76*mass)+(u-d)*103+wind;
                    }
                    for(int k=0;k<Panels;k++){
                        upperSkirt[k].Advance(h,upperForces[k],13*mass,.023f);
                        lowerSkirt[k].Advance(h,lowerForces[k],8.4f*mass,.047f);
                    }
                }
            }
            void SwingPanels(){
                if(panels.Length==0)return;
                var carried=identity==51?Vector3.zero:.69f*trailing[0];
                foreach(var p in panels){
                    var u=Vector3.LerpUnclamped(upperSkirt[p.a].offset,upperSkirt[p.b].offset,p.mix);
                    var d=Vector3.LerpUnclamped(lowerSkirt[p.a].offset,lowerSkirt[p.b].offset,p.mix);
                    var motion=Vector3.LerpUnclamped(u,d,p.fall);
                    // The original hem already has a translation term. Keep
                    // a small part, replacing the rest with the local arc.
                    world[p.vertex]+=(motion-carried)*p.weight;
                }
            }
            // Rest-space back vents on the two knights' surcoats. Their
            // inner trousers are separate meshes, including under the split.
            struct Vent {internal int vertex;internal float amount;}
            Vent[] vents=System.Array.Empty<Vent>();
            // The Varangian's boots, trousers and coat are joined above the
            // belt. Flood-fill below it so a boot cannot drag a gold hem.
            // On the Templar use the same cut to find the suspended scabbard.
            int[] underCoat=System.Array.Empty<int>(),freeHem=System.Array.Empty<int>();
            int[] sheath=System.Array.Empty<int>();
            struct Cuff {
                internal int id;
                internal float mix,blend,crimp;
                internal Vector3 radial,slope;
            }
            Cuff[][] wideSleeves;
            bool[] underRobe;
            struct SkirtPoint {
                internal int id;
                internal float amount,decision,hang,roll,clearance;
            }
            // Separate leg volumes follow the articulated knees. The front
            // and back panels can open at their actual vents without either
            // panel collapsing through the upper trouser leg.
            struct TrouserLeg {
                internal Vector3 top,axis;
                internal float inverseLength;
                internal void Fit(Vector3 hip,Vector3 knee){
                    top=hip;axis=knee-hip;
                    inverseLength=1/Mathf.Max(.001f,axis.sqrMagnitude);
                }
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                internal void Separate(ref Vector3 point,float ease,float travel){
                    // Compute the radial offset in place. This capsule test
                    // runs for both legs at every contact pass.
                    float x=point.x-top.x,y=point.y-top.y,z=point.z-top.z;
                    float along=Mathf.Clamp01((x*axis.x+y*axis.y+z*axis.z)*inverseLength);
                    x-=axis.x*along;y-=axis.y*along;z-=axis.z*along;
                    // The gathered trouser is widest under the waist. The
                    // narrowing annulus follows the seated thigh to the knee.
                    // Leave 4 mm between layers, rising to 7 mm over
                    // the gathered knee. Seam relaxation uses this space.
                    float easeAtKnee=.004f+.003f*along*along;
                    float radius=.126f-.019f*along+easeAtKnee;
                    float sq=x*x+y*y+z*z;
                    if(sq>=radius*radius||sq<.000001f)return;
                    float length=Mathf.Sqrt(sq);
                    float shift=ease*Mathf.Min(travel,radius-length)/length;
                    point.x+=x*shift;point.y+=y*shift;point.z+=z*shift;
                }
            }
            TrouserLeg rightThigh,leftThigh;
            void ClearTrousers(float travel){
                for(int k=0;k<robe.Length;k++){
                    ref var v=ref robe[k];
                    if(v.clearance<=0)continue;
                    ref var point=ref world[v.id];
                    float side=source[v.id].x;
                    // Points along the middle can lie over either thigh.
                    // A split corner belongs only to its own side.
                    if(side<.069f)rightThigh.Separate(ref point,v.clearance,travel);
                    if(side>-.069f)leftThigh.Separate(ref point,v.clearance,travel);
                }
            }
            SkirtPoint[] robe,leggings;
            void MapWideSleeves(int[] triangles){
                if(identity!=49)return;
                // The robe passes over both hands in the scan. Select its
                // connected shell, so gravity never rolls the fingers with it.
                var parent=new int[source.Length];
                var seen=new Dictionary<Vector3,int>();
                int Find(int i){
                    while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}
                    return i;
                }
                for(int i=0;i<source.Length;i++){
                    if(!seen.TryGetValue(source[i],out int id)){
                        id=i;seen.Add(source[i],i);
                    }
                    parent[i]=id;
                }
                for(int i=0;i<triangles.Length;i+=3){
                    int root=Find(triangles[i]);
                    parent[Find(triangles[i+1])]=root;parent[Find(triangles[i+2])]=root;
                }
                var spans=new byte[source.Length];
                for(int i=0;i<source.Length;i++){
                    if(source[i].x<-.36f)spans[Find(i)]|=1;
                    if(source[i].x>.36f)spans[Find(i)]|=2;
                    // The only shell between the ankle bindings and the
                    // lowest edge of either apron is the gathered trouser.
                    if(source[i].y>.316f&&source[i].y<.378f)spans[Find(i)]|=4;
                }
                underRobe=new bool[source.Length];
                for(int i=0;i<source.Length;i++){
                    underRobe[i]=(spans[Find(i)]&4)!=0;
                    // Only the outer apron belongs on the belt suspensions.
                    // A second application on the lining produces a sideways
                    // kick through the robe every time a foot changes support.
                    if(underRobe[i])hems[i]=0;
                }
                wideSleeves=new Cuff[2][];
                // The monk's front and back apron bridge BOTH thighs in the
                // scan. They are open at the sides, unlike the trouser legs.
                // A weighted average of the two knees stretches those aprons
                // into spikes during a lunge. Keep overlapping shells distinct.
                var hem=new List<SkirtPoint>();var pants=new List<SkirtPoint>();
                foreach(int i in folds){
                    var p=source[i];
                    if(underRobe[i]){
                        if(p.y>.24f){
                            int j=leg[p.x<0?0:1];
                            pants.Add(new SkirtPoint{id=i,amount=Ramp(.744f,.628f,p.y)*Ramp(.256f,.393f,p.y),
                                hang=Ramp(.639f,.871f,p.y),decision=Ramp(bind[j+1].y+.095f,bind[j+1].y-.091f,p.y)});
                        }
                        continue;
                    }
                    float release=Ramp(.948f,.748f,p.y);
                    if(p.y>.994f)continue;
                    bool sash=p.z<-.115f&&p.y>.644f&&Mathf.Abs(p.x)<.086f;
                    if(spans[Find(i)]==3||sash){
                        // Creases fan out from the belt rather than translating
                        // along the cloth as the leg swings underneath it.
                        float phase=p.x*63f+11f*p.y+2.1f*Mathf.Sin(6*p.y+3*p.x);
                        float ripple=.0043f*Mathf.Sin(phase)-.0015f*Mathf.Sin(phase*1.88f);
                        hem.Add(new SkirtPoint{id=i,amount=release,decision=Ramp(.044f,.006f,p.z),
                            clearance=Ramp(.99f,.88f,p.y),
                            roll=ripple*Ramp(.91f,.73f,p.y)*Ramp(.25f,.163f,Mathf.Abs(p.x)),
                            hang=Ramp(.03f,.46f,bind[hips].y-p.y)});
                    }
                }
                robe=hem.ToArray();leggings=pants.ToArray();
                for(int side=0;side<2;side++){
                    var cuff=new List<Cuff>();
                    int joint=arm[side];
                    float hinge=Mathf.Abs(bind[joint+1].x);
                    for(int i=0;i<source.Length;i++){
                        var p=source[i];
                        if((p.x<0?0:1)!=side||spans[Find(i)]!=3)continue;
                        float x=Mathf.Abs(p.x);
                        float blend=Ramp(.183f,.295f,x)*Ramp(1.17f,1.245f,p.y);
                        if(blend<=0)continue;
                        var elbow=bind[joint+1];
                        var radial=new Vector3(0,p.y-elbow.y,p.z-elbow.z);
                        float ease=Ramp(.027f,.074f,radial.magnitude);
                        float line=x-hinge+.25f*radial.y-.16f*radial.z;
                        // Two folds close across the elbow under compression.
                        // Bake their tangent derivative along the sleeve too.
                        float Crimp(float u){
                            float a=(u+.036f)/.025f,b=(u-.041f)/.029f,c=u/.021f;
                            return .005f*Mathf.Exp(-a*a)+.004f*Mathf.Exp(-b*b)-.004f*Mathf.Exp(-c*c);
                        }
                        float grad=(Crimp(line+.001f)-Crimp(line-.001f))*500;
                        cuff.Add(new Cuff{id=i,mix=Ramp(hinge-.077f,hinge+.077f,x),blend=blend,
                            radial=radial.normalized,crimp=ease*Crimp(line),
                            slope=new Vector3(Mathf.Sign(p.x),.25f,-.16f)*(grad*ease)});
                    }
                    wideSleeves[side]=cuff.ToArray();
                }
            }
            // Compare the leg with the fighter's forward axis, independent of
            // which fighter is facing camera right. Ease out near vertical
            // to avoid the singular frame at the very top of a high kick.
            static float KneeSupport(float lead,Vector3 along,Vector3 forward){
                float horizontal=along.x*along.x+along.z*along.z;
                return Ramp(34,75,lead)*Ramp(.17f,.56f,Vector3.Dot(along,forward))*Ramp(.004f,.052f,horizontal);
            }
            // A falling fighter cannot use world-up knee support. Build a
            // support surface between the two rotating thighs. The lower
            // edge curls down and the rear panel can stay on the ground.
            static Vector3 FallPanel(Vector3 authored,Vector3 hipA,Vector3 kneeA,Vector3 hipB,
                Vector3 kneeB,Vector3 lateral,float across,float drop,float radius,float amount){
                if(amount<=0)return authored;
                var start=Vector3.Lerp(hipA,hipB,across);
                var along=Vector3.Lerp(kneeA,kneeB,across)-start;
                float length=along.magnitude;
                if(length<.01f)return authored;
                along/=length;
                var face=Vector3.Cross(lateral,along);
                if(face.sqrMagnitude<.01f)return authored;
                face.Normalize();
                float end=Mathf.Max(0,drop-length);
                Vector3 fitted=start+along*(drop-end*.34f)+face*radius;
                fitted+=Vector3.down*(end*.64f);
                return Vector3.Lerp(authored,fitted,amount);
            }
            void HangRobe(Matrix4x4 pelvis){
                // In belt coordinates a thigh's forward swing lifts the front
                // apron and a backswing picks up the rear. Each is a turning
                // piece of fabric, with less rotation at the waistband and a
                // delayed lower fold. Never stretch it between the ankles.
                var frame=pelvis.rotation;
                var inverse=Quaternion.Inverse(frame);
                float Angle(int side){
                    int j=leg[side];
                    var thigh=inverse*transform[j].MultiplyVector(bind[j+1]-bind[j]);
                    return Mathf.Clamp(Mathf.Atan2(-thigh.z,-thigh.y)*Mathf.Rad2Deg,-87,126);
                }
                float a=Angle(0),b=Angle(1);
                void FitThigh(ref TrouserLeg volume,int joint){
                    var m=transform[joint];
                    volume.Fit(m.MultiplyPoint3x4(bind[joint]),m.MultiplyPoint3x4(bind[joint+1]));
                }
                FitThigh(ref rightThigh,leg[0]);FitThigh(ref leftThigh,leg[1]);
                float lead=Mathf.Max(0,Mathf.Max(a,b)),trail=Mathf.Min(0,Mathf.Min(a,b));
                float frontLag=frontVent.Follow(lead*.88f,drapeStep,snapVents||falling)*Mathf.Deg2Rad;
                float backLag=-backVent.Follow(-trail*.86f,drapeStep,snapVents||falling)*Mathf.Deg2Rad;
                float turn=Ramp(8,56,lead-trail);
                float follow=falling?1:.79f+.17f*turn;
                var hip=bind[hips];
                var pivot=pelvis.MultiplyPoint3x4(hip);
                var front=frame*Quaternion.AngleAxis(lead*.88f,Vector3.right);
                var back=frame*Quaternion.AngleAxis(trail*.86f,Vector3.right);
                // As the knee rises above the belt, a rotation about the belt
                // alone lets the raised leg cut through the front skirt. Carry
                // that panel and its sash on the actual thigh, with clearance
                // for the gathered material on the outside of the trousers.
                int lifting=leg[a>b?0:1];
                var thigh=transform[lifting];
                var start=thigh.MultiplyPoint3x4(bind[lifting]);
                var along=thigh.MultiplyVector(bind[lifting+1]-bind[lifting]).normalized;
                var up=Vector3.ProjectOnPlane(Vector3.up,along).normalized;
                float support=falling?0:KneeSupport(lead,along,frame*Vector3.back);
                var onKnee=support>0?Quaternion.LookRotation(-up,-along):front;
                // As the legs extend on the floor, transfer the remaining
                // weight back to the authored resting folds.
                float rollOff=falling?Mathf.Max(Ramp(.035f,.48f,lastDrop),Ramp(13,45,lead))*
                    (1-.78f*Ramp(.48f,.86f,lastDrop)):0;
                Vector3 lateral=frame*Vector3.right;
                foreach(var v in robe){
                    var p=source[v.id];
                    var local=p-hip;
                    // Roll over the thigh from a line of suspension just
                    // above the crotch. The waistband stays on the pelvis.
                    var rotation=Quaternion.Slerp(back,front,v.decision);
                    var center=new Vector3(0,-.058f,Mathf.Lerp(.044f,-.044f,v.decision));
                    var arm=rotation*(local-center);
                    var fitted=pivot+frame*center+arm;
                    // Keep the top seam on its pivot. Roll the suspended tip
                    // along the circular arc, including radial shortening.
                    float lag=Mathf.LerpUnclamped(backLag,frontLag,v.decision)*v.hang;
                    if(Mathf.Abs(lag)>.0001f){
                        var tangent=Vector3.Cross(lateral,arm);
                        fitted+=lag*(tangent+.5f*lag*Vector3.Cross(lateral,tangent));
                    }
                    // Carry a small amount of the sculpted leg spread into
                    // the lower corners. A split knee must not pull the
                    // opposite corner up into the belt.
                    var air=trailing[0]*hems[v.id]+Vector3.down*(.013f*v.hang);
                    float corner=Ramp(.094f,.241f,Mathf.Abs(p.x))*(1-turn);
                    float release=v.amount*(follow-.19f*corner);
                    float lift=support*v.decision;
                    if(lift>0){
                        float x=p.x-bind[lifting].x;
                        float height=Mathf.Sqrt(Mathf.Max(0,.128f*.128f-x*x))+.022f;
                        float fold=Mathf.Max(height,-p.z+.017f);
                        var rest=new Vector3(x,p.y-bind[lifting].y,-fold);
                        // The far corner hangs a little below the contact
                        // plane, preserving the apron silhouette on a kick.
                        var over=start+onKnee*rest+Vector3.down*(.093f*Ramp(.13f,.31f,Mathf.Abs(x))*v.hang);
                        // The unsupported end curls down past the knee
                        // instead of continuing along the femur in mid-air.
                        float beyond=Ramp(bind[lifting+1].y-.018f,bind[lifting+1].y-.16f,p.y);
                        over-=beyond*(Vector3.up*.077f+along*.026f);
                        fitted=Vector3.Lerp(fitted,over,lift);
                        rotation=Quaternion.Slerp(rotation,onKnee,lift);
                        release=Mathf.Lerp(release,Ramp(.954f,.835f,p.y),lift);
                        air*=1-.74f*lift;
                    }
                    if(rollOff>0&&v.decision>0){
                        // Preserve the width of the apron outside the support
                        // strip, so the corners do not pinch at either knee.
                        var right=bind[leg[0]];var left=bind[leg[1]];
                        float s=Mathf.InverseLerp(right.x,left.x,p.x);
                        var restHip=Vector3.Lerp(right,left,s);
                        float extra=p.x-restHip.x;
                        float pad=Mathf.Sqrt(Mathf.Max(0,.149f*.149f-extra*extra))+.017f;
                        var outer=lateral*extra;
                        float blend=rollOff*v.decision*Ramp(.87f,.69f,p.y);
                        fitted=outer+FallPanel(fitted-outer,rightThigh.top,rightThigh.top+rightThigh.axis,
                            leftThigh.top,leftThigh.top+leftThigh.axis,lateral,s,restHip.y-p.y,
                            Mathf.Max(pad,-p.z+.01f),blend);
                        air*=1-.82f*blend;
                    }
                    // The waist of the robe and the trouser waistband share
                    // a frame. Remove the donor's opposing thigh rotations
                    // at the seam before freeing the front and back panels.
                    float waist=Ramp(.745f,.885f,p.y)*Ramp(.994f,.926f,p.y);
                    var belt=Vector3.Lerp(world[v.id],pelvis.MultiplyPoint3x4(p),waist);
                    // Let the suspended panel fold into the unsupported
                    // side. Keep the supported knee and belt profile fixed.
                    fitted+=rotation*Vector3.forward*(v.roll*(.37f+.63f*turn)*(1-lift)*(1-2*v.decision));
                    world[v.id]=Vector3.Lerp(belt,fitted+air,release);
                    direction[v.id]=PoseNormal(Vector3.Lerp(direction[v.id],rotation*normal[v.id],release),direction[v.id]);
                }
                foreach(var v in leggings){
                    int i=v.id;var p=source[i];int j=leg[p.x<0?0:1];
                    var upper=transform[j].MultiplyPoint3x4(p);
                    var lower=transform[j+1].MultiplyPoint3x4(p);
                    var fit=Vector3.LerpUnclamped(upper,lower,v.decision);
                    // Retain the gathered trouser volume at the kneecap.
                    var radial=fit-transform[j+1].MultiplyPoint3x4(bind[j+1]);
                    var wanted=(p-bind[j+1]).magnitude;
                    fit+=radial.normalized*Mathf.Clamp(wanted-radial.magnitude,0,.018f);
                    world[i]=Vector3.Lerp(world[i],fit,v.amount*(.55f+.31f*turn));
                    if(v.hang>0){
                        // Gather the material into the waistband. The open
                        // leg below the vent retains its full scanned shape.
                        var tucked=hip+Vector3.Scale(p-hip,new Vector3(.90f,1,.88f));
                        world[i]=Vector3.Lerp(world[i],pelvis.MultiplyPoint3x4(tucked),v.hang);
                    }
                }
            }
            void DrapeSleeves(){
                // The large lower fold of the monk's sleeve hangs from the
                // arm. Copying the full twist of the fist would pass this
                // fold through the ribs. Carry the cross section around the
                // hinge, letting the loose underside settle under gravity.
                var torso=transform[chest];
                var inverse=torso.inverse;
                for(int side=0;side<2;side++){
                    int top=arm[side];
                    float sign=side==0?-1:1;
                    var shoulder=transform[top].MultiplyPoint3x4(bind[top]);
                    var elbow=transform[top+1].MultiplyPoint3x4(bind[top+1]);
                    var hand=transform[top+2].MultiplyPoint3x4(bind[top+2]);
                    var axis=(hand-shoulder).normalized;
                    var radius=Vector3.ProjectOnPlane(elbow-shoulder,axis);
                    var outside=torso.MultiplyVector(sign*Vector3.right);
                    var swing=Vector3.ProjectOnPlane(outside+.32f*Vector3.down,axis);
                    float near=Ramp(.305f,.18f,Vector3.Dot(elbow-shoulder,outside)+.2f);
                    // A small lateral swivel clears the robe at the ribs.
                    // Both ends of the sleeve remain on the original rig.
                    if(swing.sqrMagnitude>.005f&&radius.sqrMagnitude>.0001f)
                        elbow+=Vector3.RotateTowards(radius,swing,.42f*near,0)-radius;
                    Quaternion SleeveFrame(int joint,Vector3 end){
                        var aim=end.normalized;
                        var rest=(bind[joint+1]-bind[joint]).normalized;
                        var frame=Quaternion.FromToRotation(torso.MultiplyVector(rest),aim)*torso.rotation;
                        var up=Vector3.ProjectOnPlane(frame*Vector3.up,aim);
                        var vertical=Vector3.ProjectOnPlane(Vector3.up,aim);
                        float turn=Vector3.SignedAngle(up,vertical,aim);
                        float roll=Mathf.Clamp(turn,-74f,74f)*Ramp(.05f,.62f,vertical.sqrMagnitude);
                        return Quaternion.AngleAxis(roll,aim)*frame;
                    }
                    var upper=SleeveFrame(top,elbow-shoulder);
                    var lower=SleeveFrame(top+1,hand-elbow);
                    var shoulderFrame=torso.rotation;
                    var shift=elbow-shoulder-upper*(bind[top+1]-bind[top]);
                    float bend=Ramp(.88f,-.42f,Vector3.Dot((elbow-shoulder).normalized,(hand-elbow).normalized));
                    foreach(var cut in wideSleeves[side]){
                        int i=cut.id;
                        var frame=Quaternion.Slerp(upper,lower,cut.mix);
                        var point=elbow+frame*(source[i]-bind[top+1]);
                        if(cut.mix==0){
                            // The swivel used to displace the entire shoulder
                            // with the elbow. Anchor the cap and carry the
                            // elbow's offset gradually down the upper sleeve.
                            float x=Mathf.Abs(source[i].x);
                            frame=Quaternion.Slerp(shoulderFrame,upper,Ramp(.147f,.303f,x));
                            point=shoulder+frame*(source[i]-bind[top])+shift*Ramp(.20f,.34f,x);
                        }
                        point+=trailing[side+1]*sleeves[i]+frame*cut.radial*(bend*cut.crimp);
                        var local=inverse.MultiplyPoint3x4(point);
                        var radial=new Vector3(local.x,0,local.z-.006f);
                        float r=radial.magnitude;
                        float body=Ramp(1.48f,1.33f,local.y)*Ramp(.93f,1.11f,local.y);
                        if(r<.172f&&body>0){
                            var away=(radial+Vector3.right*(sign*.032f)).normalized;
                            point+=torso.MultiplyVector(away)*Mathf.Min(.072f,.172f-r)*body;
                        }
                        world[i]=Vector3.Lerp(world[i],point,cut.blend);
                        direction[i]=Vector3.Lerp(direction[i],frame*(normal[i]-bend*cut.slope),cut.blend).normalized;
                    }
                }
            }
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
            void SwingSheath(Matrix4x4 pelvis,float kick){
                // Pivot at the belt independently of the knee. A scabbard
                // cannot curve with the tunic when the leading foot lifts.
                var thigh=transform[leg[0]];
                var strap=new Vector3(-.231f,.725f,-.029f);
                var hinge=Vector3.Lerp(pelvis.MultiplyPoint3x4(strap),thigh.MultiplyPoint3x4(strap),.64f);
                var turn=Quaternion.Slerp(pelvis.rotation,thigh.rotation,.45f);
                var hanging=turn*(new Vector3(-.371f,.533f,.256f)-strap);
                var tilt=Quaternion.RotateTowards(Quaternion.identity,
                    Quaternion.FromToRotation(hanging,Vector3.down+trailing[0]*4),9f+13f*kick);
                var frame=tilt*turn;
                foreach(int i in sheath){
                    var p=source[i];
                    float freedom=Ramp(.73f,.682f,p.y);
                    world[i]=Vector3.Lerp(world[i],hinge+frame*(p-strap),freedom);
                    direction[i]=Vector3.Lerp(direction[i],frame*normal[i],freedom).normalized;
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
                if(identity==15)SwingSheath(pelvis,kick);
                if(kick<.001f)return load;
                var support=transform[leg[r>l?1:0]];
                if(identity==22)DressGuard(pelvis,support,kick);
                foreach(var vent in vents){
                    int i=vent.vertex;
                    var p=source[i];
                    var hang=Vector3.Lerp(pelvis.MultiplyPoint3x4(p),support.MultiplyPoint3x4(p),.56f);
                    world[i]=Vector3.Lerp(world[i],hang+trailing[0]*hems[i],vent.amount*kick*.52f);
                }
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
            void BuildTensionLinks(){
                // The fine mesh can have hundreds of tiny triangles in one
                // panel. Propagate the impulse across several at once, so
                // the knee lifts the rest of the robe instead of drawing a
                // few edges out into a thin wedge. Never bridge a slit.
                int count=source.Length;
                var start=new int[count+1];
                foreach(var e in seams){start[e.a+1]++;start[e.b+1]++;}
                for(int i=1;i<=count;i++)start[i]+=start[i-1];
                var offset=(int[])start.Clone();
                var next=new int[seams.Length*2];
                foreach(var e in seams){next[offset[e.a]++]=e.b;next[offset[e.b]++]=e.a;}
                var weight=new float[count];
                foreach(int i in folds)weight[i]=Mathf.Sqrt(drapeMask[i]);
                Tension Link(int a,int b,float length){
                    // For two points in the waist/ankle fade the two tiny
                    // weights must still sum to a useful response. A point
                    // outside the fade is always pinned to its own bone.
                    float m=1/Mathf.Max(.086f,weight[a]+weight[b]);
                    return new Tension{a=a,b=b,maxSpan=length,shareA=weight[a]*m,shareB=weight[b]*m};
                }
                var unique=new HashSet<long>();
                var spans=new List<Tension>(seams.Length);
                nearLinks=new Tension[seams.Length];
                strained=new int[seams.Length];
                for(int i=0;i<seams.Length;i++){
                    var e=seams[i];
                    nearLinks[i]=Link(e.a,e.b,e.rest*1.032f);
                    if(e.rest<.002f||e.rest>.076f)continue;
                    int a=e.a,b=e.b;
                    var direction=(source[b]-source[a])/e.rest;
                    float distance=e.rest;
                    for(int step=1;step<11&&distance<.145f;step++){
                        int best=-1;
                        float alignment=.67f,extra=0;
                        for(int j=start[b];j<start[b+1];j++){
                            int c=next[j];
                            var ray=source[c]-source[b];
                            float dot=Vector3.Dot(direction,ray);
                            if(dot<=.0007f)continue;
                            float l=ray.magnitude;
                            if(dot<=alignment*l||l>.061f)continue;
                            alignment=dot/l;best=c;extra=l;
                        }
                        if(best<0)break;
                        distance+=extra;b=best;
                        if(weight[b]==0)break;
                    }
                    if(distance<.03f||distance<1.85f*e.rest||weight[a]+weight[b]<.12f)continue;
                    long key=((long)Mathf.Min(a,b)<<32)+(uint)Mathf.Max(a,b);
                    if(unique.Add(key))spans.Add(Link(a,b,distance*1.009f));
                }
                longLinks=spans.ToArray();
                // Reuse the vertex adjacency storage for incident edges.
                fanStart=start;
                fanEdges=next;
                pending=new bool[seams.Length];
                System.Array.Copy(start,offset,count);
                for(int i=0;i<seams.Length;i++){
                    fanEdges[offset[seams[i].a]++]=i;
                    fanEdges[offset[seams[i].b]++]=i;
                }
            }
            void Tauten(Tension[] links,bool back,float stiffness,float travel){
                int step=back?-1:1;
                int stop=back?-1:links.Length;
                var points=world;
                for(int i=back?links.Length-1:0;i!=stop;i+=step){
                    ref var link=ref links[i];
                    float l2=link.Length2(points);
                    if(l2<=link.maxSpan*link.maxSpan)continue;
                    float length=Mathf.Sqrt(l2);
                    float force=stiffness*Mathf.Min(travel,length-link.maxSpan)/length;
                    link.Correct(points,force);
                }
            }
            void ShareLoad(){
                // A short stitch at a dense seam can take most of the
                // remaining strain. Give the surrounding longer stitches
                // progressively more slack so they share that displacement.
                // Keep only taut links in a reusable queue for these sweeps.
                int count=0;
                var points=world;
                for(int i=0;i<nearLinks.Length;i++){
                    ref var t=ref nearLinks[i];
                    if(t.Length2(points)>t.maxSpan*t.maxSpan*.94f)
                        strained[count++]=i;
                }
                for(int k=0;k<10&&count>0;k++){
                    int retained=0;
                    bool changed=false;
                    float slack=1+.007f*k;
                    for(int j=0;j<count;j++){
                        int i=strained[j];
                        ref var link=ref nearLinks[i];
                        float l2=link.Length2(points),limit=link.maxSpan*slack;
                        if(l2<limit*limit*.84f)continue;
                        strained[retained++]=i;
                        if(l2<=limit*limit)continue;
                        float length=Mathf.Sqrt(l2);
                        link.Correct(points,Mathf.Min(.013f,length-limit)/length);
                        changed=true;
                    }
                    if(!changed)break;
                    count=retained;
                }
            }
            void RelievePeaks(){
                // At a change in mesh density a correction can pull an
                // otherwise relaxed neighbour taut. Revisit only incident
                // stitches, using a bounded queue for the redistribution.
                int front=0,back=0,count=0;
                // Redistribute the extra tension around the robe's padded
                // knee earlier. Retain the same bounded escape for overload.
                float trigger=robe==null?1.132f:1.053f;
                void Add(int i){
                    if(pending[i])return;
                    ref var edge=ref nearLinks[i];
                    float span=edge.maxSpan*trigger;
                    if(edge.Length2(world)<=span*span)return;
                    pending[i]=true;
                    strained[back++]=i;
                    if(back==strained.Length)back=0;
                    count++;
                }
                for(int i=0;i<nearLinks.Length;i++)Add(i);
                // Don't end on a partial redistribution at full tension:
                // the last long edge corrected could put a dense neighbour
                // back under several times its original load. Taper towards
                // equal relative strain after the broad panel solve.
                int remaining=nearLinks.Length*8;
                int settle=0;
                for(int pass=0;count>0&&settle<57;pass++){
                    int batch=count;
                    if(pass>=82||remaining<=0){
                        settle++;
                        trigger=1.132f+.000126f*settle*settle;
                    }
                    remaining-=batch;
                    float slack=trigger-(.069f-.048f*Mathf.Min(1,pass/18f));
                    for(int j=0;j<batch;j++){
                        int id=strained[front++];
                        if(front==strained.Length)front=0;
                        pending[id]=false;count--;
                        ref var edge=ref nearLinks[id];
                        float limit=edge.maxSpan*slack;
                        float length=Mathf.Sqrt(edge.Length2(world));
                        if(length<=limit)continue;
                        float correction=settle==0?Mathf.Min((length-limit)*1.19f,.018f)
                            :(length-limit)*Mathf.Min(1,(.0035f+.016f/(settle+1))/edge.maxSpan);
                        edge.Correct(world,correction/length);
                        for(int s=fanStart[edge.a];s<fanStart[edge.a+1];s++)Add(fanEdges[s]);
                        for(int s=fanStart[edge.b];s<fanStart[edge.b+1];s++)Add(fanEdges[s]);
                    }
                }
                while(count>0){
                    pending[strained[front++]]=false;
                    if(front==strained.Length)front=0;
                    count--;
                }
            }
            void LimitStretch(float load){
                // Project taut edges directly, alternating the order to avoid
                // a one-sided fabric bias. Unlike averaging every incident
                // edge, a single taut stitch has leverage even at a busy seam.
                // Pin the fade into the belt and boots. Compression is left
                // to the bend pass, so the cloth can still fold.
                // Spend extra passes only during deep hip flexion. Feather
                // the last pass to keep corrections continuous on the return.
                // A rotating fall can bring a knee through the apron even
                // when vertical leg load is low. Keep the full four thigh
                // projections on the split robe, including the return stroke.
                float budget=Mathf.Max(robe==null?5:8,5+6*load);
                Tauten(longLinks,false,.72f,.026f);
                Tauten(longLinks,true,.72f,.026f);
                for(int pass=0;pass<budget;pass++){
                    float fraction=Mathf.Min(1,budget-pass);
                    if(robe!=null&&(pass==0||pass==2||pass==4||pass==6))
                        ClearTrousers(.023f*fraction);
                    float strength=1.16f*fraction;
                    bool reverse=(pass&1)!=0;
                    if(pass==2||pass==3||pass==6)Tauten(longLinks,reverse,.92f,.022f);
                    Tauten(nearLinks,reverse,strength,.021f);
                }
                Tauten(nearLinks,true,1,.017f);
                Tauten(nearLinks,false,1,.017f);
                ShareLoad();
                // The short stitch queue can pull the final layer back
                // inside the knee. Restore its separation before peak relief.
                if(robe!=null)ClearTrousers(.023f);
                RelievePeaks();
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
                BuildTensionLinks();
                diagonals=spans.ToArray();
                for(int j=0;j<source.Length;j++)mobility[j]=drapeMask[j]*.86f/Mathf.Max(4,degree[j]);
                IndexHinges(triangles,index);
                MapVents(triangles,index);
                MapPanels(triangles,index);
                MapWideSleeves(triangles);
                CutPanels();
            }
            void SettleFolds(Matrix4x4 pelvis){
                if(robe!=null)HangRobe(pelvis);
                SwingPanels();
                if(robe!=null)ClearTrousers(.039f);
                if(wideSleeves!=null)DrapeSleeves();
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
