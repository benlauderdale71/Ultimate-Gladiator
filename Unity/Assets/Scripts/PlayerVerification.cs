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
            foreach(var name in new[]{"Forge","Fibres","Armaments","Pigment","Guardian","WetFloor","ArenaPlate","Sparks"}){
                var shader=Resources.Load<Shader>(name);
                Check(shader&&shader.isSupported,name);
            }
            for(int i=0;i<20;i++){
                armory=true;Select(i,false);
                if(i<4){arena=i;LoadArena();}
                float deadline=Time.realtimeSinceStartup+35;
                while(!left.FullMaps&&Time.realtimeSinceStartup<deadline)yield return null;
                Check(left.FullMaps,"Full maps for "+i);
                Check(left.ValidLoops(),"Motion loop endpoints "+i);
                for(int route=0;route<2;route++){
                    Demo(12+route);
                    int seen=0;
                    for(int j=0;j<300&&Previewing;j++){
                        PreviewPose(out int clip,out float phase);
                        if(phase>=0&&phase<=1&&clip>=4&&clip<=13)seen|=1<<demoStep;
                        AdvanceDemo(Tick);
                    }
                    Check(!Previewing&&seen==(1<<left.fighter.combos[route].keys.Length)-1,"Combo preview "+i+"/"+route);
                }
                for(int mode=0;mode<4;mode++){
                    capture=mode%2==0;classic[i]=mode>=2;
                    left.capture=capture;left.classic=classic[i];left.illustrated=false;
                    for(int clip=0;clip<15;clip++){
                        left.Animate(clip,.5f,1,0);
                        Check(left.ValidPose(),"Rig "+i+" clip "+clip+" mode "+mode);
                    }
                    Check(left.FaceCenter.sqrMagnitude<10,"Face coordinates "+i);
                    yield return null;
                }
                armory=false;illustrated=true;
                for(int k=0;k<16;k++){left.illustrated=true;left.cel=k;left.Animate(0,0,1,0);}
                yield return null;
                illustrated=false;capture=true;classic[i]=false;
                StartMatch(true);
                intro=0;
                Present(Tick);
                var anchor=fx.StageMatrix;
                var background=plate.localToWorldMatrix;
                for(int t=0;t<106;t++){
                    input.f=t==0;TickDuel();
                    if(t%6==0)Present(Tick);
                }
                Check(fx.StageMatrix==anchor&&plate.localToWorldMatrix==background,"Arena drift "+i);
                Check(!string.IsNullOrEmpty(Readout),"Special contact "+i);
                Debug.Log("Gladiators verified fighter "+i+" "+left.fighter.title);
                yield return null;
                Choose();
                if(i%4==3)yield return Resources.UnloadUnusedAssets();
            }
            StartMatch(true);intro=0;
            var ground=fx.StageMatrix;
            for(int j=0;j<60;j++){
                input.jump=j==1;
                TickDuel();Present(Tick);
                Check(fx.StageMatrix==ground,"Venue during jump");
            }
            duel.left.x=-5;duel.right.x=5;TickDuel();Present(Tick);
            Check(ground==fx.StageMatrix,"Arena scale at full separation");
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
