using System.Collections.Generic;
using UnityEngine;
namespace Gladiators {
    public sealed partial class Equipment {
        internal Transform ReleaseProp(){
            var prop=SecondaryActive?spare:main;
            if(!prop)return null;
            var fallen=Object.Instantiate(prop.gameObject,prop.position,prop.rotation);
            fallen.transform.localScale=prop.lossyScale;
            fallen.name="Lost "+prop.name;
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
                if(hit.ranged){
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
                for(int j=0;j<N;j++){
                    float x=j*2f/(N-1)-1;
                    var aim=p[anchor]+x*span*tangent;
                    int k=j*3;float a=100,b=100,c=100;
                    indices[k]=indices[k+1]=indices[k+2]=anchor;
                    for(int i=0;i<p.Length;i++){
                        float d=(p[i]-aim).sqrMagnitude;
                        if(d>=c||Vector3.Dot(n[i],normal)<.37f)continue;
                        if(d<a){c=b;b=a;a=d;indices[k+2]=indices[k+1];indices[k+1]=indices[k];indices[k]=i;}
                        else if(d<b){c=b;b=d;indices[k+2]=indices[k+1];indices[k+1]=i;}
                        else{c=d;indices[k+2]=i;}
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
            readonly Vector3 start,land;
            readonly Quaternion from,to;
            readonly float duration;
            float elapsed;
            public LooseArm(Transform obj,int sign){
                prop=obj;from=obj.rotation;start=obj.position;
                duration=Mathf.Sqrt(Mathf.Max(.08f,start.y)/4.905f)+.13f;
                to=Quaternion.Euler(0,sign*34,90);
                obj.rotation=to;
                float floor=obj.position.y;
                foreach(var r in obj.GetComponentsInChildren<Renderer>())floor=Mathf.Min(floor,r.bounds.min.y);
                obj.rotation=from;
                land=new Vector3(start.x-sign*.53f,start.y-floor+.009f,start.z-.57f);
            }
            public void Step(float dt){
                elapsed+=dt;float t=Mathf.Clamp01(elapsed/duration);
                prop.position=Vector3.Lerp(start,land,t)+Vector3.up*(4.905f*duration*duration*t*(1-t));
                prop.rotation=Quaternion.Slerp(from,to,t)*Quaternion.Euler(360*t,0,0);
            }
        }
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
        void FilmDamage(FighterView target,Vector3 point,Duel.ContactReport hit){
            if(hit.disarmed){
                var prop=target.Gear.ReleaseProp();
                if(prop)lostArms.Add(new LooseArm(prop,hit.target.direction));
            }
            if(!hit.wound||gore==0||hit.technique==null||scars.Count>=20)return;
            if(!stainMat)stainMat=BloodFinish(new Color(.58f,.023f,.016f),.52f);
            if(!cutMat)cutMat=BloodFinish(new Color(.155f,.006f,.012f),.69f);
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
