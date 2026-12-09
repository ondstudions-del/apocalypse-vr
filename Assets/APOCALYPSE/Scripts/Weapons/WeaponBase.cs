using Apocalypse.Core;
using Apocalypse.Monsters;
using UnityEngine;

namespace Apocalypse.Weapons
{
    public class WeaponBase : MonoBehaviour
    {
        [SerializeField] private WeaponDefinition definition;
        [SerializeField] private Transform muzzle;

        public WeaponDefinition Definition => definition;
        public int Magazine { get; private set; }
        public int Reserve { get; private set; }
        public bool IsReloading { get; private set; }
        public bool IsAutomatic => true;

        private float _nextFireTime;
        private float _reloadEndTime;
        private int _burstRemaining;
        private float _nextBurstShotAt;
        private Vector3 _burstOrigin;
        private Vector3 _burstDir;
        private LayerMask _burstMask;
        private AudioSource _audio;
        private WeaponFeedback _feedback;

        private void Awake()
        {
            _audio = GetComponent<AudioSource>();
            if (_audio == null) _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;
            _audio.dopplerLevel = 0f;

            _feedback = GetComponent<WeaponFeedback>();
            if (_feedback == null) _feedback = gameObject.AddComponent<WeaponFeedback>();

            if (GetComponent<RealisticWeaponView>() == null)
                gameObject.AddComponent<RealisticWeaponView>();

            if (definition != null)
            {
                // Infinite ammo: magazine & reserve never run dry!
                Magazine = 999;
                Reserve = 999;
            }
        }

        private void OnEnable()
        {
            if (definition != null)
                GameEvents.RaiseWeaponChanged(definition.WeaponId);
            RaiseAmmo();
        }

        private void Update()
        {
            if (IsReloading)
            {
                if (Time.time >= _reloadEndTime)
                    FinishReload();
                return;
            }

            // Process remaining rounds in current 3-round burst (ráfaga)
            if (_burstRemaining > 0 && Time.time >= _nextBurstShotAt)
            {
                _burstRemaining--;
                _nextBurstShotAt = Time.time + 0.065f;
                var cam = Camera.main;
                Vector3 org = cam != null ? cam.transform.position : _burstOrigin;
                Vector3 dir = cam != null ? cam.transform.forward : _burstDir;
                if (FireSingleRound(org, dir, _burstMask, out bool hit))
                {
                    GameManager.Instance?.RegisterShotFired();
                    if (hit) GameManager.Instance?.RegisterShotHit();
                }
            }
        }

        public void BindDefinition(WeaponDefinition def)
        {
            definition = def;
            Magazine = 999;
            Reserve = 999;
            RaiseAmmo();
        }

        public bool TryFire(Vector3 origin, Vector3 direction, LayerMask mask, out bool scoredHit)
        {
            scoredHit = false;
            if (definition == null) return false;
            if (Time.time < _nextFireTime) return false;

            // Infinite bullets: never block firing or force reload!
            IsReloading = false;
            Magazine = 999;
            Reserve = 999;

            // Start a crisp 3-round burst (ráfaga): 1st shot now + 2 rapid follow-ups
            _nextFireTime = Time.time + 0.28f;
            _burstOrigin = origin;
            _burstDir = direction;
            _burstMask = mask;
            _burstRemaining = 2;
            _nextBurstShotAt = Time.time + 0.065f;

            return FireSingleRound(origin, direction, mask, out scoredHit);
        }

        private bool FireSingleRound(Vector3 origin, Vector3 direction, LayerMask mask, out bool scoredHit)
        {
            scoredHit = false;
            Magazine = 999;
            Reserve = 999;
            PlayFireSound();
            RaiseAmmo();

            Vector3 lastHit = origin + direction * definition.Range;
            int pellets = Mathf.Max(1, definition.Pellets);
            for (int i = 0; i < pellets; i++)
            {
                Vector3 dir = ApplySpread(direction, definition.SpreadDegrees * 0.65f, definition.Accuracy);
                if (definition.Hitscan)
                {
                    if (FireHitscan(origin, dir, mask, out Vector3 hitPoint))
                    {
                        scoredHit = true;
                        lastHit = hitPoint;
                    }
                }
            }

            _feedback?.PlayFire(origin, direction, scoredHit, lastHit);
            return true;
        }

        public void StartReload()
        {
            // Infinite ammo: no reload interruption needed!
            Magazine = 999;
            Reserve = 999;
            IsReloading = false;
            RaiseAmmo();
        }

        public void AddReserveAmmo(int amount)
        {
            if (definition == null) return;
            int maxRes = Mathf.Max(180, definition.MaxReserveAmmo);
            Reserve = Mathf.Min(maxRes, Reserve + amount);
            RaiseAmmo();
        }

        private void FinishReload()
        {
            int magCap = Mathf.Max(24, definition.MagazineSize);
            int need = magCap - Magazine;
            int take = Mathf.Min(need, Reserve);
            Magazine += take;
            Reserve -= take;
            IsReloading = false;
            RaiseAmmo();
        }

        private bool FireHitscan(Vector3 origin, Vector3 direction, LayerMask mask, out Vector3 hitPoint)
        {
            hitPoint = origin + direction * definition.Range;
            float range = definition.Range;

            bool hitSomething = Physics.Raycast(origin, direction, out RaycastHit hit, range, mask,
                QueryTriggerInteraction.Collide);
            if (!hitSomething || hit.collider.GetComponentInParent<IDamageable>() == null)
            {
                // Generous bullet magnetism against zombies so moving targets register reliably
                if (Physics.SphereCast(origin, 0.22f, direction, out RaycastHit sphereHit, range, mask,
                        QueryTriggerInteraction.Collide)
                    && sphereHit.collider.GetComponentInParent<IDamageable>() != null)
                {
                    hit = sphereHit;
                    hitSomething = true;
                }
            }

            if (hitSomething)
            {
                hitPoint = hit.point;
                var damageable = hit.collider.GetComponentInParent<IDamageable>();
                if (damageable != null)
                {
                    // High-impact tactical rifle damage (2.2x boost)
                    damageable.ApplyDamage(definition.Damage * 2.2f, hit.point, direction);
                    return true;
                }

                if (definition.ExplosionRadius > 0f)
                    ApplyExplosion(hit.point);
            }

            return false;
        }

        private void ApplyExplosion(Vector3 point)
        {
            var cols = Physics.OverlapSphere(point, definition.ExplosionRadius);
            foreach (var c in cols)
            {
                var d = c.GetComponentInParent<IDamageable>();
                if (d == null) continue;
                float dist = Vector3.Distance(point, c.transform.position);
                float falloff = 1f - Mathf.Clamp01(dist / definition.ExplosionRadius);
                d.ApplyDamage(definition.ExplosionDamage * falloff, point, Vector3.up);
            }
        }

        private static Vector3 ApplySpread(Vector3 direction, float spreadDegrees, float accuracy)
        {
            float spread = spreadDegrees * (1.2f - accuracy);
            return Quaternion.Euler(
                Random.Range(-spread, spread),
                Random.Range(-spread, spread),
                0f) * direction;
        }

        private void Play(AudioClip clip)
        {
            if (clip == null || _audio == null) return;
            _audio.pitch = Random.Range(0.94f, 1.06f);
            _audio.PlayOneShot(clip);
        }

        private void PlayFireSound()
        {
            if (definition == null || _audio == null) return;
            // Always use our realistic procedural tactical gunshot (legacy FireClip removed)
            var clip = RealisticGunshotBank.GetShot(definition.Category);
            if (clip == null) return;
            _audio.pitch = Random.Range(0.95f, 1.05f);
            float vol = definition.Category == WeaponCategory.Shotgun ? 1.0f : 0.92f;
            _audio.PlayOneShot(clip, vol);
        }

        private void RaiseAmmo() => GameEvents.RaiseAmmoChanged(Magazine, Reserve);
    }
}
