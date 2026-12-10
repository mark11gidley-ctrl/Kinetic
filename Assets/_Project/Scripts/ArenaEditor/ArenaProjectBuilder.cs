using System.IO;
using ParkourTag.Core;
using ParkourTag.Movement;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace ParkourTag.Arena.Editor
{
    public static class ArenaProjectBuilder
    {
        public const string ScenePath="Assets/_Project/Scenes/TagArena.unity";
        [MenuItem("Parkour Tag/Arena/Create or Open Tag Game")]
        public static void Setup()
        {
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(!File.Exists(ParkourTag.Editor.ParkourProjectSetup.MovementSettingsPath))ParkourTag.Editor.ParkourProjectSetup.RunFullSetup();
            EnsureRuntimeShader();
            if(File.Exists(ScenePath)){EditorSceneManager.OpenScene(ScenePath);ConfigureBuild();AssetDatabase.SaveAssets();return;}
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            string settingsPath="Assets/_Project/Settings/ArenaSettings.asset";
            var settings=AssetDatabase.LoadAssetAtPath<ArenaSettings>(settingsPath);
            if(!settings){settings=ScriptableObject.CreateInstance<ArenaSettings>();AssetDatabase.CreateAsset(settings,settingsPath);}
            var game=new GameObject("PARKOUR TAG • GAME").AddComponent<ArenaGame>();game.Settings=settings;
            game.Movement=AssetDatabase.LoadAssetAtPath<MovementSettings>(ParkourTag.Editor.ParkourProjectSetup.MovementSettingsPath);
            game.Simulation=AssetDatabase.LoadAssetAtPath<SimulationSettings>(ParkourTag.Editor.ParkourProjectSetup.SimulationSettingsPath);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),ScenePath);
            ConfigureBuild();
            AssetDatabase.SaveAssets();Debug.Log("[Arena] Game scene ready: "+ScenePath);
        }
        static void ConfigureBuild()
        {
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            PlayerSettings.productName="Parkour Tag Arena";PlayerSettings.companyName="M Studio";PlayerSettings.bundleVersion="1.1.0";PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;
        }
        static void EnsureRuntimeShader()
        {
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(!shader)throw new System.InvalidOperationException("URP Lit shader is missing. Resolve the URP package before building.");
            var graphics=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var shaders=graphics.FindProperty("m_AlwaysIncludedShaders");
            for(int i=0;i<shaders.arraySize;i++)if(shaders.GetArrayElementAtIndex(i).objectReferenceValue==shader)return;
            shaders.InsertArrayElementAtIndex(shaders.arraySize);shaders.GetArrayElementAtIndex(shaders.arraySize-1).objectReferenceValue=shader;graphics.ApplyModifiedPropertiesWithoutUndo();
        }
        [MenuItem("Parkour Tag/Arena/Build Linux Dedicated Server")]
        public static void BuildLinuxServer()
        {
            Setup();Directory.CreateDirectory("Builds/LinuxServer");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName="Builds/LinuxServer/ParkourTagServer",target=BuildTarget.StandaloneLinux64,subtarget=(int)StandaloneBuildSubtarget.Server,options=BuildOptions.None});
            if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Linux server build failed: "+report.summary.result);
            Debug.Log("[Arena] Linux dedicated server build succeeded");
        }
        [MenuItem("Parkour Tag/Arena/Build Windows Game")]
        public static void BuildWindows()
        {
            Setup();PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);Directory.CreateDirectory("Builds/Windows");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName="Builds/Windows/ParkourTagArena.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
            if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Windows build failed: "+report.summary.result);
            Debug.Log("[Arena] Windows build succeeded");
        }
    }
}

