using Apocalypse.Core;
using Apocalypse.SaveSystem;
using UnityEngine;

namespace Apocalypse.Audio
{
    /// <summary>
    /// Eerie, spine-chilling horror soundtrack with ZERO drums or percussion:
    /// dark minor orchestral horror strings, haunting lonely piano/music-box notes echoing in the fog,
    /// ghostly breathy choir swells, and chilling CoD-style round-start bells.
    /// Also silences any legacy drum/combat AudioSources that might exist in scenes.
    /// </summary>
    public class AudioDirector : MonoBehaviour
    {
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioClip menuMusic;
        [SerializeField] private AudioClip waveMusic;
        [SerializeField] private AudioClip bossMusic;
        [SerializeField] private AudioClip gameOverStinger;

        private AudioSource _stingerSource;
        private static AudioClip _creepyHorrorMusic;
        private static AudioClip _waveBellClip;
        private static AudioClip _waveClearClip;

        private void Awake()
        {
            // Clear any legacy serialized drum clips so they can NEVER play
            menuMusic = null;
            waveMusic = null;
            bossMusic = null;

            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.playOnAwake = false;
                musicSource.spatialBlend = 0f;
            }

            _stingerSource = gameObject.AddComponent<AudioSource>();
            _stingerSource.loop = false;
            _stingerSource.playOnAwake = false;
            _stingerSource.spatialBlend = 0f;

            SilenceLegacyDrumSources();
            ApplyVolumes();
            PlayCreepyHorrorMusic();
        }

        private void OnEnable()
        {
            GameEvents.StateChanged += OnState;
            GameEvents.BossSpawned += OnBoss;
            GameEvents.WaveStarted += OnWave;
            GameEvents.WaveCleared += OnWaveCleared;
        }

        private void OnDisable()
        {
            GameEvents.StateChanged -= OnState;
            GameEvents.BossSpawned -= OnBoss;
            GameEvents.WaveStarted -= OnWave;
            GameEvents.WaveCleared -= OnWaveCleared;
        }

        public void ApplyVolumes()
        {
            var s = SaveService.Instance != null ? SaveService.Instance.Data.Settings : null;
            float master = s != null ? s.MasterVolume : 1f;
            float music = s != null ? s.MusicVolume : 0.72f;
            AudioListener.volume = master;
            if (musicSource != null) musicSource.volume = music * 0.62f;
            if (_stingerSource != null) _stingerSource.volume = music * 0.75f;
        }

        private void SilenceLegacyDrumSources()
        {
            foreach (var src in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if (src == musicSource || src == _stingerSource || src.clip == null) continue;
                string cn = src.clip.name.ToLowerInvariant();
                if (cn.Contains("music") || cn.Contains("drum") || cn.Contains("beat") || cn.Contains("loop"))
                {
                    src.Stop();
                    src.clip = null;
                }
            }
        }

        private void OnState(GameState prev, GameState next)
        {
            SilenceLegacyDrumSources();
            PlayCreepyHorrorMusic();
        }

        private void OnBoss() => PlayWaveBell();

        private void OnWave(int wave)
        {
            PlayCreepyHorrorMusic();
            PlayWaveBell();
        }

        private void OnWaveCleared(int wave)
        {
            if (_waveClearClip == null) _waveClearClip = GenerateWaveClearChime();
            if (_stingerSource != null) _stingerSource.PlayOneShot(_waveClearClip, 0.85f);
        }

        private void PlayWaveBell()
        {
            if (_waveBellClip == null) _waveBellClip = GenerateHauntedWaveBell();
            if (_stingerSource != null) _stingerSource.PlayOneShot(_waveBellClip, 0.9f);
        }

        private void PlayCreepyHorrorMusic()
        {
            if (musicSource == null) return;
            if (_creepyHorrorMusic == null)
                _creepyHorrorMusic = GenerateCreepyHorrorSoundtrack();
            if (musicSource.clip == _creepyHorrorMusic && musicSource.isPlaying) return;
            musicSource.loop = true;
            musicSource.clip = _creepyHorrorMusic;
            musicSource.Play();
        }

        /// <summary>
        /// 24-second seamless dark horror soundtrack:
        /// - Bowed minor horror cello/violin strings (smooth continuous sustain, ZERO drums or beats!)
        /// - Eerie lonely haunted piano / music-box minor notes echoing in the dark
        /// - Ghostly choir swell drifting slowly in the fog.
        /// </summary>
        private static AudioClip GenerateCreepyHorrorSoundtrack()
        {
            const int sr = 22050;
            const int dur = 24;
            int n = sr * dur;
            float[] data = new float[n];
            System.Random rng = new(909);
            float breathLp = 0f;

            // Lonely haunting D-minor / Phrygian horror notes (timeSec, freqHz, amp)
            (float start, float freq, float amp)[] pianoNotes =
            {
                (1.0f, 587.33f, 0.16f), // D5
                (2.8f, 622.25f, 0.14f), // Eb5 (creepy minor 2nd)
                (4.6f, 554.37f, 0.15f), // C#5 (harmonic minor tension)
                (7.2f, 440.00f, 0.15f), // A4
                (10.0f, 466.16f, 0.14f), // Bb4
                (12.6f, 415.30f, 0.15f), // Ab4 (tritone horror)
                (15.2f, 293.66f, 0.18f), // D4
                (18.0f, 311.13f, 0.15f), // Eb4
                (20.4f, 277.18f, 0.14f), // C#4
            };

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float cycle = t / dur; // 0..1 seamless

                // Smooth bowed dark cello/string pad (pure smooth sustain — NO beating thump!)
                float swellA = 0.55f + 0.45f * Mathf.Sin(cycle * Mathf.PI * 2f);
                float swellB = 0.50f + 0.50f * Mathf.Sin(cycle * Mathf.PI * 2f + 2.1f);
                float vib = Mathf.Sin(t * 3.1f) * 0.004f;

                // D2 (73.42), F2 (87.31), Ab2 (103.83), A2 (110.00) bowed string harmonics
                float d2 = Mathf.Sin(2f * Mathf.PI * 73.42f * (1f + vib) * t) * 0.22f
                         + Mathf.Sin(2f * Mathf.PI * 146.83f * (1f + vib) * t) * 0.09f;
                float f2 = Mathf.Sin(2f * Mathf.PI * 87.31f * t) * 0.14f * swellA;
                float ab2 = Mathf.Sin(2f * Mathf.PI * 103.83f * t) * 0.10f * swellB;

                // Ghostly high choir harmonic drifting in and out
                float choirEnv = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(cycle * Mathf.PI * 4f - 0.8f), 2f);
                float choir = (Mathf.Sin(2f * Mathf.PI * 293.66f * t + Mathf.Sin(t * 2.2f) * 0.6f) * 0.06f
                            + Mathf.Sin(2f * Mathf.PI * 311.13f * t) * 0.045f) * choirEnv;

                // Haunting dark piano / music-box notes with natural decay & subtle echo
                float melody = 0f;
                for (int k = 0; k < pianoNotes.Length; k++)
                {
                    float dt = t - pianoNotes[k].start;
                    if (dt > 0f && dt < 3.6f)
                    {
                        float env = Mathf.Exp(-dt * 1.45f) * Mathf.Clamp01(dt * 45f);
                        float f = pianoNotes[k].freq;
                        float tone = Mathf.Sin(2f * Mathf.PI * f * dt) * 0.7f
                                   + Mathf.Sin(2f * Mathf.PI * f * 2.0f * dt) * 0.22f * Mathf.Exp(-dt * 2.8f)
                                   + Mathf.Sin(2f * Mathf.PI * f * 3.01f * dt) * 0.08f * Mathf.Exp(-dt * 4f);
                        melody += tone * env * pianoNotes[k].amp;
                    }
                    // Soft ghostly delay echo 0.65s later
                    float dtEcho = dt - 0.65f;
                    if (dtEcho > 0f && dtEcho < 2.8f)
                    {
                        float env = Mathf.Exp(-dtEcho * 1.8f) * Mathf.Clamp01(dtEcho * 30f);
                        melody += Mathf.Sin(2f * Mathf.PI * pianoNotes[k].freq * dtEcho) * env * pianoNotes[k].amp * 0.28f;
                    }
                }

                // Cold eerie dark air whisper
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                breathLp += (white - breathLp) * 0.015f;

                float mixed = (d2 + f2 + ab2 + choir + melody + breathLp * 0.14f) * 0.85f;
                data[i] = Mathf.Clamp(mixed, -0.92f, 0.92f);
            }

            var clip = AudioClip.Create("CreepyHorrorSoundtrack", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Chilling ominous cathedral/horror bell toll at the start of each CoD Zombies wave.
        /// </summary>
        private static AudioClip GenerateHauntedWaveBell()
        {
            const int sr = 22050;
            const float dur = 3.2f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            float[] partials = { 146.83f, 220.0f, 311.13f, 440.0f, 622.25f };
            float[] amps = { 0.42f, 0.26f, 0.20f, 0.12f, 0.07f };

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float s = 0f;
                for (int p = 0; p < partials.Length; p++)
                    s += Mathf.Sin(2f * Mathf.PI * partials[p] * t) * amps[p] * Mathf.Exp(-t * (0.85f + p * 0.35f));
                s *= Mathf.Clamp01(t * 40f);
                data[i] = Mathf.Clamp(s, -0.9f, 0.9f);
            }
            var clip = AudioClip.Create("HauntedWaveBell", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip GenerateWaveClearChime()
        {
            const int sr = 22050;
            const float dur = 2.4f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 1.1f) * Mathf.Clamp01(t * 25f);
                float s = (Mathf.Sin(2f * Mathf.PI * 293.66f * t) * 0.35f
                         + Mathf.Sin(2f * Mathf.PI * 440.0f * t) * 0.28f
                         + Mathf.Sin(2f * Mathf.PI * 587.33f * t) * 0.22f) * env;
                data[i] = Mathf.Clamp(s, -0.85f, 0.85f);
            }
            var clip = AudioClip.Create("WaveClearChime", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
