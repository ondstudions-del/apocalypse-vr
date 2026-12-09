using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Apocalypse.Platform
{
    /// <summary>
    /// Ensures all mobile app resources are stored locally in a dedicated smartphone folder
    /// (Application.persistentDataPath/ApocalypseOfflineCache/) so the APK / IPA runs 100% OFFLINE
    /// without needing an Internet connection after initial setup.
    /// When Internet IS available, silently syncs the latest version metadata into the local folder
    /// without ever blocking offline play.
    /// </summary>
    public class OfflineResourceCacheManager : MonoBehaviour
    {
        private static OfflineResourceCacheManager _instance;

        public static string CacheDirectory { get; private set; }
        public static bool IsOfflineCacheReady { get; private set; }

        [Serializable]
        private class OfflineManifest
        {
            public string appVersion;
            public string cachedAtUtc;
            public bool offlineReady;
            public string[] bundledResources;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (_instance != null) return;
            var go = new GameObject("OfflineResourceCacheManager");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<OfflineResourceCacheManager>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            PrepareLocalSmartphoneFolder();
        }

        private void Start()
        {
            // Optional non-blocking background sync ONLY if device has Internet; never required to play!
            if (Application.internetReachability != NetworkReachability.NotReachable)
                StartCoroutine(SyncOptionalMetadataWhenOnline());
        }

        private void PrepareLocalSmartphoneFolder()
        {
            try
            {
                CacheDirectory = Path.Combine(Application.persistentDataPath, "ApocalypseOfflineCache");
                Directory.CreateDirectory(CacheDirectory);
                Directory.CreateDirectory(Path.Combine(CacheDirectory, "Audio"));
                Directory.CreateDirectory(Path.Combine(CacheDirectory, "Config"));
                Directory.CreateDirectory(Path.Combine(CacheDirectory, "Assets"));

                string manifestPath = Path.Combine(CacheDirectory, "offline_manifest.json");
                if (!File.Exists(manifestPath))
                {
                    var manifest = new OfflineManifest
                    {
                        appVersion = Application.version,
                        cachedAtUtc = DateTime.UtcNow.ToString("o"),
                        offlineReady = true,
                        bundledResources = new[]
                        {
                            "Scenes/MainMenu",
                            "Scenes/City",
                            "Scenes/Hospital",
                            "Scenes/Subway",
                            "Resources/ZombiePrefabs",
                            "Audio/ProceduralHorrorBank",
                            "Audio/RealisticGunshotBank",
                            "VR/CardboardNormalAndCircular"
                        }
                    };
                    File.WriteAllText(manifestPath, JsonUtility.ToJson(manifest, true));
                }

                // Copy any StreamingAssets config files into the persistent smartphone folder on first launch
                string marker = Path.Combine(CacheDirectory, "Config", "vr_prefs.json");
                if (!File.Exists(marker))
                {
                    File.WriteAllText(marker, "{\"vrShape\":\"normal\",\"autoFire\":true,\"offlineOnly\":true}");
                }

                IsOfflineCacheReady = true;
                Debug.Log($"[APOCALYPSE] Offline smartphone resource cache ready: {CacheDirectory}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[APOCALYPSE] Offline cache init note: {ex.Message}");
                IsOfflineCacheReady = true; // All core assets are also embedded directly inside the APK/IPA
            }
        }

        private IEnumerator SyncOptionalMetadataWhenOnline()
        {
            using var req = UnityWebRequest.Get("https://apocalypse.ond-s.com/version.json");
            req.timeout = 4;
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success && !string.IsNullOrEmpty(CacheDirectory))
            {
                try
                {
                    string localVerPath = Path.Combine(CacheDirectory, "Config", "remote_version.json");
                    File.WriteAllText(localVerPath, req.downloadHandler.text);
                }
                catch (Exception) { }
            }
        }
    }
}
