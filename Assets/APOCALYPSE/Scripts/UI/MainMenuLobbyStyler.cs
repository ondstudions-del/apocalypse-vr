using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Apocalypse.UI
{
    /// <summary>
    /// Keeps the clean original MainMenu lobby design intact (no extra box behind it),
    /// removes the overlapping Bluetooth warning box, and upgrades the Credits text for OOODAAA-STUDIONS.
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
            ApplyCleanLobby(SceneManager.GetActiveScene().name);
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene s, LoadSceneMode mode)
        {
            ApplyCleanLobby(s.name);
        }

        private void ApplyCleanLobby(string sceneName)
        {
            if (!string.Equals(sceneName, "MainMenu", System.StringComparison.OrdinalIgnoreCase))
                return;

            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (mb != null && mb.GetType().Name == "ControllerHintUI")
                    mb.enabled = false;
            }

            var menuCtrl = FindAnyObjectByType<MainMenuController>();
            if (menuCtrl == null) return;
            var canvas = menuCtrl.GetComponentInParent<Canvas>();
            if (canvas == null) return;

            foreach (var txt in canvas.GetComponentsInChildren<Text>(true))
            {
                if (txt.text == null) continue;
                if (txt.text.Contains("Bluetooth") || txt.text.Contains("Cardboard"))
                {
                    if (txt.transform.parent != null && txt.transform.parent != canvas.transform &&
                        txt.transform.parent.GetComponent<Canvas>() == null)
                        txt.transform.parent.gameObject.SetActive(false);
                    else
                        txt.gameObject.SetActive(false);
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
