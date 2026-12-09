using System.Collections.Generic;
using Apocalypse.Core;
using UnityEngine;

namespace Apocalypse.Monsters
{
    /// <summary>
    /// Controls zombie attack pacing: starts with 1 zombie attacking at a time while others stalk
    /// in the fog, and dynamically escalates simultaneous attackers + speed as the player kills more zombies.
    /// </summary>
    public class ZombieAttackDirector : MonoBehaviour
    {
        public static ZombieAttackDirector Instance { get; private set; }

        private readonly HashSet<EnemyBase> _activeAttackers = new();
        public int SessionKills { get; private set; }

        /// <summary>
        /// 0-4 kills: 1 attacker at a time (1-by-1).
        /// 5-11 kills: 2 attackers.
        /// 12-21 kills: 3 attackers.
        /// 22+ kills: 4+ attackers (CoD Zombies escalation).
        /// </summary>
        public int MaxSimultaneousAttackers
        {
            get
            {
                if (SessionKills < 5) return 1;
                if (SessionKills < 12) return 2;
                if (SessionKills < 22) return 3;
                return Mathf.Min(6, 4 + (SessionKills - 22) / 10);
            }
        }

        public float KillEscalationSpeedMul => 1f + Mathf.Min(0.55f, SessionKills * 0.022f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            GameEvents.EnemyKilled += OnEnemyKilled;
            GameEvents.StateChanged += OnStateChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                GameEvents.EnemyKilled -= OnEnemyKilled;
                GameEvents.StateChanged -= OnStateChanged;
                Instance = null;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureExists()
        {
            if (Instance != null) return;
            var go = new GameObject("ZombieAttackDirector");
            go.AddComponent<ZombieAttackDirector>();
        }

        private void OnEnemyKilled(int reward)
        {
            SessionKills++;
        }

        private void OnStateChanged(GameState prev, GameState next)
        {
            if (next == GameState.Loading || next == GameState.MainMenu)
            {
                SessionKills = 0;
                _activeAttackers.Clear();
            }
        }

        public bool RequestAttackSlot(EnemyBase enemy)
        {
            if (enemy == null || !enemy.IsAlive) return false;
            PruneDead();

            if (_activeAttackers.Contains(enemy)) return true;
            if (_activeAttackers.Count < MaxSimultaneousAttackers)
            {
                _activeAttackers.Add(enemy);
                return true;
            }
            return false;
        }

        public void ReleaseAttackSlot(EnemyBase enemy)
        {
            if (enemy != null) _activeAttackers.Remove(enemy);
        }

        private void PruneDead()
        {
            _activeAttackers.RemoveWhere(e => e == null || !e.IsAlive || !e.isActiveAndEnabled);
        }
    }
}
