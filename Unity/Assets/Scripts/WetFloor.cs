using UnityEngine;
namespace Gladiators
{
    [RequireComponent(typeof(Camera))]
    public sealed class WetFloor:MonoBehaviour
    {
        Material floor;
        public void Follow(Camera eye,Transform a,Transform b){
            if(!floor)floor=new Material(Resources.Load<Shader>("WetFloor"));
            floor.SetVector("_View",new Vector4(eye.transform.position.x,eye.transform.position.y,
                2*eye.aspect*eye.orthographicSize,2*eye.orthographicSize));
            floor.SetFloat("_Line",eye.WorldToViewportPoint(Vector3.zero).y);
            floor.SetVector("_Ground",new Vector4(eye.WorldToViewportPoint(a.position).x,eye.WorldToViewportPoint(b.position).x,
                Mathf.Clamp01(1-a.position.y),Mathf.Clamp01(1-b.position.y)));
        }
        void OnRenderImage(RenderTexture source,RenderTexture destination){
            if(floor)Graphics.Blit(source,destination,floor);
            else Graphics.Blit(source,destination);
        }
        void OnDestroy(){if(floor)Destroy(floor);}
    }
}
