#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Apocalypse.EditorTools
{
    public static class AndroidApkBuilder
    {
        [MenuItem("APOCALYPSE/Build Android APK (dev)")]
        public static void Build()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError("[APOCALYPSE] Módulo Android no instalado en este Editor.");
                if (Application.isBatchMode) EditorApplication.Exit(2);
                return;
            }

            if (!TryAssignAndroidTools())
            {
                Debug.LogError("[APOCALYPSE] JDK/SDK/NDK no configurados. Instala OpenJDK 17 y Android SDK/NDK.");
                if (Application.isBatchMode) EditorApplication.Exit(3);
                return;
            }

            RepairProcessPath();
            Debug.Log($"[APOCALYPSE] PATH={System.Environment.GetEnvironmentVariable("PATH")}");

            XrCardboardSetup.Configure();

            string outDir = "Builds/Android";
            Directory.CreateDirectory(outDir);
            string apk = Path.Combine(outDir, "ApocalypseVR-dev.apk");

            PlayerSettings.Android.useCustomKeystore = false; // debug/dev signing
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            var opts = new BuildPlayerOptions
            {
                scenes = new[]
                {
                    "Assets/APOCALYPSE/Scenes/MainMenu/MainMenu.unity",
                    "Assets/APOCALYPSE/Scenes/City/City.unity",
                    "Assets/APOCALYPSE/Scenes/Hospital/Hospital.unity",
                    "Assets/APOCALYPSE/Scenes/Subway/Subway.unity",
                },
                locationPathName = apk,
                target = BuildTarget.Android,
                options = BuildOptions.Development
            };

            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[APOCALYPSE] Android result={report.summary.result} path={apk} errors={report.summary.totalErrors}");
            if (Application.isBatchMode)
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        private static bool TryAssignAndroidTools()
        {
            string sdk = Path.Combine(
                System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
                "Android", "Sdk");
            if (!Directory.Exists(sdk))
            {
                Debug.LogError($"[APOCALYPSE] Android SDK no encontrado: {sdk}");
                return false;
            }

            // Unity 6000.6 requires NDK r27c (27.2.12479018) specifically.
            string preferredNdk = Path.Combine(sdk, "ndk", "27.2.12479018");
            string ndk = Directory.Exists(preferredNdk) ? preferredNdk : FindNewestDir(Path.Combine(sdk, "ndk"));
            if (string.IsNullOrEmpty(ndk))
            {
                Debug.LogError("[APOCALYPSE] Android NDK no encontrado bajo Sdk/ndk (se requiere r27c 27.2.12479018).");
                return false;
            }

            string jdk = FindJdk17();
            if (string.IsNullOrEmpty(jdk))
            {
                Debug.LogError("[APOCALYPSE] JDK 17 no encontrado (Microsoft OpenJDK / Temurin / Android Studio jbr).");
                return false;
            }

            // Prefer Unity-embedded tools when present (Hub install with SDK/NDK/OpenJDK modules).
            string embeddedRoot = Path.Combine(EditorApplication.applicationContentsPath,
                "PlaybackEngines", "AndroidPlayer");
            string embeddedSdk = Path.Combine(embeddedRoot, "SDK");
            string embeddedNdk = Path.Combine(embeddedRoot, "NDK");
            string embeddedJdk = Path.Combine(embeddedRoot, "OpenJDK");

            if (Directory.Exists(embeddedSdk) && Directory.Exists(embeddedNdk) && Directory.Exists(embeddedJdk))
            {
                AndroidExternalToolsSettings.sdkRootPath = string.Empty;
                AndroidExternalToolsSettings.ndkRootPath = string.Empty;
                AndroidExternalToolsSettings.jdkRootPath = string.Empty;
                Debug.Log($"[APOCALYPSE] Using Unity-embedded Android tools under {embeddedRoot}");
            }
            else
            {
                AndroidExternalToolsSettings.sdkRootPath = sdk;
                AndroidExternalToolsSettings.ndkRootPath = ndk;
                AndroidExternalToolsSettings.jdkRootPath = jdk;
                Debug.Log($"[APOCALYPSE] Android tools SDK={sdk} NDK={ndk} JDK={jdk}");
            }

            return true;
        }

        private static string FindJdk17()
        {
            string[] candidates =
            {
                @"C:\Program Files\Microsoft\jdk-17*",
                @"C:\Program Files\Eclipse Adoptium\jdk-17*",
                @"C:\Program Files\Java\jdk-17*",
                @"C:\Program Files\Android\Android Studio\jbr",
            };

            foreach (var pattern in candidates)
            {
                string dir = Path.GetDirectoryName(pattern);
                string glob = Path.GetFileName(pattern);
                if (!Directory.Exists(dir)) continue;

                if (!glob.Contains('*'))
                {
                    if (File.Exists(Path.Combine(pattern, "bin", "java.exe")))
                        return pattern;
                    continue;
                }

                var match = Directory.GetDirectories(dir, glob)
                    .OrderByDescending(d => d)
                    .FirstOrDefault(d => File.Exists(Path.Combine(d, "bin", "java.exe")));
                if (!string.IsNullOrEmpty(match))
                    return match;
            }

            string env = System.Environment.GetEnvironmentVariable("JAVA_HOME");
            if (!string.IsNullOrEmpty(env) && File.Exists(Path.Combine(env, "bin", "java.exe")))
                return env;

            return null;
        }

        private static string FindNewestDir(string root)
        {
            if (!Directory.Exists(root)) return null;
            var dirs = Directory.GetDirectories(root);
            if (dirs.Length == 0) return null;
            System.Array.Sort(dirs);
            return dirs[dirs.Length - 1];
        }

        /// <summary>
        /// Unity Android SDK detection shells out to sdkmanager; a corrupted process PATH
        /// (e.g. missing System32) makes it report Platform Tools 0.0 and fail the update.
        /// </summary>
        private static void RepairProcessPath()
        {
            string path = System.Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            if (path.Contains("System.Collections.Generic.List"))
                path = string.Empty;

            string[] required =
            {
                @"C:\Windows\System32",
                @"C:\Windows\System32\WindowsPowerShell\v1.0",
                @"C:\Windows",
                @"C:\Program Files\Microsoft\jdk-17.0.21.103-hotspot\bin",
                Path.Combine(
                    System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
                    "Android", "Sdk", "platform-tools"),
                Path.Combine(
                    System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
                    "Android", "Sdk", "cmdline-tools", "12.0", "bin"),
            };

            var parts = path.Split(new[] { Path.PathSeparator }, System.StringSplitOptions.RemoveEmptyEntries)
                .Where(p => !string.IsNullOrWhiteSpace(p) && !p.Contains("System.Collections.Generic.List"))
                .ToList();

            foreach (var req in required.Reverse())
            {
                if (Directory.Exists(req) && !parts.Any(p => string.Equals(p, req, System.StringComparison.OrdinalIgnoreCase)))
                    parts.Insert(0, req);
            }

            System.Environment.SetEnvironmentVariable("PATH", string.Join(Path.PathSeparator.ToString(), parts),
                System.EnvironmentVariableTarget.Process);

            string sdk = Path.Combine(
                System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
                "Android", "Sdk");
            System.Environment.SetEnvironmentVariable("ANDROID_HOME", sdk, System.EnvironmentVariableTarget.Process);
            System.Environment.SetEnvironmentVariable("ANDROID_SDK_ROOT", sdk, System.EnvironmentVariableTarget.Process);
            System.Environment.SetEnvironmentVariable("JAVA_HOME",
                @"C:\Program Files\Microsoft\jdk-17.0.21.103-hotspot",
                System.EnvironmentVariableTarget.Process);
        }
    }
}
#endif
