using UnityEngine;

namespace Apocalypse.Monsters
{
    [CreateAssetMenu(menuName = "APOCALYPSE/Enemy Definition", fileName = "EnemyDefinition")]
    public class EnemyDefinition : ScriptableObject
    {
        public string EnemyId = "zombie_basic";
        public string DisplayName = "Zombi";
        public EnemyCategory Category = EnemyCategory.HumanZombie;

        public float MaxHealth = 60f;
        public float MoveSpeed = 2.2f;
        public float AttackDamage = 10f;
        public float AttackRange = 1.6f;
        public float AttackCooldown = 1.2f;
        public float PreferHeight;
        public bool CanFly;
        public int CoinReward = 5;
        public float ScoreWeight = 1f;

        public AudioClip AttackClip;
        public AudioClip HurtClip;
        public AudioClip DeathClip;
        public AudioClip IdleClip;
    }
}
