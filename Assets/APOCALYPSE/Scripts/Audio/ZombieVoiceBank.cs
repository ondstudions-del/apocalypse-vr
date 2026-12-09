using UnityEngine;

namespace Apocalypse.Audio
{
    /// <summary>
    /// Procedural guttural zombie vocalizations (low groans, raspy attack snarls, hurt growls,
    /// death gurgles, and wet visceral gore explosions) — ZERO drums or music artifacts.
    /// </summary>
    public static class ZombieVoiceBank
    {
        private static AudioClip[] _groans;
        private static AudioClip _attackSnarl;
        private static AudioClip _hurtGrowl;
        private static AudioClip _deathGurgle;
        private static AudioClip _goreExplosion;

        public static AudioClip GetRandomGroan()
        {
            EnsureBuilt();
            return _groans[Random.Range(0, _groans.Length)];
        }

        public static AudioClip GetAttackSnarl()
        {
            EnsureBuilt();
            return _attackSnarl;
        }

        public static AudioClip GetHurtGrowl()
        {
            EnsureBuilt();
            return _hurtGrowl;
        }

        public static AudioClip GetDeathGurgle()
        {
            EnsureBuilt();
            return _deathGurgle;
        }

        public static AudioClip GetGoreExplosion()
        {
            EnsureBuilt();
            return _goreExplosion;
        }

        private static void EnsureBuilt()
        {
            if (_groans != null) return;
            _groans = new[]
            {
                BuildVocal("ZombieGroan_1", 1.35f, 92f, 64f, 0.55f, 101),
                BuildVocal("ZombieGroan_2", 1.15f, 76f, 52f, 0.65f, 202),
                BuildVocal("ZombieGroan_3", 1.55f, 108f, 70f, 0.50f, 303),
            };
            _attackSnarl = BuildVocal("ZombieAttackSnarl", 0.58f, 155f, 88f, 0.88f, 404);
            _hurtGrowl = BuildVocal("ZombieHurtGrowl", 0.38f, 130f, 75f, 0.78f, 505);
            _deathGurgle = BuildVocal("ZombieDeathGurgle", 1.10f, 118f, 40f, 0.82f, 606);
            _goreExplosion = BuildGoreBurstClip();
        }

        private static AudioClip BuildVocal(string name, float dur, float startFreq, float endFreq, float rasp, int seed)
        {
            const int sr = 22050;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            System.Random rng = new(seed);
            float phase = 0f, lp1 = 0f, lp2 = 0f;

            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float t = i / (float)sr;

                float env = Mathf.Sin(u * Mathf.PI);
                env = Mathf.Pow(Mathf.Clamp01(env), 0.65f);

                float f = Mathf.Lerp(startFreq, endFreq, u) + Mathf.Sin(t * 17f) * 6f;
                phase += (2f * Mathf.PI * f) / sr;

                float vocal = Mathf.Sin(phase) + 0.55f * Mathf.Sin(phase * 2.03f) + 0.35f * Mathf.Sin(phase * 3.07f);
                vocal = (float)System.Math.Tanh(vocal * 1.6);

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp1 += (white - lp1) * 0.14f;
                lp2 += (lp1 - lp2) * 0.18f;

                float gurgle = 0.65f + 0.35f * Mathf.Sin(t * 36f);
                float sample = (vocal * (1f - rasp * 0.45f) + lp2 * rasp * 2.8f) * gurgle * env;
                data[i] = Mathf.Clamp(sample * 0.75f, -0.92f, 0.92f);
            }

            var clip = AudioClip.Create(name, n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildGoreBurstClip()
        {
            const int sr = 22050;
            const float dur = 0.95f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            System.Random rng = new(777);
            float lp = 0f, lp2 = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);

                // Heavy wet rupture boom + squelching gore spray
                float boom = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(95f, 28f, Mathf.Clamp01(t * 3f)) * t) * Mathf.Exp(-t * 6.5f) * 0.7f;
                lp += (white - lp) * 0.22f;
                lp2 += (lp - lp2) * 0.16f;
                float squelch = lp2 * Mathf.Exp(-t * 3.2f) * (1.2f + 0.8f * Mathf.Sin(t * 72f));
                float splatter = white * Mathf.Exp(-t * 5.0f) * 0.35f * (0.5f + 0.5f * Mathf.Sin(t * 140f));

                data[i] = Mathf.Clamp((boom + squelch * 1.8f + splatter) * 0.9f, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create("ZombieGoreExplosion", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
