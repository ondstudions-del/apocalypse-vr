using UnityEngine;

namespace Apocalypse.Weapons
{
    [CreateAssetMenu(menuName = "APOCALYPSE/Weapon Definition", fileName = "WeaponDefinition")]
    public class WeaponDefinition : ScriptableObject
    {
        public string WeaponId = "pistol_basic";
        public string DisplayName = "Pistola";
        public WeaponCategory Category = WeaponCategory.Pistol;

        [Header("Combat")]
        public float Damage = 20f;
        public float FireRate = 4f;
        public float Range = 80f;
        [Range(0f, 1f)] public float Accuracy = 0.92f;
        public int MagazineSize = 12;
        public int MaxReserveAmmo = 120;
        public float ReloadTime = 1.6f;
        public bool Automatic;
        public int Pellets = 1;
        public float SpreadDegrees = 1.5f;
        public float RecoilPitch = 1.2f;
        public bool Hitscan = true;
        public float ExplosionRadius;
        public float ExplosionDamage;

        [Header("Economy")]
        public int UnlockCost = 0;
        public bool UnlockedByDefault = true;

        [Header("FX refs (optional)")]
        public AudioClip FireClip;
        public AudioClip ReloadClip;
        public AudioClip EmptyClip;
        public GameObject MuzzleFlashPrefab;
        public GameObject ImpactPrefab;
    }
}
