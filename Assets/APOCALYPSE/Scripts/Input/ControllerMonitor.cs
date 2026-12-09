using Apocalypse.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Apocalypse.GameInput
{
    public class ControllerMonitor : MonoBehaviour
    {
        private bool _wasConnected;
        private static ControllerMonitor _host;

        private void Awake() => _host = this;

        private void Update()
        {
            bool connected = Gamepad.current != null;
            if (connected && !_wasConnected)
                GameEvents.RaiseControllerConnected();
            else if (!connected && _wasConnected)
                GameEvents.RaiseControllerDisconnected();
            _wasConnected = connected;
        }

        public static string GetControllerName() =>
            Gamepad.current != null ? Gamepad.current.displayName : "Ninguno";

        public static bool TryRumble(float low, float high, float duration)
        {
            var pad = Gamepad.current;
            if (pad == null) return false;

            var save = SaveSystem.SaveService.Instance;
            if (save != null && save.Data.Settings.ReduceVibration) return false;

            pad.SetMotorSpeeds(low, high);
            if (_host != null)
                _host.StartCoroutine(StopRumbleAfter(pad, duration));
            return true;
        }

        private static System.Collections.IEnumerator StopRumbleAfter(Gamepad pad, float duration)
        {
            yield return new WaitForSecondsRealtime(duration);
            pad?.SetMotorSpeeds(0f, 0f);
        }
    }
}
