using Apocalypse.Effects;
using UnityEngine;

namespace Apocalypse.Weapons
{
    /// <summary>
    /// Realistic firearm shooting animation: dynamic barrel-to-crosshair convergence,
    /// fast high-velocity bullet projectile streaking straight out of the barrel tip to exact hit point,
    /// 3D fiery muzzle flash burst + gunsmoke puff, spinning brass shell ejection, charging-handle kick,
    /// recoil rise, and magazine reload animation.
    /// </summary>
    public class WeaponFeedback : MonoBehaviour
    {
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private Light muzzleLight;
        [SerializeField] private AudioSource impactAudio;
        [SerializeField] private AudioClip impactClip;
        [SerializeField] private float recoilDegrees = 2.4f;
        [SerializeField] private float recoilRecover = 14f;

        private Transform _view;
        private Transform _gunPivot;
        private Transform _ejectionPort;
        private Transform _magTransform;
        private Transform _chargingHandle;
        private Transform _leftHand;
        private Transform _muzzleFlashRoot;
        private Vector3 _restPos;
        private Quaternion _restLocal;
        private Vector3 _magRestPos;
        private Vector3 _chRestPos;
        private Vector3 _leftHandRestPos;

        private float _recoil;
        private float _boltKick;
        private float _flashUntil;
        private float _reloadTimer;
        private float _reloadDuration;

        private static Material _flashMat;
        private static Material _tracerMat;
        private static Material _casingMat;
        private static Material _smokeMat;

        private void Start()
        {
            _view = transform;
            _restPos = _view.localPosition;
            _restLocal = _view.localRotation;

            var rv = GetComponent<RealisticWeaponView>();
            if (rv != null)
            {
                if (rv.MuzzleTip != null) muzzlePoint = rv.MuzzleTip;
                _ejectionPort = rv.EjectionPort;
                _magTransform = rv.MagazineTransform;
                _chargingHandle = rv.ChargingHandleTransform;
                _leftHand = rv.LeftHandTransform;
                _gunPivot = rv.GunPivot;
                if (_magTransform != null) _magRestPos = _magTransform.localPosition;
                if (_chargingHandle != null) _chRestPos = _chargingHandle.localPosition;
                if (_leftHand != null) _leftHandRestPos = _leftHand.localPosition;
            }

            if (muzzlePoint == null)
            {
                var t = transform.Find("RealisticGun/MuzzleTip") ?? transform.Find("RealisticGun") ?? transform;
                muzzlePoint = new GameObject("Muzzle").transform;
                muzzlePoint.SetParent(t, false);
                muzzlePoint.localPosition = new Vector3(0f, 0.03f, 0.50f);
            }

            if (muzzleLight == null)
            {
                var go = new GameObject("MuzzleLight");
                go.transform.SetParent(muzzlePoint, false);
                muzzleLight = go.AddComponent<Light>();
                muzzleLight.type = LightType.Point;
                muzzleLight.range = 6.5f;
                muzzleLight.intensity = 0f;
                muzzleLight.color = new Color(1f, 0.80f, 0.35f);
                muzzleLight.shadows = LightShadows.None;
            }

            BuildMuzzleFlashMesh();

            if (impactAudio == null)
            {
                impactAudio = gameObject.AddComponent<AudioSource>();
                impactAudio.playOnAwake = false;
                impactAudio.spatialBlend = 0f;
            }
        }

        public void SetImpactClip(AudioClip clip) => impactClip = clip;

        public void PlayFire(Vector3 origin, Vector3 direction, bool hit, Vector3 hitPoint)
        {
            _recoil = recoilDegrees;
            _boltKick = 1f;
            _flashUntil = Time.time + 0.055f;

            if (muzzleLight != null) muzzleLight.intensity = 6.0f;

            if (_muzzleFlashRoot != null)
            {
                _muzzleFlashRoot.gameObject.SetActive(true);
                _muzzleFlashRoot.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                _muzzleFlashRoot.localScale = Vector3.one * Random.Range(0.85f, 1.25f);
            }

            // Compute exact straight barrel-to-target trajectory
            Vector3 start = muzzlePoint != null ? muzzlePoint.position : (origin + direction * 0.55f);
            Vector3 target = hit ? hitPoint : (origin + direction * 55f);

            // Prevent backwards tracer if target is ultra-close to camera
            if (Vector3.Dot(target - start, direction) < 0.25f)
                target = start + direction * 12f;

            SpawnAnimatedBullet(start, target);
            SpawnMuzzleSmoke(start, direction);
            SpawnEjectedCasing();

            if (hit && impactClip != null && impactAudio != null)
                impactAudio.PlayOneShot(impactClip, 0.72f);
        }

        public void PlayReload(float duration)
        {
            _reloadDuration = Mathf.Max(0.4f, duration);
            _reloadTimer = _reloadDuration;
            if (_magTransform == null)
            {
                var rv = GetComponent<RealisticWeaponView>();
                if (rv != null && rv.MagazineTransform != null)
                {
                    _magTransform = rv.MagazineTransform;
                    _magRestPos = _magTransform.localPosition;
                }
            }
        }

        private void Update()
        {
            // Keep gun barrel naturally converged toward the center crosshair target
            UpdateBarrelConvergence();

            if (_reloadTimer > 0f)
            {
                _reloadTimer = Mathf.Max(0f, _reloadTimer - Time.deltaTime);
                float p = 1f - (_reloadTimer / _reloadDuration);

                float tilt = Mathf.Sin(p * Mathf.PI);
                _view.localRotation = _restLocal * Quaternion.Euler(20f * tilt, -16f * tilt, 30f * tilt);
                _view.localPosition = _restPos + new Vector3(-0.04f * tilt, -0.08f * tilt, -0.03f * tilt);

                if (_magTransform != null)
                {
                    float magDrop = (p > 0.14f && p < 0.76f)
                        ? Mathf.Sin(((p - 0.14f) / 0.62f) * Mathf.PI)
                        : 0f;
                    _magTransform.localPosition = _magRestPos + new Vector3(0f, -0.22f * magDrop, 0f);
                    if (_leftHand != null)
                        _leftHand.localPosition = _leftHandRestPos + new Vector3(0.03f * magDrop, -0.18f * magDrop, -0.10f * magDrop);
                }

                if (_chargingHandle != null && p > 0.78f)
                {
                    float rack = Mathf.Sin(((p - 0.78f) / 0.22f) * Mathf.PI);
                    _chargingHandle.localPosition = _chRestPos + new Vector3(0f, 0f, -0.06f * rack);
                }
                return;
            }

            if (_magTransform != null) _magTransform.localPosition = _magRestPos;
            if (_leftHand != null) _leftHand.localPosition = Vector3.Lerp(_leftHand.localPosition, _leftHandRestPos, 14f * Time.deltaTime);

            if (_boltKick > 0.01f)
            {
                _boltKick = Mathf.MoveTowards(_boltKick, 0f, 18f * Time.deltaTime);
                if (_chargingHandle != null)
                    _chargingHandle.localPosition = _chRestPos + new Vector3(0f, 0f, -0.045f * _boltKick);
            }
            else if (_chargingHandle != null)
            {
                _chargingHandle.localPosition = _chRestPos;
            }

            Vector2 btAim = VR.WebVrStereoController.BtAimAngles;
            Quaternion btRot = Quaternion.Euler(-btAim.y, btAim.x, 0f);

            if (_recoil > 0.01f)
            {
                _recoil = Mathf.MoveTowards(_recoil, 0f, recoilRecover * Time.deltaTime);
                _view.localRotation = _restLocal * btRot * Quaternion.Euler(-_recoil * 1.15f, Random.Range(-0.25f, 0.25f), 0f);
                _view.localPosition = _restPos + new Vector3(0f, _recoil * 0.003f, -_recoil * 0.016f);
            }
            else
            {
                _view.localPosition = Vector3.Lerp(_view.localPosition, _restPos, 14f * Time.deltaTime);
                _view.localRotation = Quaternion.Slerp(_view.localRotation, _restLocal * btRot, 14f * Time.deltaTime);
            }

            if (Time.time > _flashUntil)
            {
                if (_muzzleFlashRoot != null && _muzzleFlashRoot.gameObject.activeSelf)
                    _muzzleFlashRoot.gameObject.SetActive(false);
                if (muzzleLight != null && muzzleLight.intensity > 0f)
                    muzzleLight.intensity = Mathf.MoveTowards(muzzleLight.intensity, 0f, 110f * Time.deltaTime);
            }
        }

        private void UpdateBarrelConvergence()
        {
            if (_gunPivot == null || _reloadTimer > 0f) return;
            var cam = Camera.main;
            if (cam == null) return;

            Vector3 aimDir = VR.WebVrStereoController.GetAimDirection(cam.transform);
            Vector3 aimPoint = cam.transform.position + aimDir * 28f;
            if (Physics.Raycast(cam.transform.position, aimDir, out RaycastHit hit, 55f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance > 2.2f)
                    aimPoint = hit.point;
            }

            Vector3 dirToAim = (aimPoint - _gunPivot.position).normalized;
            Quaternion targetWorldRot = Quaternion.LookRotation(dirToAim, cam.transform.up);
            _gunPivot.rotation = Quaternion.Slerp(_gunPivot.rotation, targetWorldRot, 18f * Time.deltaTime);
        }

        private void BuildMuzzleFlashMesh()
        {
            EnsureMaterials();
            var root = new GameObject("MuzzleFlash3D").transform;
            root.SetParent(muzzlePoint, false);
            root.localPosition = new Vector3(0f, 0f, 0.03f);
            root.gameObject.SetActive(false);

            // Bright core + 3 crossed fiery flash petals pointing straight along barrel (+Z)
            MakeFlashPart(root, "Core", PrimitiveType.Sphere, new Vector3(0f, 0f, 0.03f), new Vector3(0.06f, 0.06f, 0.14f), Quaternion.identity);
            MakeFlashPart(root, "FlareH", PrimitiveType.Cube, new Vector3(0f, 0f, 0.08f), new Vector3(0.16f, 0.015f, 0.18f), Quaternion.identity);
            MakeFlashPart(root, "FlareV", PrimitiveType.Cube, new Vector3(0f, 0f, 0.08f), new Vector3(0.015f, 0.16f, 0.18f), Quaternion.identity);
            MakeFlashPart(root, "FlareD", PrimitiveType.Cube, new Vector3(0f, 0f, 0.07f), new Vector3(0.13f, 0.015f, 0.15f), Quaternion.Euler(0f, 0f, 45f));

            _muzzleFlashRoot = root;
        }

        private static void MakeFlashPart(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Quaternion rot)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            Destroy(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = _flashMat;
        }

        private static void SpawnAnimatedBullet(Vector3 start, Vector3 end)
        {
            EnsureMaterials();
            var go = new GameObject("BulletStreak");
            go.transform.position = start;
            var streak = go.AddComponent<BulletStreakFx>();
            streak.Initialize(start, end, _tracerMat);
        }

        private static void SpawnMuzzleSmoke(Vector3 pos, Vector3 dir)
        {
            EnsureMaterials();
            var go = new GameObject("MuzzleSmoke");
            go.transform.position = pos + dir * 0.05f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.2f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startColor = new Color(0.75f, 0.75f, 0.78f, 0.28f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 5) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.02f;
            go.transform.rotation = Quaternion.LookRotation(dir);

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.material = _smokeMat;
            ps.Play();
        }

        private void SpawnEjectedCasing()
        {
            if (_ejectionPort == null) return;
            EnsureMaterials();
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "BrassCasing";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = _ejectionPort.position;
            go.transform.rotation = _ejectionPort.rotation * Quaternion.Euler(0f, 0f, 90f);
            go.transform.localScale = new Vector3(0.009f, 0.022f, 0.009f);
            go.GetComponent<MeshRenderer>().sharedMaterial = _casingMat;

            var casing = go.AddComponent<ShellCasingFx>();
            Vector3 vel = _ejectionPort.right * Random.Range(1.8f, 2.8f)
                        + _ejectionPort.up * Random.Range(1.1f, 1.8f)
                        - _ejectionPort.forward * Random.Range(0.2f, 0.6f);
            casing.Launch(vel);
        }

        private static void EnsureMaterials()
        {
            if (_flashMat != null) return;
            var unlit = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            _flashMat = new Material(unlit) { color = new Color(1f, 0.86f, 0.35f, 0.95f) };
            _tracerMat = new Material(unlit) { color = Color.white };

            _smokeMat = new Material(unlit);
            _smokeMat.mainTexture = BloodSplatterFx.CreateSoftCircleTexture(16);
            _smokeMat.color = new Color(0.8f, 0.8f, 0.85f, 0.35f);

            _casingMat = new Material(lit);
            var brass = new Color(0.85f, 0.68f, 0.25f);
            _casingMat.color = brass;
            if (_casingMat.HasProperty("_BaseColor")) _casingMat.SetColor("_BaseColor", brass);
            if (_casingMat.HasProperty("_Metallic")) _casingMat.SetFloat("_Metallic", 0.9f);
            if (_casingMat.HasProperty("_Smoothness")) _casingMat.SetFloat("_Smoothness", 0.7f);
        }
    }

    /// <summary>
    /// High-velocity animated glowing bullet streak traveling strictly from barrel tip to target impact point.
    /// </summary>
    public class BulletStreakFx : MonoBehaviour
    {
        private Vector3 _start;
        private Vector3 _dir;
        private float _totalDist;
        private float _traveled;
        private float _speed = 175f;
        private float _streakLength = 2.6f;
        private LineRenderer _lr;

        public void Initialize(Vector3 start, Vector3 end, Material mat)
        {
            _start = start;
            Vector3 delta = end - start;
            _totalDist = Mathf.Max(0.4f, delta.magnitude);
            _dir = delta / _totalDist;
            _traveled = 0f;

            _lr = gameObject.AddComponent<LineRenderer>();
            _lr.positionCount = 2;
            _lr.useWorldSpace = true;
            _lr.startWidth = 0.008f;
            _lr.endWidth = 0.022f;
            _lr.material = mat;
            _lr.startColor = new Color(1f, 0.48f, 0.08f, 0.08f);
            _lr.endColor = new Color(1f, 0.96f, 0.68f, 1f);

            UpdateLine();
        }

        private void Update()
        {
            _traveled += _speed * Time.deltaTime;
            if (_traveled - _streakLength >= _totalDist)
            {
                Destroy(gameObject);
                return;
            }
            UpdateLine();
        }

        private void UpdateLine()
        {
            float head = Mathf.Min(_traveled + 0.8f, _totalDist);
            float tail = Mathf.Max(0f, head - _streakLength);
            _lr.SetPosition(0, _start + _dir * tail);
            _lr.SetPosition(1, _start + _dir * head);
        }
    }

    public class ShellCasingFx : MonoBehaviour
    {
        private Vector3 _vel;
        private Vector3 _spin;
        private float _life = 0.75f;

        public void Launch(Vector3 velocity)
        {
            _vel = velocity;
            _spin = new Vector3(Random.Range(380f, 760f), Random.Range(240f, 520f), Random.Range(-420f, 420f));
        }

        private void Update()
        {
            _life -= Time.deltaTime;
            if (_life <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            _vel.y -= 9.8f * Time.deltaTime;
            transform.position += _vel * Time.deltaTime;
            transform.Rotate(_spin * Time.deltaTime, Space.Self);
        }
    }
}
