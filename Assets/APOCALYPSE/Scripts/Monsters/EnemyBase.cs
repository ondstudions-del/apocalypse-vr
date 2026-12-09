using Apocalypse.Audio;
using Apocalypse.Core;
using Apocalypse.Effects;
using Apocalypse.Optimization;
using Apocalypse.Player;
using UnityEngine;

namespace Apocalypse.Monsters
{
    /// <summary>
    /// Direct-approach horror zombie AI:
    /// - Advances straight toward the player from FRONT and SIDES ONLY (NO circling/orbiting, NEVER behind).
    /// - Uses pure guttural ZombieVoiceBank audio (zero legacy drum mp3s).
    /// - Supports volatile Exploding Gore Zombies that swell, rupture, and blast 3D brains, intestines & blood!
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class EnemyBase : MonoBehaviour, IDamageable, IPoolable
    {
        [SerializeField] private EnemyDefinition definition;
        [SerializeField] private float deathDespawnDelay = 3.6f;
        [SerializeField] private bool ambientRoamer;
        [SerializeField] private bool isFastRunner;
        [SerializeField] private float roamRadius = 18f;

        public EnemyDefinition Definition => definition;
        public float CurrentHealth { get; private set; }
        public bool IsAlive { get; private set; }
        public bool IsExploder { get; private set; }

        private Transform _target;
        private PlayerHealth _playerHealth;
        private float _nextAttackTime;
        private float _despawnAt = -1f;
        private float _nextMoanTime;
        private AudioSource _audio;
        private AudioSource _spatialVoiceSource;
        private Rigidbody _rb;
        private Collider _col;
        private EnemyAnimDriver _anim;
        private float _speedMul = 1f;
        private float _healthMul = 1f;
        private float _damageMul = 1f;
        private float _attackCooldownMul = 1f;
        private float _stumblePhase;
        private Vector3 _roamOrigin;
        private Vector3 _roamGoal;
        private float _nextRoamPick;
        private Vector3 _smoothedMoveDir = Vector3.forward;
        private Vector3 _lastProgressPos;
        private float _stuckTimer;
        private float _unstuckSideSign = 1f;
        private static readonly Collider[] _overlapBuf = new Collider[12];
        private static readonly RaycastHit[] _castBuf = new RaycastHit[8];

        // Exploding gore zombie state
        private bool _exploding;
        private float _explodeTimer;
        private Vector3 _baseScale = Vector3.one;
        private Light _exploderGlow;

        public System.Action<EnemyBase> Died;

        private void Awake()
        {
            _audio = GetComponent<AudioSource>();
            if (_audio == null) _audio = gameObject.AddComponent<AudioSource>();
            _audio.spatialBlend = 1f;
            _audio.minDistance = 2.5f;
            _audio.maxDistance = 32f;
            _audio.rolloffMode = AudioRolloffMode.Logarithmic;
            _audio.playOnAwake = false;

            _spatialVoiceSource = gameObject.AddComponent<AudioSource>();
            _spatialVoiceSource.spatialBlend = 1f;
            _spatialVoiceSource.minDistance = 2.5f;
            _spatialVoiceSource.maxDistance = 32f;
            _spatialVoiceSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _spatialVoiceSource.playOnAwake = false;

            _rb = GetComponent<Rigidbody>();
            if (_rb == null)
            {
                _rb = gameObject.AddComponent<Rigidbody>();
                _rb.isKinematic = true;
                _rb.useGravity = false;
            }

            _col = GetComponent<Collider>();
            _anim = GetComponent<EnemyAnimDriver>();
            if (_anim == null) _anim = gameObject.AddComponent<EnemyAnimDriver>();
            _baseScale = transform.localScale;
        }

        private void Start()
        {
            if (ambientRoamer && !IsAlive)
            {
                _roamOrigin = transform.position;
                IsAlive = true;
                _exploding = false;
                CurrentHealth = 55f;
                _stumblePhase = Random.Range(0f, Mathf.PI * 2f);
                var cat = isFastRunner ? EnemyCategory.FastMonster : EnemyCategory.HumanZombie;
                EnemyVisualFactory.Apply(gameObject, cat);
                IsExploder = name.ToLowerInvariant().Contains("bloated") || Random.value < 0.25f;
                SetupExploderVisual(IsExploder);
                _anim = GetComponent<EnemyAnimDriver>();
                _anim?.ResetState();
                PickNewRoamGoal();
                CacheTarget();
            }
        }

        public void Configure(EnemyDefinition def, float healthMul, float damageMul, float speedMul)
        {
            definition = def;
            _healthMul = healthMul;
            _damageMul = damageMul;
            _speedMul = speedMul;
        }

        public void ApplyWaveDifficulty(float waveHpMul, float waveDmgMul, float waveSpdMul, bool makeExploder,
            float attackCooldownMul = 1f, bool allowFastRunner = true)
        {
            _healthMul *= waveHpMul;
            _damageMul *= waveDmgMul;
            _speedMul *= waveSpdMul;
            _attackCooldownMul = Mathf.Clamp(attackCooldownMul, 0.7f, 2.5f);
            if (!allowFastRunner) isFastRunner = false;
            CurrentHealth = (definition != null ? definition.MaxHealth : 55f) * _healthMul;

            // Bloated zombies are ALWAYS gore exploders!
            bool bloatedVis = GetComponentInChildren<ZombieGlbClipSet>()?.variantName?.Contains("bloated") ?? false;
            IsExploder = makeExploder || bloatedVis;
            SetupExploderVisual(IsExploder);
        }

        public void SetupAmbient(bool fast, float radius = 18f)
        {
            ambientRoamer = true;
            isFastRunner = fast;
            roamRadius = radius;
        }

        public void OnSpawnFromPool()
        {
            IsAlive = true;
            _exploding = false;
            _explodeTimer = 0f;
            _despawnAt = -1f;
            _attackCooldownMul = 1f;
            _smoothedMoveDir = Vector3.zero;
            _lastProgressPos = transform.position;
            _stuckTimer = 0f;
            _unstuckSideSign = Random.value < 0.5f ? 1f : -1f;
            transform.localScale = _baseScale;
            _stumblePhase = Random.Range(0f, Mathf.PI * 2f);
            _nextMoanTime = Time.time + Random.Range(2f, 5.5f);
            _roamOrigin = transform.position;
            isFastRunner = (definition != null && definition.Category == EnemyCategory.FastMonster)
                           || Random.value < 0.38f;

            if (_col != null) _col.enabled = true;
            CurrentHealth = definition != null ? definition.MaxHealth * _healthMul : 55f;
            var cat = definition != null
                ? definition.Category
                : (isFastRunner ? EnemyCategory.FastMonster : EnemyCategory.HumanZombie);
            EnemyVisualFactory.Apply(gameObject, cat);

            bool bloatedVis = GetComponentInChildren<ZombieGlbClipSet>()?.variantName?.Contains("bloated") ?? false;
            IsExploder = bloatedVis || Random.value < 0.25f;
            SetupExploderVisual(IsExploder);

            _anim = GetComponent<EnemyAnimDriver>();
            _anim?.ResetState();
            CacheTarget();
            PickNewRoamGoal();
            gameObject.SetActive(true);
        }

        private void SetupExploderVisual(bool active)
        {
            if (active)
            {
                if (_exploderGlow == null)
                {
                    var glowGo = new GameObject("ExploderBloodGlow");
                    glowGo.transform.SetParent(transform, false);
                    glowGo.transform.localPosition = new Vector3(0f, 1.15f, 0.1f);
                    _exploderGlow = glowGo.AddComponent<Light>();
                    _exploderGlow.type = LightType.Point;
                    _exploderGlow.color = new Color(1f, 0.12f, 0.05f);
                    _exploderGlow.range = 3.2f;
                    _exploderGlow.intensity = 1.6f;
                    _exploderGlow.shadows = LightShadows.None;
                }
                _exploderGlow.enabled = true;
            }
            else if (_exploderGlow != null)
            {
                _exploderGlow.enabled = false;
            }
        }

        public void OnReturnToPool()
        {
            IsAlive = false;
            ZombieSpatialAudioDirector.ReleaseOwner(this);
            _exploding = false;
            transform.localScale = _baseScale;
            Died = null;
            gameObject.SetActive(false);
        }

        private void CacheTarget()
        {
            var player = FindAnyObjectByType<PlayerHealth>();
            if (player == null) return;
            _playerHealth = player;
            _target = player.transform;
        }

        private void PickNewRoamGoal()
        {
            Vector2 rnd = Random.insideUnitCircle * roamRadius;
            _roamGoal = _roamOrigin + new Vector3(rnd.x, 0f, rnd.y);
            _nextRoamPick = Time.time + Random.Range(3.5f, 7.5f);
        }

        private Vector3 GetPlayerFlatForward()
        {
            var cam = Camera.main;
            Vector3 fwd = cam != null ? cam.transform.forward : (_target != null ? _target.forward : Vector3.forward);
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            return fwd.normalized;
        }

        private void Update()
        {
            // Violent gore-explosion inflation animation before bursting into brains, intestines & blood!
            if (_exploding)
            {
                UpdateExplodingSequence();
                return;
            }

            if (!IsAlive)
            {
                if (_despawnAt > 0f && Time.time >= _despawnAt)
                    ReturnSelf();
                return;
            }

            if (IsExploder && _exploderGlow != null)
                _exploderGlow.intensity = 1.2f + 0.9f * Mathf.Abs(Mathf.Sin(Time.time * 5.5f));

            bool exploring = MapExplorerMode.Instance != null && MapExplorerMode.Instance.IsExploring;

            if (exploring || (_target == null && ambientRoamer))
            {
                UpdateRoaming();
                return;
            }

            if (_target == null)
            {
                CacheTarget();
                if (_target == null)
                {
                    UpdateRoaming();
                    return;
                }
            }

            ZombieSpatialAudioDirector.TickOwner(this);

            if (Time.time >= _nextMoanTime)
            {
                // Single-source 3D spatialized ZOMBIES SONIDO.mp3 distributed with unique slices/pitches per zombie!
                ZombieSpatialAudioDirector.TryPlayUnique3DSegment(this, _spatialVoiceSource, 0.9f);
                _nextMoanTime = Time.time + Random.Range(2.4f, 5.2f);
            }

            // Zombies ALWAYS walk continuously toward the player (NEVER teleport/pop when player rotates camera!)
            Vector3 toTarget = _target.position - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            float attackRange = definition != null ? definition.AttackRange : 1.85f;
            float baseSpeed = isFastRunner
                ? 3.45f
                : (definition != null ? Mathf.Clamp(definition.MoveSpeed, 1.35f, 2.05f) : 1.65f);

            _stumblePhase += Time.deltaTime * (isFastRunner ? 5.2f : 2.2f);
            float limp = isFastRunner ? 1f : (0.78f + 0.22f * Mathf.Abs(Mathf.Sin(_stumblePhase)));
            float speed = baseSpeed * _speedMul * limp;

            if (dist > attackRange)
            {
                Vector3 dir = toTarget.normalized;
                MoveWithObstacleAvoidance(dir, speed);
                _anim?.SetMoving(true, isFastRunner ? 1f : 0.55f);
            }
            else
            {
                _anim?.SetMoving(false, 0f);
                TryAttack();
            }
        }

        private bool IsSolidObstacle(Collider col)
        {
            if (col == null || col.isTrigger) return false;
            if (col == _col || col.transform.IsChildOf(transform)) return false;
            if (col.GetComponentInParent<EnemyBase>() != null) return false;
            if (col.GetComponentInParent<PlayerHealth>() != null) return false;
            string n = col.gameObject.name.ToLowerInvariant();
            if (n.Contains("ground") || n.Contains("asphalt") || n.Contains("road") || n.Contains("sidewalk")
                || n.Contains("blood") || n.Contains("stain") || n.Contains("floor"))
                return false;
            return true;
        }

        private bool IsPathBlocked(Vector3 origin, Vector3 dir, float checkDist, out Vector3 hitNormal)
        {
            hitNormal = Vector3.zero;
            int hits = Physics.SphereCastNonAlloc(origin, 0.40f, dir, _castBuf, checkDist, ~0, QueryTriggerInteraction.Ignore);
            float closest = float.MaxValue;
            bool blocked = false;
            for (int i = 0; i < hits; i++)
            {
                if (!IsSolidObstacle(_castBuf[i].collider)) continue;
                if (_castBuf[i].distance < closest)
                {
                    closest = _castBuf[i].distance;
                    hitNormal = _castBuf[i].normal;
                    hitNormal.y = 0f;
                    blocked = true;
                }
            }
            return blocked;
        }

        private void MoveWithObstacleAvoidance(Vector3 desiredDir, float speed)
        {
            desiredDir.y = 0f;
            if (desiredDir.sqrMagnitude < 0.001f) return;
            desiredDir.Normalize();

            // Anti-stuck watchdog: if zombie barely moved over 1.1s, flip lateral unstuck direction so it NEVER freezes!
            if ((transform.position - _lastProgressPos).sqrMagnitude > 0.09f)
            {
                _lastProgressPos = transform.position;
                _stuckTimer = 0f;
            }
            else
            {
                _stuckTimer += Time.deltaTime;
                if (_stuckTimer > 1.1f)
                {
                    _unstuckSideSign = -_unstuckSideSign;
                    _stuckTimer = 0f;
                    _lastProgressPos = transform.position;
                }
            }

            Vector3 probeOrigin = transform.position + Vector3.up * 0.9f;
            Vector3 chosenDir = desiredDir;

            if (IsPathBlocked(probeOrigin, desiredDir, 1.25f, out Vector3 normal))
            {
                // Smooth tangent wall-slide first, then multi-angle steering (zero heap allocs!)
                Vector3 slide = Vector3.ProjectOnPlane(desiredDir, normal.sqrMagnitude > 0.001f ? normal.normalized : Vector3.right);
                slide.y = 0f;
                if (slide.sqrMagnitude > 0.05f && !IsPathBlocked(probeOrigin, slide.normalized, 1.1f, out _))
                {
                    chosenDir = slide.normalized;
                }
                else
                {
                    float s = _unstuckSideSign;
                    float[] angles = { 35f * s, -35f * s, 68f * s, -68f * s, 100f * s, -100f * s };
                    bool found = false;
                    for (int i = 0; i < angles.Length; i++)
                    {
                        Vector3 cand = Quaternion.Euler(0f, angles[i], 0f) * desiredDir;
                        if (!IsPathBlocked(probeOrigin, cand, 1.15f, out _))
                        {
                            chosenDir = cand;
                            found = true;
                            break;
                        }
                    }
                    if (!found)
                        chosenDir = Quaternion.Euler(0f, 90f * s, 0f) * desiredDir;
                }
            }

            if (_smoothedMoveDir.sqrMagnitude < 0.001f) _smoothedMoveDir = chosenDir;
            _smoothedMoveDir = Vector3.Slerp(_smoothedMoveDir, chosenDir, 10f * Time.deltaTime).normalized;

            float step = speed * Time.deltaTime;
            transform.position += _smoothedMoveDir * step;
            ResolveSolidOverlaps();

            if (_smoothedMoveDir.sqrMagnitude > 0.001f)
            {
                var look = Quaternion.LookRotation(_smoothedMoveDir);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 7.5f * Time.deltaTime);
            }
        }

        private void ResolveSolidOverlaps()
        {
            if (_col == null) return;
            Vector3 center = transform.position + Vector3.up * 0.9f;
            int count = Physics.OverlapSphereNonAlloc(center, 0.52f, _overlapBuf, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var other = _overlapBuf[i];
                if (!IsSolidObstacle(other)) continue;
                if (Physics.ComputePenetration(_col, transform.position, transform.rotation,
                    other, other.transform.position, other.transform.rotation,
                    out Vector3 pushDir, out float pushDist))
                {
                    pushDir.y = 0f;
                    if (pushDir.sqrMagnitude > 0.0001f)
                        transform.position += pushDir.normalized * (pushDist + 0.03f);
                }
            }
        }

        private void UpdateExplodingSequence()
        {
            _explodeTimer += Time.deltaTime;
            float p = Mathf.Clamp01(_explodeTimer / 0.42f);

            // Swell & tremble violently right before bursting!
            float bloat = 1f + p * 0.48f;
            float shake = Mathf.Sin(_explodeTimer * 95f) * 0.06f * p;
            transform.localScale = new Vector3(_baseScale.x * bloat, _baseScale.y * (1f + p * 0.22f), _baseScale.z * bloat);
            transform.position += new Vector3(shake, 0f, -shake);

            if (_exploderGlow != null)
            {
                _exploderGlow.intensity = Mathf.Lerp(2f, 12f, p);
                _exploderGlow.range = Mathf.Lerp(3f, 8f, p);
            }

            // Spray warning arterial jets during swell
            if (_explodeTimer > 0.12f && Random.value < 0.45f)
                BloodSplatterFx.Spawn(transform.position + Vector3.up * 1.1f, Random.onUnitSphere, 14);

            if (p >= 1f)
            {
                DetonateGoreExplosion();
            }
        }

        private void DetonateGoreExplosion()
        {
            _exploding = false;
            Vector3 burstOrigin = transform.position + Vector3.up * 1.05f;

            // Hide intact zombie body as it violently bursts apart into brains, intestines & blood!
            for (int i = 0; i < transform.childCount; i++)
                transform.GetChild(i).gameObject.SetActive(false);

            // Spawn massive crimson gore explosion: flying 3D brains (sesos), intestines (tripas), gibs & huge blood pool!
            BloodSplatterFx.SpawnGoreExplosion(burstOrigin);
            Play(ZombieVoiceBank.GetGoreExplosion(), 1f);

            // Subtle camera shockwave if player is nearby
            if (_target != null && Vector3.Distance(transform.position, _target.position) < 9f)
                PlayerDamageFeedback.TriggerShockwave(transform.position);

            _despawnAt = Time.time + 0.6f;
        }

        private void UpdateRoaming()
        {
            if (Time.time >= _nextRoamPick) PickNewRoamGoal();
            Vector3 toGoal = _roamGoal - transform.position;
            toGoal.y = 0f;
            if (toGoal.magnitude < 1.2f)
            {
                PickNewRoamGoal();
                return;
            }

            _stumblePhase += Time.deltaTime * (isFastRunner ? 4.8f : 2.1f);
            float speed = isFastRunner ? 3.3f : 1.45f;
            Vector3 dir = toGoal.normalized;
            transform.position += dir * (speed * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 4f * Time.deltaTime);
            _anim?.SetMoving(true, isFastRunner ? 1f : 0.55f);
        }

        private void TryAttack()
        {
            if (Time.time < _nextAttackTime) return;
            float cd = (definition != null ? definition.AttackCooldown : 1.15f) * _attackCooldownMul;
            float dmg = (definition != null ? definition.AttackDamage : 10f) * _damageMul;
            _nextAttackTime = Time.time + cd;

            _anim?.TriggerAttack();
            Play(ZombieVoiceBank.GetAttackSnarl(), 0.92f);
            if (_playerHealth != null) _playerHealth.TakeDamage(dmg, transform.position);
        }

        public void ApplyDamage(float amount, Vector3 hitPoint, Vector3 hitDirection)
        {
            if (!IsAlive) return;
            CurrentHealth -= amount;
            Play(ZombieVoiceBank.GetHurtGrowl(), 0.85f);

            // Heavy crimson blood splatter burst + blood spray mist + floor splatter drops on every shot!
            BloodSplatterFx.Spawn(hitPoint, -hitDirection, 38);
            if (Random.value < 0.55f)
                BloodSplatterFx.SpawnBloodPool(new Vector3(hitPoint.x, 0f, hitPoint.z), Random.Range(0.55f, 1.05f));

            Vector3 push = hitDirection;
            push.y = 0f;
            if (push.sqrMagnitude > 0.001f)
                transform.position += push.normalized * 0.20f;

            if (CurrentHealth <= 0f)
                Die();
            else
                _anim?.TriggerHit();
        }

        private void Die()
        {
            IsAlive = false;
            ZombieSpatialAudioDirector.ReleaseOwner(this);
            ZombieAttackDirector.Instance?.ReleaseAttackSlot(this);
            if (_col != null) _col.enabled = false;

            int reward = definition != null ? definition.CoinReward : 10;
            if (GameManager.Instance != null)
                reward = Mathf.RoundToInt(reward * GameManager.Instance.ActiveDifficulty.RewardMul);

            GameEvents.RaiseEnemyKilled(reward);
            if (definition != null && definition.Category == EnemyCategory.Boss)
                GameEvents.RaiseBossDefeated();

            Died?.Invoke(this);

            if (IsExploder)
            {
                // Start violent swell -> gore explosion animation (brains, intestines, blood)!
                _exploding = true;
                _explodeTimer = 0f;
                Play(ZombieVoiceBank.GetAttackSnarl(), 1f);
                return;
            }

            _anim?.TriggerDeath();
            Play(ZombieVoiceBank.GetDeathGurgle(), 1f);
            _despawnAt = Time.time + deathDespawnDelay;
        }

        private void ReturnSelf()
        {
            // Re-enable children before returning to pool in case it exploded
            for (int i = 0; i < transform.childCount; i++)
                transform.GetChild(i).gameObject.SetActive(true);
            transform.localScale = _baseScale;

            var pool = ObjectPool.GetFor(gameObject);
            if (pool != null) pool.Release(gameObject);
            else if (ambientRoamer) Destroy(gameObject);
            else gameObject.SetActive(false);
        }

        private void Play(AudioClip clip, float volume)
        {
            if (clip == null || _audio == null) return;
            _audio.pitch = Random.Range(0.88f, 1.12f);
            _audio.PlayOneShot(clip, volume);
        }
    }
}
