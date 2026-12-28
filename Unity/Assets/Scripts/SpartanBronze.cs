using System.Collections.Generic;
using UnityEngine;
namespace Gladiators {
    internal sealed partial class FighterView {
        const int GreaveRows=32,CapRows=34,Flutes=72;
        const int LegCount=(GreaveRows+1)*(Flutes+1);
        const int CapCount=(CapRows+1)*(Flutes+1);
        Mesh bronzeMesh;
        MeshRenderer bronzeView;
        Vector3[] bronzePoints;
        void BuildBronze(){
            bronzeMesh=new Mesh{name="Formed greaves and linen sleeves"};
            bronzeMesh.MarkDynamic();
            CutBronze();
            var dye=new List<Color>();var st=new List<Vector2>();var panel=new List<Vector4>();
            var indices=new List<int>();
            for(int part=0;part<4;part++){
                bool cap=part>1;
                int rows=cap?CapRows:GreaveRows;
                Color tint=Pattern.Dye(cap?"621217":"88603c");
                for(int j=0;j<=rows;j++)for(int i=0;i<=Flutes;i++){
                    int k=st.Count;
                    float u=i/(float)Flutes,v=j/(float)rows;
                    st.Add(new Vector2(u*(cap?.45f:.42f),v*(cap?.126f:.277f)));
                    dye.Add(tint);panel.Add(new Vector4(u,v,cap?0:3,cap?16:15));
                    if(j==0||i==0)continue;
                    int a=k-Flutes-1;
                    indices.Add(a-1);indices.Add(a);indices.Add(k);
                    indices.Add(a-1);indices.Add(k);indices.Add(k-1);
                }
            }
            bronzePoints=new Vector3[st.Count];bronzeMesh.vertices=bronzePoints;
            bronzeMesh.SetUVs(0,st);bronzeMesh.SetUVs(1,panel);bronzeMesh.SetColors(dye);
            bronzeMesh.SetTriangles(indices,0,false);bronzeMesh.bounds=new Bounds(Vector3.up,Vector3.one*5);
            bronzeView=DesktopAssets.Part(root,bronzeMesh.name,bronzeMesh,finish).GetComponent<MeshRenderer>();
        }
        // Fixed cuts shared by both limbs. Keep every pleat and ridge while
        // rebuilding only the moving limb basis and greave contact each pose.
        Vector4[] greaveCut,capCut;
        void CutBronze(){
            greaveCut=new Vector4[LegCount];capCut=new Vector4[CapCount];
            int k=0;
            for(int j=0;j<=GreaveRows;j++){
                float t=j/(float)GreaveRows;
                float girth=.053f+.018f*t+.009f*Bell((t-.55f)/.24f)-.006f*Bell((t-.12f)/.13f);
                for(int i=0;i<=Flutes;i++){
                    float angle=(i%Flutes)*2*Mathf.PI/Flutes;
                    float x=Mathf.Cos(angle),z=Mathf.Sin(angle);
                    float peak=Mathf.Max(x,0);
                    float lip=.0038f*(Bell((t-.962f)/.024f)+Bell((t-.045f)/.031f));
                    float ridge=.005f*Bell(z/.18f)*peak;
                    var rise=.027f*peak*peak-.011f*(1-peak);
                    greaveCut[k++]=new Vector4(x,z,girth+ridge+lip,rise*t*t);
                }
            }
            k=0;
            for(int j=0;j<=CapRows;j++){
                float t=Mathf.Min(1,j/(CapRows-2f));
                float bend=Mathf.Max(0,j-CapRows+2)*.5f;
                float radius=.083f-.002f*t*t+.002f*Bell((t-.854f)/.106f);
                float crown=Mathf.Sqrt(1-.9998f*Mathf.Pow(1-Mathf.Clamp01(t/.57f),2));
                for(int i=0;i<=Flutes;i++){
                    float a=(i%Flutes)*2*Mathf.PI/Flutes;
                    float ca=Mathf.Cos(a),sa=Mathf.Sin(a);
                    float gather=Mathf.Sin(a*7+1.67f*t)+.51f*Mathf.Sin(11*a+3*t)+.32f*Mathf.Sin(16*a-1.02f*t);
                    float cross=Mathf.Sin(t*17.3f-3.22f*sa+.38f*gather);
                    float drape=.013f*sa+.002f*gather+.006f*ca;
                    float length=Mathf.Lerp(-.068f,.081f,t)+t*drape-.004f*bend;
                    float fold=(gather*.0037f+cross*.0018f)*(.42f+.58f*t);
                    float welt=.0025f*Bell((t-.958f)/.042f);
                    float width=(radius+fold+welt-.006f*(1-sa)*t-.018f*bend)*crown;
                    capCut[k++]=new Vector4(ca,sa,length,width);
                }
            }
        }
        void PoseBronze(int side,Vector3 ankle,Vector3 knee,Vector3 rim){
            var axis=(knee-ankle).normalized;
            var normal=Vector3.ProjectOnPlane(Vector3.right,axis);
            if(normal.sqrMagnitude<.025f)normal=Vector3.ProjectOnPlane(Vector3.up,axis);
            normal.Normalize();
            var tangent=Vector3.Cross(axis,normal);
            int k=side*LegCount;
            for(int j=0;j<=GreaveRows;j++){
                float t=j/(float)GreaveRows;
                var center=Vector3.Lerp(ankle,knee,.225f+.672f*t);
                center+=.10f*Bell((t-.68f)/.28f)*Vector3.ProjectOnPlane(rim-center,axis);
                for(int i=0;i<=Flutes;i++){
                    var cut=greaveCut[j*(Flutes+1)+i];
                    var v=normal*cut.x+tangent*cut.y*.96f;
                    bronzePoints[k++]=center+cut.z*v+axis*cut.w;
                }
            }
            // Gathered crimson sleeve. The hem hangs lower on the outside
            // of the arm and draws in at the armpit, with a turned under edge.
            k=2*LegCount+side*CapCount;
            var start=armRoots[side];var outwards=(elbows[side]-start).normalized;
            var lateral=(start-armRoots[1-side]).normalized;
            var across=OnPlane(lateral,outwards,side==0?Vector3.back:Vector3.forward);
            var along=Vector3.Cross(across,outwards);
            foreach(var cut in capCut){
                var v=cut.x*along+cut.y*across;
                bronzePoints[k++]=start+outwards*cut.z+v*cut.w;
            }

        }
    }
}
