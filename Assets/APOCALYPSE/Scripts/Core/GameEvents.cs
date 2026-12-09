using System;
using UnityEngine;

namespace Apocalypse.Core
{
    /// <summary>
    /// Lightweight static event bus for cross-system communication.
    /// Avoids tight coupling between combat, UI, waves and save systems.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<GameState, GameState> StateChanged;
        public static event Action<int> WaveStarted;
        public static event Action<int> WaveCleared;
        public static event Action<int, float, string> WaveTimerUpdated;
        public static event Action<int> EnemyKilled;
        public static event Action BossSpawned;
        public static event Action BossDefeated;
        public static event Action<float, float> PlayerHealthChanged;
        public static event Action PlayerHealedFull;
        public static event Action PlayerDied;
        public static event Action<int> CoinsChanged;
        public static event Action<string> WeaponChanged;
        public static event Action<int, int> AmmoChanged;
        public static event Action ControllerConnected;
        public static event Action ControllerDisconnected;

        public static void RaiseStateChanged(GameState previous, GameState next) =>
            StateChanged?.Invoke(previous, next);

        public static void RaiseWaveStarted(int wave) => WaveStarted?.Invoke(wave);
        public static void RaiseWaveCleared(int wave) => WaveCleared?.Invoke(wave);
        public static void RaiseWaveTimerUpdated(int wave, float remainingSeconds, string difficultyLabel) =>
            WaveTimerUpdated?.Invoke(wave, remainingSeconds, difficultyLabel);
        public static void RaiseEnemyKilled(int reward) => EnemyKilled?.Invoke(reward);
        public static void RaiseBossSpawned() => BossSpawned?.Invoke();
        public static void RaiseBossDefeated() => BossDefeated?.Invoke();
        public static void RaisePlayerHealthChanged(float current, float max) =>
            PlayerHealthChanged?.Invoke(current, max);
        public static void RaisePlayerHealedFull() => PlayerHealedFull?.Invoke();
        public static void RaisePlayerDied() => PlayerDied?.Invoke();
        public static void RaiseCoinsChanged(int coins) => CoinsChanged?.Invoke(coins);
        public static void RaiseWeaponChanged(string weaponId) => WeaponChanged?.Invoke(weaponId);
        public static void RaiseAmmoChanged(int magazine, int reserve) =>
            AmmoChanged?.Invoke(magazine, reserve);
        public static void RaiseControllerConnected() => ControllerConnected?.Invoke();
        public static void RaiseControllerDisconnected() => ControllerDisconnected?.Invoke();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            StateChanged = null;
            WaveStarted = null;
            WaveCleared = null;
            WaveTimerUpdated = null;
            EnemyKilled = null;
            BossSpawned = null;
            BossDefeated = null;
            PlayerHealthChanged = null;
            PlayerHealedFull = null;
            PlayerDied = null;
            CoinsChanged = null;
            WeaponChanged = null;
            AmmoChanged = null;
            ControllerConnected = null;
            ControllerDisconnected = null;
        }
    }
}
