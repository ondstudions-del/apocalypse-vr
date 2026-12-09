using UnityEngine;

namespace Apocalypse.Effects
{
    /// <summary>
    /// Visceral horror blood & gore system:
    /// - Heavy crimson blood bursts & mist on every bullet hit
    /// - Expanding wet crimson ground blood pools
    /// - Explosive gore rupture for exploding zombies: flying 3D brains (sesos),
    ///   coiled intestines (tripas), fleshy gore chunks, bone shards & giant blood puddles!
    /// </summary>
    public static class BloodSplatterFx
    {
        private static Material _bloodMat;
        private static Material _poolMat;
        private static Material _brainMat;
        private static Material _intestineMat;
        private static Material _fleshMat;
        private static Material _boneMat;

        public static void Spawn(Vector3 position, Vector3 normal, int count = 34)
        {
            var go = new GameObject("BloodSplatter");
            go.transform.position = position;
            if (normal.sqrMagnitude > 0.001f)
                go.transform.rotation = Quaternion.LookRotation(normal);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.28f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.90f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 7.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.24f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.52f, 0.005f, 0.005f, 0.98f),
                new Color(0.92f, 0.03f, 0.02f, 0.94f));
            main.gravityModifier = 1.75f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(64, count + 24);
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count, (short)(count + 14)) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 38f;
            shape.radius = 0.09f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1.15f, 1f, 0.22f));

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.material = GetBloodMaterial();
            rend.renderMode = ParticleSystemRenderMode.Billboard;

            ps.Play();
            Object.Destroy(go, 1.6f);
        }

        public static void SpawnBloodPool(Vector3 groundPosition, float customScale = -1f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "BloodPool";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.position = new Vector3(groundPosition.x, 0.035f + Random.Range(0f, 0.01f), groundPosition.z);
            go.transform.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
            go.transform.localScale = Vector3.one * 0.28f;

            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = GetPoolMaterial();

            float target = customScale > 0f ? customScale : Random.Range(1.7f, 2.8f);
            var grower = go.AddComponent<BloodPoolGrower>();
            grower.Init(target, 20f);
        }

        /// <summary>
        /// Full gruesome zombie explosion:
        /// - Massive radial blood & red mist explosion
        /// - Giant central blood pool + 4 satellite splash pools
        /// - 3D flying brains (sesos), coiled intestines (tripas), flesh chunks & rib shards!
        /// </summary>
        public static void SpawnGoreExplosion(Vector3 burstPos)
        {
            EnsureGoreMaterials();

            // 1) Massive 360-degree blood droplet + crimson mist explosion
            var go = new GameObject("GoreBloodExplosion");
            go.transform.position = burstPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.4f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 11.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.42f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.45f, 0.005f, 0.005f, 0.98f),
                new Color(0.95f, 0.04f, 0.02f, 0.95f));
            main.gravityModifier = 1.85f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 140;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 95, 130) });

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.35f;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.material = GetBloodMaterial();
            ps.Play();
            Object.Destroy(go, 2.2f);

            // 2) Giant crimson central blood pool + 4 surrounding splash puddles
            Vector3 floor = new Vector3(burstPos.x, 0f, burstPos.z);
            SpawnBloodPool(floor, Random.Range(3.2f, 4.4f));
            for (int i = 0; i < 4; i++)
            {
                Vector2 rnd = Random.insideUnitCircle.normalized * Random.Range(1.4f, 3.2f);
                SpawnBloodPool(floor + new Vector3(rnd.x, 0f, rnd.y), Random.Range(0.9f, 1.8f));
            }

            // 3) 3D Flying Brains (sesos) — multi-lobed bumpy pink-crimson brain chunks
            for (int b = 0; b < 5; b++)
            {
                var brain = new GameObject($"GoreBrain_{b}");
                brain.transform.position = burstPos + Vector3.up * 0.35f + Random.insideUnitSphere * 0.25f;
                for (int l = 0; l < 3; l++)
                {
                    var lobe = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Object.Destroy(lobe.GetComponent<Collider>());
                    lobe.transform.SetParent(brain.transform, false);
                    lobe.transform.localPosition = new Vector3((l - 1) * 0.055f, (l % 2) * 0.02f, Random.Range(-0.02f, 0.02f));
                    lobe.transform.localScale = new Vector3(0.095f, 0.075f, 0.11f);
                    lobe.GetComponent<MeshRenderer>().sharedMaterial = _brainMat;
                }
                LaunchGib(brain, RandomOutwardVel(4.5f, 8.2f, 4.2f, 7.2f), true);
            }

            // 4) 3D Flying Intestines (tripas) — coiled segmented fleshy red-pink ropes
            for (int t = 0; t < 6; t++)
            {
                var gut = new GameObject($"GoreIntestine_{t}");
                gut.transform.position = burstPos + Random.insideUnitSphere * 0.3f;
                for (int seg = 0; seg < 4; seg++)
                {
                    var s = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    Object.Destroy(s.GetComponent<Collider>());
                    s.transform.SetParent(gut.transform, false);
                    float a = seg * 1.15f;
                    s.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.08f, seg * 0.02f, Mathf.Sin(a) * 0.09f);
                    s.transform.localRotation = Quaternion.Euler(Random.Range(40f, 90f), a * 55f, Random.Range(-30f, 30f));
                    s.transform.localScale = new Vector3(0.052f, 0.105f, 0.052f);
                    s.GetComponent<MeshRenderer>().sharedMaterial = _intestineMat;
                }
                LaunchGib(gut, RandomOutwardVel(3.8f, 7.6f, 3.2f, 6.2f), true);
            }

            // 5) Torn Flesh Chunks & Rib Bone Shards
            for (int f = 0; f < 9; f++)
            {
                bool isBone = f >= 6;
                var piece = GameObject.CreatePrimitive(isBone ? PrimitiveType.Cube : PrimitiveType.Sphere);
                piece.name = isBone ? $"GoreRib_{f}" : $"GoreFlesh_{f}";
                Object.Destroy(piece.GetComponent<Collider>());
                piece.transform.position = burstPos + Random.insideUnitSphere * 0.3f;
                piece.transform.localScale = isBone
                    ? new Vector3(0.035f, 0.025f, Random.Range(0.18f, 0.28f))
                    : new Vector3(Random.Range(0.08f, 0.16f), Random.Range(0.06f, 0.13f), Random.Range(0.09f, 0.17f));
                piece.GetComponent<MeshRenderer>().sharedMaterial = isBone ? _boneMat : _fleshMat;
                LaunchGib(piece, RandomOutwardVel(4.2f, 9.2f, 3.5f, 7.5f), false);
            }
        }

        private static Vector3 RandomOutwardVel(float minHoriz, float maxHoriz, float minUp, float maxUp)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            float h = Random.Range(minHoriz, maxHoriz);
            return new Vector3(dir.x * h, Random.Range(minUp, maxUp), dir.y * h);
        }

        private static void LaunchGib(GameObject go, Vector3 vel, bool leaveBloodSplats)
        {
            var gib = go.AddComponent<GoreGibPhysics>();
            gib.Launch(vel, leaveBloodSplats);
        }

        private static void EnsureGoreMaterials()
        {
            if (_brainMat != null) return;
            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _brainMat = CreateWetLit(lit, new Color(0.68f, 0.34f, 0.36f), 0.82f);      // bloody pink-grey brain tissue
            _intestineMat = CreateWetLit(lit, new Color(0.56f, 0.12f, 0.15f), 0.88f);  // glossy dark-pink intestines
            _fleshMat = CreateWetLit(lit, new Color(0.38f, 0.02f, 0.02f), 0.85f);      // torn wet crimson muscle
            _boneMat = CreateWetLit(lit, new Color(0.76f, 0.71f, 0.60f), 0.35f);       // pale blood-stained ribs
        }

        private static Material CreateWetLit(Shader shader, Color c, float smoothness)
        {
            var m = new Material(shader);
            m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            return m;
        }

        private static Material GetBloodMaterial()
        {
            if (_bloodMat != null) return _bloodMat;
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            _bloodMat = new Material(shader);
            _bloodMat.mainTexture = CreateSoftCircleTexture(32);
            _bloodMat.color = Color.white;
            return _bloodMat;
        }

        private static Material GetPoolMaterial()
        {
            if (_poolMat != null) return _poolMat;
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            _poolMat = new Material(shader);
            _poolMat.mainTexture = CreateSoftCircleTexture(64);
            _poolMat.color = new Color(0.42f, 0.008f, 0.008f, 0.94f);
            return _poolMat;
        }

        internal static Texture2D CreateSoftCircleTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - r + 0.5f) / r;
                    float dy = (y - r + 0.5f) / r;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }
    }

    /// <summary>
    /// Lightweight ballistic bounce physics for flying brains, intestines, and gore chunks.
    /// </summary>
    public class GoreGibPhysics : MonoBehaviour
    {
        private Vector3 _vel;
        private Vector3 _spin;
        private bool _leaveSplat;
        private bool _settled;
        private float _age;
        private int _bounces;

        public void Launch(Vector3 velocity, bool leaveSplat)
        {
            _vel = velocity;
            _leaveSplat = leaveSplat;
            _spin = new Vector3(Random.Range(-420f, 420f), Random.Range(-380f, 380f), Random.Range(-420f, 420f));
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age > 14f)
            {
                Destroy(gameObject);
                return;
            }
            if (_settled) return;

            _vel.y -= 15.5f * Time.deltaTime;
            transform.position += _vel * Time.deltaTime;
            transform.Rotate(_spin * Time.deltaTime, Space.Self);

            if (transform.position.y <= 0.06f)
            {
                Vector3 p = transform.position;
                p.y = 0.06f;
                transform.position = p;

                if (_bounces == 0 && _leaveSplat)
                    BloodSplatterFx.SpawnBloodPool(p, Random.Range(0.45f, 0.85f));

                _bounces++;
                _vel.y = Mathf.Abs(_vel.y) * 0.32f;
                _vel.x *= 0.52f;
                _vel.z *= 0.52f;
                _spin *= 0.45f;

                if (_bounces >= 3 || _vel.sqrMagnitude < 0.25f)
                    _settled = true;
            }
        }
    }

    public class BloodPoolGrower : MonoBehaviour
    {
        private float _targetScale = 1.8f;
        private float _lifetime = 16f;
        private float _age;

        public void Init(float targetScale, float lifetime)
        {
            _targetScale = targetScale;
            _lifetime = lifetime;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float growT = Mathf.Clamp01(_age / 1.6f);
            float s = Mathf.Lerp(0.28f, _targetScale, 1f - (1f - growT) * (1f - growT));
            transform.localScale = new Vector3(s, s * 0.85f, 1f);
            if (_age >= _lifetime) Destroy(gameObject);
        }
    }
}
