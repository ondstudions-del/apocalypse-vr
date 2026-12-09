#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Apocalypse.EditorTools
{
    /// <summary>
    /// Creates and assigns a minimal URP asset so WebGL/mobile builds don't render magenta.
    /// Menu: APOCALYPSE / Ensure URP Pipeline
    /// </summary>
    public static class UrpBootstrap
    {
        private const string Folder = "Assets/Settings";
        private const string PipelinePath = Folder + "/APOCALYPSE_URP.asset";
        private const string RendererPath = Folder + "/APOCALYPSE_Renderer.asset";

        [MenuItem("APOCALYPSE/Ensure URP Pipeline")]
        public static void Ensure()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets", "Settings");

            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            EditorUtility.SetDirty(pipeline);
            AssetDatabase.SaveAssets();
            Debug.Log("[APOCALYPSE] URP pipeline assigned.");
        }

        // Entry point for direct -executeMethod calls only.
        public static void EnsureAndExit()
        {
            Ensure();
            if (Application.isBatchMode)
                EditorApplication.Exit(0);
        }
    }
}
#endif
