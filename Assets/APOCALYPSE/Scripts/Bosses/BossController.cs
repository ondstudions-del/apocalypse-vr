using Apocalypse.Core;
using Apocalypse.Monsters;
using UnityEngine;
using UnityEngine.UI;

namespace Apocalypse.Bosses
{
    /// <summary>
    /// Multi-phase boss behaviour layered on EnemyBase.
    /// Keep cinematic FX short — never lock VR head camera for long.
    /// </summary>
    [RequireComponent(typeof(EnemyBase))]
    public class BossController : MonoBehaviour
    {
        [SerializeField] private float phase2Threshold = 0.6f;
        [SerializeField] private float phase3Threshold = 0.3f;
        [SerializeField] private float specialAttackCooldown = 6f;
        [SerializeField] private float specialDamage = 25f;
        [SerializeField] private Slider bossHealthBar;

        private EnemyBase _enemy;
        private int _phase = 1;
        private float _nextSpecial;
        private float _maxHealth;

        private void Awake()
        {
            _enemy = GetComponent<EnemyBase>();
        }

        private void OnEnable()
        {
            GameEvents.BossSpawned += OnBossSpawned;
        }

        private void OnDisable()
        {
            GameEvents.BossSpawned -= OnBossSpawned;
        }

        private void Start()
        {
            _maxHealth = _enemy != null && _enemy.Definition != null
                ? _enemy.Definition.MaxHealth
                : 500f;
            if (bossHealthBar != null)
            {
                bossHealthBar.gameObject.SetActive(true);
                bossHealthBar.maxValue = _maxHealth;
                bossHealthBar.value = _maxHealth;
            }
        }

        private void Update()
        {
            if (_enemy == null || !_enemy.IsAlive) return;

            float ratio = _enemy.CurrentHealth / Mathf.Max(1f, _maxHealth);
            if (bossHealthBar != null) bossHealthBar.value = _enemy.CurrentHealth;

            if (_phase == 1 && ratio <= phase2Threshold) EnterPhase(2);
            else if (_phase == 2 && ratio <= phase3Threshold) EnterPhase(3);

            if (_phase >= 2 && Time.time >= _nextSpecial)
            {
                SpecialAttack();
                _nextSpecial = Time.time + specialAttackCooldown / _phase;
            }
        }

        private void EnterPhase(int phase)
        {
            _phase = phase;
            // Speed/aggression bump via local scale of move — EnemyBase reads definition speed;
            // apply brief visual cue only (no prolonged camera takeover).
            transform.localScale *= 1.05f;
            Debug.Log($"[Boss] Fase {phase}");
        }

        private void SpecialAttack()
        {
            var player = FindAnyObjectByType<Player.PlayerHealth>();
            if (player == null) return;
            player.TakeDamage(specialDamage * _phase * 0.5f);
            GameInput.ControllerMonitor.TryRumble(0.4f, 0.8f, 0.25f);
        }

        private void OnBossSpawned()
        {
            if (bossHealthBar != null) bossHealthBar.gameObject.SetActive(true);
        }
    }
}
