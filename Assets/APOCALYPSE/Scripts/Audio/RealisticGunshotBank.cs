using System;
using UnityEngine;

namespace Apocalypse.Weapons
{
    /// <summary>
    /// Synthesizes realistic, punchy tactical rifle & shotgun gunshots (zero legacy arcade clips):
    /// - Supersonic muzzle crack transient (0-5ms)
    /// - Deep chest-thumping barrel pressure wave with soft-clipped gunpowder burst (2-55ms)
    /// - Crisp metallic bolt-carrier mechanical snap (38-85ms)
    /// - Ruined-city concrete early reflections & dark exponential tail (50-420ms)
    /// Generates 5 randomized variations so automatic/burst fire sounds authentic and alive.
    /// </summary>
    public static class RealisticGunshotBank
    {
        private const int SampleRate = 44100;
        private static AudioClip[] _rifleShots;
        private static AudioClip[] _shotgunShots;

        public static AudioClip GetShot(WeaponCategory category)
        {
            EnsureInitialized();
            if (category == WeaponCategory.Shotgun)
                return _shotgunShots[UnityEngine.Random.Range(0, _shotgunShots.Length)];
            return _rifleShots[UnityEngine.Random.Range(0, _rifleShots.Length)];
        }

        private static void EnsureInitialized()
        {
            if (_rifleShots != null) return;

            _rifleShots = new AudioClip[5];
            for (int i = 0; i < _rifleShots.Length; i++)
                _rifleShots[i] = BuildGunshot($"SFX_RealisticRifle_{i}", false, 1337 + i * 271);

            _shotgunShots = new AudioClip[3];
            for (int i = 0; i < _shotgunShots.Length; i++)
                _shotgunShots[i] = BuildGunshot($"SFX_RealisticShotgun_{i}", true, 7919 + i * 313);
        }

        private static AudioClip BuildGunshot(string name, bool heavyShotgun, int seed)
        {
            float dur = heavyShotgun ? 0.56f : 0.44f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            float[] data = new float[n];
            var rng = new System.Random(seed);

            // Slight per-shot tonal & timing jitter so bursts feel natural
            float pitchJitter = 0.94f + (float)rng.NextDouble() * 0.12f;
            float lpState = 0f;
            float hpPrevIn = 0f;
            float hpPrevOut = 0f;
            float echoLp = 0f;

            // Pre-build raw crack + blast buffer first so we can tap real street reflections
            float[] dry = new float[n];

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);

                // High-pass filtered noise for supersonic air crack
                float hp = 0.86f * (hpPrevOut + white - hpPrevIn);
                hpPrevIn = white;
                hpPrevOut = hp;

                // Low-pass filtered noise for gunpowder body
                float lpCutoff = heavyShotgun ? 0.19f : 0.28f;
                lpState += lpCutoff * (white - lpState);

                // 1) Supersonic muzzle crack (instant razor-sharp attack 0..6ms)
                float crackEnv = Mathf.Exp(-t * (heavyShotgun ? 180f : 260f));
                float crack = (hp * 1.15f + white * 0.45f) * crackEnv;

                // 2) Barrel pressure wave / chest thump (pitch drops rapidly from ~165Hz -> 42Hz)
                float startHz = (heavyShotgun ? 125f : 175f) * pitchJitter;
                float endHz = heavyShotgun ? 34f : 48f;
                float sweepPhase = 2f * Mathf.PI * (endHz * t + (startHz - endHz) * (1f - Mathf.Exp(-t * 48f)) / 48f);
                float thumpEnv = Mathf.Exp(-t * (heavyShotgun ? 22f : 34f)) * Mathf.Clamp01(t / 0.0012f);
                float thump = Mathf.Sin(sweepPhase) * thumpEnv * (heavyShotgun ? 1.15f : 0.92f);

                // 3) Mid-range propellant roar (5..90ms)
                float roarEnv = Mathf.Exp(-t * (heavyShotgun ? 15f : 24f)) * Mathf.Clamp01(t / 0.002f);
                float roar = lpState * roarEnv * (heavyShotgun ? 1.65f : 1.35f);

                // 4) Metallic rifle bolt-carrier snap (subtle mechanical clack around 38..65ms)
                float bolt = 0f;
                if (!heavyShotgun && t > 0.032f && t < 0.095f)
                {
                    float bt = t - 0.032f;
                    float boltEnv = Mathf.Exp(-bt * 95f) * Mathf.Clamp01(bt / 0.0015f);
                    bolt = (Mathf.Sin(2f * Mathf.PI * 2650f * pitchJitter * bt) * 0.55f
                          + Mathf.Sin(2f * Mathf.PI * 4180f * pitchJitter * bt) * 0.45f
                          + hp * 0.35f) * boltEnv * 0.16f;
                }

                // Soft-clip saturation for authentic high-SPL gunshot punch
                float raw = crack * 1.35f + thump + roar + bolt;
                dry[i] = (float)Math.Tanh(raw * 1.75f);
            }

            // 5) Urban street early reflections + dark canyon reverb tail
            int d1 = Mathf.RoundToInt(0.052f * SampleRate);
            int d2 = Mathf.RoundToInt(0.114f * SampleRate);
            int d3 = Mathf.RoundToInt(0.186f * SampleRate);
            int d4 = Mathf.RoundToInt(0.258f * SampleRate);

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float refl = 0f;
                if (i >= d1) refl += dry[i - d1] * 0.26f;
                if (i >= d2) refl += dry[i - d2] * 0.18f;
                if (i >= d3) refl += dry[i - d3] * 0.12f;
                if (i >= d4) refl += dry[i - d4] * 0.07f;

                // Low-pass the street reflections so distant echoes sound warm & realistic
                echoLp += 0.14f * (refl - echoLp);

                float tailFade = Mathf.Clamp01((dur - t) / 0.06f);
                float mixed = (dry[i] + echoLp * 0.9f) * tailFade;
                data[i] = Mathf.Clamp(mixed * 0.92f, -0.98f, 0.98f);
            }

            var clip = AudioClip.Create(name, n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
