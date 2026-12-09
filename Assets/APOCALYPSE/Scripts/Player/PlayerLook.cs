using UnityEngine;
using UnityEngine.InputSystem;

namespace Apocalypse.Player
{
    /// <summary>
    /// Desktop/Web look. In VR, head tracking from Cardboard XR replaces mouse pitch/yaw.
    /// Player stays fixed in world position for combat.
    /// </summary>
    public class PlayerLook : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float mouseSensitivity = 0.12f;
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 80f;
        [SerializeField] private bool lockCursorOnPlay = true;
        [SerializeField] private bool vrMode;

        private float _yaw;
        private float _pitch;

        public Transform AimOrigin => cameraTransform != null ? cameraTransform : transform;
        public Vector3 AimDirection => AimOrigin.forward;

        private void Awake()
        {
            if (cameraTransform == null)
            {
                var cam = GetComponentInChildren<Camera>();
                if (cam != null) cameraTransform = cam.transform;
            }

            _yaw = transform.eulerAngles.y;
            _pitch = cameraTransform != null ? cameraTransform.localEulerAngles.x : 0f;
        }

        private void OnEnable()
        {
            if (!vrMode && lockCursorOnPlay)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            if (vrMode) return;
            if (Core.GameManager.Instance != null &&
                Core.GameManager.Instance.State != Core.GameState.Playing)
                return;

            var mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 delta = mouse.delta.ReadValue();
            _yaw += delta.x * mouseSensitivity;
            _pitch -= delta.y * mouseSensitivity;
            _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);

            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (cameraTransform != null)
                cameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        public void SetVrMode(bool enabled)
        {
            vrMode = enabled;
            if (vrMode)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        public void Recenter()
        {
            _yaw = 0f;
            _pitch = 0f;
            transform.rotation = Quaternion.identity;
            if (cameraTransform != null)
                cameraTransform.localRotation = Quaternion.identity;
        }
    }
}
