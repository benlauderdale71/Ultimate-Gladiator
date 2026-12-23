using UnityEngine;
namespace Gladiators {
    [RequireComponent(typeof(Camera))]
    public sealed class FilmLens:MonoBehaviour {
        internal Material grade;
        void OnRenderImage(RenderTexture src,RenderTexture dst){
            if(grade)Graphics.Blit(src,dst,grade);else Graphics.Blit(src,dst);
        }
    }
}
