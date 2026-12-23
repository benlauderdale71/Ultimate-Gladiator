using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

namespace Gladiators
{
    public static class JadeBuild
    {
        const string ScenePath = "Assets/Shared/JadeGate.unity";
        const string Materials = "Assets/Resources/LitVariants";

        [InitializeOnLoadMethod]
        static void OnLoad()
        {
            if (!Application.isBatchMode) EditorApplication.delayCall += OpenOnStartup;
        }

        static void OpenOnStartup()
        {
            const string started = "Gladiators.JadeGate.Started";
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += OpenOnStartup;
                return;
            }
            if (!AssetDatabase.LoadAssetAtPath<Material>(Materials + "/Complexion.mat") ||
                !AssetDatabase.LoadAssetAtPath<Material>(Materials + "/Grounding.mat")) PrepareMaterials();
            if (SessionState.GetBool(started, false)) return;
            SessionState.SetBool(started, true);
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)) return;
            // The installed HDRP template lists its sample scene, which isn't part of this project.
            var scenes = EditorBuildSettings.scenes;
            if (scenes.Length == 0 || (scenes.Length == 1 && scenes[0].path == "Assets/OutdoorsScene.unity"
                                     && !File.Exists(scenes[0].path)))
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            var active = SceneManager.GetActiveScene();
            if (SceneManager.sceneCount == 1 && active.IsValid() && active.isLoaded &&
                !active.isDirty && string.IsNullOrEmpty(active.path))
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        static void RequireScene()
        {
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                throw new BuildFailedException("Missing " + ScenePath + ". Run CinemaHDRP/Prepare.ps1 before opening this project.");
        }

        [MenuItem("Gladiators/Open Jade Gate")]
        public static void Open()
        {
            RequireScene();
            if (!EditorApplication.isPlayingOrWillChangePlaymode && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        // The fighters and courtyard are assembled at runtime. References in Resources keep
        // HDRP's build-time shader stripper aware of the exact Lit keyword combinations.
        [MenuItem("Gladiators/Prepare Jade Gate Materials")]
        public static void PrepareMaterials()
        {
            var lit = Shader.Find("HDRP/Lit");
            if (!lit) throw new BuildFailedException("HDRP/Lit is unavailable. Check HDRP package import.");
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(Materials))
                AssetDatabase.CreateFolder("Assets/Resources", "LitVariants");

            var normal = Swatch("Normal", new Color(.5f, .5f, 1f, 1f));
            var mask = Swatch("Mask", new Color(0f, 1f, 0f, .5f));
            const string ground = Materials + "/Grounding.mat";
            var patch=AssetDatabase.LoadAssetAtPath<Material>(ground);
            if(!patch){
                patch=new Material(Shader.Find("HDRP/Unlit")){name="Grounding"};
                AssetDatabase.CreateAsset(patch,ground);
            }
            patch.SetFloat("_SurfaceType",1);
            patch.SetFloat("_BlendMode",0);
            patch.SetFloat("_ZWrite",0);
            patch.SetFloat("_TransparentZWrite",0);
            patch.SetFloat("_EnableFogOnTransparent",0);
            patch.renderQueue=3000;
            if(!HDMaterial.ValidateMaterial(patch))throw new BuildFailedException("Cannot prepare ground contacts.");
            EditorUtility.SetDirty(patch);
            Variant("Courtyard");
            Variant("WetStone", mapped: true);
            Variant("TwoSided", twoSided: true);
            Variant("TwoSidedAA", twoSided: true, aa: true);
            Variant("Principal", twoSided: true, aa: true, mapped: true);
            Variant("Complexion", twoSided: true, aa: true, mapped: true, skin: true);
            Variant("Groom", twoSided: true, aa: true, anisotropic: true);
            AssetDatabase.SaveAssets();

            void Variant(string name, bool twoSided = false, bool aa = false,
                         bool mapped = false, bool anisotropic = false, bool skin = false)
            {
                string path = Materials + "/" + name + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                bool create = !material;
                if (create) {
                    material = new Material(lit) { name = name };
                    // HDRP attaches diffusion profile references to a persistent material.
                    AssetDatabase.CreateAsset(material, path);
                }
                material.SetFloat("_MaterialID", skin ? 0 : anisotropic ? 2 : 1);
                if (skin)
                {
                    var profile = AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>(
                        "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/SkinDiffusionProfile.asset");
                    if (!profile) throw new BuildFailedException("Missing the HDRP Skin diffusion profile.");
                    HDMaterial.SetDiffusionProfile(material,profile);
                    material.SetFloat("_TransmissionEnable",0);
                    material.SetTexture("_SubsurfaceMaskMap", normal);
                }
                material.SetFloat("_DoubleSidedEnable", twoSided ? 1 : 0);
                material.SetFloat("_DoubleSidedNormalMode", 1);
                material.SetFloat("_EnableGeometricSpecularAA", aa ? 1 : 0);
                material.SetFloat("_NormalMapSpace", 0);
                material.SetTexture("_NormalMap", mapped ? normal : null);
                material.SetTexture("_MaskMap", mapped ? mask : null);
                if (!HDMaterial.ValidateMaterial(material))
                    throw new BuildFailedException("Unable to validate HDRP material " + name);
                EditorUtility.SetDirty(material);
            }
        }

        static Texture2D Swatch(string name, Color value)
        {
            string path = Materials + "/" + name + ".asset";
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (map) return map;
            map = new Texture2D(1, 1, TextureFormat.RGBA32, false, true) { name = name };
            map.SetPixel(0, 0, value);
            map.Apply();
            AssetDatabase.CreateAsset(map, path);
            return map;
        }

        [MenuItem("Gladiators/Build Jade Gate Windows x64")]
        public static void BuildWindows()
        {
            RequireScene();
            PrepareMaterials();
            var target = NamedBuildTarget.Standalone;
            string players = Path.Combine(EditorApplication.applicationContentsPath,
                "PlaybackEngines", "WindowsStandaloneSupport", "Variations");
            if (PlayerSettings.GetScriptingBackend(target) == ScriptingImplementation.Mono2x &&
                !File.Exists(Path.Combine(players, "win64_player_nondevelopment_mono", "WindowsPlayer.exe")) &&
                File.Exists(Path.Combine(players, "win64_player_nondevelopment_il2cpp", "WindowsPlayer.exe")))
            {
                PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.IL2CPP);
                AssetDatabase.SaveAssets();
            }
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/JadeGate"));
            Directory.CreateDirectory(folder);
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                target = BuildTarget.StandaloneWindows64,
                locationPathName = Path.Combine(folder, "JadeGate.exe"),
                options = BuildOptions.CompressWithLz4
            });
            if (result.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Jade Gate build " + result.summary.result + ". See the Unity console.");
            Debug.Log("Built " + result.summary.outputPath);
        }
    }
}
