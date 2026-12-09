using Apocalypse.Core;
using Apocalypse.Monsters;
using UnityEngine;
using UnityEngine.UI;

namespace Apocalypse.Player
{
    /// <summary>
    /// Displays a pulsing crimson red warning line on the HUD edge (Front, Left, or Right)
    /// whenever a live zombie approaches within warning distance, intensifying as it closes in.
    /// </summary>
    public class ZombieProximityAlert : MonoBehaviour
    {
        [SerializeField] private float warnDistance = 12f;

        private Image _topLine;
        private Image _leftLine;
        private Image _rightLine;
        private float _topAlpha;
        private float _leftAlpha;
        private float _rightAlpha;

        private void Awake()
        {
            BuildAlertBars();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureExists()
        {
            if (FindAnyObjectByType<ZombieProximityAlert>() != null) return;
            var go = new GameObject("ZombieProximityAlert");
            DontDestroyOnLoad(go);
            go.AddComponent<ZombieProximityAlert>();
        }

        private void Update()
        {
            bool playing = GameManager.Instance == null || GameManager.Instance.State == GameState.Playing;
            bool exploring = MapExplorerMode.Instance != null && MapExplorerMode.Instance.IsExploring;
            if (!playing || exploring || Camera.main == null)
            {
                SetAlphas(0f, 0f, 0f);
                return;
            }

            Transform cam = Camera.main.transform;
            Vector3 fwd = cam.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();

            float tTop = 0f, tLeft = 0f, tRight = 0f;
            var enemies = FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
            for (int i = 0; i < enemies.Length; i++)
            {
                var e = enemies[i];
                if (e == null || !e.IsAlive) continue;
                Vector3 toEnemy = e.transform.position - cam.position;
                toEnemy.y = 0f;
                float dist = toEnemy.magnitude;
                if (dist > warnDistance || dist < 0.01f) continue;

                float urgency = Mathf.Clamp01(1f - (dist / warnDistance));
                float angle = Vector3.SignedAngle(fwd, toEnemy.normalized, Vector3.up);

                if (angle < -30f) tLeft = Mathf.Max(tLeft, urgency);
                else if (angle > 30f) tRight = Mathf.Max(tRight, urgency);
                else tTop = Mathf.Max(tTop, urgency);
            }

            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.time * 10f);
            _topAlpha = Mathf.MoveTowards(_topAlpha, tTop * pulse, 4f * Time.deltaTime);
            _leftAlpha = Mathf.MoveTowards(_leftAlpha, tLeft * pulse, 4f * Time.deltaTime);
            _rightAlpha = Mathf.MoveTowards(_rightAlpha, tRight * pulse, 4f * Time.deltaTime);
            SetAlphas(_topAlpha, _leftAlpha, _rightAlpha);
        }

        private void SetAlphas(float top, float left, float right)
        {
            if (_topLine != null) _topLine.color = new Color(0.95f, 0.06f, 0.04f, top * 0.9f);
            if (_leftLine != null) _leftLine.color = new Color(0.95f, 0.06f, 0.04f, left * 0.9f);
            if (_rightLine != null) _rightLine.color = new Color(0.95f, 0.06f, 0.04f, right * 0.9f);
        }

        private void BuildAlertBars()
        {
            var canvasGo = new GameObject("ProximityAlertCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);

            _topLine = CreateEdgeBar(canvasGo.transform, "RedLine_Front",
                new Vector2(0.22f, 1f), new Vector2(0.78f, 1f), new Vector2(0f, -6f), new Vector2(0f, 10f));
            _leftLine = CreateEdgeBar(canvasGo.transform, "RedLine_Left",
                new Vector2(0f, 0.18f), new Vector2(0f, 0.82f), new Vector2(6f, 0f), new Vector2(12f, 0f));
            _rightLine = CreateEdgeBar(canvasGo.transform, "RedLine_Right",
                new Vector2(1f, 0.18f), new Vector2(1f, 0.82f), new Vector2(-6f, 0f), new Vector2(12f, 0f));
        }

        private static Image CreateEdgeBar(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = new Color(0.95f, 0.06f, 0.04f, 0f);
            img.raycastTarget = false;
            return img;
        }
    }
}
