using Apocalypse.Core;
using Apocalypse.SaveSystem;
using UnityEngine;
using UnityEngine.UI;

namespace Apocalypse.UI
{
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private Text coinsLabel;
        [SerializeField] private Text statsLabel;
        [SerializeField] private Text difficultyLabel;
        [SerializeField] private Text mapLabel;
        [SerializeField] private GameObject creditsPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject statsPanel;
        [SerializeField] private GameObject controllerWarning;

        private MapId _map = MapId.City;
        private DifficultyId _difficulty = DifficultyId.Normal;

        private void Start()
        {
            RefreshLabels();
            if (creditsPanel) creditsPanel.SetActive(false);
            if (settingsPanel) settingsPanel.SetActive(false);
            if (statsPanel) statsPanel.SetActive(false);
            UpdateControllerWarning();
        }

        private void Update()
        {
            // Poll lightly for gamepad presence on menu
            if (Time.frameCount % 30 == 0) UpdateControllerWarning();

            // WebGL / teclado: Enter o Espacio inician si el clic UI falla.
            if (Time.unscaledTime < 0.5f) return;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                OnPlay();
        }

        public void OnPlay()
        {
            EnsureGameManager();
            if (GameManager.Instance == null)
            {
                // Último recurso WebGL: cargar City directo si el bootstrap falló.
                UnityEngine.SceneManagement.SceneManager.LoadScene("City");
                return;
            }
            GameManager.Instance.SelectMap(_map);
            GameManager.Instance.SelectDifficulty(_difficulty);
            GameManager.Instance.StartNewRun();
        }

        private static void EnsureGameManager()
        {
            if (GameManager.Instance != null) return;
            var go = new GameObject("GameManager");
            go.AddComponent<GameManager>();
            if (FindAnyObjectByType<SaveService>() == null)
            {
                var save = new GameObject("SaveService");
                save.AddComponent<SaveService>();
            }
        }

        public void OnCycleMap()
        {
            _map = (MapId)(((int)_map + 1) % 3);
            RefreshLabels();
        }

        public void OnCycleDifficulty()
        {
            _difficulty = (DifficultyId)(((int)_difficulty + 1) % 3);
            RefreshLabels();
        }

        public void OnToggleCredits(bool show)
        {
            if (creditsPanel) creditsPanel.SetActive(show);
        }

        public void OnToggleSettings(bool show)
        {
            if (settingsPanel) settingsPanel.SetActive(show);
        }

        public void OnToggleStats(bool show)
        {
            if (statsPanel) statsPanel.SetActive(show);
            RefreshLabels();
        }

        public void OnQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
            // Web cannot quit; ignore
#else
            Application.Quit();
#endif
        }

        private void RefreshLabels()
        {
            if (mapLabel != null)
            {
                mapLabel.text = _map switch
                {
                    MapId.Hospital => "Hospital del Horror",
                    MapId.Subway => "Metro Subterráneo",
                    _ => "Ciudad Devastada"
                };
            }

            if (difficultyLabel != null)
            {
                difficultyLabel.text = _difficulty switch
                {
                    DifficultyId.Easy => "Fácil",
                    DifficultyId.Hard => "Difícil",
                    _ => "Normal"
                };
            }

            var save = SaveService.Instance != null ? SaveService.Instance.Data : null;
            if (coinsLabel != null)
                coinsLabel.text = save != null ? save.Coins.ToString() : "0";

            if (statsLabel != null && save != null)
            {
                statsLabel.text =
                    $"Mayor oleada: {save.HighestWaveOverall}\n" +
                    $"Eliminaciones: {save.TotalKills}\n" +
                    $"Jefes: {save.TotalBossKills}\n" +
                    $"Tiempo total: {save.TotalSurviveTime:0}s\n" +
                    $"Monedas ganadas: {save.TotalCoinsEarned}";
            }
        }

        private void UpdateControllerWarning()
        {
            bool hasPad = UnityEngine.InputSystem.Gamepad.current != null;
            if (controllerWarning != null)
            {
#if UNITY_ANDROID || UNITY_IOS
                controllerWarning.SetActive(!hasPad);
#else
                controllerWarning.SetActive(false);
#endif
            }
        }
    }
}
