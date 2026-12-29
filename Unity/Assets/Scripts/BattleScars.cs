using System.Collections.Generic;
using UnityEngine;
namespace Gladiators {
    public sealed partial class Equipment {
        internal Transform ReleaseProp(){
            var prop=SecondaryActive?spare:main;
            if(!prop||!prop.gameObject.activeInHierarchy||dropped)return null;
            var fallen=Object.Instantiate(prop.gameObject,prop.position,prop.rotation);
            fallen.transform.localScale=prop.lossyScale;
            fallen.name="Lost "+prop.name;
            dropped=true;
            prop.gameObject.SetActive(false);
            return fallen.transform;
        }
    }
    internal sealed partial class FighterView {
        sealed partial class FieldBody {
            internal Vector3[] ImpactPoints=>portrait;
            internal Vector3[] ImpactNormals=>shading;
        }
        internal void ImpactSurface(out Vector3[] p,out Vector3[] n){
            if(fieldBody!=null){p=fieldBody.ImpactPoints;n=fieldBody.ImpactNormals;return;}
            EnsureDonorSurface();
            p=FullSurface?surfacePoints:points;n=FullSurface?surfaceNormals:normals;
        }
    }
    public sealed partial class BattleArena {
        // Anchor every cross-section to a neighbourhood on the dressed mesh.
        // Keep deformed normals so the same mark follows cloth and skin into a fall.
        sealed class Scar {
            const int N=11;
            readonly FighterView view;
            readonly int[] indices=new int[N*3];
            // Constructed on the main thread. Reuse the candidate list between hits.
            static readonly List<int> neighbourhood=new List<int>(2048);
            readonly Vector3[] offsets=new Vector3[N*3],restNormal=new Vector3[N*3],vertices=new Vector3[N*4];
            readonly Vector3[] centres=new Vector3[N],normals=new Vector3[N];
            readonly float width;
            readonly Mesh mesh;
            readonly GameObject item;
            readonly bool slash;
            public Scar(FighterView target,Vector3 point,Duel.ContactReport hit,int detail,Material stain,Material core){
                view=target;
                target.ImpactSurface(out var p,out var n);
                var t=target.root;
                Vector3 q=t.InverseTransformPoint(point);
                // A projectile contact may arrive as a centre-line point.
                // Choose the receiving side of the garment, not its lining.
                var towardsCamera=t.InverseTransformDirection(Vector3.back);
                var toward=(Vector3.right+towardsCamera*.63f).normalized;
                if(hit.ranged&&!hit.measured){
                    var joints=new Vector3[18];view.FilmJoints(joints,false);
                    var center=hit.zone=="HEAD"?joints[5]:hit.zone=="LEGS"?
                        (Vector3.Distance(point,joints[10])<Vector3.Distance(point,joints[16])?joints[10]:joints[16]):
                        Vector3.Lerp(joints[2],joints[3],.68f);
                    q=t.InverseTransformPoint(center)+toward*(hit.zone=="TORSO"?.215f:.115f);
                }
                int anchor=0;
                float best=float.MaxValue;
                for(int i=0;i<p.Length;i++){
                    float d=(p[i]-q).sqrMagnitude+.005f*(1-Vector3.Dot(n[i],toward));
                    if(d<best){best=d;anchor=i;}
                }
                var normal=n[anchor].normalized;
                if(normal.sqrMagnitude<.1f)normal=toward;
                var across=Vector3.Cross(normal,Vector3.up);
                if(across.sqrMagnitude<.01f)across=Vector3.Cross(normal,Vector3.right);
                var m=hit.technique;
                slash=m.impact==ImpactKind.Cut;
                float strength=(detail==1?.77f:1)*Mathf.Lerp(.77f,1.1f,hit.damage*.014f);
                float span=(slash?.105f:m.impact==ImpactKind.Shot?.038f:.046f)*strength;
                width=(slash?.018f:m.impact==ImpactKind.Shot?.029f:.022f)*strength;
                var tangent=Quaternion.AngleAxis((m.yaw<0?-32:32)+m.pitch,normal)*across.normalized;
                var edge=new List<int>();var centre=new List<int>();
                // Every sample lies within span of the anchor. If the third
                // closest vertex is nearer than radius - span, vertices outside
                // the sphere cannot improve it. Fall back on sparse meshes.
                float radius=2*span+.045f;
                neighbourhood.Clear();
                for(int i=0;i<p.Length;i++){
                    if((p[i]-p[anchor]).sqrMagnitude<=radius*radius&&Vector3.Dot(n[i],normal)>=.37f)
                        neighbourhood.Add(i);
                }
                for(int j=0;j<N;j++){
                    float x=j*2f/(N-1)-1;
                    var aim=p[anchor]+x*span*tangent;
                    int k=j*3;float a=100,b=100,c=100;
                    indices[k]=indices[k+1]=indices[k+2]=anchor;
                    for(int pass=0;pass<2;pass++){
                        if(pass==1){
                            if(c<(radius-span)*(radius-span))break;
                            a=b=c=100;
                            indices[k]=indices[k+1]=indices[k+2]=anchor;
                        }
                        int count=pass==0?neighbourhood.Count:p.Length;
                        for(int u=0;u<count;u++){
                        int i=pass==0?neighbourhood[u]:u;
                        float d=(p[i]-aim).sqrMagnitude;
                        if(d>=c||pass==1&&Vector3.Dot(n[i],normal)<.37f)continue;
                        if(d<a){c=b;b=a;a=d;indices[k+2]=indices[k+1];indices[k+1]=indices[k];indices[k]=i;}
                        else if(d<b){c=b;b=d;indices[k+2]=indices[k+1];indices[k+1]=i;}
                        else{c=d;indices[k+2]=i;}
                        }
                    }
                    for(int i=k;i<k+3;i++){
                        int v=indices[i];
                        restNormal[i]=n[v];
                        offsets[i]=Vector3.ProjectOnPlane(aim-p[v],n[v])+.008f*n[v];
                    }
                    if(j==0)continue;
                    for(int column=0;column<3;column++){
                        int u=(j-1)*4+column;var tri=column==1?centre:edge;
                        tri.Add(u);tri.Add(u+4);tri.Add(u+1);tri.Add(u+1);tri.Add(u+4);tri.Add(u+5);
                    }
                }
                item=new GameObject("Simulation • "+m.impact);
                item.transform.SetParent(t,false);
                mesh=new Mesh{name="Fitted contact "+m.name};mesh.MarkDynamic();
                mesh.vertices=vertices;mesh.subMeshCount=2;
                mesh.SetTriangles(edge,0);mesh.SetTriangles(centre,1);
                item.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=item.AddComponent<MeshRenderer>();renderer.sharedMaterials=new[]{stain,core};
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            public void Fit(bool show){
                item.SetActive(show);if(!show)return;
                view.ImpactSurface(out var p,out var n);
                for(int i=0;i<N;i++){
                    Vector3 pos=Vector3.zero,normal=Vector3.zero;
                    for(int k=i*3;k<i*3+3;k++){
                        int j=indices[k];if(j>=p.Length){item.SetActive(false);return;}
                        pos+=p[j]+Quaternion.FromToRotation(restNormal[k],n[j])*offsets[k];normal+=n[j];
                    }
                    centres[i]=pos/3;normals[i]=normal.normalized;
                }
                for(int i=0;i<N;i++){
                    float u=i*2f/(N-1)-1;
                    var along=centres[Mathf.Min(N-1,i+1)]-centres[Mathf.Max(0,i-1)];
                    var side=Vector3.Cross(normals[i],along).normalized;
                    float size=width*Mathf.Pow(Mathf.Max(.002f,1-u*u),slash?.85f:.47f);
                    Vector3 q=centres[i]+size*.087f*Mathf.Sin(i*3.72f)*side;
                    vertices[4*i]=q-size*side*(1+.24f*Mathf.Cos(i*2.6f));
                    vertices[4*i+1]=q-size*.34f*side+normals[i]*.0012f;
                    vertices[4*i+2]=q+size*.43f*side+normals[i]*.0012f;
                    vertices[4*i+3]=q+size*side*(1+.23f*Mathf.Sin(i*2.7f));
                }
                mesh.SetVertices(vertices);mesh.RecalculateNormals();mesh.RecalculateBounds();
            }
            public void Clear(){Destroy(item);Destroy(mesh);}
        }
        sealed class LooseArm {
            internal Transform prop;
            readonly Vector3 start,velocity,pivot,extent;
            readonly Quaternion from,to;
            readonly float duration,spin,lift;
            float elapsed;
            public LooseArm(Transform obj,Vector3 forward,CombatMove technique){
                // Rotate about the actual dropped mesh, not its former hilt.
                // Local X is the flat of a blade and Y follows a shaft.
                prop=obj;from=obj.rotation;
                var box=obj.GetComponent<MeshFilter>().sharedMesh.bounds;
                var s=obj.lossyScale;
                pivot=Vector3.Scale(box.center,s);
                extent=Vector3.Scale(box.extents,new Vector3(Mathf.Abs(s.x),Mathf.Abs(s.y),Mathf.Abs(s.z)));
                start=obj.position+from*pivot;
                int side=technique.yaw<0?-1:1;
                var outside=Vector3.Cross(forward,Vector3.up);
                // Clear the fighters' feet. A lever sends the weapon further
                // sideways than a two-handed peel.
                float impulse=technique.weapon?1.66f:1.34f;
                velocity=(outside*side+forward*.32f)*impulse;
                lift=technique.weapon?1.19f:.62f;
                float height=Mathf.Max(.01f,start.y-extent.x-.006f);
                duration=(lift+Mathf.Sqrt(lift*lift+19.62f*height))/9.81f;
                var axis=(forward+.39f*side*outside).normalized;
                if(Vector3.Dot(axis,from*Vector3.up)<0)axis=-axis;
                var normal=Vector3.Dot(from*Vector3.right,Vector3.up)<0?Vector3.down:Vector3.up;
                to=Quaternion.LookRotation(Vector3.Cross(normal,axis),axis);
                spin=(technique.weapon?52f:35f)*side;
            }
            public void Step(float dt){
                if(elapsed>=duration+.26f){
                    elapsed=Mathf.Min(duration+.57f,elapsed+dt);return;
                }
                elapsed+=dt;
                float flight=Mathf.Min(elapsed,duration);
                float t=flight/duration;
                float skid=Mathf.Clamp01((elapsed-duration)/.26f);
                float drift=skid*(2-skid);
                var orient=Quaternion.AngleAxis(spin*(4*t*(1-t)-.16f*drift),Vector3.up)*
                    Quaternion.Slerp(from,to,t*(2-t));
                var center=start+velocity*(flight+.069f*drift);
                center.y+=flight*(lift-4.905f*flight)+.026f*Mathf.Sin(Mathf.PI*skid);
                // Support of the turned mesh bounds prevents a tip from
                // passing below the floor even on a dropped long spear.
                var up=Quaternion.Inverse(orient)*Vector3.up;
                float floor=Mathf.Abs(up.x)*extent.x+Mathf.Abs(up.y)*extent.y+Mathf.Abs(up.z)*extent.z;
                center.y=Mathf.Max(center.y,floor+.006f);
                prop.SetPositionAndRotation(center-orient*pivot,orient);
            }
            internal float Cue=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.29f,elapsed))*
                Mathf.SmoothStep(1,0,Mathf.InverseLerp(duration+.12f,duration+.57f,elapsed));
        }
        internal float LooseWeaponCue=>lostArms.Count==0?0:lostArms[lostArms.Count-1].Cue;
        readonly List<Scar> scars=new List<Scar>();
        readonly List<LooseArm> lostArms=new List<LooseArm>();
        Material stainMat,cutMat;
        static Material BloodFinish(Color pigment,float gloss){
#if JADE_HDRP
            var m=new Material(Shader.Find("HDRP/Lit"));
            m.SetColor("_BaseColor",pigment);m.SetFloat("_Smoothness",gloss);
#else
            var m=new Material(Shader.Find("Standard"));
            m.color=pigment;m.SetFloat("_Glossiness",gloss);
#endif
            return m;
        }
        void PrepareInjuryMaterials(){
            if(!stainMat)stainMat=BloodFinish(new Color(.58f,.023f,.016f),.52f);
            if(!cutMat)cutMat=BloodFinish(new Color(.155f,.006f,.012f),.69f);
        }
#if !JADE_HDRP && (UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
        // Prime the dynamic position/normal layout with the same two drawn
        // passes, target and light set as the first contact. Never add an
        // injury to a combatant or advance the effects clock during warmup.
        void PrimeImpactPass(bool changed){
            if(gore==0){if(changed)eye.Render();return;}
            PrepareInjuryMaterials();
            var marker=new GameObject("Contact pass warmup");
            var buffer=new Mesh{name="Contact warmup"};
            try{
                marker.transform.SetPositionAndRotation(eye.transform.position+eye.transform.forward*
                    (eye.nearClipPlane+.25f),eye.transform.rotation);
                buffer.MarkDynamic();
                buffer.vertices=new[]{new Vector3(-.01f,-.01f,0),new Vector3(-.01f,.01f,0),
                                      new Vector3(.01f,-.01f,0),new Vector3(.01f,.01f,0)};
                buffer.subMeshCount=2;
                buffer.SetTriangles(new[]{0,1,2},0);
                buffer.SetTriangles(new[]{1,3,2},1);
                buffer.RecalculateNormals();
                marker.AddComponent<MeshFilter>().sharedMesh=buffer;
                var renderer=marker.AddComponent<MeshRenderer>();
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.sharedMaterials=new[]{stainMat,cutMat};
                eye.Render();
            }finally{
                marker.SetActive(false);
                Destroy(marker);
                Destroy(buffer);
            }
        }
#endif
        void FilmDamage(FighterView target,Vector3 point,Duel.ContactReport hit){
            if(hit.disarmed){
                string name=target.Gear.SecondaryActive?hit.target.fighter.distance.name:hit.target.fighter.prop;
                var prop=target.Gear.ReleaseProp();
                if(prop){
                    var direction=Quaternion.Euler(0,axisAngle+pairFacing,0)*(Vector3.right*hit.source.direction);
                    lostArms.Add(new LooseArm(prop,direction,hit.technique));
                    Debug.Log($"FILM_DISARM tick={duel.FilmFrame} source={hit.source.fighter.title} move={hit.move} target={hit.target.fighter.title} weapon={name}");
                }else Debug.LogWarning($"Disarm at tick {duel.FilmFrame} had no held prop");
            }
            if(!hit.wound||gore==0||hit.technique==null||scars.Count>=20)return;
            PrepareInjuryMaterials();
            scars.Add(new Scar(target,point,hit,gore,stainMat,cutMat));
        }
        void ClearInjuries(){
            foreach(var s in scars)s.Clear();
            foreach(var arm in lostArms)if(arm.prop)Destroy(arm.prop.gameObject);
            scars.Clear();lostArms.Clear();
            if(stainMat)Destroy(stainMat);if(cutMat)Destroy(cutMat);
        }
    }
}
