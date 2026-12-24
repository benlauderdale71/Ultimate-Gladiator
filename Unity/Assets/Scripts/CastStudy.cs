using UnityEngine;

namespace Gladiators {
    // Each face has its own tile. The camera and both gameplay modes share
    // this binding. A missing page retains the original painted material.
    internal static class CastStudy {
        static readonly int[][] pages={
            new[]{51},
            new[]{49,50,52,53,54,55,56,57,58,59,60,6,31,32,33,35},
            new[]{9,22,24,39,42,44,45,46,47,48,64,65,69,73,77,95},
            new[]{2,3,7,8,10,11,12,15,16,18,19,21,25,26,29,30},
            new[]{34,36,37,38,101,102,103,104,105,106,107,108,109,110,111,112},
            new[]{61,62,63,66,67,68,70,72,74,75,76,78,79,81,82,83},
            new[]{84,85,86,87,88,89,90,91,92,93,94,96,97,98,99,100},
            new[]{5,13,14,20,23,40,43,71,80,113,114},
        };
        static readonly Texture2D[] maps=new Texture2D[pages.Length];
        static readonly int photo=Shader.PropertyToID("_StudioPhoto");
        static readonly int tile=Shader.PropertyToID("_CastTile");

        internal static void Apply(Material surface,int number){
            surface.SetVector(tile,Vector4.zero);
            for(int i=0;i<pages.Length;i++){
                int k=System.Array.IndexOf(pages[i],number);
                if(k<0)continue;
                if(!maps[i]){
                    var file=Resources.Load<TextAsset>("Faces/Study"+i);
                    if(!file)return;
                    var texture=new Texture2D(2,2,TextureFormat.RGBA32,true,false);
                    if(!ImageConversion.LoadImage(texture,file.bytes,true)){
                        Object.Destroy(texture);
                        return;
                    }
                    texture.name="Cast study "+i;
                    texture.wrapMode=TextureWrapMode.Clamp;
                    maps[i]=texture;
                }
                float side=i==0?1024:256;
                surface.SetTexture(photo,maps[i]);
                surface.SetVector(tile,new Vector4((k%4)*side,1024-(k/4)*side,side,i==0?1:0));
                return;
            }
        }
    }
}
