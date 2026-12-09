using Apocalypse.Core;
using UnityEngine;

namespace Apocalypse.Player
{
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float invulnAfterHit = 0.15f;

        public float MaxHealth => maxHealth;
        public float CurrentHealth { get; private set; }
        public bool IsDead { get; private set; }

        private float _invulnUntil;

        private void Awake()
        {
            CurrentHealth = maxHealth;
            IsDead = false;
        }

        private void Start()
        {
            GameEvents.RaisePlayerHealthChanged(CurrentHealth, maxHealth);
        }

        public void TakeDamage(float rawDamage) => TakeDamage(rawDamage, transform.position + transform.forward * 2f);

        public void TakeDamage(float rawDamage, Vector3 attackerWorldPos)
        {
            if (IsDead) return;
            if (Time.time < _invulnUntil) return;

            float mul = GameManager.Instance != null
                ? GameManager.Instance.ActiveDifficulty.PlayerDamageTakenMul
                : 1f;

            float dmg = Mathf.Max(0f, rawDamage * mul);
            CurrentHealth = Mathf.Max(0f, CurrentHealth - dmg);
            _invulnUntil = Time.time + invulnAfterHit;
            GameEvents.RaisePlayerHealthChanged(CurrentHealth, maxHealth);
            PlayerDamageFeedback.TriggerHit(attackerWorldPos);

            if (CurrentHealth <= 0f)
            {
                IsDead = true;
                GameEvents.RaisePlayerDied();
            }
        }

        public void Heal(float amount)
        {
            if (IsDead) return;
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            GameEvents.RaisePlayerHealthChanged(CurrentHealth, maxHealth);
        }

        public void ResetHealth()
        {
            IsDead = false;
            CurrentHealth = maxHealth;
            GameEvents.RaisePlayerHealthChanged(CurrentHealth, maxHealth);
        }
    }
}
