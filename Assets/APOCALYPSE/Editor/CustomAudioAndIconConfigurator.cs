#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Apocalypse.EditorTools
{
    /// <summary>
    /// Configures import settings for the user's custom MP3 tracks (including ForceToMono=true on
    /// zombie_sound.mp3 so 3D spatialization works cleanly in Unity) AND assigns AppIcon_ApocalypseVR.png
    /// to Default, Android, and iOS PlayerSettings!
    /// </summary>
    public static class CustomAudioAndIconConfigurator
    {
        private const string BgmPath = "Assets/APOCALYPSE/Resources/CustomAudio/bgm_horror.mp3";
        private const string ZombiePath = "Assets/APOCALYPSE/Resources/CustomAudio/zombie_sound.mp3";
        private const string NextWavePath = "Assets/APOCALYPSE/Resources/CustomAudio/next_wave.mp3";
        private const string IconPath = "Assets/APOCALYPSE/Art/UI/AppIcon_ApocalypseVR.png";

        [MenuItem("APOCALYPSE/Configure Custom Audio & App Icon")]
        public static void ConfigureAll()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ConfigureAudio(BgmPath, forceMono: false, quality: 0.36f, streamingMobile: true);
            ConfigureAudio(ZombiePath, forceMono: true, quality: 0.44f, streamingMobile: false);
            ConfigureAudio(NextWavePath, forceMono: false, quality: 0.55f, streamingMobile: false);

            ConfigureAppIcon();

            AssetDatabase.SaveAssets();
            Debug.Log("[APOCALYPSE] CustomAudio (3D mono zombie + BGM + next_wave) and AppIcon configured.");
            if (Application.isBatchMode)
                EditorApplication.Exit(0);
        }

        private static void ConfigureAudio(string path, bool forceMono, float quality, bool streamingMobile)
        {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[APOCALYPSE] AudioImporter not found: {path}");
                return;
            }

            importer.forceToMono = forceMono;
            importer.loadInBackground = false;

            var def = importer.defaultSampleSettings;
            def.loadType = AudioClipLoadType.CompressedInMemory;
            def.compressionFormat = AudioCompressionFormat.Vorbis;
            def.quality = quality;
            importer.defaultSampleSettings = def;

            var android = def;
            android.loadType = streamingMobile ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
            importer.SetOverrideSampleSettings("Android", android);

            var ios = android;
            importer.SetOverrideSampleSettings("iOS", ios);

            var webgl = def;
            webgl.loadType = AudioClipLoadType.CompressedInMemory;
            webgl.quality = Mathf.Min(quality, 0.38f);
            importer.SetOverrideSampleSettings("WebGL", webgl);

            importer.SaveAndReimport();
        }

        private static void ConfigureAppIcon()
        {
            var ti = AssetImporter.GetAtPath(IconPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.maxTextureSize = 1024;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }

            var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (iconTex == null)
            {
                Debug.LogWarning($"[APOCALYPSE] AppIcon not found at {IconPath}");
                return;
            }

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);

            // Android legacy + adaptive icons
            var androidSizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Android, IconKind.Application);
            if (androidSizes != null && androidSizes.Length > 0)
            {
                var arr = new Texture2D[androidSizes.Length];
                for (int i = 0; i < arr.Length; i++) arr[i] = iconTex;
                PlayerSettings.SetIcons(NamedBuildTarget.Android, arr, IconKind.Application);
            }

            // iOS icons
            var iosSizes = PlayerSettings.GetIconSizes(NamedBuildTarget.iOS, IconKind.Application);
            if (iosSizes != null && iosSizes.Length > 0)
            {
                var arr = new Texture2D[iosSizes.Length];
                for (int i = 0; i < arr.Length; i++) arr[i] = iconTex;
                PlayerSettings.SetIcons(NamedBuildTarget.iOS, arr, IconKind.Application);
            }
        }
    }
}
#endif
