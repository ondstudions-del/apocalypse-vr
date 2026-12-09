using Apocalypse.Player;
using Apocalypse.Waves;
using Apocalypse.Monsters;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Apocalypse.Core
{
    /// <summary>
    /// Free aerial camera mode to inspect the unified City + Hospital + Subway world from above
    /// while watching slow/fast zombies roam through the fog and firelight without combat HUD.
    /// </summary>
    public class MapExplorerMode : MonoBehaviour
    {
        public static MapExplorerMode Instance { get; private set; }
        public bool IsExploring { get; private set; }

        private Camera _cam;
        private float _yaw;
        private float _pitch = 38f;
        private float _moveSpeed = 24f;
        private string _pendingZone = "Overview";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                Instance = null;
            }
        }

        public void StartExploring(string zoneName)
        {
            if (string.IsNullOrWhiteSpace(zoneName)) zoneName = "Overview";
            _pendingZone = zoneName;
            IsExploring = true;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (SceneManager.GetActiveScene().name == "City" && _cam != null)
            {
                FocusZone(_pendingZone);
                return;
            }

            SceneManager.LoadScene("City");
        }

        public void StopExploring()
        {
            IsExploring = false;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!IsExploring) return;
            ConfigureSceneForExploration();
        }

        private void ConfigureSceneForExploration()
        {
            // Keep ambient roaming zombies visible; disable wave spawning & combat HUD
            foreach (var wd in FindObjectsByType<WaveDirector>(FindObjectsSortMode.None))
                wd.enabled = false;
            foreach (var sp in FindObjectsByType<EnemySpawner>(FindObjectsSortMode.None))
                sp.enabled = false;
            foreach (var pc in FindObjectsByType<PlayerCombatController>(FindObjectsSortMode.None))
                pc.enabled = false;
            foreach (var pl in FindObjectsByType<PlayerLook>(FindObjectsSortMode.None))
                pl.enabled = false;
            foreach (var ph in FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None))
                ph.enabled = false;
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                canvas.gameObject.SetActive(false);

            _cam = Camera.main;
            if (_cam == null)
            {
                var go = new GameObject("ExplorerCamera");
                _cam = go.AddComponent<Camera>();
                _cam.tag = "MainCamera";
            }
            _cam.transform.SetParent(null, true);
            _cam.farClipPlane = 600f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.05f, 0.04f, 0.06f);

            FocusZone(_pendingZone);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void FocusZone(string zone)
        {
            if (_cam == null) return;
            switch (zone)
            {
                case "City":
                    _cam.transform.position = new Vector3(0f, 18f, -24f);
                    _yaw = 0f;
                    _pitch = 32f;
                    break;
                case "Hospital":
                    _cam.transform.position = new Vector3(46f, 18f, -24f);
                    _yaw = 0f;
                    _pitch = 32f;
                    break;
                case "Subway":
                    _cam.transform.position = new Vector3(-46f, 18f, -24f);
                    _yaw = 0f;
                    _pitch = 32f;
                    break;
                default: // Overview of all 3 integrated zones
                    _cam.transform.position = new Vector3(0f, 44f, -64f);
                    _yaw = 0f;
                    _pitch = 36f;
                    break;
            }
            _cam.transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        private void Update()
        {
            if (!IsExploring || _cam == null) return;

            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (kb != null)
            {
                if (kb.rKey.wasPressedThisFrame) FocusZone("Overview");
                if (kb.digit1Key.wasPressedThisFrame) FocusZone("City");
                if (kb.digit2Key.wasPressedThisFrame) FocusZone("Hospital");
                if (kb.digit3Key.wasPressedThisFrame) FocusZone("Subway");
                if (kb.digit0Key.wasPressedThisFrame) FocusZone("Overview");
            }

            if (mouse != null)
            {
                bool dragging = mouse.leftButton.isPressed || mouse.rightButton.isPressed;
                if (dragging)
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    _yaw += delta.x * 0.25f;
                    _pitch = Mathf.Clamp(_pitch - delta.y * 0.25f, -80f, 85f);
                    _cam.transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
                }

                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                    _cam.transform.position += _cam.transform.forward * (scroll * 0.04f);
            }

            if (kb != null)
            {
                Vector3 fwd = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
                Vector3 right = Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;
                Vector3 move = Vector3.zero;

                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move += fwd;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move -= fwd;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move += right;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move -= right;
                if (kb.eKey.isPressed || kb.spaceKey.isPressed) move += Vector3.up;
                if (kb.qKey.isPressed || kb.leftShiftKey.isPressed || kb.leftCtrlKey.isPressed) move -= Vector3.up;

                float speed = _moveSpeed * (kb.leftAltKey.isPressed ? 2.5f : 1f);
                if (move.sqrMagnitude > 0.001f)
                {
                    _cam.transform.position += move.normalized * (speed * Time.unscaledDeltaTime);
                    Vector3 p = _cam.transform.position;
                    p.y = Mathf.Clamp(p.y, 1.5f, 140f);
                    _cam.transform.position = p;
                }
            }
        }
    }
}
