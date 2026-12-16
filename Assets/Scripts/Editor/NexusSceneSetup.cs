using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Nexus.EditorTools
{
    /// <summary>
    /// Menu: Nexus > Create Level 1 Scene / Create Level 2 Scene
    /// Builds a ready-to-play scene so you only have to press Play, links the levels
    /// (Level 1 -> Level 2) and puts both scenes in the Build Settings.
    /// </summary>
    public static class NexusSceneSetup
    {
        const string Level1Layout = "Assets/Levels/Level1_NeonDistrict.txt";
        const string Level1Scene = "Assets/Scenes/Level1_NeonDistrict.unity";
        const string Level2Layout = "Assets/Levels/Level2_SkylineZone.txt";
        const string Level2Scene = "Assets/Scenes/Level2_SkylineZone.unity";
        const string Level3Layout = "Assets/Levels/Level3_AmusementPark.txt";   // 9 Dec: Level 3 is the Amusement Park (scene name kept)
        const string Level3Scene = "Assets/Scenes/Level3_UndergroundTransit.unity";
        const string Level4Layout = "Assets/Levels/Level4_DataCore.txt";       // 9 Dec: the final level
        const string Level4Scene = "Assets/Scenes/Level4_DataCore.unity";
        const string VolumePath = "Assets/Settings/NexusVolumeProfile.asset";

        [MenuItem("Nexus/Create Level 1 Scene")]
        public static void CreateLevel1() =>
            CreateLevel(Level1Layout, Level1Scene, "Neon District", 1, LevelTheme.NeonDistrict, Level2Scene);

        [MenuItem("Nexus/Create Level 2 Scene")]
        public static void CreateLevel2()
        {
            CreateLevel(Level2Layout, Level2Scene, "Skyline Zone", 2, LevelTheme.SkylineZone, "");
            LinkLevel1ToLevel2();
        }

        [MenuItem("Nexus/Create Level 3 Scene")]
        public static void CreateLevel3()
        {
            CreateLevel(Level3Layout, Level3Scene, "Amusement Park", 3, LevelTheme.AmusementPark, "");
            var lb = Object.FindFirstObjectByType<LevelBuilder>();
            if (lb != null)
            {
                lb.realisticLook = true;
                EditorUtility.SetDirty(lb);
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            }
            LinkLevel2ToLevel3();
        }

        /// <summary>Watch the game play itself (Play mode): the Autopilot takes over PC Man until the end of the level.</summary>
        [MenuItem("Nexus/Start Autopilot (watch gameplay)")]
        public static void StartAutopilot()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Nexus: press Play first, then start the Autopilot."); return; }
            if (Object.FindFirstObjectByType<Autopilot>() == null) new GameObject("Autopilot").AddComponent<Autopilot>();
        }

        [MenuItem("Nexus/Create Level 4 Scene (Data Core, final)")]
        public static void CreateLevel4()
        {
            CreateLevel(Level4Layout, Level4Scene, "Data Core", 4, LevelTheme.DataCore, "");
            var lb = Object.FindFirstObjectByType<LevelBuilder>();
            if (lb != null)
            {
                lb.realisticLook = true;
                // v2 (11 Dec): the reactor hall + 4 sector maps
                lb.layout = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Levels/Level4_Hub.txt");
                lb.dataCoreRooms = new[]
                {
                    AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Levels/Level4_Room1.txt"),
                    AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Levels/Level4_Room2.txt"),
                    AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Levels/Level4_Room3.txt"),
                    AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Levels/Level4_Room4.txt"),
                };
                EditorUtility.SetDirty(lb);
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            }
            LinkLevel3ToLevel4();
        }

        /// <summary>Sets Level 3's next scene to Level 4 (without rebuilding Level 3) and updates the Build Settings.</summary>
        [MenuItem("Nexus/Link Level 3 -> Level 4")]
        public static void LinkLevel3ToLevel4()
        {
            var current = EditorSceneManager.GetActiveScene().path;
            var scene = EditorSceneManager.OpenScene(Level3Scene, OpenSceneMode.Single);
            var lb = Object.FindFirstObjectByType<LevelBuilder>();
            if (lb != null)
            {
                lb.nextScenePath = Level4Scene;
                EditorUtility.SetDirty(lb);
                EditorSceneManager.SaveScene(scene);
            }
            UpdateBuildSettings();
            if (!string.IsNullOrEmpty(current) && current != Level3Scene) EditorSceneManager.OpenScene(current, OpenSceneMode.Single);
            Debug.Log("Nexus: Level 3 now continues to Level 4 (Data Core). Build Settings updated.");
        }

        /// <summary>Sets Level 2's next scene to Level 3 (without rebuilding Level 2) and updates the Build Settings.</summary>
        [MenuItem("Nexus/Link Level 2 -> Level 3")]
        public static void LinkLevel2ToLevel3()
        {
            var current = EditorSceneManager.GetActiveScene().path;
            var scene = EditorSceneManager.OpenScene(Level2Scene, OpenSceneMode.Single);
            var lb = Object.FindFirstObjectByType<LevelBuilder>();
            if (lb != null)
            {
                lb.nextScenePath = Level3Scene;
                EditorUtility.SetDirty(lb);
                EditorSceneManager.SaveScene(scene);
            }
            UpdateBuildSettings();
            if (!string.IsNullOrEmpty(current) && current != Level2Scene) EditorSceneManager.OpenScene(current, OpenSceneMode.Single);
            Debug.Log("Nexus: Level 2 now continues to Level 3. Build Settings updated.");
        }

        static void UpdateBuildSettings()
        {
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(Level1Scene, true),
                new EditorBuildSettingsScene(Level2Scene, true)
            };
            if (System.IO.File.Exists(Level3Scene)) list.Add(new EditorBuildSettingsScene(Level3Scene, true));
            if (System.IO.File.Exists(Level4Scene)) list.Add(new EditorBuildSettingsScene(Level4Scene, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        /// <summary>Sets Level 1's next scene to Level 2 (without rebuilding Level 1) and updates the Build Settings.</summary>
        [MenuItem("Nexus/Link Level 1 -> Level 2")]
        public static void LinkLevel1ToLevel2()
        {
            var current = EditorSceneManager.GetActiveScene().path;
            var scene = EditorSceneManager.OpenScene(Level1Scene, OpenSceneMode.Single);
            var lb = Object.FindFirstObjectByType<LevelBuilder>();
            if (lb != null)
            {
                lb.nextScenePath = Level2Scene;
                lb.levelName = "Neon District";
                lb.levelNumber = 1;
                lb.theme = LevelTheme.NeonDistrict;
                EditorUtility.SetDirty(lb);
                EditorSceneManager.SaveScene(scene);
            }
            UpdateBuildSettings();
            if (!string.IsNullOrEmpty(current) && current != Level1Scene) EditorSceneManager.OpenScene(current, OpenSceneMode.Single);
            Debug.Log("Nexus: Level 1 now continues to Level 2 (ENTER after the Generator). Build Settings updated.");
        }

        static void CreateLevel(string layoutPath, string scenePath, string levelName, int number, LevelTheme theme, string next)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var layout = AssetDatabase.LoadAssetAtPath<TextAsset>(layoutPath);
            if (layout == null)
            {
                EditorUtility.DisplayDialog("Nexus", "Layout not found: " + layoutPath, "OK");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Visuals.Hex("#080D1B");
            cam.fieldOfView = 50f;
            camGo.AddComponent<AudioListener>();
            if (!camGo.TryGetComponent(out UniversalAdditionalCameraData camData)) camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camGo.AddComponent<CameraFollow>();

            // Dim moonlight so the neon stands out
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.5f;
            light.color = Visuals.Hex("#8FA8FF");
            lightGo.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Visuals.Hex("#1A2340");

            // Bloom for the neon glow
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                var bloom = profile.Add<Bloom>(true);
                bloom.intensity.Override(1.3f);
                bloom.threshold.Override(0.9f);
                bloom.scatter.Override(0.7f);
                var tone = profile.Add<Tonemapping>(true);
                tone.mode.Override(TonemappingMode.ACES);
                AssetDatabase.CreateAsset(profile, VolumePath);
            }
            var volume = new GameObject("Global Volume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            // Game systems
            var gameManager = new GameObject("GameManager").AddComponent<GameManager>();
            // Lives per map (team decision 16 Dec): Level 1-2 = 3, Amusement Park = 2, Data Core = 1
            gameManager.startLives = number == 4 ? 1 : number == 3 ? 2 : 3;
            new GameObject("HUD").AddComponent<GameHUD>();
            var level = new GameObject("Level").AddComponent<LevelBuilder>();
            level.layout = layout;
            level.levelName = levelName;
            level.levelNumber = number;
            level.theme = theme;
            level.nextScenePath = next;

            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = level.gameObject;
            Debug.Log($"Nexus: Level {number} scene created at {scenePath}. Press Play!");
        }
    }
}
