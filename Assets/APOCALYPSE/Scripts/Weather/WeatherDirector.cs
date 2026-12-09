using UnityEngine;

namespace Apocalypse.Weather
{
    /// <summary>
    /// Lightweight weather cycles using few particle systems (not thousands of independent particles).
    /// </summary>
    public class WeatherDirector : MonoBehaviour
    {
        public enum WeatherType { Clear, Rain, Storm, Fog, Ash }

        [SerializeField] private ParticleSystem rain;
        [SerializeField] private ParticleSystem fog;
        [SerializeField] private ParticleSystem ash;
        [SerializeField] private Light sunLight;
        [SerializeField] private float cycleSeconds = 90f;
        [SerializeField] private WeatherType startWeather = WeatherType.Rain;

        private float _nextSwitch;
        private WeatherType _current;

        private void Start()
        {
            Apply(startWeather);
            _nextSwitch = Time.time + cycleSeconds;
        }

        private void Update()
        {
            if (Time.time < _nextSwitch) return;
            _nextSwitch = Time.time + cycleSeconds;
            var next = (WeatherType)Random.Range(0, 5);
            Apply(next);
        }

        public void Apply(WeatherType type)
        {
            _current = type;
            SetPs(rain, type is WeatherType.Rain or WeatherType.Storm);
            SetPs(fog, type is WeatherType.Fog or WeatherType.Storm);
            SetPs(ash, type == WeatherType.Ash);

            if (sunLight != null)
            {
                sunLight.intensity = type switch
                {
                    WeatherType.Storm => 0.35f,
                    WeatherType.Fog => 0.45f,
                    WeatherType.Rain => 0.55f,
                    WeatherType.Ash => 0.4f,
                    _ => 0.85f
                };
            }
        }

        private static void SetPs(ParticleSystem ps, bool on)
        {
            if (ps == null) return;
            if (on && !ps.isPlaying) ps.Play();
            if (!on && ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        public WeatherType Current => _current;
    }
}
