#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.XR.Management;

namespace Apocalypse.EditorTools
{
    /// <summary>
    /// Configures XR Plug-in Management for Cardboard on Android/iOS.
    /// Does NOT enable OpenXR as a Cardboard substitute.
    /// </summary>
    public static class XrCardboardSetup
    {
        [MenuItem("APOCALYPSE/Configure Cardboard XR")]
        public static void Configure()
        {
            EnsureXrGeneralSettings();
            ConfigureAndroidPlayer();
            ConfigureIosPlayer();
            AssetDatabase.SaveAssets();
            Debug.Log("[APOCALYPSE] Cardboard XR settings applied (Android/iOS). OpenXR not enabled as Cardboard replacement.");
        }

        public static void ConfigureAndExit()
        {
            Configure();
            if (Application.isBatchMode)
                EditorApplication.Exit(0);
        }

        private static void EnsureXrGeneralSettings()
        {
            // XR General Settings live under Assets/XR via XR Management package helpers.
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget buildTargetSettings);
            if (buildTargetSettings == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/XR"))
                    AssetDatabase.CreateFolder("Assets", "XR");

                buildTargetSettings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(buildTargetSettings, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, buildTargetSettings, true);
            }

            ConfigurePlatform(buildTargetSettings, BuildTargetGroup.Android);
            ConfigurePlatform(buildTargetSettings, BuildTargetGroup.iOS);
        }

        private static void ConfigurePlatform(XRGeneralSettingsPerBuildTarget perTarget, BuildTargetGroup group)
        {
            var general = perTarget.SettingsForBuildTarget(group);
            if (general == null)
            {
                general = ScriptableObject.CreateInstance<XRGeneralSettings>();
                AssetDatabase.AddObjectToAsset(general, perTarget);
                perTarget.SetSettingsForBuildTarget(group, general);
            }

            if (general.Manager == null)
            {
                var manager = ScriptableObject.CreateInstance<XRManagerSettings>();
                AssetDatabase.AddObjectToAsset(manager, perTarget);
                general.Manager = manager;
            }

            // Try to assign Cardboard loader type if the package is present.
            var loaderType = System.Type.GetType("Google.XR.Cardboard.XRLoader, Google.XR.Cardboard");
            if (loaderType == null)
            {
                Debug.LogWarning("[APOCALYPSE] Google.XR.Cardboard.XRLoader no encontrado aún. Paquete presente pero loader no cargado en este dominio.");
                return;
            }

            var loaders = general.Manager.activeLoaders;
            bool has = false;
            foreach (var l in loaders)
            {
                if (l != null && l.GetType() == loaderType) { has = true; break; }
            }

            if (!has)
            {
                var loader = ScriptableObject.CreateInstance(loaderType) as XRLoader;
                if (loader != null)
                {
                    AssetDatabase.AddObjectToAsset(loader, perTarget);
                    var so = new SerializedObject(general.Manager);
                    var prop = so.FindProperty("m_Loaders");
                    prop.arraySize += 1;
                    prop.GetArrayElementAtIndex(prop.arraySize - 1).objectReferenceValue = loader;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(general.Manager);
                }
            }

            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(perTarget);
        }

        private static void ConfigureAndroidPlayer()
        {
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.onds.apocalypsevr");
            // Prefer Activity entry for Cardboard (GameActivity can break some XR plugins).
#if UNITY_2023_1_OR_NEWER
            // Kept as documentation; exact enum may vary by Unity version.
#endif
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        }

        private static void ConfigureIosPlayer()
        {
            PlayerSettings.iOS.targetOSVersionString = "12.0";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, "com.onds.apocalypsevr");
            PlayerSettings.iOS.cameraUsageDescription =
                "Cardboard SDK requires camera permission to read the QR code (required to get the encoded device parameters).";
        }
    }
}
#endif
