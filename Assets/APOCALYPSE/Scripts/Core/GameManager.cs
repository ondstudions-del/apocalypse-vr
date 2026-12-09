using Apocalypse.SaveSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse.Core
{
    /// <summary>
    /// Persistent session orchestrator. Survives scene loads.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private string mainMenuScene = "MainMenu";
        [SerializeField] private string cityScene = "City";
        [SerializeField] private string hospitalScene = "Hospital";
        [SerializeField] private string subwayScene = "Subway";

        public GameState State { get; private set; } = GameState.Boot;
        public MapId SelectedMap { get; private set; } = MapId.City;
        public DifficultyId SelectedDifficulty { get; private set; } = DifficultyId.Normal;
        public DifficultyProfile ActiveDifficulty { get; private set; }
        public bool IsPaused => State == GameState.Paused;

        public float SessionStartTime { get; private set; }
        public int SessionKills { get; private set; }
        public int SessionBossKills { get; private set; }
        public int SessionShotsFired { get; private set; }
        public int SessionShotsHit { get; private set; }
        public int SessionCoinsEarned { get; private set; }
        public int CurrentWave { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            ActiveDifficulty = DifficultyProfile.CreateRuntime(SelectedDifficulty);
            SetState(GameState.MainMenu);
        }

        private void OnEnable()
        {
            GameEvents.EnemyKilled += OnEnemyKilled;
            GameEvents.BossDefeated += OnBossDefeated;
            GameEvents.PlayerDied += OnPlayerDied;
            GameEvents.WaveStarted += OnWaveStarted;
        }

        private void OnDisable()
        {
            GameEvents.EnemyKilled -= OnEnemyKilled;
            GameEvents.BossDefeated -= OnBossDefeated;
            GameEvents.PlayerDied -= OnPlayerDied;
            GameEvents.WaveStarted -= OnWaveStarted;
        }

        public void SelectMap(MapId map) => SelectedMap = map;

        public void SelectDifficulty(DifficultyId difficulty)
        {
            SelectedDifficulty = difficulty;
            ActiveDifficulty = DifficultyProfile.CreateRuntime(difficulty);
        }

        public void StartNewRun()
        {
            if (MapExplorerMode.Instance != null)
                MapExplorerMode.Instance.StopExploring();
            ResetSessionStats();
            SetState(GameState.Loading);
            string scene = SelectedMap switch
            {
                MapId.Hospital => hospitalScene,
                MapId.Subway => subwayScene,
                _ => cityScene
            };
            SceneManager.LoadScene(scene);
            SetState(GameState.Playing);
            SessionStartTime = Time.time;
            Time.timeScale = 1f;
        }

        public void EnterExplorerMode(string sceneName)
        {
            if (MapExplorerMode.Instance == null)
            {
                var go = new GameObject("MapExplorerMode");
                go.AddComponent<MapExplorerMode>();
            }
            MapExplorerMode.Instance.StartExploring(sceneName);
        }

        public void TogglePause()
        {
            if (State == GameState.Playing)
            {
                SetState(GameState.Paused);
                Time.timeScale = 0f;
            }
            else if (State == GameState.Paused)
            {
                SetState(GameState.Playing);
                Time.timeScale = 1f;
            }
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            PersistSessionProgress();
            SetState(GameState.MainMenu);
            SceneManager.LoadScene(mainMenuScene);
        }

        public void RestartRun()
        {
            Time.timeScale = 1f;
            PersistSessionProgress();
            StartNewRun();
        }

        public void RegisterShotFired() => SessionShotsFired++;
        public void RegisterShotHit() => SessionShotsHit++;

        public float GetAccuracy()
        {
            if (SessionShotsFired <= 0) return 0f;
            return (float)SessionShotsHit / SessionShotsFired;
        }

        public float GetSurviveTime() => Mathf.Max(0f, Time.time - SessionStartTime);

        private void OnEnemyKilled(int reward)
        {
            SessionKills++;
            SessionCoinsEarned += reward;
            int baseCoins = SaveSystem.SaveService.Instance != null
                ? SaveSystem.SaveService.Instance.Data.Coins
                : 0;
            GameEvents.RaiseCoinsChanged(baseCoins + SessionCoinsEarned);
        }

        private void OnBossDefeated() => SessionBossKills++;

        private void OnWaveStarted(int wave) => CurrentWave = wave;

        private void OnPlayerDied()
        {
            if (State == GameState.GameOver) return;
            SetState(GameState.GameOver);
            PersistSessionProgress();
        }

        private void PersistSessionProgress()
        {
            if (SaveService.Instance == null) return;
            SaveService.Instance.ApplyRunResults(
                SelectedMap,
                SelectedDifficulty,
                CurrentWave,
                SessionKills,
                SessionBossKills,
                GetSurviveTime(),
                SessionShotsFired,
                SessionShotsHit,
                SessionCoinsEarned);
            SaveService.Instance.Save();
        }

        private void ResetSessionStats()
        {
            SessionKills = 0;
            SessionBossKills = 0;
            SessionShotsFired = 0;
            SessionShotsHit = 0;
            SessionCoinsEarned = 0;
            CurrentWave = 0;
            SessionStartTime = Time.time;
        }

        private void SetState(GameState next)
        {
            var prev = State;
            State = next;
            GameEvents.RaiseStateChanged(prev, next);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureExists()
        {
            if (Instance != null) return;
            var go = new GameObject("GameManager");
            go.AddComponent<GameManager>();
        }
    }
}
