using UnityEngine;

namespace Apocalypse.Effects
{
    /// <summary>
    /// Flickering CoD-Zombies style fire with flames, rising smoke, embers, and warm dynamic PointLight.
    /// Uses Sprites/Default so particles never turn magenta in WebGL.
    /// </summary>
    public class FireHazardFx : MonoBehaviour
    {
        [SerializeField] private float lightRange = 14f;
        [SerializeField] private float baseIntensity = 3.2f;
        [SerializeField] private float fireScale = 1f;

        private Light _light;
        private float _seed;
        private static Material _softParticleMat;

        private void Start()
        {
            _seed = Random.Range(0f, 100f);
            BuildLight();
            BuildFlames();
            BuildSmoke();
        }

        private void Update()
        {
            if (_light == null) return;
            float n = Mathf.PerlinNoise(_seed, Time.time * 9.5f);
            float n2 = Mathf.PerlinNoise(_seed + 31f, Time.time * 21f);
            _light.intensity = baseIntensity * (0.72f + n * 0.42f + n2 * 0.15f);
        }

        private void BuildLight()
        {
            var go = new GameObject("FireLight");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * (0.9f * fireScale);
            _light = go.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = new Color(1f, 0.42f, 0.08f);
            _light.range = lightRange * fireScale;
            _light.intensity = baseIntensity;
            _light.shadows = LightShadows.None;
        }

        private void BuildFlames()
        {
            var go = new GameObject("Flames");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * 0.15f;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f * fireScale, 2.8f * fireScale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.55f * fireScale, 1.15f * fireScale);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.75f, 0.15f, 0.9f),
                new Color(1f, 0.25f, 0.04f, 0.85f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;

            var emission = ps.emission;
            emission.rateOverTime = 24f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.radius = 0.35f * fireScale;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.9f, 0.35f), 0f),
                    new GradientColorKey(new Color(1f, 0.38f, 0.05f), 0.45f),
                    new GradientColorKey(new Color(0.45f, 0.05f, 0.02f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.95f, 0.15f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = grad;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.7f, 1f, 0.15f));

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.material = GetSoftParticleMat();
            ps.Play();
        }

        private void BuildSmoke()
        {
            var go = new GameObject("Smoke");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * (0.9f * fireScale);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.1f * fireScale, 2.0f * fireScale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.8f * fireScale, 1.8f * fireScale);
            main.startColor = new Color(0.08f, 0.07f, 0.09f, 0.42f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 32;

            var emission = ps.emission;
            emission.rateOverTime = 7f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 22f;
            shape.radius = 0.4f * fireScale;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.12f, 0.1f, 0.12f), 0f),
                    new GradientColorKey(new Color(0.05f, 0.05f, 0.06f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.38f, 0.25f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = grad;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.material = GetSoftParticleMat();
            ps.Play();
        }

        private static Material GetSoftParticleMat()
        {
            if (_softParticleMat != null) return _softParticleMat;
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            _softParticleMat = new Material(shader);
            _softParticleMat.mainTexture = BloodSplatterFx.CreateSoftCircleTexture(64);
            _softParticleMat.color = Color.white;
            return _softParticleMat;
        }
    }
}
