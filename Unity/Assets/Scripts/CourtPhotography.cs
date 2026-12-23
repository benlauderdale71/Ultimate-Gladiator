using UnityEngine;
namespace Gladiators
{
    internal sealed partial class FighterView {
#if UNITY_EDITOR
        internal Vector3 PortraitAnchor(){
            // Suppress only the equipment. Helmets, beards and armor stay on.
            gear.SetVisible(false);
            return fieldBody!=null ? root.TransformPoint(fieldBody.Skull()) :
                ShowPortrait ? PortraitCenter : root.TransformPoint(FaceCenter);
        }
        sealed partial class FieldBody {
            internal Vector3 Skull()=>transform[head].MultiplyPoint3x4(bind[head]);
        }
#endif
    }
    public sealed partial class BattleArena {
        // Per-portrait eye lines, millimetres above the arena in the settled
        // guard. A fixed offset preserves breathing; never follow the live head.
        static readonly short[] guardEyes={
            1567,1502,1502,1456,1688,1511,1521,1502,1558,1549,1502,1511,
            1671,1734,1623,1688,1456,1456,1400,1567,1567,1576,1708,1586,
            1554,1556,1452,1409,1465,1409,1521,1502,1530,1597,1335,1579,
            1511,1475,1586,1539,1484,1623,1521,1530,1465,1493,1493,1419,
            1474,1576,1465,1502,1465,1437,1474,1484,1502,1465,1484,1558,
            1502,1493,1511,1549,1484,1539,1521,1484,1511,1502,1502,1567,
            1558,1530,1549,1576,1567,1567,1549,1586,1576,1558,1530,1539,
            1567,1576,1558,1595,1586,1567,1549,1567,1567,1567,1576,1567,
            1530,1567,1586,1567,1706,1382,1521,1502,1484,1474,1521,1437,
            1474,1474,1400,1433,1487,1502
        };
        static float EyeLine(FighterView v)=>guardEyes[v.fighter.number-1]*.001f;
        static float PortraitYaw(FighterView v)=>v.fighter.number==13?38:v.fighter.number==17?54:
            v.FieldModel?47:45;
#if UNITY_EDITOR
        const string PhotographKey="Gladiators.Photograph";
        [UnityEditor.MenuItem("Gladiators/Refresh individual portraits %&F6")]
        static void Retake(){
            if(UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)return;
            UnityEditor.SessionState.SetBool(PhotographKey+".retake",true);
            Gather();
        }
        [UnityEditor.MenuItem("Gladiators/Photograph the roster %&F7")]
        static void Gather(){
            if(UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)return;
            UnityEditor.SessionState.SetBool(PhotographKey,true);
            UnityEditor.EditorApplication.EnterPlaymode();
        }
        System.Collections.IEnumerator Photograph(){
            string path=System.IO.Path.Combine(Application.dataPath,"..","Logs","Portraits");
            System.IO.Directory.CreateDirectory(path);
            const int w=440,h=310;
            RenderTexture buffer=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
            var save=RenderTexture.active;
            var frame=new Texture2D(w,h,TextureFormat.RGB24,false);
            grade=1;ApplyQuality();fx.muted=true;
            eye.enabled=false;armory=true;zoom=0;pose=0;hideGear=false;
            try{
                bool retake=UnityEditor.SessionState.GetBool(PhotographKey+".retake",false);
                UnityEditor.SessionState.EraseBool(PhotographKey+".retake");
                int made=0;
                for(int i=0;i<guardEyes.Length;i++){
                    if(retake&&System.Array.IndexOf(new int[]{13,23,25,26,27,34,36,38,51,56,102,112,113},i+1)<0)continue;
                    made++;
                    left.root.gameObject.SetActive(false);
                    Select(book.slots[i],false);
                    left.root.gameObject.SetActive(true);
                    yield return null;
                    fighterClock=.12f;LightRig();
                    for(int j=0;j<5;j++)Present(Tick);
                    left.root.localRotation=Quaternion.Euler(0,PortraitYaw(left)+9,0);
                    var pos=left.PortraitAnchor();
                    right.root.gameObject.SetActive(false);
                    plate.gameObject.SetActive(false);
                    eye.backgroundColor=new Color(.018f,.028f,.044f);
                    eye.orthographicSize=i==50?.233f:.2025f;
                    eye.transform.position=new Vector3(pos.x+.014f,EyeLine(left)+.011f,-7);
                    eye.targetTexture=buffer;eye.aspect=(float)w/h;
                    floorPass.enabled=false;
                    eye.Render();RenderTexture.active=buffer;
                    frame.ReadPixels(new Rect(0,0,w,h),0,0,false);frame.Apply(false);
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(path,(i+1)+".png"),frame.EncodeToPNG());
                    RenderTexture.active=save;eye.targetTexture=null;
                    yield return null;
                }
                Debug.Log("Photographed "+made+" fighter portraits");
            }finally{
                eye.targetTexture=null;RenderTexture.active=save;
                RenderTexture.ReleaseTemporary(buffer);Destroy(frame);
                UnityEditor.EditorApplication.ExitPlaymode();
            }
        }
#endif
    }
}
