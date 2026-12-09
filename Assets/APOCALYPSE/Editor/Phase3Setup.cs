#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Apocalypse.EditorTools
{
    /// <summary>
    /// Runs Fase 3 setup chain: URP (if needed), Cardboard XR, map atmosphere, audio bind.
    /// </summary>
    public static class Phase3Setup
    {
        [MenuItem("APOCALYPSE/Run Phase 3 Setup")]
        public static void Run()
        {
            UrpBootstrap.Ensure();
            XrCardboardSetup.Configure();
            AudioBinder.Bind();
            MapEnricher.EnrichAll();
            KenneyAssetIntegrator.Integrate();
            Debug.Log("[APOCALYPSE] Fase 3 setup completado (XR + mapas + audio + Kenney).");
            if (Application.isBatchMode)
                EditorApplication.Exit(0);
        }
    }
}
#endif
