using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        sealed partial class FieldBody {
            // Publication 51. Measurements in metres, -Z toward the spectator
            // in the original scan. Keep the hand, joint and eye anchors.
            static float RoundPatch(float distance) => Mathf.Exp(-distance*distance);
            // A sparse second layer breaks the edge of the bound knot. Use
            // actual post-drape roots, including fine splits at the rolled end.
            struct CrownGuide {
                internal int vertex;
                internal Vector3 along,across;
                internal float lift,bend;
            }
            // Only flyaways move. Sample a point above the neck so turns
            // and nods have leverage. Use exponential decay at the pose rate.
            struct KnotMotion {
                bool ready;
                Vector3 previous;
                internal Vector3 lag;
                internal void Step(Vector3 at,float dt){
                    var shift=at-previous;
                    previous=at;
                    if(!ready||dt>.15f||shift.sqrMagnitude>.0324f){
                        lag=Vector3.zero;ready=true;return;
                    }
                    if(dt<=0)return;
                    float blend=1-Mathf.Exp(-31f*dt);
                    var goal=Vector3.ClampMagnitude(shift*(-.0017f/dt),.00185f);
                    lag+=(goal-lag)*blend;
                }
                internal Vector3 Bend(Vector3 across,Vector3 along){
                    // Bend along the ribbon width only. Conserve centreline
                    // length and retain the surface-normal lift at every tip.
                    float len2=along.sqrMagnitude;
                    var axis=across.normalized;
                    float d=Vector3.Dot(axis,lag)*Mathf.Clamp01(len2/.000128f);
                    var moved=along+axis*d;
                    return moved*Mathf.Sqrt(len2/Mathf.Max(1e-10f,moved.sqrMagnitude));
                }
            }
            KnotMotion knotMotion;
            CrownGuide[] crownGuides;
            Vector3[] crownPoints,crownAxes;
            Mesh crownMesh;
            Material crownDye;
            MeshRenderer crownRenderer;
            internal void SetBodyVisible(bool visible){
                surface.enabled=visible;
                if(crownRenderer)crownRenderer.enabled=visible;
            }
            static CrownGuide[] CombCrown(Vector3[] points,Vector3[] normals){
                var roots=new HashSet<Vector3>();
                var guides=new List<CrownGuide>();
                var seed=new System.Random(51073);
                float Noise() => (float)seed.NextDouble();
                for(int i=0;i<points.Length;i++){
                    var p=points[i];
                    if(p.y<1.689f||Mathf.Abs(p.x)>.091f||Mathf.Abs(p.z+.067f)>.102f||!roots.Add(p))continue;
                    float turn=Ramp(1.706f,1.766f,p.y);
                    var comb=new Vector3(.16f-.81f*turn+.32f*(Noise()-.5f),1-.76f*turn,.43f-.77f*turn);
                    var n=normals[i].normalized;
                    var width=Vector3.Cross(n,comb);
                    if(width.sqrMagnitude<.024f)continue;
                    width.Normalize();
                    var tangent=Vector3.Cross(width,n);
                    float r=Noise();
                    guides.Add(new CrownGuide{vertex=i,along=tangent*(.004f+.008f*r),
                        across=width*(.00018f+.00027f*Noise()),lift=.00075f+.0027f*r*r,
                        bend=3.6f*(Noise()-.5f)});
                }
                int count=Math.Min(guides.Count,512);
                var result=new CrownGuide[count];
                for(int i=0;i<count;i++)result[i]=guides[i*guides.Count/count];
                return result;
            }
            void BindCrown(){
#if !JADE_HDRP
                var shader=Resources.Load<Shader>("Fibres");
                if(!shader||!shader.isSupported)return;
                crownGuides=CombCrown(portrait,shading);
                int count=crownGuides.Length;
                if(count==0)return;
                var dye=mesh.uv;
                var uv=new Vector2[count*5];
                var arc=new Vector3[uv.Length];
                crownPoints=new Vector3[uv.Length];
                crownAxes=new Vector3[uv.Length];
                int[] indices=new int[count*9];
                for(int j=0;j<count;j++){
                    int k=j*5,t=j*9;
                    var g=crownGuides[j];
                    for(int s=0;s<5;s++){
                        uv[k+s]=dye[g.vertex];
                        arc[k+s]=new Vector3(s<2?0:s<4?.52f:1,.89f+.078f*g.bend,2);
                    }
                    indices[t]=k;indices[t+1]=k+1;indices[t+2]=k+2;
                    indices[t+3]=k+1;indices[t+4]=k+3;indices[t+5]=k+2;
                    indices[t+6]=k+2;indices[t+7]=k+3;indices[t+8]=k+4;
                }
                crownMesh=new Mesh{name="Swept knot fibres"};
                crownMesh.MarkDynamic();
                PoseCrown(Matrix4x4.identity);
                crownMesh.uv=uv;crownMesh.SetUVs(1,arc);
                crownMesh.SetTriangles(indices,0,false);crownMesh.bounds=mesh.bounds;
                crownDye=new Material(shader){mainTexture=material.mainTexture};
                var knot=new GameObject("Chonmage");
                knot.transform.SetParent(surface.transform,false);
                knot.AddComponent<MeshFilter>().sharedMesh=crownMesh;
                crownRenderer=knot.AddComponent<MeshRenderer>();
                crownRenderer.sharedMaterial=crownDye;
                crownRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
#endif
            }
            void PoseCrown(Matrix4x4 face){
                if(!crownMesh)return;
                for(int j=0;j<crownGuides.Length;j++){
                    int k=j*5;
                    ref readonly var g=ref crownGuides[j];
                    var along=face.MultiplyVector(g.along);
                    var across=face.MultiplyVector(g.across);
                    along=knotMotion.Bend(across,along);
                    var root=portrait[g.vertex];
                    var rise=shading[g.vertex]*g.lift;
                    var mid=root+along*.52f+rise*.78f;
                    var tip=root+along+rise*.55f+across*g.bend;
                    crownPoints[k]=root-across;crownPoints[k+1]=root+across;
                    crownPoints[k+2]=mid-.66f*across;crownPoints[k+3]=mid+.66f*across;
                    crownPoints[k+4]=tip;
                    crownAxes[k]=crownAxes[k+1]=(mid-root).normalized;
                    crownAxes[k+2]=crownAxes[k+3]=(tip-root).normalized;
                    crownAxes[k+4]=(tip-mid).normalized;
                }
                crownMesh.SetVertices(crownPoints,0,crownPoints.Length,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
                crownMesh.SetUVs(2,crownAxes);
            }
            void ReleaseCrown(){
                if(crownMesh)UnityEngine.Object.Destroy(crownMesh);
                if(crownDye)UnityEngine.Object.Destroy(crownDye);
            }
            static float Lobe(float x,float y,float rx,float ry){
                x/=rx;y/=ry;
                return Mathf.Exp(-x*x-y*y);
            }
            // Pupil-registered sculpt. Measured in bind millimetres, Z forward.
            // The open lids, nostril rims and central lip seam stay on the scan.
            // A single continuous map keeps both sides of each UV cut together.
            static Vector3 PortraitHead(Vector3 p){
                float h=1000*p.y-1538.51f, z=-1000*p.z-198.95f;
                float lateral=1000*p.x-2f, x=Mathf.Abs(lateral), sign=Mathf.Sign(lateral);
                if(h< -231 || h>137 || x>202)return p;
                float gate=Ramp(-231,-148,h)*Ramp(137,92,h)*Ramp(201,137,x);
                float face=Ramp(-112,-17,z)*gate;
                float side=Ramp(-225,-82,z)*gate;
                float bridge=Lobe(x,h+6,16,34);
                float ridge=Lobe(x-42,h-24-.20f*(x-42),36,12);
                float socket=Lobe(x-48,h,24,10);
                float browPress=Lobe(x-25,h-27,22,17);
                float browTip=Lobe(x-56,h-32,28,16);
                float frown=Lobe(x-10-.19f*(h-26),h-30,4.7f,21);
                float bag=Lobe(x-54,h+16-.015f*(x-48)*(x-48),27,6.2f);
                float rim=Lobe(x-50,h+8,23,6);
                float cheekbone=Lobe(x-78,h+34,34,22);
                float temple=Lobe(x-98,h-8,19,39);
                float cheek=Lobe(x-97,h+69,31,31);
                float snarl=Lobe(x-32+.408f*(h+64),h+70,5.1f,24);
                float fold=Lobe(x-42+.374f*(h+66),h+76,14,25);
                float jowl=Lobe(x-89,h+99,31,34);
                float jowlEdge=Lobe(x-59+.34f*(h+98),h+106,7,20);
                float corner=Lobe(x-35,h+89,16,9);
                float lowerLip=Lobe(x,h+96,26,6);
                float crease=Lobe(x,h+105+.052f*x,26,5);
                float tip=Lobe(x,h+48,22,13),alar=Lobe(x-23,h+49,11,9);
                float noseCut=Lobe(x-30+.16f*(h+47),h+45,4.3f,12);
                float jaw=Lobe(x-111,h+117,66,52);
                float chin=Lobe(x,h+134,48,23);
                float neck=Lobe(x,h+164,79,17);
                float roll=Lobe(x-40,h+174-.19f*x,73,8);
                float bulk=Ramp(0,32,x)*Ramp(-210,-108,z)*Ramp(-30,-126,h);
                float dx=face*(2.8f*alar-4.5f*browPress+2.1f*cheekbone-2.6f*corner+1.3f*snarl)
                    +side*(-12.9f*jaw-5.6f*cheek-4.3f*temple+1.5f*jowl-2.5f*bulk);
                float dy=face*(-6.4f*browPress-2.4f*browTip+1.6f*rim+1.3f*alar-
                    2.9f*corner-1.8f*jowl+1.3f*lowerLip-1.5f*tip-1.25f*sign*ridge)
                    +side*(5.9f*jaw-4.6f*chin-3.8f*neck);
                float dz=face*(3.6f*bridge+3.2f*ridge-1.85f*socket+2.45f*browPress-1.82f*frown+
                    2.25f*rim-1.73f*bag+4.2f*cheekbone-4.8f*temple-4.6f*cheek-
                    2.6f*snarl+4.9f*fold-2.1f*jowlEdge+3.1f*jowl-1.3f*corner+
                    1.6f*lowerLip-1.2f*crease+3.1f*tip+2.5f*alar-1.7f*noseCut)
                    +side*(-8.4f*jaw+4.3f*chin-7.2f*neck+4.2f*roll);
                // Helix, antihelix, lobule and antitragus. Pull in the high
                // ear tips, settle the lobes and recess the exposed concha.
                float ear=Ramp(93,121,x)*Ramp(-91,-117,z)*Ramp(-208,-166,z)*gate;
                float yEar=h-1,earZ=z+137+.24f*yEar;
                float cup=Lobe(earZ,yEar-5,12,18);
                float inner=Lobe(earZ+10,yEar-11,7,18);
                float edge=Lobe(earZ+1,yEar-23,19,6);
                float tragus=Lobe(earZ-12,yEar+4,6,10);
                float lobe=Lobe(earZ,yEar+32,15,12);
                float compress=Lobe(earZ,yEar,47,53);
                dx+=ear*(2.8f*inner+2.8f*tragus+1.6f*edge-4.3f*cup-3.5f*lobe-2.6f*compress);
                dy-=ear*compress*(.265f*yEar+3.8f);
                dz+=ear*(.044f*yEar+2.1f*cup-1.6f*inner-2.5f*lobe-2.3f)*compress;
                // Slightly uneven cheek pads, pulled by the same resting scowl.
                dy+=face*sign*(1.45f*fold+.76f*corner);
                return p+new Vector3(sign*dx,dy,-dz)*.001f;
            }

            static Vector3 Chonmage(Vector3 p){
                // Bound root and a flattened, side-swept knot with a turned
                // end. Shape the locks around that axis in actual geometry.
                float y=p.y*1000,x=p.x*1000-13,z=-p.z*1000-80;
                float neck=Ramp(1683,1705,y);
                float tie=RoundPatch((y-1706)*.071f);
                float fold=RoundPatch((y-1742)*.035f);
                float t=Ramp(1685,1750,y);
                float a=Mathf.Atan2(x,z);
                float swept=Ramp(19,46,Mathf.Sqrt(x*x+z*z));
                float ripple=swept*(1.5f*Mathf.Sin(9*a+(y-1700)*.025f)+.67f*Mathf.Cos(15*a-.044f*y));
                float u=x*(-.212f*tie+.061f*fold)+ripple*Mathf.Sin(a)-7f-9f*t;
                float v=z*(-.224f*tie-.13f*fold)+ripple*Mathf.Cos(a)-11f-2.4f*t;
                float w=fold*(3.1f-.102f*x)-.14f*Mathf.Max(0,y-1739)+.55f*ripple;
                return p+new Vector3(u,w,-v)*(.001f*neck);
            }
            static Vector3 RikishiShape(Vector3 p){
                float x=Mathf.Abs(p.x), y=p.y, front=-p.z;
                float side=Mathf.Sign(p.x);
                Vector3 d=Vector3.zero;
                if(y>1.318f && x<.208f){
                    // A broad, tied fan over a narrow, bound root. Preserve
                    // the original UV seam and the scalp beneath the tie.
                    if(y>1.672f)return Chonmage(p);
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
                return PortraitHead(p+d);
            }

            void FitRikishi(int[] triangles){
                for(int i=0;i<source.Length;i++)world[i]=RikishiShape(source[i]);
                CommitSculpt(triangles,false);
            }

            // The raw character has a 98 mm pupil span, equally thick upper
            // and lower arms and a cylindrical ankle. Refit the envelope only
            // after recording the studio coordinates, so skin, the woven neck
            // binding, hair roots and fine facial movements stay registered.
            // All variables here are metres in the T pose, front toward -Z.
            static Vector3 Proportions(Vector3 p){
                float x=Mathf.Abs(p.x),y=p.y,z=-p.z,sign=Mathf.Sign(p.x);
                Vector3 q=p;
                if(y>1.19f && x<.36f){
                    float throat=Ramp(1.23f,1.475f,y)*Ramp(.324f,.149f,x);
                    float skull=Ramp(1.221f,1.405f,y)*Ramp(.288f,.142f,x);
                    float nape=Ramp(-.156f,.045f,z);
                    // Preserve a thick sternomastoid behind the angle of the
                    // jaw. Draw the cheek pads up and back to uncover the neck.
                    float cheek=Lobe(x-.081f,y-1.455f,.071f,.067f);
                    q.x-=(.244f-.106f*cheek)*skull*(p.x-.002f);
                    q.y+=skull*(.008f-.226f*(y-1.535f));
                    q.z+=throat*(.201f*(z-.031f)+.008f*nape);
                    float fold=Lobe(x-.065f,y-1.377f+.164f*x,.094f,.014f)*nape;
                    q.z+=.0047f*fold-.007f*cheek*throat;
                    // Seat the fan against the wrapped root. Flatten and
                    // turn its tip rather than leaving a tall spherical cap.
                    float bun=Ramp(1.681f,1.765f,y);
                    q.y-=bun*(.004f+.05f*p.x);
                    q.z+=.008f*bun;
                }
                // Carry the flank under the lower ribs into the belt. Keep
                // the obi's binding and the upper leg contours continuous.
                if(y>.59f && y<1.19f){
                    float flank=Ramp(.59f,.78f,y)*Ramp(1.19f,1.01f,y);
                    float rib=RoundPatch((y-.98f)/.097f);
                    float sash=RoundPatch((y-.784f)/.062f);
                    q.x-=p.x*flank*(.041f+.031f*rib+.017f*sash);
                    float apron=Ramp(.03f,.177f,z)*flank;
                    q.z+=apron*(.009f+.009f*sash-.006f*rib);
                    // The oblique descends toward the hip. Fade the lower
                    // abdominal volume above the band instead of a cylinder.
                    float sideWall=Ramp(.105f,.245f,x)*flank;
                    float oblique=RoundPatch((y-.914f-.29f*(x-.16f))/.061f);
                    float lower=RoundPatch((y-.861f+.81f*p.x*p.x)/.051f);
                    q.x+=p.x*sideWall*(.032f*oblique-.021f*lower);
                    q.z-=apron*lower*Ramp(.218f,.087f,x)*.0085f;
                    // Carry forward mass down toward the belt, with a broad
                    // crease over its upper edge. A single field deforms skin
                    // and clothing together so their shared vertices stay shut.
                    float sag=RoundPatch((y-.916f+.57f*x*x)/.125f)*Ramp(.308f,.13f,x);
                    float binding=RoundPatch((y-.819f+.31f*x*x)/.031f);
                    float fold=RoundPatch((y-.868f+.57f*x*x)/.046f);
                    q.y-=apron*sag*(.014f+.004f*fold);
                    q.z+=apron*(.013f*sag+.0065f*fold-.008f*binding);
                    q.x+=p.x*sideWall*(.024f*fold-.035f*binding);
                }
                if(y>1.15f && x>.18f && x<.738f){
                    float arm=Ramp(1.15f,1.295f,y)*Ramp(.18f,.326f,x)*Ramp(.738f,.68f,x);
                    float cap=RoundPatch((x-.334f)/.083f);
                    float tricep=RoundPatch((x-.436f)/.068f);
                    float elbow=RoundPatch((x-.534f)/.043f);
                    float flexor=RoundPatch((x-.598f)/.047f);
                    float wrist=Ramp(.582f,.693f,x);
                    float bend=Ramp(.536f,.743f,x);
                    float axis=.064f-.139f*bend;
                    float depth=p.z-axis;
                    // The outer shoulder in the source is a nearly perfect
                    // round cap. Drop its lateral edge into the insertion.
                    // Keep the rear of the triceps fuller than the front,
                    // then taper from the forearm belly to the wrist.
                    float height=y-1.376f;
                    float outer=Ramp(.011f,.104f,depth);
                    float insertion=RoundPatch((x-.413f+.28f*height+.09f*depth)/.041f);
                    float elbowLine=RoundPatch((x-.532f-.18f*height)/.026f);
                    float wristBone=RoundPatch((x-.696f-.09f*height)/.019f);
                    float fore=Ramp(.52f,.603f,x)*Ramp(.725f,.683f,x);
                    float shelf=RoundPatch((x-.295f)/.064f)*Ramp(.027f,.111f,height);
                    q.z+=arm*depth*(-.149f+.060f*cap-.081f*elbow+.058f*flexor-.115f*wrist
                        +.098f*outer*tricep-.044f*insertion+.071f*outer*wristBone);
                    q.y+=arm*(height*(.05f*cap+.069f*tricep-.093f*elbow+.066f*flexor
                            -.054f*insertion-.082f*fore)+.005f*shelf-.009f*tricep-.005f*cap);
                    // Narrow the deltoid insertion without shrinking the
                    // upper arm. Keep the shoulder seam continuous into the back.
                    float deltoid=RoundPatch((x-.352f+.18f*height)/.103f);
                    float groove=RoundPatch((x-.306f-.18f*height)/.049f);
                    q.y+=arm*(.005f*deltoid*Ramp(-.008f,.097f,height)-.004f*insertion);
                    q.z+=arm*outer*(.008f*deltoid-.006f*groove-.004f*insertion);
                    // Fossa on the inside of the elbow and the olecranon on
                    // the opposite side. Stay clear of the finger chains.
                    q.z+=arm*(.009f*elbowLine*RoundPatch((height+.009f)/.066f)*Ramp(-.005f,-.065f,depth)
                         +.009f*elbow*Ramp(.047f,.115f,depth)
                         +.003f*insertion*Ramp(-.018f,-.081f,depth));
                    // The extensor mass starts behind the elbow, then crosses
                    // the radius on the way to the thumb. Keep a softer
                    // inside contour and a shallow groove below the deltoid.
                    float radius=RoundPatch((height-.032f+.38f*(x-.606f))/.038f)*fore;
                    float biceps=RoundPatch((x-.464f+.21f*height)/.063f)*Ramp(.01f,-.075f,depth);
                    float tendons=RoundPatch((x-.649f)/.059f)*Ramp(.032f,.091f,depth);
                    q.z+=arm*(.0081f*radius*Ramp(.029f,.094f,depth)-.0065f*biceps
                        -.0062f*tendons+.0078f*insertion*Ramp(-.024f,-.085f,depth));
                    q.y+=arm*(.0046f*radius+.075f*height*(biceps-.84f*elbowLine));
                }
                if(y>.077f && y<.57f && x>.056f){
                    float side=Ramp(.056f,.15f,x);
                    float lower=Ramp(.077f,.146f,y)*Ramp(.57f,.407f,y)*side;
                    float ankle=RoundPatch((y-.159f)/.086f);
                    float belly=RoundPatch((y-.308f)/.089f);
                    var centre=KneeCentre(sign);
                    float knee=RoundPatch((y-centre.y)/.052f);
                    float shaft=centre.x;
                    float depth=p.z-(.125f+(centre.z-.125f)*Mathf.Clamp01((y-.073f)/(centre.y-.073f)));
                    q.x-=(p.x-sign*shaft)*lower*(.203f*ankle+.094f*belly+.066f*knee);
                    q.z-=depth*lower*(.174f*ankle+.133f*belly+.068f*knee);
                    q.z+=lower*(.012f*belly*Ramp(.01f,.11f,depth)
                        -.012f*knee*Ramp(-.01f,-.107f,depth)*RoundPatch((x-shaft)/.07f));
                    // The paired calf heads end at different heights. Recess
                    // the tendon between the soleus and the heel and leave
                    // small bony peaks either side of the ankle. The heel
                    // and toe contacts remain on their original plane.
                    float across=x-shaft;
                    float heads=RoundPatch((y-.322f-.25f*across)/.065f);
                    float achilles=RoundPatch((y-.174f)/.075f);
                    float malleolus=RoundPatch((y-.119f+.16f*across)/.031f);
                    // Bias the outside ankle lower, and let the Achilles narrow
                    // above the heel without changing the sole or ankle pivot.
                    float sideBone=RoundPatch((y-.123f+.21f*across)/.022f)*RoundPatch(depth/.061f);
                    q.x+=lower*sign*across*(.061f*sideBone-.058f*achilles*Ramp(.009f,.062f,depth));
                    float shin=RoundPatch((across-.018f+.105f*(y-.26f))/.029f);
                    float tendon=RoundPatch((y-centre.y+.068f)/.031f);
                    float front=Ramp(-.031f,-.102f,depth);
                    q.x+=lower*sign*across*((.057f*heads-.14f*achilles)*Ramp(.005f,.079f,depth)
                         +.086f*malleolus-.084f*tendon);
                    q.z+=lower*(front*(.0082f*tendon-.0069f*shin*belly)
                         +Ramp(.024f,.096f,depth)*(.0097f*heads-.008f*achilles-.0093f*knee));
                }
                return q;
            }
            // Publication 51, measured on the fitted standing scan. The old
            // 417 mm fold sat on the shin, 66–75 mm below the hinge.
            static Vector3 KneeCentre(float side)=>side>0
                ?new Vector3(.238f,.483f,.030f):new Vector3(.254f,.492f,.031f);
            // The 51 scan measures nearly 400 mm along each sole and 245 mm
            // from wrist to fingertip. Resize about each fixed joint, following
            // the actual asymmetry of the bind pose. Keep the underside on its
            // original plane. Blend out before reaching the elbows and calves.
            const float palmFit=.868f, soleFit=.799f;
            Vector3 FitEnds(Vector3 p){
                int side=p.x<0?0:1;
                if(p.y<.204f){
                    var offset=p-bind[leg[side]+2];
                    float taper=Ramp(.204f,.089f,p.y)*(1-soleFit);
                    p.x-=offset.x*taper;p.z-=offset.z*taper;
                    // Narrow the transition into the heel with the scan's
                    // own ankle as centre. Do not move the sole or toe pivot.
                    float bridge=Ramp(.078f,.126f,p.y)*Ramp(.204f,.144f,p.y);
                    float back=Ramp(-.076f,.026f,offset.z);
                    p.x-=offset.x*bridge*(.082f+.078f*back);
                    p.z-=bridge*(.095f*offset.z*back+.004f*back);
                    // Medial and lateral malleoli sit at different heights.
                    float outboard=offset.x*(side==0?-1:1);
                    float bump=RoundPatch((p.y-.116f+.19f*outboard)/.023f)*
                        RoundPatch((offset.z-.009f)/.036f)*bridge;
                    p.x+=.081f*offset.x*bump;
                    // Taper the Achilles just above the heel. Leave both
                    // malleoli and the ground-contact surface independent.
                    float cord=bridge*back*RoundPatch((p.y-.147f)/.039f);
                    p.x-=.087f*offset.x*cord;
                    p.z+=.0031f*cord*RoundPatch(offset.x/.022f);
                }else if(p.y>1.19f&&Mathf.Abs(p.x)>.615f){
                    var wrist=bind[arm[side]+2];
                    float taper=Ramp(.615f,.720f,Mathf.Abs(p.x))*(1-palmFit);
                    p-=(p-wrist)*taper;
                }
                return p;
            }
            void FitProportions(int[] triangles){
                for(int i=0;i<source.Length;i++)world[i]=FitEnds(Proportions(source[i]));
                // Keep every finger pivot and the contact samples inside the
                // refitted mesh. Their bind-space axes are unchanged.
                for(int s=0;s<2;s++){
                    int hand=arm[s]+2,foot=leg[s]+2;
                    for(int k=1;k<=15;k++)bind[hand+k]=FitEnds(bind[hand+k]);
                    bind[foot+1]=FitEnds(bind[foot+1]);
                    holdPoint[s]*=palmFit;
                }
                CommitSculpt(triangles,true);
                BindFlexions();
            }
            void CommitSculpt(int[] triangles,bool wholeBody){
                // Transport the original artist's normals by the difference
                // between the geometric normals before and after sculpting.
                // UV-island duplicates get exactly the same position delta.
                var pre=new Vector3[source.Length];
                var post=new Vector3[source.Length];
                for(int t=0;t<triangles.Length;t+=3){
                    int a=triangles[t],b=triangles[t+1],c=triangles[t+2];
                    Vector3 old=Vector3.Cross(source[b]-source[a],source[c]-source[a]);
                    Vector3 next=Vector3.Cross(world[b]-world[a],world[c]-world[a]);
                    pre[a]+=old;pre[b]+=old;pre[c]+=old;
                    post[a]+=next;post[b]+=next;post[c]+=next;
                }
                // One transport per welded vertex. Splitting the normal
                // field along a UV border leaves a stripe on the jaw and ear.
                var first=new Dictionary<Vector3,int>(4096);
                for(int i=0;i<source.Length;i++){
                    var p=source[i];
                    if(!wholeBody&&(p.y<=1.315f||Mathf.Abs(p.x)>.202f))continue;
                    if(!first.TryGetValue(p,out int id)){first.Add(p,i);continue;}
                    pre[id]+=pre[i];post[id]+=post[i];
                }
                for(int i=0;i<source.Length;i++){
                    int id=first.TryGetValue(source[i],out int primary)?primary:i;
                    source[i]=world[i];
                    var a=pre[id].normalized;var b=post[id].normalized;
                    var axis=Vector3.Cross(a,b);float cosine=Vector3.Dot(a,b);
                    if(cosine<.6f || axis.sqrMagnitude<1e-10f)continue;
                    var turn=Vector3.Cross(axis,normal[i]);
                    normal[i]=(normal[i]+turn+Vector3.Cross(axis,turn)/(1+cosine)).normalized;
                }
            }

            // Correctives are fitted once to the final anatomy, not to the
            // unscaled scan used for the pigment coordinates. Position keys
            // rather than UVs or source normals keep opposing seams together.
            struct Flexion {
                internal int vertex,side;
                internal float lower;
                internal Vector3 delta,slope;
            }
            Flexion[] armFlexions;
            static Vector3 ArmCompression(Vector3 p){
                float x=Mathf.Abs(p.x), h=p.y-1.376f;
                if(x<.314f||x>.695f||h<-.153f||h>.163f)return Vector3.zero;
                float depth=p.z-.064f+.139f*Ramp(.536f,.743f,x);
                float front=Ramp(.034f,-.063f,depth);
                float rear=Ramp(.004f,.073f,depth);
                float line=x-.531f-.18f*h;
                float fossa=RoundPatch(line/.026f)*RoundPatch(h/.074f);
                float tendon=RoundPatch((line+.030f)/.024f)*RoundPatch((h-.054f)/.040f);
                float biceps=Lobe(x-.457f,h-.008f,.065f,.092f);
                float extensor=Lobe(x-.587f,h-.017f,.047f,.079f);
                float end=Ramp(.314f,.391f,x)*Ramp(.695f,.635f,x)
                           *Ramp(-.153f,-.093f,h)*Ramp(.163f,.104f,h);
                // In a deep bend the inside of the elbow closes, while the
                // outside retains volume. The soft bulge on the upper arm
                // ends short of the hinge rather than swelling the whole arm.
                return new Vector3(0,h*(.08f*biceps+.079f*extensor+.103f*fossa),
                    front*(.010f*fossa-.008f*biceps-.003f*tendon-.004f*extensor)
                    +rear*(.0045f*fossa+.003f*extensor))*end;
            }
            void BindFlexions(){
                var cuts=new List<Flexion>(1024);
                const float span=.001f;
                for(int i=0;i<source.Length;i++){
                    var p=source[i];
                    var delta=ArmCompression(p);
                    if(delta.sqrMagnitude<1e-11f)continue;
                    // Transport normals with the first-order inverse
                    // transpose of the deformation gradient. The three
                    // differences are evaluated only when fitting the mesh.
                    Vector3 n=normal[i];
                    float Slope(Vector3 axis)=>Vector3.Dot(n,ArmCompression(p+axis*span)
                                                -ArmCompression(p-axis*span))/(2*span);
                    cuts.Add(new Flexion{vertex=i,side=p.x<0?0:1,
                        lower=Ramp(.489f,.591f,Mathf.Abs(p.x)),delta=delta,
                        slope=new Vector3(Slope(Vector3.right),Slope(Vector3.up),Slope(Vector3.forward))});
                }
                armFlexions=cuts.ToArray();
            }
            float ElbowLoad(int joint){
                Vector3 upper=transform[joint].MultiplyVector(bind[joint+1]-bind[joint]).normalized;
                Vector3 lower=transform[joint+1].MultiplyVector(bind[joint+2]-bind[joint+1]).normalized;
                return Ramp(.79f,-.38f,Vector3.Dot(upper,lower));
            }
            internal static float FlexResponse(float load){
                const float knee=.66f;
                float u=Mathf.Clamp01((load-knee)/(1-knee));
                return Mathf.Min(load,knee)+(1-knee)*u*(1-.5f*u);
            }
            void FlexArms(){
                float a=ElbowLoad(arm[0]), b=ElbowLoad(arm[1]);
                for(int k=0;k<armFlexions.Length;k++){
                    ref readonly var f=ref armFlexions[k];
                    float load=f.side==0?a:b;
                    // Ease the soft tissue at the end of deep elbow flexion.
                    // Ease into a plateau so a locked elbow does not keep
                    // pumping the surface at the end of its range.
                    load=FlexResponse(load);
                    if(load<=0)continue;
                    ref readonly var upper=ref transform[arm[f.side]];
                    ref readonly var lower=ref transform[arm[f.side]+1];
                    portrait[f.vertex]+=load*Vector3.LerpUnclamped(upper.MultiplyVector(f.delta),
                                                                  lower.MultiplyVector(f.delta),f.lower);
                    shading[f.vertex]=(shading[f.vertex]-load*Vector3.LerpUnclamped(
                        upper.MultiplyVector(f.slope),lower.MultiplyVector(f.slope),f.lower)).normalized;
                }
            }

            // Additional render edges sit on the skinned surface. Preserve
            // the original topology for IK, contacts, the hem solver and UVs.
            struct KnitEdge { internal int a,b,twin; internal float crown; }
            struct KnitPoint {
                internal int index,frame;
                internal Vector3 upright, slope;
                internal float rest, breathing, chest, belly, tension, crease, underarm;
                internal float seat,pleat,gather,roll,ridge,binding,diagonal;
                internal float lapUnder,lapEdge;
            }
            KnitEdge[] knitEdges;
            KnitPoint[] knitPoints;

            // Measured on the dorsal surface in bind millimetres. The
            // terminal joint of a little finger already lies at the tip,
            // so a shared normalised nail length would overrun that digit.
            readonly struct FingerBed {
                internal readonly float x,z,u,w,reach,middle,end,length,radius;
                internal FingerBed(float x,float z,float rootX,float rootZ,
                    float middle,float end,float length,float radius){
                    this.x=x;this.z=z;this.middle=middle;this.end=end;
                    this.length=length;this.radius=radius;
                    reach=Mathf.Sqrt((x-rootX)*(x-rootX)+(z-rootZ)*(z-rootZ));
                    u=(x-rootX)/reach;w=(z-rootZ)/reach;
                }
                internal float Across(float px,float pz)=>(pz-z)*u-(px-x)*w;
                internal float Along(float px,float pz)=>(px-x)*u+(pz-z)*w;
            }
            // Follow the scan's bone chains after Hand, three joints each.
            static readonly FingerBed[] fingers={
                new FingerBed(930,199,832,147,53,21,9.4f,8.3f),
                new FingerBed(889,228,810,177,43,18,9.1f,8.2f),
                new FingerBed(927,158,847,118,44,17,8.6f,7.6f),
                new FingerBed(906,106,854,88,29,15,6.9f,6.2f),
                new FingerBed(805,242,758,155,50,22,10,9.3f)
            };

            static float FingerSpacing(Vector3 p){
                float x=Mathf.Abs(p.x)*1000,z=-p.z*1000+(p.x>0?7.25f:0);
                if(x<766)return .014f;
                foreach(var f in fingers){
                    float along=f.Along(x,z);
                    if(along> -17&&along<19&&Mathf.Abs(f.Across(x,z))<f.radius+7)return .0039f;
                }
                return x<815?.0115f:.0083f;
            }

            // Sculpt directly into the continuous moving skin. A narrow
            // depression around the convex nail leaves a cuticle rim and
            // the tip pad stays round below it. Bake the slope, curvature
            // and local occlusion once; only the pose changes during play.
            KnitPoint FingerSurface(Vector3 p,Vector3 n,ref Color32 color){
                int side=p.x<0?0:1;
                int palm=arm[side]+2,frame=palm;
                float x=Mathf.Abs(p.x)*1000,z=-p.z*1000+(side==1?7.25f:0);
                float down=Ramp(-.08f,-.76f,n.y),up=Ramp(.05f,.77f,n.y);
                float a=x-738+.52f*(z-74);
                float wrist=RoundPatch((a+1.8f*Mathf.Cos(z*.063f))/5.8f);
                float second=RoundPatch((a+10+.027f*z)/3.9f);
                float dip=(.51f*wrist+.24f*second)*(.23f+.77f*down);
                float rise=.35f*RoundPatch((a-9)/9)*down;
                float nail=0,polish=0;
                if(x>733)for(int j=0;j<fingers.Length;j++){
                    var f=fingers[j];
                    float u=f.Along(x,z),w=f.Across(x,z);
                    if(u< -f.reach-87||u>24||Mathf.Abs(w)>27)continue;
                    float root=u+f.reach;
                    float across=RoundPatch(w/(f.radius*1.24f));
                    float joint=RoundPatch((u+f.middle)/7.1f)+.8f*RoundPatch((u+f.end)/5.3f);
                    float knuckle=RoundPatch((root-1)/10)*across;
                    float web=RoundPatch((w-1)/12.8f)*Ramp(-38,-12,root);
                    if(web>.19f)frame=palm+1+3*j+(u< -f.middle?0:u< -f.end?1:2);
                    // The flattened pad and lateral creases flank each hinge.
                    float crease=RoundPatch((u+f.middle+3+.027f*w*w)/2.5f)
                        +.78f*RoundPatch((u+f.end+2+.034f*w*w)/2.25f);
                    float pad=RoundPatch((u+f.middle*.65f)/11)+.86f*RoundPatch((u+3)/9);
                    float tendon=RoundPatch((w-.056f*root)/5.4f)*RoundPatch((root+31)/33);
                    rise+=up*(1.62f*knuckle+.88f*joint*across+.85f*tendon)+.77f*pad*web*down;
                    dip+=web*(.53f*crease*(down+.56f*up)+.41f*joint*(1-down)*(1-up));
                    dip+=up*.45f*across*RoundPatch((root-11)/5.2f);
                    if(u< -16||u>17||Mathf.Abs(w)>15)continue;
                    float plate=Ramp(.34f,.80f,n.y);
                    float du=(u+.018f*w*w)/f.length,dv=w/f.radius;
                    float contour=Mathf.Sqrt(du*du+dv*dv*(.65f+.35f*dv*dv));
                    float lip=RoundPatch((contour-1.04f)/.195f)*plate;
                    float bed=Ramp(1.07f,.77f,contour)*plate;
                    nail=Mathf.Max(nail,bed);
                    rise+=bed*(1.05f-.38f*dv*dv)+.24f*lip;
                    dip+=.85f*lip;
                    polish+=bed*Ramp(.40f,.88f,du);
                }
                float border=Ramp(682,717,x);
                dip*=border;
                float height=Mathf.Clamp(rise*border-dip,-1.1f,2.04f)*.001f;
                if(Mathf.Abs(height)<.000014f&&nail<.01f)return default;
                color.r=(byte)Mathf.Clamp(color.r+27*nail-76*dip,0,255);
                color.g=(byte)Mathf.Clamp(color.g+32*nail-111*dip,0,255);
                color.b=(byte)Mathf.Clamp(color.b+43*nail+38*polish-80*dip,0,255);
                return new KnitPoint {upright=n,rest=height,chest=3,frame=frame};
            }

            // The shirt has long, nearly flat triangles across the ribs.
            // Split only the long edges, sharing every midpoint, including
            // opposite orientations. Red/green splitting prevents T-junctions.
            void CutSinglet(List<int> triangles,ref Vector2[] uv,ref Color32[] shade,List<Vector4> region){
                int original=portrait.Length;
                var rest=new List<Vector3>(portrait);
                var smooth=new List<Vector3>(shading);
                var welded=new Dictionary<Vector3,Vector3>();
                for(int i=0;i<original;i++){
                    var p=rest[i];
                    if(Mathf.Abs(p.x)<.195f&&p.y>.55f)continue;
                    welded.TryGetValue(p,out var sum);
                    welded[p]=sum+shading[i];
                }
                for(int i=0;i<original;i++)
                    if(welded.TryGetValue(rest[i],out var sum))smooth[i]=sum.normalized;
                var extra=new List<KnitEdge>(7400);
                var midpoints=new Dictionary<ulong,int>(7400);
                var output=new List<int>(triangles.Count+48000);
                int Edge(int a,int b){
                    Vector3 begin=rest[a],end=rest[b];
                    Vector3 p=(begin+end)*.5f;
                    float x=Mathf.Abs(p.x);
                    bool hand=x>.680f&&p.y>1.255f;
                    bool bun=p.y>1.684f&&x<.093f;
                    bool limb=(x>.240f&&x<.690f&&p.y>1.208f)||(x>.106f&&p.y<.540f&&p.y>.083f);
                    if(!limb&&!bun&&!hand&&(p.y<.595f || p.y>1.51f || x>.405f || (p.y>1.35f && x<.11f)))return -1;
                    float spacing=hand?FingerSpacing(p):bun?.0076f:limb?.029f:p.z>.035f?.044f:p.y>1.16f||p.y<.83f?.021f:.027f;
                    if((end-begin).sqrMagnitude<spacing*spacing)return -1;
                    if(a>b)(a,b)=(b,a);
                    ulong key=((ulong)(uint)a<<32)|(uint)b;
                    if(midpoints.TryGetValue(key,out int index))return index;
                    index=rest.Count;
                    midpoints.Add(key,index);
                    var na=smooth[a];var nb=smooth[b];
                    Vector3 n=(na+nb).normalized;
                    // Recover the curvature of the upper arm and calf between
                    // widely-spaced rings, in the posed surface normal frame.
                    float crown=limb&&!hand?Mathf.Clamp(.117f*Vector3.Dot(nb-na,rest[b]-rest[a]),
                        -.001f,.0037f)*Ramp(.49f,.89f,Vector3.Dot(na,nb)):0;
                    smooth.Add(n);
                    rest.Add(p);extra.Add(new KnitEdge{a=a,b=b,crown=crown});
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
                        else if(p.y>1.684f&&Mathf.Abs(p.x)<.093f)samples[i]=KnotFold(p);
                        else if(Mathf.Abs(p.x)>.68f&&p.y>1.255f)samples[i]=FingerSurface(p,shading[i],ref shade[i]);
                    }
                    if(id!=i&&i>=original){
                        // A split UV can have two different imported normals.
                        // Evaluate the curved midpoint only on the first copy.
                        knitEdges[i-original].twin=id+1;
                    }
                    if(id!=i&&samples[id].chest>2.5f)shade[i]=shade[id];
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

            // Comb the swept locks into the tied knot. Grooves follow
            // its local ellipsoid and converge at the wrapped root.
            static KnitPoint KnotFold(Vector3 p){
                float y=p.y-1.738f;
                var radial=new Vector3(p.x+.003f,1.39f*y,p.z+.067f);
                float radius=Mathf.Sqrt(radial.x*radial.x+radial.z*radial.z);
                float a=Mathf.Atan2(radial.x,radial.z)+y*2.5f;
                float neck=RoundPatch((y+.034f)/.0044f);
                float t=Ramp(-.054f,-.031f,y)*Ramp(.013f,.048f,radius);
                float sweep=15*a+y*29+Mathf.Sin(4*a+y*23)*.48f;
                float curl=.74f*Mathf.Cos(sweep)+.36f*Mathf.Cos(1.94f*sweep);
                float line=RoundPatch((y+.031f)/.0033f)+.73f*RoundPatch((y+.038f)/.0036f);
                return new KnitPoint{upright=radial.normalized,chest=2,
                    rest=.00127f*t*(.81f*curl-.84f*neck+1.19f*line)};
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
                rim=Mathf.Min(rim,.099f*(.58f-armWeight)+.145f*Ramp(1.238f,1.319f,y));
                float u=x/.15f;
                // Match the bind-space cut in PortraitFit.rikishiBib.
                float neckHeight=Mathf.Lerp(1.477f,1.268f,Ramp(.028f,-.128f,p.z))+.140f*u*u;
                float neckDistance=(neckHeight-y)/(1+10*x);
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
                // Tension spreads out from an offset tuck. Precompute the
                // run of the warp and its gradient in the same bind space
                // as the turns so highlights follow each compressed edge.
                float tuckLine=band-.713f+.061f*p.x+.005f*Mathf.Sin(22*p.x);
                float panel=front*waist*width;
                float roll=panel*Mathf.Sin(tuckLine*122f);
                float ridge=panel*Mathf.Cos(tuckLine*122f)*.183f;
                // Four layers stand clear of the shirt. Keep the lower fold
                // softer where the thighs press into the weave.
                // The narrow crease where the thighs meet has no room for
                // another layer. Ease the added thickness onto the outer shell.
                float room=Ramp(.176f,.282f,x)+Ramp(.095f,.18f,Mathf.Abs(p.z-.026f));
                room=Mathf.Clamp01(room)*Ramp(.663f,.703f,band)*(.46f+.54f*Mathf.Max(front,flank));
                float trim=waist*(.0047f+.00375f*lip+.00165f*turns
                    +room*(.0027f+.00205f*lip+.00105f*turns))*width;
                // Diagonal overlap and rolled welt at the tucked end. Shape
                // across a broad patch so the crease remains weld-safe.
                float bias=band-.714f+.148f*p.x+.007f*Mathf.Sin(15*p.x);
                float binding=waist*width*(.48f+.52f*front);
                float diagonal=RoundPatch((bias-.012f)/.027f)-.65f*RoundPatch((bias+.018f)/.024f);
                trim+=binding*((.00125f+.00255f*room)*diagonal+(.0006f+.0005f*room)*lip);
                // A bound edge and the recessed join between successive wraps.
                float seam=band-.706f+.014f*Mathf.Sin(9*p.x+.6f);
                trim+=(.0049f+.0013f*room)*apron+width*waist*((.0024f+.0008f*room)*RoundPatch((seam-.013f)/.014f)
                    -(.0017f+.0007f*room)*RoundPatch((seam+.006f)/.012f));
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
                float gather=y-1.022f+.31f*(x-.2f)+.021f*Mathf.Sin(p.x*16+1);
                float fan=flank*front*(RoundPatch(gather/.018f)-.69f*RoundPatch((gather-.024f)/.014f));
                // The back panel gathers toward the side seams under the belt.
                float rearLine=y-.95f+.28f*x-.012f*Mathf.Sin(13*p.x);
                float rear=(1-front)*width*(RoundPatch(rearLine/.029f)-.63f*RoundPatch((rearLine+.041f)/.024f));
                float ripple=.0051f*rear+(.0088f*tuck+.0087f*pull)*front+.0078f*slack+.0067f*fan;
                // A wide bias fold travels from the loaded side seam over
                // the abdomen. Keep both edges broad enough for the scan
                // tessellation. The tension channel flattens it on extension.
                float drag=y-.986f-.127f*p.x-.013f*Mathf.Sin(11*p.x+2.7f);
                float sweep=front*width*(RoundPatch(drag/.032f)-.69f*RoundPatch((drag+.037f)/.022f));
                ripple+=.0074f*sweep;
                // Weight above a stiff waist turn collects into a rounded fold.
                // The fitting follows the seated abdominal curve at the flank.
                float rollLine=band-.851f+.015f*Mathf.Sin(16*p.x+6*p.z);
                ripple+=width*(.0068f*RoundPatch(rollLine/.031f)
                    -.0032f*RoundPatch((rollLine+.031f)/.020f));
                float chest=Ramp(.836f,1.27f,y);
                float belly=Ramp(.77f,.934f,band)*Ramp(1.225f,1.016f,y)*(.22f+.78f*front)*width;
                float collar=Ramp(1.306f,1.478f,y)*Ramp(.121f,.192f,x)*Ramp(.32f,.263f,x);
                radial.y=.68f*collar;
                float foldY=band-.839f-.022f*Mathf.Sin(10*p.x);
                float press=front*width*Ramp(.59f,.64f,band)*Ramp(1.03f,.93f,band);
                // Bias-cut folds wrap around the hip and compress independently
                // on each loaded leg. Bake the rest relief with the normals.
                float wrap=press*RoundPatch((band-.842f)/.128f);
                float wrapLine=foldY+.046f*x+.005f*Mathf.Sin(27*p.x);
                ripple+=wrap*(.0056f*RoundPatch((wrapLine+.014f)/.017f)
                    -.0031f*RoundPatch((wrapLine-.004f)/.012f)+.0028f*RoundPatch((wrapLine-.032f)/.018f));
                return new KnitPoint{
                    upright=radial.normalized, chest=chest,
                    seat=Ramp(-.19f,.19f,p.x),roll=roll,ridge=ridge,
                    binding=binding,diagonal=diagonal,
                    // The exposed end of each lap rides on the turn below.
                    // Precompute their independent compression and slope in
                    // the welded hip frame, off the narrow inner-thigh seam.
                    lapUnder=room*binding*RoundPatch((band-.698f)/.079f)*(1-turns)*.5f,
                    lapEdge=room*binding*Mathf.Sin((band-.65f+.002f*Mathf.Sin(p.x*11))*184.8f),
                    gather=press*RoundPatch((band-.695f)/.123f),
                    pleat=press*(.0092f*RoundPatch((foldY-.021f)/.035f)-.0038f*RoundPatch((foldY+.022f)/.024f)),
                    underarm=Ramp(.13f,.26f,x)*Ramp(.92f,1.12f,y)*Ramp(1.41f,1.32f,y)*Ramp(.52f,.19f,armWeight),
                    rest=trim+fabric*(.004f+.0043f*tape+ripple),
                    belly=belly,
                    tension=fabric*(front*flank*(.003f*tuck+.004f*pull+.0017f*fan)-.0028f*sweep),
                    breathing=.0045f*belly+.0056f*body*front*Ramp(.298f,.147f,x)*RoundPatch((y-1.229f)/.132f),
                    crease=ripple*fabric
                };
            }

            float HipLoad(int joint){
                var thigh=transform[joint].MultiplyVector(bind[joint+1]-bind[joint]).normalized;
                var ahead=transform[hips].MultiplyVector(Vector3.back).normalized;
                return Ramp(.22f,.94f,Vector3.Dot(thigh,ahead));
            }
            void DrapeRikishi(FighterView v){
                FlexArms();
                int start=portrait.Length-knitEdges.Length;
                for(int k=0;k<knitEdges.Length;k++){
                    int i=start+k;
                    var edge=knitEdges[k];
                    portrait[i]=(portrait[edge.a]+portrait[edge.b])*.5f;
                    shading[i]=(shading[edge.a]+shading[edge.b]).normalized;
                    if(edge.twin>0)portrait[i]=portrait[edge.twin-1];
                    else if(edge.crown!=0)portrait[i]+=shading[i]*edge.crown;
                }
                // The pelvis and two elbows already have damped second-order
                // responses in Drape. Reuse them so hold, pause, snap to a new
                // pose and wall-clock variation cannot advance a second clock.
                float effort=Mathf.Clamp01(v.effort);
                float breath=falling?0:v.inhale;
                var lag=Vector3.ClampMagnitude(trailing[0]*.29f,.012f);
                float leftPull=Mathf.Clamp((trailing[1].y-trailing[0].y)*19,-.72f,.72f);
                float rightPull=Mathf.Clamp((trailing[2].y-trailing[0].y)*19,-.72f,.72f);
                var a=transform[arm[0]+1].MultiplyPoint3x4(bind[arm[0]+1]);
                var b=transform[arm[1]+1].MultiplyPoint3x4(bind[arm[1]+1]);
                ref readonly var belt=ref transform[hips];
                ref readonly var torso=ref transform[chest];
                float leftLift=falling?0:HipLoad(leg[0]), rightLift=falling?0:HipLoad(leg[1]);
                var beltUp=belt.MultiplyVector(Vector3.up);
                // Project onto the last third of the upper arm, giving a
                // continuous contact patch when an elbow closes on the ribs.
                var reachA=(transform[arm[0]].MultiplyPoint3x4(bind[arm[0]])-a)*.32f;
                var reachB=(transform[arm[1]].MultiplyPoint3x4(bind[arm[1]])-b)*.32f;
                float invA=1/Mathf.Max(.000001f,reachA.sqrMagnitude),invB=1/Mathf.Max(.000001f,reachB.sqrMagnitude);
                var beltLift=beltUp*.014f;
                // Counter-rotation tightens one flank while releasing the
                // other. Measure the signed twist in the moving pelvic frame.
                float twist=falling?0:Mathf.Clamp(Vector3.Dot(belt.MultiplyVector(Vector3.right),
                    torso.MultiplyVector(Vector3.forward))*2.1f,-1,1);
                float brace=falling?0:Mathf.Clamp01(.45f*effort+.23f*breath+lag.y*18f+.24f);
                for(int k=0;k<knitPoints.Length;k++){
                    ref readonly var cut=ref knitPoints[k];
                    int i=cut.index;
                    // Only the middle panel bridges the two moving frames.
                    Vector3 axis,slope;
                    if(cut.chest>2.5f){
                        ref readonly var digit=ref transform[cut.frame];
                        portrait[i]+=digit.MultiplyVector(cut.upright*cut.rest);
                        shading[i]=(shading[i]-digit.MultiplyVector(cut.slope)).normalized;
                        continue;
                    }
                    if(cut.chest>1.5f){
                        // Rigid in skull space. Body motion cannot pump
                        // or loosen the knot when the chest inhales.
                        portrait[i]+=transform[head].MultiplyVector(cut.upright*cut.rest);
                        shading[i]=(shading[i]-transform[head].MultiplyVector(cut.slope)).normalized;
                        continue;
                    }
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
                    // The raised thigh gathers the band locally, opening a
                    // crease above the hem. The other side stays supported.
                    float compression=Mathf.LerpUnclamped(leftLift,rightLift,cut.seat);
                    float gather=Mathf.Clamp01(compression-.33f*cut.seat*(1-cut.seat)*Mathf.Abs(leftLift-rightLift));
                    gather=FlexResponse(gather);
                    relief+=gather*cut.pleat*(1+.31f*gather)-.0026f*cut.gather*gather;
                    relief+=.0018f*cut.belly*breath*(1-gather);
                    float tension=Mathf.Min(1,brace+.60f*gather);
                    relief+=.0015f*cut.roll*tension;
                    float loaded=twist*(2*cut.seat-1);
                    relief+=cut.binding*(.00075f*cut.diagonal*tension-.0011f*loaded);
                    // Unlike an elastic stripe, the exposed turn stays proud
                    // while the recess yields under a raised thigh or a brace.
                    float squeeze=.61f*gather+.25f*brace+.14f*Mathf.Abs(loaded);
                    relief-=.00165f*squeeze*cut.lapUnder;
                    relief+=cut.belly*(.0026f*brace-.0022f*gather-.0014f*loaded);
                    // Compress the shirt underneath a tucked elbow instead
                    // of letting the torso bulge through the upper arm.
                    if(cut.underarm>0&&!falling){
                        var da=portrait[i]-a;var db=portrait[i]-b;
                        da-=reachA*Mathf.Clamp01(Vector3.Dot(da,reachA)*invA);
                        db-=reachB*Mathf.Clamp01(Vector3.Dot(db,reachB)*invB);
                        float d2=Mathf.Min(da.sqrMagnitude,db.sqrMagnitude);
                        if(d2<.041f)relief-=.048f*cut.underarm*Ramp(.201f,.086f,Mathf.Sqrt(d2));
                    }
                    portrait[i]+=axis*relief+lag*cut.belly+beltLift*(gather*cut.gather)
                        +beltUp*(cut.binding*(.0032f*loaded+.0024f*gather)+.00085f*cut.lapUnder*loaded);
                    shading[i]=(shading[i]-slope*(1+.12f*breath+.11f*pull)-beltUp*(cut.ridge*tension-.11f*squeeze*cut.lapEdge)).normalized;
                }
            }
        }
    }
}
