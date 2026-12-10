using Apocalypse.VR;
using UnityEngine;
using UnityEngine.UI;

namespace Apocalypse.UI
{
    /// <summary>
    /// Cinematic "OOODAAA-STUDIONS" intro splash screen (Unity Studios style) shown once on app launch.
    /// Automatically renders centered in BOTH eyes in VR (Normal & Circular) and full-screen on WebGL.
    /// </summary>
    public class StudioIntroOverlay : MonoBehaviour
    {
        private static bool _hasPlayed;

        private Canvas _canvas;
        private CanvasGroup _rootGroup;
        private RectTransform _logoGroup;
        private CanvasGroup _presentsGroup;
        private float _elapsed;
        private const float TotalDuration = 3.4f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void LaunchIntro()
        {
            if (_hasPlayed) return;
            _hasPlayed = true;
            var go = new GameObject("StudioIntroOverlay");
            DontDestroyOnLoad(go);
            go.AddComponent<StudioIntroOverlay>();
        }

        private void Awake()
        {
            BuildIntroUi();
        }

        private int _warmupFrames;

        private void Update()
        {
            // Skip initial Android boot/load frame spikes so the intro is ALWAYS seen in full!
            if (_warmupFrames < 3)
            {
                _warmupFrames++;
                return;
            }

            _elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            // Allow tap/key to skip after 1.0s
            if (_elapsed > 1.0f)
            {
                var touch = UnityEngine.InputSystem.Touchscreen.current;
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if ((touch != null && touch.primaryTouch.press.wasPressedThisFrame) ||
                    (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)))
                {
                    _elapsed = TotalDuration;
                }
            }

            // Smooth cinematic fade-in (0..0.7s), hold with subtle zoom (0.7..2.6s), fade-out (2.6..3.4s)
            float alpha;
            if (_elapsed < 0.7f)
                alpha = Mathf.SmoothStep(0f, 1f, _elapsed / 0.7f);
            else if (_elapsed < 2.6f)
                alpha = 1f;
            else
                alpha = Mathf.SmoothStep(1f, 0f, (_elapsed - 2.6f) / 0.8f);

            if (_rootGroup != null) _rootGroup.alpha = alpha;

            if (_logoGroup != null)
            {
                float s = Mathf.Lerp(0.92f, 1.04f, Mathf.Clamp01(_elapsed / TotalDuration));
                _logoGroup.localScale = Vector3.one * s;
            }

            if (_presentsGroup != null)
            {
                _presentsGroup.alpha = Mathf.Clamp01((_elapsed - 0.85f) / 0.6f);
            }

            if (_elapsed >= TotalDuration)
                Destroy(gameObject);
        }

        private void LateUpdate()
        {
            if (_canvas == null) return;
            var vr = WebVrStereoController.Instance;
            bool vrOn = vr != null && vr.VrEnabled;
            var cam = Camera.main;

            if (vrOn && cam != null)
            {
                if (_canvas.renderMode != RenderMode.WorldSpace)
                {
                    _canvas.renderMode = RenderMode.WorldSpace;
                    _canvas.worldCamera = cam;
                }
                var rt = _canvas.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(1280f, 720f);
                bool circular = vr.IsCircularShape;
                float dist = circular ? 1.65f : 1.50f;
                float scale = circular ? 0.00105f : 0.00135f;
                rt.localScale = Vector3.one * scale;
                rt.position = cam.transform.position + cam.transform.forward * dist;
                rt.rotation = cam.transform.rotation;
            }
            else if (_canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _canvas.sortingOrder = 500;
            }
        }

        private void BuildIntroUi()
        {
            var go = new GameObject("StudioIntroCanvas");
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 500;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);

            _rootGroup = go.AddComponent<CanvasGroup>();
            _rootGroup.alpha = 0f;

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Full obsidian-black backdrop
            var bg = new GameObject("Bg");
            bg.transform.SetParent(go.transform, false);
            var bgrt = bg.AddComponent<RectTransform>();
            bgrt.anchorMin = Vector2.zero;
            bgrt.anchorMax = Vector2.one;
            bgrt.offsetMin = Vector2.zero;
            bgrt.offsetMax = Vector2.zero;
            bg.AddComponent<Image>().color = new Color(0.02f, 0.02f, 0.03f, 1f);

            // Center animated logo container
            var center = new GameObject("LogoGroup");
            center.transform.SetParent(bg.transform, false);
            _logoGroup = center.AddComponent<RectTransform>();
            _logoGroup.anchorMin = new Vector2(0.5f, 0.5f);
            _logoGroup.anchorMax = new Vector2(0.5f, 0.5f);
            _logoGroup.sizeDelta = new Vector2(900f, 300f);

            // Geometric studio emblem (stylized crimson/silver diamond badge)
            var emblemOuter = new GameObject("EmblemOuter");
            emblemOuter.transform.SetParent(center.transform, false);
            var eort = emblemOuter.AddComponent<RectTransform>();
            eort.anchorMin = new Vector2(0.5f, 0.5f);
            eort.anchorMax = new Vector2(0.5f, 0.5f);
            eort.anchoredPosition = new Vector2(0f, 78f);
            eort.sizeDelta = new Vector2(64f, 64f);
            eort.localRotation = Quaternion.Euler(0f, 0f, 45f);
            emblemOuter.AddComponent<Image>().color = new Color(0.88f, 0.14f, 0.12f, 1f);

            var emblemInner = new GameObject("EmblemInner");
            emblemInner.transform.SetParent(emblemOuter.transform, false);
            var eirt = emblemInner.AddComponent<RectTransform>();
            eirt.anchorMin = new Vector2(0.5f, 0.5f);
            eirt.anchorMax = new Vector2(0.5f, 0.5f);
            eirt.sizeDelta = new Vector2(36f, 36f);
            emblemInner.AddComponent<Image>().color = new Color(0.04f, 0.04f, 0.06f, 1f);

            // Top thin accent bar
            CreateBar(center.transform, new Vector2(0f, 18f), new Vector2(460f, 3f), new Color(0.88f, 0.14f, 0.12f, 0.9f));

            // Studio Title: OOODAAA-STUDIONS
            CreateText(center.transform, "StudioTitle", "OOODAAA-STUDIONS", font, 52, FontStyle.Bold,
                new Color(0.96f, 0.95f, 0.92f, 1f), new Vector2(0f, -24f), new Vector2(880f, 72f));

            // Bottom thin accent bar
            CreateBar(center.transform, new Vector2(0f, -64f), new Vector2(320f, 2f), new Color(0.85f, 0.85f, 0.88f, 0.35f));

            // Subtitle: PRESENTS · APOCALYPSE VR
            var subGo = new GameObject("Presents");
            subGo.transform.SetParent(center.transform, false);
            var srt = subGo.AddComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.5f, 0.5f);
            srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(0f, -104f);
            srt.sizeDelta = new Vector2(680f, 36f);
            _presentsGroup = subGo.AddComponent<CanvasGroup>();
            _presentsGroup.alpha = 0f;
            var st = subGo.AddComponent<Text>();
            st.font = font;
            st.fontSize = 18;
            st.fontStyle = FontStyle.Bold;
            st.alignment = TextAnchor.MiddleCenter;
            st.color = new Color(0.92f, 0.24f, 0.18f, 0.95f);
            st.text = "PRESENTA  ·  APOCALYPSE VR";
        }

        private static void CreateBar(Transform parent, Vector2 pos, Vector2 size, Color col)
        {
            var go = new GameObject("Bar");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.AddComponent<Image>().color = col;
        }

        private static void CreateText(Transform parent, string name, string text, Font font, int size,
            FontStyle style, Color col, Vector2 pos, Vector2 dims)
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
            t.color = col;
            t.alignment = TextAnchor.MiddleCenter;
            t.text = text;
        }
    }
}
