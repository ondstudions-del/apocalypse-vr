using UnityEngine;

namespace Apocalypse.Effects
{
    /// <summary>
    /// Full-world apocalyptic storm atmosphere: heavy wind-slanted rain, dense creeping ground fog banks,
    /// swirling dust/dirt & ash, howling wind + rain audio loop, and distant lightning flashes.
    /// Dynamically follows the active camera so rain and mist cover EVERY corner of the world!
    /// </summary>
    public class WindAndAtmosphereFx : MonoBehaviour
    {
        private Transform _rainTransform;
        private Transform _dustTransform;
        private Transform _groundFogTransform;
        private AudioSource _stormAudio;
        private Light _lightningLight;
        private float _nextLightningAt;
        private float _lightningIntensity;

        private static Material _ashMat;
        private static Material _rainMat;
        private static Material _fogBankMat;

        private void Start()
        {
            BuildRainStorm();
            BuildWindDustAndAsh();
            BuildCreepingGroundFog();
            BuildStormAudio();
            BuildLightning();
        }

        private void Update()
        {
            // Keep rain, wind dust, and creeping ground fog centered over the player/camera everywhere in the world
            var cam = Camera.main;
            if (cam != null)
            {
                Vector3 p = cam.transform.position;
                if (_rainTransform != null)
                    _rainTransform.position = new Vector3(p.x, Mathf.Max(16f, p.y + 15f), p.z);
                if (_dustTransform != null)
                    _dustTransform.position = new Vector3(p.x, Mathf.Max(3.5f, p.y + 2f), p.z);
                if (_groundFogTransform != null)
                    _groundFogTransform.position = new Vector3(p.x, 1.3f, p.z);
            }

            if (_lightningLight == null) return;
            if (Time.time >= _nextLightningAt)
            {
                _lightningIntensity = Random.Range(2.4f, 4.2f);
                _nextLightningAt = Time.time + Random.Range(8f, 16f);
            }
            if (_lightningIntensity > 0.01f)
            {
                _lightningIntensity = Mathf.MoveTowards(_lightningIntensity, 0f, 18f * Time.deltaTime);
                _lightningLight.intensity = _lightningIntensity;
            }
            else if (_lightningLight.intensity > 0f)
            {
                _lightningLight.intensity = 0f;
            }
        }

        private void BuildRainStorm()
        {
            var go = new GameObject("RainStorm");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 18f, 0f);
            _rainTransform = go.transform;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.032f, 0.058f);
            main.startColor = new Color(0.75f, 0.82f, 0.92f, 0.42f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 2200;

            var emission = ps.emission;
            emission.rateOverTime = 950f;

            // IMPORTANT: Keep horizontal box (rotation = 0) so rain falls evenly across 56m x 56m all around player!
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(56f, 2f, 56f);
            shape.rotation = Vector3.zero;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(3.8f, 6.0f); // wind-slanted storm rain
            vel.y = new ParticleSystem.MinMaxCurve(-24f, -19f);
            vel.z = new ParticleSystem.MinMaxCurve(-1.8f, 1.8f);

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.material = GetRainMat();
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.lengthScale = 8.5f;
            rend.velocityScale = 0.045f;
            ps.Play();
        }

        private void BuildWindDustAndAsh()
        {
            var go = new GameObject("WindDustAndAsh");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 3.5f, 0f);
            _dustTransform = go.transform;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.0f, 7.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.72f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.28f, 0.25f, 0.23f, 0.30f),
                new Color(0.60f, 0.44f, 0.30f, 0.32f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 380;

            var emission = ps.emission;
            emission.rateOverTime = 58f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(68f, 8f, 68f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(5.5f, 10.5f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.4f, 0.6f);
            vel.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.material = GetAshMat();
            ps.Play();
        }

        private void BuildCreepingGroundFog()
        {
            var go = new GameObject("CreepingGroundFog");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 1.5f, 0f);
            _groundFogTransform = go.transform;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6.0f, 10.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
            main.startSize = new ParticleSystem.MinMaxCurve(7.0f, 14.5f);
            main.startColor = new Color(0.18f, 0.20f, 0.25f, 0.30f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 180;

            var emission = ps.emission;
            emission.rateOverTime = 22f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(52f, 2.8f, 52f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(1.6f, 3.2f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.08f, 0.10f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.20f, 0.22f, 0.28f), 0f), new GradientColorKey(new Color(0.13f, 0.15f, 0.20f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.32f, 0.32f), new GradientAlphaKey(0.28f, 0.72f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.material = GetFogBankMat();
            ps.Play();
        }

        private void BuildLightning()
        {
            var go = new GameObject("DistantLightning");
            go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
            _lightningLight = go.AddComponent<Light>();
            _lightningLight.type = LightType.Directional;
            _lightningLight.color = new Color(0.75f, 0.85f, 1f);
            _lightningLight.intensity = 0f;
            _lightningLight.shadows = LightShadows.None;
            _nextLightningAt = Time.time + Random.Range(5f, 11f);
        }

        private void BuildStormAudio()
        {
            _stormAudio = gameObject.AddComponent<AudioSource>();
            _stormAudio.loop = true;
            _stormAudio.spatialBlend = 0f;
            _stormAudio.volume = 0.26f;
            _stormAudio.clip = GenerateRainAndWindClip();
            _stormAudio.Play();
        }

        private static AudioClip GenerateRainAndWindClip()
        {
            const int sr = 22050;
            const int seconds = 6;
            int samples = sr * seconds;
            float[] data = new float[samples];
            float windLp = 0f, windLp2 = 0f, rainLp = 0f;
            System.Random rng = new(1337);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sr;
                float gust = 0.45f + 0.45f * Mathf.Sin(t * (2f * Mathf.PI / seconds))
                           + 0.15f * Mathf.Sin(t * (4f * Mathf.PI / seconds));
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);

                float cutoff = Mathf.Lerp(0.014f, 0.05f, gust);
                windLp += (white - windLp) * cutoff;
                windLp2 += (windLp - windLp2) * cutoff;

                rainLp += (white - rainLp) * 0.28f;

                float mixed = windLp2 * 3.5f * gust + rainLp * 0.25f;
                data[i] = Mathf.Clamp(mixed, -0.85f, 0.85f);
            }

            var clip = AudioClip.Create("HorrorStormLoop", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static Material GetAshMat()
        {
            if (_ashMat != null) return _ashMat;
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            _ashMat = new Material(shader);
            _ashMat.mainTexture = BloodSplatterFx.CreateSoftCircleTexture(16);
            _ashMat.color = Color.white;
            return _ashMat;
        }

        private static Material GetFogBankMat()
        {
            if (_fogBankMat != null) return _fogBankMat;
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            _fogBankMat = new Material(shader);
            _fogBankMat.mainTexture = BloodSplatterFx.CreateSoftCircleTexture(32);
            _fogBankMat.color = Color.white;
            return _fogBankMat;
        }

        private static Material GetRainMat()
        {
            if (_rainMat != null) return _rainMat;
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            _rainMat = new Material(shader);
            _rainMat.color = new Color(0.82f, 0.88f, 0.98f, 0.58f);
            return _rainMat;
        }
    }

    public class SpookyTreeSway : MonoBehaviour
    {
        private Quaternion _baseRot;
        private float _seed;

        private void Awake()
        {
            _baseRot = transform.localRotation;
            _seed = Random.Range(0f, 100f);
        }

        private void Update()
        {
            float gust = Mathf.Sin(Time.time * 1.6f + _seed) * 2.8f + Mathf.Sin(Time.time * 3.5f + _seed) * 1.1f;
            transform.localRotation = _baseRot * Quaternion.Euler(gust * 0.5f, 0f, gust);
        }
    }
}
