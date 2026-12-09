using Apocalypse.Core;
using Apocalypse.SaveSystem;
using UnityEngine;

namespace Apocalypse.Rewards
{
    public class RewardService : MonoBehaviour
    {
        [SerializeField] private int healOnKillChancePercent = 3;
        [SerializeField] private float healAmount = 5f;

        private void OnEnable() => GameEvents.EnemyKilled += OnKill;
        private void OnDisable() => GameEvents.EnemyKilled -= OnKill;

        private void OnKill(int coins)
        {
            // Coins are tracked by GameManager and persisted once at run end.
            // Live HUD uses GameEvents.CoinsChanged from GameManager.
            if (Random.Range(0, 100) < healOnKillChancePercent)
            {
                var health = FindAnyObjectByType<Player.PlayerHealth>();
                health?.Heal(healAmount);
            }
        }
    }
}
