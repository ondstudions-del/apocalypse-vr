using System.Collections.Generic;
using Apocalypse.Core;
using Apocalypse.Weapons;
using UnityEngine;

namespace Apocalypse.Inventory
{
    public class WeaponInventory : MonoBehaviour
    {
        [SerializeField] private List<WeaponBase> weapons = new();
        [SerializeField] private int startingSlot;

        public WeaponBase CurrentWeapon { get; private set; }
        public int CurrentSlot { get; private set; }
        public IReadOnlyList<WeaponBase> Weapons => weapons;

        private void Start()
        {
            for (int i = 0; i < weapons.Count; i++)
            {
                if (weapons[i] != null)
                    weapons[i].gameObject.SetActive(false);
            }

            SelectSlot(startingSlot);
        }

        public void SelectSlot(int index)
        {
            if (weapons == null || weapons.Count == 0) return;
            index = Mathf.Clamp(index, 0, weapons.Count - 1);

            for (int i = 0; i < weapons.Count; i++)
            {
                if (weapons[i] == null) continue;
                weapons[i].gameObject.SetActive(i == index);
            }

            CurrentSlot = index;
            CurrentWeapon = weapons[index];
            if (CurrentWeapon != null && CurrentWeapon.Definition != null)
                GameEvents.RaiseWeaponChanged(CurrentWeapon.Definition.WeaponId);
        }

        public void CycleNext()
        {
            if (weapons.Count == 0) return;
            SelectSlot((CurrentSlot + 1) % weapons.Count);
        }

        public void CyclePrevious()
        {
            if (weapons.Count == 0) return;
            SelectSlot((CurrentSlot - 1 + weapons.Count) % weapons.Count);
        }

        public void RegisterWeapon(WeaponBase weapon)
        {
            if (weapon == null || weapons.Contains(weapon)) return;
            weapons.Add(weapon);
            weapon.gameObject.SetActive(false);
            if (CurrentWeapon == null) SelectSlot(weapons.Count - 1);
        }
    }
}
