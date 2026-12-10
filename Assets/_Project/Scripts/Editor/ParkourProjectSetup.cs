using System.IO;
using System.Linq;
using ParkourTag.CameraSystem;
using ParkourTag.Core;
using ParkourTag.Debugging;
using ParkourTag.Input;
using ParkourTag.Movement;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace ParkourTag.Editor
{
    /// <summary>
    /// One-click, idempotent project setup: layers, settings assets, player prefab and the
    /// offline movement test scene. Also callable in batch mode via -executeMethod.
    /// </summary>
    public static class ParkourProjectSetup
    {
        public const string Root = "Assets/_Project";
        public const string SettingsFolder = Root + "/Settings";
        public const string PrefabFolder = Root + "/Prefabs";
        public const string SceneFolder = Root + "/Scenes";
        public const string UIFolder = Root + "/UI";
        public const string MaterialFolder = Root + "/Materials";

        public const string InputActionsPath = Root + "/Input/ParkourControls.inputactions";
        public const string MovementSettingsPath = SettingsFolder + "/MovementSettings.asset";
        public const string SimulationSettingsPath = SettingsFolder + "/SimulationSettings.asset";
        public const string InputTuningPath = SettingsFolder + "/InputTuning.asset";
        public const string CameraSettingsPath = SettingsFolder + "/CameraSettings.asset";
        public const string ThemePath = UIFolder + "/DefaultRuntimeTheme.tss";
        public const string PanelSettingsPath = UIFolder + "/DebugPanelSettings.asset";
        public const string PlayerPrefabPath = PrefabFolder + "/ParkourPlayer.prefab";
        public const string TestScenePath = SceneFolder + "/MovementTest.unity";

        public const string PlayerLayerName = "Player";
        const string TagManagerPath = "ProjectSettings/TagManager.asset";
        const string ProjectSettingsPath = "ProjectSettings/ProjectSettings.asset";
        const int FirstUserLayer = 8;
        const int LayerCount = 32;
        const int InputSystemOnly = 1;
        const float NearClipPlane = 0.05f;
        const string DefaultThemeContents = "@import url(\"unity-theme://default\");\n";

        [MenuItem("Parkour Tag/Setup/Run Full Setup", priority = 0)]
        public static void RunFullSetup()
        {
            EnsureFolders();
            int playerLayer = EnsurePlayerLayer();
            EnsureNewInputSystemActive();
            UrpSetup.EnsurePipeline();

            var movement = LoadOrCreate<MovementSettings>(MovementSettingsPath);
            var simulation = LoadOrCreate<SimulationSettings>(SimulationSettingsPath);
            var tuning = LoadOrCreate<InputTuning>(InputTuningPath);
            var cameraSettings = LoadOrCreate<CameraSettings>(CameraSettingsPath);
            var panelSettings = EnsurePanelSettings();
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (actions == null)
            {
                Debug.LogError($"[ParkourTag] Input actions not found at {InputActionsPath}.");
                return;
            }

            GameObject prefab = BuildPlayerPrefab(movement, simulation, tuning, cameraSettings, actions, playerLayer);
            BuildTestScene(prefab, cameraSettings, panelSettings);

            AssetDatabase.SaveAssets();
            Debug.Log("[ParkourTag] Setup complete. Open " + TestScenePath + " and press Play.");
        }

        [MenuItem("Parkour Tag/Setup/Open Movement Test Scene", priority = 1)]
        public static void OpenTestScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(TestScenePath);
        }

        static void EnsureFolders()
        {
            foreach (string folder in new[] { SettingsFolder, PrefabFolder, SceneFolder, UIFolder, MaterialFolder })
            {
                if (AssetDatabase.IsValidFolder(folder))
                    continue;
                string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
            }
        }

        static int EnsurePlayerLayer()
        {
            int existing = LayerMask.NameToLayer(PlayerLayerName);
            if (existing >= 0)
                return existing;

            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath(TagManagerPath)[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = FirstUserLayer; i < LayerCount; i++)
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(layer.stringValue))
                    continue;
                layer.stringValue = PlayerLayerName;
                tagManager.ApplyModifiedPropertiesWithoutUndo();
                return i;
            }

            Debug.LogError("[ParkourTag] No free layer slot for the Player layer.");
            return 0;
        }

        static void EnsureNewInputSystemActive()
        {
            Object playerSettings = AssetDatabase.LoadAllAssetsAtPath(ProjectSettingsPath).FirstOrDefault();
            if (playerSettings == null)
                return;
            var serialized = new SerializedObject(playerSettings);
            SerializedProperty handler = serialized.FindProperty("activeInputHandler");
            if (handler == null || handler.intValue == InputSystemOnly)
                return;
            handler.intValue = InputSystemOnly;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Debug.LogWarning("[ParkourTag] Active Input Handling set to Input System Package. Restart the editor to apply.");
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static PanelSettings EnsurePanelSettings()
        {
            if (!File.Exists(ThemePath))
            {
                File.WriteAllText(ThemePath, DefaultThemeContents);
                AssetDatabase.ImportAsset(ThemePath);
            }

            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                panel.scaleMode = PanelScaleMode.ConstantPixelSize;
                AssetDatabase.CreateAsset(panel, PanelSettingsPath);
            }
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            EditorUtility.SetDirty(panel);
            return panel;
        }

        static GameObject BuildPlayerPrefab(MovementSettings movement, SimulationSettings simulation,
            InputTuning tuning, CameraSettings cameraSettings, InputActionAsset actions, int playerLayer)
        {
            var root = new GameObject("ParkourPlayer") { layer = playerLayer };
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.radius = movement.Capsule.Radius;
            capsule.height = movement.Capsule.StandHeight;
            capsule.center = Vector3.up * (movement.Capsule.StandHeight * 0.5f);

            var reader = root.AddComponent<ParkourInputReader>();
            SetFields(reader, ("actions", actions), ("tuning", tuning));

            var character = root.AddComponent<ParkourCharacter>();
            SetFields(character, ("settings", movement), ("simulation", simulation), ("inputSource", reader));

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.layer = playerLayer;
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            float bodyHalfHeight = movement.Capsule.StandHeight * 0.5f;
            body.transform.localPosition = Vector3.up * bodyHalfHeight;
            body.transform.localScale = new Vector3(movement.Capsule.Radius * 2f, bodyHalfHeight, movement.Capsule.Radius * 2f);

            var cameraTarget = new GameObject("CameraTarget");
            cameraTarget.transform.SetParent(root.transform, false);
            var rig = cameraTarget.AddComponent<FirstPersonCameraRig>();
            SetFields(rig, ("character", character), ("lookSource", reader), ("settings", cameraSettings));

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void BuildTestScene(GameObject playerPrefab, CameraSettings cameraSettings, PanelSettings panelSettings)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var light = new GameObject("Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            Transform spawn = MovementTestCourseBuilder.Build();

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            var character = player.GetComponent<ParkourCharacter>();
            var reader = player.GetComponent<ParkourInputReader>();
            Transform cameraTarget = player.GetComponentInChildren<FirstPersonCameraRig>().transform;

            var mainCamera = new GameObject("Main Camera") { tag = "MainCamera" };
            var unityCamera = mainCamera.AddComponent<Camera>();
            unityCamera.nearClipPlane = NearClipPlane;
            mainCamera.AddComponent<AudioListener>();
            mainCamera.AddComponent<CinemachineBrain>();

            var virtualCamera = new GameObject("CM FirstPerson").AddComponent<CinemachineCamera>();
            virtualCamera.Follow = cameraTarget;
            virtualCamera.Lens.FieldOfView = cameraSettings.BaseFieldOfView;
            virtualCamera.Lens.NearClipPlane = NearClipPlane;
            virtualCamera.gameObject.AddComponent<CinemachineHardLockToTarget>();
            virtualCamera.gameObject.AddComponent<CinemachineRotateWithFollowTarget>();

            var debug = new GameObject("Debug");
            var document = debug.AddComponent<UIDocument>();
            document.panelSettings = panelSettings;
            var overlay = debug.AddComponent<MovementDebugOverlay>();
            SetFields(overlay, ("character", character), ("inputReader", reader));
            var respawn = debug.AddComponent<TestCourseRespawn>();
            SetFields(respawn, ("character", character), ("inputReader", reader), ("overlay", overlay), ("spawnPoint", spawn));

            EditorSceneManager.SaveScene(scene, TestScenePath);
            AddSceneToBuild(TestScenePath);
        }

        static void AddSceneToBuild(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == path))
                return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        /// <summary>Assigns private [SerializeField] references by name.</summary>
        static void SetFields(Object target, params (string name, Object value)[] fields)
        {
            var serialized = new SerializedObject(target);
            foreach ((string name, Object value) in fields)
            {
                SerializedProperty property = serialized.FindProperty(name);
                if (property == null)
                {
                    Debug.LogError($"[ParkourTag] {target.GetType().Name} has no serialized field '{name}'.");
                    continue;
                }
                property.objectReferenceValue = value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
