using UnityEngine;

namespace Apocalypse.VR
{
    /// <summary>
    /// Compatibility stub kept so scene references don't break.
    /// Native mobile VR is handled cleanly by WebVrStereoController (zero-crash dual-eye stereo VR),
    /// so we NEVER invoke uninitialized Google.XR.Cardboard.Api methods.
    /// </summary>
    public class CardboardVrBootstrap : MonoBehaviour
    {
        public bool VrActive => WebVrStereoController.Instance != null && WebVrStereoController.Instance.VrEnabled;

        public void StopXr() { }

        public void Recenter()
        {
            if (WebVrStereoController.Instance != null)
                WebVrStereoController.Instance.RecenterVr();
        }
    }
}
