using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Run in a graphics-enabled editor with -batchmode -executeMethod CombatBatch.Verify.
// Omit -quit so the Play mode coroutine can finish before the editor exits.
public static class CombatBatch
{
    public static void Verify()=>Run("Verify arena and fighters");
    public static void Record()=>Run("Record motion study");
    public static void RecordRoster()=>Run("Record all 20 techniques");
    static void Run(string item){
        if(!Application.isBatchMode)throw new System.InvalidOperationException("Batch mode only");
        EditorSceneManager.OpenScene("Assets/Scenes/Gladiators.unity");
        if(!EditorApplication.ExecuteMenuItem("Gladiators/"+item))EditorApplication.Exit(2);
    }
}
