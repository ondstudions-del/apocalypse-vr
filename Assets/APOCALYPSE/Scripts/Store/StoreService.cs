using Apocalypse.SaveSystem;
using UnityEngine;

namespace Apocalypse.Store
{
    /// <summary>
    /// Configurable store module. Final UX placement (between waves / main menu / both)
    /// remains open per design decision.
    /// </summary>
    public class StoreService : MonoBehaviour
    {
        public static StoreService Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public bool TryBuyWeapon(string weaponId, int price)
        {
            var save = SaveService.Instance;
            if (save == null) return false;
            if (save.Data.UnlockedWeapons.Contains(weaponId)) return true;
            if (!save.TrySpend(price)) return false;
            save.UnlockWeapon(weaponId);
            return true;
        }

        public bool TryBuyAmmo(string weaponId, int amount, int price)
        {
            var save = SaveService.Instance;
            if (save == null) return false;
            if (!save.TrySpend(price)) return false;
            // Ammo grant is applied by inventory listener / run systems.
            Debug.Log($"[Store] Munición +{amount} para {weaponId}");
            return true;
        }

        public bool TryBuyUpgrade(string weaponId, int price)
        {
            var save = SaveService.Instance;
            if (save == null) return false;
            if (!save.TrySpend(price)) return false;
            int level = save.Data.WeaponUpgrades.Get(weaponId) + 1;
            save.Data.WeaponUpgrades.Set(weaponId, level);
            save.Save();
            return true;
        }
    }
}
