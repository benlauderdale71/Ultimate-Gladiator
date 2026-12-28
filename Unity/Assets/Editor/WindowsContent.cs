using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public sealed class WindowsContent : BuildPlayerProcessor
{
    [MenuItem("Gladiators/Build Windows x64")]
    public static void WindowsPlayer()=>Build("Windows");

    [MenuItem("Gladiators/Build expanded roster %&F9")]
    public static void RosterPlayer()=>Build("RosterPreview");

    [MenuItem("Gladiators/Build combat preview")]
    public static void CombatPlayer()=>Build("CombatPreview");

    [MenuItem("Gladiators/Build quality preview")]
    public static void QualityPlayer()=>Build("QualityPreview");

    // Keep the previous player usable even while it has an open session.
    [MenuItem("Gladiators/Build Q18 preview")]
    public static void Q18Player()=>Build("QualityPreviewQ18");

    // Local editor job for a fresh build beside the last released preview.
    // Keep the normal play session available after the build finishes.
    [InitializeOnLoadMethod]
    static void ListenForBuild(){EditorApplication.update+=CheckForBuild;}
    static double nextCheck;
    static void CheckForBuild(){
        if(EditorApplication.timeSinceStartup<nextCheck)return;
        nextCheck=EditorApplication.timeSinceStartup+1;
        const string request="Logs/CombatBuild.once",waiting="Gladiators.BuildCombat";
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||BuildPipeline.isBuildingPlayer)return;
        // The editor can discard a delayed play callback while importing scripts.
        // Only start reviews in the saved game scene, never in a scene being edited.
        if(File.Exists("Logs/StopPreview.once")){
            File.Delete("Logs/StopPreview.once");
            if(EditorApplication.isPlaying&&
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().path=="Assets/Scenes/Gladiators.unity")
                EditorApplication.ExitPlaymode();
            return;
        }
        if(File.Exists("Logs/Preview.once")){
            var s=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(!s.isLoaded||s.path!="Assets/Scenes/Gladiators.unity"||(!EditorApplication.isPlaying&&s.isDirty))return;
            File.Delete("Logs/Preview.once");
            if(!EditorApplication.isPlayingOrWillChangePlaymode)EditorApplication.EnterPlaymode();
            return;
        }
        // Keep the last playable build intact during a visual pass. An
        // explicit local request runs once in an idle, saved game scene.
        const string qualityRequest="Logs/QualityBuild.once";
        const string stagedRequest="Logs/Q18Build.once";
        bool final=File.Exists("Logs/Q18Final.once");
        string candidateRequest=final?"Logs/Q18Final.once":"Logs/Q18Candidate.once";
        bool candidate=File.Exists(candidateRequest);
        bool staged=candidate||File.Exists(stagedRequest);
        if((staged||File.Exists(qualityRequest))&&!Application.isBatchMode&&!EditorApplication.isPlayingOrWillChangePlaymode){
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.isLoaded&&scene.path=="Assets/Scenes/Gladiators.unity"&&!scene.isDirty&&
               UnityEngine.SceneManagement.SceneManager.sceneCount==1){
                File.Delete(candidate?candidateRequest:staged?stagedRequest:qualityRequest);
                if(candidate)Build(final?"Q18Final":"Q18Candidate");
                else if(staged)Q18Player();
                else QualityPlayer();
                return;
            }
        }
        if(File.Exists(request)){
            File.Delete(request);
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty&&!EditorApplication.isPlaying){
                Debug.LogWarning("Combat build skipped while there are unsaved scene changes.");
                return;
            }
            SessionState.SetInt(waiting,EditorApplication.isPlaying?2:1);
            if(EditorApplication.isPlaying){EditorApplication.ExitPlaymode();return;}
        }
        int state=SessionState.GetInt(waiting,0);
        if(state==0||EditorApplication.isPlayingOrWillChangePlaymode)return;
        SessionState.EraseInt(waiting);
        try{CombatPlayer();}
        finally{if(state==2)EditorApplication.delayCall+=EditorApplication.EnterPlaymode;}
    }

    static void Build(string output)
    {
        var target=NamedBuildTarget.Standalone;
        var variations=Path.Combine(EditorApplication.applicationContentsPath,"PlaybackEngines","WindowsStandaloneSupport","Variations");
        // Some editor installations include the Windows IL2CPP module without Mono.
        if(PlayerSettings.GetScriptingBackend(target)==ScriptingImplementation.Mono2x &&
           !File.Exists(Path.Combine(variations,"win64_player_nondevelopment_mono","WindowsPlayer.exe")) &&
           File.Exists(Path.Combine(variations,"win64_player_nondevelopment_il2cpp","WindowsPlayer.exe"))){
            PlayerSettings.SetScriptingBackend(target,ScriptingImplementation.IL2CPP);
            AssetDatabase.SaveAssets();
        }
        string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Builds",output));
        Directory.CreateDirectory(folder);
        // A running IL2CPP player holds its resources open. Stop before writing
        // any player data so a failed incremental build cannot mix two versions.
        string binary=Path.Combine(folder,"GameAssembly.dll");
        if(File.Exists(binary)){
            try{using(File.Open(binary,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}}
            catch(IOException e){throw new BuildFailedException("Cannot safely replace "+binary+". "+e.Message);}
        }
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=new[]{"Assets/Scenes/Gladiators.unity"},
            target=BuildTarget.StandaloneWindows64,
            locationPathName=Path.Combine(folder,"Gladiators.exe"),
            options=BuildOptions.CompressWithLz4
        });
        if(result.summary.result!=BuildResult.Succeeded)
            throw new BuildFailedException("Gladiators build "+result.summary.result);
        string stamp=System.Environment.GetEnvironmentVariable("GLADIATORS_BUILD_ID");
        if(string.IsNullOrEmpty(stamp)&&File.Exists("Logs/BuildId.txt"))stamp=File.ReadAllText("Logs/BuildId.txt").Trim();
        if(output=="QualityPreviewQ18"||output=="Q18Candidate"||output=="Q18Final")stamp="QualityPreview / Q18-28Dec";
        if(output=="QualityPreviewQ17b"||output=="Q17Candidate"||output=="Q17Final")stamp="QualityPreview / Q17b-28Dec";
        File.WriteAllText(Path.Combine(folder,"build.txt"),(stamp??output)+"  "+System.DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm")+" UTC");
        Debug.Log("Gladiators Windows x64 built in "+folder);
    }

    public override void PrepareForBuild(BuildPlayerContext context)
    {
        var folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../work/heroes9"));
        if(!Directory.Exists(folder)){
            Debug.LogWarning("Original GLBs unavailable. Building with optimized fighter textures only.");
            return;
        }
        for(int id=0;id<20;id++){
            string file=(id==1?"samurai":id==3?"viking":id.ToString())+".glb";
            string path=Path.Combine(folder,file);
            if(!File.Exists(path))throw new BuildFailedException("Missing "+file);
            context.AddAdditionalPathToStreamingAssets(path,"Fighters/"+file);
        }
    }
}
