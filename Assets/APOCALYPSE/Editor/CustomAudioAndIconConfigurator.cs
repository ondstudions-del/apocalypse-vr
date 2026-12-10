#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace Apocalypse.EditorTools
{
    /// <summary>
    /// Configures import settings for the user's custom MP3 tracks (including ForceToMono=true on
    /// zombie_sound.mp3 so 3D spatialization works cleanly in Unity) AND assigns AppIcon_ApocalypseVR
    /// to Default, Android (Adaptive Foreground+Background, Round & Legacy — ZERO Unity logo!), and iOS!
    /// </summary>
    public static class CustomAudioAndIconConfigurator
    {
        private const string BgmPath = "Assets/APOCALYPSE/Resources/CustomAudio/bgm_horror.mp3";
        private const string ZombiePath = "Assets/APOCALYPSE/Resources/CustomAudio/zombie_sound.mp3";
        private const string NextWavePath = "Assets/APOCALYPSE/Resources/CustomAudio/next_wave.mp3";
        private const string IconPath = "Assets/APOCALYPSE/Art/UI/AppIcon_ApocalypseVR.png";
        private const string IconBgPath = "Assets/APOCALYPSE/Art/UI/AppIcon_ApocalypseVR_Bg.png";
        private const string IconFgPath = "Assets/APOCALYPSE/Art/UI/AppIcon_ApocalypseVR_Fg.png";
        private const string SplashLogoPath = "Assets/APOCALYPSE/Art/UI/Splash_OoodaaaStudions.png";

        [MenuItem("APOCALYPSE/Configure Custom Audio & App Icon")]
        public static void ConfigureAll()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ConfigureAudio(BgmPath, forceMono: false, quality: 0.36f, streamingMobile: true);
            ConfigureAudio(ZombiePath, forceMono: true, quality: 0.44f, streamingMobile: false);
            ConfigureAudio(NextWavePath, forceMono: false, quality: 0.55f, streamingMobile: false);

            ConfigureAppIcons();
            ConfigureNativeSplashScreen();

            AssetDatabase.SaveAssets();
            Debug.Log("[APOCALYPSE] CustomAudio + Android Adaptive/Round/Legacy Icons (ZERO Unity logo) configured.");
            if (Application.isBatchMode)
                EditorApplication.Exit(0);
        }

        private static void ConfigureAudio(string path, bool forceMono, float quality, bool streamingMobile)
        {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) return;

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
            importer.SetOverrideSampleSettings("iOS", android);

            var webgl = def;
            webgl.loadType = AudioClipLoadType.CompressedInMemory;
            webgl.quality = Mathf.Min(quality, 0.38f);
            importer.SetOverrideSampleSettings("WebGL", webgl);

            importer.SaveAndReimport();
        }

        private static Texture2D ImportIconTexture(string path)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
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
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void ConfigureAppIcons()
        {
            var iconTex = ImportIconTexture(IconPath);
            var bgTex = ImportIconTexture(IconBgPath) ?? iconTex;
            var fgTex = ImportIconTexture(IconFgPath) ?? iconTex;
            if (iconTex == null) return;

            // Default icon
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);

            // Android Adaptive Icon (Foreground + Background -> completely removes default Unity cube logo!)
            var adaptiveIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive);
            if (adaptiveIcons != null && adaptiveIcons.Length > 0)
            {
                for (int i = 0; i < adaptiveIcons.Length; i++)
                {
                    adaptiveIcons[i].SetTexture(bgTex, 0); // Layer 0 = Background
                    adaptiveIcons[i].SetTexture(fgTex, 1); // Layer 1 = Foreground
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive, adaptiveIcons);
            }

            // iOS Application Icons
            var iosSizes = PlayerSettings.GetIconSizes(NamedBuildTarget.iOS, IconKind.Application);
            if (iosSizes != null && iosSizes.Length > 0)
            {
                var arr = new Texture2D[iosSizes.Length];
                for (int i = 0; i < arr.Length; i++) arr[i] = iconTex;
                PlayerSettings.SetIcons(NamedBuildTarget.iOS, arr, IconKind.Application);
            }
        }

        private static void ConfigureNativeSplashScreen()
        {
            var ti = AssetImporter.GetAtPath(SplashLogoPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.sRGBTexture = true;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.maxTextureSize = 1024;
                ti.SaveAndReimport();
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SplashLogoPath);
            if (sprite == null) return;

            PlayerSettings.SplashScreen.show = true;
            PlayerSettings.SplashScreen.backgroundColor = new Color(0.02f, 0.02f, 0.03f, 1f);
            PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.AllSequential;
            PlayerSettings.SplashScreen.logos = new[]
            {
                PlayerSettings.SplashScreenLogo.Create(2.5f, sprite),
                PlayerSettings.SplashScreenLogo.CreateWithUnityLogo()
            };
        }
    }
}
#endif
