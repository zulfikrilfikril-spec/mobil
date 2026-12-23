using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace USR.EditorTools
{
    /// <summary>Menu sekali klik: URP, material dasar, TMP, Input System, scene, dan Build Settings.</summary>
    public static class ProjectSetup
    {
        private const string TmpPackage = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";

        [MenuItem("Ultimate Street Racing/1. Setup Project")]
        public static void Setup()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureFolder("Assets/Settings");
            EnsureFolder("Assets/Resources/Materials");
            EnsureFolder("Assets/Scenes");

            SetupPipeline();
            SetupMaterials();
            SetupScenes();
            SetupPlayer();
            if (!Directory.Exists("Assets/TextMesh Pro")) AssetDatabase.ImportPackage(TmpPackage, false);
            bool restart = EnableInputSystem();
            AssetDatabase.SaveAssets();

            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            EditorUtility.DisplayDialog("Ultimate Street Racing",
                "Setup selesai." + (restart ? "\n\nInput System baru saja diaktifkan: TUTUP lalu BUKA LAGI Unity." : "\n\nTekan Play."), "OK");
        }

        [MenuItem("Ultimate Street Racing/2. Reset Data Simpanan")]
        public static void ResetSave()
        {
            if (EditorUtility.DisplayDialog("Reset", "Hapus semua progres pemain?", "Hapus", "Batal")) USR.SaveSystem.ResetAll();
        }

        [MenuItem("Ultimate Street Racing/3. Uji: Tambah Uang dan XP")]
        public static void Cheat()
        {
            USR.ProgressionSystem.AddReward(500000, 100000);
            USR.SaveSystem.Save();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void SetupPipeline()
        {
            const string assetPath = "Assets/Settings/USR_URP.asset";
            UniversalRenderPipelineAsset urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (urp == null)
            {
                UniversalRendererData renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                // Forward+ agar banyak lampu jalan bisa menerangi mesh jalan yang besar.
                renderer.renderingMode = RenderingMode.ForwardPlus;
                AssetDatabase.CreateAsset(renderer, "Assets/Settings/USR_Renderer.asset");
                urp = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(urp, assetPath);
            }
            urp.supportsHDR = true;
            urp.shadowDistance = 60f;
            EditorUtility.SetDirty(urp);

            GraphicsSettings.defaultRenderPipeline = urp;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(current, true);
        }

        private static void SetupMaterials()
        {
            // Material ini ada di Resources agar shader ikut ter-build di Android/iOS.
            Create("Base_Lit", "Universal Render Pipeline/Lit", m => m.enableInstancing = true);
            Create("Base_Emissive", "Universal Render Pipeline/Lit", m =>
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", Color.white);
                m.enableInstancing = true;
            });
            Create("Base_Particle", "Universal Render Pipeline/Particles/Unlit", m => Transparent(m, BlendMode.OneMinusSrcAlpha));
            Create("Base_ParticleAdd", "Universal Render Pipeline/Particles/Unlit", m => Transparent(m, BlendMode.One));
            Create("Base_Sky", "Skybox/Procedural", m => m.SetFloat("_AtmosphereThickness", 0.7f));
        }

        private static void Transparent(Material m, BlendMode destination)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)destination);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        private static void Create(string name, string shaderName, System.Action<Material> configure)
        {
            string path = "Assets/Resources/Materials/" + name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            Shader shader = Shader.Find(shaderName);
            if (shader == null) { Debug.LogError("Shader tidak ditemukan: " + shaderName); return; }
            Material m = new Material(shader);
            configure(m);
            AssetDatabase.CreateAsset(m, path);
        }

        private static void SetupScenes()
        {
            List<EditorBuildSettingsScene> build = new List<EditorBuildSettingsScene>
            {
                CreateScene(SceneLoader.MainMenu, SceneKind.MainMenu, "city"),
                CreateScene(SceneLoader.Garage, SceneKind.Garage, "city")
            };
            foreach (MapDefinition map in MapCatalog.All) build.Add(CreateScene(map.sceneName, SceneKind.Race, map.id));
            EditorBuildSettings.scenes = build.ToArray();
        }

        private static EditorBuildSettingsScene CreateScene(string name, SceneKind kind, string mapId)
        {
            string path = "Assets/Scenes/" + name + ".unity";
            if (!File.Exists(path))
            {
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                SceneBootstrap boot = new GameObject("Bootstrap").AddComponent<SceneBootstrap>();
                boot.kind = kind;
                boot.mapId = mapId;
                EditorSceneManager.SaveScene(scene, path);
            }
            return new EditorBuildSettingsScene(path, true);
        }

        private static void SetupPlayer()
        {
            PlayerSettings.productName = "Ultimate Street Racing 3D";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.studio.ultimatestreetracing");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.studio.ultimatestreetracing");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        }

        /// <returns>true bila perlu restart Editor.</returns>
        private static bool EnableInputSystem()
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets.Length == 0) return false;
            SerializedObject so = new SerializedObject(assets[0]);
            SerializedProperty p = so.FindProperty("activeInputHandler");
            if (p == null || p.intValue == 1) return false;
            p.intValue = 1;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }
    }
}
