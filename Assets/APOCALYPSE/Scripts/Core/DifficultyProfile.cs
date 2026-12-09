using UnityEngine;

namespace Apocalypse.Core
{
    [CreateAssetMenu(menuName = "APOCALYPSE/Difficulty Profile", fileName = "DifficultyProfile")]
    public class DifficultyProfile : ScriptableObject
    {
        public DifficultyId Id = DifficultyId.Normal;
        public string DisplayName = "Normal";

        [Header("Enemy multipliers")]
        [Range(0.25f, 3f)] public float EnemyHealthMul = 1f;
        [Range(0.25f, 3f)] public float EnemyDamageMul = 1f;
        [Range(0.25f, 2f)] public float EnemySpeedMul = 1f;
        [Range(0.5f, 2f)] public float SpawnRateMul = 1f;
        [Range(0.5f, 2f)] public float MaxActiveEnemiesMul = 1f;

        [Header("Player / economy")]
        [Range(0.5f, 2f)] public float PlayerDamageTakenMul = 1f;
        [Range(0.5f, 2f)] public float RewardMul = 1f;
        [Range(0.5f, 2f)] public float AmmoDropMul = 1f;

        public static DifficultyProfile CreateRuntime(DifficultyId id)
        {
            var p = CreateInstance<DifficultyProfile>();
            p.Id = id;
            switch (id)
            {
                case DifficultyId.Easy:
                    p.DisplayName = "Fácil";
                    p.EnemyHealthMul = 0.75f;
                    p.EnemyDamageMul = 0.65f;
                    p.EnemySpeedMul = 0.85f;
                    p.SpawnRateMul = 0.85f;
                    p.MaxActiveEnemiesMul = 0.8f;
                    p.PlayerDamageTakenMul = 0.7f;
                    p.RewardMul = 1.15f;
                    p.AmmoDropMul = 1.35f;
                    break;
                case DifficultyId.Hard:
                    p.DisplayName = "Difícil";
                    p.EnemyHealthMul = 1.45f;
                    p.EnemyDamageMul = 1.4f;
                    p.EnemySpeedMul = 1.15f;
                    p.SpawnRateMul = 1.25f;
                    p.MaxActiveEnemiesMul = 1.25f;
                    p.PlayerDamageTakenMul = 1.35f;
                    p.RewardMul = 0.85f;
                    p.AmmoDropMul = 0.7f;
                    break;
                default:
                    p.DisplayName = "Normal";
                    break;
            }
            return p;
        }
    }
}
