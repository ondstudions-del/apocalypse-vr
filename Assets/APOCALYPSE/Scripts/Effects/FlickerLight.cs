using UnityEngine;

namespace Apocalypse.Effects
{
    /// <summary>
    /// Eerie flickering horror light for Hospital fluorescents and Subway emergency beacons.
    /// </summary>
    public class FlickerLight : MonoBehaviour
    {
        [SerializeField] private float minIntensity = 0.3f;
        [SerializeField] private float maxIntensity = 3.2f;
        [SerializeField] private float speed = 7f;
        [SerializeField] private float blackoutChance = 0.06f;

        private Light _light;
        private float _seed;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _seed = Random.Range(0f, 100f);
        }

        private void Update()
        {
            if (_light == null) return;
            float n = Mathf.PerlinNoise(_seed, Time.time * speed);
            if (n < blackoutChance)
                _light.intensity = 0f;
            else
                _light.intensity = Mathf.Lerp(minIntensity, maxIntensity, n);
        }
    }
}
