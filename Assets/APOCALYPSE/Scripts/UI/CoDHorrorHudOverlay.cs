using Apocalypse.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Apocalypse.UI
{
    /// <summary>
    /// Modern Call of Duty Zombies tactical horror HUD overlay:
    /// - Sleek dark-glass Health Bar (blood-red gradient fill, medical cross pulse, numeric HP,
    ///   low-health heartbeat warning, emerald heal flash when life refills after a wave).
    /// - Top-center CoD Wave & 02:00 Countdown Banner with difficulty badge (FÁCIL / MEDIA / DIFÍCIL / PESADILLA).
    /// - Center cinematic wave-start & wave-cleared announcements.
    /// Auto-hides on MainMenu and MapExplorerMode.
    /// </summary>
    public class CoDHorrorHudOverlay : MonoBehaviour
    {
        private static CoDHorrorHudOverlay _instance;

        private Canvas _canvas;
        private GameObject _root;

        // Health bar elements
        private Image _hpFill;
        private Image _hpGlow;
        private Image _hpCrossH;
        private Image _hpCrossV;
        private Text _hpText;
        private Text _hpLabel;
        private float _curHp = 100f;
        private float _maxHp = 100f;
        private float _displayedHp = 100f;
        private float _healFlash;

        // Wave & Timer elements
        private Text _waveTitleText;
        private Text _waveTimerText;
        private Image _diffBadgeBg;
        private Text _diffBadgeText;

        // Center cinematic banner
        private CanvasGroup _bannerGroup;
        private Text _bannerTitle;
        private Text _bannerSub;
        private float _bannerHoldUntil;

        // Low-HP heartbeat border & full-heal flash (visible in both eyes in VR Normal & Circular!)
        private Image _statusVignette;

        private Font _font;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureExists()
        {
            if (_instance != null) return;
            var go = new GameObject("CoDHorrorHudOverlay");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<CoDHorrorHudOverlay>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildUI();
        }

        private void OnEnable()
        {
            GameEvents.PlayerHealthChanged += OnHealthChanged;
            GameEvents.PlayerHealedFull += OnPlayerHealedFull;
            GameEvents.WaveStarted += OnWaveStarted;
            GameEvents.WaveCleared += OnWaveCleared;
            GameEvents.WaveTimerUpdated += OnWaveTimerUpdated;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            GameEvents.PlayerHealthChanged -= OnHealthChanged;
            GameEvents.PlayerHealedFull -= OnPlayerHealedFull;
            GameEvents.WaveStarted -= OnWaveStarted;
            GameEvents.WaveCleared -= OnWaveCleared;
            GameEvents.WaveTimerUpdated -= OnWaveTimerUpdated;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene s, LoadSceneMode mode)
        {
            HideLegacySliderIfPresent();
        }

        private void HideLegacySliderIfPresent()
        {
            // Hide ALL legacy UI clutter (old health slider, 283 coins text, Oleada 1, pistol_basic, Teclado/ratón notice)
            foreach (var sl in FindObjectsByType<Slider>(FindObjectsSortMode.None))
            {
                if (sl.name.ToLowerInvariant().Contains("health"))
                    sl.gameObject.SetActive(false);
            }

            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (mb != null && mb.GetType().Name == "ControllerHintUI")
                    mb.gameObject.SetActive(false);
            }

            foreach (var hud in FindObjectsByType<HudController>(FindObjectsSortMode.None))
            {
                foreach (var txt in hud.GetComponentsInChildren<Text>(true))
                {
                    // Keep pause/game-over panel texts intact; hide floating top/bottom legacy HUD texts
                    string path = txt.transform.parent != null ? txt.transform.parent.name.ToLowerInvariant() : "";
                    if (path.Contains("pause") || path.Contains("gameover") || path.Contains("over") || path.Contains("button"))
                        continue;
                    txt.gameObject.SetActive(false);
                }
            }
        }

        private void OnHealthChanged(float current, float max)
        {
            _curHp = current;
            _maxHp = Mathf.Max(1f, max);
        }

        private void OnPlayerHealedFull()
        {
            _curHp = _maxHp;
            _healFlash = 1f;
        }

        private int _surgeAnnouncedWave = -1;

        private void OnWaveStarted(int wave)
        {
            _surgeAnnouncedWave = -1;
            string diff = Waves.WaveDirector.GetDifficultyLabel(wave);
            ShowBanner($"OLEADA {wave}", $"DIFICULTAD: {diff}  ·  SOBREVIVE 02:00", new Color(0.95f, 0.16f, 0.12f), 3.2f);
            UpdateWaveBadge(wave, diff);
        }

        public static void ShowPreWaveCountdown(int secondsRemaining)
        {
            if (_instance == null) return;
            Color col = secondsRemaining <= 2
                ? new Color(1f, 0.22f, 0.14f, 1f)
                : new Color(1f, 0.84f, 0.25f, 1f);
            _instance.ShowBanner($"{secondsRemaining}", "PREPÁRATE  ·  LA OLEADA 1 COMIENZA EN…", col, 0.95f);
        }

        private void OnWaveCleared(int wave)
        {
            ShowBanner($"OLEADA {wave} COMPLETADA", "VIDA RESTAURADA AL 100%  ·  PREPÁRATE…", new Color(0.28f, 0.92f, 0.45f), 3.8f);
        }

        private void OnWaveTimerUpdated(int wave, float remaining, string diffLabel)
        {
            int total = Mathf.CeilToInt(Mathf.Max(0f, remaining));
            int mins = total / 60;
            int secs = total % 60;
            if (remaining > 0.5f && remaining <= 30f && diffLabel != "PREPÁRATE" && _surgeAnnouncedWave != wave)
            {
                _surgeAnnouncedWave = wave;
                ShowBanner("¡HORDA FINAL!", "ÚLTIMOS 30 SEGUNDOS  ·  ¡VIENEN MÁS ZOMBIES!", new Color(1f, 0.2f, 0.12f), 3.0f);
            }
            if (_waveTimerText != null)
            {
                _waveTimerText.text = $"{mins:00}:{secs:00}";
                _waveTimerText.color = remaining <= 30f
                    ? new Color(1f, 0.28f, 0.20f)
                    : new Color(0.96f, 0.93f, 0.86f);
            }
            UpdateWaveBadge(wave, diffLabel);
        }

        private void UpdateWaveBadge(int wave, string diff)
        {
            if (_waveTitleText != null) _waveTitleText.text = $"OLEADA {wave}";
            if (_diffBadgeText != null) _diffBadgeText.text = diff;
            if (_diffBadgeBg != null)
            {
                _diffBadgeBg.color = wave switch
                {
                    <= 1 => new Color(0.14f, 0.48f, 0.22f, 0.92f),
                    2 => new Color(0.76f, 0.45f, 0.08f, 0.92f),
                    3 => new Color(0.76f, 0.11f, 0.09f, 0.95f),
                    _ => new Color(0.48f, 0.04f, 0.28f, 0.95f)
                };
            }
        }

        private void ShowBanner(string title, string sub, Color titleColor, float holdSec)
        {
            if (_bannerTitle != null)
            {
                _bannerTitle.text = title;
                _bannerTitle.color = titleColor;
            }
            if (_bannerSub != null) _bannerSub.text = sub;
            _bannerHoldUntil = Time.time + holdSec;
            if (_bannerGroup != null) _bannerGroup.alpha = 1f;
        }

        private void Update()
        {
            bool exploring = MapExplorerMode.Instance != null && MapExplorerMode.Instance.IsExploring;
            bool inMenu = SceneManager.GetActiveScene().name == "MainMenu";
            bool playing = !exploring && !inMenu &&
                           (GameManager.Instance == null || GameManager.Instance.State == GameState.Playing);

            if (_root != null && _root.activeSelf != playing)
                _root.SetActive(playing);
            if (!playing) return;

            // Smooth animated health bar fill
            _displayedHp = Mathf.Lerp(_displayedHp, _curHp, 10f * Time.deltaTime);
            float ratio = Mathf.Clamp01(_displayedHp / _maxHp);

            if (_hpFill != null)
            {
                _hpFill.fillAmount = ratio;
                if (_healFlash > 0f)
                {
                    _healFlash = Mathf.MoveTowards(_healFlash, 0f, 0.85f * Time.deltaTime);
                    _hpFill.color = Color.Lerp(GetHealthColor(ratio), new Color(0.25f, 0.95f, 0.48f, 1f), _healFlash);
                }
                else
                {
                    float lowPulse = ratio < 0.30f ? (0.75f + 0.25f * Mathf.Abs(Mathf.Sin(Time.time * 7.5f))) : 1f;
                    Color baseCol = GetHealthColor(ratio);
                    _hpFill.color = new Color(baseCol.r * lowPulse, baseCol.g * lowPulse, baseCol.b * lowPulse, 0.96f);
                }
            }

            if (_hpText != null)
                _hpText.text = $"{Mathf.CeilToInt(_curHp)} <color=#999>/ {Mathf.CeilToInt(_maxHp)}</color>";

            if (_hpLabel != null)
                _hpLabel.text = _healFlash > 0.1f ? "VIDA RESTAURADA" : (ratio < 0.30f ? "ESTADO CRÍTICO" : "SALUD");

            float heartPulse = ratio < 0.30f ? (1f + 0.18f * Mathf.Abs(Mathf.Sin(Time.time * 8f))) : 1f;
            if (_hpCrossH != null) _hpCrossH.transform.parent.localScale = Vector3.one * heartPulse;

            if (_hpGlow != null)
            {
                Color g = _healFlash > 0.05f
                    ? new Color(0.2f, 0.95f, 0.45f, _healFlash * 0.45f)
                    : (ratio < 0.30f ? new Color(0.95f, 0.08f, 0.06f, 0.22f + 0.18f * Mathf.Abs(Mathf.Sin(Time.time * 7f))) : new Color(0.8f, 0.1f, 0.08f, 0.08f));
                _hpGlow.color = g;
            }

            // Low-HP crimson heartbeat pulse / emerald wave-clear heal flash (visible in BOTH eyes in VR!)
            if (_statusVignette != null)
            {
                if (_healFlash > 0.01f)
                {
                    _statusVignette.color = new Color(0.15f, 0.92f, 0.42f, _healFlash * 0.32f);
                }
                else if (ratio <= 0.35f)
                {
                    float severity = Mathf.InverseLerp(0.35f, 0.05f, ratio);
                    float pulse = 0.45f + 0.55f * Mathf.Sin(Time.time * (5.5f + severity * 5f));
                    _statusVignette.color = new Color(0.75f, 0.02f, 0.02f, severity * pulse * 0.42f);
                }
                else
                {
                    _statusVignette.color = Color.clear;
                }
            }

            // Fade center round banner cleanly after hold time
            if (_bannerGroup != null && _bannerGroup.alpha > 0f && Time.time > _bannerHoldUntil)
                _bannerGroup.alpha = Mathf.MoveTowards(_bannerGroup.alpha, 0f, 1.2f * Time.deltaTime);
        }

        private void LateUpdate()
        {
            if (_canvas == null || _root == null || !_root.activeSelf) return;
            var vr = VR.WebVrStereoController.Instance;
            bool vrOn = vr != null && vr.VrEnabled;
            var cam = Camera.main;

            if (vrOn && cam != null)
            {
                // Head-locked WorldSpace VR HUD -> renders identically in BOTH eyes with ZERO split-screen cutoff!
                // Automatically adapts scale & distance for VR NORMAL vs VR CIRCULAR (Redondo)!
                if (_canvas.renderMode != RenderMode.WorldSpace)
                {
                    _canvas.renderMode = RenderMode.WorldSpace;
                    _canvas.worldCamera = cam;
                }
                var rt = _canvas.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(1280f, 720f);

                bool circular = vr.IsCircularShape;
                float dist = circular ? 0.49f : 0.46f;
                float scale = circular ? 0.000285f : 0.00038f;
                rt.localScale = Vector3.one * scale;
                rt.position = cam.transform.position + cam.transform.forward * dist;
                rt.rotation = cam.transform.rotation;
            }
            else if (_canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _canvas.sortingOrder = 60;
            }
        }

        private static Color GetHealthColor(float ratio)
        {
            if (ratio > 0.55f) return new Color(0.84f, 0.14f, 0.12f, 0.96f);
            if (ratio > 0.28f) return new Color(0.92f, 0.34f, 0.08f, 0.96f);
            return new Color(0.98f, 0.06f, 0.06f, 1f);
        }

        private void BuildUI()
        {
            var canvasGo = new GameObject("CoDHudCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 60;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);

            _root = new GameObject("HudRoot");
            _root.transform.SetParent(canvasGo.transform, false);
            var rootRt = _root.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            var whiteSprite = CreateSolidSprite();

            // 0) FULL-EYE LOW-HP HEARTBEAT & HEAL VIGNETTE (adapts to VR Normal & Circular!)
            var vigGo = new GameObject("StatusVignette");
            vigGo.transform.SetParent(_root.transform, false);
            var vigRt = vigGo.AddComponent<RectTransform>();
            vigRt.anchorMin = Vector2.zero;
            vigRt.anchorMax = Vector2.one;
            vigRt.offsetMin = Vector2.zero;
            vigRt.offsetMax = Vector2.zero;
            _statusVignette = vigGo.AddComponent<Image>();
            _statusVignette.raycastTarget = false;
            _statusVignette.color = Color.clear;
            const int vs = 64;
            var vtex = new Texture2D(vs, vs, TextureFormat.RGBA32, false);
            float vhalf = vs * 0.5f;
            for (int y = 0; y < vs; y++)
            {
                for (int x = 0; x < vs; x++)
                {
                    float dx = (x - vhalf + 0.5f) / vhalf;
                    float dy = (y - vhalf + 0.5f) / vhalf;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((d - 0.52f) / 0.58f);
                    vtex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }
            vtex.Apply();
            _statusVignette.sprite = Sprite.Create(vtex, new Rect(0, 0, vs, vs), new Vector2(0.5f, 0.5f));

            // 1) TACTICAL HORROR HEALTH PANEL (Bottom-Left)
            var hpCard = CreatePanel(_root.transform, "HealthCard", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(22f, 52f), new Vector2(320f, 68f), new Color(0.05f, 0.05f, 0.07f, 0.86f), whiteSprite);

            // Outer subtle crimson border/glow
            _hpGlow = CreatePanel(hpCard.transform, "HpAccentEdge", new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), new Vector2(4f, 0f), new Color(0.88f, 0.12f, 0.1f, 0.9f), whiteSprite).GetComponent<Image>();

            // Glowing Medical Cross Icon
            var iconHost = new GameObject("MedCross").transform;
            iconHost.SetParent(hpCard.transform, false);
            var iconRt = iconHost.gameObject.AddComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(28f, 0f);
            iconRt.sizeDelta = new Vector2(26f, 26f);

            _hpCrossH = CreatePanel(iconHost, "CrossH", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(22f, 7f), new Color(0.95f, 0.18f, 0.15f, 1f), whiteSprite).GetComponent<Image>();
            _hpCrossV = CreatePanel(iconHost, "CrossV", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(7f, 22f), new Color(0.95f, 0.18f, 0.15f, 1f), whiteSprite).GetComponent<Image>();

            _hpLabel = CreateText(hpCard.transform, "HpLabel", "SALUD", 11, TextAnchor.UpperLeft,
                new Vector2(52f, -8f), new Vector2(140f, 18f), new Color(0.75f, 0.72f, 0.68f, 1f),
                new Vector2(0f, 1f), new Vector2(0f, 1f));

            _hpText = CreateText(hpCard.transform, "HpValue", "100 / 100", 16, TextAnchor.UpperRight,
                new Vector2(-14f, -6f), new Vector2(120f, 22f), new Color(0.98f, 0.95f, 0.90f, 1f),
                new Vector2(1f, 1f), new Vector2(1f, 1f));
            _hpText.supportRichText = true;
            _hpText.fontStyle = FontStyle.Bold;

            // Health bar track + smooth filled bar + tactical segment dividers
            var track = CreatePanel(hpCard.transform, "HpTrack", new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(52f, 14f), new Vector2(-14f, 32f), new Color(0.14f, 0.08f, 0.08f, 0.95f), whiteSprite);
            var trackRt = track.GetComponent<RectTransform>();
            trackRt.offsetMin = new Vector2(52f, 14f);
            trackRt.offsetMax = new Vector2(-14f, 32f);

            var fillGo = new GameObject("HpFill");
            fillGo.transform.SetParent(track.transform, false);
            var fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            _hpFill = fillGo.AddComponent<Image>();
            _hpFill.sprite = whiteSprite;
            _hpFill.type = Image.Type.Filled;
            _hpFill.fillMethod = Image.FillMethod.Horizontal;
            _hpFill.fillAmount = 1f;
            _hpFill.color = new Color(0.86f, 0.14f, 0.12f, 0.96f);
            _hpFill.raycastTarget = false;

            // Tactical tick marks across the bar
            for (int t = 1; t < 5; t++)
            {
                float xFrac = t / 5f;
                var tick = new GameObject($"Tick_{t}");
                tick.transform.SetParent(track.transform, false);
                var tr = tick.AddComponent<RectTransform>();
                tr.anchorMin = new Vector2(xFrac, 0f);
                tr.anchorMax = new Vector2(xFrac, 1f);
                tr.sizeDelta = new Vector2(2f, 0f);
                var ti = tick.AddComponent<Image>();
                ti.color = new Color(0.04f, 0.04f, 0.05f, 0.55f);
                ti.raycastTarget = false;
            }

            // 2) TOP-CENTER COD ZOMBIES WAVE & 02:00 TIMER BANNER
            var waveCard = CreatePanel(_root.transform, "WaveBanner", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -14f), new Vector2(360f, 56f), new Color(0.05f, 0.05f, 0.07f, 0.85f), whiteSprite);
            var wcRt = waveCard.GetComponent<RectTransform>();
            wcRt.pivot = new Vector2(0.5f, 1f);

            // Bottom crimson accent line under wave card
            var accent = CreatePanel(waveCard.transform, "WaveAccent", new Vector2(0f, 0f), new Vector2(1f, 0f),
                Vector2.zero, new Vector2(0f, 3f), new Color(0.84f, 0.14f, 0.11f, 0.95f), whiteSprite);
            accent.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

            _waveTitleText = CreateText(waveCard.transform, "WaveTitle", "OLEADA 1", 20, TextAnchor.MiddleLeft,
                new Vector2(16f, 2f), new Vector2(140f, 36f), new Color(0.95f, 0.18f, 0.14f, 1f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            _waveTitleText.fontStyle = FontStyle.Bold;

            var badgeGo = CreatePanel(waveCard.transform, "DiffBadge", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(6f, 2f), new Vector2(88f, 24f), new Color(0.14f, 0.48f, 0.22f, 0.92f), whiteSprite);
            badgeGo.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            _diffBadgeBg = badgeGo.GetComponent<Image>();
            _diffBadgeText = CreateText(badgeGo.transform, "DiffText", "FÁCIL", 12, TextAnchor.MiddleCenter,
                Vector2.zero, new Vector2(86f, 22f), Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _diffBadgeText.fontStyle = FontStyle.Bold;

            _waveTimerText = CreateText(waveCard.transform, "WaveTimer", "02:00", 22, TextAnchor.MiddleRight,
                new Vector2(-16f, 2f), new Vector2(96f, 36f), new Color(0.96f, 0.93f, 0.86f, 1f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
            _waveTimerText.fontStyle = FontStyle.Bold;

            // 3) CENTER CINEMATIC WAVE ANNOUNCEMENT
            var bannerGo = new GameObject("CenterAnnouncement");
            bannerGo.transform.SetParent(_root.transform, false);
            var bRt = bannerGo.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0.72f);
            bRt.anchorMax = new Vector2(0.5f, 0.72f);
            bRt.sizeDelta = new Vector2(680f, 96f);
            _bannerGroup = bannerGo.AddComponent<CanvasGroup>();
            _bannerGroup.alpha = 0f;
            _bannerGroup.blocksRaycasts = false;

            _bannerTitle = CreateText(bannerGo.transform, "BannerTitle", "OLEADA 1", 40, TextAnchor.MiddleCenter,
                new Vector2(0f, 16f), new Vector2(640f, 52f), new Color(0.95f, 0.16f, 0.12f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _bannerTitle.fontStyle = FontStyle.Bold;

            _bannerSub = CreateText(bannerGo.transform, "BannerSub", "DIFICULTAD: FÁCIL · SOBREVIVE 02:00", 16, TextAnchor.MiddleCenter,
                new Vector2(0f, -24f), new Vector2(640f, 28f), new Color(0.92f, 0.89f, 0.82f, 0.95f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

            // 4) BOTTOM-RIGHT INFINITE AMMO TACTICAL PILL
            var ammoCard = CreatePanel(_root.transform, "AmmoCard", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-22f, 52f), new Vector2(150f, 52f), new Color(0.05f, 0.05f, 0.07f, 0.84f), whiteSprite);
            ammoCard.GetComponent<RectTransform>().pivot = new Vector2(1f, 0f);
            var ammoEdge = CreatePanel(ammoCard.transform, "AmmoEdge", new Vector2(1f, 0f), new Vector2(1f, 1f),
                Vector2.zero, new Vector2(4f, 0f), new Color(0.88f, 0.68f, 0.18f, 0.9f), whiteSprite);
            ammoEdge.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);

            CreateText(ammoCard.transform, "AmmoLabel", "MUNICIÓN", 10, TextAnchor.MiddleLeft,
                new Vector2(14f, 0f), new Vector2(78f, 22f), new Color(0.75f, 0.72f, 0.66f, 0.95f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            var infText = CreateText(ammoCard.transform, "AmmoInfinity", "∞", 30, TextAnchor.MiddleRight,
                new Vector2(-16f, 1f), new Vector2(54f, 40f), new Color(0.98f, 0.84f, 0.35f, 1f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
            infText.fontStyle = FontStyle.Bold;
        }

        private GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta, Color color, Sprite sprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        private Text CreateText(Transform parent, string name, string content, int fontSize, TextAnchor align,
            Vector2 anchoredPos, Vector2 sizeDelta, Color color, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var txt = go.AddComponent<Text>();
            txt.font = _font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            txt.raycastTarget = false;
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return txt;
        }

        private static Sprite CreateSolidSprite()
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var cols = new Color[16];
            for (int i = 0; i < 16; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
        }
    }
}
