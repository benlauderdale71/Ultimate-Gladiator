using UnityEngine;
using UnityEngine.Rendering;

namespace Gladiators
{
    public sealed partial class JadePlayer
    {
        // The screen-space occlusion pass misses the narrow strip directly
        // under the sole when a bright grazing reflection dominates the shot.
        // Attach a soft occlusion patch to the final load-bearing boot area.
        readonly Transform[] heels=new Transform[4];
        readonly Material[] leather=new Material[4];
        Texture2D contactMap;
        void TrackSoles()
        {
            var template=Resources.Load<Material>("LitVariants/Grounding");
            if(!template){Debug.LogWarning("Jade: contact material missing.");return;}
            const int size=96;
            contactMap=new Texture2D(size,size,TextureFormat.RGBA32,true,true){
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=8};
            for(int y=0;y<size;y++)
                for(int x=0;x<size;x++){
                    float u=(x+.5f)*2/size-1,v=(y+.5f)*2/size-1;
                    float d=Mathf.Pow(Mathf.Abs(u),2.6f)+v*v;
                    float alpha=.81f*Mathf.Exp(-d*7.2f)+.24f*Mathf.Exp(-d*2.9f);
                    contactMap.SetPixel(x,y,new Color(0,0,0,alpha*Mathf.Clamp01((1-d)*4)));
                }
            contactMap.Apply(true,true);
            for(int i=0;i<4;i++){
                var patch=GameObject.CreatePrimitive(PrimitiveType.Quad);
                patch.name="Sole contact "+i;
                Destroy(patch.GetComponent<Collider>());
                heels[i]=patch.transform;
                var renderer=patch.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                leather[i]=new Material(template);
                leather[i].SetTexture("_UnlitColorMap",contactMap);
                renderer.sharedMaterial=leather[i];
            }
        }

        void Ground()
        {
            if(!contactMap)return;
            for(int i=0;i<4;i++){
                var actor=actors.Principal(i/2);
                var sole=actor.Sole(i%2);
                var t=heels[i];
                float lift=Mathf.SmoothStep(0,1,Mathf.Clamp01((sole.y-.016f)/.16f));
                t.gameObject.SetActive(lift<1);
                if(lift>=1)continue;
                float angle=actor.SoleAngle(i%2);
                if(float.IsNaN(angle))angle=0;
                var forward=actor.root.rotation*Quaternion.Euler(0,angle,0)*Vector3.right;
                var rotation=Quaternion.Euler(90,Vector3.SignedAngle(Vector3.right,forward,Vector3.up),0);
                t.SetPositionAndRotation(new Vector3(sole.x,.003f,sole.z),rotation);
                t.localScale=new Vector3(.69f,.37f,1)*(actor.fighter.stature*(1+.48f*lift));
                leather[i].SetColor("_UnlitColor",new Color(0,0,0,.8f*(1-lift)));
            }
        }
        void ReleaseContacts()
        {
            foreach(var m in leather)if(m)Destroy(m);
            if(contactMap)Destroy(contactMap);
        }
    }
}
