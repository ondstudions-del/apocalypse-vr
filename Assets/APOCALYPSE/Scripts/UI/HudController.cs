using Apocalypse.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Apocalypse.UI
{
    public class HudController : MonoBehaviour
    {
        [SerializeField] private Slider healthBar;
        [SerializeField] private Text healthText;
        [SerializeField] private Text ammoText;
        [SerializeField] private Text weaponText;
        [SerializeField] private Text waveText;
        [SerializeField] private Text coinsText;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private Text gameOverStatsText;

        private void OnEnable()
        {
            GameEvents.PlayerHealthChanged += OnHealth;
            GameEvents.AmmoChanged += OnAmmo;
            GameEvents.WeaponChanged += OnWeapon;
            GameEvents.WaveStarted += OnWave;
            GameEvents.CoinsChanged += OnCoins;
            GameEvents.StateChanged += OnState;
            GameEvents.PlayerDied += OnDied;
        }

        private void OnDisable()
        {
            GameEvents.PlayerHealthChanged -= OnHealth;
            GameEvents.AmmoChanged -= OnAmmo;
            GameEvents.WeaponChanged -= OnWeapon;
            GameEvents.WaveStarted -= OnWave;
            GameEvents.CoinsChanged -= OnCoins;
            GameEvents.StateChanged -= OnState;
            GameEvents.PlayerDied -= OnDied;
        }

        private void OnHealth(float current, float max)
        {
            if (healthBar != null)
            {
                healthBar.maxValue = max;
                healthBar.value = current;
            }
            if (healthText != null)
                healthText.text = $"{Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
        }

        private void OnAmmo(int mag, int reserve)
        {
            if (ammoText != null) ammoText.text = "∞";
        }

        private void OnWeapon(string id)
        {
            if (weaponText != null) weaponText.text = id;
        }

        private void OnWave(int wave)
        {
            if (waveText != null) waveText.text = $"Oleada {wave}";
        }

        private void OnCoins(int coins)
        {
            if (coinsText != null) coinsText.text = coins.ToString();
        }

        private void OnState(GameState prev, GameState next)
        {
            if (pausePanel != null)
                pausePanel.SetActive(next == GameState.Paused);
            if (gameOverPanel != null && next != GameState.GameOver)
                gameOverPanel.SetActive(false);
        }

        private void OnDied()
        {
            if (gameOverPanel != null) gameOverPanel.SetActive(true);
            if (gameOverStatsText != null && GameManager.Instance != null)
            {
                var gm = GameManager.Instance;
                gameOverStatsText.text =
                    $"FIN DE LA PARTIDA\n\n" +
                    $"Oleada: {gm.CurrentWave}\n" +
                    $"Eliminaciones: {gm.SessionKills}\n" +
                    $"Jefes: {gm.SessionBossKills}\n" +
                    $"Tiempo: {gm.GetSurviveTime():0.0}s\n" +
                    $"Precisión: {gm.GetAccuracy() * 100f:0.0}%\n" +
                    $"Monedas: +{gm.SessionCoinsEarned}";
            }
        }

        public void UiResume() => GameManager.Instance?.TogglePause();
        public void UiRestart() => GameManager.Instance?.RestartRun();
        public void UiMainMenu() => GameManager.Instance?.ReturnToMainMenu();
    }
}
