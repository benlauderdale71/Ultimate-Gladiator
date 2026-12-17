#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using System.Collections;

namespace Gladiators
{
    // Optional smoke run in the actual packaged player, including GPU resource upload.
    public sealed partial class BattleArena
    {
        int faults;
        void Start(){
#if !UNITY_EDITOR
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-gladiatorsVerify")<0)return;
            Application.runInBackground=true;
            Application.logMessageReceived+=Fault;
            fx.muted=true;
            StartCoroutine(Verify());
#endif
        }
        void Fault(string message,string trace,LogType type){
            if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)faults++;
        }
        void Check(bool ok,string reason){if(!ok)Debug.LogError("Gladiators verification failed: "+reason);}
        IEnumerator Verify(){
            high=true;
            foreach(var name in new[]{"Forge","Pigment","Guardian","WetFloor","ArenaPlate","Sparks"}){
                var shader=Resources.Load<Shader>(name);
                Check(shader&&shader.isSupported,name);
            }
            for(int i=0;i<20;i++){
                armory=true;Select(i,false);
                if(i<4){arena=i;LoadArena();}
                float deadline=Time.realtimeSinceStartup+35;
                while(!left.FullMaps&&Time.realtimeSinceStartup<deadline)yield return null;
                Check(left.FullMaps,"Full maps for "+i);
                for(int mode=0;mode<4;mode++){
                    capture=mode%2==0;classic[i]=mode>=2;
                    for(int clip=0;clip<10;clip++)left.Animate(clip,.5f,1,0);
                    Check(left.FaceCenter.sqrMagnitude<10,"Face coordinates "+i);
                    yield return null;
                }
                armory=false;illustrated=true;
                for(int k=0;k<16;k++){left.illustrated=true;left.cel=k;left.Animate(0,0,1,0);}
                yield return null;
                illustrated=false;capture=true;classic[i]=false;
                StartMatch(true);
                intro=0;
                for(int t=0;t<106;t++){
                    input.f=t==0;TickDuel();
                    if(t%6==0)Present(Tick);
                }
                Check(!string.IsNullOrEmpty(Readout),"Special contact "+i);
                Debug.Log("Gladiators verified fighter "+i+" "+left.fighter.title);
                yield return null;
                Choose();
                if(i%4==3)yield return Resources.UnloadUnusedAssets();
            }
            StartMatch(false);
            for(int i=0;i<2;i++){
                intro=0;duel.right.hp=0;TickDuel();
                for(int j=0;j<105;j++)TickDuel();
            }
            Check(Ended&&wins==2&&round==2,"First to two");
            yield return null;
            Debug.Log("GLADIATORS_VERIFY_COMPLETE errors="+faults);
            Application.logMessageReceived-=Fault;
            Application.Quit(faults==0?0:1);
        }
    }
}
#endif
