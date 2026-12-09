using UnityEngine;
using UnityEngine.UI;

namespace Apocalypse.Player
{
    /// <summary>
    /// Full-screen horror hit reaction when a zombie attacks the player:
    /// - Red blood vignette flash around screen edges
    /// - Camera shake + recoil punch away from the attack
    /// - Directional red indicator pointing toward the exact direction of the attacker!
    /// </summary>
    public class PlayerDamageFeedback : MonoBehaviour
    {
        public static PlayerDamageFeedback Instance { get; private set; }

        private Canvas _canvas;
        private Image _vignette;
        private RectTransform _dirPivot;
        private Image _dirArrow;

        private float _flashAlpha;
        private float _dirAlpha;
        private float _shakeTimer;
        private Vector3 _lastAttackerPos;
        private Quaternion _baseCamRot;
        private bool _hasBaseRot;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildOverlayUI();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void TriggerHit(Vector3 attackerWorldPos)
        {
            if (Instance == null)
            {
                var go = new GameObject("PlayerDamageFeedback");
                go.AddComponent<PlayerDamageFeedback>();
            }
            Instance.OnHit(attackerWorldPos);
        }

        public static void TriggerShockwave(Vector3 originWorldPos)
        {
            if (Instance == null)
            {
                var go = new GameObject("PlayerDamageFeedback");
                go.AddComponent<PlayerDamageFeedback>();
            }
            Instance._lastAttackerPos = originWorldPos;
            Instance._flashAlpha = Mathf.Max(Instance._flashAlpha, 0.45f);
            Instance._shakeTimer = Mathf.Max(Instance._shakeTimer, 0.28f);
        }

        private void OnHit(Vector3 attackerWorldPos)
        {
            _lastAttackerPos = attackerWorldPos;
            _flashAlpha = 0.85f;
            _dirAlpha = 1f;
            _shakeTimer = 0.32f;
        }

        private void Update()
        {
            if (_flashAlpha > 0f)
            {
                _flashAlpha = Mathf.MoveTowards(_flashAlpha, 0f, 1.8f * Time.deltaTime);
                if (_vignette != null)
                    _vignette.color = new Color(0.75f, 0.02f, 0.02f, _flashAlpha * 0.55f);
            }

            if (_dirAlpha > 0f)
            {
                _dirAlpha = Mathf.MoveTowards(_dirAlpha, 0f, 1.15f * Time.deltaTime);
                UpdateDirectionalArrow();
            }

            // Never hijack camera rotation in VR mode (keeps 1:1 head tracking rock-solid!)
            bool isVr = VR.WebVrStereoController.Instance != null && VR.WebVrStereoController.Instance.VrEnabled;
            if (isVr)
            {
                _shakeTimer = 0f;
                _hasBaseRot = false;
                return;
            }

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                var cam = Camera.main;
                if (cam != null)
                {
                    if (!_hasBaseRot)
                    {
                        _baseCamRot = cam.transform.localRotation;
                        _hasBaseRot = true;
                    }
                    float intensity = (_shakeTimer / 0.32f) * 3.8f;
                    float rx = Random.Range(-intensity, intensity);
                    float rz = Random.Range(-intensity * 1.4f, intensity * 1.4f);
                    cam.transform.localRotation = _baseCamRot * Quaternion.Euler(rx, 0f, rz);
                }
            }
            else if (_hasBaseRot)
            {
                var cam = Camera.main;
                if (cam != null) cam.transform.localRotation = _baseCamRot;
                _hasBaseRot = false;
            }
        }

        private void LateUpdate()
        {
            if (_canvas == null) return;
            var vr = VR.WebVrStereoController.Instance;
            bool vrOn = vr != null && vr.VrEnabled;
            var cam = Camera.main;

            if (vrOn && cam != null)
            {
                // Head-locked WorldSpace Damage Overlay -> red blood vignette & directional attack chevron
                // render cleanly inside BOTH eyes, automatically adapted to VR Normal AND VR Circular (Redondo)!
                if (_canvas.renderMode != RenderMode.WorldSpace)
                {
                    _canvas.renderMode = RenderMode.WorldSpace;
                    _canvas.worldCamera = cam;
                }
                var rt = _canvas.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(1280f, 720f);

                bool circular = vr.IsCircularShape;
                float dist = circular ? 0.47f : 0.44f;
                float scale = circular ? 0.00030f : 0.00040f;
                rt.localScale = Vector3.one * scale;
                rt.position = cam.transform.position + cam.transform.forward * dist;
                rt.rotation = cam.transform.rotation;
            }
            else if (_canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _canvas.sortingOrder = 95;
            }
        }

        private void UpdateDirectionalArrow()
        {
            if (_dirPivot == null || _dirArrow == null) return;
            var cam = Camera.main;
            if (cam != null)
            {
                Vector3 toAttacker = _lastAttackerPos - cam.transform.position;
                toAttacker.y = 0f;
                Vector3 fwd = cam.transform.forward;
                fwd.y = 0f;
                if (toAttacker.sqrMagnitude > 0.01f && fwd.sqrMagnitude > 0.01f)
                {
                    float signedAngle = Vector3.SignedAngle(fwd.normalized, toAttacker.normalized, Vector3.up);
                    // Rotate indicator around screen center so 0 = top (front), +90 = right, -90 = left, 180 = behind
                    _dirPivot.localRotation = Quaternion.Euler(0f, 0f, -signedAngle);
                }
            }
            _dirArrow.color = new Color(1f, 0.08f, 0.05f, _dirAlpha);
        }

        private void BuildOverlayUI()
        {
            var canvasGo = new GameObject("DamageFeedbackCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 95;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);

            // Full-screen blood flash overlay
            var vigGo = new GameObject("BloodVignette");
            vigGo.transform.SetParent(canvasGo.transform, false);
            var vigRt = vigGo.AddComponent<RectTransform>();
            vigRt.anchorMin = Vector2.zero;
            vigRt.anchorMax = Vector2.one;
            vigRt.offsetMin = Vector2.zero;
            vigRt.offsetMax = Vector2.zero;
            _vignette = vigGo.AddComponent<Image>();
            _vignette.sprite = CreateVignetteSprite();
            _vignette.color = new Color(0.75f, 0.02f, 0.02f, 0f);
            _vignette.raycastTarget = false;

            // Directional attack indicator ring pivoted at screen center
            var pivotGo = new GameObject("DirectionPivot");
            pivotGo.transform.SetParent(canvasGo.transform, false);
            _dirPivot = pivotGo.AddComponent<RectTransform>();
            _dirPivot.anchorMin = new Vector2(0.5f, 0.5f);
            _dirPivot.anchorMax = new Vector2(0.5f, 0.5f);
            _dirPivot.sizeDelta = new Vector2(280f, 280f);

            var arrowGo = new GameObject("AttackArrow");
            arrowGo.transform.SetParent(pivotGo.transform, false);
            var arrowRt = arrowGo.AddComponent<RectTransform>();
            arrowRt.anchorMin = new Vector2(0.5f, 1f);
            arrowRt.anchorMax = new Vector2(0.5f, 1f);
            arrowRt.anchoredPosition = new Vector2(0f, -10f);
            arrowRt.sizeDelta = new Vector2(110f, 36f);
            _dirArrow = arrowGo.AddComponent<Image>();
            _dirArrow.sprite = CreateChevronSprite();
            _dirArrow.color = new Color(1f, 0.08f, 0.05f, 0f);
            _dirArrow.raycastTarget = false;
        }

        private static Sprite CreateVignetteSprite()
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            float half = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - half + 0.5f) / half;
                    float dy = (y - half + 0.5f) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((dist - 0.35f) / 0.75f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateChevronSprite()
        {
            const int w = 64, h = 32;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = Mathf.Abs((x - w * 0.5f) / (w * 0.5f)); // 0 at center, 1 at edges
                    float ny = y / (float)h; // 0 bottom, 1 top
                    // Curved red damage arc/chevron pointing UP
                    float ridge = 1f - nx * 0.85f;
                    float dist = Mathf.Abs(ny - ridge);
                    float a = Mathf.Clamp01(1f - dist * 4.5f) * (1f - nx * 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }
    }
}
