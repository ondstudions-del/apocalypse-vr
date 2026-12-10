using Apocalypse.Core;
using Apocalypse.Inventory;
using Apocalypse.VR;
using Apocalypse.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Apocalypse.Player
{
    /// <summary>
    /// Fixed-position shooter: fire / reload / weapon switch via Input System.
    /// </summary>
    public class PlayerCombatController : MonoBehaviour
    {
        [SerializeField] private PlayerLook look;
        [SerializeField] private WeaponInventory inventory;
        [SerializeField] private LayerMask hitMask = ~0;

        private void Awake()
        {
            if (look == null) look = GetComponent<PlayerLook>();
            if (inventory == null) inventory = GetComponent<WeaponInventory>();
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
                return;

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            var touch = Touchscreen.current;

            bool touchHeld = touch != null && touch.primaryTouch.press.isPressed;
            bool touchDown = touch != null && touch.primaryTouch.press.wasPressedThisFrame;

            bool vrTapFire = WebVrStereoController.IsVrFiring;
            var aimOrigin = look != null ? look.AimOrigin : transform;
            bool vrGazeFire = WebVrStereoController.ShouldGazeAutoFire(aimOrigin, hitMask);

            bool btFireHeld =
                UnityEngine.Input.GetKey(KeyCode.JoystickButton0) ||
                UnityEngine.Input.GetKey(KeyCode.JoystickButton1);
            bool btFireDown =
                UnityEngine.Input.GetKeyDown(KeyCode.JoystickButton0) ||
                UnityEngine.Input.GetKeyDown(KeyCode.JoystickButton1);
            bool btReload =
                UnityEngine.Input.GetKeyDown(KeyCode.JoystickButton2) ||
                UnityEngine.Input.GetKeyDown(KeyCode.JoystickButton3);

            bool fire =
                (mouse != null && mouse.leftButton.isPressed) ||
                (pad != null && (pad.rightTrigger.isPressed || pad.buttonSouth.isPressed || pad.buttonEast.isPressed)) ||
                btFireHeld ||
                touchHeld ||
                vrTapFire ||
                vrGazeFire;

            bool fireDown =
                (mouse != null && mouse.leftButton.wasPressedThisFrame) ||
                (pad != null && (pad.rightTrigger.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame)) ||
                btFireDown ||
                touchDown ||
                vrTapFire ||
                vrGazeFire;

            bool reload =
                (kb != null && kb.rKey.wasPressedThisFrame) ||
                (pad != null && pad.buttonWest.wasPressedThisFrame) ||
                btReload;

            bool pause =
                (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)) ||
                (pad != null && pad.startButton.wasPressedThisFrame);

            if (pause && GameManager.Instance != null)
                GameManager.Instance.TogglePause();

            var weapon = inventory != null ? inventory.CurrentWeapon : null;
            if (weapon == null) return;

            if (reload) weapon.StartReload();

            if (weapon.IsAutomatic)
            {
                if (fire) TryFire(weapon);
            }
            else if (fireDown)
            {
                TryFire(weapon);
            }

            HandleWeaponHotkeys(kb, pad);
        }

        private void TryFire(WeaponBase weapon)
        {
            var origin = look != null ? look.AimOrigin : transform;
            Vector3 aimDir = WebVrStereoController.GetAimDirection(origin);
            if (weapon.TryFire(origin.position, aimDir, hitMask, out bool hit))
            {
                GameManager.Instance?.RegisterShotFired();
                if (hit) GameManager.Instance?.RegisterShotHit();
            }
        }

        private void HandleWeaponHotkeys(Keyboard kb, Gamepad pad)
        {
            if (inventory == null) return;

            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) inventory.SelectSlot(0);
                if (kb.digit2Key.wasPressedThisFrame) inventory.SelectSlot(1);
                if (kb.digit3Key.wasPressedThisFrame) inventory.SelectSlot(2);
                if (kb.digit4Key.wasPressedThisFrame) inventory.SelectSlot(3);
                if (kb.qKey.wasPressedThisFrame) inventory.CyclePrevious();
                if (kb.eKey.wasPressedThisFrame) inventory.CycleNext();
            }

            if (pad != null)
            {
                if (pad.leftShoulder.wasPressedThisFrame) inventory.CyclePrevious();
                if (pad.rightShoulder.wasPressedThisFrame) inventory.CycleNext();
            }
        }
    }
}
