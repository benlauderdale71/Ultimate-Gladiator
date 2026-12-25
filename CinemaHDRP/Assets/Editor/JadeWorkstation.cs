using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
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
            if(File.Exists(StageSignal)){StageShared();return;}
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

        const string StageSignal="Logs/JadeStage.once";
        static string FileHash(string path){
            using(var hash=SHA256.Create())
            using(var stream=File.OpenRead(path))
                return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","");
        }
        static string StageBlock(){
            if(!File.Exists("Temp/UnityLockfile"))return "Project lock unavailable";
            if(EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
                return "Play mode or build active";
            if(PrefabStageUtility.GetCurrentPrefabStage()!=null)return "Prefab stage open";
            var current=SceneManager.GetActiveScene();
            if(!current.isLoaded || current.path!="Assets/Shared/JadeGate.unity")
                return "Jade Gate is not the active scene";
            for(int i=0;i<SceneManager.sceneCount;i++)
                if(SceneManager.GetSceneAt(i).isDirty)return "Unsaved scene changes";
            return null;
        }
        // Accept only a local, time-limited request from Prepare.ps1. Never
        // change a scene, material, importer, project setting or asset GUID.
        static void StageShared(){
            string token=File.ReadAllText(StageSignal).Trim();
            if(!Regex.IsMatch(token,"^[a-f0-9]{32}$")){
                Debug.LogWarning("Jade staging request has no valid identifier.");
                return;
            }
            string folder="Logs/JadeStage-"+token+"/";
            if(!Directory.Exists(folder))return;
            var age=DateTime.UtcNow-File.GetLastWriteTimeUtc(StageSignal);
            File.Move(StageSignal,folder+"received");
            void Result(string text){
                File.WriteAllText(folder+"status.tmp",text);
                File.Move(folder+"status.tmp",folder+"result.txt");
            }
            try{
                if(age.TotalSeconds>45 || age.TotalSeconds< -2){Result("SKIPPED Request expired");return;}
                string blocked=StageBlock();
                if(blocked!=null){Result("SKIPPED "+blocked);return;}
                var changes=new List<(string target,string source,string file,string was,string next)>();
                var files=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach(string line in File.ReadAllLines(folder+"plan.tsv")){
                    var row=line.Split('\t');
                    if(row.Length!=3 || !Regex.IsMatch(row[0],
                        @"^Assets/Shared/(Scripts/[A-Za-z0-9_-]+\.cs|Resources/[A-Za-z0-9_-]+\.(shader|cginc))$"))
                        throw new InvalidDataException("Expected a shared script or shader");
                    string target=row[0],source=target.Replace("Assets/Shared/","../Unity/Assets/");
                    string file=folder+Path.GetFileName(target);
                    if(!files.Add(file) || FileHash(file)!=row[2] ||
                       FileHash(source)!=row[2] || FileHash(target)!=row[1])
                        throw new InvalidDataException("Changed since comparison "+target);
                    var asset=AssetDatabase.LoadMainAssetAtPath(target);
                    if(asset && EditorUtility.IsDirty(asset)){Result("SKIPPED Dirty asset "+target);return;}
                    if(!AssetDatabase.IsOpenForEdit(target)){Result("SKIPPED Read-only asset "+target);return;}
                    changes.Add((target,source,file,row[1],row[2]));
                }
                blocked=StageBlock();
                if(blocked!=null){Result("SKIPPED "+blocked);return;}
                // Coalesce imports and keep the current domain alive until the
                // replacements and any rollback have been verified on disk.
                EditorApplication.LockReloadAssemblies();
                try{
                    AssetDatabase.StartAssetEditing();
                    int applied=0;
                    try{
                        foreach(var edit in changes){
                            if(FileHash(edit.target)!=edit.was || FileHash(edit.source)!=edit.next)
                                throw new IOException("Concurrent edit "+edit.target);
                            File.Replace(edit.file,edit.target,edit.file+".bak");
                            applied++;
                            if(FileHash(edit.target)!=edit.next)
                                throw new IOException("Verification failed "+edit.target);
                        }
                    }catch{
                        for(int i=applied-1;i>=0;i--){
                            var edit=changes[i];
                            if(FileHash(edit.target)==edit.next)
                                File.Replace(edit.file+".bak",edit.target,null);
                        }
                        throw;
                    }finally{AssetDatabase.StopAssetEditing();}
                    Result("APPLIED "+applied+" shared files. Verified SHA-256. Backups in "+folder);
                }finally{EditorApplication.UnlockReloadAssemblies();}
            }catch(Exception error){
                if(!File.Exists(folder+"result.txt"))Result("FAILED "+error.Message);
                Debug.LogException(error);
                return;
            }
            AssetDatabase.Refresh();
        }
    }
}
