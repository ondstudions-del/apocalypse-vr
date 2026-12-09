using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.XR.Management;

namespace Apocalypse.VR
{
    /// <summary>
    /// Initializes Cardboard XR provider on mobile. WebGL skips VR entirely.
    /// Does NOT assume OpenXR equals Cardboard compatibility.
    /// Cardboard API is invoked via reflection so WebGL/Editor compile cleanly
    /// before the package finishes resolving.
    /// </summary>
    public class CardboardVrBootstrap : MonoBehaviour
    {
        [SerializeField] private bool enableVrOnMobile = true;

        public bool VrActive { get; private set; }

        private void Start()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            VrActive = false;
            return;
#else
            if (!enableVrOnMobile)
            {
                VrActive = false;
                return;
            }

#if UNITY_ANDROID || UNITY_IOS
            StartCoroutine(StartXr());
#else
            VrActive = false;
#endif
#endif
        }

        private IEnumerator StartXr()
        {
            var xr = XRGeneralSettings.Instance;
            if (xr == null || xr.Manager == null)
            {
                Debug.LogWarning("[CardboardVrBootstrap] XR General Settings no configurado.");
                yield break;
            }

            if (xr.Manager.activeLoader == null)
                yield return xr.Manager.InitializeLoader();

            if (xr.Manager.activeLoader == null)
            {
                Debug.LogWarning("[CardboardVrBootstrap] No hay loader XR activo (Cardboard).");
                yield break;
            }

            xr.Manager.StartSubsystems();
            VrActive = true;
            Debug.Log("[CardboardVrBootstrap] XR iniciado.");
        }

        public void StopXr()
        {
            var xr = XRGeneralSettings.Instance;
            if (xr == null || xr.Manager == null) return;
            xr.Manager.StopSubsystems();
            xr.Manager.DeinitializeLoader();
            VrActive = false;
        }

        public void Recenter()
        {
            var cam = Camera.main;
            if (cam != null)
                cam.transform.localRotation = Quaternion.identity;

            // Google.XR.Cardboard.Api.Recenter() when package is present
            try
            {
                var apiType = Type.GetType("Google.XR.Cardboard.Api, Google.XR.Cardboard");
                var method = apiType?.GetMethod("Recenter", BindingFlags.Public | BindingFlags.Static);
                method?.Invoke(null, null);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[CardboardVrBootstrap] Recenter Cardboard no disponible: {e.Message}");
            }
        }

        private void OnDestroy()
        {
            if (VrActive) StopXr();
        }
    }
}
