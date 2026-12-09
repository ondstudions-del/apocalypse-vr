using Apocalypse.Effects;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Apocalypse.Monsters
{
    /// <summary>
    /// Drives zombie animations for all 3 rig types:
    /// 1) Real skinned GLB zombies via PlayableGraph (Idle/Walk/Crawl/Run/Attack/Hit/Death clips)
    /// 2) Static realistic GLB zombies (procedural walk sway, lunge, hit flinch, multi-stage death collapse)
    /// 3) Procedural jointed rig fallback.
    /// </summary>
    public class EnemyAnimDriver : MonoBehaviour
    {
        // PlayableGraph skeletal animation state
        private Animator _glbAnimator;
        private ZombieGlbClipSet _clipSet;
        private Transform _glbRoot;
        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;
        private AnimationClipPlayable _curPlayable;
        private AnimationClipPlayable _prevPlayable;
        private AnimationClip _activeClip;
        private float _clipTime;
        private float _prevClipTime;
        private float _blendWeight = 1f;
        private bool _activeLoop = true;
        private bool _graphValid;

        // Procedural / static mesh state
        private Transform _rig;
        private Transform _body;
        private Transform _head;
        private Transform _armL, _elbowL;
        private Transform _armR, _elbowR;
        private Transform _legL, _kneeL;
        private Transform _legR, _kneeR;

        private float _phase;
        private float _normSpeed;
        private bool _moving;
        private bool _dead;
        private float _attackTimer;
        private float _hitTimer;
        private float _deathTimer;
        private float _nextBleedSpurt;
        private float _twitchSeed;
        private float _fallSideDir = 1f;

        public void BindGlbRig(Transform visualRoot, Animator animator, ZombieGlbClipSet clipSet)
        {
            CleanupGraph();
            ClearJointedRefs();

            _glbRoot = visualRoot;
            _glbAnimator = animator;
            _clipSet = clipSet;
            _rig = visualRoot;

            if (_glbAnimator != null && _clipSet != null && _clipSet.HasAnyClip)
            {
                _graph = PlayableGraph.Create($"ZombieAnim_{name}");
                _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var output = AnimationPlayableOutput.Create(_graph, "AnimOut", _glbAnimator);
                _mixer = AnimationMixerPlayable.Create(_graph, 2);
                output.SetSourcePlayable(_mixer);
                _graph.Play();
                _graphValid = true;

                var startClip = _clipSet.idleClip ?? _clipSet.walkClip ?? _clipSet.crawlClip;
                if (startClip != null)
                    SwitchClip(startClip, true, 0f);
            }
        }

        public void BindJointedRig(
            Transform rig, Transform body, Transform head,
            Transform armL, Transform elbowL, Transform armR, Transform elbowR,
            Transform legL, Transform kneeL, Transform legR, Transform kneeR)
        {
            CleanupGraph();
            _glbRoot = null;
            _glbAnimator = null;
            _clipSet = null;

            _rig = rig;
            _body = body;
            _head = head;
            _armL = armL; _elbowL = elbowL;
            _armR = armR; _elbowR = elbowR;
            _legL = legL; _kneeL = kneeL;
            _legR = legR; _kneeR = kneeR;
        }

        private void ClearJointedRefs()
        {
            _body = _head = _armL = _elbowL = _armR = _elbowR = _legL = _kneeL = _legR = _kneeR = null;
        }

        public void SetMoving(bool moving, float normalizedSpeed)
        {
            _moving = moving && !_dead;
            _normSpeed = normalizedSpeed;
        }

        public void TriggerAttack()
        {
            if (_dead) return;
            _attackTimer = 0.55f;
            if (_graphValid && _clipSet != null)
            {
                var clip = (Random.value < 0.35f && _clipSet.biteClip != null)
                    ? _clipSet.biteClip
                    : (_clipSet.attackClip ?? _clipSet.biteClip);
                if (clip != null) SwitchClip(clip, false, 0.10f);
            }
        }

        public void TriggerHit()
        {
            if (_dead) return;
            _hitTimer = 0.28f;
            if (_graphValid && _clipSet != null && _clipSet.hitClip != null && _attackTimer <= 0f)
                SwitchClip(_clipSet.hitClip, false, 0.06f);
        }

        public void TriggerDeath()
        {
            if (_dead) return;
            _dead = true;
            _moving = false;
            _attackTimer = 0f;
            _hitTimer = 0f;
            _deathTimer = 0f;
            _nextBleedSpurt = 0.06f;
            _fallSideDir = Random.value < 0.5f ? -1f : 1f;

            if (_graphValid && _clipSet != null && _clipSet.deathClip != null)
                SwitchClip(_clipSet.deathClip, false, 0.08f);

            // Dramatic arterial blood burst & expanding dark crimson pool
            BloodSplatterFx.SpawnBloodPool(transform.position);
            BloodSplatterFx.Spawn(transform.position + Vector3.up * 1.05f, Vector3.up, 34);
        }

        public void ResetState()
        {
            _dead = false;
            _moving = false;
            _attackTimer = 0f;
            _hitTimer = 0f;
            _deathTimer = 0f;
            _phase = Random.Range(0f, Mathf.PI * 2f);
            _twitchSeed = Random.Range(0f, 100f);

            if (_rig != null)
            {
                _rig.localPosition = Vector3.zero;
                _rig.localRotation = Quaternion.identity;
            }

            if (_graphValid && _clipSet != null)
            {
                var startClip = _clipSet.idleClip ?? _clipSet.walkClip ?? _clipSet.crawlClip;
                if (startClip != null) SwitchClip(startClip, true, 0f);
            }
        }

        private void OnDisable() => CleanupGraph();
        private void OnDestroy() => CleanupGraph();

        private void CleanupGraph()
        {
            if (_graphValid && _graph.IsValid())
                _graph.Destroy();
            _graphValid = false;
            _activeClip = null;
        }

        private void SwitchClip(AnimationClip clip, bool loop, float fadeTime)
        {
            if (!_graphValid || clip == null) return;
            if (_activeClip == clip && loop) return;

            if (_prevPlayable.IsValid())
            {
                _mixer.DisconnectInput(1);
                _prevPlayable.Destroy();
            }

            if (_curPlayable.IsValid() && fadeTime > 0.001f)
            {
                _mixer.DisconnectInput(0);
                _prevPlayable = _curPlayable;
                _prevClipTime = _clipTime;
                _mixer.ConnectInput(1, _prevPlayable, 0);
                _blendWeight = 0f;
            }
            else
            {
                if (_curPlayable.IsValid())
                {
                    _mixer.DisconnectInput(0);
                    _curPlayable.Destroy();
                }
                _blendWeight = 1f;
            }

            _curPlayable = AnimationClipPlayable.Create(_graph, clip);
            _curPlayable.SetApplyFootIK(false);
            _curPlayable.SetApplyPlayableIK(false);
            _curPlayable.SetTime(0d);
            _mixer.ConnectInput(0, _curPlayable, 0);

            _activeClip = clip;
            _activeLoop = loop;
            _clipTime = 0f;

            _mixer.SetInputWeight(0, _blendWeight);
            _mixer.SetInputWeight(1, 1f - _blendWeight);
        }

        private void Update()
        {
            if (_rig == null) return;

            if (_graphValid)
            {
                UpdateSkinnedGlb();
                return;
            }

            if (_body == null)
            {
                UpdateStaticGlbMesh();
                return;
            }

            UpdateProceduralRig();
        }

        private void UpdateSkinnedGlb()
        {
            float dt = Time.deltaTime;

            if (_dead)
            {
                _deathTimer += dt;
                // If GLB has a real Death clip, play it once and hold final fallen corpse pose.
                // Also apply subtle sinking settle after 2.6s + arterial blood spurts.
                if (_clipSet.deathClip == null)
                {
                    ApplyFallbackDeathCollapse(_glbRoot, _deathTimer);
                }
                else
                {
                    if (_activeClip != _clipSet.deathClip)
                        SwitchClip(_clipSet.deathClip, false, 0.06f);
                    // Gentle sink into wet asphalt near despawn so despawn looks seamless
                    if (_deathTimer > 2.9f)
                    {
                        float sinkT = Mathf.Clamp01((_deathTimer - 2.9f) / 0.7f);
                        _glbRoot.localPosition = new Vector3(0f, -0.45f * sinkT, 0f);
                    }
                }
                EmitDeathBloodSpurts();
            }
            else
            {
                if (_attackTimer > 0f) _attackTimer -= dt;
                if (_hitTimer > 0f) _hitTimer -= dt;

                if (_attackTimer <= 0f && _hitTimer <= 0f)
                {
                    AnimationClip desired;
                    if (!_moving)
                    {
                        desired = _clipSet.idleClip ?? _clipSet.walkClip ?? _clipSet.crawlClip;
                    }
                    else if (_clipSet.isCrawler && _clipSet.crawlClip != null)
                    {
                        desired = _clipSet.crawlClip;
                    }
                    else if (_normSpeed >= 0.78f && _clipSet.runClip != null)
                    {
                        desired = _clipSet.runClip;
                    }
                    else
                    {
                        desired = _clipSet.walkClip ?? _clipSet.runClip ?? _clipSet.crawlClip ?? _clipSet.idleClip;
                    }

                    if (desired != null && desired != _activeClip)
                        SwitchClip(desired, true, 0.18f);
                }
            }

            // Advance active clip cleanly with explicit loop/clamp timing
            if (_curPlayable.IsValid() && _activeClip != null)
            {
                float len = Mathf.Max(0.05f, _activeClip.length);
                float rate = _dead ? 1.05f : (_moving ? Mathf.Lerp(0.95f, 1.32f, _normSpeed) : 1.0f);
                _clipTime += dt * rate;
                float t = _activeLoop ? (_clipTime % len) : Mathf.Min(_clipTime, len - 0.001f);
                _curPlayable.SetTime(t);
            }

            if (_blendWeight < 1f)
            {
                _blendWeight = Mathf.MoveTowards(_blendWeight, 1f, dt * 6.5f);
                _mixer.SetInputWeight(0, _blendWeight);
                _mixer.SetInputWeight(1, 1f - _blendWeight);
                if (_prevPlayable.IsValid())
                {
                    _prevClipTime += dt;
                    _prevPlayable.SetTime(_prevClipTime);
                }
            }

            _graph.Evaluate(0f);
        }

        private void UpdateStaticGlbMesh()
        {
            if (_dead)
            {
                _deathTimer += Time.deltaTime;
                ApplyFallbackDeathCollapse(_rig, _deathTimer);
                EmitDeathBloodSpurts();
                return;
            }

            float dt = Time.deltaTime;
            float freq = Mathf.Lerp(4.2f, 9.5f, _normSpeed);
            _phase += dt * (_moving ? freq : 1.8f);

            float bob = _moving ? Mathf.Abs(Mathf.Sin(_phase)) * Mathf.Lerp(0.055f, 0.11f, _normSpeed) : 0.015f;
            float swayZ = Mathf.Sin(_phase) * (_moving ? 7.5f : 2.0f);
            float hunchX = _moving ? Mathf.Lerp(8f, 18f, _normSpeed) : 4f;

            float lungeZ = 0f;
            if (_attackTimer > 0f)
            {
                _attackTimer -= dt;
                float t = 1f - Mathf.Clamp01(_attackTimer / 0.55f);
                float s = Mathf.Sin(t * Mathf.PI);
                hunchX += s * 22f;
                lungeZ = s * 0.35f;
            }

            if (_hitTimer > 0f)
            {
                _hitTimer -= dt;
                float s = Mathf.Clamp01(_hitTimer / 0.28f);
                hunchX -= s * 16f;
                lungeZ -= s * 0.14f;
            }

            _rig.localPosition = new Vector3(0f, bob, lungeZ);
            _rig.localRotation = Quaternion.Euler(hunchX, Mathf.Sin(_phase * 0.5f) * 6f, swayZ);
        }

        private void UpdateProceduralRig()
        {
            if (_dead)
            {
                _deathTimer += Time.deltaTime;
                ApplyFallbackDeathCollapse(_rig, _deathTimer);
                float eased = Mathf.Clamp01(_deathTimer / 0.58f);
                if (_armL != null) _armL.localRotation = Quaternion.Euler(-35f * eased, 0f, -45f * eased);
                if (_armR != null) _armR.localRotation = Quaternion.Euler(-25f * eased, 0f, 45f * eased);
                if (_kneeL != null) _kneeL.localRotation = Quaternion.Euler(24f * eased, 0f, 0f);
                if (_kneeR != null) _kneeR.localRotation = Quaternion.Euler(18f * eased, 0f, 0f);
                EmitDeathBloodSpurts();
                return;
            }

            float freq = Mathf.Lerp(3.8f, 10.2f, _normSpeed);
            _phase += Time.deltaTime * (_moving ? freq : 1.6f);

            float legAmp = _moving ? Mathf.Lerp(26f, 48f, _normSpeed) : 2f;
            float sinL = Mathf.Sin(_phase);
            float sinR = Mathf.Sin(_phase + Mathf.PI);

            if (_legL != null) _legL.localRotation = Quaternion.Euler(sinL * legAmp, 0f, 0f);
            if (_kneeL != null)
            {
                float bendL = _moving ? Mathf.Max(0f, -Mathf.Cos(_phase)) * Mathf.Lerp(32f, 58f, _normSpeed) : 6f;
                _kneeL.localRotation = Quaternion.Euler(bendL, 0f, 0f);
            }

            if (_legR != null) _legR.localRotation = Quaternion.Euler(sinR * legAmp, 0f, 0f);
            if (_kneeR != null)
            {
                float bendR = _moving ? Mathf.Max(0f, -Mathf.Cos(_phase + Mathf.PI)) * Mathf.Lerp(32f, 58f, _normSpeed) : 6f;
                _kneeR.localRotation = Quaternion.Euler(bendR, 0f, 0f);
            }

            float hunch = _moving ? Mathf.Lerp(14f, 28f, _normSpeed) : 10f;
            if (_hitTimer > 0f)
            {
                _hitTimer -= Time.deltaTime;
                hunch -= Mathf.Clamp01(_hitTimer / 0.28f) * 20f;
            }

            float limpRoll = Mathf.Sin(_phase) * (_moving ? 9f : 2.5f) + 4f;
            float twistY = Mathf.Sin(_phase) * (_moving ? 8f : 1.5f);
            float bob = _moving ? Mathf.Abs(Mathf.Sin(_phase)) * Mathf.Lerp(0.05f, 0.10f, _normSpeed) : 0.01f;
            if (_body != null)
            {
                _body.localRotation = Quaternion.Euler(hunch, twistY, limpRoll);
                _body.localPosition = new Vector3(0f, 0.86f + bob, 0f);
            }

            float twitch = Mathf.PerlinNoise(_twitchSeed, Time.time * 4.5f) > 0.78f
                ? Mathf.Sin(Time.time * 32f) * 14f
                : 0f;
            if (_head != null)
                _head.localRotation = Quaternion.Euler(-hunch * 0.45f, Mathf.Sin(_phase * 0.6f) * 12f, 10f + twitch);

            float attackSlash = 0f;
            if (_attackTimer > 0f)
            {
                _attackTimer -= Time.deltaTime;
                float t = 1f - Mathf.Clamp01(_attackTimer / 0.55f);
                attackSlash = Mathf.Sin(t * Mathf.PI) * 65f;
            }

            float armBasePitch = _moving ? Mathf.Lerp(-68f, -85f, _normSpeed) : -52f;
            float armSwing = Mathf.Sin(_phase) * (_moving ? 14f : 4f);
            if (_armL != null) _armL.localRotation = Quaternion.Euler(armBasePitch + armSwing + attackSlash, 6f, -8f);
            if (_elbowL != null) _elbowL.localRotation = Quaternion.Euler(-22f - Mathf.Abs(armSwing) * 0.5f, 0f, 0f);

            if (_armR != null) _armR.localRotation = Quaternion.Euler(armBasePitch - armSwing + attackSlash, -6f, 8f);
            if (_elbowR != null) _elbowR.localRotation = Quaternion.Euler(-26f - Mathf.Abs(armSwing) * 0.5f, 0f, 0f);
        }

        private void ApplyFallbackDeathCollapse(Transform target, float t)
        {
            if (target == null) return;
            // Stage 1 (0..0.18s): violent stagger back & knees buckle
            // Stage 2 (0.18..0.62s): heavy gravity slam backward onto the street
            // Stage 3 (0.62..0.82s): subtle impact bounce settle
            // Stage 4 (2.9..3.6s): sink into wet ground before pool return
            float pitch;
            float roll;
            float y;
            float z;

            if (t < 0.18f)
            {
                float p = t / 0.18f;
                pitch = Mathf.Lerp(0f, -22f, p);
                roll = Mathf.Lerp(0f, 8f * _fallSideDir, p);
                y = Mathf.Lerp(0f, -0.14f, p);
                z = Mathf.Lerp(0f, -0.22f, p);
            }
            else if (t < 0.62f)
            {
                float p = (t - 0.18f) / 0.44f;
                float accel = p * p;
                pitch = Mathf.Lerp(-22f, -90f, accel);
                roll = Mathf.Lerp(8f * _fallSideDir, 18f * _fallSideDir, accel);
                y = Mathf.Lerp(-0.14f, 0.16f, accel);
                z = Mathf.Lerp(-0.22f, -0.68f, accel);
            }
            else
            {
                float bounce = t < 0.82f ? Mathf.Sin(((t - 0.62f) / 0.20f) * Mathf.PI) * 6f : 0f;
                float sink = t > 2.9f ? Mathf.Clamp01((t - 2.9f) / 0.7f) * 0.45f : 0f;
                pitch = -90f + bounce;
                roll = 18f * _fallSideDir;
                y = 0.16f + bounce * 0.01f - sink;
                z = -0.68f;
            }

            target.localRotation = Quaternion.Euler(pitch, 0f, roll);
            target.localPosition = new Vector3(0f, y, z);
        }

        private void EmitDeathBloodSpurts()
        {
            if (_deathTimer < 2.2f && _deathTimer >= _nextBleedSpurt)
            {
                _nextBleedSpurt = _deathTimer + Random.Range(0.24f, 0.42f);
                Vector3 chest = transform.position + new Vector3(Random.Range(-0.28f, 0.28f), 0.18f, Random.Range(-0.28f, 0.28f));
                BloodSplatterFx.Spawn(chest, Vector3.up, 14);
            }
        }
    }
}
