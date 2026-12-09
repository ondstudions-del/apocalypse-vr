using Apocalypse.GameInput;
using Apocalypse.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Apocalypse.VR
{
    /// <summary>
    /// Mobile VR combat rig: fixed body, head-driven aim, Cardboard recenter.
    /// WebGL keeps desktop look; Android/iOS enable VR mode on PlayerLook.
    /// </summary>
    [RequireComponent(typeof(PlayerLook))]
    public class VrGameplayRig : MonoBehaviour
    {
        [SerializeField] private PlayerLook look;
        [SerializeField] private CardboardVrBootstrap cardboard;
        [SerializeField] private Transform crosshairWorld;
        [SerializeField] private float crosshairDistance = 2.2f;
        [SerializeField] private bool forceVrInEditor;

        private void Awake()
        {
            if (look == null) look = GetComponent<PlayerLook>();
            if (cardboard == null) cardboard = FindAnyObjectByType<CardboardVrBootstrap>();
        }

        private void Start()
        {
            bool vr = ShouldUseVr();
            look?.SetVrMode(vr);
            // WebVrStereoController already renders crisp per-eye stereo reticles — no SphereCollider primitive needed!
        }

        private void Update()
        {
            UpdateCrosshair();
            HandleRecenterInput();
        }

        private bool ShouldUseVr()
        {
#if UNITY_ANDROID || UNITY_IOS
            return true;
#elif UNITY_EDITOR
            return forceVrInEditor;
#else
            return false;
#endif
        }

        private float _lastTapTime = -1f;

        private void HandleRecenterInput()
        {
            var pad = Gamepad.current;
            var kb = Keyboard.current;
            var touch = Touchscreen.current;

            bool doubleTap = false;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
            {
                float now = Time.unscaledTime;
                if (_lastTapTime > 0f && now - _lastTapTime < 0.35f)
                    doubleTap = true;
                _lastTapTime = now;
            }

            bool recenter =
                (pad != null && (pad.selectButton.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame)) ||
                (kb != null && kb.cKey.wasPressedThisFrame) ||
                doubleTap;

            if (!recenter) return;
            cardboard?.Recenter();
            look?.Recenter();
            ControllerMonitor.TryRumble(0.2f, 0.35f, 0.1f);
        }

        private void CreateWorldCrosshair()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "WorldCrosshair";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.localScale = Vector3.one * 0.035f;
            var rend = go.GetComponent<MeshRenderer>();
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            if (shader != null)
            {
                var mat = new Material(shader);
                var c = new Color(1f, 0.85f, 0.2f, 1f);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                mat.color = c;
                rend.sharedMaterial = mat;
            }
            crosshairWorld = go.transform;
        }

        private void UpdateCrosshair()
        {
            if (crosshairWorld == null || look == null) return;
            var origin = look.AimOrigin;
            crosshairWorld.position = origin.position + origin.forward * crosshairDistance;
            crosshairWorld.rotation = origin.rotation;
        }
    }
}
