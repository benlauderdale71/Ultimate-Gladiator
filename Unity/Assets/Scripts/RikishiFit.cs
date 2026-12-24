using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        sealed partial class FieldBody {
            // Publication 51. Measurements in metres, -Z toward the spectator
            // in the original scan. Keep the hand, joint and eye anchors.
            static float RoundPatch(float distance) => Mathf.Exp(-distance*distance);
            static float Lobe(float x,float y,float rx,float ry){
                x/=rx;y/=ry;
                return Mathf.Exp(-x*x-y*y);
            }
            static Vector3 RikishiShape(Vector3 p){
                float x=Mathf.Abs(p.x), y=p.y, front=-p.z;
                float side=Mathf.Sign(p.x);
                Vector3 d=Vector3.zero;
                if(y>1.318f && x<.208f){
                    // A broad, tied fan over a narrow, bound root. Preserve
                    // the original UV seam and the scalp beneath the tie.
                    if(y>1.672f){
                        float top=Ramp(1.676f,1.714f,y);
                        float fan=RoundPatch((y-1.742f)/.028f);
                        float tie=RoundPatch((y-1.704f)/.010f);
                        d.x=top*((p.x-.014f)*(.001f*fan-.16f*tie)-.009f);
                        d.z=top*(.015f+(p.z+.081f)*(-.08f*fan-.11f*tie));
                        d.y=top*(.103f*(p.x-.014f)+.086f*(y-1.723f));
                        return p+d;
                    }
                    float frontFace=Ramp(.096f,.185f,front);
                    float headMask=Ramp(1.323f,1.389f,y)*Ramp(1.66f,1.587f,y)*Ramp(.186f,.132f,x);
                    // The scan has inflated lower cheeks and a recessed chin.
                    // Retain the mass at the angle of the jaw. Define the
                    // cheekbone, nasolabial furrow, jawline and underchin.
                    float cheek=Lobe(x-.090f,y-1.467f,.053f,.054f);
                    float malar=Lobe(x-.070f,y-1.506f,.036f,.023f);
                    float jaw=Lobe(x-.089f,y-1.416f,.064f,.031f);
                    float chin=Lobe(p.x,y-1.420f,.058f,.029f);
                    float furrow=Lobe(x-.024f-.51f*(1.484f-y),y-1.467f,.009f,.026f);
                    float lip=Lobe(x,y-1.451f,.038f,.012f);
                    float brow=Lobe(x-.042f,y-1.558f-.14f*(x-.042f),.040f,.014f);
                    float socket=Lobe(x-.048f,y-1.539f,.026f,.011f);
                    float bridge=Lobe(x,y-1.523f,.015f,.033f);
                    float wing=Lobe(x-.017f,y-1.487f,.012f,.013f);
                    float nose=Lobe(x,y-1.491f,.021f,.021f);
                    float ear=Lobe(x-.133f,y-1.522f,.019f,.047f)*Ramp(.115f,.060f,front);
                    // Broad planes transition into the neck and sideburns.
                    float gate=frontFace*headMask;
                    d.x=p.x*(.061f*jaw-.082f*cheek+.016f*malar)*headMask*Ramp(-.062f,.143f,front);
                    d.x+=side*(gate*.0016f*wing-.004f*ear);
                    d.y=gate*(-.009f*chin-.004f*jaw+.003f*cheek-.002f*nose-.0018f*brow)+.002f*ear;
                    d.z=gate*(.009f*cheek-.003f*malar+.0033f*furrow-.004f*lip-.013f*chin-
                        .004f*jaw+.0024f*socket-.0058f*brow-.004f*bridge-.0048f*wing-.0036f*nose);
                }
                if(y>.766f && y<1.542f){
                    // Bridge the old exposed navel so a fabric layer can
                    // travel over it. Carry the breast forward under the bib.
                    float hole=Ramp(.056f,.017f,x)*Ramp(.173f,.218f,front)*
                               Ramp(.766f,.798f,y)*Ramp(.852f,.818f,y);
                    d.z-=hole*Mathf.Clamp(.238f+(y-.8f)*.33f-.67f*x*x-front,0,.028f)*.91f;
                    float cloth=Ramp(.043f,.143f,front)*Ramp(.314f,.22f,x);
                    float chestMass=Lobe(x-.128f,y-1.265f,.132f,.079f);
                    d.z-=cloth*(.019f*chestMass+.004f*Lobe(x,y-1.14f,.22f,.084f))*
                         Ramp(1.393f,1.32f,y);
                    // The shoulder cap remains continuous under the armhole.
                    float armMass=Lobe(x-.386f,y-1.38f,.126f,.163f)*Ramp(.232f,.35f,x)*Ramp(.57f,.48f,x);
                    d.y+=.048f*(y-1.38f)*armMass*Ramp(1.20f,1.30f,y);
                    d.z+=.047f*(p.z-.059f)*armMass;
                }
                return p+d;
            }

            void FitRikishi(int[] triangles){
                // Transport the original artist's normals by the difference
                // between the geometric normals before and after sculpting.
                // UV-island duplicates get exactly the same position delta.
                var pre=new Vector3[source.Length];
                var post=new Vector3[source.Length];
                for(int i=0;i<source.Length;i++)world[i]=RikishiShape(source[i]);
                for(int t=0;t<triangles.Length;t+=3){
                    int a=triangles[t],b=triangles[t+1],c=triangles[t+2];
                    Vector3 old=Vector3.Cross(source[b]-source[a],source[c]-source[a]);
                    Vector3 next=Vector3.Cross(world[b]-world[a],world[c]-world[a]);
                    pre[a]+=old;pre[b]+=old;pre[c]+=old;
                    post[a]+=next;post[b]+=next;post[c]+=next;
                }
                for(int i=0;i<source.Length;i++){
                    source[i]=world[i];
                    var a=pre[i].normalized;var b=post[i].normalized;
                    var axis=Vector3.Cross(a,b);float cosine=Vector3.Dot(a,b);
                    if(cosine<.6f || axis.sqrMagnitude<1e-10f)continue;
                    var turn=Vector3.Cross(axis,normal[i]);
                    normal[i]=(normal[i]+turn+Vector3.Cross(axis,turn)/(1+cosine)).normalized;
                }
            }

            // Additional render edges sit on the skinned surface. Preserve
            // the original topology for IK, contacts, the hem solver and UVs.
            struct KnitEdge { internal int a,b; }
            struct KnitPoint {
                internal int index;
                internal Vector3 upright, slope;
                internal float rest, breathing, chest, belly, tension, crease, underarm;
            }
            KnitEdge[] knitEdges;
            KnitPoint[] knitPoints;

            // The shirt has long, nearly flat triangles across the ribs.
            // Split only the long edges, sharing every midpoint, including
            // opposite orientations. Red/green splitting prevents T-junctions.
            void CutSinglet(List<int> triangles,ref Vector2[] uv,ref Color32[] shade,List<Vector4> region){
                int original=portrait.Length;
                var rest=new List<Vector3>(portrait);
                var extra=new List<KnitEdge>(7400);
                var midpoints=new Dictionary<ulong,int>(7400);
                var output=new List<int>(triangles.Count+48000);
                int Edge(int a,int b){
                    Vector3 begin=rest[a],end=rest[b];
                    Vector3 p=(begin+end)*.5f;
                    float x=Mathf.Abs(p.x);
                    if(p.y<.595f || p.y>1.51f || x>.405f || (p.y>1.35f && x<.11f))return -1;
                    float spacing=p.z>.035f?.044f:p.y>1.16f||p.y<.83f?.021f:.027f;
                    if((end-begin).sqrMagnitude<spacing*spacing)return -1;
                    if(a>b)(a,b)=(b,a);
                    ulong key=((ulong)(uint)a<<32)|(uint)b;
                    if(midpoints.TryGetValue(key,out int index))return index;
                    index=rest.Count;
                    midpoints.Add(key,index);
                    rest.Add(p);extra.Add(new KnitEdge{a=a,b=b});
                    return index;
                }
                void Tri(int a,int b,int c){output.Add(a);output.Add(b);output.Add(c);}
                void Split(int a,int b,int c,int ab,int bc){
                    Tri(a,ab,c);
                    if(bc<0)Tri(ab,b,c);
                    else{Tri(ab,b,bc);Tri(ab,bc,c);}
                }
                for(int pass=0;pass<2;pass++){
                    output.Clear();
                    for(int j=0;j<triangles.Count;j+=3){
                        int a=triangles[j],b=triangles[j+1],c=triangles[j+2];
                        int x=Edge(a,b),y=Edge(b,c),z=Edge(c,a);
                        if(x>=0&&y>=0&&z>=0){
                            Tri(a,x,z);Tri(x,b,y);Tri(z,y,c);Tri(x,y,z);
                        }else if(x>=0&&z<0)Split(a,b,c,x,y);
                        else if(y>=0&&x<0)Split(b,c,a,y,z);
                        else if(z>=0&&y<0)Split(c,a,b,z,x);
                        else Tri(a,b,c);
                    }
                    triangles.Clear();triangles.AddRange(output);
                }
                knitEdges=extra.ToArray();
                portrait=rest.ToArray();
                int size=portrait.Length;
                Array.Resize(ref shading,size);
                Array.Resize(ref uv,size);
                Array.Resize(ref shade,size);
                for(int k=0;k<knitEdges.Length;k++){
                    var edge=knitEdges[k];
                    int i=original+k,a=edge.a,b=edge.b;
                    shading[i]=(shading[a]+shading[b]).normalized;
                    uv[i]=(uv[a]+uv[b])*.5f;
                    shade[i]=Color32.Lerp(shade[a],shade[b],.5f);
                    region.Add((region[a]+region[b])*.5f);
                }
                // Derive gradients from the triangles actually shown. The
                // area-weighted slope on a shared edge is the same on both
                // sides of a UV seam even when the material has a split.
                var samples=new KnitPoint[size];
                var ids=new int[size];
                var weld=new Dictionary<Vector3,int>(size);
                for(int i=0;i<size;i++){
                    Vector3 p=portrait[i];
                    if(!weld.TryGetValue(p,out int id)){
                        weld.Add(p,id=i);
                        if(p.y>=.585f && p.y<=1.521f && Mathf.Abs(p.x)<=.435f)
                            samples[i]=RikishiFold(p,region[i].w);
                    }
                    ids[i]=id;
                }
                var areas=new float[size];
                for(int j=0;j<triangles.Count;j+=3){
                    int a=ids[triangles[j]],b=ids[triangles[j+1]],c=ids[triangles[j+2]];
                    float du=samples[b].rest-samples[a].rest,dv=samples[c].rest-samples[a].rest;
                    if(du==0&&dv==0)continue;
                    Vector3 u=portrait[b]-portrait[a],v=portrait[c]-portrait[a];
                    Vector3 n=Vector3.Cross(u,v);
                    float area=n.magnitude;
                    if(area<1e-7f)continue;
                    var slope=Vector3.Cross(v*du-u*dv,n)/area;
                    samples[a].slope+=slope;samples[b].slope+=slope;samples[c].slope+=slope;
                    areas[a]+=area;areas[b]+=area;areas[c]+=area;
                }
                var cuts=new List<KnitPoint>(12500);
                for(int i=0;i<size;i++){
                    int id=ids[i];var cut=samples[id];
                    if(Mathf.Abs(cut.rest)+Mathf.Abs(cut.breathing)+cut.belly+Mathf.Abs(cut.tension)<.00001f)continue;
                    cut.slope=Vector3.ClampMagnitude(cut.slope/Mathf.Max(areas[id],1e-7f),.42f);
                    cut.index=i;cuts.Add(cut);
                }
                knitPoints=cuts.ToArray();
            }

            static KnitPoint RikishiFold(Vector3 p,float armWeight){
                float x=Mathf.Abs(p.x), y=p.y;
                float front=Ramp(.031f,-.082f,p.z);
                var radial=new Vector3(.77f*p.x,0,p.z-.050f).normalized;
                float band=y-.106f*x+.015f*Mathf.Cos(10*p.x);
                float waist=Ramp(.604f,.648f,band)*Ramp(.816f,.78f,band);
                float body=Ramp(.76f,.865f,band)*Ramp(1.517f,1.467f,y);
                float width=Ramp(.434f,.372f,x);
                float rim=.264f+.074f*Ramp(1.41f,1.15f,y)+.105f*Ramp(1.33f,1.16f,y)-x;
                rim=Mathf.Min(rim,.099f*(.58f-armWeight));
                float u=x/.145f;
                // Match the bind-space cut in PortraitFit.rikishiBib.
                float neckHeight=Mathf.Lerp(1.356f,1.203f,Ramp(.028f,-.128f,p.z))+.170f*u*u;
                float neckDistance=(neckHeight-y)/(1+12*x);
                // Ease over the two sides of the binding. A sharper step
                // reverses the thin diagonal triangles at the neck opening.
                float fabric=Ramp(-.011f,.019f,rim)*Ramp(-.014f,.020f,neckDistance)*body;
                float side=Ramp(.028f,.292f,x);
                float flank=Ramp(.018f,.221f,x)*Ramp(.374f,.289f,x);
                float apron=Ramp(.097f,.058f,x)*front*Ramp(.588f,.626f,y)*Ramp(.718f,.655f,band);
                // Four overlapping turns, rolled top and lower edges, with
                // a narrower reinforced front. Follow the same curved edge
                // as the indigo wrap in the material.
                float lip=RoundPatch((band-.651f)/.011f)+RoundPatch((band-.778f)/.012f);
                float turns=Mathf.Cos((band-.65f+.002f*Mathf.Sin(p.x*11))*184.8f);
                float trim=waist*(.0046f+.0037f*lip+.0016f*turns)*width;
                trim+=.0049f*apron;
                // Knit binding at the neck and the rolled arm openings.
                // Gather along diagonal lines from the loaded armpit, and
                // spread into broader folds over the waist.
                float tape=RoundPatch((neckDistance-.013f)/.018f)+
                    Ramp(1.13f,1.22f,y)*RoundPatch((rim-.011f)/.013f);
                float line=y-.105f*x-.021f*Mathf.Sin(p.x*8+.44f);
                float tuck=RoundPatch((line-1.132f)/.024f)-.8f*RoundPatch((line-1.099f)/.018f);
                float pull=flank*(RoundPatch((line-1.071f+.11f*x)/.017f)-
                                .64f*RoundPatch((line-1.047f+.11f*x)/.016f));
                float lower=y+.038f*Mathf.Sin(7*p.x+.18f);
                float slack=(.29f+.71f*side)*(RoundPatch((lower-.892f)/.026f)-
                              .58f*RoundPatch((lower-.853f)/.018f));
                float ripple=(.0069f*tuck+.0064f*pull)*front+.0055f*slack;
                float chest=Ramp(.836f,1.27f,y);
                float belly=Ramp(.77f,.934f,band)*Ramp(1.225f,1.016f,y)*(.22f+.78f*front)*width;
                float collar=Ramp(1.306f,1.478f,y)*Ramp(.121f,.192f,x)*Ramp(.32f,.263f,x);
                radial.y=.68f*collar;
                return new KnitPoint{
                    upright=radial.normalized, chest=chest,
                    underarm=Ramp(.13f,.26f,x)*Ramp(.92f,1.12f,y)*Ramp(1.41f,1.32f,y)*Ramp(.52f,.19f,armWeight),
                    rest=trim+fabric*(.004f+.0043f*tape+ripple),
                    belly=belly,
                    tension=front*fabric*flank*(.003f*tuck+.004f*pull),
                    breathing=.0045f*belly+.0056f*body*front*Ramp(.298f,.147f,x)*RoundPatch((y-1.229f)/.132f),
                    crease=ripple*fabric
                };
            }

            void DrapeRikishi(FighterView v){
                int start=portrait.Length-knitEdges.Length;
                for(int k=0;k<knitEdges.Length;k++){
                    int i=start+k;
                    var edge=knitEdges[k];
                    portrait[i]=(portrait[edge.a]+portrait[edge.b])*.5f;
                    shading[i]=(shading[edge.a]+shading[edge.b]).normalized;
                }
                // The pelvis and two elbows already have damped second-order
                // responses in Drape. Reuse them so hold, pause, snap to a new
                // pose and wall-clock variation cannot advance a second clock.
                float effort=Mathf.Clamp01(v.effort);
                float breath=falling?0:Mathf.Sin(v.time*(3.14f+effort*.94f)+identity*.874f);
                var lag=Vector3.ClampMagnitude(trailing[0]*.29f,.012f);
                float leftPull=Mathf.Clamp((trailing[1].y-trailing[0].y)*19,-.72f,.72f);
                float rightPull=Mathf.Clamp((trailing[2].y-trailing[0].y)*19,-.72f,.72f);
                var a=transform[arm[0]+1].MultiplyPoint3x4(bind[arm[0]+1]);
                var b=transform[arm[1]+1].MultiplyPoint3x4(bind[arm[1]+1]);
                ref readonly var belt=ref transform[hips];
                ref readonly var torso=ref transform[chest];
                for(int k=0;k<knitPoints.Length;k++){
                    ref readonly var cut=ref knitPoints[k];
                    int i=cut.index;
                    // Only the middle panel bridges the two moving frames.
                    Vector3 axis,slope;
                    if(cut.chest<=0){
                        axis=belt.MultiplyVector(cut.upright);slope=belt.MultiplyVector(cut.slope);
                    }else if(cut.chest>=1){
                        axis=torso.MultiplyVector(cut.upright);slope=torso.MultiplyVector(cut.slope);
                    }else{
                        axis=Vector3.LerpUnclamped(belt.MultiplyVector(cut.upright),torso.MultiplyVector(cut.upright),cut.chest);
                        slope=Vector3.LerpUnclamped(belt.MultiplyVector(cut.slope),torso.MultiplyVector(cut.slope),cut.chest);
                    }
                    float pull=cut.upright.x<0?leftPull:rightPull;
                    float relief=cut.rest+breath*cut.breathing+(effort+pull)*cut.tension+.20f*cut.crease*breath;
                    // Compress the shirt underneath a tucked elbow instead
                    // of letting the torso bulge through the upper arm.
                    if(cut.underarm>0&&!falling){
                        float d2=Mathf.Min((portrait[i]-a).sqrMagnitude,(portrait[i]-b).sqrMagnitude);
                        if(d2<.041f)relief-=.048f*cut.underarm*Ramp(.201f,.086f,Mathf.Sqrt(d2));
                    }
                    portrait[i]+=axis*relief+lag*cut.belly;
                    shading[i]=(shading[i]-slope*(1+.12f*breath+.11f*pull)).normalized;
                    if(falling)portrait[i].y=Mathf.Max(.004f-v.floorY,portrait[i].y);
                }
            }
        }
    }
}
