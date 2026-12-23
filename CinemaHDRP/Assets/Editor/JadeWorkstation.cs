using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gladiators
{
    // One-shot requests from a local workstation. Never close or overwrite a dirty scene.
    [InitializeOnLoad]
    static class JadeSession
    {
        static double check;
        static JadeSession(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            double now=EditorApplication.timeSinceStartup;
            if(now<check || Application.isBatchMode)return;
            check=now+1;
            if(EditorApplication.isCompiling || EditorApplication.isUpdating)return;
            if(EditorApplication.isPlayingOrWillChangePlaymode){
                if(EditorApplication.isPlaying && File.Exists("Logs/Stop.once")){
                    File.Delete("Logs/Stop.once");EditorApplication.isPlaying=false;
                }
                return;
            }
            if(File.Exists("Logs/Refresh.once")){
                File.Delete("Logs/Refresh.once");
                AssetDatabase.Refresh();return;
            }
            var s=SceneManager.GetActiveScene();
            if(!s.isLoaded || s.isDirty || s.path!="Assets/Shared/JadeGate.unity")return;
            if(File.Exists("Logs/Build.once")){
                File.Delete("Logs/Build.once");JadeBuild.BuildWindows();return;
            }
            bool record=File.Exists("Logs/Record.once");
            if(!record && !File.Exists("Logs/Watch.once"))return;
            File.Delete(record?"Logs/Record.once":"Logs/Watch.once");
            SessionState.SetBool("Jade.Record",record);
            EditorApplication.isPlaying=true;
        }
    }
}
