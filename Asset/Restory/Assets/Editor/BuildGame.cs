using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Restory.EditorTools
{
    public static class BuildGame
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Restory/Setup Project")]
        public static void SetupProject()
        {
            CreateMainScene();
            ApplyPlayerSettings();
            ApplyTextureImports();
            ApplyModelImports();
            EnsureAlwaysIncludedShader();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("SETUP_OK");
        }

        private static string ProjectRoot
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..")); }
        }

        private static void CreateMainScene()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));

            Scene scene;
            if (File.Exists(Path.Combine(ProjectRoot, ScenePath)))
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }

            var existing = Object.FindFirstObjectByType<Bootstrap>();
            if (existing == null)
            {
                var go = new GameObject("Bootstrap");
                go.AddComponent<Bootstrap>();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        private static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "Restory";
            PlayerSettings.productName = "Restory";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.usePlayerLog = true;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.restory.game");
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);

            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets != null && assets.Length > 0)
            {
                var so = new SerializedObject(assets[0]);
                var input = so.FindProperty("activeInputHandler");
                if (input != null)
                {
                    input.intValue = 0; // legacy Input Manager
                    so.ApplyModifiedProperties();
                }
            }
        }

        private static void ApplyTextureImports()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources/UI")) return;

            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/UI" });
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
        }

        private static void EnsureAlwaysIncludedShader()
        {
            EnsureShaderIncluded("Assets/Resources/Shaders/DoubleSidedUnlit.shader");
            EnsureShaderIncluded("Assets/Resources/Shaders/Haze.shader");
        }

        private static void EnsureShaderIncluded(string path)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            if (shader == null) return;

            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (settings == null || settings.Length == 0) return;

            var so = new SerializedObject(settings[0]);
            var arr = so.FindProperty("m_AlwaysIncludedShaders");
            if (arr == null) return;

            for (int i = 0; i < arr.arraySize; i++)
                if (arr.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;

            arr.InsertArrayElementAtIndex(arr.arraySize);
            arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = shader;
            so.ApplyModifiedProperties();
        }

        private static void ApplyModelImports()
        {
            ApplyModelImportsIn("Assets/Resources/Models");
            ApplyModelImportsIn("Assets/Resources/ModelsV2");
        }

        private static void ApplyModelImportsIn(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return;

            var guids = AssetDatabase.FindAssets("t:Model", new[] { folder });
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;

                importer.globalScale = 1f;
                importer.importCameras = false;
                importer.importLights = false;
                importer.importAnimation = false;
                importer.importBlendShapes = false;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.SaveAndReimport();
            }
        }

        [MenuItem("Restory/Build Windows")]
        public static void BuildWindows()
        {
            SetupProject();

            string buildDir = Path.Combine(ProjectRoot, "Build");
            string exePath = Path.Combine(buildDir, "Restory.exe");
            Directory.CreateDirectory(buildDir);

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError("BUILD_FAIL " + summary.result + " errors=" + summary.totalErrors);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            Debug.Log("BUILD_OK size=" + summary.totalSize + " time=" + summary.totalTime);
        }
    }
}
