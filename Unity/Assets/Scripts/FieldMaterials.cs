using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        sealed partial class FieldBody {
            // Interpolate the actual skinning influences across UV seams. A
            // single fixed height puts the neck of a tall fighter into the
            // helmet and cuts the chin off a fighter with a lower head pivot.
            void FitMaterials(){
                var weightsByBone=new Vector4[bind.Length];
                weightsByBone[head]=new Vector4(1,0,0,0);
                weightsByBone[neck]=new Vector4(.55f,0,0,0);
                for(int s=0;s<2;s++){
                    for(int j=arm[s]+2;j<fingerEnd[s];j++)weightsByBone[j].y=1;
                    weightsByBone[arm[s]+1].y=.16f;
                    weightsByBone[leg[s]+2].z=weightsByBone[leg[s]+3].z=1;
                    weightsByBone[leg[s]+1].z=.09f;
                    weightsByBone[arm[s]].w=weightsByBone[arm[s]+1].w=1;
                    weightsByBone[leg[s]+1].w=1;
                }
                var region=new Vector4[source.Length];
                for(int i=0;i<region.Length;i++){
                    for(int k=4*i;k<4*i+4;k++){
                        if(weights[k]!=0)region[i]+=weightsByBone[joints[k]]*(weights[k]/255f);
                    }
                }
                mesh.SetUVs(3,region);
                var p=bind[head];
                float breadth=Mathf.Clamp(Mathf.Abs(bind[arm[0]].x-bind[arm[1]].x)*.26f,.083f,.126f);
                material.SetVector("_Skull",new Vector4(p.x,p.y,-p.z,breadth));
                // Separate bare feet from tanned boots. Expose arms and
                // shins only where both the cut and the dye permit it.
                bool barefoot=(identity>=49&&identity<=60)||identity==35||identity==37;
                bool bareArms=barefoot||identity==2||identity==6||identity==8||identity==9||
                    identity==12||identity==27||identity==28||identity==30||identity==34||
                    identity==36||identity==38||identity==101;
                material.SetVector("_Cut",new Vector4(barefoot?1:0,bareArms?1:0,identity>=61&&identity<=100?1:0,0));
            }
        }
    }
}
