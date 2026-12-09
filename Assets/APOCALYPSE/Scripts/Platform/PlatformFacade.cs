using UnityEngine;

namespace Apocalypse.Platform
{
    public static class PlatformFacade
    {
        public static bool IsWebGL =>
#if UNITY_WEBGL && !UNITY_EDITOR
            true;
#else
            false;
#endif

        public static bool IsMobileVrCandidate =>
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            true;
#else
            false;
#endif

        public static bool SupportsApplicationQuit => !IsWebGL;

        public static string PersistentPath => Application.persistentDataPath;
    }
}
