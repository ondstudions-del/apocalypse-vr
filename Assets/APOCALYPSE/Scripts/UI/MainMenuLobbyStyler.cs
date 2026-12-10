using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Apocalypse.UI
{
    /// <summary>
    /// Tasteful, atmospheric post-apocalyptic Lobby & Credits styling:
    /// - Blends seamlessly with the warm dusty sunset city backdrop (soft translucent smoky-umber frame,
    ///   warm ember-amber accent hairlines, generous breathing room, zero cramped black box!).
    /// - Permanently removes the overlapping ControllerHintUI Bluetooth banner.
    /// - Upgrades the Credits panel with full OOODAAA-STUDIONS credits.
    /// </summary>
    public class MainMenuLobbyStyler : MonoBehaviour
    {
        private static MainMenuLobbyStyler _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("MainMenuLobbyStyler");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<MainMenuLobbyStyler>();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            StyleIfMainMenu(SceneManager.GetActiveScene().name);
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene s, LoadSceneMode mode)
        {
            StyleIfMainMenu(s.name);
        }

        private void StyleIfMainMenu(string sceneName)
        {
            if (!string.Equals(sceneName, "MainMenu", System.StringComparison.OrdinalIgnoreCase))
                return;

            // 1) Permanently disable ControllerHintUI so the Bluetooth box NEVER overlaps menu buttons!
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (mb != null && mb.GetType().Name == "ControllerHintUI")
                    mb.gameObject.SetActive(false);
            }

            var menuCtrl = FindAnyObjectByType<MainMenuController>();
            if (menuCtrl == null) return;

            var canvas = menuCtrl.GetComponentInParent<Canvas>();
            if (canvas == null) return;

            // 2) Wide, soft atmospheric smoky-umber backdrop that harmonizes with the dusty sunset ruins
            if (canvas.transform.Find("LobbyGlassCard") == null)
            {
                var card = new GameObject("LobbyGlassCard");
                card.transform.SetParent(canvas.transform, false);
                card.transform.SetAsFirstSibling();
                var crt = card.AddComponent<RectTransform>();
                crt.anchorMin = new Vector2(0.5f, 0.5f);
                crt.anchorMax = new Vector2(0.5f, 0.5f);
                crt.anchoredPosition = new Vector2(0f, -18f);
                crt.sizeDelta = new Vector2(600f, 590f);
                var cimg = card.AddComponent<Image>();
                cimg.color = new Color(0.09f, 0.07f, 0.06f, 0.54f);
                cimg.raycastTarget = false;

                // Subtle warm ember-amber top hairline
                var topBar = new GameObject("TopAccent");
                topBar.transform.SetParent(card.transform, false);
                var trt = topBar.AddComponent<RectTransform>();
                trt.anchorMin = new Vector2(0.08f, 1f);
                trt.anchorMax = new Vector2(0.92f, 1f);
                trt.pivot = new Vector2(0.5f, 1f);
                trt.sizeDelta = new Vector2(0f, 3f);
                topBar.AddComponent<Image>().color = new Color(0.86f, 0.36f, 0.18f, 0.85f);

                // Subtle warm ember bottom hairline
                var botBar = new GameObject("BotAccent");
                botBar.transform.SetParent(card.transform, false);
                var brt = botBar.AddComponent<RectTransform>();
                brt.anchorMin = new Vector2(0.18f, 0f);
                brt.anchorMax = new Vector2(0.82f, 0f);
                brt.pivot = new Vector2(0.5f, 0f);
                brt.sizeDelta = new Vector2(0f, 2f);
                botBar.AddComponent<Image>().color = new Color(0.86f, 0.36f, 0.18f, 0.45f);
            }

            // 3) Harmonized warm-charcoal & ember buttons
            foreach (var btn in canvas.GetComponentsInChildren<Button>(true))
            {
                var img = btn.GetComponent<Image>();
                var lbl = btn.GetComponentInChildren<Text>(true);
                if (img == null || lbl == null) continue;

                string t = (lbl.text ?? "").Trim().ToUpperInvariant();
                if (t == "JUGAR")
                {
                    img.color = new Color(0.76f, 0.18f, 0.12f, 0.92f);
                    lbl.color = new Color(1f, 0.96f, 0.92f, 1f);
                    lbl.fontStyle = FontStyle.Bold;
                }
                else if (t == "MAPA" || t == "DIFICULTAD" || t == "ESTADÍSTICAS" || t == "ESTADISTICAS" || t == "CRÉDITOS" || t == "CREDITOS")
                {
                    img.color = new Color(0.14f, 0.11f, 0.10f, 0.78f);
                    lbl.color = new Color(0.94f, 0.89f, 0.82f, 1f);
                    lbl.fontStyle = FontStyle.Bold;
                }
            }

            foreach (var txt in canvas.GetComponentsInChildren<Text>(true))
            {
                if (txt.text == null) continue;
                if (txt.text.Contains("DESARROLLADO POR OND-S"))
                {
                    txt.text = "OOODAAA-STUDIONS  ·  OND-S";
                    txt.color = new Color(0.90f, 0.76f, 0.62f, 0.95f);
                    txt.fontStyle = FontStyle.Bold;
                }
                else if (txt.text.Contains("Bluetooth") || txt.text.Contains("Cardboard"))
                {
                    txt.transform.parent.gameObject.SetActive(false);
                }
                else if (txt.transform.parent != null && txt.transform.parent.name.ToLowerInvariant().Contains("credit"))
                {
                    if (!txt.text.ToUpperInvariant().Contains("CERRAR") && txt.text.Length > 10)
                    {
                        txt.supportRichText = true;
                        txt.alignment = TextAnchor.MiddleCenter;
                        txt.fontSize = 18;
                        txt.color = new Color(0.95f, 0.92f, 0.88f, 1f);
                        txt.text =
                            "<color=#E85D3F><b>APOCALYPSE VR</b></color>\n\n" +
                            "<b>ESTUDIO DE DESARROLLO</b>\nOOODAAA-STUDIONS (OND-S)\n\n" +
                            "<b>DIRECCIÓN, DISEÑO Y PROGRAMACIÓN</b>\nOOODAAA-STUDIONS\n\n" +
                            "<b>TECNOLOGÍA VR & MULTIPLATAFORMA</b>\nAndroid VR Estereoscópico (Normal & Circular)\nWebGL · Transmisión QR en Tiempo Real\n\n" +
                            "<b>AUDIO Y AMBIENTACIÓN</b>\nBanda Sonora Original de Terror & Audio 3D\n\n" +
                            "<color=#C9B8A6>© 2026 OOODAAA-STUDIONS · Todos los derechos reservados</color>";
                    }
                }
            }
        }
    }
}
