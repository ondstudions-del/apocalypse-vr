using Apocalypse.Core;
using Apocalypse.VR;
using UnityEngine;
using UnityEngine.UI;

namespace Apocalypse.UI
{
    /// <summary>
    /// Displays a clean, dramatic Game Over menu ("HAS MUERTO — FIN DE LA PARTIDA")
    /// whenever the player dies. In VR mode it renders in WorldSpace directly in front
    /// of the player so it appears perfectly centered in BOTH eyes (Left & Right).
    /// Supports both Tap/Click and VR Gaze-to-Click (look at a button for 1.2s).
    /// </summary>
    public class VrGameOverOverlay : MonoBehaviour
    {
        private static VrGameOverOverlay _instance;

        private Canvas _canvas;
        private GameObject _panel;
        private Text _statsText;
        private Button _retryBtn;
        private Button _menuBtn;
        private Image _retryFill;
        private Image _menuFill;
        private bool _visible;
        private float _gazeTimer;
        private Button _gazedBtn;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("VrGameOverOverlay");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<VrGameOverOverlay>();
        }

        private void OnEnable()
        {
            GameEvents.PlayerDied += ShowGameOver;
            GameEvents.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.PlayerDied -= ShowGameOver;
            GameEvents.StateChanged -= OnStateChanged;
        }

        private void OnStateChanged(GameState prev, GameState next)
        {
            if (next == GameState.GameOver)
                ShowGameOver();
            else if (next == GameState.Playing || next == GameState.MainMenu)
                Hide();
        }

        private void ShowGameOver()
        {
            if (_canvas == null) BuildUi();
            _visible = true;
            _gazeTimer = 0f;
            _gazedBtn = null;

            // Populate run stats
            var gm = GameManager.Instance;
            int wave = gm != null ? Mathf.Max(1, gm.CurrentWave) : 1;
            int kills = gm != null ? gm.SessionKills : 0;
            float secs = gm != null ? gm.GetSurviveTime() : 0f;
            int mins = Mathf.FloorToInt(secs / 60f);
            int remS = Mathf.FloorToInt(secs % 60f);

            if (_statsText != null)
            {
                _statsText.text =
                    $"OLEADA ALCANZADA:  <b>{wave}</b>\n" +
                    $"ZOMBIES ELIMINADOS:  <b>{kills}</b>\n" +
                    $"TIEMPO SOBREVIVIDO:  <b>{mins:00}:{remS:00}</b>";
            }

            // Unlock cursor on PC/WebGL so user can click buttons
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            PositionCanvasForCurrentMode();
            _canvas.gameObject.SetActive(true);
        }

        private void Hide()
        {
            _visible = false;
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        private void PositionCanvasForCurrentMode()
        {
            if (_canvas == null) return;
            bool vr = WebVrStereoController.Instance != null && WebVrStereoController.Instance.VrEnabled;
            var cam = Camera.main;

            if (vr && cam != null)
            {
                // WorldSpace placed directly in front of player's eyes -> 100% centered in BOTH stereo eyes!
                _canvas.renderMode = RenderMode.WorldSpace;
                _canvas.worldCamera = cam;
                var rt = _canvas.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(720f, 480f);
                rt.localScale = Vector3.one * 0.0022f;

                Vector3 fwd = cam.transform.forward;
                fwd.y = Mathf.Clamp(fwd.y, -0.25f, 0.25f);
                if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
                fwd.Normalize();

                rt.position = cam.transform.position + fwd * 2.25f;
                rt.rotation = Quaternion.LookRotation(fwd, Vector3.up);
            }
            else
            {
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _canvas.sortingOrder = 320;
            }
        }

        private void Update()
        {
            if (!_visible || _canvas == null) return;

            // Keep VR Game Over menu gently in front of the user if they turn their head,
            // and allow VR Gaze-to-Click on REINTENTAR / MENÚ PRINCIPAL!
            bool vr = WebVrStereoController.Instance != null && WebVrStereoController.Instance.VrEnabled;
            if (!vr) return;

            var cam = Camera.main;
            if (cam == null) return;

            // Raycast from center of gaze against the two WorldSpace buttons
            Button hitBtn = CheckGazeButton(cam, _retryBtn) ?? CheckGazeButton(cam, _menuBtn);
            if (hitBtn != null)
            {
                if (_gazedBtn == hitBtn)
                {
                    _gazeTimer += Time.unscaledDeltaTime;
                }
                else
                {
                    _gazedBtn = hitBtn;
                    _gazeTimer = 0f;
                }

                float pct = Mathf.Clamp01(_gazeTimer / 1.25f);
                if (_retryFill != null) _retryFill.fillAmount = hitBtn == _retryBtn ? pct : 0f;
                if (_menuFill != null) _menuFill.fillAmount = hitBtn == _menuBtn ? pct : 0f;

                // Instant trigger on tap OR after 1.25s gaze!
                var touch = UnityEngine.InputSystem.Touchscreen.current;
                bool tapped = touch != null && touch.primaryTouch.press.wasPressedThisFrame;
                if (_gazeTimer >= 1.25f || tapped)
                {
                    _gazeTimer = 0f;
                    hitBtn.onClick.Invoke();
                }
            }
            else
            {
                _gazedBtn = null;
                _gazeTimer = 0f;
                if (_retryFill != null) _retryFill.fillAmount = 0f;
                if (_menuFill != null) _menuFill.fillAmount = 0f;
            }
        }

        private static Button CheckGazeButton(Camera cam, Button btn)
        {
            if (btn == null || !btn.gameObject.activeInHierarchy) return null;
            var rt = btn.GetComponent<RectTransform>();
            var plane = new Plane(-rt.forward, rt.position);
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            if (!plane.Raycast(ray, out float enter) || enter <= 0f || enter > 6f) return null;
            Vector3 local = rt.InverseTransformPoint(ray.GetPoint(enter));
            return rt.rect.Contains(new Vector2(local.x, local.y)) ? btn : null;
        }

        private void BuildUi()
        {
            var go = new GameObject("GameOverCanvas");
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 320;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            go.AddComponent<GraphicRaycaster>();

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            _panel = new GameObject("Card");
            _panel.transform.SetParent(go.transform, false);
            var prt = _panel.AddComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0.5f);
            prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = new Vector2(640f, 430f);
            var pbg = _panel.AddComponent<Image>();
            pbg.color = new Color(0.05f, 0.02f, 0.03f, 0.94f);

            // Top red border bar
            var bar = new GameObject("RedTopBar");
            bar.transform.SetParent(_panel.transform, false);
            var brt = bar.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 1f);
            brt.anchorMax = new Vector2(1f, 1f);
            brt.pivot = new Vector2(0.5f, 1f);
            brt.sizeDelta = new Vector2(0f, 8f);
            bar.AddComponent<Image>().color = new Color(0.88f, 0.10f, 0.08f, 1f);

            // Title: HAS MUERTO
            CreateText(_panel.transform, "Title", "HAS MUERTO", font, 54, FontStyle.Bold,
                new Color(0.96f, 0.16f, 0.12f, 1f), new Vector2(0f, 145f), new Vector2(600f, 70f));

            // Subtitle
            CreateText(_panel.transform, "Sub", "FIN DE LA PARTIDA — LA HORDA TE ALCANZÓ", font, 17, FontStyle.Bold,
                new Color(0.85f, 0.80f, 0.76f, 0.9f), new Vector2(0f, 92f), new Vector2(600f, 34f));

            // Stats
            _statsText = CreateText(_panel.transform, "Stats", "", font, 23, FontStyle.Normal,
                new Color(0.96f, 0.94f, 0.90f, 1f), new Vector2(0f, 8f), new Vector2(560f, 120f));
            _statsText.supportRichText = true;

            // Buttons
            (_retryBtn, _retryFill) = CreateActionButton(_panel.transform, "BtnRetry", "REINTENTAR",
                new Vector2(-148f, -125f), new Vector2(260f, 64f),
                new Color(0.75f, 0.12f, 0.10f, 1f), font, OnRetry);

            (_menuBtn, _menuFill) = CreateActionButton(_panel.transform, "BtnMenu", "MENÚ PRINCIPAL",
                new Vector2(148f, -125f), new Vector2(260f, 64f),
                new Color(0.18f, 0.19f, 0.24f, 1f), font, OnMainMenu);

            CreateText(_panel.transform, "Hint", "En VR: mira un botón 1 segundo o toca la pantalla", font, 14,
                FontStyle.Normal, new Color(0.72f, 0.72f, 0.76f, 0.85f), new Vector2(0f, -182f), new Vector2(580f, 28f));

            go.SetActive(false);
        }

        private static Text CreateText(Transform parent, string name, string text, Font font, int size,
            FontStyle style, Color color, Vector2 pos, Vector2 dims)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = dims;
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.text = text;
            return t;
        }

        private static (Button, Image) CreateActionButton(Transform parent, string name, string label,
            Vector2 pos, Vector2 size, Color bgColor, Font font, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);

            // Gaze progress fill bar at bottom of button
            var fillGo = new GameObject("GazeFill");
            fillGo.transform.SetParent(go.transform, false);
            var frt = fillGo.AddComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(1f, 0.14f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            var fill = fillGo.AddComponent<Image>();
            fill.color = new Color(1f, 0.88f, 0.25f, 1f);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0f;

            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(go.transform, false);
            var trt = txtGo.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var t = txtGo.AddComponent<Text>();
            t.font = font;
            t.fontSize = 22;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white;
            t.text = label;

            return (btn, fill);
        }

        private void OnRetry()
        {
            Hide();
            if (GameManager.Instance != null)
                GameManager.Instance.RestartRun();
            else
                UnityEngine.SceneManagement.SceneManager.LoadScene("City");
        }

        private void OnMainMenu()
        {
            Hide();
            if (GameManager.Instance != null)
                GameManager.Instance.ReturnToMainMenu();
            else
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }
    }
}
