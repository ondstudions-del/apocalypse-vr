using System.Collections.Generic;
using Apocalypse.Core;
using Apocalypse.Monsters;
using Apocalypse.Player;
using UnityEngine;

namespace Apocalypse.Waves
{
    /// <summary>
    /// Call of Duty Zombies timed wave director:
    /// - Every wave lasts exactly 2 minutes (120 seconds).
    /// - Escalating CoD difficulty: Wave 1 = FÁCIL, Wave 2 = MEDIA, Wave 3 = DIFÍCIL, Wave 4+ = PESADILLA.
    /// - More zombies, faster speed & more exploders spawn as difficulty increases.
    /// - When a 2-minute wave ends, player health refills to 100% before the next wave begins!
    /// </summary>
    public class WaveDirector : MonoBehaviour
    {
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private List<EnemyDefinition> roster = new();
        [SerializeField] private EnemyDefinition bossDefinition;
        [SerializeField] private float waveDurationSeconds = 120f;
        [SerializeField] private float delayBetweenWaves = 4.5f;

        public int CurrentWave { get; private set; }
        public bool WaveInProgress { get; private set; }
        public float WaveRemainingSeconds { get; private set; }
        public string CurrentDifficultyLabel => GetDifficultyLabel(CurrentWave);

        private float _nextSpawnTime;
        private float _nextWaveTime;
        private bool _waitingNextWave;
        private float _nextHudTick;
        private bool _inInitialCountdown;
        private float _initialCountdownRemaining;
        private int _lastAnnouncedSecond = -1;

        public static WaveDirector Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
            if (spawner == null) spawner = GetComponent<EnemySpawner>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            // 5-second preparation countdown before Wave 1 starts — ZERO zombies allowed until countdown reaches 0!
            ClearAnyExistingZombies();
            if (spawner != null) spawner.enabled = false;
            _inInitialCountdown = true;
            _initialCountdownRemaining = 5f;
            _lastAnnouncedSecond = -1;
            CurrentWave = 0;
            WaveInProgress = false;
        }

        private static void ClearAnyExistingZombies()
        {
            foreach (var z in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                if (z != null) Destroy(z.gameObject);
            }
        }

        private void OnEnable()
        {
            GameEvents.PlayerDied += OnPlayerDied;
        }

        private void OnDisable()
        {
            GameEvents.PlayerDied -= OnPlayerDied;
        }

        public static string GetDifficultyLabel(int wave)
        {
            if (wave <= 1) return "FÁCIL";
            if (wave == 2) return "MEDIA";
            if (wave == 3) return "DIFÍCIL";
            return "PESADILLA";
        }

        public float GetExploderChanceForWave()
        {
            if (CurrentWave <= 1) return 0.12f;
            if (CurrentWave == 2) return 0.24f;
            if (CurrentWave == 3) return 0.34f;
            return 0.42f;
        }

        private void Update()
        {
            if (GameManager.Instance != null &&
                GameManager.Instance.State != GameState.Playing)
                return;

            if (MapExplorerMode.Instance != null && MapExplorerMode.Instance.IsExploring)
                return;

            // 5-second countdown before Wave 1 starts (5, 4, 3, 2, 1 -> BeginWave(1))
            if (_inInitialCountdown)
            {
                _initialCountdownRemaining -= Time.deltaTime;
                int sec = Mathf.CeilToInt(Mathf.Max(0f, _initialCountdownRemaining));
                if (sec > 0 && sec != _lastAnnouncedSecond)
                {
                    _lastAnnouncedSecond = sec;
                    UI.CoDHorrorHudOverlay.ShowPreWaveCountdown(sec);
                    GameEvents.RaiseWaveTimerUpdated(1, sec, "PREPÁRATE");
                }
                if (_initialCountdownRemaining <= 0f)
                {
                    _inInitialCountdown = false;
                    if (spawner != null) spawner.enabled = true;
                    BeginWave(1);
                }
                return;
            }

            if (_waitingNextWave)
            {
                if (Time.time >= _nextWaveTime)
                {
                    _waitingNextWave = false;
                    BeginWave(CurrentWave + 1);
                }
                return;
            }

            if (!WaveInProgress) return;

            // Count down the 2-minute (120s) wave timer
            WaveRemainingSeconds = Mathf.Max(0f, WaveRemainingSeconds - Time.deltaTime);
            if (Time.time >= _nextHudTick)
            {
                _nextHudTick = Time.time + 0.2f;
                GameEvents.RaiseWaveTimerUpdated(CurrentWave, WaveRemainingSeconds, CurrentDifficultyLabel);
            }

            if (WaveRemainingSeconds <= 0f)
            {
                CompleteWave();
                return;
            }

            // Escalating concurrent zombie cap and spawn rate per wave (more zombies marching straight from the front!)
            int maxActive = CurrentWave switch
            {
                1 => 7,
                2 => 12,
                3 => 17,
                _ => Mathf.Min(24, 17 + (CurrentWave - 3) * 3)
            };

            float spawnInterval = CurrentWave switch
            {
                1 => 2.8f,
                2 => 1.9f,
                3 => 1.3f,
                _ => Mathf.Max(0.75f, 1.3f - (CurrentWave - 3) * 0.14f)
            };

            // FINAL 30 SECONDS SURGE: dramatically more zombies rush in during the last 30s of every wave!
            if (WaveRemainingSeconds <= 30f)
            {
                maxActive = Mathf.Min(30, maxActive + (CurrentWave <= 1 ? 6 : 8));
                spawnInterval = Mathf.Max(0.45f, spawnInterval * 0.50f);
            }

            if (spawner != null && spawner.ActiveCount < maxActive && Time.time >= _nextSpawnTime)
            {
                SpawnNextForWave();
                _nextSpawnTime = Time.time + spawnInterval;
            }
        }

        public void BeginWave(int wave)
        {
            CurrentWave = Mathf.Max(1, wave);
            WaveInProgress = true;
            _waitingNextWave = false;
            WaveRemainingSeconds = Mathf.Max(30f, waveDurationSeconds);
            _nextSpawnTime = Time.time + 1.0f;
            _nextHudTick = 0f;

            GameEvents.RaiseWaveStarted(CurrentWave);
            GameEvents.RaiseWaveTimerUpdated(CurrentWave, WaveRemainingSeconds, CurrentDifficultyLabel);
        }

        private void SpawnNextForWave()
        {
            if (spawner == null) return;

            EnemyDefinition def = PickEnemyForWave(CurrentWave);
            var enemy = spawner.Spawn(def);
            if (enemy != null)
            {
                // Apply CoD wave scaling directly onto spawned zombies (Wave 1 is relaxed & non-aggressive)
                float hpScale = CurrentWave switch
                {
                    1 => 0.62f,
                    2 => 1.00f,
                    3 => 1.30f,
                    _ => 1.30f + (CurrentWave - 3) * 0.22f
                };
                float spdScale = CurrentWave switch
                {
                    1 => 0.56f,
                    2 => 0.92f,
                    3 => 1.12f,
                    _ => Mathf.Min(1.50f, 1.12f + (CurrentWave - 3) * 0.08f)
                };
                float dmgScale = CurrentWave switch
                {
                    1 => 0.42f,
                    2 => 0.85f,
                    3 => 1.15f,
                    _ => 1.15f + (CurrentWave - 3) * 0.12f
                };
                float attackCdMul = CurrentWave <= 1 ? 1.65f : (CurrentWave == 2 ? 1.15f : 1.0f);
                bool allowFast = CurrentWave >= 2;

                enemy.ApplyWaveDifficulty(hpScale, dmgScale, spdScale,
                    Random.value < GetExploderChanceForWave(), attackCdMul, allowFast);
            }
        }

        private EnemyDefinition PickEnemyForWave(int wave)
        {
            if (roster == null || roster.Count == 0)
                return CreateFallbackZombie(wave);

            var candidates = new List<EnemyDefinition>();
            foreach (var e in roster)
            {
                if (e == null) continue;
                if (wave == 1 && (e.Category == EnemyCategory.Boss || e.Category == EnemyCategory.GiantCreature)) continue;
                candidates.Add(e);
            }

            if (candidates.Count == 0) candidates.AddRange(roster);
            return candidates[Random.Range(0, candidates.Count)];
        }

        private void CompleteWave()
        {
            WaveInProgress = false;

            // Clear remaining wave stragglers cleanly for the intermission breather
            spawner?.ClearAll();

            // FULL HEALTH REFILL at the end of every 2-minute wave!
            var ph = FindAnyObjectByType<PlayerHealth>();
            if (ph != null && !ph.IsDead)
            {
                ph.ResetHealth();
                GameEvents.RaisePlayerHealedFull();
            }

            GameEvents.RaiseWaveTimerUpdated(CurrentWave, 0f, CurrentDifficultyLabel);
            GameEvents.RaiseWaveCleared(CurrentWave);

            _waitingNextWave = true;
            _nextWaveTime = Time.time + delayBetweenWaves;
        }

        private void OnPlayerDied()
        {
            WaveInProgress = false;
            _waitingNextWave = false;
            spawner?.ClearAll();
        }

        private static EnemyDefinition CreateFallbackZombie(int wave)
        {
            var def = ScriptableObject.CreateInstance<EnemyDefinition>();
            def.EnemyId = "zombie_wave";
            def.DisplayName = "Zombi";
            def.Category = wave >= 3 && Random.value < 0.35f ? EnemyCategory.FastMonster : EnemyCategory.HumanZombie;
            def.MaxHealth = 58f;
            def.MoveSpeed = 1.9f;
            def.AttackDamage = 9f;
            def.CoinReward = 10;
            return def;
        }
    }
}
