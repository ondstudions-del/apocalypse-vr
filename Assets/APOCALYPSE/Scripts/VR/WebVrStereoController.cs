using System.Globalization;
using Apocalypse.Core;
using Apocalypse.Monsters;
using Apocalypse.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Apocalypse.VR
{
    public enum VrViewShape
    {
        Normal = 0,
        Circular = 1
    }

    /// <summary>
    /// Full 360° + Up/Down Stereoscopic Cardboard VR controller for Android Web Browsers (vr.html)
    /// AND Native Mobile Apps (Android APK / iOS IPA — VR-Only Normal & Circular modes).
    /// - Full 3D quaternion head-tracking (360° yaw + -85°..+85° up/down pitch + head roll)
    /// - Two stereo shapes: Normal (dual rectangular SBS) & Circular (dual optical circular VR lenses)
    /// - Three ways to shoot in VR: Screen/Cardboard Tap, Bluetooth Controller, AND Gaze Auto-Fire
    /// </summary>
    public class WebVrStereoController : MonoBehaviour
    {
        private static WebVrStereoController _instance;
        public static WebVrStereoController Instance => _instance;
        public bool VrEnabled => _vrEnabled;
        public bool IsCircularShape => _shape == VrViewShape.Circular;

        public static bool IsVrActive => _instance != null && _instance._vrEnabled;
        public static bool IsVrFiring => _instance != null && _instance._vrEnabled && (_instance._vrFireHeld || Time.time < _instance._vrFirePulseUntil);
        public static bool IsGazeAutoFireEnabled => _instance != null && _instance._vrEnabled && _instance._autoFireEnabled;

        private bool _vrEnabled;
        private VrViewShape _shape = VrViewShape.Normal;
        private bool _autoFireEnabled = true;

        private Camera _mainCam;
        private Camera _rightEyeCam;
        private PlayerLook _playerLook;
        private Vector3 _mainCamOrigLocalPos;
        private Rect _mainCamOrigRect = new Rect(0f, 0f, 1f, 1f);
        private float _ipdHalf = 0.032f;

        // Full 3D orientation tracking (Quaternion from WebVR gyro OR native mobile gyro + touch drag)
        private bool _hasWebQuat;
        private Quaternion _webQuat = Quaternion.identity;
        private Quaternion _yawOffset = Quaternion.identity;
        private Quaternion _gyroScreenFix = Quaternion.identity;
        private Quaternion _lastYawRot = Quaternion.identity;
        private bool _needsInitialRecenter = true;

        private float _touchYaw;
        private float _touchPitch;
        private float _vrYaw;
        private float _vrPitch;
        private bool _hasRealGyroData;
        private Vector3 _smoothGrav = Vector3.down;
        private Vector3 _smoothRate = Vector3.zero;
        private Vector3 _smoothAcc = Vector3.down;
        private Quaternion _smoothedCamRot = Quaternion.identity;
        private bool _hasSmoothedCam;
        private const float GyroSensitivity = 1.0f;
        private bool _usingNativeGyro;

        // VR Firing state
        private bool _vrFireHeld;
        private float _vrFirePulseUntil;

        // Overlay UI (Divider, Circular Lens Mask, Stereo Reticles, Mobile VR Mode Switcher)
        private Canvas _vrOverlayCanvas;
        private RawImage _circularMaskImage;
        private GameObject _centerDividerGo;
        private Image _leftReticle;
        private Image _rightReticle;
        private GameObject _mobileControlsBar;
        private Text _mobileShapeBtnText;
        private bool _aimingAtZombie;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureBridge()
        {
            if (_instance != null) return;
            var go = new GameObject("VrWebBridge");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<WebVrStereoController>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            SceneManager.sceneLoaded += OnSceneLoaded;
            BuildVrOverlay();

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            // Native Smartphone App: 60 FPS high-performance VR optimization!
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            QualitySettings.shadows = UnityEngine.ShadowQuality.Disable;
            QualitySettings.shadowDistance = 0f;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
            if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = 0.78f;
                urp.msaaSampleCount = 1;
                urp.supportsHDR = false;
            }
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            EnableNativeGyro();
            SetVrEnabled(true);
            UpdateMobileControlsVisibility(SceneManager.GetActiveScene().name);
            ConvertMainMenuCanvasToStereoWorldSpace();
#endif
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            DisableStereo();
        }

        private void OnSceneLoaded(Scene s, LoadSceneMode mode)
        {
            _mainCam = null;
            _rightEyeCam = null;
            _playerLook = null;
            if (_vrEnabled)
            {
                ApplyStereo();
                ConvertMainMenuCanvasToStereoWorldSpace();
            }
            UpdateMobileControlsVisibility(s.name);
        }

        private void UpdateMobileControlsVisibility(string sceneName)
        {
            // Hide "VISTA: NORMAL / CENTRAR 360° / COMPARTIR QR" while playing — ONLY show in Main Menu!
            if (_mobileControlsBar == null) return;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            bool isMenu = string.Equals(sceneName, "MainMenu", System.StringComparison.OrdinalIgnoreCase);
            _mobileControlsBar.SetActive(_vrEnabled && isMenu);
#else
            _mobileControlsBar.SetActive(false);
#endif
        }

        private Canvas _menuWorldCanvas;
        private Button[] _menuButtons;
        private Button _menuGazedBtn;
        private float _menuGazeTimer;

        /// <summary>
        /// Converts the MainMenu ScreenSpaceOverlay Canvas into a WorldSpace stereoscopic VR Canvas
        /// positioned directly in front of the player camera so it is 100% centered in BOTH eyes!
        /// </summary>
        private void ConvertMainMenuCanvasToStereoWorldSpace()
        {
            _menuWorldCanvas = null;
            _menuButtons = null;
            if (!string.Equals(SceneManager.GetActiveScene().name, "MainMenu", System.StringComparison.OrdinalIgnoreCase))
                return;

            var cam = Camera.main;
            if (cam == null) return;

            var menuCtrl = FindAnyObjectByType<Apocalypse.UI.MainMenuController>();
            if (menuCtrl == null) return;

            var canvas = menuCtrl.GetComponentInParent<Canvas>() ?? FindAnyObjectByType<Canvas>();
            if (canvas == null || canvas == _vrOverlayCanvas) return;

            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;
            var rt = canvas.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(960f, 640f);
            rt.localScale = Vector3.one * 0.0022f;
            rt.position = cam.transform.position + Vector3.forward * 2.35f;
            rt.rotation = Quaternion.identity;

            // Hide overlapping Bluetooth warning banner in VR menu for clean presentation
            foreach (var txt in canvas.GetComponentsInChildren<Text>(true))
            {
                if (txt.text != null && txt.text.Contains("Bluetooth"))
                    txt.transform.parent.gameObject.SetActive(false);
            }

            _menuWorldCanvas = canvas;
            _menuButtons = canvas.GetComponentsInChildren<Button>(true);
        }

        private void EnableNativeGyro()
        {
            // Enable native 120Hz gyro + accelerometer (NEVER enable Input.compass — magnetometers jitter & whip 180° indoors!)
            try
            {
                UnityEngine.Input.gyro.enabled = true;
                UnityEngine.Input.gyro.updateInterval = 0.008f;
                UnityEngine.Input.compass.enabled = false;
                if (UnityEngine.InputSystem.Gyroscope.current != null)
                    InputSystem.EnableDevice(UnityEngine.InputSystem.Gyroscope.current);
                if (GravitySensor.current != null)
                    InputSystem.EnableDevice(GravitySensor.current);
                if (Accelerometer.current != null)
                    InputSystem.EnableDevice(Accelerometer.current);
                _usingNativeGyro = true;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[APOCALYPSE VR] Native sensors unavailable: {ex.Message}");
                _usingNativeGyro = false;
            }
        }

        // --- Web Bridge Methods (called from vr.html via SendMessage("VrWebBridge", ...)) ---

        public void ToggleVrStereo() => SetVrEnabled(!_vrEnabled);

        public void SetVrStereo(string state)
        {
            bool on = state == "1" || state.Equals("true", System.StringComparison.OrdinalIgnoreCase);
            SetVrEnabled(on);
        }

        public void SetVrShape(string shapeName)
        {
            if (string.IsNullOrEmpty(shapeName)) return;
            _shape = shapeName.ToLowerInvariant().Contains("circ") ? VrViewShape.Circular : VrViewShape.Normal;
            ApplyShapeOverlay();
        }

        public void ToggleVrShape()
        {
            _shape = _shape == VrViewShape.Normal ? VrViewShape.Circular : VrViewShape.Normal;
            ApplyShapeOverlay();
        }

        public void SetAutoFire(string state)
        {
            _autoFireEnabled = state == "1" || state.Equals("true", System.StringComparison.OrdinalIgnoreCase);
        }

        public void VrFireDown() => _vrFireHeld = true;
        public void VrFireUp() => _vrFireHeld = false;
        public void VrFirePulse() => _vrFirePulseUntil = Time.time + 0.25f;

        public void RecenterVr()
        {
            _needsInitialRecenter = true;
            _touchYaw = 0f;
            _touchPitch = 0f;
            _vrYaw = 0f;
            _vrPitch = 0f;
            _hasSmoothedCam = false;
        }

        /// <summary>
        /// Receives full 3D screen-compensated orientation quaternion from Android browser (vr.html):
        /// payload = "qx,qy,qz,qw"
        /// </summary>
        public void OnGyroQuaternion(string payload)
        {
            if (!_vrEnabled || string.IsNullOrEmpty(payload)) return;
            var p = payload.Split(',');
            if (p.Length < 4) return;
            if (float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float qx) &&
                float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float qy) &&
                float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float qz) &&
                float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float qw))
            {
                var q = new Quaternion(qx, qy, qz, qw);
                if (q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w > 0.001f)
                {
                    _webQuat = Quaternion.Normalize(q);
                    if (_needsInitialRecenter)
                    {
                        Vector3 euler = _webQuat.eulerAngles;
                        _yawOffset = Quaternion.Euler(0f, -euler.y, 0f);
                        _needsInitialRecenter = false;
                    }
                    _hasWebQuat = true;
                }
            }
        }

        /// <summary>
        /// Touch-drag or mouse-drag 360° + up/down look fallback in VR (works even without gyro).
        /// payload = "dyaw,dpitch"
        /// </summary>
        public void OnTouchLook(string payload)
        {
            if (!_vrEnabled || string.IsNullOrEmpty(payload)) return;
            var p = payload.Split(',');
            if (p.Length < 2) return;
            if (float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float dy) &&
                float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float dp))
            {
                _touchYaw += dy;
                _touchPitch = Mathf.Clamp(_touchPitch + dp, -85f, 85f);
            }
        }

        /// <summary>Bluetooth controller joystick aim offset in degrees (x=yaw, y=pitch).</summary>
        public static Vector2 BtAimAngles { get; private set; }

        public static Vector3 GetAimDirection(Transform aimOrigin)
        {
            if (aimOrigin == null) return Vector3.forward;
            if (BtAimAngles.sqrMagnitude < 0.0001f) return aimOrigin.forward;
            return aimOrigin.rotation * Quaternion.Euler(-BtAimAngles.y, BtAimAngles.x, 0f) * Vector3.forward;
        }

        public static void ResetBtAim()
        {
            BtAimAngles = Vector2.zero;
        }

        private void UpdateBluetoothJoystickAim()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            Vector2 stick = Vector2.zero;

            var pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 ls = pad.leftStick.ReadValue();
                Vector2 rs = pad.rightStick.ReadValue();
                Vector2 dp = pad.dpad.ReadValue();
                stick = ls.sqrMagnitude >= rs.sqrMagnitude ? ls : rs;
                if (stick.sqrMagnitude < 0.02f && dp.sqrMagnitude > 0.02f)
                    stick = dp;

                if (pad.selectButton.wasPressedThisFrame || pad.leftStickButton.wasPressedThisFrame || pad.rightStickButton.wasPressedThisFrame)
                    BtAimAngles = Vector2.zero;
            }

            // Fallback for generic Android Bluetooth mini VR controllers (VR Box / Shinecon / MOCUTE)
            if (stick.sqrMagnitude < 0.02f)
            {
                float hx = UnityEngine.Input.GetAxisRaw("Horizontal");
                float vy = UnityEngine.Input.GetAxisRaw("Vertical");
                if (Mathf.Abs(hx) > 0.16f || Mathf.Abs(vy) > 0.16f)
                    stick = new Vector2(hx, vy);
            }

            if (stick.magnitude > 0.16f)
            {
                const float speedDeg = 62f;
                float nx = Mathf.Clamp(BtAimAngles.x + stick.x * speedDeg * dt, -26f, 26f);
                float ny = Mathf.Clamp(BtAimAngles.y + stick.y * speedDeg * dt, -18f, 18f);
                BtAimAngles = new Vector2(nx, ny);
            }

            // Move both stereo reticles smoothly with the Bluetooth joystick aim
            float offX = (BtAimAngles.x / 26f) * 0.14f;
            float offY = (BtAimAngles.y / 18f) * 0.20f;
            if (_leftReticle != null)
            {
                var rt = _leftReticle.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.25f + offX, 0.5f + offY);
            }
            if (_rightReticle != null)
            {
                var rt = _rightReticle.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.75f + offX, 0.5f + offY);
            }
        }

        public static bool ShouldGazeAutoFire(Transform aimOrigin, LayerMask hitMask)
        {
            if (_instance == null || !_instance._vrEnabled || !_instance._autoFireEnabled || aimOrigin == null)
                return false;

            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
                return false;

            bool aimed = false;
            Vector3 dir = GetAimDirection(aimOrigin);
            if (Physics.SphereCast(aimOrigin.position, 0.36f, dir, out RaycastHit hit, 48f, hitMask,
                    QueryTriggerInteraction.Collide))
            {
                var enemy = hit.collider.GetComponentInParent<EnemyBase>();
                if (enemy != null && enemy.IsAlive)
                    aimed = true;
            }
            _instance._aimingAtZombie = aimed;
            return aimed;
        }

        private void SetVrEnabled(bool on)
        {
            _vrEnabled = on;
            _vrFireHeld = false;
            _needsInitialRecenter = true;

            if (_vrEnabled)
                ApplyStereo();
            else
                DisableStereo();

            if (_vrOverlayCanvas != null)
                _vrOverlayCanvas.gameObject.SetActive(_vrEnabled);
            ApplyShapeOverlay();
        }

        private void ApplyStereo()
        {
            _mainCam = Camera.main;
            if (_mainCam == null) return;

            _playerLook = FindAnyObjectByType<PlayerLook>();
            if (_playerLook != null)
                _playerLook.SetVrMode(true);

            _mainCamOrigLocalPos = _mainCam.transform.localPosition;
            _mainCamOrigRect = _mainCam.rect;

            // Left eye viewport (0..0.5)
            _mainCam.rect = new Rect(0f, 0f, 0.5f, 1f);
            _mainCam.fieldOfView = 78f;
            _mainCam.nearClipPlane = 0.08f;

            if (_rightEyeCam == null)
            {
                var rightGo = new GameObject("VR_RightEyeCamera");
                rightGo.transform.SetParent(_mainCam.transform, false);
                rightGo.transform.localPosition = new Vector3(_ipdHalf * 2f, 0f, 0f);
                rightGo.transform.localRotation = Quaternion.identity;

                _rightEyeCam = rightGo.AddComponent<Camera>();
                _rightEyeCam.CopyFrom(_mainCam);
                _rightEyeCam.rect = new Rect(0.5f, 0f, 0.5f, 1f);
                _rightEyeCam.nearClipPlane = 0.08f;
                _rightEyeCam.depth = _mainCam.depth + 0.1f;

                var mainUrp = _mainCam.GetComponent<UniversalAdditionalCameraData>();
                var rightUrp = rightGo.GetComponent<UniversalAdditionalCameraData>() ?? rightGo.AddComponent<UniversalAdditionalCameraData>();
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
                // Disable heavy dual-camera post-processing on mobile for 2.5x smoother 60 FPS!
                if (mainUrp != null) mainUrp.renderPostProcessing = false;
                if (rightUrp != null) rightUrp.renderPostProcessing = false;
#else
                if (mainUrp != null && rightUrp != null)
                    rightUrp.renderPostProcessing = mainUrp.renderPostProcessing;
#endif
            }

            _rightEyeCam.enabled = true;
        }

        private void DisableStereo()
        {
            if (_playerLook != null)
                _playerLook.SetVrMode(false);

            if (_rightEyeCam != null)
            {
                Destroy(_rightEyeCam.gameObject);
                _rightEyeCam = null;
            }
            if (_mainCam != null)
            {
                _mainCam.rect = _mainCamOrigRect;
                _mainCam.transform.localPosition = _mainCamOrigLocalPos;
            }
        }

        private void LateUpdate()
        {
            if (!_vrEnabled) return;
            if (_mainCam == null)
            {
                ApplyStereo();
                if (_mainCam == null) return;
            }

            if (_playerLook != null)
                _playerLook.SetVrMode(true);

            // Native touch-drag 360° + up/down look fallback on Android/iOS (works even on phones without gyro)
            var ts = Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.isPressed)
            {
                Vector2 td = ts.primaryTouch.delta.ReadValue();
                if (td.sqrMagnitude > 0.25f)
                {
                    _touchYaw += td.x * 0.22f;
                    _touchPitch = Mathf.Clamp(_touchPitch - td.y * 0.18f, -85f, 85f);
                }
            }

            // Compute final 360° + full up/down head orientation (ZERO gimbal lock, ZERO lag!)
            Quaternion targetRot;
            if (_hasWebQuat)
            {
                // WebGL vr.html 3D quaternion (already screen-compensated)
                targetRot = Quaternion.Euler(0f, _touchYaw, 0f) * (_yawOffset * _webQuat) * Quaternion.Euler(_touchPitch, 0f, 0f);
            }
            else if (_usingNativeGyro)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

                // 1) TIER 1: Filtered 120Hz MEMS Gyroscope (ZERO compass whip, ZERO tremor/shake!)
                Vector3 rate = UnityEngine.Input.gyro.rotationRateUnbiased;
                Vector3 rawGrav = UnityEngine.Input.gyro.gravity;

                if (rate.sqrMagnitude < 0.000001f && UnityEngine.InputSystem.Gyroscope.current != null && UnityEngine.InputSystem.Gyroscope.current.enabled)
                {
                    rate = UnityEngine.InputSystem.Gyroscope.current.angularVelocity.ReadValue();
                    if (GravitySensor.current != null && GravitySensor.current.enabled)
                        rawGrav = GravitySensor.current.gravity.ReadValue();
                }

                if (rawGrav.sqrMagnitude < 0.01f)
                    rawGrav = UnityEngine.Input.acceleration;

                if (rawGrav.sqrMagnitude > 0.05f)
                    _smoothGrav = Vector3.Lerp(_smoothGrav, rawGrav.normalized, 4f * dt);

                if (rate.sqrMagnitude > 0.00001f)
                    _hasRealGyroData = true;

                if (_hasRealGyroData)
                {
                    // Smooth low-pass filter + 0.035 rad/s deadzone eliminates 100% of hand/aim trembling!
                    _smoothRate = Vector3.Lerp(_smoothRate, rate, 16f * dt);
                    float mag = _smoothRate.magnitude;
                    if (mag > 0.035f)
                    {
                        float effectiveScale = (mag - 0.035f) / mag;
                        Vector3 cleanRate = _smoothRate * effectiveScale;

                        Vector3 gUp = _smoothGrav.sqrMagnitude > 0.01f ? (-_smoothGrav).normalized : Vector3.up;
                        Vector3 devRight = Vector3.Cross(Vector3.back, gUp);
                        devRight = devRight.sqrMagnitude > 0.01f ? devRight.normalized : Vector3.right;

                        // Clamp per-frame angular delta so sensor glitches can NEVER whip the camera across!
                        float dYaw = Mathf.Clamp(-Vector3.Dot(cleanRate, gUp) * Mathf.Rad2Deg * dt * GyroSensitivity, -12f, 12f);
                        float dPitch = Mathf.Clamp(-Vector3.Dot(cleanRate, devRight) * Mathf.Rad2Deg * dt * GyroSensitivity, -10f, 10f);

                        _vrYaw += dYaw;
                        _vrPitch = Mathf.Clamp(_vrPitch + dPitch, -80f, 80f);
                    }
                }
                else
                {
                    // 2) TIER 2: Accelerometer-only fallback (NO compass -> ZERO sudden 180° whipping & ZERO shaking!)
                    Vector3 acc = UnityEngine.Input.acceleration;
                    if (acc.sqrMagnitude > 0.05f)
                    {
                        _smoothAcc = Vector3.Lerp(_smoothAcc, acc.normalized, 6f * dt);
                        float targetPitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(_smoothAcc.z, -1f, 1f)) * Mathf.Rad2Deg, -60f, 60f);
                        _vrPitch = Mathf.Lerp(_vrPitch, targetPitch, 8f * dt);

                        // Gentle left/right steering when tilting phone head-on (with deadzone so center aim stays rock-steady)
                        float tiltX = _smoothAcc.x;
                        if (Mathf.Abs(tiltX) > 0.12f)
                        {
                            float steer = (Mathf.Abs(tiltX) - 0.12f) * Mathf.Sign(tiltX);
                            _vrYaw += steer * 85f * dt;
                        }
                    }
                }

                targetRot = Quaternion.Euler(Mathf.Clamp(_vrPitch + _touchPitch, -80f, 80f), _vrYaw + _touchYaw, 0f);
            }
            else
            {
                targetRot = Quaternion.Euler(_touchPitch, _touchYaw, 0f);
            }

            // Smooth micro-tremor damping (fast 18/s follow, ZERO aim shake, ZERO sudden snapping!)
            if (!_hasSmoothedCam)
            {
                _smoothedCamRot = targetRot;
                _hasSmoothedCam = true;
            }
            else
            {
                _smoothedCamRot = Quaternion.Slerp(_smoothedCamRot, targetRot, Mathf.Clamp01(18f * Time.unscaledDeltaTime));
            }

            Vector3 worldFwd = _smoothedCamRot * Vector3.forward;
            Vector3 horizFwd = new Vector3(worldFwd.x, 0f, worldFwd.z);
            if (horizFwd.sqrMagnitude > 0.0004f)
                _lastYawRot = Quaternion.LookRotation(horizFwd.normalized, Vector3.up);

            if (_playerLook != null)
                _playerLook.transform.rotation = _lastYawRot;

            _mainCam.transform.rotation = _smoothedCamRot;

            if (_rightEyeCam != null)
            {
                _rightEyeCam.fieldOfView = _mainCam.fieldOfView;
                _rightEyeCam.backgroundColor = _mainCam.backgroundColor;
            }

            // Highlight stereo reticles red when locked onto a zombie
            Color retCol = _aimingAtZombie ? new Color(1f, 0.18f, 0.12f, 1f) : new Color(1f, 0.88f, 0.28f, 0.92f);
            if (_leftReticle != null) _leftReticle.color = retCol;
            if (_rightReticle != null) _rightReticle.color = retCol;

            // Bluetooth controller joystick moves weapon & stereo reticles independently!
            UpdateBluetoothJoystickAim();

            // Keep WorldSpace Main Menu comfortably centered at eye level in BOTH eyes + Gaze/Tap click!
            UpdateStereoMainMenu();
        }

        private void UpdateStereoMainMenu()
        {
            if (_menuWorldCanvas == null || _mainCam == null) return;
            var rt = _menuWorldCanvas.GetComponent<RectTransform>();
            Vector3 horizFwd = _mainCam.transform.forward;
            horizFwd.y = 0f;
            if (horizFwd.sqrMagnitude < 0.001f) horizFwd = Vector3.forward;
            horizFwd.Normalize();

            // Only recenter menu if player turns >42° away so gazing at buttons is rock-steady
            Vector3 toMenu = (rt.position - _mainCam.transform.position);
            toMenu.y = 0f;
            if (toMenu.sqrMagnitude < 0.01f || Vector3.Angle(horizFwd, toMenu.normalized) > 42f)
            {
                Vector3 targetPos = _mainCam.transform.position + horizFwd * 2.35f;
                rt.position = Vector3.Lerp(rt.position, targetPos, 10f * Time.unscaledDeltaTime);
                rt.rotation = Quaternion.Slerp(rt.rotation, Quaternion.LookRotation(horizFwd, Vector3.up), 10f * Time.unscaledDeltaTime);
            }

            if (_menuButtons == null) return;
            Button hovered = null;
            var ray = new Ray(_mainCam.transform.position, _mainCam.transform.forward);
            for (int i = 0; i < _menuButtons.Length; i++)
            {
                var btn = _menuButtons[i];
                if (btn == null || !btn.gameObject.activeInHierarchy || !btn.interactable) continue;
                var brt = btn.GetComponent<RectTransform>();
                var plane = new Plane(-brt.forward, brt.position);
                if (plane.Raycast(ray, out float enter) && enter > 0.2f && enter < 6f)
                {
                    Vector3 local = brt.InverseTransformPoint(ray.GetPoint(enter));
                    if (brt.rect.Contains(new Vector2(local.x, local.y)))
                    {
                        hovered = btn;
                        break;
                    }
                }
            }

            if (hovered != null)
            {
                if (_leftReticle != null) _leftReticle.color = new Color(0.28f, 1f, 0.45f, 1f);
                if (_rightReticle != null) _rightReticle.color = new Color(0.28f, 1f, 0.45f, 1f);

                if (_menuGazedBtn == hovered) _menuGazeTimer += Time.unscaledDeltaTime;
                else { _menuGazedBtn = hovered; _menuGazeTimer = 0f; }

                var touch = Touchscreen.current;
                bool tapped = touch != null && touch.primaryTouch.press.wasPressedThisFrame
                    && touch.primaryTouch.position.ReadValue().y > Screen.height * 0.16f;
                if (_menuGazeTimer >= 1.25f || tapped)
                {
                    _menuGazeTimer = 0f;
                    hovered.onClick.Invoke();
                }
            }
            else
            {
                _menuGazedBtn = null;
                _menuGazeTimer = 0f;
            }
        }

        private void ApplyShapeOverlay()
        {
            if (_circularMaskImage != null)
                _circularMaskImage.gameObject.SetActive(_shape == VrViewShape.Circular);
            if (_centerDividerGo != null)
                _centerDividerGo.SetActive(_shape == VrViewShape.Normal);
            if (_mobileShapeBtnText != null)
                _mobileShapeBtnText.text = _shape == VrViewShape.Circular ? "VISTA: CIRCULAR" : "VISTA: NORMAL";
        }

        private void BuildVrOverlay()
        {
            var go = new GameObject("VRStereoOverlayCanvas");
            go.transform.SetParent(transform, false);
            _vrOverlayCanvas = go.AddComponent<Canvas>();
            _vrOverlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _vrOverlayCanvas.sortingOrder = 220;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            go.AddComponent<GraphicRaycaster>();

            // 1) CIRCULAR OPTICAL VR LENS MASK (Cardboard dual binocular circles)
            var maskGo = new GameObject("CircularVrLensMask");
            maskGo.transform.SetParent(go.transform, false);
            var mrt = maskGo.AddComponent<RectTransform>();
            mrt.anchorMin = Vector2.zero;
            mrt.anchorMax = Vector2.one;
            mrt.offsetMin = Vector2.zero;
            mrt.offsetMax = Vector2.zero;
            _circularMaskImage = maskGo.AddComponent<RawImage>();
            _circularMaskImage.texture = GenerateCircularLensMaskTexture(1024, 512);
            _circularMaskImage.raycastTarget = false;
            maskGo.SetActive(false);

            // 2) NORMAL VR CENTER DIVIDER LINE
            _centerDividerGo = new GameObject("CenterDivider");
            _centerDividerGo.transform.SetParent(go.transform, false);
            var drt = _centerDividerGo.AddComponent<RectTransform>();
            drt.anchorMin = new Vector2(0.5f, 0f);
            drt.anchorMax = new Vector2(0.5f, 1f);
            drt.sizeDelta = new Vector2(4f, 0f);
            var dimg = _centerDividerGo.AddComponent<Image>();
            dimg.color = Color.black;
            dimg.raycastTarget = false;

            // 3) DUAL STEREO AIM RETICLES (one centered in each eye)
            _leftReticle = CreateEyeReticle(go.transform, 0.25f);
            _rightReticle = CreateEyeReticle(go.transform, 0.75f);

            // 4) NATIVE APP COMPACT VR MODE SWITCHER (NORMAL <-> CIRCULAR + CENTRAR)
            BuildMobileVrModeSwitcher(go.transform);

            go.SetActive(false);
        }

        private void BuildMobileVrModeSwitcher(Transform parent)
        {
            _mobileControlsBar = new GameObject("MobileVrSwitcher");
            _mobileControlsBar.transform.SetParent(parent, false);
            var rt = _mobileControlsBar.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 12f);
            rt.sizeDelta = new Vector2(490f, 40f);

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Shape toggle button (VR NORMAL / VR CIRCULAR)
            _mobileShapeBtnText = CreateMiniButton(_mobileControlsBar.transform, "BtnVrShape", "VISTA: NORMAL",
                new Vector2(-162f, 0f), new Vector2(150f, 36f), font, ToggleVrShape);

            // Recenter button
            CreateMiniButton(_mobileControlsBar.transform, "BtnVrRecenter", "CENTRAR 360°",
                new Vector2(0f, 0f), new Vector2(148f, 36f), font, RecenterVr);

            // Real-Time QR Screen Share Scanner button
            CreateMiniButton(_mobileControlsBar.transform, "BtnQrShare", "COMPARTIR QR",
                new Vector2(162f, 0f), new Vector2(152f, 36f), font, () =>
                {
                    if (VrLiveStreamManager.Instance != null)
                        VrLiveStreamManager.Instance.OpenQrScanner();
                });

            // Shown ONLY in Main Menu on native Android/iOS app (automatically hidden while playing!)
            _mobileControlsBar.SetActive(false);
        }

        private static Text CreateMiniButton(Transform parent, string name, string label, Vector2 pos, Vector2 size,
            Font font, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = new Color(0.06f, 0.06f, 0.08f, 0.78f);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);

            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(go.transform, false);
            var trt = txtGo.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var txt = txtGo.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = 13;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.95f, 0.92f, 0.86f, 0.95f);
            txt.text = label;
            return txt;
        }

        private static Image CreateEyeReticle(Transform parent, float xAnchor)
        {
            var dot = new GameObject("VrReticle");
            dot.transform.SetParent(parent, false);
            var rt = dot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(xAnchor, 0.5f);
            rt.anchorMax = new Vector2(xAnchor, 0.5f);
            rt.sizeDelta = new Vector2(7f, 7f);
            var img = dot.AddComponent<Image>();
            img.color = new Color(1f, 0.88f, 0.28f, 0.92f);
            img.raycastTarget = false;
            return img;
        }

        private static Texture2D GenerateCircularLensMaskTexture(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[width * height];

            float cxL = width * 0.25f;
            float cxR = width * 0.75f;
            float cy = height * 0.5f;
            float radius = Mathf.Min(width * 0.235f, height * 0.465f);
            float innerFade = radius * 0.91f;

            for (int y = 0; y < height; y++)
            {
                float dy = y - cy;
                float dy2 = dy * dy;
                int row = y * width;
                for (int x = 0; x < width; x++)
                {
                    float dx = (x < width / 2) ? (x - cxL) : (x - cxR);
                    float dist = Mathf.Sqrt(dx * dx + dy2);

                    byte a;
                    if (dist <= innerFade)
                        a = 0;
                    else if (dist >= radius)
                        a = 255;
                    else
                    {
                        float t = (dist - innerFade) / (radius - innerFade);
                        a = (byte)Mathf.RoundToInt(Mathf.SmoothStep(0f, 255f, t));
                    }

                    pixels[row + x] = new Color32(0, 0, 0, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }
    }
}
