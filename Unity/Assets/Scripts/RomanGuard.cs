using System.Collections.Generic;
using UnityEngine;

namespace Gladiators {
    // Face of the Roman helmet. Millimetres from the centre of the
    // registered eye line. The windows are open geometry with rolled
    // margins, countersunk openings and a dark wall inside each bore.
    internal sealed class RomanGrille {
        internal readonly List<Vector3> points=new List<Vector3>();
        internal readonly List<Vector2> uv=new List<Vector2>();
        internal readonly List<int>[] faces={new List<int>(),new List<int>(),new List<int>()};

        internal static Vector3 Surface(float x,float h,float relief=0){
            float a=Mathf.Abs(x);
            float jaw=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-39,-113,h));
            float brow=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-9,20,h));
            float z=46-.33f*a-.0076f*a*a-jaw*(21-.153f*a)-brow*(11-.112f*a);
            // Tie into the cheek flaps and turn back under the brim.
            float y=h+jaw*.389f*a-brow*.061f*a;
            return new Vector3(x,y,-z-relief)*.001f;
        }

        int Point(float x,float h,float relief=0){
            uv.Add(new Vector2(.006f*x,.006f*h));
            points.Add(Surface(x,h,relief));
            return points.Count-1;
        }
        void Quad(int m,int a,int b,int c,int d){
            var f=faces[m];f.Add(a);f.Add(b);f.Add(c);f.Add(a);f.Add(c);f.Add(d);
        }
        void Vent(float x,float y,bool opening){
            // Circular perforation inside a twelve-millimetre square.
            // The outer loop shares all its edge positions with its neighbours.
            int start=points.Count;
            for(int i=0;i<16;i++){
                float t=i*Mathf.PI/8,u=Mathf.Cos(t),v=Mathf.Sin(t);
                float half=6/Mathf.Max(Mathf.Abs(u),Mathf.Abs(v));
                Point(x+u*half,y+v*half);
                Point(x+u*5.39f,y+v*5.39f,.37f);
                Point(x+u*4.74f,y+v*4.74f,1.16f);
                Point(x+u*4.18f,y+v*4.18f,.25f);
                Point(x+u*4.18f,y+v*4.18f,-3.1f);
            }
            int cap=opening?-1:Point(x,y,2.7f);
            for(int i=0;i<16;i++){
                int a=start+i*5,b=start+((i+1)%16)*5;
                Quad(0,a,a+1,b+1,b);
                Quad(1,a+1,a+2,b+2,b+1);
                if(opening){
                    Quad(0,a+2,a+3,b+3,b+2);
                    Quad(2,a+3,a+4,b+4,b+3);
                }else{
                    faces[1].Add(a+2);faces[1].Add(cap);faces[1].Add(b+2);
                }
            }
        }
        internal RomanGrille(){
            // Two grilles, each with thirteen holes and three peened studs.
            for(int s=-1;s<=1;s+=2)
                for(int j=0;j<4;j++)for(int k=0;k<4;k++)
                    Vent(s*(14+k*12),7-j*12,!(k==3&&(j==0||j==3)||j==3&&k==0));

            float[] xs={-72,-69,-66,-63,-59,-56,-44,-32,-20,-8,-6,-4,0,4,6,8,20,32,44,56,59,63,66,69,72};
            float[] ys={-113,-110,-107,-104,-101,-95,-89,-81,-73,-65,-57,-49,-41,-38,-35,-23,-11,1,13,16,19,23};
            for(int i=0;i<xs.Length;i++)for(int j=0;j<ys.Length;j++){
                float x=xs[i],h=ys[j],a=Mathf.Abs(x);
                float height=a==0?6:a==4?2:a==6?2.3f:a==59||a==69?2:0;
                height+=h==-110||h==-38||h==16?2:h==23?-6:h==-113?-4:0;
                int n=Point(x,h,height);
                if(i==0||j==0)continue;
                float mid=Mathf.Abs(.5f*(xs[i-1]+x)),row=(ys[j-1]+h)*.5f;
                if(mid>8&&mid<56&&row>-35&&row<13)continue;
                bool lip=mid<6||mid>66||row< -107||row>13||row< -35&&row> -41;
                Quad(lip?1:0,n-ys.Length-1,n-ys.Length,n,n-1);
            }
        }
    }

    public sealed partial class Equipment {
        internal Transform RomanGuard(Transform frame){
            var casting=new RomanGrille();
            var plate=new Mesh{name="Perforated bronze visor"};
            built.Add(plate);
            plate.SetVertices(casting.points);
            plate.SetUVs(0,casting.uv);
            plate.subMeshCount=3;
            for(int i=0;i<3;i++)plate.SetTriangles(casting.faces[i],i);
            plate.RecalculateNormals();plate.RecalculateTangents();
            var hinge=Node("Roman helmet visor",frame,true);
            hinge.gameObject.AddComponent<MeshFilter>().sharedMesh=plate;
            hinge.gameObject.AddComponent<MeshRenderer>().sharedMaterials=
                new[]{Finish(Bronze),Finish(Brass),Finish(Iron)};
            return hinge;
        }
    }

    internal sealed partial class FighterView {
        sealed partial class FieldBody {
            Transform visor;
            Vector3 visorAnchor;

            void AttachVisor(FighterView view){
                Vector3 l=material.GetVector("_FieldL"),r=material.GetVector("_FieldR");
                visorAnchor=bind[head]+Vector3.Scale(l+r,new Vector3(.0005f,.0005f,-.0005f));
                visor=view.gear.RomanGuard(surface.transform);
                visor.localPosition=visorAnchor;
            }
            void SeatVisor(){
                ref var frame=ref transform[head];
                visor.SetLocalPositionAndRotation(frame.MultiplyPoint3x4(visorAnchor),frame.rotation);
            }
        }
    }
}
