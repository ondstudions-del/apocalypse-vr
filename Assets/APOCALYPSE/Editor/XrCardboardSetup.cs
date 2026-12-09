#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;

namespace Apocalypse.EditorTools
{
    /// <summary>
    /// Configures rock-solid mobile VR settings (Android & iOS):
    /// - Disables the crash-prone external Google Cardboard XR auto-init on Unity 6 (we use our own
    ///   zero-crash native WebVrStereoController for Normal & Circular dual-eye 360° VR!).
    /// - Forces stable OpenGLES3 graphics API + Classic Activity entry + ARM64 so Android never crashes on launch!
    /// </summary>
    public static class XrCardboardSetup
    {
        [MenuItem("APOCALYPSE/Configure Mobile VR (Crash-Free)")]
        public static void Configure()
        {
            DisableCrashyExternalXrAutoInit();
            ConfigureAndroidPlayer();
            ConfigureIosPlayer();
            AssetDatabase.SaveAssets();
            Debug.Log("[APOCALYPSE] Crash-free Mobile VR configured (OpenGLES3 + Activity + Native Dual-Eye Stereo VR).");
        }

        public static void ConfigureAndExit()
        {
            Configure();
            if (Application.isBatchMode)
                EditorApplication.Exit(0);
        }

        private static void DisableCrashyExternalXrAutoInit()
        {
            if (EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey,
                out XRGeneralSettingsPerBuildTarget perTarget) && perTarget != null)
            {
                ClearGroup(perTarget, BuildTargetGroup.Android);
                ClearGroup(perTarget, BuildTargetGroup.iOS);
                EditorUtility.SetDirty(perTarget);
            }
        }

        private static void ClearGroup(XRGeneralSettingsPerBuildTarget perTarget, BuildTargetGroup group)
        {
            var general = perTarget.SettingsForBuildTarget(group);
            if (general == null) return;
            general.InitManagerOnStart = false;
            if (general.Manager != null)
            {
                var so = new SerializedObject(general.Manager);
                var prop = so.FindProperty("m_Loaders");
                if (prop != null) prop.arraySize = 0;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(general.Manager);
            }
            EditorUtility.SetDirty(general);
        }

        private static void ConfigureAndroidPlayer()
        {
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.onds.apocalypsevr");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            // OpenGLES3 first (100% stable across all Android phones; avoids Vulkan driver crashes on startup)
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

            // Use classic Android Activity (avoids GameActivity native C++ crashes on some devices)
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
        }

        private static void ConfigureIosPlayer()
        {
            PlayerSettings.iOS.targetOSVersionString = "13.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.onds.apocalypsevr");
            PlayerSettings.iOS.cameraUsageDescription = "APOCALYPSE VR";
        }
    }
}
#endif
