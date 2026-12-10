using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ParkourTag.Editor
{
    /// <summary>
    /// Creates and assigns a URP pipeline asset when the project has none, so a project opened
    /// from a bare folder renders with URP without going through a Hub template.
    /// </summary>
    internal static class UrpSetup
    {
        const string RenderingFolder = ParkourProjectSetup.SettingsFolder + "/Rendering";
        const string PipelinePath = RenderingFolder + "/URP_Pipeline.asset";
        const string RendererPath = RenderingFolder + "/URP_Renderer.asset";
        const string RendererFactoryName = "CreateRendererAsset";
        const string RendererSuffix = "Renderer";

        public static void EnsurePipeline()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                if (!AssetDatabase.IsValidFolder(RenderingFolder))
                    AssetDatabase.CreateFolder(ParkourProjectSetup.SettingsFolder, "Rendering");

                pipeline = UniversalRenderPipelineAsset.Create(CreateRendererData());
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            if (GraphicsSettings.defaultRenderPipeline != pipeline)
                GraphicsSettings.defaultRenderPipeline = pipeline;

            int current = QualitySettings.GetQualityLevel();
            for (int level = 0; level < QualitySettings.names.Length; level++)
            {
                QualitySettings.SetQualityLevel(level, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        /// <summary>
        /// Uses URP's own (internal) renderer factory so the renderer gets its default
        /// post-process data, falling back to a bare renderer if the API moves.
        /// </summary>
        static ScriptableRendererData CreateRendererData()
        {
            MethodInfo factory = typeof(UniversalRenderPipelineAsset).GetMethod(
                RendererFactoryName, BindingFlags.NonPublic | BindingFlags.Static);
            if (factory != null)
            {
                object data = factory.Invoke(null, new object[] { RendererPath, RendererType.UniversalRenderer, false, RendererSuffix });
                if (data is ScriptableRendererData rendererData)
                    return rendererData;
            }

            Debug.LogWarning("[ParkourTag] URP renderer factory not found; creating a renderer without post-process data.");
            var fallback = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(fallback, RendererPath);
            return fallback;
        }
    }
}
