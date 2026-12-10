using Apocalypse.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Apocalypse.GameInput
{
    /// <summary>
    /// Shows a clear controller connect/disconnect warning on mobile VR builds.
    /// Does not claim Cardboard viewers always have a physical button.
    /// </summary>
    public class ControllerHintUI : MonoBehaviour
    {
        [SerializeField] private Text hintText;
        [SerializeField] private GameObject panel;
        [SerializeField] private float hideDelayWhenConnected = 2.5f;

        private float _hideAt = -1f;

        private void OnEnable()
        {
            if (panel != null && panel != gameObject) panel.SetActive(false);
            if (hintText != null && hintText.gameObject != gameObject) hintText.gameObject.SetActive(false);
            enabled = false;
        }

        private void OnDisable()
        {
            GameEvents.ControllerConnected -= OnConnected;
            GameEvents.ControllerDisconnected -= OnDisconnected;
        }

        private void Update()
        {
            if (_hideAt > 0f && Time.unscaledTime >= _hideAt)
            {
                _hideAt = -1f;
                if (panel != null) panel.SetActive(false);
            }

            if (Time.frameCount % 45 == 0)
                Refresh(immediate: false);
        }

        private void OnConnected() => Refresh(immediate: true);
        private void OnDisconnected() => Refresh(immediate: true);

        private void Refresh(bool immediate)
        {
            bool connected = Gamepad.current != null;
            string name = connected ? Gamepad.current.displayName : "Ninguno";

            if (hintText != null)
            {
                if (connected)
                {
                    hintText.text = $"Mando: {name}\nDisparo: RT/A · Recargar: X/□ · Armas: LB/RB · Recentrar: Select/Y o doble toque · Pausa: Start";
                }
                else
                {
#if UNITY_ANDROID || UNITY_IOS
                    hintText.text =
                        "No hay mando Bluetooth conectado.\n" +
                        "Conecta un mando para disparar y navegar cómodo en VR.\n" +
                        "Los menús pueden usarse con toque en pantalla si el dispositivo lo permite.\n" +
                        "El visor Cardboard no siempre incluye botón físico.";
#else
                    hintText.text = "Teclado/ratón activos. Mando opcional.";
#endif
                }
            }

            if (panel == null) return;

            if (!connected)
            {
                panel.SetActive(true);
                _hideAt = -1f;
            }
            else if (immediate)
            {
                panel.SetActive(true);
                _hideAt = Time.unscaledTime + hideDelayWhenConnected;
            }
        }
    }
}
